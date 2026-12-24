namespace Retake.Analise;

public sealed record Round
{
    /// <summary>Tempo que o ataque tem para plantar a spike.</summary>
    public static readonly TimeSpan TempoDoRound = TimeSpan.FromSeconds(100);

    /// <summary>Tempo entre o plant e a explosão.</summary>
    public static readonly TimeSpan TempoDaSpike = TimeSpan.FromSeconds(45);

    private const int PrimeiroRoundDoSegundoTempo = 12;

    /// <summary>Começa em zero, como nas APIs.</summary>
    public required int Numero { get; init; }

    public required Time Vencedor { get; init; }

    public required Time Atacante { get; init; }

    public TimeSpan? PlantEm { get; init; }

    public TimeSpan? DefuseEm { get; init; }

    public required IReadOnlyList<Atuacao> Atuacoes { get; init; }

    public required IReadOnlyList<Kill> Kills { get; init; }

    public bool Pistol => Numero is 0 or PrimeiroRoundDoSegundoTempo;

    public Lado LadoDe(Time time) => time == Atacante ? Lado.Ataque : Lado.Defesa;
}

/// <summary>Os números de um jogador em um round.</summary>
public sealed record Atuacao
{
    public required JogadorId Jogador { get; init; }

    public bool Afk { get; init; }

    /// <summary>
    /// Como o total do jogo: entra o dano em aliados e em si mesmo, como o de queda, mas não o da explosão da spike.
    /// </summary>
    public int Dano { get; init; }

    /// <summary>Os pontos de combate do round. A média deles por round é o ACS.</summary>
    public int Score { get; init; }

    public int TirosNaCabeca { get; init; }

    public int TirosAcertados { get; init; }

    /// <summary>Quanto valem as armas, o colete e as habilidades com que o jogador entrou no round.</summary>
    public int? ValorDaCompra { get; init; }

    /// <summary>A arma com que entrou no round. O jogo não diz de que arma saiu cada tiro.</summary>
    public string? Arma { get; init; }
}

public sealed record Kill
{
    /// <summary>Contado do começo do round.</summary>
    public required TimeSpan Instante { get; init; }

    /// <summary>Igual à vítima em suicídio, queda e explosão da spike.</summary>
    public JogadorId? Autor { get; init; }

    public required JogadorId Vitima { get; init; }

    /// <summary>Nula quando o jogo não diz a arma, como nas kills de habilidade.</summary>
    public string? Arma { get; init; }

    /// <summary>De todos os tiros do autor que acertaram a vítima no round, quantos foram na cabeça.</summary>
    public int TirosNaCabeca { get; init; }

    public int TirosAcertados { get; init; }

    public IReadOnlyList<JogadorId> Assistentes { get; init; } = [];

    public Posicao? LocalDaVitima { get; init; }

    /// <summary>Onde estava cada jogador vivo na hora da kill.</summary>
    public IReadOnlyDictionary<JogadorId, Posicao> Posicoes { get; init; } = new Dictionary<JogadorId, Posicao>();
}

/// <summary>Um ponto do mapa visto de cima, em metros.</summary>
public readonly record struct Posicao(double X, double Y)
{
    public double DistanciaAte(Posicao outra) => Math.Sqrt(Math.Pow(X - outra.X, 2) + Math.Pow(Y - outra.Y, 2));
}
