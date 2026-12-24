using System.Net;
using Retake.Api.Jogadores;

namespace Retake.Testes.Api;

public class FonteForaTestes
{
    private const string Fulano = "Fulano de Tal#BR1";
    private const string Beltrano = "Beltrano#0001";

    [Fact]
    public async Task Falha_solta_no_meio_da_busca_nao_aparece_e_nada_se_perde()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 60);
        var feitas = 0;
        servidor.Henrik.Interferir = (contexto, _) =>
        {
            contexto.Response.StatusCode = 503;

            // Duas falhas e uma resposta, a busca inteira
            return Task.FromResult(Interlocked.Increment(ref feitas) % 3 != 0);
        };
        var navegador = servidor.Navegador();
        var vistas = new HashSet<string?>();

        await servidor.Relogio.Correr(navegador.Analisar(Fulano), segundosPorPasso: 1);
        await servidor.Relogio.Correr(
            navegador.Esperar(Fulano, r => vistas.Add(r.Situacao) && r.Situacao == "semRelatorio"), segundosPorPasso: 1);

        Assert.Equal(["buscando", "semRelatorio"], vistas);
        Assert.Equal(60, servidor.Salvas());
    }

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

        // O aviso some quando ela volta
        servidor.Henrik.ForaDoAr = false;
        await servidor.Relogio.Correr(
            navegador.Esperar(Fulano, r => r.Consulta?["atualizacao"] is { } a && a["foraDesde"] is null), segundosPorPasso: 1);

        // Também depois de reiniciar
        await servidor.Desligar();
        await servidor.Ligar();
        Assert.Equal("pronta", (await navegador.Painel(Fulano)).Situacao);
    }

    [Fact]
    public async Task A_falha_de_um_nao_segura_a_busca_do_outro()
    {
        await using var servidor = await Servidor.Abrir();
        var fulano = servidor.Henrik.CriarOco(Fulano, 30);
        var beltrano = servidor.Henrik.CriarOco(Beltrano, 60);
        fulano.ForaDoAr = true;

        var primeiro = servidor.Navegador().Analisar(Fulano);
        await Espera.Ate(() => servidor.Henrik.Consultas.Count == 1, "a primeira falha");

        // Sem adiantar a hora: a vez de tentar de novo o primeiro nem chegou
        await servidor.Navegador().AnalisarAteOFim(Beltrano);

        Assert.Equal(60, servidor.Salvas());
        Assert.InRange(servidor.Henrik.Consultas.Count(c => c.Puuid == fulano.Puuid), 1, 2);
        Assert.Equal(8, servidor.Henrik.Consultas.Count(c => c.Puuid == beltrano.Puuid));
        servidor.Relogio.Pular(TimeSpan.FromSeconds(9));
        await primeiro;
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

    [Fact]
    public async Task Fonte_fora_por_horas_continua_explicada_a_quem_e_novo_e_a_busca_anda_quando_ela_volta()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 3);
        servidor.Henrik.ForaDoAr = true;
        var navegador = servidor.Navegador();
        await servidor.Relogio.Correr(navegador.Analisar(Fulano), segundosPorPasso: 1);
        await servidor.Relogio.Correr(navegador.Esperar(Fulano, r => r.Situacao == "foraDoAr"), segundosPorPasso: 1);

        // Umas quatro horas, com a tela perguntando a cada 45 segundos
        var comeco = servidor.Relogio.GetUtcNow();
        while (servidor.Henrik.Consultas.Count < 60)
        {
            servidor.Relogio.Pular(TimeSpan.FromSeconds(45));
            var resposta = await navegador.Painel(Fulano);
            Assert.True(resposta.Situacao == "foraDoAr", $"{servidor.Relogio.GetUtcNow() - comeco}: {resposta.Texto}");
        }

        servidor.Henrik.ForaDoAr = false;
        Assert.Equal("semRelatorio", (await servidor.Relogio.Correr(navegador.EsperarPronto(Fulano), segundosPorPasso: 1)).Situacao);
    }

    [Fact]
    public async Task Com_a_fonte_fora_quem_fechou_a_pagina_deixa_o_lugar_na_fila()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.ForaDoAr = true;
        await servidor.Relogio.Correr(servidor.Navegador().Analisar(Fulano), segundosPorPasso: 1);

        await Espera.Ate(
            () =>
            {
                servidor.Relogio.Pular(TimeSpan.FromSeconds(30));
                return servidor.Servico<Fila>().Quantas == 0;
            },
            "a busca que ninguém mais olha sair da fila");
    }
}
