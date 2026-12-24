using Retake.Analise;
using static Retake.Testes.Analise.Contas;

namespace Retake.Testes.Analise;

public class CasosDificeisTestes
{
    [Fact]
    public void Morrer_de_novo_depois_de_reviver_conta_uma_morte_so()
    {
        var historico = Historico(new PartidaFabricada().Round(Time.Red, r => r
            .Kill(10, "eu", "b1").Revive("b1")
            .Kill(20, "eu", "b1")
            .Kill(30, "eu", "b2")));
        double Chance(int defesa) => historico.Chances.Chance(Lado.Ataque, new Estado(5, defesa, false));
        var resultado = historico.Analisar();

        // b1 e b2: duas mortes, e o round termina em 5x3
        Assert.Equal(2, resultado.Medicao(Metricas.Kills, Recorte.Geral)!.Valor);
        Assert.Equal(Chance(3) - Chance(5), resultado.Medicao(Metricas.Saldo, Recorte.Geral)!.Valor, 10);
    }

    [Fact]
    public void Trade_em_quem_ja_tinha_revivido_conta()
    {
        static void Morrer(RoundFabricado r) => r
            .Kill(5, "r3", "b1").Revive("b1").Kill(20, "b1", "eu").Kill(22, "r2", "b1");
        static void Tradar(RoundFabricado r) => r
            .Kill(5, "r3", "b1").Revive("b1").Kill(20, "b1", "r2").Kill(22, "eu", "b1");

        Assert.Equal(1, NoRound(Metricas.TradeRecebido, Morrer)!.Valor);
        Assert.Equal(1, NoRound(Metricas.Kast, Morrer)!.Valor);
        Assert.Equal(1, NoRound(Metricas.TradeFeito, Tradar)!.Valor);
    }

    [Fact]
    public void Kills_fora_de_ordem_sao_postas_em_ordem()
    {
        static void Round(RoundFabricado r) => r.Kill(20, "b2", "eu").Kill(10, "eu", "b1");

        Assert.Equal(1, NoRound(Metricas.FirstBlood, Round)!.Valor);
        Assert.Equal(0, NoRound(Metricas.FirstDeath, Round)!.Valor);
    }

    [Fact]
    public void Suicidio_custa_saldo_mas_nao_e_duelo_nem_FD_nem_morte_que_pedia_trade()
    {
        static void Round(RoundFabricado r) => r.Suicidio(10, "eu").Kill(20, "r2", "b1");

        Assert.Equal(1, NoRound(Metricas.Mortes, Round)!.Valor);
        Assert.True(NoRound(Metricas.Saldo, Round)!.Valor < 0);
        Assert.Equal(0, NoRound(Metricas.Kills, Round)!.Valor);
        Assert.Equal(0, NoRound(Metricas.FirstDeath, Round)!.Valor);
        Assert.Null(NoRound(Metricas.TradeRecebido, Round));
        Assert.Null(NoRound(Metricas.MorteIsolada, Round));
        Assert.Null(NoRound(Metricas.DueloPerto, Round));
    }

    [Fact]
    public void Kill_de_time_nao_e_kill_nem_FB_nem_ganho_de_saldo()
    {
        static void Round(RoundFabricado r) => r.Kill(10, "eu", "r2").Kill(20, "r3", "b1");

        Assert.Equal(0, NoRound(Metricas.Kills, Round)!.Valor);
        Assert.Equal(0, NoRound(Metricas.FirstBlood, Round)!.Valor);
        Assert.Equal(0, NoRound(Metricas.Saldo, Round)!.Valor);
        Assert.Null(NoRound(Metricas.TradeFeito, Round));
    }

    [Fact]
    public void Kill_sem_autor_conhecido_conta_so_como_morte()
    {
        static void Round(RoundFabricado r) => r.Kill(10, null, "eu").Kill(11, "de-fora", "r2");

        Assert.Equal(1, NoRound(Metricas.Mortes, Round)!.Valor);
        Assert.Equal(0, NoRound(Metricas.FirstDeath, Round)!.Valor);
        Assert.Null(NoRound(Metricas.TradeRecebido, Round));
    }

    [Fact]
    public void Round_em_que_ele_ficou_AFK_sai_da_conta_dele_e_fica_na_dos_outros()
    {
        var resultado = Historico(new PartidaFabricada()
            .Round(Time.Red, r => r.Dano("eu", 100))
            .Round(Time.Blue, r => r.Afk("eu").Dano("r2", 90))).Analisar();

        var adr = resultado.Medicao(Metricas.Adr, Recorte.Geral)!;

        Assert.Equal((100, 1), (adr.Valor, adr.Amostra));
        Assert.Equal((5, 18), (adr.ContraAPartida!.Referencia, adr.ContraAPartida.AmostraDaReferencia));
    }

    [Fact]
    public void Habilidades_se_dividem_so_pelos_rounds_sem_AFK()
    {
        var resultado = Historico(new PartidaFabricada()
            .Habilidades("eu", 6)
            .Rounds(3, Time.Red)
            .Round(Time.Red, r => r.Afk("eu"))).Analisar();

        Assert.Equal(2, resultado.Medicao(Metricas.Habilidades, Recorte.Geral)!.Valor);
    }

    [Fact]
    public void Lado_troca_no_intervalo_e_a_cada_round_na_prorrogacao()
    {
        var resultado = Historico(new PartidaFabricada().Rounds(28, Time.Red)).Analisar();

        // 12 no ataque, 12 na defesa e dois de cada na prorrogação
        Assert.Equal(14, resultado.Medicao(Metricas.Adr, Recorte.Ataque)!.Amostra);
        Assert.Equal(14, resultado.Medicao(Metricas.Adr, Recorte.Defesa)!.Amostra);
        Assert.Equal(2, resultado.Medicao(Metricas.Adr, Recorte.Pistol)!.Amostra);
    }

    [Fact]
    public void Agente_desconhecido_fica_fora_da_regua_por_funcao_sem_derrubar_nada()
    {
        var partidas = Enumerable.Range(0, 12)
            .Select(i => new PartidaFabricada().ComId($"{i}").Agente("eu", "Agente Novo").Round(Time.Red))
            .ToArray();

        var adr = Historico(partidas).Analisar().Medicao(Metricas.Adr, Recorte.ComAgente("Agente Novo"))!;

        Assert.NotNull(adr.ContraAPartida);
        Assert.Null(adr.ContraOAgente);
    }

    [Fact]
    public void Agente_nulo_nao_vira_recorte()
    {
        var resultado = Historico(new PartidaFabricada().Agente("eu", null).Round(Time.Red)).Analisar();

        Assert.NotNull(resultado.Medicao(Metricas.Adr, Recorte.Geral));
        Assert.DoesNotContain(resultado.Medicoes, m => m.Recorte.Dimensao == Dimensao.Agente);
    }

    [Fact]
    public void Compra_sem_valor_sai_das_metricas_de_economia()
    {
        static void Round(RoundFabricado r) => r.Compra("eu", null).Kill(10, "eu", "b1");

        Assert.Null(NoRound(Metricas.CompraFraca, Round));
        Assert.Null(NoRound(Metricas.KillsEmEco, Round));
        Assert.Null(NoRound(Metricas.KillsEmFullBuy, Round));
    }

    [Fact]
    public void Partida_sem_o_jogador_repetida_ou_de_outro_modo_e_ignorada()
    {
        var historico = Historico(
            new PartidaFabricada().ComId("a").Round(Time.Red),
            new PartidaFabricada().ComId("a").Round(Time.Red),
            new PartidaFabricada().ComId("b").SemMim().Round(Time.Red),
            new PartidaFabricada().ComId("c").ForaDaRanked().Round(Time.Red));

        Assert.Single(historico.Partidas);
        Assert.Equal(1, historico.Analisar().Rounds);
    }

    [Fact]
    public void Uma_partida_so_tem_valor_e_diferenca_mas_nao_tem_margem_nem_resto()
    {
        var resultado = Historico(new PartidaFabricada()
            .Rounds(13, Time.Red, r => r.Dano("eu", 180).Kill(10, "eu", "b1"))).Analisar();

        var adr = resultado.Medicao(Metricas.Adr, Recorte.Geral)!;

        Assert.Equal(180, adr.ContraAPartida!.Diferenca);
        Assert.Null(adr.ContraAPartida.Margem);
        Assert.Null(adr.ContraOAgente);
        Assert.Null(resultado.Medicao(Metricas.Adr, Recorte.NaSessao(1))!.ContraSiMesmo);
    }

    [Fact]
    public void Sem_nenhuma_partida_o_resultado_e_vazio()
    {
        var resultado = Historico().Analisar();

        Assert.Equal(0, resultado.Partidas);
        Assert.Empty(resultado.Medicoes);
    }

    [Fact]
    public void Plant_que_terminou_depois_do_tempo_nao_valeu()
    {
        static void Round(RoundFabricado r) => r.Plant(100.01).Kill(101, "b1", "eu");

        Assert.Null(NoRound(Metricas.SaldoNoPosPlant, Round, vencedor: Time.Blue));
        Assert.Equal(0, NoRound(Metricas.Saldo, Round, vencedor: Time.Blue)!.Valor);
    }

    [Fact]
    public void Id_de_jogador_nao_aparece_quando_se_imprime()
    {
        var partida = new PartidaFabricada().Round(Time.Red, r => r.Kill(10, "eu", "b1")).Montar();

        Assert.DoesNotContain("b1", partida.Rounds[0].Kills[0].ToString());
        Assert.DoesNotContain("eu", partida.Jogadores[0].ToString());
    }
}
