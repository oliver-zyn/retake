using Retake.Analise;
using static Retake.Testes.Analise.Contas;

namespace Retake.Testes.Analise;

public class MetricasTestes
{
    private const int CasasDeMetros = 6;

    [Fact]
    public void FB_e_de_quem_fez_a_primeira_kill_e_FD_de_quem_morreu_nela()
    {
        var historico = Historico(new PartidaFabricada()
            .Round(Time.Red, r => r.Kill(10, "eu", "b1").Kill(12, "b2", "eu"))
            .Round(Time.Blue, r => r.Kill(10, "b1", "eu"))
            .Round(Time.Red, r => r.Kill(10, "r2", "b1").Kill(20, "eu", "b2")));
        var resultado = historico.Analisar();

        Assert.Equal(1 / 3.0, resultado.Medicao(Metricas.FirstBlood, Recorte.Geral)!.Valor);
        Assert.Equal(1 / 3.0, resultado.Medicao(Metricas.FirstDeath, Recorte.Geral)!.Valor);
    }

    [Fact]
    public void Duelo_de_abertura_so_conta_os_rounds_em_que_ele_participou_da_abertura()
    {
        var historico = Historico(new PartidaFabricada()
            .Round(Time.Red, r => r.Kill(10, "eu", "b1"))
            .Round(Time.Blue, r => r.Kill(10, "b1", "eu"))
            .Round(Time.Red, r => r.Kill(10, "r2", "b1")));

        var duelo = historico.Analisar().Medicao(Metricas.DueloDeAbertura, Recorte.Geral)!;

        Assert.Equal(0.5, duelo.Valor);
        Assert.Equal(2, duelo.Amostra);
    }

    [Fact]
    public void Kills_e_mortes_sao_por_round()
    {
        var resultado = Historico(new PartidaFabricada()
            .Round(Time.Red, r => r.Kill(10, "eu", "b1").Kill(20, "eu", "b2").Kill(30, "eu", "b3"))
            .Round(Time.Blue, r => r.Kill(10, "b1", "eu"))).Analisar();

        Assert.Equal(1.5, resultado.Medicao(Metricas.Kills, Recorte.Geral)!.Valor);
        Assert.Equal(0.5, resultado.Medicao(Metricas.Mortes, Recorte.Geral)!.Valor);
    }

    [Fact]
    public void ACS_e_o_score_medio_por_round()
    {
        var resultado = Historico(new PartidaFabricada()
            .Round(Time.Red, r => r.Score("eu", 300).Score("b1", 90))
            .Round(Time.Red, r => r.Score("eu", 150))).Analisar();

        var acs = resultado.Medicao(Metricas.Acs, Recorte.Geral)!;

        Assert.Equal((225, 5), (acs.Valor, acs.ContraAPartida!.Referencia));
    }

    [Fact]
    public void KD_divide_todas_as_kills_pelas_mortes_inclusive_as_de_rounds_em_que_ele_nao_morreu()
    {
        var resultado = Historico(new PartidaFabricada()
            .Round(Time.Red, r => r.Kill(10, "eu", "b1").Kill(20, "eu", "b2"))
            .Round(Time.Red, r => r.Kill(10, "eu", "b1").Kill(20, "b2", "eu"))
            .Round(Time.Blue, r => r.Kill(10, "b1", "eu"))).Analisar();

        Assert.Equal(1.5, resultado.Medicao(Metricas.KillsPorMorte, Recorte.Geral)!.Valor);
    }

    [Fact]
    public void Saldo_de_abertura_e_FB_menos_FD()
    {
        var historico = Historico(new PartidaFabricada()
            .Rounds(3, Time.Red, r => r.Kill(10, "eu", "b1"))
            .Round(Time.Blue, r => r.Kill(10, "b1", "eu"))
            .Round(Time.Red, r => r.Kill(10, "r2", "b1")));

        Assert.Equal(0.4, historico.Analisar().Medicao(Metricas.SaldoDeAbertura, Recorte.Geral)!.Valor);
    }

    [Fact]
    public void HS_por_arma_conta_so_os_tiros_em_quem_ele_matou_com_ela()
    {
        // Todos os tiros do round contam no HS% geral; por arma, só os que acertaram quem morreu, pela arma da kill
        var resultado = Historico(new PartidaFabricada()
            .Round(Time.Red, r => r.Arma("eu", "Vandal").Tiros("eu", 9, 40)
                .Kill(10, "eu", "b1", arma: "Vandal", tiros: (1, 2))
                .Kill(12, "eu", "b2", arma: "Sheriff", tiros: (1, 1))
                .Kill(14, "r2", "b3", arma: "Vandal", tiros: (5, 5)))
            .Round(Time.Red, r => r.Arma("eu", "Phantom").Tiros("eu", 0, 9)
                .Kill(10, "eu", "b1", arma: "Vandal", tiros: (1, 3))
                .Kill(12, "eu", "b2", tiros: (0, 7))
                .Kill(14, "eu", "r3", arma: "Vandal", tiros: (4, 4)))).Analisar();

        Assert.Equal((0.4, 5), NaArma("Vandal"));
        Assert.Equal((1, 1), NaArma("Sheriff"));
        Assert.Null(resultado.Medicao(Metricas.HeadshotsPorArma["Phantom"], Recorte.Geral));
        Assert.Equal(9 / 49.0, resultado.Medicao(Metricas.Headshots, Recorte.Geral)!.Valor);
        Assert.Equal(["Vandal", "Phantom", "Guardian", "Sheriff"], Metricas.HeadshotsPorArma.Keys);

        (double, double) NaArma(string arma)
        {
            var medicao = resultado.Medicao(Metricas.HeadshotsPorArma[arma], Recorte.Geral)!;
            return (medicao.Valor, medicao.Amostra);
        }
    }

    [Fact]
    public void Duelo_por_arma_so_conta_contra_arma_forte_e_com_a_arma_da_compra()
    {
        var historico = Historico(new PartidaFabricada()
            // Vale: matou um de Phantom com a Vandal da compra, e morreu para um Operator
            .Round(Time.Red, r => r.Arma("eu", "Vandal").Arma("b1", "Phantom").Arma("b2", "Operator")
                .Kill(10, "eu", "b1", arma: "Vandal")
                .Kill(12, "b2", "eu", arma: "Operator"))
            // Contra pistola, dos dois lados
            .Round(Time.Red, r => r.Arma("eu", "Vandal").Arma("b1", "Ghost").Arma("b2", "Ghost")
                .Kill(10, "eu", "b1", arma: "Vandal")
                .Kill(12, "b2", "eu", arma: "Ghost"))
            // Matou também com outra: não dá para saber com qual morreu
            .Round(Time.Red, r => r.Arma("eu", "Vandal").Arma("b1", "Phantom").Arma("b2", "Phantom").Arma("b3", "Vandal")
                .Kill(10, "eu", "b1", arma: "Vandal")
                .Kill(12, "eu", "b2", arma: "Phantom")
                .Kill(14, "b3", "eu", arma: "Vandal"))
            // A kill sem arma é de habilidade: nem conta, nem tira o round
            .Round(Time.Red, r => r.Arma("eu", "Vandal").Arma("b1", "Phantom").Arma("b2", "Phantom")
                .Kill(10, "eu", "b1")
                .Kill(12, "eu", "b2", arma: "Vandal"))
            // Fogo amigo, dos dois lados
            .Round(Time.Red, r => r.Arma("eu", "Vandal").Arma("r2", "Phantom").Arma("r3", "Phantom")
                .Kill(10, "eu", "r2", arma: "Vandal")
                .Kill(12, "r3", "eu", arma: "Phantom")));

        var vandal = historico.SerieDe(Metricas.DuelosPorArma["Vandal"], Recorte.Geral)!.Jogador[0];

        Assert.Equal(new Razao(2, 3), vandal);
    }

    [Fact]
    public void ADR_e_o_dano_medio_por_round()
    {
        var resultado = Historico(new PartidaFabricada()
            .Round(Time.Red, r => r.Dano("eu", 200).Dano("b1", 90))
            .Round(Time.Red, r => r.Dano("eu", 100))).Analisar();

        var adr = resultado.Medicao(Metricas.Adr, Recorte.Geral)!;

        Assert.Equal(150, adr.Valor);
        Assert.Equal(5, adr.ContraAPartida!.Referencia);
    }

    [Fact]
    public void HS_divide_os_tiros_na_cabeca_pelos_tiros_acertados_e_nao_pelos_rounds()
    {
        var resultado = Historico(new PartidaFabricada()
            .Round(Time.Red, r => r.Tiros("eu", naCabeca: 1, acertados: 1))
            .Round(Time.Red, r => r.Tiros("eu", naCabeca: 0, acertados: 3))
            .Round(Time.Red)).Analisar();

        var headshots = resultado.Medicao(Metricas.Headshots, Recorte.Geral)!;

        Assert.Equal(0.25, headshots.Valor);
        Assert.Equal(4, headshots.Amostra);
    }

    public static TheoryData<string, Action<RoundFabricado>, double> RoundsDoKast => new()
    {
        { "matou", r => r.Kill(10, "eu", "b1").Kill(20, "b2", "eu"), 1 },
        { "deu assistência", r => r.Kill(10, "r2", "b1", assistencia: "eu").Kill(20, "b2", "eu"), 1 },
        { "sobreviveu", r => r.Kill(10, "b1", "r2"), 1 },
        { "recebeu trade", r => r.Kill(10, "b1", "eu").Kill(12, "r2", "b1"), 1 },
        { "só morreu", r => r.Kill(10, "b1", "eu"), 0 },
        { "se matou", r => r.Suicidio(10, "eu"), 0 },
        { "quem o matou se matou", r => r.Kill(10, "b1", "eu").Suicidio(12, "b1"), 0 },
    };

    [Theory]
    [MemberData(nameof(RoundsDoKast), DisableDiscoveryEnumeration = true)]
    public void KAST_conta_kill_assistencia_sobrevivencia_e_trade(
        string caso,
        Action<RoundFabricado> round,
        double esperado)
    {
        Assert.True(esperado == NoRound(Metricas.Kast, round)!.Valor, caso);
    }

    [Theory]
    [InlineData(15.000, 1)]
    [InlineData(15.001, 0)]
    public void Trade_vale_ate_cinco_segundos_depois_da_morte(double segundoDoTrade, double esperado)
    {
        void Round(RoundFabricado r) => r.Kill(10, "b1", "eu").Kill(segundoDoTrade, "r2", "b1");
        void RoundDoAliado(RoundFabricado r) => r.Kill(10, "b1", "r2").Kill(segundoDoTrade, "eu", "b1");

        Assert.Equal(esperado, NoRound(Metricas.TradeRecebido, Round)!.Valor);
        Assert.Equal(esperado, NoRound(Metricas.TradeFeito, RoundDoAliado)!.Valor);
    }

    [Fact]
    public void Trade_e_matar_quem_matou_e_nao_outro_inimigo()
    {
        Assert.Equal(0, NoRound(Metricas.TradeRecebido, r => r.Kill(10, "b1", "eu").Kill(12, "r2", "b2"))!.Valor);
        Assert.Equal(0, NoRound(Metricas.TradeFeito, r => r.Kill(10, "b1", "r2").Kill(12, "r3", "b1"))!.Valor);
    }

    [Fact]
    public void Matar_o_inimigo_antes_de_ele_matar_nao_e_trade()
    {
        // b1 cai aos 10 s e a habilidade dele ainda mata aos 11 s
        Assert.Equal(0, NoRound(Metricas.TradeRecebido, r => r.Kill(10, "r2", "b1").Kill(11, "b1", "eu"))!.Valor);
    }

    [Fact]
    public void Ultimo_vivo_nao_tem_quem_faca_o_trade()
    {
        var trade = NoRound(Metricas.TradeRecebido, r => r
            .Kill(10, "b1", "r2").Kill(11, "b1", "r3").Kill(12, "b1", "r4").Kill(13, "b1", "r5").Kill(14, "b1", "eu"));

        Assert.Null(trade);
    }

    [Theory]
    [InlineData(20, 1.0)]
    [InlineData(20.01, null)]
    public void Trade_feito_so_e_cobrado_de_quem_estava_a_ate_20_metros(double metros, double? esperado)
    {
        var trade = NoRound(Metricas.TradeFeito, r => r
            .Longe("eu", metros)
            .Kill(10, "b1", "r2")
            .Kill(12, "eu", "b1"));

        Assert.Equal(esperado, trade?.Valor);
    }

    [Theory]
    [InlineData(24.99, 0)]
    [InlineData(25, 1)]
    public void Morte_isolada_tem_o_aliado_mais_perto_a_25_metros_ou_mais(double metros, double esperado)
    {
        void Round(RoundFabricado r) => r
            .Longe("r2", metros).Longe("r3", 60).Longe("r4", 60).Longe("r5", 60)
            .Kill(10, "b1", "eu");

        Assert.Equal(esperado, NoRound(Metricas.MorteIsolada, Round)!.Valor);
        Assert.Equal(metros, NoRound(Metricas.DistanciaDoAliado, Round)!.Valor, CasasDeMetros);
    }

    [Fact]
    public void Sem_aliado_vivo_nao_ha_distancia_nem_morte_isolada()
    {
        void Round(RoundFabricado r) => r
            .Kill(10, "b1", "r2").Kill(11, "b1", "r3").Kill(12, "b1", "r4").Kill(13, "b1", "r5").Kill(14, "b1", "eu");

        Assert.Null(NoRound(Metricas.MorteIsolada, Round));
        Assert.Null(NoRound(Metricas.DistanciaDoAliado, Round));
    }

    [Fact]
    public void Duelos_se_separam_pela_distancia_entre_quem_matou_e_quem_morreu()
    {
        var resultado = Historico(new PartidaFabricada().Round(Time.Red, r => r
            .Longe("b1", 9.99).Kill(10, "eu", "b1")
            .Longe("b2", 10).Kill(20, "eu", "b2")
            .Longe("b3", 24.99).Kill(30, "eu", "b3")
            .Longe("b4", 25).Kill(40, "b4", "eu"))).Analisar();

        var perto = resultado.Medicao(Metricas.DueloPerto, Recorte.Geral)!;
        var medio = resultado.Medicao(Metricas.DueloMedio, Recorte.Geral)!;
        var longe = resultado.Medicao(Metricas.DueloLonge, Recorte.Geral)!;

        Assert.Equal((1, 1), (perto.Valor, perto.Amostra));
        Assert.Equal((1, 2), (medio.Valor, medio.Amostra));
        Assert.Equal((0, 1), (longe.Valor, longe.Amostra));
    }

    [Theory]
    [InlineData(2499, 1)]
    [InlineData(2500, 0)]
    public void Compra_fraca_so_e_cobrada_com_o_time_em_full_buy(int compra, double esperado)
    {
        Assert.Equal(esperado, NoRound(Metricas.CompraFraca, r => r.Compra("eu", compra))!.Valor);
        Assert.Null(NoRound(Metricas.CompraFraca, r => r.CompraDoTime(Time.Red, 3000).Compra("eu", compra)));
    }

    [Fact]
    public void Compra_fraca_olha_so_para_a_compra_dos_aliados()
    {
        // Com a dele, a média do time cairia para 3.120
        Assert.Equal(1, NoRound(Metricas.CompraFraca, r => r.Compra("eu", 0))!.Valor);
        Assert.Null(NoRound(Metricas.CompraFraca, r => r.CompraDoTime(Time.Red, 3400).Compra("eu", 9000)));
        Assert.NotNull(NoRound(Metricas.CompraFraca, r => r.CompraDoTime(Time.Blue, 0)));
    }

    [Theory]
    [InlineData(1999, 1.0)]
    [InlineData(2000, null)]
    public void Kills_em_eco_exigem_compra_abaixo_de_2000(int compra, double? esperado)
    {
        var kills = NoRound(Metricas.KillsEmEco, r => r.Compra("eu", compra).Kill(10, "eu", "b1"));

        Assert.Equal(esperado, kills?.Valor);
    }

    [Fact]
    public void Kills_em_full_buy_exigem_full_buy_dos_dois_lados()
    {
        static RoundFabricado Matar(RoundFabricado r) => r.Kill(10, "eu", "b1");

        Assert.Equal(1, NoRound(Metricas.KillsEmFullBuy, r => Matar(r))!.Valor);
        Assert.Null(NoRound(Metricas.KillsEmFullBuy, r => Matar(r).Compra("eu", 3499)));
        Assert.Null(NoRound(Metricas.KillsEmFullBuy, r => Matar(r).CompraDoTime(Time.Blue, 3400)));
    }

    [Fact]
    public void Habilidades_repartem_o_total_da_partida_e_nao_existem_por_lado()
    {
        var resultado = Historico(new PartidaFabricada().Habilidades("eu", 26).Rounds(13, Time.Red)).Analisar();

        Assert.Equal(2, resultado.Medicao(Metricas.Habilidades, Recorte.Geral)!.Valor);
        Assert.NotNull(resultado.Medicao(Metricas.Habilidades, Recorte.ComAgente("Sova")));
        Assert.Null(resultado.Medicao(Metricas.Habilidades, Recorte.Ataque));
        Assert.Null(resultado.Medicao(Metricas.Habilidades, Recorte.NoMapa("Haven", Lado.Ataque)));
        Assert.Null(resultado.Medicao(Metricas.Habilidades, Recorte.GanhandoPorTres));
        Assert.Null(resultado.Medicao(Metricas.Habilidades, Recorte.Pistol));
    }
}
