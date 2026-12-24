namespace Retake.HenrikDev;

public sealed class OpcoesDaHenrikDev
{
    public Uri Endereco { get; init; } = new("https://api.henrikdev.xyz");

    /// <summary>Vai só no cabeçalho do pedido.</summary>
    public required string Chave { get; init; }

    /// <summary>O limite da chave grátis.</summary>
    public int ConsultasPorMinuto { get; init; } = 30;

    /// <summary>Uma página de partidas que a API ainda não tem guardadas pode levar dezenas de segundos.</summary>
    public TimeSpan TempoLimite { get; init; } = TimeSpan.FromSeconds(60);
}
