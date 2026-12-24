using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Retake.Analise;

/// <summary>
/// Nick e tag, como no jogo. O <see cref="ToString"/> esconde os dois de propósito: eles não podem parar em log, mensagem
/// de erro ou saída de teste.
/// </summary>
public sealed partial record Nick
{
    private Nick(string nome, string tag) => (Nome, Tag) = (nome, tag);

    public string Nome { get; }

    public string Tag { get; }

    /// <summary>Igual para o mesmo nick escrito de outro jeito: maiúscula, espaço repetido, acento composto.</summary>
    public string Chave => $"{Nome}#{Tag}".ToLower(CultureInfo.InvariantCulture);

    /// <summary>"nome#tag", para guardar e ler de volta com <see cref="Ler"/>.</summary>
    public string PorExtenso => $"{Nome}#{Tag}";

    /// <returns>Nulo quando o texto não é um nick com tag.</returns>
    public static Nick? Ler(string? texto)
    {
        // O texto vem de fora: meio emoji solto faria o Normalize falhar
        if (texto is null || texto.Length > 100 || texto.Any(char.IsControl) || TemMeioCaractere(texto))
            return null;

        var limpo = Espacos().Replace(texto.Normalize(NormalizationForm.FormC), " ").Trim();
        var partes = Formato().Match(limpo);
        return partes.Success ? new Nick(partes.Groups["nome"].Value, partes.Groups["tag"].Value) : null;
    }

    public override string ToString() => "(nick)";

    private static bool TemMeioCaractere(string texto) => texto.EnumerateRunes().Any(r => r == Rune.ReplacementChar);

    [GeneratedRegex(@"\s+")]
    private static partial Regex Espacos();

    [GeneratedRegex(@"^(?<nome>[^#]{3,16}?) ?# ?(?<tag>[^\s#]{3,5})$")]
    private static partial Regex Formato();
}
