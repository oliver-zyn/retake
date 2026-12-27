using Retake.Analise;
using Retake.Analise.Conselhos;
using Retake.Analise.Lugares;
using Retake.Testes.Analise;

namespace Retake.Testes.Conselhos;

/// <summary>Que lugares passam na procura, e o que a tela diz deles.</summary>
public class LugaresDoMapaTestes
{
    private const int Partidas = 40;

    private static readonly Posicao NoMain = Centro("A Main");
    private static readonly Posicao NoSite = Centro("B Site");

    private static readonly Achado Exemplo = new(
        new Lugar("Abyss", Lado.Ataque, "A Main"), Medida.FirstDeath, new Razao(14, 52), new Razao(36, 400), 0.01, Certeza.Alta, []);

    /// <summary>
    /// Doze rounds de ataque por partida, com uma kill em cada. Em seis, ele e o "r2" estão no A Main, e o resto, no B Site: ele
    /// morre em dois, e o "r2", em um a cada duas partidas. Nos outros seis estão todos no B Site.
    /// </summary>
    /// <param name="mudar">O que mais mudar em cada partida.</param>
    /// <param name="minhasNoLugar">Em quantos dos seis rounds do A Main ele morre, em cada partida.</param>
    /// <param name="doOutroNoLugar">O mesmo, do "r2".</param>
    /// <param name="minhasFora">Em quantos dos seis rounds do B Site ele morre.</param>
    /// <param name="mapa">Onde se joga.</param>
    /// <param name="comEles">Quem mais fica no A Main com os dois, sem morrer nunca.</param>
    internal static Historico ComLugarRuim(
        Func<PartidaFabricada, int, PartidaFabricada>? mudar = null,
        Func<int, int>? minhasNoLugar = null,
        Func<int, int>? doOutroNoLugar = null,
        int minhasFora = 0,
        string mapa = "Abyss",
        string? comEles = null) =>
        Contas.Historico([.. Enumerable.Range(0, Partidas).Select(i =>
        {
            var minhas = minhasNoLugar?.Invoke(i) ?? 2;
            var dele = doOutroNoLugar?.Invoke(i) ?? i % 2;
            var partida = new PartidaFabricada().ComId($"{i:000}").Em(Sinteticas.Inicio.AddDays(i)).No(mapa);
            for (var n = 0; n < 12; n++)
            {
                var (noLugar, vez) = (n < 6, n % 6);
                var vitima = noLugar
                    ? vez < minhas ? "eu" : vez < minhas + dele ? "r2" : Dos(vez)
                    : vez < minhasFora ? "eu" : Dos(vez);
                partida.Round(Time.Red, r =>
                {
                    foreach (var jogador in (string[])["eu", "r2", "r3", "r4", "r5", "b1", "b2", "b3", "b4", "b5"])
                        r.Em(jogador, noLugar && (jogador is "eu" or "r2" || jogador == comEles) ? NoMain : NoSite);
                    r.Kill(10, vitima[0] == 'b' ? "r3" : "b1", vitima);
                });
            }

            return mudar?.Invoke(partida, i) ?? partida;

            string Dos(int vez) => ((string[])["b2", "r4", "b3", "r5", "b4", "b5"])[(vez + i) % 6];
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

        var comAmigoAoLado = Assert.Single(Achar(ComLugarRuim(mudar: (p, _) => p.ComAmigo("r3"), comEles: "r3")));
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
        Assert.Equal(80, lugar.Desenho.Mortes.Split('M').Length - 1);
        Assert.Equal("", lugar.Desenho.Outras);
        Assert.Contains("80 ", lugar.Desenho.Descricao);
        Assert.Contains("no A Main", lugar.Desenho.Descricao);
        Assert.Equal(["A", "B"], lugar.Desenho.Sites.Select(s => s.Nome));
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

    private static IReadOnlyList<Achado> Achar(Historico historico) =>
        new Procura(historico.Partidas, new Contagem(historico.Partidas)).Achar();

    private static Posicao Centro(string lugar) => Callouts.De("Abyss").Single(c => c.Nome == lugar).Centro;
}
