namespace Retake.Analise;

public sealed class Resultado
{
    private readonly Dictionary<(Metrica, Recorte), Medicao> _medicoes;

    internal Resultado(int partidas, int rounds, IReadOnlyList<Medicao> medicoes)
    {
        Partidas = partidas;
        Rounds = rounds;
        Medicoes = medicoes;
        _medicoes = medicoes.ToDictionary(m => (m.Metrica, m.Recorte));
    }

    public int Partidas { get; }

    public int Rounds { get; }

    public IReadOnlyList<Medicao> Medicoes { get; }

    /// <summary>Nulo quando o jogador não tem amostra dessa métrica nesse recorte.</summary>
    public Medicao? Medicao(Metrica metrica, Recorte recorte) => _medicoes.GetValueOrDefault((metrica, recorte));
}

/// <summary>
/// O valor de uma métrica do jogador em um recorte, comparado nas três réguas. Uma régua é nula quando falta com quem
/// comparar.
/// </summary>
public sealed record Medicao
{
    public required Metrica Metrica { get; init; }

    public required Recorte Recorte { get; init; }

    public required double Valor { get; init; }

    /// <summary>De quantos casos saiu o valor: rounds, mortes, tiros, duelos, conforme a métrica.</summary>
    public required double Amostra { get; init; }

    /// <summary>Em quantas partidas houve algum caso.</summary>
    public required int Partidas { get; init; }

    /// <summary>Contra os outros nove das mesmas partidas.</summary>
    public Comparacao? ContraAPartida { get; init; }

    /// <summary>
    /// Contra quem jogou com o mesmo agente ou, sem amostra dele, na mesma função, juntando todas as partidas. Fica de
    /// fora a partida em que nem o agente nem a função têm amostra.
    /// </summary>
    public Comparacao? ContraOAgente { get; init; }

    /// <summary>
    /// O recorte contra o resto do jogo dele. Os dois lados já vêm descontados do que os outros nove fizeram em cada
    /// partida, para que uma partida difícil não pareça queda dele. Nula no recorte geral, que não tem resto.
    /// </summary>
    public Comparacao? ContraSiMesmo { get; init; }
}

/// <param name="Jogador">O valor do jogador nesta régua.</param>
/// <param name="Referencia">O valor de quem serve de comparação.</param>
/// <param name="AmostraDoJogador">Os casos do jogador que entraram na comparação.</param>
/// <param name="AmostraDaReferencia">Os casos da referência que entraram na comparação.</param>
/// <param name="Margem">Margem de 95% da diferença. Nula com poucas partidas para sortear.</param>
public sealed record Comparacao(
    double Jogador,
    double Referencia,
    double AmostraDoJogador,
    double AmostraDaReferencia,
    Margem? Margem)
{
    public double Diferenca => Jogador - Referencia;
}

public readonly record struct Margem(double De, double Ate)
{
    /// <summary>Verdadeiro quando a margem inteira fica do mesmo lado do zero.</summary>
    public bool SeparaDoAcaso => De > 0 || Ate < 0;
}
