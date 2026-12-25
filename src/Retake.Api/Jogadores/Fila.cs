using Retake.Analise;

namespace Retake.Api.Jogadores;

/// <summary>A busca de um jogador. Começa só com o nick quando ele é novo.</summary>
internal sealed class Busca(Nick nick, Acompanhado? jogador)
{
    private readonly Dictionary<string, DateTimeOffset> _autorizacoes = [];
    private DateTimeOffset _vistaEm;

    /// <summary>Já se sabe de quem é o nick, ou desistiram: ninguém mais entra nesta busca.</summary>
    private bool _fechada;

    public Nick Nick { get; } = nick;

    /// <summary>Nulo até a fonte dizer de quem é o nick. Quem o preenche depois é a <see cref="Fila"/>, com a trava dela.</summary>
    public Acompanhado? Jogador { get; set; } = jogador;

    /// <summary>Acaba quando a fonte responde se a conta existe, ou quando ela é dada por fora do ar.</summary>
    public TaskCompletionSource Respondida { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Desistiram antes de a conta ser conhecida.</summary>
    public CancellationTokenSource Desistencia { get; } = new();

    /// <summary>Verdadeiro quando continua uma busca interrompida: no fim é preciso olhar de novo o começo do histórico.</summary>
    public bool Retomada { get; set; } = EstavaNoMeio(jogador);

    /// <summary>As partidas desta passada, para perceber que a fonte repetiu uma página.</summary>
    public HashSet<string> Vistas { get; } = [];

    /// <summary>Quantas consultas falharam seguidas.</summary>
    public int Falhas { get; set; }

    /// <summary>Quando falhou a primeira delas.</summary>
    public DateTimeOffset FalhaDesde { get; set; }

    /// <summary>Preenchido quando as falhas já são muitas para ser acaso.</summary>
    public DateTimeOffset? ForaDesde { get; set; }

    public DateTimeOffset NaoAntesDe { get; set; }

    /// <returns>Falso quando não dá mais para entrar nesta busca: ou o jogador já tem ficha, ou é preciso outra.</returns>
    public bool Autorizar(string navegador, DateTimeOffset agora)
    {
        lock (_autorizacoes)
        {
            if (_fechada)
                return false;

            _autorizacoes[navegador] = _vistaEm = agora;
            return true;
        }
    }

    public bool AutorizadaPor(string navegador)
    {
        lock (_autorizacoes)
            return _autorizacoes.ContainsKey(navegador);
    }

    /// <summary>Um navegador quer saber da busca.</summary>
    /// <returns>Falso quando não foi ele que a pediu.</returns>
    public bool Consultar(string navegador, DateTimeOffset agora)
    {
        lock (_autorizacoes)
        {
            if (!_autorizacoes.ContainsKey(navegador))
                return false;

            _vistaEm = agora;
            return true;
        }
    }

    /// <summary>Verdadeiro quando alguém que a pediu quis saber dela depois desta hora.</summary>
    public bool VistaDesde(DateTimeOffset quando)
    {
        lock (_autorizacoes)
            return _vistaEm >= quando;
    }

    /// <summary>Desiste da busca se ninguém mais a pediu.</summary>
    /// <returns>Verdadeiro quando desistiu: ela não tem mais o que fazer na fila.</returns>
    public bool Desautorizar(string navegador)
    {
        lock (_autorizacoes)
        {
            _autorizacoes.Remove(navegador);
            if (_fechada || _autorizacoes.Count > 0)
                return false;

            _fechada = true;
        }

        Desistencia.Cancel();
        return true;
    }

    /// <summary>
    /// A fonte respondeu de quem é o nick. Quem autorizar daqui em diante já encontra o jogador registrado.
    /// </summary>
    /// <param name="registrar">Recebe os navegadores que autorizaram, com a data.</param>
    public void Decidir(Action<IReadOnlyDictionary<string, DateTimeOffset>> registrar)
    {
        lock (_autorizacoes)
        {
            // Desistiram enquanto a resposta chegava
            if (_fechada)
                throw new OperationCanceledException();

            registrar(_autorizacoes);
            Retomada = EstavaNoMeio(Jogador);
            _fechada = true;
        }

        Respondida.TrySetResult();
    }

    private static bool EstavaNoMeio(Acompanhado? jogador) => jogador?.Ficha.Busca is { EmCurso: true, Proximo: > 0 };
}

/// <summary>
/// Quem espera a vez de consultar a fonte. É uma só para todos, e cada um faz uma página por vez: quem voltou para buscar
/// duas partidas novas não espera as duzentas de outro.
/// </summary>
internal sealed class Fila(int tamanho)
{
    private readonly Lock _trava = new();
    private readonly List<Busca> _esperando = [];
    private Busca? _naVez;
    private TaskCompletionSource _mudou = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public int Quantas
    {
        get
        {
            lock (_trava)
                return Todas.Count();
        }
    }

    private IEnumerable<Busca> Todas => _naVez is null ? _esperando : _esperando.Prepend(_naVez);

    /// <summary>Não faz nada se o jogador já tem uma busca aqui.</summary>
    /// <returns>Falso quando não há lugar.</returns>
    public bool Entrar(Busca busca, bool mesmoCheia = false)
    {
        lock (_trava)
        {
            if (busca.Jogador is not null && Todas.Any(b => b.Jogador == busca.Jogador))
                return true;

            if (!mesmoCheia && Todas.Count() >= tamanho)
                return false;

            // A primeira consulta é barata e diz se a conta existe: passa na frente
            _esperando.Insert(busca.Jogador is null ? 0 : _esperando.Count, busca);
            _mudou.TrySetResult();
            return true;
        }
    }

    /// <summary>
    /// A busca de um nick passa a ser a deste jogador. Procurar outra dele e assumir são um passo só: no meio, uma visita
    /// abriria a segunda.
    /// </summary>
    /// <returns>Falso quando ele já tem outra busca: esta saiu da fila.</returns>
    public bool Assumir(Busca busca, Acompanhado jogador)
    {
        lock (_trava)
        {
            if (Todas.Any(b => b.Jogador == jogador))
            {
                Tirar(busca);
                return false;
            }

            busca.Jogador = jogador;
            return true;
        }
    }

    public Busca? De(Acompanhado jogador)
    {
        lock (_trava)
            return Todas.FirstOrDefault(b => b.Jogador == jogador);
    }

    /// <summary>A busca de um nick de que ainda não se conhece a conta.</summary>
    public Busca? De(Nick nick)
    {
        lock (_trava)
            return Todas.FirstOrDefault(b => b.Jogador is null && b.Nick.Chave == nick.Chave);
    }

    /// <summary>Quantos jogadores ainda não têm nada guardado, para reservar o espaço deles.</summary>
    public int QuantosNovos()
    {
        lock (_trava)
            return Todas.Count(b => b.Jogador?.Ficha.Busca.TerminouEm is null);
    }

    /// <summary>
    /// Quantas consultas saem até a última desta busca, contando as dos outros, que entram no meio.
    /// </summary>
    public int ConsultasAteAcabar(Busca busca, Func<Busca, int> paginas, DateTimeOffset agora)
    {
        var minhas = paginas(busca);
        lock (_trava)
            return minhas + Todas.Where(b => b != busca && b.NaoAntesDe <= agora).Sum(b => Math.Min(paginas(b), minhas));
    }

    /// <summary>Espera até haver uma busca pronta para a próxima consulta. Quem pega precisa devolver ou tirar.</summary>
    public async Task<Busca> Pegar(TimeProvider relogio, CancellationToken cancelar)
    {
        while (true)
        {
            Task mudou;
            TimeSpan espera;
            lock (_trava)
            {
                var agora = relogio.GetUtcNow();
                if (_esperando.Find(b => b.NaoAntesDe <= agora) is { } pronta)
                {
                    _esperando.Remove(pronta);
                    return _naVez = pronta;
                }

                if (_mudou.Task.IsCompleted)
                    _mudou = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

                mudou = _mudou.Task;
                espera = _esperando.Count == 0 ? Timeout.InfiniteTimeSpan : _esperando.Min(b => b.NaoAntesDe) - agora;
            }

            using var parar = CancellationTokenSource.CreateLinkedTokenSource(cancelar);
            await Task.WhenAny(mudou, Task.Delay(espera, relogio, parar.Token));
            await parar.CancelAsync();
            cancelar.ThrowIfCancellationRequested();
        }
    }

    /// <summary>Volta para o fim da fila.</summary>
    public void Devolver(Busca busca)
    {
        lock (_trava)
        {
            // Tirada enquanto estava na vez: os dados foram apagados
            if (_naVez != busca)
                return;

            _naVez = null;
            _esperando.Add(busca);
        }
    }

    public void Tirar(Busca busca)
    {
        lock (_trava)
        {
            _esperando.Remove(busca);
            if (_naVez == busca)
                _naVez = null;
        }
    }
}
