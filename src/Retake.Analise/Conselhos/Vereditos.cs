namespace Retake.Analise.Conselhos;

/// <summary>Um número contra a média, em palavras.</summary>
internal static class Vereditos
{
    /// <summary>Até que parte da média vale meia margem para dizer "Na média", nos números sem limite próprio e nas armas.</summary>
    private const double MeiaMargemDeQuemEstaNaMedia = 0.15;

    /// <summary>Em fração: 4 pontos.</summary>
    private const double PontaDoKastNaMedia = 0.04;

    /// <summary>Em parte da média. Vale para o ADR e o ACS, que andam juntos.</summary>
    private const double PontaDoDanoNaMedia = 0.10;

    /// <summary>
    /// Verdadeiro quando a margem passa pelo zero e é apertada o bastante para dizer que não há diferença. No KAST, no ADR e
    /// no ACS, meia margem não basta: a ponta mais longe do zero tem que ficar perto da média.
    /// </summary>
    /// <remarks>A margem é a da diferença para a média. Margem e média vêm na unidade da métrica.</remarks>
    public static bool CabeNaMedia(Margem margem, double media, Metrica metrica)
    {
        if (margem.SeparaDoAcaso)
            return false;

        var pontaMaisLonge = Math.Max(-margem.De, margem.Ate);
        if (metrica == Metricas.Kast)
            return pontaMaisLonge <= PontaDoKastNaMedia;
        if (metrica == Metricas.Adr || metrica == Metricas.Acs)
            return pontaMaisLonge <= PontaDoDanoNaMedia * Math.Abs(media);

        return (margem.Ate - margem.De) / 2 <= MeiaMargemDeQuemEstaNaMedia * Math.Abs(media);
    }

    /// <param name="sinal">Incerto também quando a margem não passa pelo zero, mas a diferença não resistiu a todos os testes.</param>
    /// <param name="margem">A da diferença para a média.</param>
    /// <param name="maiorEMelhor">Falso para a FD.</param>
    public static string De(Sinal sinal, Margem margem, bool maiorEMelhor = true) => (sinal, maiorEMelhor) switch
    {
        (Sinal.Forte, true) => "Acima da média",
        (Sinal.Fraco, true) => "Abaixo da média",
        // "Abaixo da média" soaria como defeito num número que é bom quando é baixo
        (Sinal.Forte, false) => "Melhor que a média",
        (Sinal.Fraco, false) => "Pior que a média",
        (Sinal.Igual, _) => "Na média",
        (_, true) when margem.SeparaDoAcaso => margem.De > 0 ? "Acima, sem certeza" : "Abaixo, sem certeza",
        (_, false) when margem.SeparaDoAcaso => margem.De > 0 ? "Pior, sem certeza" : "Melhor, sem certeza",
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
            Sinal.Incerto => $"{faixa}: ainda pode ser para um lado ou para o outro.",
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
