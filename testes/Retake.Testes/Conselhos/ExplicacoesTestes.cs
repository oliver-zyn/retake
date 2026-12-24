using Retake.Analise;
using Retake.Analise.Conselhos;
using static Retake.Testes.Conselhos.Sinteticas;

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

        var aCada = Math.Round(RoundsPorPartida / Frio.Numeros.Single(n => n.Id == "fb").Valor);
        Assert.EndsWith($"a primeira kill é sua em cerca de 1 a cada {aCada} rounds.", Exemplo("fb"));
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

    [Theory]
    [InlineData(0.04, 20, "Com 0,0 por partida, quase nunca a primeira kill é sua.")]
    [InlineData(2.4, 24, "Com 2,4 por partida, a primeira kill é sua em cerca de 1 a cada 10 rounds.")]
    [InlineData(20, 21, "Com 20,0 por partida, em quase todo round a primeira kill é sua.")]
    public void Fb_por_partida_vira_um_a_cada_tantos_rounds(double porPartida, int rounds, string esperado)
    {
        var banca = new Banca(PorDia(20, _ => 100, (p, _) => p.Rounds(rounds - 1, Time.Red, r => r.Kill(5, "eu", "b1"))), TimeZoneInfo.Utc);
        var numero = Frio.Numeros.Single(n => n.Id == "fb") with { Valor = porPartida };

        Assert.Equal(esperado, Explicacoes.DosNumeros([numero], banca).Single().Exemplo);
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
    [InlineData(Sinal.Forte, 1, 3, true, "Acima da média")]
    [InlineData(Sinal.Fraco, -3, -1, true, "Abaixo da média")]
    [InlineData(Sinal.Forte, -3, -1, false, "Melhor que a média")]
    [InlineData(Sinal.Fraco, 1, 3, false, "Pior que a média")]
    [InlineData(Sinal.Igual, -1, 1, true, "Na média")]
    [InlineData(Sinal.Incerto, -9, 9, true, "Ainda não dá para dizer")]
    [InlineData(Sinal.Incerto, 1, 3, true, "Acima, sem certeza")]
    [InlineData(Sinal.Incerto, -3, -1, true, "Abaixo, sem certeza")]
    [InlineData(Sinal.Incerto, 1, 3, false, "Pior, sem certeza")]
    [InlineData(Sinal.Incerto, -3, -1, false, "Melhor, sem certeza")]
    public void O_veredito_diz_o_lado_em_palavras(Sinal sinal, double de, double ate, bool maiorEMelhor, string esperado) =>
        Assert.Equal(esperado, Vereditos.De(sinal, new Margem(de, ate), maiorEMelhor));

    [Theory]
    [InlineData(-14, 14, true)]
    [InlineData(-16, 16, false)]
    [InlineData(-1, 27, true)]
    [InlineData(1, 3, false)] // estreita, mas fora do zero
    public void So_cabe_na_media_a_margem_estreita_que_passa_pelo_zero(double de, double ate, bool cabe) =>
        Assert.Equal(cabe, Vereditos.CabeNaMedia(new Margem(de, ate), media: 100, Metricas.Headshots));

    /// <summary>Na unidade da métrica, como a margem chega da conta: o KAST é uma fração.</summary>
    [Theory]
    [InlineData("kast", 0.70, -0.039, 0.01, true)]
    [InlineData("kast", 0.70, -0.041, 0.01, false)]
    [InlineData("kast", 0.70, -0.01, 0.039, true)]
    [InlineData("kast", 0.70, -0.01, 0.041, false)]
    [InlineData("adr", 140, -13.9, 9, true)]
    [InlineData("adr", 140, -14.1, 9, false)]
    [InlineData("adr", 140, -9, 13.9, true)]
    [InlineData("adr", 140, -9, 14.1, false)]
    [InlineData("acs", 200, -19.9, 9, true)]
    [InlineData("acs", 200, -20.1, 9, false)]
    [InlineData("acs", 200, -9, 19.9, true)]
    [InlineData("acs", 200, -9, 20.1, false)]
    // Nos outros, vale meia margem de até 15% da média
    [InlineData("kd", 1, -0.10, 0.18, true)]
    [InlineData("kd", 1, -0.10, 0.22, false)]
    [InlineData("vandal", 0.27, -0.045, 0.02, true)]
    // Perto da média, mas quase fora do zero
    [InlineData("adr", 140, -1, 13, false)]
    public void No_kast_no_adr_e_no_acs_a_margem_inteira_fica_perto_da_media(string id, double media, double de, double ate, bool naMedia)
    {
        var avaliacao = new Avaliacao
        {
            Candidato = new Candidato
            {
                Id = id,
                Nome = id,
                Historia = id,
                Metrica = id switch
                {
                    "kast" => Metricas.Kast,
                    "adr" => Metricas.Adr,
                    "acs" => Metricas.Acs,
                    "vandal" => Metricas.HeadshotsPorArma["Vandal"],
                    _ => Metricas.KillsPorMorte,
                },
                Regua = Regua.Partida,
                Peso = _ => 0,
            },
            Regua = Regua.Partida,
            Comparacao = new Comparacao(media + (de + ate) / 2, media, 100, 900, new Margem(de, ate)),
            Margem = new Margem(de, ate),
            Fator = 1,
            Partidas = 100,
            PartidasDoHistorico = 100,
            Testados = 1,
        };

        Assert.Equal(naMedia ? Sinal.Igual : Sinal.Incerto, avaliacao.Sinal);
    }

    /// <summary>Históricos de vários tamanhos, de quem joga igual aos outros e de quem joga um pouco melhor.</summary>
    [Theory]
    [InlineData(1, 200, 0)]
    [InlineData(2, 60, 0.2)]
    [InlineData(3, 120, 0.3)]
    [InlineData(4, 200, 0.3)]
    [InlineData(5, 30, -0.3)]
    public void O_veredito_nunca_contradiz_a_margem(int semente, int partidas, double habilidade)
    {
        var relatorio = Relatorios.De(semente, partidas, new Perfil { Habilidade = habilidade });
        var numeros = relatorio.Numeros.Concat(relatorio.Filtro.Cortes.SelectMany(c => c.Numeros));
        var armas = relatorio.Mira.Armas.Concat(relatorio.Filtro.Cortes.SelectMany(c => c.Mira.Armas));

        Assert.All(numeros, n => Conferir(n.Id, n.Veredito, n.MargemDaDiferenca, n.Outros));
        Assert.All(armas, a => Conferir(a.Arma, a.Veredito, a.MargemDaDiferenca, a.Media));

        static void Conferir(string id, string veredito, Margem margem, double media)
        {
            Assert.Equal(veredito is "Na média" or "Ainda não dá para dizer", !margem.SeparaDoAcaso);
            if (veredito != "Na média")
                return;

            // Na unidade da tela, em que o KAST vai de 0 a 100
            var pontaMaisLonge = Math.Max(-margem.De, margem.Ate);
            switch (id)
            {
                case "kast":
                    Assert.True(pontaMaisLonge <= 4);
                    break;
                case "adr" or "acs":
                    Assert.True(pontaMaisLonge <= 0.10 * media);
                    break;
                default:
                    Assert.True((margem.Ate - margem.De) / 2 <= 0.15 * media);
                    break;
            }
        }
    }

    [Fact]
    public void O_detalhe_explica_a_margem()
    {
        Assert.Equal(
            "A diferença para a média fica entre +1,0 e +3,5 pontos.",
            Vereditos.Detalhe(Sinal.Forte, new Margem(1, 3.5), UnidadeNaTela.Porcento));
        Assert.Equal(
            "A diferença para a média fica entre -4 e 0: pode não haver diferença nenhuma.",
            Vereditos.Detalhe(Sinal.Igual, new Margem(-4, 0.2), UnidadeNaTela.Inteiro));
        Assert.Equal(
            "A diferença para a média fica entre -9 e +4: ainda pode ser para um lado ou para o outro.",
            Vereditos.Detalhe(Sinal.Incerto, new Margem(-9, 4), UnidadeNaTela.Inteiro));
        Assert.EndsWith(
            "Parece real, mas não passou em todos os testes.", Vereditos.Detalhe(Sinal.Incerto, new Margem(1, 2), UnidadeNaTela.Inteiro));
    }

    private static string Exemplo(string id) => Frio.Explicacoes.Single(e => e.Id == id).Exemplo;
}
