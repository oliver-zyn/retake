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
}
