namespace Retake.Api;

/// <summary>O <c>.env</c> da pasta atual, para rodar no computador sem mexer nas variáveis dele.</summary>
internal static class ArquivoEnv
{
    public static Dictionary<string, string?> Ler(string arquivo)
    {
        var valores = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(arquivo))
            return valores;

        foreach (var linha in File.ReadAllLines(arquivo))
        {
            var limpa = linha.Trim();
            var igual = limpa.IndexOf('=', StringComparison.Ordinal);
            if (igual > 0 && limpa[0] != '#')
                valores[limpa[..igual].Trim()] = SemAspas(limpa[(igual + 1)..].Trim());
        }

        return valores;
    }

    private static string SemAspas(string valor) =>
        valor.Length >= 2 && valor[0] is '"' or '\'' && valor[^1] == valor[0] ? valor[1..^1] : valor;
}
