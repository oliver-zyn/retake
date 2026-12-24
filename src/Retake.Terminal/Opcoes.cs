using Retake.Analise;

namespace Retake.Terminal;

internal sealed class ErroDeUso(string mensagem) : Exception(mensagem);

internal sealed record Opcoes(string Pasta, string? Conta, IReadOnlyList<Metrica> MetricasPorRecorte)
{
    public static Opcoes Ler(string[] args)
    {
        string? pasta = null, conta = null;
        IReadOnlyList<Metrica> metricas = [Metricas.Saldo];

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--conta":
                    conta = ValorDe(args, ref i);
                    break;
                case "--recortes":
                    metricas = MetricasDe(ValorDe(args, ref i));
                    break;
                case var opcao when opcao.StartsWith('-') || pasta is not null:
                    throw new ErroDeUso("Há um argumento a mais ou desconhecido.");
                default:
                    pasta = args[i];
                    break;
            }
        }

        return new Opcoes(pasta ?? throw new ErroDeUso("Falta a pasta das partidas."), conta, metricas);
    }

    private static string ValorDe(string[] args, ref int i) =>
        ++i < args.Length && !string.IsNullOrWhiteSpace(args[i])
            ? args[i]
            : throw new ErroDeUso($"Falta o valor de {args[i - 1]}.");

    private static IReadOnlyList<Metrica> MetricasDe(string nome)
    {
        if (nome.Equals("todas", StringComparison.OrdinalIgnoreCase))
            return Metricas.Todas;

        var metrica = Metricas.Todas.FirstOrDefault(m => m.Nome.Equals(nome, StringComparison.OrdinalIgnoreCase))
            ?? Metricas.Todas.FirstOrDefault(m => m.Nome.StartsWith(nome, StringComparison.OrdinalIgnoreCase));

        return metrica is not null
            ? [metrica]
            : throw new ErroDeUso($"Métrica desconhecida. Existem: {string.Join(", ", Metricas.Todas)}.");
    }
}
