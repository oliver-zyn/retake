using Retake.Analise;
using static Retake.Testes.Analise.Contas;

namespace Retake.Testes.Analise;

public class RecortesTestes
{
    private static readonly DateTimeOffset Noite = new(2026, 1, 10, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Sessao_nova_comeca_com_60_minutos_parado_contados_do_fim_da_anterior()
    {
        var historico = Historico(
            new PartidaFabricada().Em(Noite, minutos: 40).Round(Time.Red),
            new PartidaFabricada().Em(Noite.AddMinutes(40 + 59), minutos: 40).Round(Time.Red),
            new PartidaFabricada().Em(Noite.AddMinutes(40 + 59 + 40 + 60), minutos: 40).Round(Time.Red));

        Assert.Equal([1, 2, 1], historico.Partidas.Select(p => p.PosicaoNaSessao));
    }

    [Fact]
    public void Partida_de_outro_modo_tambem_faz_parte_da_sessao()
    {
        var historico = Historico(
            new PartidaFabricada().Em(Noite, minutos: 40).Round(Time.Red),
            new PartidaFabricada().Em(Noite.AddMinutes(50), minutos: 40).ForaDaRanked().Round(Time.Red),
            new PartidaFabricada().Em(Noite.AddMinutes(100), minutos: 40).Round(Time.Red));

        Assert.Equal([1, 3], historico.Partidas.Select(p => p.PosicaoNaSessao));
    }

    [Fact]
    public void Da_quarta_partida_em_diante_a_sessao_e_um_recorte_so()
    {
        var partidas = Enumerable.Range(0, 6)
            .Select(i => new PartidaFabricada().Em(Noite.AddMinutes(45 * i), minutos: 40).Round(Time.Red))
            .ToArray();

        var resultado = Historico(partidas).Analisar();

        Assert.Equal(1, resultado.Medicao(Metricas.Adr, Recorte.NaSessao(1))!.Partidas);
        Assert.Equal(3, resultado.Medicao(Metricas.Adr, Recorte.NaSessao(4))!.Partidas);
        Assert.Equal(Recorte.NaSessao(4), Recorte.NaSessao(5));
    }

    [Fact]
    public void Placar_e_o_de_antes_do_round_visto_por_cada_jogador()
    {
        // Rounds com 0, 1, 2, 3 e 4 de vantagem para o Red
        var resultado = Historico(new PartidaFabricada()
            .Rounds(5, Time.Red, r => r.Dano("eu", 100).Dano("b1", 50))).Analisar();

        var perto = resultado.Medicao(Metricas.Adr, Recorte.PlacarPerto)!;
        var ganhando = resultado.Medicao(Metricas.Adr, Recorte.GanhandoPorTres)!;

        Assert.Equal((3, 2), (perto.Amostra, ganhando.Amostra));
        Assert.Null(resultado.Medicao(Metricas.Adr, Recorte.PerdendoPorTres));
        // Ganhando por três só há os quatro aliados dele
        Assert.Equal((0, 8), (ganhando.ContraAPartida!.Referencia, ganhando.ContraAPartida.AmostraDaReferencia));
    }

    [Theory]
    [InlineData(2, 0)]
    [InlineData(3, 1)]
    [InlineData(4, 2)]
    public void Perdendo_por_tres_comeca_com_tres_de_desvantagem(int derrotas, double esperados)
    {
        var resultado = Historico(new PartidaFabricada().Rounds(derrotas + 1, Time.Blue)).Analisar();

        Assert.Equal(esperados, resultado.Medicao(Metricas.Adr, Recorte.PerdendoPorTres)?.Amostra ?? 0);
    }

    [Fact]
    public void Mapa_e_lado_comparam_com_os_nove_quando_estavam_naquele_lado()
    {
        var resultado = Historico(new PartidaFabricada().No("Bind")
            .Rounds(12, Time.Red, r => r.Dano("eu", 100).Dano("b1", 90))
            .Rounds(12, Time.Red, r => r.Dano("b1", 45))).Analisar();

        var ataque = resultado.Medicao(Metricas.Adr, Recorte.NoMapa("Bind", Lado.Ataque))!;

        Assert.Equal(100, ataque.Valor);
        // Quatro aliados e cinco adversários com 12 rounds de ataque cada; b1 fez 45 em todos os dele
        Assert.Equal((5, 108), (ataque.ContraAPartida!.Referencia, ataque.ContraAPartida.AmostraDaReferencia));
    }
}
