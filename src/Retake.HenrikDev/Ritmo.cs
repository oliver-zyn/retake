namespace Retake.HenrikDev;

/// <summary>
/// Segura as consultas para caber no limite da chave, que é um só para o processo inteiro. Quem manda é o que a API diz
/// que sobra: uma página de partidas pode gastar uma consulta ou mais de dez. A conta própria só cobre a falta do
/// cabeçalho.
/// </summary>
internal sealed class Ritmo(int consultasPorMinuto, TimeProvider relogio)
{
    /// <summary>Com menos que isto, a próxima página pode não caber.</summary>
    public const int Reserva = 11;

    private const double PesoDaUltima = 0.3;

    /// <summary>
    /// Quanto uma página gasta, por alto, quando a API ainda não tem as partidas do jogador: com isto, 200 levam uns 4 minutos.
    /// As que ela já tem saem quase de graça, mas o gasto das últimas não diz o da próxima.
    /// </summary>
    private const double CustoDeQuemENovo = 5;

    private static readonly TimeSpan Janela = TimeSpan.FromMinutes(1);

    /// <summary>O relógio da API e o daqui não batem no milissegundo.</summary>
    private static readonly TimeSpan Folga = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan MaiorEspera = TimeSpan.FromSeconds(90);

    private readonly Lock _trava = new();
    private readonly Queue<DateTimeOffset> _ultimas = [];
    private DateTimeOffset _livreEm;
    private DateTimeOffset _zeraEm;
    private double _sobra = consultasPorMinuto;
    private double _custo = 1;
    private double _segundosPorConsulta = 1;

    /// <summary>Só vale com uma consulta por vez: quem espera ainda não foi contado.</summary>
    public async Task EsperarAVez(CancellationToken cancelar)
    {
        while (true)
        {
            TimeSpan espera;
            lock (_trava)
                espera = Espera();

            if (espera <= TimeSpan.Zero)
                return;

            await Task.Delay(espera, relogio, cancelar);
        }
    }

    /// <summary>
    /// Conta uma consulta que acabou, dando certo ou não. Na saída ela ainda não chegou à API, e o minuto de lá começaria
    /// depois do daqui.
    /// </summary>
    public void Contar()
    {
        lock (_trava)
            _ultimas.Enqueue(relogio.GetUtcNow());
    }

    /// <param name="sobra">Quantas consultas ainda cabem. Nulo se a API não disse.</param>
    /// <param name="zeraEm">Em quanto tempo o limite volta a ficar cheio. Nulo se a API não disse.</param>
    /// <param name="levou">Quanto a consulta demorou, sem a espera.</param>
    public void Anotar(int? sobra, TimeSpan? zeraEm, TimeSpan levou)
    {
        lock (_trava)
        {
            _segundosPorConsulta = Misturar(_segundosPorConsulta, levou.TotalSeconds);
            if (sobra is not { } agora)
                return;

            var instante = relogio.GetUtcNow();
            var antes = instante < _zeraEm ? _sobra : consultasPorMinuto;
            if (antes > agora)
                _custo = Misturar(_custo, antes - agora);

            _sobra = agora;
            _zeraEm = instante + Limitar(zeraEm);
            if (agora < Reserva)
                _livreEm = _zeraEm + Folga;
        }
    }

    /// <summary>A API recusou por excesso de consultas: ninguém pede nada até o limite zerar.</summary>
    public void Parar(TimeSpan? porQuanto)
    {
        lock (_trava)
        {
            _sobra = 0;
            _zeraEm = relogio.GetUtcNow() + Limitar(porQuanto);
            _livreEm = _zeraEm + Folga;
        }
    }

    /// <summary>
    /// Faz de conta que as consultas saem agora, uma atrás da outra, com a demora das últimas e o gasto delas ou o de quem é
    /// novo, o que for maior: quem espera não pode ouvir menos do que vai levar.
    /// </summary>
    public TimeSpan Estimar(int consultas)
    {
        lock (_trava)
        {
            var agora = relogio.GetUtcNow();
            var sobra = agora < _zeraEm ? _sobra : consultasPorMinuto;
            var ateZerar = agora < _zeraEm ? (_zeraEm - agora).TotalSeconds : Janela.TotalSeconds;
            var custo = Math.Max(_custo, CustoDeQuemENovo);
            double total = 0, naJanela = 0;
            for (var i = 0; i < consultas; i++)
            {
                if (sobra < Reserva)
                {
                    total += Math.Max(0, ateZerar - naJanela);
                    (sobra, naJanela, ateZerar) = (consultasPorMinuto, 0, Janela.TotalSeconds);
                }

                total += _segundosPorConsulta;
                naJanela += _segundosPorConsulta;
                sobra -= custo;
            }

            return TimeSpan.FromSeconds(total);
        }
    }

    private TimeSpan Espera()
    {
        var agora = relogio.GetUtcNow();
        while (_ultimas.TryPeek(out var velha) && agora - velha >= Janela)
            _ultimas.Dequeue();

        var pelaApi = _livreEm - agora;
        var pelaConta = _ultimas.Count >= consultasPorMinuto ? _ultimas.Peek() + Janela - agora : TimeSpan.Zero;
        return pelaApi > pelaConta ? pelaApi : pelaConta;
    }

    private static TimeSpan Limitar(TimeSpan? espera) => espera switch
    {
        null => Janela,
        { } e when e > MaiorEspera => MaiorEspera,
        { } e when e < TimeSpan.Zero => TimeSpan.Zero,
        { } e => e,
    };

    private static double Misturar(double media, double nova) => (1 - PesoDaUltima) * media + PesoDaUltima * nova;
}
