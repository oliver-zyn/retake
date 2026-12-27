using Retake.Analise;
using Retake.Analise.Conselhos;
using Retake.Analise.Lugares;
using static Retake.Testes.Conselhos.Sinteticas;

namespace Retake.Testes.Conselhos;

/// <summary>A frase que fica embaixo do título, na primeira vista.</summary>
public class CurtasTestes
{
    private const int CabeEmDuasLinhasNoCelular = 85;

    private static readonly Fatos AlgunsFatos =
        new("43,2%", "50,6%", "cerca de 3 rounds", 7.4, new Curtos("43%", "51%", "3 rounds"), 5, 40, 0.2, true, false, "");

    private static readonly Achado Exemplo = new(
        new Lugar("Abyss", Lado.Ataque, "A Main"), Medida.FirstDeath, new Razao(14, 52), new Razao(36, 400), 0.01, Certeza.Alta, []);

    [Fact]
    public void Toda_frase_curta_cabe_embaixo_do_titulo_e_traz_so_numero_curto()
    {
        var curtas = Todos().Where(c => c.Fraco is not null).Select(c => c.Fraco!(AlgunsFatos).Curta)
            .Concat(Todos().Where(c => c.Forte is not null).Select(c => c.Forte!(AlgunsFatos).Curta))
            .ToArray();

        Assert.True(curtas.Length > 40);
        Assert.All(curtas, c =>
        {
            Assert.InRange(c.Length, 10, CabeEmDuasLinhasNoCelular);
            Assert.EndsWith(".", c);
            Assert.DoesNotContain("43,2%", c);
            Assert.DoesNotContain("cerca de", c);
        });
    }

    [Fact]
    public void Quem_rende_menos_le_a_menos_e_quem_rende_mais_le_a_mais()
    {
        var comTamanho = Todos().Where(c => c.Fraco?.Invoke(AlgunsFatos).Curta.Contains("3 rounds", StringComparison.Ordinal) == true).ToArray();

        Assert.True(comTamanho.Length >= 3);
        Assert.All(comTamanho, c => Assert.Contains("3 rounds a menos", c.Fraco!(AlgunsFatos).Curta));
        Assert.All(comTamanho, c => Assert.Contains("3 rounds a mais", c.Forte!(AlgunsFatos).Curta));
    }

    [Theory]
    [InlineData(43.2, 50.6, "43%", "51%")]
    [InlineData(2.4, 3.4, "2%", "3%")]
    [InlineData(43.4, 42.6, "43,4%", "42,6%")] // sem a casa, os dois seriam 43%
    public void Porcento_perde_a_casa_so_quando_a_diferenca_continua_a_aparecer(
        double valor, double referencia, string escrito, string daReferencia) =>
        Assert.Equal((escrito, daReferencia), UnidadeNaTela.Porcento.EscreverCurto(valor, referencia));

    [Fact]
    public void O_que_sai_por_partida_continua_com_a_casa() =>
        Assert.Equal(("3,5", "2,8"), UnidadeNaTela.PorPartida.EscreverCurto(3.5, 2.8));

    [Theory]
    [InlineData(-3.2, "3 rounds")]
    [InlineData(1.4, "1 round")]
    [InlineData(0.2, "menos de 1 round")]
    public void Rounds_na_frase_curta_saem_sem_cerca_de(double quantos, string escrito) =>
        Assert.Equal(escrito, Escala.RoundsEmPoucasPalavras(quantos));

    [Fact]
    public void O_relatorio_leva_a_frase_curta_de_cada_ponto_e_nao_a_inteira()
    {
        var relatorio = Relatorios.De(semente: 1, partidas: 200, Relatorios.FrioNaPrimeira);
        Ponto[] pontos = [.. relatorio.Consertar, .. relatorio.Manter];

        Assert.Contains(pontos, p => p.Frase.Contains("cerca de", StringComparison.Ordinal));
        Assert.Matches(
            @"^A cada 10 primeiras partidas, \d+ rounds a menos que nas outras\.$",
            relatorio.Consertar.Single(p => p.Id == "primeira-da-sessao").Curta);
        Assert.All(pontos, p =>
        {
            Assert.NotEqual(p.Frase, p.Curta);
            Assert.InRange(p.Curta.Length, 10, CabeEmDuasLinhasNoCelular);
            Assert.DoesNotContain("cerca de", p.Curta);
        });
    }

    [Fact]
    public void O_ponto_do_agente_diz_de_quem_fala_e_os_outros_nao()
    {
        Assert.Equal(["Jett", "KAY/O"], Todos().Select(c => c.Agente).OfType<string>().Order());
        Assert.All(Relatorios.De(semente: 1, partidas: 200, Relatorios.FrioNaPrimeira).Consertar, p =>
            Assert.Equal(p.Id.StartsWith("agente-", StringComparison.Ordinal), p.Agente is not null));
    }

    [Fact]
    public void O_agente_que_ainda_vai_melhor_que_a_partida_e_pior_so_que_os_outros_dele()
    {
        var jett = Todos().Single(c => c.Id == "agente-jett");

        Assert.Equal("A cada 10 partidas de Jett, 3 rounds a menos.", jett.Fraco!(AlgunsFatos).Curta);
        Assert.Equal(
            "A cada 10 partidas de Jett, 3 rounds a menos que com os outros agentes.",
            jett.Fraco!(AlgunsFatos with { SoContraSiMesmo = true }).Curta);
    }

    [Fact]
    public void Lugar_conta_os_casos_dele_e_quantos_seriam_o_normal()
    {
        Assert.Equal("Você é o FD em 14 de 52 rounds ali. O normal: 5.", LugaresDoMapa.Curta(Exemplo));
        Assert.Equal(
            "14 das suas 52 mortes ali ficam sem trade. O normal: 5.",
            LugaresDoMapa.Curta(Exemplo with { Medida = Medida.SemTrade }));
        Assert.Equal(
            "Em 14 de 52 kills ali, quem morre é você. O normal: 5.", LugaresDoMapa.Curta(Exemplo with { Medida = Medida.Morte }));
    }

    [Fact]
    public void O_desenho_diz_onde_escrever_o_nome_do_lugar()
    {
        var lugar = Assert.Single(LugaresDoMapa.Montar(LugaresDoMapaTestes.ComLugarRuim()));

        Assert.Equal("Abyss, ataque: cuidado no A Main", lugar.Chamada);
        Assert.Matches(@"^Em 80 de 240 kills ali, quem morre é você\. O normal: \d+\.$", lugar.Curta);
        Assert.Equal("A Main", lugar.Desenho.Lugar.Nome);
        Assert.InRange(lugar.Desenho.Lugar.X, 0, lugar.Desenho.Largura);
        Assert.InRange(lugar.Desenho.Lugar.Y, 0, lugar.Desenho.Altura);
        Assert.DoesNotContain(lugar.Desenho.Sites, s => (s.X, s.Y) == (lugar.Desenho.Lugar.X, lugar.Desenho.Lugar.Y));
    }

    private static IReadOnlyList<Candidato> Todos() =>
        Candidatos.Para(PorDia(40, _ => 100, (p, i) => p.Agente("eu", i % 2 == 0 ? "Jett" : "KAY/O")));
}
