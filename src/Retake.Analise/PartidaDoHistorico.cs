namespace Retake.Analise;

/// <summary>Uma partida vista pelo jogador analisado. Serve para escolher o subconjunto a analisar.</summary>
public sealed class PartidaDoHistorico
{
    private readonly Dictionary<JogadorId, Time> _times;
    private readonly Dictionary<JogadorId, int> _roundsJogados;

    internal PartidaDoHistorico(Partida partida, JogadorId jogador, int posicaoNaSessao)
    {
        _times = partida.Jogadores.ToDictionary(j => j.Id, j => j.Time);
        _roundsJogados = partida.Rounds
            .SelectMany(r => r.Atuacoes)
            .Where(a => !a.Afk)
            .CountBy(a => a.Jogador)
            .ToDictionary();

        Dados = partida;
        Agente = partida.Jogadores.First(j => j.Id == jogador).Agente;
        Venceu = partida.Vencedor == _times[jogador];
        PosicaoNaSessao = posicaoNaSessao;
    }

    public DateTimeOffset Inicio => Dados.Inicio;

    public string Mapa => Dados.Mapa;

    /// <summary>O agente do jogador analisado.</summary>
    public string? Agente { get; }

    public bool Venceu { get; }

    /// <summary>
    /// Começa em 1 e conta partidas de qualquer modo. É contada no histórico inteiro: analisar só um subconjunto não transforma a terceira partida do dia
    /// em primeira.
    /// </summary>
    public int PosicaoNaSessao { get; }

    internal Partida Dados { get; }

    internal IReadOnlyDictionary<JogadorId, Time> Times => _times;

    internal Time? TimeDe(JogadorId jogador) => _times.TryGetValue(jogador, out var time) ? time : null;

    internal int RoundsJogadosPor(JogadorId jogador) => _roundsJogados.GetValueOrDefault(jogador);
}
