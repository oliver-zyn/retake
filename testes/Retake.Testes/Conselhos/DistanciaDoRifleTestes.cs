using Retake.Analise;
using Retake.Analise.Conselhos;
using Retake.Testes.Analise;
using static Retake.Testes.Conselhos.Sinteticas;

namespace Retake.Testes.Conselhos;

/// <summary>De perto contra de longe, com os dois de Vandal ou Phantom.</summary>
public class DistanciaDoRifleTestes
{
    /// <summary>De perto ganha 4 de cada 10, e de longe, 6. Uma partida de Sova contra outro Sova.</summary>
    private static readonly Historico PiorDePerto = Dias(40, p => Duelos(Duelos(p, 4, 6, metros: 5), 6, 4, metros: 30));

    private static readonly Historico PiorDeLonge = Dias(40, p => Duelos(Duelos(p, 6, 4, metros: 5), 4, 6, metros: 30));

    [Theory]
    [InlineData("Vandal", "Vandal", "Vandal", 1)]
    [InlineData("Phantom", "Vandal", "Phantom", 1)]
    [InlineData("Vandal", "Phantom", "Vandal", 1)]
    [InlineData("Vandal", "Operator", "Vandal", 0)] // o inimigo não estava de rifle
    [InlineData("Vandal", "Sheriff", "Vandal", 0)] // eco do inimigo
    [InlineData("Ghost", "Vandal", "Vandal", 0)] // pegou a Vandal do chão
    [InlineData("Vandal", "Vandal", "Phantom", 0)] // trocou de arma no meio do round
    [InlineData("Vandal", "Vandal", "Classic", 0)]
    [InlineData("Vandal", "Vandal", null, 0)] // matou com habilidade
    [InlineData(null, "Vandal", "Vandal", 0)]
    public void So_conta_o_duelo_em_que_os_dois_compraram_rifle_e_a_kill_foi_com_ele(
        string? minha, string? doInimigo, string? daKill, int duelos)
    {
        foreach (var (autor, vitima) in (IEnumerable<(string, string)>)[("eu", "b1"), ("b1", "eu")])
        {
            var historico = Dias(1, p => p.Round(Time.Red, r => r
                .Arma(autor, minha).Arma(vitima, doInimigo).Longe("b1", 5).Kill(10, autor, vitima, arma: daKill)));

            var perto = SomaDe(historico, Metricas.RiflePerto);
            Assert.Equal((duelos, autor == "eu" ? duelos : 0), (perto.Amostra, perto.Soma));
        }
    }

    [Fact]
    public void Quem_matou_com_outra_arma_no_round_nao_entra_nem_quando_perde()
    {
        var eu = Dias(1, p => p.Round(Time.Blue, r => Vandals(r).Longe("b1", 5)
            .Kill(5, "eu", "b2", arma: "Classic").Kill(10, "b1", "eu", arma: "Vandal")));
        var inimigo = Dias(1, p => p.Round(Time.Red, r => Vandals(r).Longe("b1", 5)
            .Kill(5, "b1", "r2", arma: "Classic").Kill(10, "eu", "b1", arma: "Vandal")));
        var comHabilidade = Dias(1, p => p.Round(Time.Red, r => Vandals(r).Longe("b1", 5)
            .Kill(5, "b1", "r2").Kill(10, "eu", "b1", arma: "Vandal")));

        Assert.Equal((0, 0), (SomaDe(eu, Metricas.RiflePerto).Amostra, SomaDe(inimigo, Metricas.RiflePerto).Amostra));
        Assert.Equal(1, SomaDe(comHabilidade, Metricas.RiflePerto).Amostra);
    }

    [Theory]
    [InlineData(9.9, 1, 0, 0)]
    [InlineData(10, 0, 1, 0)]
    [InlineData(24.9, 0, 1, 0)]
    [InlineData(25, 0, 0, 1)]
    public void As_faixas_sao_as_dos_outros_duelos(double metros, int perto, int medio, int longe)
    {
        var historico = Dias(1, p => Duelos(p, 1, 0, metros));

        Metrica[] deRifle = [Metricas.RiflePerto, Metricas.RifleLonge];
        Metrica[] todos = [Metricas.DueloPerto, Metricas.DueloMedio, Metricas.DueloLonge];
        Assert.Equal([perto, longe], deRifle.Select(m => SomaDe(historico, m).Amostra));
        Assert.Equal([perto, medio, longe], todos.Select(m => SomaDe(historico, m).Amostra));
    }

    [Fact]
    public void Entra_um_candidato_so_o_da_distancia_em_que_ele_vai_pior()
    {
        Assert.Equal(
            "rifle-perto | Duelo de rifle ganho perto (até 10 m) | Duelo de rifle ganho longe (25 m ou mais) | OutraSituacao",
            Descrever(PiorDePerto));
        Assert.Equal(
            "rifle-longe | Duelo de rifle ganho longe (25 m ou mais) | Duelo de rifle ganho perto (até 10 m) | OutraSituacao",
            Descrever(PiorDeLonge));

        static string Descrever(Historico historico)
        {
            var c = Rifle(historico);
            Assert.Equal(["MesmoLadoDoMapa"], c.OutrasTentativas.Take(1).Select(t => t.Method.Name));
            Assert.Equal(2, c.OutrasTentativas.Count);
            Assert.Null(c.Forte);
            var custos = new Custos(historico);
            Assert.Equal(custos.CasosPorRound(c.Metrica, Recorte.Geral) * custos.Duelo, c.Peso(custos), 9);
            return $"{c.Id} | {c.Metrica.Nome} | {c.Contra!.Nome} | {c.Regua}";
        }
    }

    [Fact]
    public void O_conselho_compara_as_duas_distancias_dele()
    {
        var perto = Avaliar(PiorDePerto, Rifle(PiorDePerto));
        var longe = Avaliar(PiorDeLonge, Rifle(PiorDeLonge));

        Assert.Equal((Certeza.Alta, Sinal.Fraco), (perto.Certeza, perto.Sinal));
        Assert.Equal(
            "Com os dois de Vandal ou Phantom, você ganha 40,0% dos duelos de perto, até 10 m, e 60,0% de longe, a mais de 25 m.",
            perto.Candidato.Fraco!(perto.Fatos).Frase);
        Assert.Equal(("de perto", "de longe"), (perto.RotuloDoValor, perto.RotuloDaReferencia));
        Assert.Equal(
            "Com os dois de Vandal ou Phantom, você ganha 40,0% dos duelos de longe, a mais de 25 m, e 60,0% de perto, até 10 m.",
            longe.Candidato.Fraco!(longe.Fatos).Frase);
        Assert.Equal(("de longe", "de perto"), (longe.RotuloDoValor, longe.RotuloDaReferencia));
    }

    [Fact]
    public void O_que_e_do_lado_do_mapa_nao_vira_conselho_de_distancia()
    {
        // No ataque ele ganha 1 em 3, quase sempre de perto; na defesa, 2 em 3, quase sempre de longe
        var historico = Dias(40, p =>
        {
            Duelos(Duelos(p, 2, 4, metros: 5), 1, 2, metros: 30).Rounds(2, Time.Red);
            return Duelos(Duelos(p, 2, 1, metros: 5), 4, 2, metros: 30);
        });

        var avaliacao = Avaliar(historico, Rifle(historico));

        Assert.True(avaliacao.Margem.SeparaDoAcaso);
        Assert.Null(avaliacao.Certeza);
        Assert.Equal(Desfecho.Derrubou, avaliacao.Tentativa("É o lado").Desfecho);
    }

    [Fact]
    public void O_que_e_das_armas_nao_vira_conselho_de_distancia()
    {
        var historico = Dias(40, p =>
        {
            Duelos(Duelos(p, 2, 4, metros: 5, minha: "Phantom"), 1, 2, metros: 30, minha: "Phantom");
            return Duelos(Duelos(p, 2, 1, metros: 5), 4, 2, metros: 30);
        });

        var avaliacao = Avaliar(historico, Rifle(historico) with { OutrasTentativas = [Rifle(historico).OutrasTentativas[1]] });

        Assert.Null(avaliacao.Certeza);
        Assert.Equal(Desfecho.Derrubou, avaliacao.Tentativa("É a arma").Desfecho);
    }

    [Fact]
    public void O_que_acontece_com_todo_mundo_do_agente_nao_vira_conselho()
    {
        // Quem joga de Jett do outro lado também ganha 4 em 10 de perto e 6 em 10 de longe
        var historico = Dias(40, p =>
        {
            p.Agente("eu", "Jett").Agente("b1", "Jett");
            foreach (var (eu, inimigo, vencedor) in (IEnumerable<(string, string, Time)>)[("eu", "b2", Time.Red), ("b1", "r2", Time.Blue)])
            {
                Duelos(p, 4, 6, metros: 5, eu: eu, inimigo: inimigo, vencedor: vencedor);
                Duelos(p, 6, 4, metros: 30, eu: eu, inimigo: inimigo, vencedor: vencedor);
            }

            return p;
        });

        var avaliacao = Avaliar(historico, Rifle(historico));

        Assert.Equal((null, Desfecho.Derrubou), (avaliacao.Certeza, avaliacao.Tentativa("É por causa do agente").Desfecho));
    }

    [Fact]
    public void Jogar_melhor_com_o_agente_que_duela_mais_de_longe_nao_vira_conselho()
    {
        // Com cada agente ele ganha o mesmo de perto e de longe: 6 em 10 de Jett, que duela mais de longe, e 4 em 10 de Sova
        var historico = Dias(40, (p, i) =>
        {
            var agente = i % 2 == 0 ? "Jett" : "Sova";
            p.Agente("eu", agente).Agente("b1", agente);
            Duelos(Duelos(p, 5, 5, metros: 5, eu: "b1", inimigo: "r2", vencedor: Time.Blue), 5, 5, metros: 30, eu: "b1", inimigo: "r2", vencedor: Time.Blue);
            return i % 2 == 0
                ? Duelos(Duelos(p, 3, 2, metros: 5, inimigo: "b2"), 9, 6, metros: 30, inimigo: "b2")
                : Duelos(Duelos(p, 6, 9, metros: 5, inimigo: "b2"), 2, 3, metros: 30, inimigo: "b2");
        });

        var avaliacao = Avaliar(historico, Rifle(historico));

        Assert.True(avaliacao.Margem.SeparaDoAcaso);
        Assert.Equal((null, Desfecho.Derrubou), (avaliacao.Certeza, avaliacao.Tentativa("É por causa do agente").Desfecho));
    }

    [Theory]
    [InlineData("É o lado")]
    [InlineData("É a arma")]
    public void Uma_partida_com_as_duas_distancias_nao_responde_pelas_outras(string teste)
    {
        // Tudo o que é de perto é no ataque e de Phantom; de longe, na defesa e de Vandal. Só na Bind os dois se misturam
        var historico = Dias(41, (p, i) => i == 40
            ? Duelos(Duelos(p.No("Bind"), 0, 1, metros: 5, minha: "Phantom"), 1, 0, metros: 30, minha: "Phantom")
            : Duelos(
                Duelos(Duelos(p, 4, 6, metros: 5, minha: "Phantom").Rounds(1, Time.Red), 6, 4, metros: 30),
                1, 1, metros: 5, eu: "r3", inimigo: "b3"));

        var avaliacao = Avaliar(historico, Rifle(historico));

        Assert.Equal(Desfecho.NaoFechou, avaliacao.Tentativa(teste).Desfecho);
        Assert.StartsWith("Não há duelos bastantes", avaliacao.Tentativa(teste).Resultado);
        Assert.NotEqual(Certeza.Alta, avaliacao.Certeza);
    }

    [Fact]
    public void O_custo_conta_os_duelos_da_distancia_em_que_ele_vai_pior()
    {
        var historico = Dias(20, p => Duelos(Duelos(p, 2, 4, metros: 5), 9, 6, metros: 30));
        var custos = new Custos(historico);

        Assert.Equal(6.0 / 22, custos.CasosPorRound(Metricas.RiflePerto, Recorte.Geral), 9);
        Assert.Equal(6.0 / 22 * custos.Duelo, Rifle(historico).Peso(custos), 9);
    }

    [Theory]
    [InlineData(10, true)]
    [InlineData(9, false)]
    public void A_outra_distancia_tambem_precisa_estar_em_dez_partidas(int comLonge, bool ha)
    {
        var historico = Dias(20, (p, i) =>
        {
            Duelos(p, 4, 6, metros: 5);
            return i < comLonge ? Duelos(p, 9, 6, metros: 30) : p;
        });

        Assert.Equal("rifle-perto", Rifle(historico).Id);
        Assert.Equal(ha, new Banca(historico, TimeZoneInfo.Utc).TemAmostra(Rifle(historico)));
    }

    /// <summary>Um gráfico contra os outros diria que ele vai bem, ao lado de um conselho que diz que ele vai mal.</summary>
    [Fact]
    public void A_prova_mostra_as_duas_distancias_dele_e_a_margem_entre_elas()
    {
        var historico = Simulador.Historico(90_000, partidas: 200, new Perfil { Habilidade = 0.5, QuedaDePerto = 0.51 });
        var ponto = Assert.Single(Conselheiro.Relatar(historico, TimeZoneInfo.Utc).Consertar, p => p.Id == "rifle-perto");

        Assert.Null(ponto.Grafico);
        Assert.Equal(("de perto", "de longe"), (ponto.RotuloValor, ponto.RotuloReferencia));
        Assert.InRange(ponto.Referencia - ponto.Valor, 8, 12);
        Assert.InRange(ponto.Valor - ponto.Referencia, ponto.MargemDaDiferenca.De, ponto.MargemDaDiferenca.Ate);
        Assert.True(ponto.MargemDaDiferenca.Ate < 0);
    }

    [Fact]
    public void A_linha_das_armas_tambem_sai_quando_ha_arma_recomendada()
    {
        var historico = Dias(40, p =>
        {
            Duelos(Duelos(p, 4, 1, metros: 5), 4, 1, metros: 30);
            return Duelos(Duelos(p, 1, 4, metros: 5, minha: "Phantom"), 1, 4, metros: 30, minha: "Phantom");
        });

        var escolha = EscolhaDeArma.Montar(new Banca(historico, TimeZoneInfo.Utc), new Mira([], null) { ComoContamos = "" });

        Assert.Equal("Vandal", escolha.Recomendada);
        Assert.NotNull(escolha.Distancia);
    }

    [Fact]
    public void A_chance_de_sorte_conta_partidas_e_nao_duelos()
    {
        // A mesma soma: em quarenta partidas, ou toda em quatro
        Razao[] Repartir(int partidas, double ganhos) =>
            [.. Enumerable.Range(0, 40).Select(i => i < partidas ? new Razao(ganhos * 400 / partidas, 400.0 / partidas) : Razao.SemAmostra)];
        double Chance(int partidas) =>
            Embaralhamento.ChanceTrocandoAsSituacoes(Repartir(partidas, 0.4), Repartir(partidas, 0.6), vezes: 2000);

        Assert.InRange(Chance(40), 0, 0.001);
        Assert.InRange(Chance(4), 0.08, 0.18); // 2 em 16: as quatro moedas iguais
        Assert.Equal(1, Embaralhamento.ChanceTrocandoAsSituacoes(Repartir(40, 0.5), Repartir(40, 0.5), vezes: 200));
    }

    [Theory]
    [InlineData("duelo-perto", 1, 2, "rifle-perto")] // diz o mesmo e custa menos
    [InlineData("duelo-perto", 2, 1, "duelo-perto")]
    [InlineData("duelo-longe", 1, 2, "rifle-perto")] // diria o contrário
    [InlineData("duelo-longe", 2, 1, "duelo-longe")]
    [InlineData("duelo-medio", 1, 2, "rifle-perto duelo-medio")]
    [InlineData("mira-vandal", 1, 2, "rifle-perto mira-vandal")] // mira ruim pesa em toda distância
    [InlineData("mira-vandal", 2, 1, "mira-vandal rifle-perto")]
    public void Dois_conselhos_de_distancia_nao_aparecem_juntos(string outro, double custoDoOutro, double custo, string esperados)
    {
        var escolhidos = Conselheiro.EscolherOQueConsertar([Achado(outro, -1, custoDoOutro), Achado("rifle-perto", -1, custo)]);

        Assert.Equal(esperados.Split(' '), escolhidos.Select(a => a.Candidato.Id));
    }

    [Fact]
    public void Fique_de_olho_nao_tira_a_vaga_de_um_conselho_certo()
    {
        var escolhidos = Conselheiro.EscolherOQueConsertar(
            [Achado("duelo-perto", -1, custo: 1), Achado("rifle-perto", -1, custo: 20) with { Certeza = Certeza.Baixa }]);

        Assert.Equal(["duelo-perto"], escolhidos.Select(a => a.Candidato.Id));
    }

    [Fact]
    public void Quem_deve_treinar_de_perto_nao_le_procure_o_duelo_de_perto()
    {
        Avaliacao[] avaliacoes = [Achado("rifle-perto", -1, 1), Achado("duelo-perto", 1, 3), Achado("duelo-longe", 1, 2)];

        Assert.Equal(["duelo-longe"], Manter(Conselheiro.EscolherOQueConsertar(avaliacoes)));
        Assert.Equal(["duelo-perto"], Manter([]));

        IEnumerable<string> Manter(List<Avaliacao> consertar) =>
            Conselheiro.EscolherOQueManter(avaliacoes, consertar, soCertezaAlta: false).Select(a => a.Candidato.Id);
    }

    [Fact]
    public void A_linha_das_armas_diz_onde_ele_ganha_mais()
    {
        Assert.Equal(
            "Você ganha mais duelos de longe: 60% a mais de 25 m, contra 40% de perto, até 10 m.", LinhaDe(PiorDePerto)!.Frase);
        Assert.Equal(
            "Você ganha mais duelos de perto: 60% até 10 m, contra 40% de longe, a mais de 25 m.", LinhaDe(PiorDeLonge)!.Frase);
        Assert.Equal(
            "Na distância só entram duelos em que os dois estavam de Vandal ou Phantom: 400 de perto e 400 de longe. "
            + "De perto menos de longe fica entre -20,0 e -20,0 pontos.",
            LinhaDe(PiorDePerto)!.Conta);
        Assert.Equal("De rifle, você ganha mais de longe: 60%, contra 40% de perto.", LinhaDe(PiorDePerto)!.Curta);
        Assert.Equal("De rifle, você ganha mais de perto: 60%, contra 40% de longe.", LinhaDe(PiorDeLonge)!.Curta);
    }

    [Fact]
    public void Diferenca_que_pode_ser_acaso_nao_diz_onde_ele_ganha_mais()
    {
        // De perto, dias de 8 e de 2 em 10; de longe, sempre 6 em 10
        var historico = Dias(41, (p, i) => Duelos(Duelos(p, i % 2 == 0 ? 8 : 2, i % 2 == 0 ? 2 : 8, metros: 5), 6, 4, metros: 30));

        Assert.Equal(
            "Você ganha 51% dos duelos de perto, até 10 m, e 60% de longe, a mais de 25 m. A diferença pode ser acaso.",
            LinhaDe(historico)!.Frase);
        Assert.Equal("De rifle, 51% de perto e 60% de longe: pode ser acaso.", LinhaDe(historico)!.Curta);
    }

    [Theory]
    [InlineData(10, 10, true)]
    [InlineData(9, 10, false)]
    [InlineData(10, 9, false)]
    public void Sem_cem_duelos_em_cada_distancia_nao_ha_linha_nem_conselho(int dePerto, int deLonge, bool ha)
    {
        var historico = Dias(10, p => Duelos(Duelos(p, 0, dePerto, metros: 5), deLonge, 0, metros: 30));

        Assert.Equal(ha, LinhaDe(historico) is not null);
        Assert.Equal(ha, Candidatos.Para(historico).Any(c => c.Id == "rifle-perto"));
    }

    private static Razao SomaDe(Historico historico, Metrica metrica) =>
        historico.SerieDe(metrica, Recorte.Geral)?.Jogador.Aggregate((a, b) => a + b) ?? Razao.SemAmostra;

    private static Candidato Rifle(Historico historico) =>
        Assert.Single(Candidatos.Para(historico), c => c.Id.StartsWith("rifle-", StringComparison.Ordinal));

    private static DueloPorDistancia? LinhaDe(Historico historico) =>
        EscolhaDeArma.Montar(new Banca(historico, TimeZoneInfo.Utc), new Mira([], null) { ComoContamos = "" }).Distancia;

    /// <summary>O candidato de verdade, com o lado e o custo dados.</summary>
    private static Avaliacao Achado(string id, double diferenca, double custo) => new()
    {
        Candidato = Candidatos.Para(PiorDePerto).Single(c => c.Id == id),
        Regua = Regua.Partida,
        Comparacao = new Comparacao(diferenca, 0, 1, 1, new Margem(diferenca, diferenca)),
        Margem = new Margem(diferenca, diferenca),
        Fator = 1,
        Partidas = 100,
        PartidasDoHistorico = 200,
        Testados = 1,
        Certeza = Certeza.Alta,
        Custo = custo,
    };

    private static Historico Dias(int quantos, Func<PartidaFabricada, PartidaFabricada> montar) => Dias(quantos, (p, _) => montar(p));

    private static Historico Dias(int quantos, Func<PartidaFabricada, int, PartidaFabricada> montar) =>
        PorDia(quantos, _ => 100, montar);

    /// <summary>Um duelo por round, com o inimigo a tantos metros.</summary>
    private static PartidaFabricada Duelos(
        PartidaFabricada partida,
        int ganhos,
        int perdidos,
        double metros,
        string minha = "Vandal",
        string eu = "eu",
        string inimigo = "b1",
        Time vencedor = Time.Red)
    {
        return partida
            .Rounds(ganhos, vencedor, r => Armar(r).Kill(10, eu, inimigo, arma: minha))
            .Rounds(perdidos, vencedor == Time.Red ? Time.Blue : Time.Red, r => Armar(r).Kill(10, inimigo, eu, arma: "Vandal"));

        RoundFabricado Armar(RoundFabricado r) => r.Arma(eu, minha).Arma(inimigo, "Vandal").Longe(inimigo, metros);
    }

    private static RoundFabricado Vandals(RoundFabricado r) => r.Arma("eu", "Vandal").Arma("b1", "Vandal").Arma("b2", "Vandal").Arma("r2", "Vandal");
}
