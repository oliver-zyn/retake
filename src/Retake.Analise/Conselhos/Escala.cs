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
        Unidade.PorRound => UnidadeNaTela.PorPartida,
        Unidade.Proporcao => UnidadeNaTela.Razao,
        Unidade.Dano or Unidade.Score => UnidadeNaTela.Inteiro,
        _ => throw new ArgumentOutOfRangeException(nameof(unidade), unidade, "Unidade que as telas não mostram."),
    };

    /// <summary>O do saldo e o por partida dependem de quantos rounds o jogador joga: quem os sabe é a <see cref="Banca"/>.</summary>
    public static double Fator(this UnidadeNaTela unidade) => unidade switch
    {
        UnidadeNaTela.Porcento => 100,
        UnidadeNaTela.Saldo or UnidadeNaTela.PorPartida =>
            throw new ArgumentOutOfRangeException(nameof(unidade), unidade, "O fator depende de quantos rounds ele joga: sai da banca."),
        _ => 1,
    };

    public static Margem Vezes(this Margem margem, double fator) => new(margem.De * fator, margem.Ate * fator);

    /// <summary>O valor já vem na unidade da tela.</summary>
    public static string Escrever(this UnidadeNaTela unidade, double valor) => unidade switch
    {
        UnidadeNaTela.Porcento => Numero(valor, 1) + "%",
        UnidadeNaTela.Inteiro => Numero(valor, 0),
        UnidadeNaTela.Saldo or UnidadeNaTela.PorPartida => Numero(valor, 1),
        _ => Numero(valor, 2),
    };

    /// <summary>Com o sinal à frente, para diferenças.</summary>
    public static string EscreverDiferenca(this UnidadeNaTela unidade, double valor)
    {
        var texto = unidade switch
        {
            UnidadeNaTela.Porcento => Numero(valor, 1) + " pontos",
            UnidadeNaTela.Saldo => Contar(valor, "round", "rounds"),
            UnidadeNaTela.PorPartida => Numero(valor, 1) + " por partida",
            _ => unidade.Escrever(valor),
        };
        return valor > 0 ? "+" + texto : texto;
    }

    /// <summary>Uma quantidade de rounds no meio de uma frase, sem casa decimal que a conta não garante.</summary>
    public static string Rounds(double quantos) => Math.Round(Math.Abs(quantos), MidpointRounding.AwayFromZero) switch
    {
        0 => "menos de 1 round",
        1 => "cerca de 1 round",
        var inteiros => $"cerca de {Numero(inteiros, 0)} rounds",
    };

    /// <summary>"7 rounds", para a frase curta.</summary>
    public static string RoundsEmPoucasPalavras(double quantos) => Rounds(quantos).Replace("cerca de ", "", StringComparison.Ordinal);

    /// <summary>Sem a casa decimal do porcento, a não ser que os dois fiquem iguais sem ela.</summary>
    public static (string Valor, string Referencia) EscreverCurto(this UnidadeNaTela unidade, double valor, double referencia)
    {
        var (a, b) = (Numero(valor, 0), Numero(referencia, 0));
        return unidade == UnidadeNaTela.Porcento && a != b ? (a + "%", b + "%") : (unidade.Escrever(valor), unidade.Escrever(referencia));
    }

    /// <summary>"1,1 kill", "2,0 kills".</summary>
    public static string Contar(double quantos, string singular, string plural) =>
        $"{Numero(quantos, 1)} {(Math.Abs(quantos) < 1.95 ? singular : plural)}";

    /// <summary>Com as casas que a tela mostra.</summary>
    public static double Arredondar(this UnidadeNaTela unidade, double valor) => Math.Round(valor, Casas(unidade), MidpointRounding.AwayFromZero);

    public static string Numero(double valor, int casas)
    {
        // Sem o arredondamento, -0,04 sairia como "-0,0"
        var arredondado = Math.Round(valor, casas, MidpointRounding.AwayFromZero);
        return (arredondado == 0 ? 0 : arredondado).ToString("N" + casas, Brasil);
    }

    /// <summary>"ADR, K/D e HS%".</summary>
    public static string Lista(IReadOnlyList<string> nomes) =>
        nomes.Count < 2 ? string.Concat(nomes) : $"{string.Join(", ", nomes.SkipLast(1))} e {nomes[^1]}";

    private static int Casas(UnidadeNaTela unidade) => unidade switch
    {
        UnidadeNaTela.Inteiro => 0,
        UnidadeNaTela.Saldo or UnidadeNaTela.Porcento or UnidadeNaTela.PorPartida => 1,
        _ => 2,
    };
}
