using System.Diagnostics;

namespace Retake.Testes;

/// <summary>
/// O relógio de verdade, com saltos: <see cref="Pular"/> adianta a hora e dispara na mesma hora as esperas que venceram no
/// caminho. Assim uma espera de trinta dias se prova em milissegundos, com rede e disco de verdade no meio.
/// </summary>
internal sealed class Relogio : TimeProvider
{
    private readonly Lock _trava = new();
    private readonly HashSet<Alarme> _alarmes = [];
    private TimeSpan _salto;

    /// <summary>Roda antes de cada resposta, na linha de quem pergunta a hora: para um teste parar o código bem ali.</summary>
    public Action? AoPerguntarem { get; set; }

    /// <summary>
    /// Só segundos inteiros. No JSON, os zeros do fim da fração somem: a mesma data ocupa oito bytes a menos, e quase nunca por
    /// acaso.
    /// </summary>
    public bool SemFracao { get; set; }

    public override DateTimeOffset GetUtcNow()
    {
        AoPerguntarem?.Invoke();
        lock (_trava)
        {
            var agora = System.GetUtcNow() + _salto;
            return SemFracao ? agora.AddTicks(-(agora.Ticks % TimeSpan.TicksPerSecond)) : agora;
        }
    }

    public override long GetTimestamp()
    {
        lock (_trava)
            return System.GetTimestamp() + (long)(_salto.TotalSeconds * Stopwatch.Frequency);
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
        new Alarme(this, callback, state, dueTime, period);

    public void Pular(TimeSpan quanto)
    {
        Alarme[] alarmes;
        lock (_trava)
        {
            _salto += quanto;
            alarmes = [.. _alarmes];
        }

        foreach (var alarme in alarmes)
            alarme.Reprogramar();
    }

    /// <summary>
    /// Vai adiantando a hora até a tarefa acabar, de alarme em alarme. O passo é curto para uma resposta que já está a
    /// caminho pela rede chegar antes de o tempo dela vencer.
    /// </summary>
    public async Task<T> Correr<T>(Task<T> tarefa, double segundosPorPasso = 5)
    {
        while (await Task.WhenAny(tarefa, Task.Delay(1)) != tarefa)
            Pular(Proximo(TimeSpan.FromSeconds(segundosPorPasso)));

        return await tarefa;
    }

    /// <summary>
    /// Só adianta a hora quando há uma espera marcada, e direto até ela. O que a rede e o processador levam conta em tempo de
    /// verdade: a duração que se mede não muda com a máquina ocupada. Prazo maior que <paramref name="maiorEspera"/> é limite,
    /// e não espera.
    /// </summary>
    public async Task<T> CorrerSoAsEsperas<T>(Task<T> tarefa, TimeSpan maiorEspera)
    {
        while (await Task.WhenAny(tarefa, Task.Delay(1)) != tarefa)
        {
            var falta = Proximo(TimeSpan.MaxValue);
            if (falta <= maiorEspera)
                Pular(falta);
        }

        return await tarefa;
    }

    private TimeSpan Proximo(TimeSpan maximo)
    {
        Alarme[] alarmes;
        lock (_trava)
            alarmes = [.. _alarmes];

        var agora = GetUtcNow();
        return alarmes.Select(a => a.VenceEm - agora).OfType<TimeSpan>().Where(f => f > TimeSpan.Zero).Append(maximo).Min();
    }

    private sealed class Alarme : ITimer
    {
        private readonly Relogio _relogio;
        private readonly TimerCallback _aviso;
        private readonly Lock _trava = new();
        private readonly Timer _timer;
        private TimeSpan _periodo;
        private DateTimeOffset? _venceEm;

        public Alarme(Relogio relogio, TimerCallback aviso, object? estado, TimeSpan espera, TimeSpan periodo)
        {
            (_relogio, _aviso) = (relogio, aviso);
            _timer = new Timer(Vencer, estado, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            lock (relogio._trava)
                relogio._alarmes.Add(this);

            Change(espera, periodo);
        }

        public DateTimeOffset? VenceEm
        {
            get
            {
                lock (_trava)
                    return _venceEm;
            }
        }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            lock (_trava)
            {
                _periodo = period;
                _venceEm = dueTime == Timeout.InfiniteTimeSpan ? null : _relogio.GetUtcNow() + dueTime;
            }

            Reprogramar();
            return true;
        }

        public void Reprogramar()
        {
            lock (_trava)
            {
                if (_venceEm is not { } vence)
                {
                    _timer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
                    return;
                }

                // O timer do sistema não aceita esperas de meses
                var falta = vence - _relogio.GetUtcNow();
                _timer.Change(falta < TimeSpan.Zero ? TimeSpan.Zero : falta > TimeSpan.FromDays(1) ? TimeSpan.FromDays(1) : falta, Timeout.InfiniteTimeSpan);
            }
        }

        public void Dispose()
        {
            lock (_relogio._trava)
                _relogio._alarmes.Remove(this);

            _timer.Dispose();
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }

        private void Vencer(object? estado)
        {
            lock (_trava)
            {
                // Os dois relógios não são o mesmo: o do sistema pode tocar um pouco antes
                if (_venceEm is not { } vence)
                    return;

                if (vence > _relogio.GetUtcNow())
                {
                    Reprogramar();
                    return;
                }

                _venceEm = _periodo > TimeSpan.Zero ? _relogio.GetUtcNow() + _periodo : null;
                if (_venceEm is not null)
                    Reprogramar();
            }

            _aviso(estado);
        }
    }
}
