namespace Retake.Analise;

/// <summary>Os nomes são os que a API usa.</summary>
internal static class Armas
{
    public const string Vandal = "Vandal";
    public const string Phantom = "Phantom";

    /// <summary>As duas que custam o mesmo e servem para o mesmo.</summary>
    public static readonly IReadOnlyList<string> Rifles = [Vandal, Phantom];

    /// <summary>
    /// As de quem está de full buy. Vencer quem está de pistola é fácil com qualquer arma: comparar armas só faz sentido contra
    /// estas.
    /// </summary>
    public static readonly IReadOnlySet<string> Fortes =
        new HashSet<string> { Vandal, Phantom, "Operator", "Guardian", "Outlaw", "Odin", "Bulldog", "Ares" };

    /// <summary>As que alguém compra para brigar com arma forte. Pistola barata fica de fora: é a que sobra, não a escolhida.</summary>
    public static readonly IReadOnlyList<string> DeDuelo =
    [
        Vandal, Phantom, "Guardian", "Bulldog", "Operator", "Outlaw", "Marshal", "Odin", "Ares", "Spectre", "Stinger", "Judge",
        "Bucky", "Warden", "Sheriff",
    ];
}
