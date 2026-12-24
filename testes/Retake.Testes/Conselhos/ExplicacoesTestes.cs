using System.Globalization;
using Retake.Analise;
using Retake.Analise.Conselhos;

namespace Retake.Testes.Conselhos;

public class ExplicacoesTestes
{
    private static readonly Relatorio Frio = Relatorios.De(semente: 1, partidas: 200, Relatorios.FrioNaPrimeira);

    private static readonly double RoundsPorPartida = (double)Frio.Amostra.Rounds / Frio.Amostra.Partidas;

    [Fact]
    public void Todo_numero_e_toda_palavra_tem_explicacao_com_exemplo()
    {
        Assert.Equal(
            ["adr", "acs", "kd", "kast", "hs", "fb", "fd", "trades", "saldo", "certeza", "sessao"],
            Frio.Explicacoes.Select(e => e.Id));
        Assert.All(Frio.Explicacoes, e => Assert.All((string[])[e.Nome, e.OQueE, e.Exemplo], t => Assert.NotEmpty(t)));
        Assert.All(Frio.Numeros, n => Assert.NotEmpty(n.Significado));
    }

    [Fact]
    public void O_exemplo_usa_o_numero_da_pessoa()
    {
        foreach (var n in Frio.Numeros)
            Assert.Contains(n.Unidade.Escrever(n.Valor), Exemplo(n.Id));

        // Por round é pouco para sentir: por partida, dá para contar
        var fb = Frio.Numeros.Single(n => n.Id == "fb").Valor * RoundsPorPartida;
        Assert.Contains($"cerca de {fb.ToString("N1", CultureInfo.GetCultureInfo("pt-BR"))} por partida", Exemplo("fb"));
    }

    [Theory]
    [InlineData(90, "menos que um inimigo sem colete")]
    [InlineData(120, "mais que um inimigo sem colete, menos que um com o colete cheio")]
    [InlineData(142, "quase um inimigo com o colete cheio")]
    [InlineData(150, "150 de vida: um inimigo com o colete cheio")]
    [InlineData(165, "pouco mais que um inimigo com o colete cheio")]
    [InlineData(190, "bem mais que um inimigo com o colete cheio")]
    public void Adr_e_comparado_a_vida_de_um_inimigo(double adr, string esperado)
    {
        var banca = new Banca(Simulador.Historico(1, 20), TimeZoneInfo.Utc);
        var numero = Frio.Numeros.Single(n => n.Id == "adr") with { Valor = adr };

        Assert.Contains(esperado, Explicacoes.Montar([numero], null, banca)[0].Exemplo);
    }

    [Fact]
    public void Sessao_conta_quantas_partidas_abriram_uma()
    {
        var primeiras = Simulador.Historico(1, 200, Relatorios.FrioNaPrimeira).Partidas.Count(p => p.PosicaoNaSessao == 1);

        Assert.Equal($"Das suas 200 ranked, {primeiras} abriram uma sessão.", Exemplo("sessao"));
    }

    [Theory]
    [InlineData(1, "a mais")]
    [InlineData(-1, "a menos")]
    public void Saldo_diz_o_lado_e_o_tamanho(double habilidade, string lado)
    {
        var perfil = new Perfil { Habilidade = habilidade };
        var relatorio = Relatorios.De(semente: 1, partidas: 200, perfil);
        var porRound = Simulador.Historico(1, 200, perfil).Analisar().Medicao(Metricas.Saldo, Recorte.Geral)!.ContraAPartida!.Diferenca;
        var rounds = Math.Round(Math.Abs(10.0 * porRound * relatorio.Amostra.Rounds / relatorio.Amostra.Partidas));

        Assert.InRange(rounds, 2, 60);
        Assert.Equal(
            $"Somando tudo o que você jogou, você rende cerca de {rounds} rounds {lado} que os outros nove a cada 10 partidas.",
            relatorio.Explicacoes.Single(e => e.Id == "saldo").Exemplo);
    }

    [Fact]
    public void Certeza_usa_o_primeiro_ponto_como_exemplo()
    {
        Assert.Equal("“Aqueça antes da primeira” passou em 5 de 5 testes: certeza alta.", Exemplo("certeza"));
    }

    [Fact]
    public void Os_termos_de_um_ponto_tem_explicacao()
    {
        var ids = Frio.Explicacoes.Select(e => e.Id).ToHashSet();

        Assert.All(Candidatos.Para(Simulador.Historico(1, 20)), c => Assert.All(c.Termos, t => Assert.Contains(t, ids)));
        Assert.Equal(["sessao", "saldo"], Frio.Consertar[0].Termos);
    }

    [Fact]
    public void Numero_na_media_nao_fala_em_certeza()
    {
        var semDefeito = Relatorios.De(semente: 1, partidas: 200);

        Assert.Contains(semDefeito.Numeros, n => n is { Sinal: Sinal.Igual, Veredito: "Na média" });
        Assert.All(semDefeito.Numeros, n => Assert.DoesNotContain("erteza", n.Veredito + n.Detalhe));
        Assert.All(semDefeito.Mira.Armas, a => Assert.DoesNotContain("erteza", a.Veredito + a.Detalhe));
    }

    [Theory]
    [InlineData(Sinal.Forte, true, "Acima da média")]
    [InlineData(Sinal.Fraco, true, "Abaixo da média")]
    [InlineData(Sinal.Forte, false, "Melhor que a média")]
    [InlineData(Sinal.Fraco, false, "Pior que a média")]
    [InlineData(Sinal.Igual, true, "Na média")]
    [InlineData(Sinal.Incerto, true, "Ainda não dá para dizer")]
    public void O_veredito_diz_o_lado_em_palavras(Sinal sinal, bool maiorEMelhor, string esperado) =>
        Assert.Equal(esperado, Vereditos.De(sinal, maiorEMelhor));

    [Fact]
    public void O_detalhe_explica_a_margem()
    {
        Assert.Equal(
            "A diferença para a média fica entre +1,0 e +3,5 pontos.",
            Vereditos.Detalhe(Sinal.Forte, new Margem(1, 3.5), UnidadeNaTela.Porcento));
        Assert.Equal(
            "A diferença para a média fica entre -4 e 0: pode não haver diferença nenhuma.",
            Vereditos.Detalhe(Sinal.Igual, new Margem(-4, 0.2), UnidadeNaTela.Inteiro));
        Assert.EndsWith(
            "não passou em todos os testes.", Vereditos.Detalhe(Sinal.Incerto, new Margem(1, 2), UnidadeNaTela.Inteiro));
    }

    private static string Exemplo(string id) => Frio.Explicacoes.Single(e => e.Id == id).Exemplo;
}
