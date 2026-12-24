using System.Net;

namespace Retake.Testes.Api;

public class FonteForaTestes
{
    private const string Fulano = "Fulano de Tal#BR1";
    private const string Beltrano = "Beltrano#0001";

    [Fact]
    public async Task Fonte_fora_na_primeira_busca_e_dita_e_a_busca_continua_quando_ela_volta()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 30);
        servidor.Henrik.ForaDoAr = true;
        var navegador = servidor.Navegador();

        await servidor.Relogio.Correr(navegador.Analisar(Fulano), segundosPorPasso: 1);
        var fora = await servidor.Relogio.Correr(navegador.Esperar(Fulano, r => r.Situacao == "foraDoAr"), segundosPorPasso: 1);
        Assert.Null(fora.Consulta!["salvo"]);
        Assert.Empty(servidor.Arquivos);

        servidor.Henrik.ForaDoAr = false;
        var pronto = await servidor.Relogio.Correr(navegador.EsperarPronto(Fulano), segundosPorPasso: 1);
        Assert.Equal("semRelatorio", pronto.Situacao);
        Assert.Equal(30, servidor.Salvas());
    }

    [Fact]
    public async Task Fonte_fora_no_meio_da_primeira_busca_mostra_o_que_ja_ha_com_a_data()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.Criar(Fulano, 60);
        servidor.Henrik.Interferir = async (contexto, consulta) =>
        {
            if (consulta.Inicio < 30)
                return false;

            // Só depois do parcial, para haver o que mostrar
            await Espera.Ate(() => servidor.Arquivos.Any(a => a.EndsWith("relatorio.json", StringComparison.Ordinal)), "o parcial");
            contexto.Response.StatusCode = 500;
            return true;
        };
        var navegador = servidor.Navegador();
        await navegador.Analisar(Fulano);
        await navegador.Esperar(Fulano, r => r.Consulta?["progresso"]?["parcial"] is not null);

        var fora = await servidor.Relogio.Correr(navegador.Esperar(Fulano, r => r.Situacao == "foraDoAr"), segundosPorPasso: 1);

        Assert.InRange(fora.Ler<DateTimeOffset>("consulta.salvo.em"), fora.Ler<DateTimeOffset>("consulta.desde").AddMinutes(-5), servidor.Relogio.GetUtcNow());
        Assert.InRange(fora.Ler<int>("consulta.salvo.relatorio.amostra.partidas"), 20, 30);
    }

    [Fact]
    public async Task Fonte_fora_para_quem_ja_tem_relatorio_mostra_o_ultimo_e_avisa()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.Criar(Fulano, 25);
        var navegador = servidor.Navegador();
        var antes = await navegador.AnalisarAteOFim(Fulano);
        Assert.Null(antes.Consulta!["atualizacao"]!["foraDesde"]);

        servidor.Henrik.ForaDoAr = true;
        servidor.Relogio.Pular(TimeSpan.FromMinutes(6));
        var depois = await servidor.Relogio.Correr(
            navegador.Esperar(Fulano, r => r.Consulta?["atualizacao"]?["foraDesde"] is not null), segundosPorPasso: 1);

        Assert.Equal("pronta", depois.Situacao);
        Assert.Equal(antes.Consulta["relatorio"]!.ToJsonString(), depois.Consulta!["relatorio"]!.ToJsonString());
        Assert.Equal(antes.Ler<DateTimeOffset>("consulta.atualizacao.em"), depois.Ler<DateTimeOffset>("consulta.atualizacao.em"));

        // Também depois de reiniciar
        await servidor.Desligar();
        await servidor.Ligar();
        Assert.Equal("pronta", (await navegador.Painel(Fulano)).Situacao);
    }

    [Fact]
    public async Task A_falha_de_um_nao_para_a_busca_do_outro()
    {
        await using var servidor = await Servidor.Abrir();
        var fulano = servidor.Henrik.CriarOco(Fulano, 30);
        servidor.Henrik.CriarOco(Beltrano, 30);
        servidor.Henrik.Interferir = (contexto, consulta) =>
        {
            contexto.Response.StatusCode = 404;
            if (consulta.Tipo != "partidas" || consulta.Puuid != fulano.Puuid)
                return Task.FromResult(false);

            contexto.Response.StatusCode = 500;
            return Task.FromResult(true);
        };

        await servidor.Navegador().Analisar(Fulano);
        var outro = servidor.Navegador();
        await outro.Analisar(Beltrano);
        var pronto = await servidor.Relogio.Correr(outro.EsperarPronto(Beltrano), segundosPorPasso: 1);

        Assert.Equal(HttpStatusCode.OK, pronto.Codigo);
    }

    [Fact]
    public async Task Sem_chave_o_site_abre_quem_tem_relatorio_ve_e_quem_nao_tem_sabe_por_que()
    {
        var valores = new Dictionary<string, string?>();
        await using var servidor = await Servidor.Abrir(valores);
        servidor.Henrik.Criar(Fulano, 25);
        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(Fulano);

        await servidor.Desligar();
        valores["HENRIK_API_KEY"] = "  ";
        await servidor.Ligar();
        servidor.Relogio.Pular(TimeSpan.FromHours(1));
        var antes = servidor.Henrik.Consultas.Count;

        Assert.False((await navegador.Pedir(HttpMethod.Get, "/api/situacao")).Ler<bool>("buscaLigada"));
        Assert.Equal("pronta", (await navegador.Painel(Fulano)).Situacao);
        Assert.Equal("buscaDesligada", (await navegador.Atualizar(Fulano)).Erro);
        var recusa = await navegador.Analisar(Beltrano);
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "buscaDesligada"), (recusa.Codigo, recusa.Erro));
        Assert.Equal(antes, servidor.Henrik.Consultas.Count);
    }
}
