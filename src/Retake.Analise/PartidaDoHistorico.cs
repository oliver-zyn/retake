namespace Retake.Analise;

/// <summary>Uma partida vista pelo jogador analisado. Serve para escolher o subconjunto a analisar.</summary>
public sealed class PartidaDoHistorico
{
    private readonly Dictionary<JogadorId, Time> _times;
    private readonly Dictionary<JogadorId, int> _roundsJogados;
    private readonly IReadOnlyDictionary<TimeSpan, int> _posicoes;

    internal PartidaDoHistorico(Partida partida, JogadorId jogador, IReadOnlyDictionary<TimeSpan, int> posicoes)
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
        _posicoes = posicoes;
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

    /// <summary>A posição se a sessão só recomeçasse depois de outra pausa, uma das <see cref="Historico.OutrasPausas"/>.</summary>
    internal int PosicaoCom(TimeSpan pausa) => _posicoes[pausa];

    internal Partida Dados { get; }

    /// <summary>A posição do jogador analisado em <see cref="Partida.Jogadores"/>.</summary>
    internal int Lugar { get; }

    internal IReadOnlyDictionary<JogadorId, Time> Times => _times;

    internal Time? TimeDe(JogadorId jogador) => _times.TryGetValue(jogador, out var time) ? time : null;

    internal int RoundsJogadosPor(JogadorId jogador) => _roundsJogados.GetValueOrDefault(jogador);
}
