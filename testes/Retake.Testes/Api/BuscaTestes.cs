using System.Text.Json;
using Retake.Analise;
using Retake.Analise.Conselhos;
using Retake.Api.Http;
using Retake.Api.Jogadores;
using Retake.Testes.Conselhos;

namespace Retake.Testes.Api;

public class BuscaTestes
{
    private const string Fulano = "Fulano de Tal#BR1";

    [Fact]
    public async Task Nick_novo_e_buscado_pagina_por_pagina_ate_o_limite()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 260);

        var primeira = await servidor.Navegador().Analisar(Fulano);
        Assert.Equal("buscando", primeira.Situacao);

        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(Fulano);

        Assert.Equal(Enumerable.Range(0, 20).Select(i => i * 10), servidor.Paginas());
        Assert.Equal(200, servidor.Arquivos.Count(a => a.EndsWith(".json.gz", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task Do_parcial_ao_relatorio_com_partida_nova()
    {
        await using var servidor = await Servidor.Abrir(limites: l => l with { Partidas = 160 });
        var jogador = servidor.Henrik.Criar(Fulano, 170, Relatorios.FrioNaPrimeira);

        // Com a máquina ocupada, a busca acabaria antes da primeira análise, e o parcial não apareceria nunca
        var parcialVisto = new TaskCompletionSource();
        servidor.Henrik.Interferir = async (contexto, consulta) =>
        {
            if (consulta is { Tipo: "partidas", Inicio: >= 60 })
                await parcialVisto.Task.WaitAsync(contexto.RequestAborted);

            return false;
        };
        var navegador = servidor.Navegador();
        await navegador.Analisar(Fulano);

        var buscando = await navegador.Esperar(Fulano, r => r.Consulta?["progresso"]?["parcial"] is not null);
        Conferir(buscando);
        Assert.Equal("numeros", buscando.Ler<string>("consulta.progresso.parcial.fase"));
        Assert.Equal(160, buscando.Ler<int>("consulta.progresso.limite"));
        Assert.InRange(buscando.Ler<double>("consulta.progresso.segundosPorPartida"), 0.001, 1);
        parcialVisto.SetResult();

        var pronto = await navegador.EsperarPronto(Fulano);
        Conferir(pronto);
        Assert.Equal("completo", pronto.Ler<string>("consulta.relatorio.fase"));
        Assert.Equal(160, pronto.Ler<int>("consulta.relatorio.amostra.partidas"));

        servidor.Relogio.Pular(TimeSpan.FromDays(2));
        jogador.Jogar(servidor.Relogio.GetUtcNow());
        servidor.Relogio.Pular(TimeSpan.FromHours(1));
        var antes = pronto.Ler<DateTimeOffset>("consulta.relatorio.amostra.ate");
        var depois = await navegador.Esperar(
            Fulano, r => r.Situacao == "pronta" && r.Ler<DateTimeOffset>("consulta.relatorio.amostra.ate") > antes);
        Conferir(depois);

        static void Conferir(Resposta painel) => Assert.Empty(Contrato.Ler().Conferir("Painel", painel.Texto));
    }

    [Fact]
    public async Task Com_a_busca_acabada_e_a_analise_por_fazer_nao_ha_tempo_a_prometer()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 5);
        var navegador = servidor.Navegador();

        // A análise pega esta trava para gravar, e o painel, para responder: quem a tem na mão vê o meio do caminho
        await navegador.Analisar(Fulano);
        var jogador = servidor.Servico<Registro>().Todos.Single();
        await navegador.EsperarPronto(Fulano);
        Painel painel;
        lock (jogador.Trava)
        {
            var analisado = jogador.Pasta.LerRelatorio()!;
            jogador.Pasta.Gravar(analisado with { ComTudo = false });
            painel = servidor.Servico<Atendimento>().Consultar(Nick.Ler(Fulano)!, jogador.Ficha.Autorizacoes[0].Navegador);
        }

        Assert.Null(Assert.IsType<Buscando>(painel.Consulta).Progresso.SegundosPorPartida);
        Assert.Empty(Contrato.Ler().Conferir("Painel", JsonSerializer.Serialize(painel, RelatorioEmJson.Opcoes)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(12)]
    public async Task Com_menos_de_20_ranked_nao_ha_relatorio(int partidas)
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.Criar(Fulano, partidas);

        var resposta = await servidor.Navegador().AnalisarAteOFim(Fulano);

        Assert.Equal("semRelatorio", resposta.Situacao);
        Assert.Equal(partidas, resposta.Ler<int>("consulta.partidas"));
    }

    [Fact]
    public async Task Os_cortes_ja_vem_no_painel_e_ve_los_nao_consulta_a_fonte_nem_refaz_a_conta()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.Criar("Fulano de Tal#BR1", 60);
        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim("Fulano de Tal#BR1");
        var (consultas, prontos) = (servidor.Henrik.Consultas.Count, Prontos());

        var painel = await navegador.Painel("Fulano de Tal#BR1");

        Assert.Equal([50, 20], painel.Ler<Filtro>("consulta.relatorio.filtro").Cortes.Select(c => c.Partidas));
        Assert.Equal((consultas, prontos), (servidor.Henrik.Consultas.Count, Prontos()));

        int Prontos() => servidor.Log.Count(l => l.Contains("Relatório pronto", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Pagina_repetida_encerra_a_busca()
    {
        await using var servidor = await Servidor.Abrir();
        var jogador = servidor.Henrik.CriarOco(Fulano, 200);
        servidor.Henrik.Interferir = async (contexto, consulta) =>
        {
            if (consulta.Tipo != "partidas" || consulta.Inicio < 30)
                return false;

            await HenrikDeMentira.EscreverPagina(contexto.Response, jogador.Pagina(20, 10));
            return true;
        };

        await servidor.Navegador().AnalisarAteOFim(Fulano);

        Assert.Equal([0, 10, 20, 30], servidor.Paginas());
        Assert.Equal(30, servidor.Salvas());
    }

    [Fact]
    public async Task Pagina_que_andou_porque_ele_jogou_no_meio_nao_encerra_a_busca()
    {
        await using var servidor = await Servidor.Abrir();
        var jogador = servidor.Henrik.CriarOco(Fulano, 50);
        servidor.Henrik.Interferir = (_, consulta) =>
        {
            if (consulta is { Tipo: "partidas", Inicio: 20 })
                jogador.JogarOca(servidor.Relogio.GetUtcNow());

            return Task.FromResult(false);
        };

        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(Fulano);
        Assert.Equal(50, servidor.Salvas());

        // A que ele jogou no meio vem na próxima visita
        servidor.Relogio.Pular(TimeSpan.FromMinutes(6));
        await navegador.Painel(Fulano);
        await Espera.Ate(() => servidor.Salvas() == 51, "a partida jogada no meio da busca");
    }

    [Fact]
    public async Task Ao_voltar_busca_so_o_que_ha_de_novo()
    {
        await using var servidor = await Servidor.Abrir();
        var jogador = servidor.Henrik.CriarOco(Fulano, 45);
        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(Fulano);
        var antes = servidor.Henrik.Consultas.Count;

        // Cedo demais: a visita não gasta consulta
        await navegador.EsperarPronto(Fulano);
        Assert.Equal(antes, servidor.Henrik.Consultas.Count);

        jogador.JogarOca(servidor.Relogio.GetUtcNow());
        servidor.Relogio.Pular(TimeSpan.FromMinutes(6));
        await navegador.Painel(Fulano);
        await navegador.EsperarPronto(Fulano);

        Assert.Equal(antes + 1, servidor.Henrik.Consultas.Count);
        Assert.Equal(46, servidor.Salvas());
    }

    [Theory]
    [InlineData("br", "pc")]
    [InlineData("eu", "console")]
    public async Task Busca_na_regiao_e_na_plataforma_que_a_fonte_disse(string regiao, string plataforma)
    {
        await using var servidor = await Servidor.Abrir();
        var jogador = servidor.Henrik.CriarOco(Fulano, 15);
        (jogador.Regiao, jogador.Plataforma) = (regiao, plataforma);

        await servidor.Navegador().AnalisarAteOFim(Fulano);

        Assert.Equal(15, servidor.Salvas());
    }

    [Fact]
    public async Task O_que_passa_do_limite_sai_do_disco_quando_ele_joga_mais()
    {
        await using var servidor = await Servidor.Abrir(limites: l => l with { Partidas = 30 });
        var jogador = servidor.Henrik.Criar(Fulano, 30);
        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(Fulano);

        jogador.Jogar(servidor.Relogio.GetUtcNow());
        servidor.Relogio.Pular(TimeSpan.FromMinutes(6));
        await navegador.Painel(Fulano);
        await navegador.EsperarPronto(Fulano);

        Assert.Equal(30, servidor.Salvas());
        Assert.DoesNotContain(servidor.Arquivos, a => a.Contains(jogador.IdDa(0), StringComparison.Ordinal));
        Assert.Contains(servidor.Arquivos, a => a.Contains(jogador.IdDa(30), StringComparison.Ordinal));
    }

    [Fact]
    public async Task Partida_com_arquivo_quebrado_fica_de_fora_sem_derrubar_o_relatorio()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.Criar(Fulano, 25);
        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(Fulano);
        await servidor.Desligar();
        var arquivos = servidor.Arquivos.Select(a => Path.Combine(servidor.Dados, a)).ToArray();
        File.Delete(arquivos.Single(a => a.EndsWith("relatorio.json", StringComparison.Ordinal)));
        await File.WriteAllTextAsync(
            arquivos.First(a => a.EndsWith(".json.gz", StringComparison.Ordinal)), "não é gzip", TestContext.Current.CancellationToken);
        await servidor.Ligar();

        var pronto = await navegador.EsperarPronto(Fulano);

        Assert.Equal("pronta", pronto.Situacao);
        Assert.Equal(24, pronto.Ler<int>("consulta.relatorio.amostra.partidas"));
    }

    [Fact]
    public async Task Relatorio_de_outra_versao_da_analise_e_refeito_na_visita()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.Criar(Fulano, 20);
        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(Fulano);
        await servidor.Desligar();
        var arquivo = Path.Combine(servidor.Dados, servidor.Arquivos.Single(a => a.EndsWith("relatorio.json", StringComparison.Ordinal)));
        var json = await File.ReadAllTextAsync(arquivo, TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(
            arquivo, json.Replace(Analista.Motor, "versao-antiga", StringComparison.Ordinal), TestContext.Current.CancellationToken);
        await servidor.Ligar();

        await navegador.Painel(Fulano);
        await navegador.EsperarPronto(Fulano);

        Assert.Contains(Analista.Motor, await File.ReadAllTextAsync(arquivo, TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }
}
