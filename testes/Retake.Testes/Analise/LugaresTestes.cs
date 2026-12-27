using System.Text.RegularExpressions;
using Retake.Analise;
using Retake.Analise.Lugares;

namespace Retake.Testes.Analise;

/// <summary>Quem estava onde em cada kill, a conta da sorte e o chão do mapa.</summary>
public class LugaresTestes
{
    private static readonly Posicao AMain = Centro("A Main");
    private static readonly Posicao BSite = Centro("B Site");

    [Fact]
    public void Cada_kill_conta_quem_estava_vivo_no_lugar_e_quem_morreu_nele()
    {
        var contagem = Contar(r => r
            .Em("eu", AMain).Em("r2", AMain)
            .Kill(10, "b1", "r2")
            .Kill(12, "b1", "eu"));

        Assert.Equal(new Razao(1, 2), Conta(contagem, "eu", Medida.Morte));
        Assert.Equal(new Razao(1, 1), Conta(contagem, "r2", Medida.Morte));
        // Só a primeira kill do round abre o round
        Assert.Equal(new Razao(0, 1), Conta(contagem, "eu", Medida.FirstDeath));
        Assert.Equal(new Razao(1, 1), Conta(contagem, "r2", Medida.FirstDeath));
    }

    [Fact]
    public void Morte_so_conta_sem_trade_quando_havia_aliado_vivo_e_ninguem_trocou()
    {
        var comTrade = Contar(r => r.Em("eu", AMain).Kill(10, "b1", "eu").Kill(13, "r3", "b1"));
        var semTrade = Contar(r => r.Em("eu", AMain).Kill(10, "b1", "eu").Kill(16, "r3", "b1"));
        var ultimo = Contar(r => r.Em("eu", AMain)
            .Kill(1, "b1", "r2").Kill(2, "b1", "r3").Kill(3, "b1", "r4").Kill(4, "b1", "r5").Kill(10, "b1", "eu"));

        Assert.Equal(new Razao(0, 1), Conta(comTrade, "eu", Medida.SemTrade));
        Assert.Equal(new Razao(1, 1), Conta(semTrade, "eu", Medida.SemTrade));
        Assert.Equal(0, Conta(ultimo, "eu", Medida.SemTrade).Amostra);
    }

    [Fact]
    public void Afk_nao_esteve_em_lugar_nenhum()
    {
        var contagem = Contar(r => r.Afk("eu").Em("eu", AMain).Kill(10, "b1", "r2").Kill(12, "b1", "eu"));

        Assert.Equal(0, Conta(contagem, "eu", Medida.Morte).Amostra);
        Assert.Empty(contagem.MortesEm("Abyss", Lado.Ataque));
    }

    [Fact]
    public void Suicidio_nao_e_morte_no_lugar()
    {
        var contagem = Contar(r => r.Em("eu", AMain).Suicidio(10, "eu"));

        Assert.Equal(new Razao(0, 1), Conta(contagem, "eu", Medida.Morte));
        Assert.Empty(contagem.MortesEm("Abyss", Lado.Ataque));
    }

    [Fact]
    public void De_quem_e_revivido_so_a_primeira_morte_vale_na_conta_e_no_desenho()
    {
        var contagem = Contar(r => r.Em("eu", AMain).Kill(10, "b1", "eu").Revive("eu").Em("eu", AMain).Kill(20, "b2", "eu"));

        Assert.Equal(new Razao(1, 1), Conta(contagem, "eu", Medida.Morte));
        Assert.True(Assert.Single(contagem.MortesEm("Abyss", Lado.Ataque)).FirstDeath);
    }

    [Fact]
    public void Quem_esta_fora_do_mapa_nao_esta_em_lugar_nenhum()
    {
        // A ult do Iso leva os dois para uma arena a meio quilômetro do mapa
        var arena = new Posicao(-500, 10);
        var contagem = Contar(r => r.Em("eu", arena).Em("b1", arena).Kill(10, "b1", "eu"));

        Assert.Empty(contagem.MortesEm("Abyss", Lado.Ataque));
        Assert.All(
            Enumerable.Range(0, contagem.Lugares.Count),
            lugar => Assert.Equal(0, contagem.De(0, 0, Contagem.Indice(lugar, Medida.Morte)).Amostra));
    }

    [Fact]
    public void Os_lados_nao_se_misturam()
    {
        var contagem = new Contagem(Contas.Historico(new PartidaFabricada().No("Abyss")
            .Rounds(12, Time.Red)
            .Round(Time.Red, r => r.Em("eu", AMain).Kill(10, "b1", "eu"))).Partidas);

        Assert.Equal(0, Conta(contagem, "eu", Medida.Morte).Amostra);
        Assert.Equal(new Razao(1, 1), Conta(contagem, "eu", Medida.Morte, Lado.Defesa));
        Assert.Empty(contagem.MortesEm("Abyss", Lado.Ataque));
        Assert.Equal("A Main", Assert.Single(contagem.MortesEm("Abyss", Lado.Defesa)).Lugar);
    }

    [Fact]
    public void Mapas_diferentes_nao_dividem_as_contas()
    {
        var contagem = new Contagem(Contas.Historico(
            NoDia(1).No("Mapa Novo").Round(Time.Red, r => r.Kill(10, "b1", "eu")),
            NoDia(2).No("Bind").Round(Time.Red, r => r.Kill(10, "b1", "eu")),
            NoDia(3).No("Abyss").Round(Time.Red, r => r.Em("eu", AMain).Kill(10, "b1", "eu"))).Partidas);

        Assert.Equal(["Abyss", "Bind"], contagem.Lugares.Select(l => l.Mapa).Distinct());
        var aMain = Indice(contagem, "A Main", Medida.Morte, Lado.Ataque);
        Assert.Equal([0, 0, 1], Enumerable.Range(0, 3).Select(i => contagem.De(i, 0, aMain).Amostra));

        static PartidaFabricada NoDia(int dia) => new PartidaFabricada().Em(new DateTimeOffset(2026, 1, dia, 12, 0, 0, TimeSpan.Zero));
    }

    [Theory]
    [InlineData(3, 4, 1, 4, 17 / 70.0)] // a do teste exato de Fisher: (16 + 1) / 70
    [InlineData(4, 4, 0, 4, 1 / 70.0)]
    [InlineData(0, 4, 4, 4, 1)]
    public void A_chance_e_a_de_tirar_tantas_mortes_ou_mais(int minhas, int meus, int deles, int dosOutros, double esperada)
    {
        Assert.Equal(esperada, new Sorte(new Razao(minhas, meus), new Razao(deles, dosOutros)).Chance, 1e-9);
    }

    [Fact]
    public void A_chance_nao_perde_a_precisao_com_muitos_casos()
    {
        // Metade contra metade: tanto faz de que lado se olha, então a cauda com o meio passa um pouco de 0,5
        var sorte = new Sorte(new Razao(1000, 2000), new Razao(1000, 2000));

        Assert.InRange(sorte.Chance, 0.5, 0.52);
        Assert.Equal(1, sorte.ChanceDeAte(1), 1e-6);
    }

    [Fact]
    public void Com_poucos_casos_nem_todo_lugar_consegue_parecer_tao_raro()
    {
        var sorte = new Sorte(new Razao(3, 4), new Razao(1, 4));

        Assert.Equal(0, sorte.ChanceDeAte(0.01));
        Assert.Equal(1 / 70.0, sorte.ChanceDeAte(0.2), 1e-9);
        Assert.Equal(17 / 70.0, sorte.ChanceDeAte(17 / 70.0), 1e-9);
    }

    [Fact]
    public void Todo_mapa_da_tabela_tem_os_sites_e_nenhum_nome_ou_centro_repetido()
    {
        foreach (var mapa in (string[])["Abyss", "Ascent", "Bind", "Breeze", "Corrode", "Fracture", "Haven", "Icebox", "Lotus", "Pearl", "Split", "Summit", "Sunset"])
        {
            var nomes = Callouts.De(mapa).Select(c => c.Nome).ToArray();
            Assert.Contains("A Site", nomes);
            Assert.Contains("B Site", nomes);
            Assert.Equal(nomes.Length, nomes.Distinct().Count());
            Assert.Equal(nomes.Length, Callouts.De(mapa).Select(c => c.Centro).Distinct().Count());
        }

        Assert.Empty(Callouts.De("Mapa Novo"));
    }

    [Fact]
    public void O_contorno_passa_em_volta_do_chao_e_dos_buracos()
    {
        // Uma sala de 12 por 12 quadrados com um pilar de 4 por 4 no meio
        var planta = new Planta(Sala(12).Where(q => q.X is < 4 or > 7 || q.Y is < 4 or > 7).Select(NoMapa));

        Assert.Equal((16, 16), (planta.Largura, planta.Altura));
        var tracos = planta.Contorno().Split('M', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(["2 2h12v12h-12z", "7 6h-1v4h4v-4z"], tracos.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Falha_de_um_quadrado_nao_vira_buraco_e_queda_para_fora_nao_vira_mapa()
    {
        var chao = Sala(10).Where(q => q != (5, 5)).Append((40, 40)).Select(NoMapa);

        var planta = new Planta(chao);

        Assert.Equal((14, 14), (planta.Largura, planta.Altura));
        Assert.Single(Regex.Matches(planta.Contorno(), "M"));
    }

    [Fact]
    public void O_ponto_cai_no_chao_em_que_foi_pisado()
    {
        var planta = new Planta(Sala(10).Select(NoMapa));

        Assert.Equal((2.5, 2.5), planta.Ponto(NoMapa((0, 0))));
        Assert.Equal((11.5, 4.5), planta.Ponto(NoMapa((9, 2))));
        Assert.Equal("M2.5 2.5h0M11.5 4.5h0", planta.Pontos([NoMapa((0, 0)), NoMapa((9, 2))]));
    }

    private static IEnumerable<(int X, int Y)> Sala(int lado) =>
        Enumerable.Range(0, lado * lado).Select(i => (i % lado, i / lado));

    /// <summary>O meio de um quadrado do desenho, em metros do jogo.</summary>
    private static Posicao NoMapa((int X, int Y) quadrado) => new(-1.25 * (quadrado.Y + 0.5), 1.25 * (quadrado.X + 0.5));

    private static Contagem Contar(Action<RoundFabricado> montar) =>
        new(Contas.Historico(new PartidaFabricada().No("Abyss").Round(Time.Red, r =>
        {
            foreach (var jogador in (string[])["eu", "r2", "r3", "r4", "r5", "b1", "b2", "b3", "b4", "b5"])
                r.Em(jogador, BSite);
            montar(r);
        })).Partidas);

    private static Razao Conta(Contagem contagem, string jogador, Medida medida, Lado lado = Lado.Ataque) =>
        contagem.De(0, jogador == "eu" ? 0 : jogador[1] - '1', Indice(contagem, "A Main", medida, lado));

    private static int Indice(Contagem contagem, string lugar, Medida medida, Lado lado) =>
        Contagem.Indice(contagem.Lugares.Index().Single(l => l.Item == new Lugar("Abyss", lado, lugar)).Index, medida);

    private static Posicao Centro(string lugar) => Callouts.De("Abyss").Single(c => c.Nome == lugar).Centro;
}
