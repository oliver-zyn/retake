using Retake.Analise;
using Retake.Analise.Conselhos;
using Retake.Testes.Analise;
using static Retake.Testes.Conselhos.Sinteticas;

namespace Retake.Testes.Conselhos;

/// <summary>Como os achados viram um relatório: fases, ordem, histórias, textos e as partes só para ler.</summary>
public class ConselheiroTestes
{
    private static readonly Relatorio Frio = Relatorios.De(semente: 1, partidas: 200, Relatorios.FrioNaPrimeira);

    [Fact]
    public void Menos_de_vinte_partidas_nao_dao_relatorio()
    {
        var erro = Assert.Throws<PoucasPartidasException>(() => Relatar(PorDia(19, _ => 100)));

        Assert.Equal(19, erro.Partidas);
        Assert.Equal(20, Relatar(PorDia(20, _ => 100)).Amostra.Partidas);
    }

    [Theory]
    [InlineData(20, Fase.Numeros, 80)]
    [InlineData(99, Fase.Numeros, 1)]
    [InlineData(100, Fase.Completo, 0)]
    [InlineData(120, Fase.Completo, 0)]
    public void Conselho_so_com_cem_partidas(int partidas, Fase fase, int faltam)
    {
        var relatorio = Relatar(PorDia(partidas, _ => 100));

        Assert.Equal((fase, faltam), (relatorio.Fase, relatorio.FaltamParaConselhos));
        Assert.NotEmpty(relatorio.Numeros);
    }

    [Fact]
    public void Com_menos_de_cem_partidas_nao_ha_conselho_e_so_fica_o_ponto_forte_de_certeza_alta()
    {
        // Um defeito e uma virtude enormes, que com cem partidas apareceriam
        var perfil = new Perfil { QuedaNaPrimeira = 2, Habilidade = 1 };

        var antes = Relatorios.De(semente: 1, partidas: 99, perfil);
        var depois = Relatorios.De(semente: 1, partidas: 100, perfil);

        Assert.Empty(antes.Consertar);
        Assert.NotEmpty(antes.Manter);
        Assert.All(antes.Manter, p => Assert.Equal(Certeza.Alta, p.Certeza));
        Assert.NotEmpty(depois.Consertar);
    }

    [Fact]
    public void Nada_a_consertar_e_uma_resposta()
    {
        var relatorio = Relatar(PorDia(100, _ => 100));

        Assert.Empty(relatorio.Consertar);
        Assert.StartsWith("Nada a consertar", relatorio.Resumo);
    }

    [Fact]
    public void Ponto_a_consertar_vem_com_prova_palpite_treino_e_meta()
    {
        var ponto = Frio.Consertar[0];

        Assert.Equal("Aqueça antes da primeira", ponto.Titulo);
        Assert.Equal((UnidadeNaTela.Saldo, "nas outras"), (ponto.Unidade, ponto.RotuloReferencia));
        Assert.Equal(5, ponto.Tentativas.Count);
        Assert.Equal(4, ponto.Grafico!.Barras.Count);
        Assert.Equal([true, false, false, false], ponto.Grafico.Barras.Select(b => b.Destaque));
        Assert.Equal(ponto.Valor, ponto.Grafico.Barras[0].Valor, 9);
        Assert.StartsWith("É palpite", ponto.Causa!.Ressalva);
        Assert.Null(ponto.PorQueNaoMais);
    }

    [Fact]
    public void Saldo_sai_em_rounds_a_cada_cem_e_o_custo_conta_quanto_a_situacao_aparece()
    {
        var historico = Simulador.Historico(1, 200, Relatorios.FrioNaPrimeira);
        var saldo = historico.Analisar().Medicao(Metricas.Saldo, Recorte.NaSessao(1))!;
        var ponto = Frio.Consertar[0];

        Assert.Equal(100 * saldo.ContraSiMesmo!.Jogador, ponto.Valor, 9);
        Assert.Equal(100 * saldo.ContraSiMesmo.Margem!.Value.De, ponto.MargemDaDiferenca.De, 9);
        Assert.Equal(
            (ponto.Referencia - ponto.Valor) * saldo.Amostra / Frio.Amostra.Rounds, ponto.Custo, 9);
    }

    [Fact]
    public void Meta_pede_dois_tercos_do_caminho_na_mesma_conta()
    {
        var ponto = Frio.Consertar[0];
        var meta = ponto.Meta!;

        Assert.Equal(ponto.Valor, meta.Atual);
        Assert.Equal(ponto.Unidade, meta.Unidade);
        Assert.Equal(ponto.Valor + (ponto.Referencia - ponto.Valor) * 2 / 3, meta.Alvo, 0.051);
        Assert.Equal((20, "primeiras partidas da sessão"), (meta.Janela, meta.RotuloJanela));
        Assert.Contains("acima de", meta.Titulo);
    }

    [Fact]
    public void Quando_menor_e_melhor_a_meta_e_ficar_abaixo()
    {
        var ponto = Relatorios.De(semente: 1, partidas: 200, new Perfil { EntradasPerdidas = 0.12 }).Consertar[0];

        Assert.Contains("abaixo de", ponto.Meta!.Titulo);
        Assert.True(ponto.Meta.Alvo < ponto.Meta.Atual);
    }

    [Fact]
    public void Pontos_da_mesma_historia_nao_aparecem_duas_vezes_e_viram_apoio()
    {
        // Morrer longe do time também derruba o trade recebido
        var relatorio = Relatorios.De(semente: 1, partidas: 200, new Perfil { IsoladoAMais = 0.25 });

        var ids = relatorio.Consertar.Concat(relatorio.Manter).Select(p => p.Id).ToArray();

        Assert.Equal("morte-isolada", ids[0]);
        Assert.DoesNotContain("trade-recebido", ids);
        Assert.Contains(relatorio.Consertar[0].Apoio, a => a.Frase.StartsWith("Mortes com trade", StringComparison.Ordinal));
    }

    [Fact]
    public void Mira_diz_a_arma_e_manda_treinar_mira()
    {
        var relatorio = Relatorios.De(semente: 1, partidas: 200, new Perfil { HeadshotsAMenos = 0.09 });
        var ponto = relatorio.Consertar[0];
        var vandal = relatorio.Mira.Armas.Single(a => a.Arma == "Vandal");

        Assert.Equal("Treine a mira com a Vandal", ponto.Titulo);
        Assert.Contains("mira", ponto.Treino!.Titulo);
        Assert.Equal("mesmo elo", ponto.RotuloReferencia);
        Assert.Equal((ponto.Valor, ponto.Referencia, Sinal.Fraco), (vandal.Valor, vandal.Media, vandal.Sinal));
    }

    [Fact]
    public void Ha_no_maximo_tres_a_consertar_e_quatro_a_manter()
    {
        var pessimo = Relatorios.De(semente: 1, partidas: 200, new Perfil
        {
            QuedaNaPrimeira = 1,
            HeadshotsAMenos = 0.1,
            TradesPerdidos = 1,
            QuedaNoRetake = 2,
            CompraFracaAMais = 0.3,
        });
        var otimo = Relatorios.De(semente: 1, partidas: 200, new Perfil { Habilidade = 1 });

        Assert.Equal(3, pessimo.Consertar.Count);
        Assert.Equal(4, otimo.Manter.Count);
        Assert.Equal(pessimo.Consertar.OrderByDescending(p => p.Custo), pessimo.Consertar);
    }

    [Fact]
    public void Custo_e_pesado_pela_certeza_e_o_fique_de_olho_vai_por_ultimo_e_uma_vez_so()
    {
        var escolhidos = Conselheiro.EscolherOQueConsertar(
        [
            Achado("media", Certeza.Media, custo: 1.5),
            Achado("alta", Certeza.Alta, custo: 1),
            Achado("olho", Certeza.Baixa, custo: 9),
            Achado("outro-olho", Certeza.Baixa, custo: 8),
            Achado("forte", Certeza.Alta, custo: 9, diferenca: 1),
            Achado("caiu", null, custo: 9),
        ]);

        Assert.Equal(["alta", "media", "olho"], escolhidos.Select(a => a.Candidato.Id));
    }

    [Fact]
    public void De_cada_historia_fica_a_causa_e_sem_causa_o_que_mais_custa()
    {
        var escolhidos = Conselheiro.EscolherOQueConsertar(
        [
            Achado("caro", Certeza.Alta, custo: 3, historia: "duelo"),
            Achado("causa", Certeza.Alta, custo: 1, historia: "duelo", puxa: true),
            Achado("barato", Certeza.Alta, custo: 1, historia: "outra"),
            Achado("maior", Certeza.Alta, custo: 2, historia: "outra"),
        ]);

        Assert.Equal(["maior", "causa"], escolhidos.Select(a => a.Candidato.Id));
    }

    [Fact]
    public void Historia_que_ja_esta_no_que_consertar_nao_volta_no_que_manter()
    {
        var fraco = Achado("fd", Certeza.Alta, custo: 1, historia: "abertura");
        var forte = Achado("fb", Certeza.Alta, custo: 5, diferenca: 1, historia: "abertura");
        var outro = Achado("clutch", Certeza.Media, custo: 1, diferenca: 1);
        var deOlho = Achado("eco", Certeza.Baixa, custo: 1, diferenca: 1);

        var manter = Conselheiro.EscolherOQueManter([fraco, forte, outro, deOlho], [fraco], soCertezaAlta: false);

        Assert.Equal(["clutch"], manter.Select(a => a.Candidato.Id));
    }

    [Fact]
    public void Mapas_vao_do_melhor_para_o_pior_e_so_com_dez_partidas_alguem_e_o_melhor()
    {
        // Bind 6V 4D, Haven 4V 5D 1E e Lotus 9V 0D, mas com nove partidas
        var historico = PorDia(29, _ => 100, (p, i) => i switch
        {
            < 10 => p.No("Bind").VencidaPor(i < 6 ? Time.Red : Time.Blue),
            < 20 => p.No("Haven").VencidaPor(i < 14 ? Time.Red : i < 19 ? Time.Blue : null),
            _ => p.No("Lotus"),
        });

        var mapas = Relatar(historico).Mapas;

        Assert.Equal(
            [new ResultadoNoMapa("Lotus", 9, 0, 0), new("Bind", 6, 4, 0), new("Haven", 4, 5, 1)], mapas.Lista);
        Assert.Equal(("Bind", "Haven"), (mapas.Melhor, mapas.Pior));
    }

    [Fact]
    public void Sem_diferenca_entre_os_mapas_nao_ha_melhor_nem_pior()
    {
        var empatados = Relatar(PorDia(20, _ => 100, (p, i) => p.No(i < 10 ? "Bind" : "Haven"))).Mapas;
        var umSo = Relatar(PorDia(20, _ => 100)).Mapas;

        Assert.Equal((null, null), (empatados.Melhor, empatados.Pior));
        Assert.Equal((null, null), (umSo.Melhor, umSo.Pior));
    }

    [Fact]
    public void Amostra_traz_os_elos_e_as_vitorias()
    {
        var amostra = Relatar(PorDia(20, _ => 100, (p, i) =>
            (i == 0 ? p : p.Elo("eu", i < 5 ? 21 : 20)).VencidaPor(i < 8 ? Time.Red : Time.Blue))).Amostra;

        Assert.Equal((20, 20, 8), (amostra.Partidas, amostra.Rounds, amostra.Vitorias));
        Assert.Equal(("Elo 20", "Elo 21"), (amostra.EloMenor, amostra.EloMaior));
    }

    [Fact]
    public void Mira_diz_quando_a_comparacao_foi_com_os_outros_nove()
    {
        var semElo = Relatar(PorDia(20, _ => 100, (p, _) => ComVandal(p)));
        var comElo = Relatar(PorDia(20, _ => 100, (p, _) => ComVandal(p.Elo("eu", 20).Elo("b1", 20).Elo("b2", 21))));

        Assert.Equal("os outros nove da partida", semElo.Mira.Elo);
        Assert.Equal("Elo 20", comElo.Mira.Elo);
        Assert.Equal((50, 25, 80), (comElo.Mira.Armas[0].Valor, comElo.Mira.Armas[0].Media, comElo.Mira.Armas[0].Tiros));

        static PartidaFabricada ComVandal(PartidaFabricada p) => p.Round(Time.Red, r => r
            .Arma("eu", "Vandal").Tiros("eu", 2, 4)
            .Arma("b1", "Vandal").Tiros("b1", 1, 4)
            .Arma("b2", "Vandal").Tiros("b2", 4, 4));
    }

    [Fact]
    public void Numeros_saem_todos_na_unidade_da_tela()
    {
        Assert.Equal(["ADR", "ACS", "K/D", "KAST", "HS%", "FB por round", "FD por round", "Trades feitos"], Frio.Numeros.Select(n => n.Nome));
        Assert.InRange(Frio.Numeros.Single(n => n.Id == "kast").Valor, 40, 100);
        Assert.InRange(Frio.Numeros.Single(n => n.Id == "fb").Valor, 0.02, 0.3);
        Assert.False(Frio.Numeros.Single(n => n.Id == "fd").MaiorEMelhor);
    }

    [Fact]
    public void Um_candidato_novo_so_precisa_ser_declarado()
    {
        // Este não existe na lista: o motor o mede, tenta derrubar e o ordena sem saber o que é
        var novo = Adr with { Id = "pistol", Historia = "pistol", Recorte = Recorte.Pistol };

        var escolhidos = Conselheiro.EscolherOQueConsertar([Avaliar(PorDia(40, _ => 80), novo)]);

        Assert.Equal("pistol", Assert.Single(escolhidos).Candidato.Id);
    }

    [Fact]
    public void A_mesma_entrada_da_o_mesmo_relatorio()
    {
        var de_novo = Conselheiro.Relatar(Simulador.Historico(1, 200, Relatorios.FrioNaPrimeira), TimeZoneInfo.Utc);

        Assert.Equal(RelatorioEmJson.Escrever(Frio), RelatorioEmJson.Escrever(de_novo));
    }

    private static Relatorio Relatar(Historico historico) => Conselheiro.Relatar(historico, TimeZoneInfo.Utc);

    private static Avaliacao Achado(
        string id, Certeza? certeza, double custo, double diferenca = -1, string? historia = null, bool puxa = false) => new()
        {
            Candidato = Adr with { Id = id, Historia = historia ?? id, PuxaAHistoria = puxa },
            Regua = Regua.Partida,
            Comparacao = new Comparacao(diferenca, 0, 1, 1, new Margem(diferenca, diferenca)),
            Margem = new Margem(diferenca, diferenca),
            Partidas = 100,
            Testados = 1,
            Certeza = certeza,
            Custo = custo,
        };
}
