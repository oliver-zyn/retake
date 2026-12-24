using Retake.Analise;
using static Retake.Testes.Analise.Contas;

namespace Retake.Testes.Analise;

public class SaldoTestes
{
    private const int Casas = 10;

    [Fact]
    public void Chance_mistura_o_que_se_viu_com_o_palpite()
    {
        var chances = Historico(new PartidaFabricada().Round(Time.Red)).Chances;

        // 5x5: o palpite é 1 / (1 + e^0,1) = 0,47502 e pesa 12 rounds; o ataque venceu o único visto
        Assert.Equal((1 + 12 * 0.4750208) / 13, chances.Chance(Lado.Ataque, new Estado(5, 5, false)), 6);
        // 5x4 nunca apareceu: só o palpite, 1 / (1 + e^-0,65), ou 1 / (1 + e^-1,85) com a spike plantada
        Assert.Equal(0.6570105, chances.Chance(Lado.Ataque, new Estado(5, 4, false)), 6);
        Assert.Equal(0.8641271, chances.Chance(Lado.Ataque, new Estado(5, 4, true)), 6);
    }

    [Fact]
    public void Tabela_nao_aprende_com_o_que_veio_depois_do_round_decidido()
    {
        var com = Historico(new PartidaFabricada().Round(Time.Blue, r => r.Plant(30).Defuse(50).Kill(51, "eu", "b1")));
        var sem = Historico(new PartidaFabricada().Round(Time.Blue, r => r.Plant(30).Defuse(50)));
        var depois = new Estado(5, 4, true);

        Assert.Equal(sem.Chances.Chance(Lado.Ataque, depois), com.Chances.Chance(Lado.Ataque, depois));
    }

    [Fact]
    public void Chances_dos_dois_lados_somam_um_e_estado_decidido_nao_depende_de_amostra()
    {
        var chances = Historico(new PartidaFabricada().Round(Time.Red)).Chances;
        var disputado = new Estado(3, 2, true);

        Assert.Equal(1, chances.Chance(Lado.Ataque, disputado) + chances.Chance(Lado.Defesa, disputado), Casas);
        Assert.Equal(1, chances.Chance(Lado.Ataque, new Estado(1, 0, false)));
        Assert.Equal(0, chances.Chance(Lado.Ataque, new Estado(0, 1, false)));
        Assert.InRange(chances.Chance(Lado.Ataque, new Estado(0, 1, true)), 0.01, 0.99);
    }

    [Fact]
    public void Saldo_e_a_mudanca_na_chance_que_as_kills_e_a_morte_causaram()
    {
        var historico = Historico(new PartidaFabricada().Round(Time.Red, r => r
            .Kill(10, "eu", "b1")
            .Kill(20, "r2", "b2")
            .Kill(30, "b3", "eu")));
        double Chance(int ataque, int defesa) => historico.Chances.Chance(Lado.Ataque, new Estado(ataque, defesa, false));

        var esperado = Chance(5, 4) - Chance(5, 5) + (Chance(4, 3) - Chance(5, 3));

        Assert.Equal(esperado, historico.Analisar().Medicao(Metricas.Saldo, Recorte.Geral)!.Valor, Casas);
    }

    [Fact]
    public void Na_defesa_a_mesma_kill_vale_o_que_tirou_do_ataque()
    {
        var historico = Historico(new PartidaFabricada()
            .Rounds(12, Time.Red)
            .Round(Time.Red, r => r.Kill(10, "eu", "b1")));
        double Chance(int ataque) => historico.Chances.Chance(Lado.Ataque, new Estado(ataque, 5, false));

        var saldo = historico.Analisar().Medicao(Metricas.Saldo, Recorte.Defesa)!;

        Assert.Equal(Chance(5) - Chance(4), saldo.Valor, Casas);
    }

    public static TheoryData<string, Action<RoundFabricado>> KillsComORoundDecidido => new()
    {
        { "depois do defuse", r => r.Plant(30).Defuse(50).Kill(50.5, "eu", "b1") },
        { "depois da explosão", r => r.Plant(30).Kill(75.5, "eu", "b1") },
        { "depois do tempo", r => r.Kill(100.5, "eu", "b1") },
    };

    [Theory]
    [MemberData(nameof(KillsComORoundDecidido), DisableDiscoveryEnumeration = true)]
    public void Kill_com_o_round_decidido_conta_no_KD_mas_nao_no_saldo(string caso, Action<RoundFabricado> round)
    {
        Assert.True(NoRound(Metricas.Kills, round)!.Valor == 1, caso);
        Assert.True(NoRound(Metricas.Saldo, round)!.Valor == 0, caso);
    }

    [Fact]
    public void Kill_no_ultimo_instante_do_pos_plant_ainda_vale()
    {
        Assert.True(NoRound(Metricas.Saldo, r => r.Plant(30).Kill(75, "eu", "b1"))!.Valor > 0);
    }

    [Fact]
    public void Defesa_que_morre_na_explosao_nao_perde_saldo_no_retake()
    {
        var retake = NaDefesa(Metricas.SaldoNoRetake, r => r.Plant(30).Suicidio(75.6, "eu"), vencedor: Time.Blue)!;

        Assert.Equal(0, retake.Valor);
    }

    [Fact]
    public void Pos_plant_so_soma_o_que_veio_depois_do_plant()
    {
        var historico = Historico(new PartidaFabricada().Round(Time.Red, r => r
            .Kill(10, "eu", "b1")
            .Plant(30)
            .Kill(40, "eu", "b2")));
        double Chance(int defesa) => historico.Chances.Chance(Lado.Ataque, new Estado(5, defesa, true));
        var resultado = historico.Analisar();

        Assert.Equal(Chance(3) - Chance(4), resultado.Medicao(Metricas.SaldoNoPosPlant, Recorte.Geral)!.Valor, Casas);
        Assert.Null(resultado.Medicao(Metricas.SaldoNoRetake, Recorte.Geral));
    }

    [Fact]
    public void Quem_morreu_antes_do_plant_nao_entra_no_pos_plant_nem_no_retake()
    {
        static void Round(RoundFabricado r) => r.Kill(10, "b1", "eu").Plant(30);

        Assert.Null(NoRound(Metricas.SaldoNoPosPlant, Round));
        Assert.Null(NaDefesa(Metricas.SaldoNoRetake, Round));
    }

    [Theory]
    [InlineData(Time.Red, 1)]
    [InlineData(Time.Blue, 0)]
    public void Clutch_desconta_a_chance_de_quando_ele_ficou_sozinho(Time vencedor, double resultado)
    {
        var historico = Historico(new PartidaFabricada().Round(vencedor, r => r
            .Kill(5, "r2", "b1").Kill(6, "r2", "b2").Kill(7, "r2", "b3")
            .Kill(10, "b4", "r2").Kill(11, "b4", "r3").Kill(12, "b4", "r4").Kill(13, "b4", "r5")));
        var chance = historico.Chances.Chance(Lado.Ataque, new Estado(1, 2, false));

        var clutch = historico.Analisar().Medicao(Metricas.Clutch, Recorte.Geral)!;

        Assert.Equal(resultado - chance, clutch.Valor, Casas);
        Assert.Equal(1, clutch.Amostra);
    }

    public static TheoryData<string, Action<RoundFabricado>> SozinhoSemClutch => new()
    {
        {
            "os aliados morreram na explosão",
            r => r.Plant(30).Suicidio(75.5, "r2").Suicidio(75.5, "r3").Suicidio(75.5, "r4").Suicidio(75.5, "r5")
        },
        {
            "não havia mais inimigo",
            r => r
                .Kill(1, "eu", "b1").Kill(2, "eu", "b2").Kill(3, "eu", "b3").Kill(4, "r2", "r3").Kill(5, "r2", "r4")
                .Kill(6, "eu", "b4").Kill(7, "eu", "b5").Suicidio(8, "r5").Suicidio(9, "r2")
        },
    };

    [Theory]
    [MemberData(nameof(SozinhoSemClutch), DisableDiscoveryEnumeration = true)]
    public void Ficar_sozinho_com_o_round_decidido_nao_e_clutch(string caso, Action<RoundFabricado> round)
    {
        Assert.True(NoRound(Metricas.Clutch, round) is null, caso);
    }

    [Fact]
    public void So_ha_clutch_para_quem_sobrou()
    {
        var clutch = NoRound(Metricas.Clutch, r => r
            .Kill(10, "b4", "r2").Kill(11, "b4", "r3").Kill(12, "b4", "r4").Kill(13, "b4", "eu"));

        Assert.Null(clutch);
    }
}
