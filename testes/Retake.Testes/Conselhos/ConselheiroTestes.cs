using Retake.Analise;
using Retake.Analise.Conselhos;
using Retake.Testes.Analise;
using static Retake.Testes.Conselhos.Sinteticas;

namespace Retake.Testes.Conselhos;

/// <summary>Como os achados viram um relatório: fases, ordem, histórias, textos e as partes só para ler.</summary>
public class ConselheiroTestes
{
    private static readonly Relatorio Frio = Relatorios.De(semente: 1, partidas: 200, Relatorios.FrioNaPrimeira);

    [Fact]
    public void Menos_de_vinte_partidas_nao_dao_relatorio()
    {
        var erro = Assert.Throws<PoucasPartidasException>(() => Relatar(PorDia(19, _ => 100)));

        Assert.Equal(19, erro.Partidas);
        Assert.Equal(20, Relatar(PorDia(20, _ => 100)).Amostra.Partidas);
    }

    [Theory]
    [InlineData(20, Fase.Numeros, 80)]
    [InlineData(99, Fase.Numeros, 1)]
    [InlineData(100, Fase.Completo, 0)]
    [InlineData(120, Fase.Completo, 0)]
    public void Conselho_so_com_cem_partidas(int partidas, Fase fase, int faltam)
    {
        var relatorio = Relatar(PorDia(partidas, _ => 100));

        Assert.Equal((fase, faltam), (relatorio.Fase, relatorio.FaltamParaConselhos));
        Assert.NotEmpty(relatorio.Numeros);
    }

    /// <summary>Quem mostra o relatório já diz quantas faltam: no resumo, a conta apareceria duas vezes.</summary>
    [Theory]
    [InlineData(20)]
    [InlineData(99)]
    public void Com_menos_de_cem_partidas_o_resumo_so_fala_do_ponto_forte(int partidas)
    {
        var semForte = Relatar(PorDia(partidas, _ => 100));
        var comForte = Relatorios.De(semente: 1, partidas: 99, new Perfil { QuedaNaPrimeira = 2, Habilidade = 1 });

        Assert.Equal("Nenhum ponto forte se separou do acaso ainda.", semForte.Resumo);
        Assert.Matches("^(O que você faz de melhor|O seu primeiro ponto forte|Um ponto a seu favor) é [^.]+\\.$", comForte.Resumo);
    }

    [Fact]
    public void Com_menos_de_cem_partidas_nao_ha_conselho_e_so_fica_o_ponto_forte_de_certeza_alta()
    {
        // Um defeito e uma virtude enormes, que com cem partidas apareceriam
        var perfil = new Perfil { QuedaNaPrimeira = 2, Habilidade = 1 };

        var antes = Relatorios.De(semente: 1, partidas: 99, perfil);
        var depois = Relatorios.De(semente: 1, partidas: 100, perfil);

        Assert.Empty(antes.Consertar);
        Assert.NotEmpty(antes.Manter);
        Assert.All(antes.Manter, p => Assert.Equal(Certeza.Alta, p.Certeza));
        Assert.NotEmpty(depois.Consertar);
    }

    [Fact]
    public void Com_menos_de_cem_partidas_o_ponto_forte_de_certeza_media_fica_de_fora()
    {
        // Com um pouco de habilidade sobram pontos fortes de certeza média, que só aparecem a partir de cem partidas
        var perfil = new Perfil { Habilidade = 0.3 };
        var historico = Simulador.Historico(semente: 2, partidas: 99, perfil);
        var avaliacoes = new Avaliador(new Banca(historico, TimeZoneInfo.Utc)).Avaliar(Candidatos.Para(historico));

        Assert.Contains(
            Conselheiro.EscolherOQueManter(avaliacoes, [], soCertezaAlta: false), a => a.Certeza == Certeza.Media);
        Assert.DoesNotContain(Relatar(historico).Manter, p => p.Certeza != Certeza.Alta);
    }

    [Fact]
    public void A_margem_escrita_esta_na_unidade_do_numero()
    {
        Assert.All(Frio.Numeros, n =>
        {
            var margem = System.Text.RegularExpressions.Regex.Match(n.Detalhe, @"entre (\S+) e ([^\s:]*\d)");
            Assert.Equal((Escrita(n, n.MargemDaDiferenca.De), Escrita(n, n.MargemDaDiferenca.Ate)), (margem.Groups[1].Value, margem.Groups[2].Value));
            Assert.InRange(n.Valor - n.Outros, n.MargemDaDiferenca.De, n.MargemDaDiferenca.Ate);
        });

        static string Escrita(Numero n, double ponta)
        {
            var texto = n.Unidade.Escrever(ponta).TrimEnd('%');
            return n.Unidade.Arredondar(ponta) > 0 ? "+" + texto : texto;
        }
    }

    [Fact]
    public void Nada_a_consertar_e_uma_resposta()
    {
        var relatorio = Relatar(PorDia(100, _ => 100));

        Assert.Empty(relatorio.Consertar);
        Assert.StartsWith("Nada a consertar", relatorio.Resumo);
    }

    [Fact]
    public void Ponto_a_consertar_vem_com_prova_palpite_e_treino()
    {
        var ponto = Frio.Consertar[0];

        Assert.Equal("Aqueça antes da primeira", ponto.Titulo);
        Assert.Equal((UnidadeNaTela.Saldo, "nas outras"), (ponto.Unidade, ponto.RotuloReferencia));
        Assert.Equal(5, ponto.Tentativas.Count);
        Assert.Equal(4, ponto.Grafico!.Barras.Count);
        Assert.Equal([true, false, false, false], ponto.Grafico.Barras.Select(b => b.Destaque));
        Assert.Equal(ponto.Valor, ponto.Grafico.Barras[0].Valor, 9);
        Assert.NotEmpty(ponto.Causa!.Palpite);
        Assert.StartsWith("As partidas mostram a queda, não o motivo.", ponto.Causa.Ressalva);
        Assert.DoesNotContain("palpite", ponto.Causa.Ressalva);
        Assert.NotNull(ponto.Treino);
        Assert.Null(ponto.PorQueNaoMais);
    }

    /// <summary>A caixa da causa abre com "É um palpite", e o texto dela não repete.</summary>
    [Fact]
    public void Nenhuma_causa_repete_que_e_palpite()
    {
        var consertos = Candidatos.Para(PorDia(20, _ => 100, (p, _) => p.Agente("eu", "Jett")))
            .Where(c => c.Fraco is not null)
            .SelectMany(c => (Conserto[])[c.Fraco!(AlgunsFatos), c.Fraco(AlgunsFatos with { Partidas = 84 })])
            .ToArray();

        Assert.True(consertos.Length > 40);
        Assert.All(consertos, c => Assert.DoesNotContain("palpite", c.Palpite + c.Ressalva, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void A_frase_diz_o_tamanho_da_diferenca_e_nao_o_valor()
    {
        // Joga bem, e na primeira só um pouco pior que os outros: o valor e a diferença são números bem distintos
        var ponto = Relatorios.De(semente: 1, partidas: 100, new Perfil { QuedaNaPrimeira = 2, Habilidade = 1 }).Consertar[0];
        var rounds = Math.Round(ponto.Referencia - ponto.Valor);

        Assert.NotEqual(rounds, Math.Round(Math.Abs(ponto.Valor)));
        Assert.StartsWith(
            $"Na primeira partida da sessão você rende menos que nas outras: cerca de {rounds} rounds a menos a cada 10 primeiras partidas",
            ponto.Frase);
    }

    [Fact]
    public void Quem_rende_menos_le_a_menos_e_quem_rende_mais_le_a_mais()
    {
        var fatos = new Fatos("1", "4", "cerca de 3 rounds", 3, new Curtos("1", "4", "3 rounds"), 0, 40, 0.2, false, false, "");
        var comTamanho = Candidatos.Para(Simulador.Historico(1, 200))
            .Where(c => c.Fraco?.Invoke(fatos).Frase.Contains(fatos.Distancia, StringComparison.Ordinal) == true).ToArray();

        Assert.True(comTamanho.Length >= 3);
        Assert.All(comTamanho, c => Assert.Contains("cerca de 3 rounds a menos", c.Fraco!(fatos).Frase));
        Assert.All(comTamanho, c => Assert.Contains("cerca de 3 rounds a mais", c.Forte!(fatos).Frase));
    }

    [Fact]
    public void Saldo_sai_em_rounds_a_cada_dez_partidas_e_o_custo_conta_quanto_a_situacao_aparece()
    {
        var historico = Simulador.Historico(1, 200, Relatorios.FrioNaPrimeira);
        var saldo = historico.Analisar().Medicao(Metricas.Saldo, Recorte.NaSessao(1))!;
        var ponto = Frio.Consertar[0];

        var emDezPartidas = 10.0 * Frio.Amostra.Rounds / Frio.Amostra.Partidas;
        Assert.InRange(emDezPartidas, 130, 260);
        Assert.Equal(emDezPartidas * saldo.ContraSiMesmo!.Jogador, ponto.Valor, 9);
        Assert.Equal(emDezPartidas * saldo.ContraSiMesmo.Margem!.Value.De, ponto.MargemDaDiferenca.De, 9);
        Assert.Equal(
            (ponto.Referencia - ponto.Valor) * saldo.Amostra / Frio.Amostra.Rounds, ponto.Custo, 9);
        Assert.Equal($"Somando todas as suas partidas, custa {Escala.Rounds(ponto.Custo)} a cada 10.", ponto.Efeito);
    }

    [Fact]
    public void Saldo_de_uma_situacao_conta_quanto_ela_aparece()
    {
        var banca = new Banca(Simulador.Historico(1, 200, Relatorios.FrioNaPrimeira), TimeZoneInfo.Utc);
        var posPlant = Avaliar(banca.Historico, Candidatos.Para(banca.Historico).Single(c => c.Id == "pos-plant"));

        // Perder um round no pós-plant é perder um round: a diferença mostrada é a que ele custa em dez partidas
        Assert.Equal(
            Math.Abs(posPlant.Diferenca) * banca.Custos.RoundsEmDezPartidas
                * banca.Custos.CasosPorRound(Metricas.SaldoNoPosPlant, Recorte.Geral),
            Math.Abs(posPlant.Valor - posPlant.Referencia),
            9);
    }

    [Theory]
    [InlineData(0.4, "menos de 1 round")]
    [InlineData(-0.5, "cerca de 1 round")]
    [InlineData(1.4, "cerca de 1 round")]
    [InlineData(1.9, "cerca de 2 rounds")]
    [InlineData(-6.7, "cerca de 7 rounds")]
    public void Rounds_na_frase_saem_sem_casa_decimal(double quantos, string esperado) =>
        Assert.Equal(esperado, Escala.Rounds(quantos));

    [Theory]
    [InlineData(Certeza.Alta, -1, "Custa cerca de 2 rounds a cada 10 partidas.")]
    [InlineData(Certeza.Media, 1, "Rende cerca de 2 rounds a cada 10 partidas.")]
    [InlineData(Certeza.Baixa, -1, "Se não for acaso, custa cerca de 2 rounds a cada 10 partidas.")]
    public void Efeito_diz_quantos_rounds_por_partida_e_se_ainda_pode_ser_acaso(Certeza certeza, double diferenca, string esperado) =>
        Assert.Equal(esperado, Achado("dano", certeza, custo: 1.9, diferenca).Efeito);

    [Fact]
    public void Pontos_da_mesma_historia_nao_aparecem_duas_vezes_e_viram_apoio()
    {
        // Morrer longe do time também derruba o trade recebido
        var relatorio = Relatorios.De(semente: 1, partidas: 200, new Perfil { IsoladoAMais = 0.25 });

        var ids = relatorio.Consertar.Concat(relatorio.Manter).Select(p => p.Id).ToArray();

        Assert.Equal("morte-isolada", ids[0]);
        Assert.DoesNotContain("trade-recebido", ids);
        Assert.Contains(relatorio.Consertar[0].Apoio, a => a.Frase.StartsWith("Mortes com trade", StringComparison.Ordinal));
    }

    [Fact]
    public void Mira_diz_a_arma_e_manda_treinar_mira()
    {
        var relatorio = Relatorios.De(semente: 1, partidas: 200, new Perfil { HeadshotsAMenos = 0.09 });
        var ponto = relatorio.Consertar[0];
        var vandal = relatorio.Mira.Armas.Single(a => a.Arma == "Vandal");

        Assert.Equal("Treine a mira com a Vandal", ponto.Titulo);
        Assert.Contains("mira", ponto.Treino!.Titulo);
        Assert.Equal("mesmo elo", ponto.RotuloReferencia);
        Assert.Equal((ponto.Valor, ponto.Referencia, Sinal.Fraco), (vandal.Valor, vandal.Media, vandal.Sinal));
    }

    [Fact]
    public void Ha_no_maximo_tres_a_consertar_e_quatro_a_manter()
    {
        var pessimo = Relatorios.De(semente: 1, partidas: 200, new Perfil
        {
            QuedaNaPrimeira = 1,
            HeadshotsAMenos = 0.1,
            TradesPerdidos = 1,
            QuedaNoRetake = 2,
            CompraFracaAMais = 0.3,
        });
        var otimo = Relatorios.De(semente: 1, partidas: 200, new Perfil { Habilidade = 1 });

        Assert.Equal(3, pessimo.Consertar.Count);
        Assert.Equal(4, otimo.Manter.Count);
        Assert.Equal(pessimo.Consertar.OrderByDescending(p => p.Custo), pessimo.Consertar);
    }

    [Fact]
    public void Custo_e_pesado_pela_certeza_e_o_fique_de_olho_vai_por_ultimo_e_uma_vez_so()
    {
        var escolhidos = Conselheiro.EscolherOQueConsertar(
        [
            Achado("media", Certeza.Media, custo: 1.5),
            Achado("alta", Certeza.Alta, custo: 1),
            Achado("olho", Certeza.Baixa, custo: 9),
            Achado("outro-olho", Certeza.Baixa, custo: 8),
            Achado("forte", Certeza.Alta, custo: 9, diferenca: 1),
            Achado("caiu", null, custo: 9),
        ]);

        Assert.Equal(["alta", "media", "olho"], escolhidos.Select(a => a.Candidato.Id));
    }

    [Fact]
    public void Fique_de_olho_e_um_so_mesmo_com_lugar_sobrando()
    {
        var escolhidos = Conselheiro.EscolherOQueConsertar(
            [Achado("olho", Certeza.Baixa, custo: 9), Achado("outro-olho", Certeza.Baixa, custo: 8)]);

        Assert.Equal("olho", Assert.Single(escolhidos).Candidato.Id);
    }

    [Fact]
    public void Quem_so_joga_com_dois_agentes_recebe_um_conselho_de_agente()
    {
        var relatorio = Relatorios.De(
            semente: 1, partidas: 200, new Perfil { Agentes = ["Jett", "Neon"], AgenteRuim = "Neon", QuedaNoAgente = 0.9 });

        var deAgente = relatorio.Consertar.Concat(relatorio.Manter).Where(p => p.Id.StartsWith("agente-", StringComparison.Ordinal));

        Assert.Equal("agente-neon", Assert.Single(deAgente).Id);
    }

    [Fact]
    public void Resumo_so_fala_em_maior_custo_quando_e_o_maior()
    {
        var barato = Achado("mira", Certeza.Alta, custo: 0.5);
        var caro = Achado("retake", Certeza.Media, custo: 2.7);

        Assert.StartsWith("O que mais custa rounds a você é o dano: cerca de 1 round a cada 10 partidas.", Resumir([barato]));
        Assert.StartsWith("O que mais custa rounds a você é o dano: cerca de 3 rounds a cada 10 partidas.", Resumir([caro, barato]));
        Assert.StartsWith(
            "O primeiro ponto a consertar é o dano: custa cerca de 1 round a cada 10 partidas e é mais certo que os que custam mais.",
            Resumir([barato, caro]));
    }

    [Fact]
    public void Resumo_conta_com_o_que_custa_mais_e_nao_virou_ponto()
    {
        var mira = Achado("mira", Certeza.Alta, custo: 0.5);
        var duelo = Achado("duelo", Certeza.Alta, custo: 0.8);
        var forte = Achado("forte", Certeza.Alta, custo: 0.5, diferenca: 1);
        var maisForte = Achado("mais-forte", Certeza.Alta, custo: 0.8, diferenca: 1);

        // Mesma certeza: não dá para dizer nem que custa mais, nem que é mais certo
        Assert.Equal(
            "O primeiro ponto a consertar é o dano: custa cerca de 1 round a cada 10 partidas. O seu primeiro ponto forte é o dano.",
            Resumos.EmDuasFrases([mira], [forte], [mira, duelo, forte, maisForte], faltam: 0, testados: 25));
        Assert.Equal(
            "O que mais custa rounds a você é o dano: cerca de 1 round a cada 10 partidas. O que você faz de melhor é o dano.",
            Resumos.EmDuasFrases([mira], [forte], [mira, forte], faltam: 0, testados: 25));
    }

    [Fact]
    public void Resumo_so_fala_no_melhor_quando_e_o_melhor()
    {
        var pequeno = Achado("a", Certeza.Alta, custo: 0.5, diferenca: 1);
        var grande = Achado("b", Certeza.Media, custo: 0.7, diferenca: 1);
        var soContraSi = NoAgente("Sova", valor: -1.7, referencia: -3.6);

        Assert.EndsWith("O que você faz de melhor é o dano.", Resumir([], [pequeno]));
        Assert.EndsWith("O seu primeiro ponto forte é o dano, mais certo que os que rendem mais.", Resumir([], [pequeno, grande]));
        Assert.EndsWith("O que você faz de melhor é o dano.", Resumir([], [soContraSi, pequeno]));
        Assert.EndsWith(
            "Um ponto a seu favor é jogar com Sova, mas ali você ainda fica abaixo dos outros da partida.",
            Resumir([], [soContraSi]));
    }

    [Theory]
    [InlineData(-1.7, -3.6, 84, "Entre os seus agentes, prefira Sova", ", mas ainda abaixo dos outros da partida.")]
    [InlineData(1.7, -0.6, 84, "Escolha Sova sempre que der", "a mais a cada 10 dessas partidas.")]
    [InlineData(1.7, -0.6, 100, "Continue escolhendo Sova", "a mais a cada 10 dessas partidas.")]
    [InlineData(-0.04, -3.6, 84, "Escolha Sova sempre que der", "a mais a cada 10 dessas partidas.")]
    public void Forte_so_contra_si_mesmo_diz_que_ainda_fica_abaixo_da_partida(
        double valor, double referencia, int partidas, string titulo, string fimDaFrase)
    {
        var sova = NoAgente("Sova", valor, referencia, partidas);

        var elogio = sova.Candidato.Forte!(sova.Fatos);

        Assert.Equal(titulo, elogio.Titulo);
        Assert.EndsWith(fimDaFrase, elogio.Frase);
    }

    [Theory]
    [InlineData(-4.1, 29, "Tire Sova da ranked por enquanto", "Pouca prática")]
    [InlineData(-4.1, 30, "Troque Sova por outro agente quando der", "Com 30 partidas, falta de prática não explica")]
    [InlineData(0.5, 14, "Troque Sova por outro agente quando der", "Pouca prática")] // ainda acima da partida: não é para largar
    public void Palpite_e_treino_do_agente_olham_quantas_partidas_ele_tem(
        double valor, int partidas, string titulo, string comecoDoPalpite)
    {
        var sova = NoAgente("Sova", valor, referencia: 2, partidas);

        var conserto = sova.Candidato.Fraco!(sova.Fatos);

        Assert.Equal(titulo, conserto.Titulo);
        Assert.StartsWith(comecoDoPalpite, conserto.Palpite);
        Assert.Equal(partidas >= 30, conserto.Treino.Titulo.Contains("revendo"));
        Assert.Equal(valor > 0, conserto.Frase.EndsWith(", mas ainda acima dos outros da partida.", StringComparison.Ordinal));
    }

    [Fact]
    public void Dois_agentes_que_sao_quase_todo_o_historico_dao_um_achado_so()
    {
        // Jett 80, Sage 80 e Omen no meio, 40: tirando a Sage, a Jett só ganha do Omen por acaso
        var historico = PorDia(200, i => i % 5 < 2 ? 104 : i % 5 < 4 ? 90 : 104, ComAgentes);

        var (jett, sage) = (DoAgente(historico, "Jett"), DoAgente(historico, "Sage"));
        Assert.Equal((Certeza.Media, true, Certeza.Media, false), (jett.Certeza, jett.Forte, sage.Certeza, sage.Forte));

        var sobram = Conselheiro.SemReflexos([jett, sage], new Banca(historico, TimeZoneInfo.Utc).EReflexo);

        Assert.Equal([sage], sobram);
    }

    [Fact]
    public void Dois_agentes_que_se_sustentam_sozinhos_sao_dois_achados()
    {
        // Contra o Omen, que fica no meio, a Jett continua melhor e a Sage, pior
        var historico = PorDia(200, i => i % 5 < 2 ? 120 : i % 5 < 4 ? 80 : 100, ComAgentes);

        Avaliacao[] achados = [DoAgente(historico, "Jett"), DoAgente(historico, "Sage")];

        Assert.Equal(achados, Conselheiro.SemReflexos(achados, new Banca(historico, TimeZoneInfo.Utc).EReflexo));
    }

    [Theory]
    [InlineData(false, 1, 2, "fraco forte")] // nenhum é reflexo
    [InlineData(true, 1, 2, "forte")] // os dois são: fica o que pesa mais
    [InlineData(true, 2, 1, "fraco")]
    [InlineData(true, 1, 1, "fraco")]
    public void De_dois_reflexos_fica_o_que_pesa_mais(bool reflexos, double custoDoFraco, double custoDoForte, string sobram)
    {
        Avaliacao[] achados =
        [
            Achado("fraco", Certeza.Alta, custoDoFraco),
            Achado("forte", Certeza.Alta, custoDoForte, diferenca: 1),
        ];

        Assert.Equal(sobram.Split(' '), Conselheiro.SemReflexos(achados, (_, _) => reflexos).Select(a => a.Candidato.Id));
    }

    [Theory]
    [InlineData("fraco", "forte")]
    [InlineData("forte", "fraco")]
    public void Quando_so_um_e_reflexo_e_ele_que_sai(string reflexo, string fica)
    {
        // O reflexo pesa mais, e mesmo assim sai
        Avaliacao[] achados =
        [
            Achado("fraco", Certeza.Alta, reflexo == "fraco" ? 9 : 1),
            Achado("forte", Certeza.Alta, reflexo == "forte" ? 9 : 1, diferenca: 1),
        ];

        var sobram = Conselheiro.SemReflexos(achados, (a, _) => a.Candidato.Id == reflexo);

        Assert.Equal(fica, Assert.Single(sobram).Candidato.Id);
    }

    [Fact]
    public void Causa_que_explica_pouco_da_historia_nao_puxa()
    {
        Assert.Equal("causa", QuemConta(custoDaCausa: 1, Certeza.Alta));
        Assert.Equal("caro", QuemConta(custoDaCausa: 0.99, Certeza.Alta));

        // Média pesa 0,6: para puxar, tem de custar mais
        Assert.Equal("caro", QuemConta(custoDaCausa: 1.6, Certeza.Media));
        Assert.Equal("causa", QuemConta(custoDaCausa: 1.7, Certeza.Media));

        // "Fique de olho" nunca puxa o que é certo
        Assert.Equal("caro", QuemConta(custoDaCausa: 100, Certeza.Baixa));

        static string QuemConta(double custoDaCausa, Certeza certeza) => Assert.Single(Conselheiro.EscolherOQueConsertar(
        [
            Achado("caro", Certeza.Alta, custo: 2, historia: "duelo"),
            Achado("causa", certeza, custoDaCausa, historia: "duelo", puxa: true),
        ])).Candidato.Id;
    }

    [Fact]
    public void Causa_que_explica_pouco_e_pode_se_separar_vira_outro_ponto()
    {
        var duelo = Achado("duelo", Certeza.Alta, custo: 2, historia: "duelo");
        var mira = Achado("mira", Certeza.Alta, custo: 0.5, historia: "duelo", puxa: true);
        var outroDuelo = Achado("outro-duelo", Certeza.Alta, custo: 1.5, historia: "duelo");
        mira = mira with { Candidato = mira.Candidato with { PodeSeSeparar = true } };

        Assert.Equal([duelo, mira], Conselheiro.EscolherOQueConsertar([mira, outroDuelo, duelo]));
    }

    [Fact]
    public void De_cada_historia_fica_a_causa_e_sem_causa_o_que_mais_custa()
    {
        var escolhidos = Conselheiro.EscolherOQueConsertar(
        [
            Achado("caro", Certeza.Alta, custo: 1.9, historia: "duelo"),
            Achado("causa", Certeza.Alta, custo: 1, historia: "duelo", puxa: true),
            Achado("barato", Certeza.Alta, custo: 1, historia: "outra"),
            Achado("maior", Certeza.Alta, custo: 2, historia: "outra"),
        ]);

        Assert.Equal(["maior", "causa"], escolhidos.Select(a => a.Candidato.Id));
    }

    [Fact]
    public void Historia_que_ja_esta_no_que_consertar_nao_volta_no_que_manter()
    {
        var fraco = Achado("fd", Certeza.Alta, custo: 1, historia: "abertura");
        var forte = Achado("fb", Certeza.Alta, custo: 5, diferenca: 1, historia: "abertura");
        var outro = Achado("clutch", Certeza.Media, custo: 1, diferenca: 1);
        var deOlho = Achado("eco", Certeza.Baixa, custo: 1, diferenca: 1);

        var manter = Conselheiro.EscolherOQueManter([fraco, forte, outro, deOlho], [fraco], soCertezaAlta: false);

        Assert.Equal(["clutch"], manter.Select(a => a.Candidato.Id));
    }

    [Fact]
    public void Historia_que_vale_dos_dois_lados_volta_no_que_manter()
    {
        var perto = Achado("duelo-perto", Certeza.Alta, custo: 1, historia: "duelo");
        var mira = Achado("mira", Certeza.Alta, custo: 1, diferenca: 1, historia: "duelo");
        mira = mira with { Candidato = mira.Candidato with { PodeSeSeparar = true } };

        Assert.Equal([mira], Conselheiro.EscolherOQueManter([perto, mira], [perto], soCertezaAlta: false));
    }

    [Fact]
    public void Mira_boa_continua_ponto_forte_mesmo_com_um_duelo_a_consertar()
    {
        var relatorio = Relatorios.De(semente: 1, partidas: 200, new Perfil { HeadshotsAMenos = -0.09, QuedaDeLonge = 0.9 });

        Assert.Equal("duelo-longe", relatorio.Consertar[0].Id);
        var mira = relatorio.Manter.Single(p => p.Id.StartsWith("mira-", StringComparison.Ordinal));
        Assert.Equal((Certeza.Alta, Sinal.Forte), (mira.Certeza, mira.Sinal));
        Assert.All(mira.Tentativas, t => Assert.True(t.Resistiu));

        // A mira boa das outras armas não serve de apoio a um duelo perdido
        Assert.DoesNotContain(relatorio.Consertar[0].Apoio, a => a.Frase.StartsWith("HS%", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("duelo-perto", "canto", "ângulo por vez", "spray curto")]
    [InlineData("duelo-medio", "pare", "atire", "parado")]
    [InlineData("duelo-longe", "maior distância", "um tiro por vez", "parede")]
    [InlineData("trade-feito", "um passo dele")]
    [InlineData("trade-recebido", "peek com um aliado")]
    [InlineData("morte-isolada", "minimapa", "aliado perto")]
    [InlineData("mira-vandal", "tiro na cabeça", "Vandal")]
    public void Treino_ataca_o_que_o_titulo_pede(string id, params string[] tem)
    {
        var frase = ConsertoDe(id).Treino.Frase;

        Assert.All(tem, parte => Assert.Contains(parte, frase));
    }

    [Fact]
    public void Todo_treino_tem_o_principal_numa_frase_curta()
    {
        var treinos = Candidatos.Para(PorDia(40, _ => 100, (p, i) => p.Agente("eu", i % 2 == 0 ? "Jett" : "KAY/O")))
            .Where(c => c.Fraco is not null)
            .Select(c => c.Fraco!(AlgunsFatos).Treino)
            .ToArray();

        Assert.NotEmpty(treinos);
        Assert.All(treinos, t => Assert.InRange(t.Curta.Length, 15, 75));
        Assert.All(treinos, t => Assert.True(t.Curta.Length < t.Frase.Length, t.Curta));
        Assert.All(treinos, t => Assert.EndsWith(".", t.Curta));
    }

    [Fact]
    public void Agentes_vao_do_maior_saldo_para_o_menor()
    {
        // Quem mata primeiro ganha o round. Morre com a Jett, mata com a Sage e só assiste com o Omen
        var historico = PorDia(200, _ => 100, (p, i) => ComAgentes(p, i) switch
        {
            var jett when i % 5 < 2 => jett.Round(Time.Blue, r => r.Kill(10, "b1", "eu")),
            var sage when i % 5 < 4 => sage.Round(Time.Red, r => r.Kill(10, "eu", "b1")),
            var omen => omen.Round(Time.Red, r => r.Kill(10, "r2", "b1")),
        });

        var jett = Candidatos.Para(historico).Single(c => c.Nome == "Saldo com Jett");
        var grafico = jett.Grafico(new Banca(historico, TimeZoneInfo.Utc), jett)!;

        Assert.Equal(["Sage", "Omen", "Jett"], grafico.Barras.Select(b => b.Rotulo));
        Assert.Equal(["Jett"], grafico.Barras.Where(b => b.Destaque).Select(b => b.Rotulo));
    }

    [Fact]
    public void Grafico_de_duelos_traz_a_taxa_dele_e_a_dos_outros()
    {
        var historico = Simulador.Historico(1, 200, new Perfil { QuedaDeLonge = 0.9 });
        var resultado = historico.Analisar();
        var longe = Candidatos.Para(historico).Single(c => c.Id == "duelo-longe");

        var grafico = longe.Grafico!(new Banca(historico, TimeZoneInfo.Utc), longe)!;

        Assert.Equal(["Perto", "Médio", "Longe"], grafico.Barras.Select(b => b.Rotulo));
        Assert.Equal([false, false, true], grafico.Barras.Select(b => b.Destaque));
        foreach (var (metrica, barra) in ((Metrica[])[Metricas.DueloPerto, Metricas.DueloMedio, Metricas.DueloLonge]).Zip(grafico.Barras))
        {
            var conta = resultado.Medicao(metrica, Recorte.Geral)!.ContraAPartida!;
            Assert.Equal(100 * conta.Jogador, barra.Taxas!.Voce, 9);
            Assert.Equal(100 * conta.Referencia, barra.Taxas.Outros, 9);
        }
    }

    [Fact]
    public void Diferenca_ao_lado_das_taxas_e_a_dos_numeros_escritos()
    {
        var barras = Enumerable.Range(1, 6).SelectMany(semente =>
        {
            var historico = Simulador.Historico(semente, 100);
            var perto = Candidatos.Para(historico).Single(c => c.Id == "duelo-perto");
            return perto.Grafico!(new Banca(historico, TimeZoneInfo.Utc), perto)!.Barras;
        }).ToArray();

        Assert.Equal(18, barras.Length);
        Assert.All(barras, b => Assert.Equal(Escrita(b.Taxas!.Voce) - Escrita(b.Taxas.Outros), b.Valor, 9));

        static double Escrita(double taxa) => UnidadeNaTela.Porcento.Arredondar(taxa);
    }

    [Fact]
    public void Kills_em_eco_saem_por_partida_e_a_conta_fecha()
    {
        // Metade das partidas tem 4 rounds de eco e metade tem 6. Ele faz uma kill em eco por partida; os outros nove, 4 por round
        var historico = PorDia(100, _ => 100, (p, i) => p
            .Round(Time.Red, r => Eco(r).Kill(5, "eu", "b5"))
            .Rounds(i % 2 == 0 ? 3 : 5, Time.Red, r => Eco(r)));

        var eco = Avaliar(historico, Candidatos.Para(historico).Single(c => c.Id == "eco"));

        Assert.Equal(1, eco.Valor, 9);
        Assert.Equal(5 * 4 / 9.0, eco.Referencia, 9);
        Assert.Equal(
            "Em eco e pistol, você faz 1,2 kill a menos por partida que os outros: 1,0 contra 2,2. "
            + "É a conta de uma partida média sua, com cerca de 5 rounds desses.",
            eco.Candidato.Fraco!(eco.Fatos).Frase);

        static RoundFabricado Eco(RoundFabricado r) => r
            .CompraDoTime(Time.Red, 800)
            .CompraDoTime(Time.Blue, 800)
            .Kill(10, "r2", "b1").Kill(11, "r3", "b2").Kill(12, "b3", "r2").Kill(13, "b4", "r3");
    }

    [Fact]
    public void Habilidades_saem_por_partida_do_mesmo_tamanho()
    {
        // Partidas de 10 e de 20 rounds: ele usa 3 por round, e os outros, 4
        var historico = PorDia(100, _ => 100, (p, i) =>
        {
            var rounds = i % 2 == 0 ? 10 : 20;
            p.Rounds(rounds - 1, Time.Red).Habilidades("eu", 3 * rounds);
            foreach (var outro in (string[])["r2", "r3", "r4", "r5", "b1", "b2", "b3", "b4", "b5"])
                p.Habilidades(outro, 4 * rounds);
            return p;
        });

        var habilidades = Avaliar(historico, Candidatos.Para(historico).Single(c => c.Id == "habilidades"));

        Assert.Equal(
            "Você usa 15,0 habilidades a menos por partida que quem joga com os mesmos agentes: 45,0 contra 60,0, em partidas do mesmo tamanho.",
            habilidades.Candidato.Fraco!(habilidades.Fatos).Frase);
    }

    [Fact]
    public void Nenhum_texto_pede_conta_de_kill_por_round()
    {
        var textos = Candidatos.Para(Simulador.Historico(1, 200)).SelectMany(c =>
            (string?[])[c.Nome, c.Fraco?.Invoke(AlgunsFatos).Frase, c.Forte?.Invoke(AlgunsFatos).Frase]).OfType<string>().ToArray();
        Relatorio[] relatorios = [Frio, Relatorios.ComCertezaMedia, Relatorios.De(1, 200, new Perfil { HabilidadesAMenos = 0.5 })];

        Assert.All(textos, t => Assert.DoesNotContain("por round", t));
        Assert.All(relatorios, r => Assert.DoesNotMatch(@"\d,\d\d [^.""]*por round|por round[^.""]*\d,\d\d", RelatorioEmJson.Escrever(r)));
    }

    [Fact]
    public void Conselho_de_duelo_nao_culpa_a_mira()
    {
        // Quem perde de perto pode ter HS% acima do elo: o relatório não pode dizer as duas coisas
        foreach (var id in (string[])["duelo-perto", "duelo-medio", "duelo-longe"])
        {
            var conserto = ConsertoDe(id);

            Assert.DoesNotContain("mira", conserto.Palpite, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("cabeça", conserto.Treino.Frase);
            Assert.DoesNotContain("mira", conserto.Treino.Titulo);
        }
    }

    [Fact]
    public void Problemas_diferentes_tem_treinos_diferentes()
    {
        // As armas dividem o título do treino, e a FB pede o mesmo nos dois lados
        var treinos = Candidatos.Para(PorDia(20, _ => 100))
            .Where(c => c.Fraco is not null && !c.Id.StartsWith("mira-", StringComparison.Ordinal) && c.Id != "fb-defesa")
            .Select(c => c.Fraco!(AlgunsFatos).Treino)
            .ToArray();

        Assert.Equal(treinos.Length, treinos.Select(t => t.Titulo).Distinct().Count());
        Assert.Equal(treinos.Length, treinos.Select(t => t.Frase).Distinct().Count());
    }

    [Fact]
    public void Mapas_vao_do_melhor_para_o_pior_e_so_com_dez_partidas_alguem_e_o_melhor()
    {
        // Bind 6V 4D, Haven 4V 5D 1E e Lotus 9V 0D, mas com nove partidas
        var historico = PorDia(29, _ => 100, (p, i) => i switch
        {
            < 10 => p.No("Bind").VencidaPor(i < 6 ? Time.Red : Time.Blue),
            < 20 => p.No("Haven").VencidaPor(i < 14 ? Time.Red : i < 19 ? Time.Blue : null),
            _ => p.No("Lotus"),
        });

        var mapas = Relatar(historico).Mapas;

        Assert.Equal(
            [new ResultadoNoMapa("Lotus", 9, 0, 0), new("Bind", 6, 4, 0), new("Haven", 4, 5, 1)], mapas.Lista);
        Assert.Equal(("Bind", "Haven"), (mapas.Melhor, mapas.Pior));
    }

    [Fact]
    public void Sem_diferenca_entre_os_mapas_nao_ha_melhor_nem_pior()
    {
        var empatados = Relatar(PorDia(20, _ => 100, (p, i) => p.No(i < 10 ? "Bind" : "Haven"))).Mapas;
        var umSo = Relatar(PorDia(20, _ => 100)).Mapas;

        Assert.Equal((null, null), (empatados.Melhor, empatados.Pior));
        Assert.Equal((null, null), (umSo.Melhor, umSo.Pior));
    }

    [Fact]
    public void Amostra_traz_os_elos_e_as_vitorias()
    {
        var amostra = Relatar(PorDia(20, _ => 100, (p, i) =>
            (i == 0 ? p : p.Elo("eu", i < 5 ? 21 : 20)).VencidaPor(i < 8 ? Time.Red : Time.Blue))).Amostra;

        Assert.Equal((20, 20, 8), (amostra.Partidas, amostra.Rounds, amostra.Vitorias));
        Assert.Equal(("Elo 20", "Elo 21"), (amostra.EloMenor, amostra.EloMaior));
    }

    [Fact]
    public void Mira_diz_quando_a_comparacao_foi_com_os_outros_nove()
    {
        var semElo = Relatar(PorDia(20, _ => 100, (p, _) => ComVandal(p)));
        var comElo = Relatar(PorDia(20, _ => 100, (p, _) => ComVandal(p.Elo("eu", 20).Elo("b1", 20).Elo("b2", 21))));

        Assert.EndsWith("Média de comparação: os outros nove da partida.", semElo.Mira.ComoContamos);
        Assert.EndsWith("Média de comparação: Elo 20.", comElo.Mira.ComoContamos);
        Assert.Equal((50, 25, 20), (comElo.Mira.Armas[0].Valor, comElo.Mira.Armas[0].Media, comElo.Mira.Armas[0].Kills));

        static PartidaFabricada ComVandal(PartidaFabricada p) => p.Round(Time.Red, r => r
            .Kill(10, "eu", "b3", arma: "Vandal", tiros: (2, 4))
            .Kill(12, "b1", "r2", arma: "Vandal", tiros: (1, 4))
            .Kill(14, "b2", "r3", arma: "Vandal", tiros: (4, 4)));
    }

    [Fact]
    public void Numeros_saem_todos_na_unidade_da_tela()
    {
        Assert.Equal(["ADR", "ACS", "K/D", "KAST", "HS%", "FB por partida", "FD por partida", "Trades feitos"], Frio.Numeros.Select(n => n.Nome));
        Assert.InRange(Frio.Numeros.Single(n => n.Id == "kast").Valor, 40, 100);
        Assert.InRange(Frio.Numeros.Single(n => n.Id == "fb").Valor, 0.4, 6);
        Assert.False(Frio.Numeros.Single(n => n.Id == "fd").MaiorEMelhor);
    }

    [Fact]
    public void Cada_numero_mede_o_que_o_nome_diz()
    {
        var resultado = Simulador.Historico(1, 200, Relatorios.FrioNaPrimeira).Analisar();
        var porPartida = (double)Frio.Amostra.Rounds / Frio.Amostra.Partidas;
        var esperados = new (string Id, Metrica Metrica, double Fator)[]
        {
            ("adr", Metricas.Adr, 1), ("acs", Metricas.Acs, 1), ("kd", Metricas.KillsPorMorte, 1), ("kast", Metricas.Kast, 100),
            ("hs", Metricas.Headshots, 100), ("fb", Metricas.FirstBlood, porPartida), ("fd", Metricas.FirstDeath, porPartida), ("trades", Metricas.TradeFeito, 100),
        };

        Assert.Equal(esperados.Select(e => e.Id), Frio.Numeros.Select(n => n.Id));
        foreach (var ((_, metrica, fator), numero) in esperados.Zip(Frio.Numeros))
        {
            var conta = resultado.Medicao(metrica, Recorte.Geral)!.ContraAPartida!;
            Assert.Equal(fator * conta.Jogador, numero.Valor, 9);
            Assert.Equal(fator * conta.Referencia, numero.Outros, 9);
        }
    }

    [Fact]
    public void Ponto_diz_por_que_nao_e_mais_certo_e_o_que_nao_fechou()
    {
        var pontos = Relatorios.ComCertezaMedia.Consertar.Concat(Relatorios.ComCertezaMedia.Manter).Concat(Frio.Consertar).ToArray();

        Assert.Contains(pontos, p => p.Certeza == Certeza.Alta);
        Assert.Contains(pontos, p => p.Certeza == Certeza.Media);
        Assert.All(pontos, p =>
        {
            Assert.Equal(p.Certeza == Certeza.Alta, p.PorQueNaoMais is null);
            Assert.Equal(p.Certeza == Certeza.Alta, p.Tentativas.All(t => t.Resistiu));
            Assert.True(p.PorQueNaoMais?.StartsWith("Não é mais certo porque ", StringComparison.Ordinal) ?? true);
        });
    }

    [Fact]
    public void Um_candidato_novo_so_precisa_ser_declarado()
    {
        // Este não existe na lista: o motor o mede, tenta derrubar e o ordena sem saber o que é
        var novo = Adr with { Id = "pistol", Historia = "pistol", Recorte = Recorte.Pistol };

        var escolhidos = Conselheiro.EscolherOQueConsertar([Avaliar(PorDia(40, _ => 80), novo)]);

        Assert.Equal("pistol", Assert.Single(escolhidos).Candidato.Id);
    }

    [Fact]
    public void A_mesma_entrada_da_o_mesmo_relatorio()
    {
        var de_novo = Conselheiro.Relatar(Simulador.Historico(1, 200, Relatorios.FrioNaPrimeira), TimeZoneInfo.Utc);

        Assert.Equal(RelatorioEmJson.Escrever(Frio), RelatorioEmJson.Escrever(de_novo));
    }

    private static Relatorio Relatar(Historico historico) => Conselheiro.Relatar(historico, TimeZoneInfo.Utc);

    private static readonly Fatos AlgunsFatos = new("1", "2", "1", 1, new Curtos("1", "2", "1"), 5, 20, 0.2, true, false, "");

    private static Conserto ConsertoDe(string id) =>
        Candidatos.Para(PorDia(20, _ => 100)).Single(c => c.Id == id).Fraco!(AlgunsFatos);

    private static string Resumir(List<Avaliacao> consertar, List<Avaliacao>? manter = null) =>
        Resumos.EmDuasFrases(consertar, manter ?? [], [.. consertar, .. manter ?? []], faltam: 0, testados: 25)
            .Replace(" Nenhum ponto forte se separou do acaso ainda.", "");

    private static PartidaFabricada ComAgentes(PartidaFabricada partida, int i) =>
        partida.Agente("eu", i % 5 < 2 ? "Jett" : i % 5 < 4 ? "Sage" : "Omen");

    private static Avaliacao DoAgente(Historico historico, string agente) =>
        Avaliar(historico, Adr with { Id = agente, Historia = agente, Recorte = Recorte.ComAgente(agente), Regua = Regua.SiMesmo });

    /// <summary>O candidato de verdade, com os textos da lista e os números dados, em rounds a cada dez partidas.</summary>
    private static Avaliacao NoAgente(string agente, double valor, double referencia, int partidas = 84) =>
        Achado("", Certeza.Media, custo: 1) with
        {
            Candidato = Candidatos.Para(PorDia(20, _ => 100, (p, _) => p.Agente("eu", agente))).Single(c => c.Nome == $"Saldo com {agente}"),
            Regua = Regua.SiMesmo,
            Comparacao = new Comparacao(valor, referencia, 1, 1, null),
            Partidas = partidas,
        };

    private static Avaliacao Achado(
        string id, Certeza? certeza, double custo, double diferenca = -1, string? historia = null, bool puxa = false) => new()
        {
            Candidato = Adr with { Id = id, Historia = historia ?? id, PuxaAHistoria = puxa },
            Regua = Regua.Partida,
            Comparacao = new Comparacao(diferenca, 0, 1, 1, new Margem(diferenca, diferenca)),
            Margem = new Margem(diferenca, diferenca),
            Fator = 1,
            Partidas = 100,
            PartidasDoHistorico = 200,
            Testados = 1,
            Certeza = certeza,
            Custo = custo,
        };
}
