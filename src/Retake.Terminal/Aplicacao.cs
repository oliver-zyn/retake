using System.Collections.Concurrent;
using System.Text.Json;
using Retake.Analise;
using Retake.HenrikDev;

namespace Retake.Terminal;

public static class Aplicacao
{
    private const string VariavelDoJogador = "RETAKE_PUUID";

    private const string Uso = $"""
        Uso: Retake.Terminal <pasta> [--conta <arquivo>] [--recortes <métrica>]

          <pasta>     partidas em JSON, no formato v4 da HenrikDev, uma por arquivo
          --conta     JSON com o campo "puuid" do jogador; sem ele, vale a variável {VariavelDoJogador}
          --recortes  métrica a abrir por recorte, ou "todas"; sem ele, Saldo
        """;

    /// <returns>O código de saída do processo: zero se deu certo.</returns>
    public static int Executar(
        string[] args,
        Func<string, string?> variavel,
        TimeZoneInfo fuso,
        TextWriter saida,
        TextWriter erros)
    {
        try
        {
            var opcoes = Opcoes.Ler(args);
            var jogador = LerJogador(opcoes.Conta, variavel);
            var historico = Historico.Criar(LerPartidas(opcoes.Pasta, erros), jogador);
            if (historico.Partidas.Count == 0)
                throw new ErroDeUso("Nenhuma partida ranked desse jogador na pasta.");

            new Impressora(saida, fuso).Imprimir(historico, historico.Analisar(), opcoes.MetricasPorRecorte);
            return 0;
        }
        catch (ErroDeUso erro)
        {
            erros.WriteLine(erro.Message);
            erros.WriteLine();
            erros.WriteLine(Uso);
            return 1;
        }
    }

    private static JogadorId LerJogador(string? conta, Func<string, string?> variavel)
    {
        var puuid = conta is null ? variavel(VariavelDoJogador) : LerPuuid(conta);
        return string.IsNullOrWhiteSpace(puuid)
            ? throw new ErroDeUso("Falta dizer quem é o jogador.")
            : new JogadorId(puuid.Trim());
    }

    private static string? LerPuuid(string conta)
    {
        try
        {
            // Lido como texto porque o PowerShell grava o arquivo com BOM, que o leitor de JSON recusa em bytes
            using var json = JsonDocument.Parse(File.ReadAllText(conta));
            return json.RootElement.TryGetProperty("puuid", out var puuid) ? puuid.GetString() : null;
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
        {
            throw new ErroDeUso("Não deu para abrir o arquivo da conta.");
        }
        catch (Exception erro) when (erro is JsonException or InvalidOperationException)
        {
            throw new ErroDeUso("O arquivo da conta não é um JSON com o campo \"puuid\".");
        }
    }

    private static List<Partida> LerPartidas(string pasta, TextWriter erros)
    {
        if (!Directory.Exists(pasta))
            throw new ErroDeUso("A pasta das partidas não existe.");

        var recusados = new ConcurrentBag<string>();
        var partidas = Directory.GetFiles(pasta, "*.json")
            .AsParallel()
            .Select(arquivo => Ler(arquivo, recusados))
            .OfType<Partida>()
            .ToList();

        foreach (var recusado in recusados.Order(StringComparer.Ordinal))
            erros.WriteLine(recusado);

        return partidas;
    }

    private static Partida? Ler(string arquivo, ConcurrentBag<string> recusados)
    {
        try
        {
            using var json = File.OpenRead(arquivo);
            return LeitorDePartidas.Ler(json);
        }
        catch (FormatException erro)
        {
            return Recusar(erro.Message);
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
        {
            return Recusar("Não deu para abrir.");
        }

        Partida? Recusar(string motivo)
        {
            recusados.Add($"{Path.GetFileName(arquivo)} ficou de fora. {motivo}");
            return null;
        }
    }
}
