using System.Net;
using System.Text.Json.Nodes;
using Retake.Testes.Conselhos;

namespace Retake.Testes.Api;

/// <summary>Os dados que a versão com metas deixou no disco: nada deles pode quebrar o site nem sobrar depois de apagar.</summary>
public class VersaoAntigaTestes
{
    private const string Fulano = "Fulano de Tal#BR1";

    [Fact]
    public async Task Relatorio_antigo_e_refeito_e_as_metas_nao_atrapalham()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.Criar(Fulano, 110, Relatorios.FrioNaPrimeira);
        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(Fulano);
        await servidor.Desligar();
        await VoltarParaAVersaoAntiga(servidor);
        await servidor.Ligar();

        var painel = await navegador.EsperarPronto(Fulano);

        Assert.Empty(Contrato.Ler().Conferir("Painel", painel.Texto));
        Assert.Equal(110, painel.Ler<int>("consulta.relatorio.amostra.partidas"));
        Assert.DoesNotContain("versão antiga", painel.Texto);
    }

    /// <summary>Meio relatório na tela seria pior que esperar a análise: sem o que as telas de hoje leem, ele não é servido.</summary>
    [Fact]
    public async Task Relatorio_sem_o_treino_curto_nem_a_explicacao_da_mira_e_refeito()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.Criar(Fulano, 110, Relatorios.FrioNaPrimeira);
        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(Fulano);
        await servidor.Desligar();
        await Mudar(servidor, relatorio =>
        {
            relatorio["versao"] = 3;
            relatorio["resumo"] = "Resumo da versão antiga.";
            foreach (var treino in relatorio["consertar"]!.AsArray().Select(p => p!["treino"]).OfType<JsonObject>())
                treino.Remove("curta");

            foreach (var parte in relatorio["filtro"]!["cortes"]!.AsArray().Append(relatorio))
            {
                parte!["mira"]!.AsObject().Remove("comoContamos");
                parte["mira"]!["elo"] = "Ascendant 1";
            }
        });
        await servidor.Ligar();

        var painel = await navegador.EsperarPronto(Fulano);

        Assert.Empty(Contrato.Ler().Conferir("Painel", painel.Texto));
        Assert.DoesNotContain("versão antiga", painel.Texto);
    }

    [Fact]
    public async Task Apagar_leva_tambem_as_metas_de_outros_navegadores()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 25);
        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(Fulano);
        await servidor.Desligar();
        await VoltarParaAVersaoAntiga(servidor);
        await servidor.Ligar();

        Assert.Equal(HttpStatusCode.NoContent, (await navegador.Apagar(Fulano)).Codigo);

        Assert.Empty(servidor.Arquivos);
        Assert.Empty(servidor.Pastas);
    }

    [Fact]
    public async Task O_endereco_da_evolucao_leva_ao_relatorio()
    {
        await using var servidor = await Servidor.Abrir();

        var resposta = await servidor.Navegador().Pedir(HttpMethod.Get, "/evolucao");

        Assert.Equal(HttpStatusCode.Redirect, resposta.Codigo);
        Assert.Equal("/relatorio", resposta.Mensagem.Headers.Location?.OriginalString);
    }

    private static async Task VoltarParaAVersaoAntiga(Servidor servidor)
    {
        var arquivo = await Mudar(servidor, relatorio =>
        {
            relatorio["versao"] = 1;
            relatorio["resumo"] = "Resumo da versão antiga.";
            foreach (var novo in (string[])["melhorArma", "explicacoes", "filtro"])
                relatorio.Remove(novo);
        });

        var metas = Path.Combine(Path.GetDirectoryName(arquivo)!, "metas");
        Directory.CreateDirectory(metas);
        foreach (var dono in (string[])["a", "b"])
        {
            await File.WriteAllTextAsync(
                Path.Combine(metas, string.Concat(Enumerable.Repeat(dono, 32)) + ".json"),
                """{ "atual": "primeira-da-sessao", "todas": [{ "pontoId": "primeira-da-sessao", "alvo": 2 }] }""",
                TestContext.Current.CancellationToken);
        }
    }

    /// <summary>Deixa no disco um relatório de outro motor, que ainda trazia as propostas de meta.</summary>
    private static async Task<string> Mudar(Servidor servidor, Action<JsonObject> mudarRelatorio)
    {
        var arquivo = Path.Combine(servidor.Dados, servidor.Arquivos.Single(a => a.EndsWith("relatorio.json", StringComparison.Ordinal)));
        var analisado = JsonNode.Parse(await File.ReadAllTextAsync(arquivo, TestContext.Current.CancellationToken))!;
        analisado["motor"] = "versão antiga";
        analisado["propostas"] = new JsonArray(new JsonObject { ["pontoId"] = "primeira-da-sessao", ["alvo"] = 2 });
        if (analisado["relatorio"] is JsonObject relatorio)
            mudarRelatorio(relatorio);

        await File.WriteAllTextAsync(arquivo, analisado.ToJsonString(), TestContext.Current.CancellationToken);
        return arquivo;
    }
}
