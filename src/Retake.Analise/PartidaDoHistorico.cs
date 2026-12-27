namespace Retake.Analise;

/// <summary>Uma partida vista pelo jogador analisado. Serve para escolher o subconjunto a analisar.</summary>
public sealed class PartidaDoHistorico
{
    private readonly Dictionary<JogadorId, Time> _times;
    private readonly Dictionary<JogadorId, int> _roundsJogados;
    private readonly IReadOnlyDictionary<TimeSpan, int> _posicoes;
    private readonly bool[] _desconhecidos;

    /// <param name="partida">Os dados dela.</param>
    /// <param name="jogador">O jogador analisado.</param>
    /// <param name="posicoes">A posição na sessão com cada pausa.</param>
    /// <param name="sessao">O número da sessão no histórico.</param>
    /// <param name="jogamJunto">Quem ele encontra em partidas demais para ser um desconhecido.</param>
    internal PartidaDoHistorico(
        Partida partida,
        JogadorId jogador,
        IReadOnlyDictionary<TimeSpan, int> posicoes,
        int sessao,
        IReadOnlySet<JogadorId> jogamJunto)
    {
        _times = partida.Jogadores.ToDictionary(j => j.Id, j => j.Time);
        _roundsJogados = partida.Rounds
            .SelectMany(r => r.Atuacoes)
            .Where(a => !a.Afk)
            .CountBy(a => a.Jogador)
            .ToDictionary();

        Dados = partida;
        (Lugar, var eu) = partida.Jogadores.Index().First(j => j.Item.Id == jogador);
        Agente = eu.Agente;
        Elo = eu.Elo;
        Venceu = partida.Vencedor == _times[jogador];
        Empatou = partida.Vencedor is null;
        Sessao = sessao;
        _posicoes = posicoes;
        _desconhecidos = [.. partida.Jogadores.Select(j => j.Id != jogador && !jogamJunto.Contains(j.Id))];
    }

    public DateTimeOffset Inicio => Dados.Inicio;

    public string Mapa => Dados.Mapa;

    /// <summary>O agente do jogador analisado.</summary>
    public string? Agente { get; }

    /// <summary>O elo do jogador analisado nesta partida.</summary>
    public Elo? Elo { get; }

    public bool Venceu { get; }

    public bool Empatou { get; }

    /// <summary>
    /// Começa em 1 e conta partidas de qualquer modo. É contada no histórico inteiro: analisar só um subconjunto não
    /// transforma a terceira partida do dia em primeira.
    /// </summary>
    public int PosicaoNaSessao => PosicaoCom(Historico.PausaEntreSessoes);

    /// <summary>Igual nas partidas da mesma sessão. Cresce com o tempo.</summary>
    internal int Sessao { get; }

    /// <summary>A posição se a sessão só recomeçasse depois de outra pausa, uma das <see cref="Historico.OutrasPausas"/>.</summary>
    internal int PosicaoCom(TimeSpan pausa) => _posicoes[pausa];

    internal Partida Dados { get; }

    /// <summary>A posição do jogador analisado em <see cref="Partida.Jogadores"/>.</summary>
    internal int Lugar { get; }

    internal IReadOnlyDictionary<JogadorId, Time> Times => _times;

    /// <summary>
    /// Falso para o jogador analisado e para quem joga sempre com ele: a régua do elo e a do agente dizem como os outros
    /// jogam, e o amigo de sempre pesaria nelas em todas as partidas.
    /// </summary>
    internal bool EDesconhecido(int lugar) => _desconhecidos[lugar];

    internal bool EDesconhecidoDoMesmoElo(int lugar) =>
        _desconhecidos[lugar] && Elo is not null && Dados.Jogadores[lugar].Elo == Elo;

    internal Time? TimeDe(JogadorId jogador) => _times.TryGetValue(jogador, out var time) ? time : null;

    internal int RoundsJogadosPor(JogadorId jogador) => _roundsJogados.GetValueOrDefault(jogador);
}
