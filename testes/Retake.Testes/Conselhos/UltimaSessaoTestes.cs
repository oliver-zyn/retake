using Retake.Analise;
using Retake.Analise.Conselhos;
using Retake.Testes.Analise;

namespace Retake.Testes.Conselhos;

/// <summary>As partidas que abrem o relatório.</summary>
public class UltimaSessaoTestes
{
    private static readonly DateTimeOffset Noite = new(2026, 1, 10, 23, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Sao_as_ranked_desde_a_ultima_pausa_de_uma_hora()
    {
        var sessao = Ultima(
            Partida("Haven", Noite.AddHours(-3)),
            Partida("Bind", Noite),
            Partida("Lotus", Noite.AddMinutes(45)),
            Partida("Split", Noite.AddMinutes(90)));

        Assert.Equal(["Bind", "Lotus", "Split"], sessao.Partidas.Select(p => p.Mapa));
    }

    [Fact]
    public void A_de_outro_modo_nao_aparece_mas_segura_a_sessao()
    {
        // Sem a partida do meio, seriam 85 minutos parado e outra sessão
        var sessao = Ultima(
            Partida("Bind", Noite),
            Partida("Haven", Noite.AddMinutes(45)).ForaDaRanked(),
            Partida("Lotus", Noite.AddMinutes(125)));

        Assert.Equal(["Bind", "Lotus"], sessao.Partidas.Select(p => p.Mapa));
    }

    [Fact]
    public void Sessao_nova_so_de_outro_modo_nao_junta_as_ranked_das_duas()
    {
        var sessao = Ultima(
            Partida("Bind", Noite.AddDays(-2)),
            Partida("Haven", Noite.AddDays(-1)).ForaDaRanked(),
            Partida("Split", Noite.AddDays(-1).AddMinutes(45)),
            Partida("Haven", Noite).ForaDaRanked());

        Assert.Equal("Split", Assert.Single(sessao.Partidas).Mapa);
    }

    [Fact]
    public void Cada_round_diz_quem_ganhou_e_de_que_lado_com_a_troca_e_a_prorrogacao()
    {
        var partida = Partida("Bind", Noite)
            .Rounds(5, Time.Red).Rounds(7, Time.Blue).Rounds(7, Time.Red).Rounds(5, Time.Blue).Rounds(2, Time.Red);

        var dela = Assert.Single(Ultima(partida).Partidas);

        Assert.Equal((14, 12), (dela.Ganhos, dela.Perdidos));
        Assert.Equal("GGGGGPPPPPPPGGGGGGGPPPPPGG", string.Concat(dela.Rounds.Select(r => r.Ganhou ? 'G' : 'P')));
        Assert.Equal("AAAAAAAAAAAADDDDDDDDDDDDAD", string.Concat(dela.Rounds.Select(r => r.Lado.ToString()[0])));
    }

    [Theory]
    [InlineData(Time.Red, ResultadoDaPartida.Vitoria)]
    [InlineData(Time.Blue, ResultadoDaPartida.Derrota)]
    [InlineData(null, ResultadoDaPartida.Empate)]
    public void O_resultado_e_o_da_partida_e_nao_o_do_placar(Time? vencedor, ResultadoDaPartida esperado)
    {
        // Quem está na frente também pode se render
        var partida = Partida("Bind", Noite).Rounds(8, Time.Red).Rounds(5, Time.Blue).VencidaPor(vencedor);

        var dela = Assert.Single(Ultima(partida).Partidas);

        Assert.Equal((esperado, 8, 5, 13), (dela.Resultado, dela.Ganhos, dela.Perdidos, dela.Rounds.Count));
    }

    [Fact]
    public void Diz_o_agente_e_a_hora_de_quem_joga()
    {
        var sessao = Ultima(Partida("Bind", Noite).Agente("eu", "Veto"), Partida("Lotus", Noite.AddMinutes(45)).Agente("eu", null));

        Assert.Equal(["Veto", null], sessao.Partidas.Select(p => p.Agente));
        Assert.Equal((new DateTime(2026, 1, 10, 20, 0, 0), TimeSpan.FromHours(-3)), (sessao.Em.DateTime, sessao.Em.Offset));
    }

    [Fact]
    public void O_relatorio_traz_a_sessao_do_historico_inteiro()
    {
        var historico = Simulador.Historico(semente: 1, partidas: 200, Relatorios.FrioNaPrimeira);
        var relatorio = Relatorios.De(semente: 1, partidas: 200, Relatorios.FrioNaPrimeira);
        var primeira = historico.Partidas.Index().Last(p => p.Item.PosicaoNaSessao == 1).Index;
        var ultimas = historico.Partidas.Skip(primeira);

        Assert.Equal(ultimas.Select(p => p.Mapa), relatorio.UltimaSessao.Partidas.Select(p => p.Mapa));
        Assert.All(relatorio.UltimaSessao.Partidas, p => Assert.Equal(p.Rounds.Count, p.Ganhos + p.Perdidos));
    }

    private static PartidaFabricada Partida(string mapa, DateTimeOffset inicio) => new PartidaFabricada().No(mapa).Em(inicio);

    private static UltimaSessao Ultima(params PartidaFabricada[] partidas) => Resumos.DaUltimaSessao(
        Contas.Historico([.. partidas]), TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"));
}
