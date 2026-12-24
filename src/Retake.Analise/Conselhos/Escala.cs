using System.Globalization;

namespace Retake.Analise.Conselhos;

/// <summary>Leva o valor cru da conta para a unidade da tela e escreve os números que entram nas frases.</summary>
internal static class Escala
{
    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");

    public static UnidadeNaTela NaTela(this Unidade unidade) => unidade switch
    {
        Unidade.ChanceDeRound => UnidadeNaTela.Saldo,
        Unidade.Fracao => UnidadeNaTela.Porcento,
        Unidade.PorRound => UnidadeNaTela.PorRound,
        Unidade.Proporcao => UnidadeNaTela.Razao,
        Unidade.Dano or Unidade.Score => UnidadeNaTela.Inteiro,
        _ => throw new ArgumentOutOfRangeException(nameof(unidade), unidade, "Unidade que as telas não mostram."),
    };

    public static double Fator(this UnidadeNaTela unidade) =>
        unidade is UnidadeNaTela.Saldo or UnidadeNaTela.Porcento ? 100 : 1;

    public static Margem Vezes(this Margem margem, double fator) => new(margem.De * fator, margem.Ate * fator);

    /// <summary>O valor já vem na unidade da tela.</summary>
    public static string Escrever(this UnidadeNaTela unidade, double valor) => unidade switch
    {
        UnidadeNaTela.Porcento => Numero(valor, 1) + "%",
        UnidadeNaTela.Inteiro => Numero(valor, 0),
        UnidadeNaTela.Saldo => Numero(valor, 1),
        _ => Numero(valor, 2),
    };

    /// <summary>Com o sinal à frente, para diferenças.</summary>
    public static string EscreverDiferenca(this UnidadeNaTela unidade, double valor)
    {
        var texto = unidade == UnidadeNaTela.Porcento ? Numero(valor, 1) + " pontos" : unidade.Escrever(valor);
        return valor > 0 ? "+" + texto : texto;
    }

    /// <summary>O alvo de uma meta, com as casas que a tela mostra, para o texto e o número serem o mesmo.</summary>
    public static double Arredondar(this UnidadeNaTela unidade, double valor) => Math.Round(valor, Casas(unidade), MidpointRounding.AwayFromZero);

    public static string Numero(double valor, int casas)
    {
        // Sem o arredondamento, -0,04 sairia como "-0,0"
        var arredondado = Math.Round(valor, casas, MidpointRounding.AwayFromZero);
        return (arredondado == 0 ? 0 : arredondado).ToString("N" + casas, Brasil);
    }

    private static int Casas(UnidadeNaTela unidade) => unidade switch
    {
        UnidadeNaTela.Inteiro => 0,
        UnidadeNaTela.Saldo or UnidadeNaTela.Porcento => 1,
        _ => 2,
    };
}
