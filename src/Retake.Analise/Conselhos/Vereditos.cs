namespace Retake.Analise.Conselhos;

/// <summary>Um número contra a média, em palavras.</summary>
internal static class Vereditos
{
    public static string De(Sinal sinal, bool maiorEMelhor = true) => (sinal, maiorEMelhor) switch
    {
        (Sinal.Forte, true) => "Acima da média",
        (Sinal.Fraco, true) => "Abaixo da média",
        // "Abaixo da média" soaria como defeito num número que é bom quando é baixo
        (Sinal.Forte, false) => "Melhor que a média",
        (Sinal.Fraco, false) => "Pior que a média",
        (Sinal.Igual, _) => "Na média",
        _ => "Ainda não dá para dizer",
    };

    /// <summary>A margem de erro em uma frase, e o que ela tem a ver com o veredito.</summary>
    public static string Detalhe(Sinal sinal, Margem margem, UnidadeNaTela unidade)
    {
        var faixa = $"A diferença para a média fica {Entre(margem, unidade)}";
        return sinal switch
        {
            Sinal.Forte or Sinal.Fraco => $"{faixa}.",
            Sinal.Incerto when margem.SeparaDoAcaso => $"{faixa}. Parece real, mas não passou em todos os testes.",
            _ => $"{faixa}: pode não haver diferença nenhuma.",
        };
    }

    /// <summary>As últimas partidas contra todas, em palavras.</summary>
    public static string DeSempre(Sinal sinal) => sinal switch
    {
        Sinal.Forte => "Melhorou",
        Sinal.Fraco => "Piorou",
        _ => "Igual ao de sempre",
    };

    public static string DetalheDeSempre(Sinal sinal, Margem margem, UnidadeNaTela unidade)
    {
        var faixa = $"A diferença para o de sempre fica {Entre(margem, unidade)}";
        return sinal == Sinal.Igual ? $"{faixa}: pode ser só oscilação." : $"{faixa}.";
    }

    private static string Entre(Margem margem, UnidadeNaTela unidade)
    {
        return $"entre {ComSinal(margem.De)} e {ComSinal(margem.Ate)}{(unidade == UnidadeNaTela.Porcento ? " pontos" : "")}";

        string ComSinal(double valor)
        {
            var texto = unidade.Escrever(valor).TrimEnd('%');
            return unidade.Arredondar(valor) > 0 ? "+" + texto : texto;
        }
    }
}
