using Retake.Analise;
using static Retake.Testes.Analise.Contas;

namespace Retake.Testes.Analise;

public class ReguasTestes
{
    private static readonly DateTimeOffset Inicio = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Contra_a_partida_junta_os_outros_nove()
    {
        var adr = NoRound(Metricas.Adr, r => r.Dano("eu", 150).Dano("r2", 90).Dano("b1", 180))!;

        Assert.Equal(new Comparacao(150, 30, 1, 9, Margem: null), adr.ContraAPartida);
        Assert.Equal(120, adr.ContraAPartida!.Diferenca);
    }

    [Fact]
    public void Contra_o_agente_usa_quem_jogou_com_ele_em_qualquer_partida()
    {
        // Ele joga de Jett só na primeira; nas outras dez, quem está de Jett é um adversário
        var partidas = UmaPorDia(10, (p, _) => p
            .Agente("eu", "Sage").Agente("b1", "Jett")
            .Round(Time.Red, r => r.Dano("b1", 140).Dano("b2", 500)));
        var deJett = new PartidaFabricada().Em(Inicio.AddDays(-1)).Agente("eu", "Jett").Round(Time.Red, r => r.Dano("eu", 100));

        var adr = Historico([deJett, .. partidas]).Analisar().Medicao(Metricas.Adr, Recorte.ComAgente("Jett"))!;

        Assert.Equal((100, 140), (adr.ContraOAgente!.Jogador, adr.ContraOAgente.Referencia));
        Assert.Equal(10, adr.ContraOAgente.AmostraDaReferencia);
    }

    [Fact]
    public void Sem_dez_pessoas_com_o_mesmo_agente_vale_a_mesma_funcao()
    {
        // Nove pessoas de Jett não bastam; Raze, também duelista, completa a régua
        var partidas = UmaPorDia(10, (p, i) => p
            .Agente("eu", "Jett").Agente("b1", i < 9 ? "Jett" : "Raze")
            .Round(Time.Red, r => r.Dano("eu", 100).Dano("b1", i < 9 ? 100 : 200)));

        var adr = Historico(partidas).Analisar().Medicao(Metricas.Adr, Recorte.Geral)!;

        Assert.Equal(110, adr.ContraOAgente!.Referencia);
    }

    [Fact]
    public void Na_sessao_a_regua_do_agente_junta_todas_as_partidas()
    {
        // Só a primeira do histórico abre a sessão; o Jett adversário aparece nas onze
        var partidas = Enumerable.Range(0, 11)
            .Select(i => new PartidaFabricada()
                .Em(Inicio.AddMinutes(45 * i))
                .Agente("eu", "Jett").Agente("b1", "Jett")
                .Round(Time.Red, r => r.Dano("b1", 110)))
            .ToArray();

        var adr = Historico(partidas).Analisar().Medicao(Metricas.Adr, Recorte.NaSessao(1))!;

        Assert.Equal((110, 11), (adr.ContraOAgente!.Referencia, adr.ContraOAgente.AmostraDaReferencia));
    }

    [Fact]
    public void Regua_do_agente_exige_dez_pessoas_dentro_do_subconjunto()
    {
        var historico = Historico(UmaPorDia(12, (p, _) => p
            .Agente("eu", "Jett").Agente("b1", "Jett").Round(Time.Red)));

        Assert.NotNull(historico.Analisar().Medicao(Metricas.Adr, Recorte.Geral)!.ContraOAgente);
        Assert.Null(historico.Analisar(p => p.Inicio < Inicio.AddDays(9))
            .Medicao(Metricas.Adr, Recorte.Geral)!.ContraOAgente);
    }

    [Fact]
    public void Quem_joga_sempre_junto_nao_e_regua_do_agente()
    {
        var partidas = UmaPorDia(20, (p, _) => p
            .Agente("eu", "Jett").Agente("b1", "Jett").Agente("r2", "Jett").ComAmigo("r2")
            .Round(Time.Red, r => r.Dano("eu", 100).Dano("b1", 100).Dano("r2", 300)));

        var adr = Historico(partidas).Analisar().Medicao(Metricas.Adr, Recorte.Geral)!;

        Assert.Equal((100, 20), (adr.ContraOAgente!.Referencia, adr.ContraOAgente.AmostraDaReferencia));
    }

    [Theory]
    [InlineData(200, 9, true)]
    [InlineData(200, 10, false)] // 5% das partidas
    [InlineData(20, 2, true)] // em um histórico curto, encontrar de novo ainda é coincidência
    [InlineData(20, 3, false)]
    public void Quem_esta_em_uma_de_cada_vinte_partidas_joga_junto(int partidas, int com, bool desconhecido)
    {
        var historico = Historico(UmaPorDia(partidas, (p, i) => (i < partidas - com ? p : p.ComAmigo("r2")).Round(Time.Red)));

        Assert.Equal(desconhecido, historico.Partidas[^1].EDesconhecido(1));
        Assert.True(historico.Partidas[^1].EDesconhecido(2));
        Assert.False(historico.Partidas[^1].EDesconhecido(0));
    }

    [Fact]
    public void So_as_ranked_dizem_quem_joga_junto()
    {
        var ranked = UmaPorDia(20, (p, i) => (i < 18 ? p : p.ComAmigo("r2")).Round(Time.Red));
        var unrated = Enumerable.Range(0, 10)
            .Select(i => new PartidaFabricada().Em(Inicio.AddDays(30 + i)).ForaDaRanked().ComAmigo("r2").Round(Time.Red));

        Assert.True(Historico([.. ranked, .. unrated]).Partidas[^1].EDesconhecido(1));
    }

    [Fact]
    public void Margem_contra_si_mesmo_exige_cinco_partidas_no_recorte_e_no_resto()
    {
        var resultado = Historico(UmaPorDia(20, (p, i) => p.No(i < 4 ? "Bind" : "Haven").Round(Time.Red))).Analisar();

        Assert.Null(resultado.Medicao(Metricas.Adr, Recorte.NoMapa("Bind", Lado.Ataque))!.ContraSiMesmo!.Margem);
        Assert.Null(resultado.Medicao(Metricas.Adr, Recorte.NoMapa("Haven", Lado.Ataque))!.ContraSiMesmo!.Margem);
    }

    [Fact]
    public void Contra_o_agente_cada_agente_pesa_o_quanto_ele_jogou()
    {
        // Três rounds de Jett (régua 200) para cada um de Sage (régua 100)
        var partidas = UmaPorDia(20, (p, i) => i < 10
            ? p.Agente("eu", "Jett").Agente("b1", "Jett").Rounds(3, Time.Red, r => r.Dano("b1", 200))
            : p.Agente("eu", "Sage").Agente("b1", "Sage").Round(Time.Red, r => r.Dano("b1", 100)));

        var adr = Historico(partidas).Analisar().Medicao(Metricas.Adr, Recorte.Geral)!;

        Assert.Equal(175, adr.ContraOAgente!.Referencia, 10);
    }

    [Fact]
    public void Contra_si_mesmo_desconta_a_dificuldade_de_cada_partida()
    {
        // Na Bind todos causam o dobro de dano: ele parece melhor lá, mas a vantagem sobre os outros é a mesma
        var partidas = UmaPorDia(12, (p, i) =>
        {
            var fator = i % 2 == 0 ? 2 : 1;
            return p.No(i % 2 == 0 ? "Bind" : "Haven").Round(Time.Red, r =>
            {
                r.Dano("eu", 100 * fator + 20);
                foreach (var outro in (string[])["r2", "r3", "r4", "r5", "b1", "b2", "b3", "b4", "b5"])
                    r.Dano(outro, 100 * fator);
            });
        });

        var bind = Historico(partidas).Analisar().Medicao(Metricas.Adr, Recorte.NoMapa("Bind", Lado.Ataque))!;

        Assert.Equal(220, bind.Valor);
        Assert.Equal((20, 20, 0), (bind.ContraSiMesmo!.Jogador, bind.ContraSiMesmo.Referencia, bind.ContraSiMesmo.Diferenca));
    }

    [Fact]
    public void Contra_si_mesmo_mostra_a_queda_na_primeira_da_sessao()
    {
        // Duas partidas coladas por dia: 80 de dano na primeira, 140 na segunda
        var partidas = Enumerable.Range(0, 20)
            .Select(i => new PartidaFabricada()
                .Em(Inicio.AddDays(i / 2).AddMinutes(i % 2 * 45))
                .Round(Time.Red, r => r.Dano("eu", i % 2 == 0 ? 80 : 140)))
            .ToArray();

        var primeira = Historico(partidas).Analisar().Medicao(Metricas.Adr, Recorte.NaSessao(1))!;

        Assert.Equal(-60, primeira.ContraSiMesmo!.Diferenca);
        Assert.True(primeira.ContraSiMesmo.Margem!.Value.SeparaDoAcaso);
    }

    [Fact]
    public void Margem_sorteia_partidas_inteiras_e_nao_rounds()
    {
        // Metade das partidas com 200 de dano em todo round, metade com 100. Sorteando os 400 rounds, a margem iria de
        // 145 a 155; sorteando as 20 partidas, é umas quatro vezes mais larga.
        var partidas = UmaPorDia(20, (p, i) => p.Rounds(20, Time.Red, r => r.Dano("eu", i % 2 == 0 ? 200 : 100)));

        var margem = Historico(partidas).Analisar().Medicao(Metricas.Adr, Recorte.Geral)!.ContraAPartida!.Margem!.Value;

        Assert.InRange(margem.De, 120, 135);
        Assert.InRange(margem.Ate, 165, 180);
    }

    [Fact]
    public void Margem_exige_cinco_partidas_com_amostra()
    {
        Assert.Null(MargemCom(partidas: 4));
        Assert.NotNull(MargemCom(partidas: 5));

        static Margem? MargemCom(int partidas) =>
            Historico(UmaPorDia(partidas, (p, i) => p.Round(Time.Red, r => r.Dano("eu", 100 + i))))
                .Analisar().Medicao(Metricas.Adr, Recorte.Geral)!.ContraAPartida!.Margem;
    }

    [Fact]
    public void A_mesma_entrada_em_qualquer_ordem_da_a_mesma_saida()
    {
        var partidas = Variadas(30);

        var primeira = Historico(partidas).Analisar().Medicoes;
        var segunda = Historico([.. partidas.Reverse()]).Analisar().Medicoes;

        Assert.Contains(primeira, m => m.ContraSiMesmo?.Margem is not null);
        Assert.Equal(primeira, segunda);
    }

    [Fact]
    public void Sem_a_tabela_de_chance_analisar_um_subconjunto_da_o_mesmo_que_ter_so_aquelas_partidas()
    {
        var partidas = Variadas(30);
        var metade = Historico(partidas).Analisar(p => p.Inicio < Inicio.AddDays(15));
        var soMetade = Historico(partidas[..15]).Analisar();

        Assert.Equal((15, soMetade.Rounds), (metade.Partidas, metade.Rounds));
        Assert.Equal(
            soMetade.Medicao(Metricas.Adr, Recorte.Geral)!.ContraAPartida,
            metade.Medicao(Metricas.Adr, Recorte.Geral)!.ContraAPartida);
        Assert.Equal(
            soMetade.Medicao(Metricas.Adr, Recorte.Geral)!.ContraOAgente,
            metade.Medicao(Metricas.Adr, Recorte.Geral)!.ContraOAgente);
    }

    [Fact]
    public void Subconjunto_guarda_a_posicao_na_sessao_do_historico_inteiro()
    {
        var historico = Historico(
            new PartidaFabricada().Em(Inicio).Round(Time.Red),
            new PartidaFabricada().Em(Inicio.AddMinutes(45)).Round(Time.Red));

        var segundaSo = historico.Analisar(p => p.PosicaoNaSessao == 2);

        Assert.Equal(1, segundaSo.Partidas);
        Assert.Null(segundaSo.Medicao(Metricas.Adr, Recorte.NaSessao(1)));
        Assert.NotNull(segundaSo.Medicao(Metricas.Adr, Recorte.NaSessao(2)));
    }

    private static PartidaFabricada[] UmaPorDia(int quantas, Func<PartidaFabricada, int, PartidaFabricada> montar) =>
        [.. Enumerable.Range(0, quantas).Select(i => montar(new PartidaFabricada().ComId($"{i:000}").Em(Inicio.AddDays(i)), i))];

    private static PartidaFabricada[] Variadas(int quantas) => UmaPorDia(quantas, (p, i) => p
        .No(i % 3 == 0 ? "Bind" : "Haven")
        .Agente("eu", i % 2 == 0 ? "Jett" : "Sage").Agente("b1", "Jett").Agente("b2", "Sage")
        .Rounds(10 + i % 4, i % 5 == 0 ? Time.Blue : Time.Red, r => r
            .Dano("eu", 100 + i * 7 % 60).Dano("b1", 90 + i * 11 % 70).Dano("b2", 80 + i * 13 % 50)
            .Kill(10 + i, "eu", "b1")
            .Kill(20 + i, "b2", "eu")));
}
