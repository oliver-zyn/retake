using Retake.Analise;
using Retake.Analise.Conselhos;
using Retake.Analise.Lugares;
using Retake.Testes.Analise;

namespace Retake.Testes.Conselhos;

/// <summary>Que lugares passam na procura, e o que a tela diz deles.</summary>
public class LugaresDoMapaTestes
{
    private const int Partidas = 40;

    private static readonly Achado Exemplo = new(
        new Lugar("Abyss", Lado.Ataque, "A Main"), Medida.FirstDeath, new Razao(14, 52), new Razao(36, 400), 0.01, Certeza.Alta, []);

    private static readonly string[] Todos = ["eu", "r2", "r3", "r4", "r5", "b1", "b2", "b3", "b4", "b5"];

    /// <summary>
    /// Doze rounds de ataque por partida, com uma kill em cada. Em seis, ele e o "r2" estão no A Main, e o resto, no B Site: ele
    /// morre em dois, e o "r2", em um a cada duas partidas. Nos outros seis estão todos no B Site.
    /// </summary>
    /// <param name="mudar">O que mais mudar em cada partida.</param>
    /// <param name="minhasNoLugar">Em quantos dos seis rounds do A Main ele morre, em cada partida.</param>
    /// <param name="doOutroNoLugar">O mesmo, do "r2".</param>
    /// <param name="minhasFora">Em quantos dos seis rounds do B Site ele morre.</param>
    /// <param name="mapa">Onde se joga.</param>
    /// <param name="comEles">Quem mais fica no A Main com os dois em cada partida, sem morrer nunca.</param>
    /// <param name="partidas">Quantas.</param>
    internal static Historico ComLugarRuim(
        Func<PartidaFabricada, int, PartidaFabricada>? mudar = null,
        Func<int, int>? minhasNoLugar = null,
        Func<int, int>? doOutroNoLugar = null,
        int minhasFora = 0,
        string mapa = "Abyss",
        Func<int, string?>? comEles = null,
        int partidas = Partidas) =>
        Jogar(partidas, rounds: 12, mapa, mudar, (i, n) =>
        {
            var minhas = minhasNoLugar?.Invoke(i) ?? 2;
            var dele = doOutroNoLugar?.Invoke(i) ?? i % 2;
            if (n >= 6)
                return new Cena("B Site", [], n - 6 < minhasFora ? "eu" : null);

            return new Cena("A Main", ["eu", "r2", comEles?.Invoke(i) ?? ""], n < minhas ? "eu" : n < minhas + dele ? "r2" : null);
        });

    /// <summary>Um round de uma kill só.</summary>
    /// <param name="Lugar">Onde estão os de <paramref name="Ali"/>. Os outros ficam no B Site.</param>
    /// <param name="Ali">Quem está lá.</param>
    /// <param name="Vitima">Nula quando morre alguém do B Site, um de cada vez.</param>
    private sealed record Cena(string Lugar, string[] Ali, string? Vitima);

    private static Historico Jogar(
        int partidas,
        int rounds,
        string mapa,
        Func<PartidaFabricada, int, PartidaFabricada>? mudar,
        Func<int, int, Cena> cena) =>
        Contas.Historico([.. Enumerable.Range(0, partidas).Select(i =>
        {
            var partida = new PartidaFabricada().ComId($"{i:000}").Em(Sinteticas.Inicio.AddDays(i)).No(mapa);
            for (var n = 0; n < rounds; n++)
            {
                var (lugar, ali, morto) = cena(i, n);
                var vitima = morto ?? ((string[])["b2", "r4", "b3", "r5", "b4", "b5"])[(n + i) % 6];
                partida.Round(Time.Red, r =>
                {
                    foreach (var jogador in Todos)
                        r.Em(jogador, Centro(ali.Contains(jogador) ? lugar : "B Site"));
                    r.Kill(10, vitima[0] == 'b' ? "r3" : "b1", vitima);
                });
            }

            return mudar?.Invoke(partida, i) ?? partida;
        })]);

    [Fact]
    public void Acha_o_lugar_e_compara_com_quem_esteve_ali()
    {
        var historico = ComLugarRuim();

        var achado = Assert.Single(Achar(historico));

        Assert.Equal(new Lugar("Abyss", Lado.Ataque, "A Main"), achado.Lugar);
        Assert.Equal((new Razao(80, 240), new Razao(20, 240)), (achado.Jogador, achado.Outros));
        Assert.Equal((Certeza.Alta, 0), (achado.Certeza, achado.Faltas.Count));
    }

    [Fact]
    public void Quem_tambem_morre_muito_mais_que_os_outros_no_resto_do_mapa_nao_tem_um_lugar_ruim()
    {
        Assert.Empty(Achar(ComLugarRuim(minhasFora: 1)));
    }

    [Fact]
    public void Quem_joga_sempre_com_ele_nao_serve_de_comparacao()
    {
        Assert.Empty(Achar(ComLugarRuim(mudar: (p, _) => p.ComAmigo("r2"))));

        var comAmigoAoLado = Assert.Single(Achar(ComLugarRuim(mudar: (p, _) => p.ComAmigo("r3"), comEles: _ => "r3")));
        Assert.Equal(new Razao(20, 240), comAmigoAoLado.Outros);
    }

    [Fact]
    public void O_que_so_aconteceu_em_uma_metade_das_partidas_nao_aparece()
    {
        Assert.Empty(Achar(ComLugarRuim(minhasNoLugar: i => i < Partidas / 2 ? 0 : 4)));
    }

    [Fact]
    public void O_que_todos_com_o_mesmo_agente_sofrem_ali_nao_e_defeito_dele()
    {
        var historico = ComLugarRuim(
            mudar: (p, i) => p.Agente("eu", "Jett").Agente("r2", i % 3 == 0 ? "Jett" : "Omen"),
            doOutroNoLugar: i => i % 3 == 0 ? 2 : 0);

        Assert.Empty(Achar(historico));
    }

    [Fact]
    public void Mapa_que_a_tabela_nao_conhece_fica_sem_lugares()
    {
        Assert.Empty(LugaresDoMapa.Montar(ComLugarRuim(mapa: "Mapa Novo")));
    }

    [Fact]
    public void Antes_dos_conselhos_nao_ha_lugares()
    {
        Assert.Empty(Conselheiro.Relatar(ComLugarRuim(), TimeZoneInfo.Utc).Lugares);
    }

    [Fact]
    public void O_desenho_destaca_so_as_mortes_de_que_a_frase_fala()
    {
        var lugar = Assert.Single(LugaresDoMapa.Montar(ComLugarRuim()));

        Assert.Equal("abyss-ataque-a-main", lugar.Id);
        Assert.Equal("A Main, no ataque da Abyss", lugar.Titulo);
        Assert.Equal(80, QuantosPontos(lugar.Desenho.Mortes));
        Assert.Equal("", lugar.Desenho.Outras);
        Assert.Contains("80 ", lugar.Desenho.Descricao);
        Assert.Contains("no A Main", lugar.Desenho.Descricao);
        Assert.Equal(["A", "B"], lugar.Desenho.Sites.Select(s => s.Nome));
    }

    [Theory]
    [InlineData(Medida.Morte, 3, 1)]
    [InlineData(Medida.FirstDeath, 1, 3)]
    [InlineData(Medida.SemTrade, 2, 2)]
    public void O_desenho_separa_as_mortes_da_medida_das_outras(object medida, int emDestaque, int outras)
    {
        // No A Main: abre o round sem trade; morre depois, sem trade; morre depois, com trade. E uma morte no B Site.
        var historico = Contas.Historico(new PartidaFabricada().No("Abyss")
            .Round(Time.Red, r => NoMain(r).Kill(10, "b1", "eu"))
            .Round(Time.Red, r => NoMain(r).Kill(5, "b1", "r2").Kill(10, "b1", "eu"))
            .Round(Time.Red, r => NoMain(r).Kill(5, "b1", "r2").Kill(10, "b2", "eu").Kill(12, "r3", "b2"))
            .Round(Time.Red, r => r.Em("eu", Centro("B Site")).Kill(5, "b1", "r2").Kill(10, "b1", "eu")));

        var desenho = LugaresDoMapa
            .Montar(Exemplo with { Medida = (Medida)medida }, historico, new Contagem(historico.Partidas)).Desenho;

        Assert.Equal((emDestaque, outras), (QuantosPontos(desenho.Mortes), QuantosPontos(desenho.Outras)));
        Assert.Contains($" {emDestaque} ", desenho.Legenda);

        static RoundFabricado NoMain(RoundFabricado r) => r.Em("eu", Centro("A Main"));
    }

    [Fact]
    public void Partidas_em_que_a_API_so_diz_onde_a_vitima_caiu_tambem_tem_desenho()
    {
        // No A Main ele fica sem trade, e o "r2", quase nunca. No B Site é ele quem recebe, e o "r3", não.
        var partidas = Enumerable.Range(0, Partidas).Select(i =>
        {
            var partida = new PartidaFabricada().ComId($"{i:000}").Em(Sinteticas.Inicio.AddDays(i)).No("Abyss");
            for (var n = 0; n < 12; n++)
            {
                var (vitima, lugar, trade) = n switch
                {
                    < 2 => ("eu", "A Main", false),
                    < 6 => ("r2", "A Main", n > 2),
                    < 10 => ("eu", "B Site", true),
                    _ => ("r3", "B Site", false),
                };
                partida.Round(Time.Red, r =>
                {
                    r.Em(vitima, Centro(lugar)).Em("b1", Centro("B Site")).Kill(10, "b1", vitima);
                    if (trade)
                        r.Kill(12, "r4", "b1");
                });
            }

            var montada = partida.Montar();
            return montada with
            {
                Rounds = [.. montada.Rounds.Select(r => r with
                {
                    Kills = [.. r.Kills.Select(k => k with { Posicoes = new Dictionary<JogadorId, Posicao>() })],
                })],
            };
        });

        var lugar = Assert.Single(LugaresDoMapa.Montar(Historico.Criar(partidas, PartidaFabricada.Eu)));

        Assert.StartsWith("No ataque da Abyss, 100% das suas mortes no A Main ficam sem trade.", lugar.Frase);
        Assert.Equal((80, 160), (QuantosPontos(lugar.Desenho.Mortes), QuantosPontos(lugar.Desenho.Outras)));
        Assert.NotEmpty(lugar.Desenho.Chao);
    }

    [Fact]
    public void Aparecem_so_dois_o_mais_certo_primeiro_e_depois_o_mais_improvavel()
    {
        // Três lugares ruins em 80 partidas. O pior é o A Main, mas quase só na segunda metade
        const int partidas = 80;
        string[] lugares = ["A Main", "A Lobby", "A Link"];
        var historico = Jogar(partidas, rounds: 24, "Abyss", mudar: null, (i, n) =>
        {
            if (n >= 9)
                return new Cena("B Site", [], null);

            var (lugar, vez) = (n / 3, n % 3);
            var minhas = lugar switch
            {
                0 => i >= partidas / 2 ? 3 : i % 4 == 0 ? 0 : 1,
                1 => 1,
                _ => i % 4 == 0 ? 2 : 1,
            };
            return new Cena(lugares[lugar], ["eu", "r2"], vez < minhas ? "eu" : vez == 2 && i % 4 == 1 ? "r2" : null);
        });

        var achados = Achar(historico);

        Assert.Equal(["A Link", "A Lobby", "A Main"], achados.Select(a => a.Lugar.Nome));
        Assert.Equal([Certeza.Alta, Certeza.Alta, Certeza.Media], achados.Select(a => a.Certeza));
        Assert.True(achados[2].Chance < achados[0].Chance && achados[0].Chance < achados[1].Chance);
        Assert.Equal(["em uma das metades das partidas a diferença é bem menor"], achados[2].Faltas);
        Assert.Equal(
            ["A Link, no ataque da Abyss", "A Lobby, no ataque da Abyss"],
            LugaresDoMapa.Montar(historico).Select(l => l.Titulo));
    }

    [Fact]
    public void Muitas_mortes_em_poucas_partidas_nao_fazem_um_lugar_ruim()
    {
        // Trinta mortes contra dez, mas em cinco partidas de quarenta
        var historico = ComLugarRuim(
            minhasNoLugar: i => i is 5 or 15 or 25 or 30 or 35 ? 6 : 0,
            doOutroNoLugar: i => i % 4 == 0 ? 1 : 0);

        Assert.Empty(Achar(historico));
    }

    [Fact]
    public void Metade_com_pouca_gente_para_comparar_so_tira_a_certeza()
    {
        // Oito desconhecidos no A Main na primeira metade e dezesseis na segunda
        var historico = ComLugarRuim(minhasNoLugar: _ => 3, partidas: 16, comEles: i => i < 8 ? null : "r3");

        var achado = Assert.Single(Achar(historico));

        Assert.Equal(Certeza.Media, achado.Certeza);
        Assert.Equal(["são poucas partidas para dividir em duas metades"], achado.Faltas);
    }

    [Fact]
    public void Com_o_mesmo_agente_por_pouco_a_certeza_e_media()
    {
        // Dos que estavam ali com o agente dele, dez pessoas: duas morreram em metade dos rounds, e as outras, em nenhum
        var historico = ComLugarRuim(
            mudar: (p, i) => p.Agente("eu", "Jett").Agente("r2", i % 4 == 0 ? "Jett" : "Omen"),
            doOutroNoLugar: i => i is 4 or 24 ? 3 : i % 4 == 1 ? 1 : 0);

        var lugar = Assert.Single(LugaresDoMapa.Montar(historico));

        Assert.Equal(Certeza.Media, lugar.Certeza);
        Assert.Equal(
            "Não é mais certo porque contra quem joga com os mesmos agentes a diferença ainda pode ser acaso.", lugar.PorQueNaoMais);
    }

    [Fact]
    public void Diferenca_que_ainda_pode_ser_sorte_tira_a_certeza()
    {
        // Ele morre 28 vezes em 240, espalhadas pelas partidas; os outros, 20
        var achado = Assert.Single(Achar(ComLugarRuim(minhasNoLugar: i => ((i + 1) * 28 / 40) - (i * 28 / 40))));

        Assert.InRange(achado.Chance, 0.05, 0.07);
        Assert.Equal(Certeza.Media, achado.Certeza);
        Assert.Equal(["procuramos em 2 lugares, e uma diferença assim ainda pode sair por sorte"], achado.Faltas);
    }

    [Theory]
    [InlineData(3, 0)] // o "r2" esteve ali em 14 rounds
    [InlineData(2, 1)] // em 20
    public void Com_menos_de_vinte_casos_dos_outros_nao_ha_o_que_dizer(int deQuantasEmQuantas, int achados)
    {
        var historico = Jogar(Partidas, rounds: 24, "Abyss", mudar: null, (i, n) =>
        {
            if (n >= 6)
                return new Cena("B Site", [], n == 6 ? "eu" : null);

            var comOR2 = n == 5 && i % deQuantasEmQuantas == 0;
            return new Cena("A Main", ["eu", comOR2 ? "r2" : ""], n < 4 ? "eu" : comOR2 && i == 0 ? "r2" : null);
        });

        Assert.Equal(achados, Achar(historico).Count(a => a.Lugar.Nome == "A Main"));
    }

    [Theory]
    [InlineData(9, 0)]
    [InlineData(10, 1)]
    public void Com_menos_de_dez_partidas_no_lugar_nao_ha_o_que_dizer(int partidas, int achados)
    {
        Assert.Equal(achados, Achar(ComLugarRuim(minhasNoLugar: _ => 4, partidas: partidas, comEles: _ => "r3")).Count);
    }

    [Fact]
    public void Cada_medida_tem_a_sua_frase()
    {
        Assert.Equal(
            "No ataque da Abyss, você é o first death no A Main três vezes mais que os outros: 27% das vezes em que o round abre com você ali, contra 9%.",
            LugaresDoMapa.Frase(Exemplo));
        Assert.Equal(
            "Na defesa da Corrode, você morre no A Pocket duas vezes mais que os outros: a cada 100 kills com você ali, em 24 quem morre é você. Com os outros ali, em 11.",
            LugaresDoMapa.Frase(Exemplo with
            {
                Lugar = new Lugar("Corrode", Lado.Defesa, "A Pocket"),
                Medida = Medida.Morte,
                Jogador = new Razao(37, 153),
                Outros = new Razao(26, 229),
            }));
        Assert.Equal(
            "Na defesa da Haven, 93% das suas mortes no A Site ficam sem trade. As dos outros ali, 71%.",
            LugaresDoMapa.Frase(Exemplo with
            {
                Lugar = new Lugar("Haven", Lado.Defesa, "A Site"),
                Medida = Medida.SemTrade,
                Jogador = new Razao(26, 28),
                Outros = new Razao(71, 100),
            }));
    }

    [Theory]
    [InlineData(12, "mais")]
    [InlineData(15, "uma vez e meia mais")]
    [InlineData(21, "duas vezes mais")]
    [InlineData(31, "três vezes mais")]
    [InlineData(60, "mais de quatro vezes mais")]
    public void Quantas_vezes_mais_se_diz_de_meia_em_meia(int dele, string esperado)
    {
        Assert.Equal(esperado, LugaresDoMapa.QuantasVezesMais(Exemplo with { Jogador = new Razao(dele, 100), Outros = new Razao(10, 100) }));
    }

    private static int QuantosPontos(string traco) => traco.Count(c => c == 'M');

    private static IReadOnlyList<Achado> Achar(Historico historico) =>
        new Procura(historico.Partidas, new Contagem(historico.Partidas)).Achar();

    private static Posicao Centro(string lugar) => Callouts.De("Abyss").Single(c => c.Nome == lugar).Centro;
}
