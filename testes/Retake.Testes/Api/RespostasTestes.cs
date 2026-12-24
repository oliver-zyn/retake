using System.Net;
using Retake.Api.Http;
using Retake.Testes.Conselhos;

namespace Retake.Testes.Api;

public class RespostasTestes
{
    [Fact]
    public async Task Saude_nao_depende_da_fonte_nem_da_chave()
    {
        await using var servidor = await Servidor.Abrir(new() { ["HENRIK_API_KEY"] = null });
        await servidor.Henrik.DisposeAsync();

        Assert.Equal(HttpStatusCode.OK, (await servidor.Navegador().Pedir(HttpMethod.Get, "/saude")).Codigo);
    }

    [Theory]
    [InlineData("/saude")]
    [InlineData("/")]
    [InlineData("/api/nada")]
    [InlineData("/robots.txt")]
    [InlineData("/nao-existe.png")]
    public async Task Nada_e_para_buscador(string caminho)
    {
        await using var servidor = await Servidor.Abrir();

        var resposta = await servidor.Navegador().Pedir(HttpMethod.Get, caminho);

        Assert.Equal("noindex, nofollow", resposta.Mensagem.Headers.GetValues("X-Robots-Tag").Single());
        if (caminho == "/robots.txt")
            Assert.Equal("User-agent: *\nDisallow: /\n", resposta.Texto);
    }

    [Theory]
    [InlineData("GET", "/api/nada")]
    [InlineData("GET", "/api")]
    [InlineData("POST", "/api/nada")]
    [InlineData("GET", "/api/painel")]
    public async Task Endereco_da_api_que_nao_existe_e_404_em_json(string metodo, string caminho)
    {
        await using var servidor = await Servidor.Abrir();

        var resposta = await servidor.Navegador().Pedir(new HttpMethod(metodo), caminho);

        Assert.Equal((HttpStatusCode.NotFound, "naoExiste"), (resposta.Codigo, resposta.Erro));
    }

    [Theory]
    [InlineData("não é json")]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("""{ "conta": 5, "autorizo": true }""")]
    [InlineData("""{ "conta": "Fulano#BR1", "autorizo": "sim" }""")]
    public async Task Pedido_que_nao_se_entende_e_400(string corpo)
    {
        await using var servidor = await Servidor.Abrir();

        var resposta = await servidor.Navegador()
            .Pedir(HttpMethod.Post, "/api/analisar", new StringContent(corpo, null, "application/json"));

        Assert.Equal((HttpStatusCode.BadRequest, "pedidoInvalido"), (resposta.Codigo, resposta.Erro));
    }

    [Fact]
    public async Task Pedido_grande_demais_e_recusado()
    {
        await using var servidor = await Servidor.Abrir();

        var resposta = await servidor.Navegador().Analisar(new string('a', 10_000) + "#BR1");

        Assert.Equal("pedidoInvalido", resposta.Erro);
    }

    [Fact]
    public async Task Toda_recusa_cumpre_o_contrato()
    {
        var contrato = Contrato.Ler();
        Assert.All(Enum.GetValues<Motivo>(), motivo =>
        {
            var json = System.Text.Json.JsonSerializer.Serialize(
                new RespostaDeRecusa(motivo, "x"), Retake.Analise.Conselhos.RelatorioEmJson.Opcoes);
            Assert.Empty(contrato.Conferir("Recusa", json));
        });

        await using var servidor = await Servidor.Abrir();
        Assert.Empty(contrato.Conferir("Recusa", (await servidor.Navegador().Painel("Fulano#BR1")).Texto));
        Assert.Empty(contrato.Conferir("Painel", (await servidor.Navegador().Analisar("Fulano#BR1")).Texto));
    }

    [Fact]
    public async Task Todo_painel_cumpre_o_contrato()
    {
        var contrato = Contrato.Ler();
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco("Fulano#BR1", 3);
        servidor.Henrik.CriarOco("Beltrano#BR1", 3);
        var navegador = servidor.Navegador();

        Assert.Empty(contrato.Conferir("Painel", (await navegador.Analisar("Fulano#BR1")).Texto));
        Assert.Empty(contrato.Conferir("Painel", (await navegador.EsperarPronto("Fulano#BR1")).Texto));

        servidor.Henrik.ForaDoAr = true;
        await servidor.Relogio.Correr(navegador.Analisar("Beltrano#BR1"), segundosPorPasso: 1);
        var fora = await servidor.Relogio.Correr(
            navegador.Esperar("Beltrano#BR1", r => r.Situacao == "foraDoAr"), segundosPorPasso: 1);
        Assert.Empty(contrato.Conferir("Painel", fora.Texto));
    }

    [Theory]
    [InlineData("/", HttpStatusCode.OK)]
    [InlineData("/relatorio", HttpStatusCode.OK)]
    [InlineData("/evolucao", HttpStatusCode.OK)]
    [InlineData("/ponto/primeira-da-sessao", HttpStatusCode.OK)]
    [InlineData("/nao-existe", HttpStatusCode.NotFound)]
    [InlineData("/ponto", HttpStatusCode.NotFound)]
    public async Task Endereco_de_tela_abre_direto_e_o_que_nao_e_tela_mostra_a_pagina_de_404(string caminho, HttpStatusCode codigo)
    {
        await using var servidor = await ComTelas();

        var resposta = await servidor.Navegador().Pedir(HttpMethod.Get, caminho);

        Assert.Equal((codigo, "as telas"), (resposta.Codigo, resposta.Texto));
        Assert.Equal("text/html", resposta.Mensagem.Content.Headers.ContentType?.MediaType);
        Assert.True(resposta.Mensagem.Headers.CacheControl?.NoCache);
    }

    [Theory]
    [InlineData("/assets/nada.js")]
    [InlineData("/favicon.ico")]
    [InlineData("/../dados/segredo.txt")]
    [InlineData("/%2e%2e/dados/segredo.txt")]
    [InlineData("/..%5cdados%5csegredo.txt")]
    public async Task Arquivo_que_nao_existe_e_404_de_verdade(string caminho)
    {
        await using var servidor = await ComTelas();
        await File.WriteAllTextAsync(Path.Combine(servidor.Dados, "segredo.txt"), "segredo", TestContext.Current.CancellationToken);

        var resposta = await servidor.Navegador().Pedir(HttpMethod.Get, caminho);

        Assert.Equal((HttpStatusCode.NotFound, ""), (resposta.Codigo, resposta.Texto));
    }

    [Fact]
    public async Task Arquivo_das_telas_fica_no_cache_porque_o_nome_muda_com_o_conteudo()
    {
        await using var servidor = await ComTelas();

        var resposta = await servidor.Navegador().Pedir(HttpMethod.Get, "/assets/app-1a2b.js");

        Assert.Equal((HttpStatusCode.OK, "codigo"), (resposta.Codigo, resposta.Texto));
        Assert.Contains("immutable", resposta.Mensagem.Headers.CacheControl!.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sem_o_build_das_telas_a_resposta_diz_como_fazer()
    {
        await using var servidor = await Servidor.Abrir();

        var resposta = await servidor.Navegador().Pedir(HttpMethod.Get, "/");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, resposta.Codigo);
        Assert.Contains("npm run build", resposta.Texto, StringComparison.Ordinal);
    }

    private static async Task<Servidor> ComTelas()
    {
        var servidor = await Servidor.Abrir();
        await servidor.Desligar();
        Directory.CreateDirectory(Path.Combine(servidor.Telas, "assets"));
        await File.WriteAllTextAsync(Path.Combine(servidor.Telas, "index.html"), "as telas");
        await File.WriteAllTextAsync(Path.Combine(servidor.Telas, "assets", "app-1a2b.js"), "codigo");
        await servidor.Ligar();
        return servidor;
    }
}
