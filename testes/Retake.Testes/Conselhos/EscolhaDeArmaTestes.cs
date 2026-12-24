using Retake.Analise;
using Retake.Analise.Conselhos;
using Retake.Testes.Analise;
using static Retake.Testes.Conselhos.Sinteticas;

namespace Retake.Testes.Conselhos;

public class EscolhaDeArmaTestes
{
    [Fact]
    public void Vandal_melhor_vira_recomendacao()
    {
        var escolha = Escolher(partidas: 40, Duelos("Vandal", ganhos: 6, perdidos: 4), Duelos("Phantom", ganhos: 3, perdidos: 7));

        Assert.Equal(("Jogue de Vandal", "Vandal"), (escolha.Titulo, escolha.Recomendada));
        Assert.Equal("Contra arma forte, você ganha 60% dos duelos com a Vandal e 30% com a Phantom.", escolha.Frase);
        Assert.Equal(
            "A Vandal menos a Phantom fica entre +30,0 e +30,0 pontos. O zero fica de fora, e por isso dá para escolher.", escolha.Conta);
        Assert.Equal([("Vandal", 400, 60), ("Phantom", 400, 30)], escolha.Armas.Select(a => (a.Arma, a.Duelos, a.Taxa!.Value)));
    }

    [Fact]
    public void Phantom_melhor_tambem()
    {
        var escolha = Escolher(partidas: 40, Duelos("Vandal", ganhos: 3, perdidos: 7), Duelos("Phantom", ganhos: 6, perdidos: 4));

        Assert.Equal(("Jogue de Phantom", "Phantom"), (escolha.Titulo, escolha.Recomendada));
        Assert.StartsWith("A Vandal menos a Phantom fica entre -30,0 e -30,0 pontos.", escolha.Conta);
    }

    [Fact]
    public void Empate_nunca_vira_recomendacao()
    {
        // A Vandal fica um ponto à frente, com dias bons e ruins das duas: a margem passa pelo zero
        var escolha = Escolher(
            partidas: 100,
            (p, i) => Duelos("Vandal", ganhos: i % 2 == 0 ? 7 : 3, perdidos: i % 2 == 0 ? 3 : 7)(p, i),
            (p, i) => Duelos("Phantom", ganhos: i % 3 == 0 ? 7 : i == 1 ? 3 : 4, perdidos: i % 3 == 0 ? 3 : i == 1 ? 7 : 6)(p, i));

        Assert.Equal("Tanto faz: escolha a que você gosta", escolha.Titulo);
        Assert.Null(escolha.Recomendada);
        Assert.Contains("pode ser acaso", escolha.Frase);
        Assert.NotEqual(escolha.Armas[0].Taxa, escolha.Armas[1].Taxa);
    }

    [Fact]
    public void Empate_por_falta_de_amostra_nao_chama_doze_pontos_de_pouco()
    {
        int[] vandal = [4, 1, 3, 2, 3, 1, 4, 2, 2, 3, 1, 4, 2, 3, 1, 2, 3, 2, 1, 4, 2, 1, 3, 1, 1];
        int[] phantom = [1, 3, 0, 2, 1, 4, 0, 2, 3, 1, 2, 0, 4, 1, 2, 1, 3, 0, 2, 1, 4, 1, 0, 2, 4];
        var escolha = Escolher(
            partidas: 25,
            (p, i) => Duelos("Vandal", vandal[i], 4 - vandal[i])(p, i),
            (p, i) => Duelos("Phantom", phantom[i], 4 - phantom[i])(p, i));

        Assert.Null(escolha.Recomendada);
        Assert.Equal(
            "Contra arma forte, você ganha 56% dos duelos com a Vandal e 44% com a Phantom. A diferença pode ser acaso.", escolha.Frase);
    }

    [Theory]
    [InlineData(24)] // 96 duelos com a Phantom
    [InlineData(20)]
    public void Poucos_duelos_nao_dao_taxa_nem_recomendacao(int partidas)
    {
        // Por maior que seja a diferença
        var escolha = Escolher(partidas, Duelos("Vandal", ganhos: 10, perdidos: 0), Duelos("Phantom", ganhos: 0, perdidos: 4));

        Assert.Equal(("Ainda não dá para dizer", null, null), (escolha.Titulo, escolha.Recomendada, escolha.Conta));
        Assert.Contains($"{partidas * 10} com a Vandal e {partidas * 4} com a Phantom", escolha.Frase);
        Assert.Equal((partidas * 4, null), (escolha.Armas[1].Duelos, escolha.Armas[1].Taxa));
    }

    [Fact]
    public void Com_cem_duelos_de_cada_uma_ja_da_para_dizer()
    {
        var escolha = Escolher(partidas: 25, Duelos("Vandal", ganhos: 4, perdidos: 0), Duelos("Phantom", ganhos: 0, perdidos: 4));

        Assert.Equal("Vandal", escolha.Recomendada);
    }

    [Fact]
    public void Outra_arma_so_aparece_com_duelos_bastantes_e_nunca_e_a_recomendada()
    {
        var escolha = Escolher(
            partidas: 40,
            Duelos("Vandal", ganhos: 5, perdidos: 5),
            Duelos("Phantom", ganhos: 5, perdidos: 5),
            Duelos("Operator", ganhos: 9, perdidos: 1),
            Duelos("Guardian", ganhos: 2, perdidos: 0),
            Duelos("Classic", ganhos: 5, perdidos: 5));

        Assert.Equal(["Operator", "Phantom", "Vandal"], escolha.Armas.Select(a => a.Arma).Order());
        Assert.Null(escolha.Recomendada);
    }

    [Fact]
    public void Mostra_a_taxa_dos_outros_com_a_mesma_arma()
    {
        // Os cinco inimigos também só têm Vandal: ganham 4 e perdem 6 de cada 10 duelos contra ele
        var escolha = Escolher(partidas: 40, Duelos("Vandal", ganhos: 6, perdidos: 4));

        Assert.Equal((60, 40), (escolha.Armas[0].Taxa!.Value, Math.Round(escolha.Armas[0].Outros!.Value)));
    }

    [Fact]
    public void Poucos_duelos_dos_outros_nao_dao_a_taxa_deles()
    {
        // Só nos dez primeiros dias o inimigo também tem Vandal: 40 duelos dele com ela
        var escolha = Escolher(partidas: 40, (p, i) => Duelos("Vandal", ganhos: 2, perdidos: 2, inimigo: i < 10 ? "Vandal" : "Phantom")(p, i));

        Assert.Equal((160, 50.0, null), (escolha.Armas[0].Duelos, escolha.Armas[0].Taxa, escolha.Armas[0].Outros));
    }

    [Fact]
    public void Arma_com_hs_aparece_mesmo_com_poucos_duelos_e_sem_a_taxa()
    {
        // Com a Guardian, uma kill por partida: dá o HS% em dez delas, e só dez duelos
        var relatorio = Conselheiro.Relatar(
            PorDia(20, _ => 100, (p, i) => i % 2 == 0 ? p : Duelos("Guardian", ganhos: 1, perdidos: 0, naCabeca: 1)(p, i)
                .Round(Time.Red, r => r.Kill(10, "b1", "r2", arma: "Guardian", tiros: (1, 4)))), TimeZoneInfo.Utc);

        Assert.Equal(["Guardian"], relatorio.Mira.Armas.Select(a => a.Arma));
        var guardian = Assert.Single(relatorio.MelhorArma.Armas, a => a.Arma == "Guardian");
        Assert.Equal((10, null, null), (guardian.Duelos, guardian.Taxa, guardian.Outros));
    }

    private static MelhorArma Escolher(int partidas, params Func<PartidaFabricada, int, PartidaFabricada>[] montar) =>
        EscolhaDeArma.Montar(
            new Banca(
                PorDia(partidas, _ => 100, (p, i) => montar.Aggregate(p, (partida, m) => m(partida, i))), TimeZoneInfo.Utc),
            new Mira([], null) { ComoContamos = "" });

    /// <summary>Um duelo por round, sempre contra o mesmo inimigo.</summary>
    private static Func<PartidaFabricada, int, PartidaFabricada> Duelos(string arma, int ganhos, int perdidos, string inimigo = "Vandal", int naCabeca = 0) =>
        (p, _) => p
            .Rounds(ganhos, Time.Red, r => r.Arma("eu", arma).Arma("b1", inimigo).Kill(10, "eu", "b1", arma: arma, tiros: (naCabeca, 4)))
            .Rounds(perdidos, Time.Blue, r => r.Arma("eu", arma).Arma("b1", inimigo).Kill(10, "b1", "eu", arma: inimigo));
}
