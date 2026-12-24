using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Retake.Testes.Api;

public partial class PrivacidadeTestes
{
    private const string Fulano = "Fulano de Tal#BR1";

    [Fact]
    public async Task Nem_log_nem_resposta_trazem_nick_tag_puuid_ou_chave()
    {
        await using var servidor = await Servidor.Abrir(new() { ["TRUST_PROXY"] = "1", ["NICKS_POR_HORA"] = "3" });
        var jogador = servidor.Henrik.Criar("Segredoso#SGRD", 25);
        var navegador = servidor.Navegador("203.0.113.77");
        var respostas = new List<Resposta> { await navegador.AnalisarAteOFim("Segredoso#SGRD") };

        // Todo tipo de falha: do nick, do pedido, da fonte e do próprio programa
        servidor.Relogio.Pular(TimeSpan.FromMinutes(6));
        servidor.Henrik.ForaDoAr = true;
        await navegador.Painel("Segredoso#SGRD");
        await servidor.Relogio.Correr(
            navegador.Esperar("Segredoso#SGRD", r => r.Consulta?["atualizacao"]?["foraDesde"] is not null), segundosPorPasso: 1);
        servidor.Henrik.ForaDoAr = false;
        respostas.Add(await servidor.Navegador().Painel("Segredoso#SGRD"));
        respostas.Add(await navegador.Atualizar("Segredoso#SGRD"));
        respostas.Add(await navegador.Analisar("Segredoso#SGRDX5"));
        respostas.Add(await navegador.Assumir("Segredoso#SGRD", "nada"));
        respostas.Add(await navegador.Pedir(HttpMethod.Post, "/api/painel", new StringContent("""{ "conta": "Segredoso#SGRD", """, null, "application/json")));
        var ficha = Path.Combine(servidor.Dados, servidor.Arquivos.Single(a => a.EndsWith("jogador.json", StringComparison.Ordinal)));
        var relatorio = ficha.Replace("jogador.json", "relatorio.json", StringComparison.Ordinal);
        File.Delete(relatorio);
        Directory.CreateDirectory(relatorio);
        var quebrou = await navegador.Painel("Segredoso#SGRD");
        respostas.Add(quebrou);
        Assert.Equal((HttpStatusCode.InternalServerError, "falhou"), (quebrou.Codigo, quebrou.Erro));

        string[] segredos = ["segredoso", "sgrd", jogador.Puuid, HenrikDeMentira.Chave, "203.0.113.77"];
        Assert.Contains(servidor.Log, l => l.StartsWith("Error", StringComparison.Ordinal));
        Assert.All(segredos, segredo =>
        {
            Assert.DoesNotContain(servidor.Log, l => l.Contains(segredo, StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(respostas, r => r.Texto.Contains(segredo, StringComparison.OrdinalIgnoreCase));
        });

        // O IP não vai para o disco
        Assert.DoesNotContain("203.0.113.77", await File.ReadAllTextAsync(ficha, TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public async Task O_aceite_e_exigido_e_fica_guardado_com_a_data_de_cada_navegador()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 3);
        var navegador = servidor.Navegador();

        var recusa = await navegador.Analisar(Fulano, autorizo: false);
        Assert.Equal((HttpStatusCode.Forbidden, "semAutorizacao"), (recusa.Codigo, recusa.Erro));
        Assert.Equal("semAutorizacao", (await navegador.Mandar("/api/analisar", new { conta = Fulano })).Erro);
        Assert.Empty(servidor.Henrik.Consultas);
        Assert.Empty(navegador.Cookies.GetAllCookies());

        var antes = servidor.Relogio.GetUtcNow();
        await navegador.AnalisarAteOFim(Fulano);

        // Quem não autorizou não vê, mesmo com tudo pronto
        var outro = servidor.Navegador();
        Assert.Equal("semAutorizacao", (await outro.Painel(Fulano)).Erro);
        await outro.Analisar(Fulano);

        var ficha = servidor.Arquivos.Single(a => a.EndsWith("jogador.json", StringComparison.Ordinal));
        var json = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(servidor.Dados, ficha), TestContext.Current.CancellationToken))!;
        var autorizacoes = json["autorizacoes"]!.AsArray();
        Assert.Equal(2, autorizacoes.Count);
        Assert.All(autorizacoes, a => Assert.InRange((DateTimeOffset)a!["em"]!, antes, servidor.Relogio.GetUtcNow()));

        // O que está no disco não serve de cookie
        var cookie = navegador.Cookies.GetAllCookies().Single().Value;
        Assert.DoesNotContain(cookie, json.ToJsonString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task O_cookie_e_fora_do_alcance_do_javascript_e_nao_identifica_ninguem()
    {
        await using var servidor = await Servidor.Abrir(new() { ["TRUST_PROXY"] = "1" });
        servidor.Henrik.CriarOco(Fulano, 3);

        var cabecalho = (await servidor.Navegador().Analisar(Fulano)).Mensagem.Headers.GetValues("Set-Cookie").Single();

        Assert.Matches(Cookie(), cabecalho);
    }

    [Fact]
    public async Task A_pasta_nao_diz_de_quem_e()
    {
        await using var servidor = await Servidor.Abrir();
        var jogador = servidor.Henrik.CriarOco(Fulano, 3);
        await servidor.Navegador().AnalisarAteOFim(Fulano);

        var pasta = Assert.Single(servidor.Pastas);
        Assert.Matches("^[0-9a-f]{32}$", pasta);
        Assert.DoesNotContain(pasta, jogador.Puuid.Replace("-", "", StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("a/../..#x/y")]
    [InlineData(@"..\..\..#..\")]
    [InlineData("...#...")]
    [InlineData("çãé ñ ü#ção")]
    [InlineData("🎯 mira 🎯#🎯🎯")]
    [InlineData("CON#NUL")]
    [InlineData("a:b*c?<>|#\"%&")]
    [InlineData("日本語プロ#日本語")]
    public async Task Nick_estranho_fica_dentro_da_pasta_de_dados(string nick)
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(nick, 12);
        var navegador = servidor.Navegador();

        await navegador.AnalisarAteOFim(nick);

        Assert.Equal(["dados"], Directory.EnumerateFileSystemEntries(Path.GetDirectoryName(servidor.Dados)!).Select(Path.GetFileName));
        Assert.All(servidor.Arquivos, a => Assert.Matches(Arquivo(), a));
        Assert.Equal(12, servidor.Salvas());
        Assert.Equal(HttpStatusCode.NoContent, (await navegador.Apagar(nick)).Codigo);
        Assert.Empty(servidor.Arquivos);
    }

    [Fact]
    public async Task O_mesmo_nick_escrito_de_outro_jeito_nao_duplica()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco("José da Silva#BR1", 3);
        var navegador = servidor.Navegador();

        // O segundo tem o acento separado da letra
        foreach (var jeito in (string[])["José da Silva#BR1", "jose\u0301 DA silva#br1", "  JOSÉ   da silva # br1 "])
            Assert.Equal("semRelatorio", (await navegador.AnalisarAteOFim(jeito)).Situacao);

        Assert.Single(servidor.Pastas);
        Assert.Single(servidor.Henrik.Consultas, c => c.Tipo == "conta");
    }

    [Fact]
    public async Task Id_de_partida_que_tenta_sair_da_pasta_vira_um_nome_comum()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 1);
        servidor.Henrik.Interferir = async (contexto, consulta) =>
        {
            if (consulta is not { Tipo: "partidas", Inicio: 0 })
                return false;

            await HenrikDeMentira.EscreverPagina(
                contexto.Response, ["""{ "metadata": { "match_id": "../../../fora", "started_at": "2026-01-01T00:00:00Z" } }"""u8.ToArray()]);
            return true;
        };

        await servidor.Navegador().AnalisarAteOFim(Fulano);

        Assert.Equal(1, servidor.Salvas());
        Assert.All(servidor.Arquivos, a => Assert.Matches(Arquivo(), a));
    }

    [Theory]
    [InlineData("nome#")]
    [InlineData("#tag")]
    [InlineData("sem tag")]
    [InlineData("dois#jogos#tag")]
    [InlineData("")]
    [InlineData(null)]
    public async Task Texto_que_nao_e_nick_e_recusado_sem_gastar_consulta(string? conta)
    {
        await using var servidor = await Servidor.Abrir();

        var recusa = await servidor.Navegador().Analisar(conta!);

        Assert.Equal((HttpStatusCode.BadRequest, "nickInvalido"), (recusa.Codigo, recusa.Erro));
        Assert.Empty(servidor.Henrik.Consultas);
    }

    [GeneratedRegex("^retake-navegador=[0-9a-f]{32}; max-age=31536000; path=/; samesite=strict; httponly$")]
    private static partial Regex Cookie();

    [GeneratedRegex(@"^jogadores/[0-9a-f]{32}/(jogador\.json|relatorio\.json|partidas/[0-9a-zA-Z-]+\.json\.gz)$")]
    private static partial Regex Arquivo();

    [Fact]
    public async Task So_quem_autorizou_mexe_na_meta_e_pede_partidas_novas()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 3);
        await servidor.Navegador().AnalisarAteOFim(Fulano);
        servidor.Relogio.Pular(TimeSpan.FromMinutes(6));
        var antes = servidor.Henrik.Consultas.Count;
        var outro = servidor.Navegador();

        foreach (var recusa in (Resposta[])[
            await outro.Assumir(Fulano, "primeira-da-sessao"), await outro.Desfazer(Fulano), await outro.Atualizar(Fulano)])
        {
            Assert.Equal((HttpStatusCode.Forbidden, "semAutorizacao"), (recusa.Codigo, recusa.Erro));
        }

        Assert.Equal(antes, servidor.Henrik.Consultas.Count);
    }

    [Theory]
    [InlineData("1", "https", true)]
    [InlineData("1", "http", false)]
    [InlineData("0", "https", false)]
    public async Task O_cookie_so_anda_em_https_quando_o_proxy_diz_que_e_https(string confiaNoProxy, string protocolo, bool seguro)
    {
        await using var servidor = await Servidor.Abrir(new() { ["TRUST_PROXY"] = confiaNoProxy });
        servidor.Henrik.CriarOco(Fulano, 3);
        var navegador = servidor.Navegador();
        navegador.Cabecalhos.Add("X-Forwarded-Proto", protocolo);

        var cabecalho = (await navegador.Analisar(Fulano)).Mensagem.Headers.GetValues("Set-Cookie").Single();

        Assert.Equal(seguro, cabecalho.Contains("; secure", StringComparison.OrdinalIgnoreCase));
    }
}
