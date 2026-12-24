namespace Retake.Analise;

/// <summary>A situação do round em um instante.</summary>
public readonly record struct Estado(int VivosNoAtaque, int VivosNaDefesa, bool SpikePlantada)
{
    public static readonly Estado Inicial = new(5, 5, SpikePlantada: false);

    /// <summary>Sem defesa não há defuse; sem ataque e sem spike plantada não há o que defender.</summary>
    public bool Decidido => VivosNaDefesa == 0 || (VivosNoAtaque == 0 && !SpikePlantada);

    public int Vivos(Lado lado) => lado == Lado.Ataque ? VivosNoAtaque : VivosNaDefesa;

    internal Estado SemUm(Lado lado) => lado == Lado.Ataque
        ? this with { VivosNoAtaque = VivosNoAtaque - 1 }
        : this with { VivosNaDefesa = VivosNaDefesa - 1 };
}

/// <summary>
/// Chance de vencer o round em cada estado, tirada das próprias partidas. Estado raro teria chance de 0% ou 100% por
/// falta de amostra; por isso cada um começa com um palpite, que pesa como alguns rounds já vistos.
/// </summary>
public sealed class TabelaDeChances
{
    private const double RoundsDoPalpite = 12;

    private readonly Dictionary<Estado, (int VitoriasDoAtaque, int Vezes)> _vistos = [];

    internal TabelaDeChances(IEnumerable<LinhaDoTempo> rounds)
    {
        foreach (var round in rounds)
        {
            var vitoria = round.Round.Vencedor == round.Round.Atacante ? 1 : 0;
            foreach (var estado in round.Estados)
            {
                var (vitorias, vezes) = _vistos.GetValueOrDefault(estado);
                _vistos[estado] = (vitorias + vitoria, vezes + 1);
            }
        }
    }

    public double Chance(Lado lado, Estado estado) =>
        lado == Lado.Ataque ? ChanceDoAtaque(estado) : 1 - ChanceDoAtaque(estado);

    private double ChanceDoAtaque(Estado estado)
    {
        if (estado.Decidido)
            return estado.VivosNaDefesa == 0 ? 1 : 0;

        var (vitorias, vezes) = _vistos.GetValueOrDefault(estado);
        return (vitorias + RoundsDoPalpite * Palpite(estado)) / (vezes + RoundsDoPalpite);
    }

    /// <summary>Curva logística: cada jogador a mais e a spike plantada empurram a chance para um lado.</summary>
    private static double Palpite(Estado estado)
    {
        var vantagem = 0.75 * (estado.VivosNoAtaque - estado.VivosNaDefesa) + (estado.SpikePlantada ? 1.1 : -0.1);
        return 1 / (1 + Math.Exp(-vantagem));
    }
}
