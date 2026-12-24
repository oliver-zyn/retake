namespace Retake.Analise;

/// <summary>Uma partida como o jogo a registrou, seja qual for a API de onde ela veio.</summary>
public sealed record Partida
{
    public required string Id { get; init; }

    public required DateTimeOffset Inicio { get; init; }

    public required TimeSpan Duracao { get; init; }

    public required string Mapa { get; init; }

    public required bool Ranked { get; init; }

    /// <summary>Nulo em empate.</summary>
    public Time? Vencedor { get; init; }

    public required IReadOnlyList<Jogador> Jogadores { get; init; }

    /// <summary>Só os rounds jogados, em ordem. Os entregues por rendição ficam de fora.</summary>
    public required IReadOnlyList<Round> Rounds { get; init; }
}

public sealed record Jogador
{
    public required JogadorId Id { get; init; }

    public required Time Time { get; init; }

    /// <summary>Nulo quando a API não diz o agente.</summary>
    public string? Agente { get; init; }

    /// <summary>
    /// Habilidades usadas na partida inteira, sem contar a ultimate. O jogo não diz em que round cada uma foi usada.
    /// </summary>
    public int? HabilidadesUsadas { get; init; }
}

/// <summary>
/// Identifica um jogador. O <see cref="ToString"/> esconde o valor de propósito, para que o id de uma pessoa não vá
/// parar em log, mensagem de erro ou saída de teste.
/// </summary>
public readonly record struct JogadorId(string Valor)
{
    public override string ToString() => "(jogador)";
}

public enum Time
{
    Red,
    Blue,
}

public enum Lado
{
    Ataque,
    Defesa,
}
