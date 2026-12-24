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
        var pontos = unidade == UnidadeNaTela.Porcento ? " pontos" : "";
        var faixa = $"A diferença para a média fica entre {ComSinal(margem.De)} e {ComSinal(margem.Ate)}{pontos}";
        return sinal switch
        {
            Sinal.Forte or Sinal.Fraco => $"{faixa}.",
            Sinal.Incerto when margem.SeparaDoAcaso => $"{faixa}. Parece real, mas não passou em todos os testes.",
            _ => $"{faixa}: pode não haver diferença nenhuma.",
        };

        string ComSinal(double valor)
        {
            var texto = unidade.Escrever(valor).TrimEnd('%');
            return unidade.Arredondar(valor) > 0 ? "+" + texto : texto;
        }
    }
}
