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

    /// <summary>Quantas vezes pedir de novo o que falhou antes de dar a fonte por fora do ar.</summary>
    public int Tentativas { get; init; } = 3;

    /// <summary>A espera depois da primeira falha. A segunda espera o dobro, e assim por diante.</summary>
    public TimeSpan PausaEntreTentativas { get; init; } = TimeSpan.FromSeconds(3);
}
