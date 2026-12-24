using System.Globalization;
using Retake.Analise;

namespace Retake.Terminal;

internal sealed class ErroDeUso(string mensagem) : Exception(mensagem);

/// <param name="Pasta">Onde estão as partidas.</param>
/// <param name="Conta">Arquivo que diz quem é o jogador.</param>
/// <param name="Json">Onde gravar o relatório em JSON.</param>
/// <param name="Tabelas">Mostrar todas as métricas em vez do relatório.</param>
/// <param name="Ultimas">De quantas das últimas partidas mostrar os números. Nulo para todas.</param>
/// <param name="MetricasPorRecorte">As que as tabelas abrem por recorte.</param>
internal sealed record Opcoes(
    string Pasta,
    string? Conta,
    string? Json,
    bool Tabelas,
    int? Ultimas,
    IReadOnlyList<Metrica> MetricasPorRecorte)
{
    public static Opcoes Ler(string[] args)
    {
        string? pasta = null, conta = null, json = null;
        var tabelas = false;
        int? ultimas = null;
        IReadOnlyList<Metrica> metricas = [Metricas.Saldo];

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--conta":
                    conta = ValorDe(args, ref i);
                    break;
                case "--json":
                    json = ValorDe(args, ref i);
                    break;
                case "--tabelas":
                    tabelas = true;
                    break;
                case "--ultimas":
                    ultimas = int.TryParse(ValorDe(args, ref i), NumberStyles.None, CultureInfo.InvariantCulture, out var quantas)
                        ? quantas
                        : throw new ErroDeUso("O valor de --ultimas é um número de partidas.");
                    break;
                case "--recortes":
                    tabelas = true;
                    metricas = MetricasDe(ValorDe(args, ref i));
                    break;
                case var opcao when opcao.StartsWith('-') || pasta is not null:
                    throw new ErroDeUso("Há um argumento a mais ou desconhecido.");
                default:
                    pasta = args[i];
                    break;
            }
        }

        if (tabelas && ultimas is not null)
            throw new ErroDeUso("--ultimas vale para o relatório, não para as tabelas.");

        return new Opcoes(pasta ?? throw new ErroDeUso("Falta a pasta das partidas."), conta, json, tabelas, ultimas, metricas);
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
