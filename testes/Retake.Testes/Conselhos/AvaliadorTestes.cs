using Retake.Analise;
using Retake.Analise.Conselhos;
using Retake.Testes.Analise;
using static Retake.Testes.Conselhos.Sinteticas;

namespace Retake.Testes.Conselhos;

/// <summary>Cada regra que faz um candidato virar conselho, perder certeza ou cair.</summary>
public class AvaliadorTestes
{
    [Fact]
    public void Diferenca_que_resiste_a_tudo_tem_certeza_alta()
    {
        var fraco = Avaliar(PorDia(40, _ => 80), Adr);
        var forte = Avaliar(PorDia(40, _ => 120), Adr);

        Assert.Equal((Certeza.Alta, Sinal.Fraco), (fraco.Certeza, fraco.Sinal));
        Assert.Equal((Certeza.Alta, Sinal.Forte), (forte.Certeza, forte.Sinal));
        Assert.All(fraco.Tentativas, t => Assert.Equal(Desfecho.Resistiu, t.Desfecho));
    }

    [Fact]
    public void Sem_diferenca_nao_ha_o_que_dizer()
    {
        var igual = Avaliar(PorDia(40, _ => 100), Adr);

        Assert.Equal((null, Sinal.Igual), (igual.Certeza, igual.Sinal));
        Assert.Empty(igual.Tentativas);
    }

    [Fact]
    public void Quando_menor_e_melhor_o_lado_se_inverte()
    {
        var menos = Avaliar(PorDia(40, _ => 80), Adr with { MaiorEMelhor = false });

        Assert.Equal(Sinal.Forte, menos.Sinal);
    }

    [Theory]
    [InlineData(-5, null)] // vira na metade nova
    [InlineData(6, Certeza.Media)] // aponta para o mesmo lado, mas bem menor
    [InlineData(20, Certeza.Alta)]
    public void Tem_de_repetir_nas_duas_metades(int naMetadeNova, Certeza? esperada)
    {
        var avaliacao = Avaliar(PorDia(60, i => i < 30 ? 140 : 100 + naMetadeNova), Adr);

        Assert.Equal(esperada, avaliacao.Certeza);
        if (esperada == Certeza.Media)
            Assert.Equal(Desfecho.NaoFechou, avaliacao.Tentativa("Repete").Desfecho);
    }

    [Fact]
    public void As_metades_sao_das_partidas_em_que_a_situacao_aparece()
    {
        // Ele só pega Neon na segunda metade do calendário, dia sim, dia não
        var historico = PorDia(80, i => DeNeon(i) ? 80 : 110, (p, i) => p.Agente("eu", DeNeon(i) ? "Neon" : "Jett"));

        var neon = Avaliar(historico, Adr with { Recorte = Recorte.ComAgente("Neon"), Regua = Regua.SiMesmo });

        Assert.Equal(Desfecho.Resistiu, neon.Tentativa("Repete").Desfecho);

        static bool DeNeon(int i) => i >= 40 && i % 2 == 0;
    }

    [Fact]
    public void Cai_quando_quem_joga_com_o_mesmo_agente_faz_igual()
    {
        // Abaixo da partida, mas igual ao adversário que também joga de Sage
        var historico = PorDia(40, _ => 80, (p, i) => p.Agente("eu", "Sage").Agente("b1", "Sage"));
        var comSageIgual = PorDia(40, _ => 80, (p, i) => p.Agente("eu", "Sage").Agente("b1", "Sage")
            .Round(Time.Red, r => r.Dano("eu", 80).Dano("b1", 60).Dano("b2", 140)));

        Assert.Equal(Certeza.Alta, Avaliar(historico, Adr).Certeza);

        var caiu = Avaliar(comSageIgual, Adr);
        Assert.Null(caiu.Certeza);
        Assert.Equal(Desfecho.Derrubou, caiu.Tentativa("É por causa do agente").Desfecho);
    }

    [Fact]
    public void Quanto_mais_se_testa_menos_certeza()
    {
        // Sozinha, a diferença passa; entre centenas de testados, uma assim aparece por sorte
        var historico = PorDia(40, i => i % 2 == 0 ? 99 : 107);

        Assert.Equal(Certeza.Alta, Avaliar(historico, Adr).Certeza);
        Assert.Equal(Certeza.Baixa, Avaliar(historico, Adr, outrosTestados: 199).Certeza);
    }

    [Fact]
    public void Certeza_media_pede_chance_de_sorte_de_ate_dez_por_cento()
    {
        // A mesma diferença, disputando com cada vez mais candidatos: a chance descontada sobe de degrau em degrau
        var historico = PorDia(40, i => i % 2 == 0 ? 99 : 107);
        var porChance = Enumerable.Range(0, 60)
            .Select(outros => Avaliar(historico, Adr, outros))
            .Select(a => (Chance: ChanceDescontada(a), a.Certeza))
            .ToArray();

        Assert.All(porChance, a => Assert.Equal(
            a.Chance <= 5 ? Certeza.Alta : a.Chance <= 10 ? Certeza.Media : Certeza.Baixa, a.Certeza));
        Assert.Contains(porChance, a => a.Certeza == Certeza.Media);
        Assert.Contains(porChance, a => a.Chance is > 10 and < 15);

        static double ChanceDescontada(Avaliacao a) => double.Parse(
            a.Tentativa("Pode ser sorte").Resultado.Split("a chance de este ser acaso é de ")[1].TrimEnd('.', '%'),
            System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));
    }

    [Fact]
    public void Sessao_cai_quando_a_explicacao_e_o_horario()
    {
        // Ele rende menos de manhã, e é de manhã que quase toda sessão começa. À noite, a primeira é igual às outras.
        var quando = (int i) => Inicio.Date.AddDays(i / 3).AddHours((i % 3) switch { 0 => 8, 1 => 20, _ => 20.8 });
        var historico = Montar(120, i => i % 3 == 0 ? 80 : 110, i => new DateTimeOffset(quando(i), TimeSpan.Zero));

        var primeira = Avaliar(historico, NaPrimeira with { OutrasTentativas = [Tentativas.MesmoHorario] });

        Assert.Null(primeira.Certeza);
        Assert.Equal(Desfecho.Derrubou, primeira.Tentativa("É o horário").Desfecho);
    }

    [Fact]
    public void O_horario_e_o_de_quem_joga()
    {
        // No Brasil, 14h10 e 16h05 são faixas diferentes; em UTC, a mesma. É de tarde cedo que ele rende menos.
        var brasil = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        var minutos = (int i) => (i % 3) switch { 0 => 17 * 60 + 10, 1 => 19 * 60 + 5, _ => 19 * 60 + 52 };
        var historico = Montar(120, i => i % 3 == 0 ? 80 : 110, i => new DateTimeOffset(Inicio.Date.AddDays(i / 3), TimeSpan.Zero).AddMinutes(minutos(i)));
        var candidato = NaPrimeira with { OutrasTentativas = [Tentativas.MesmoHorario] };

        Assert.Equal(Desfecho.Derrubou, Avaliar(historico, candidato, fuso: brasil).Tentativa("É o horário").Desfecho);
        Assert.Equal(Desfecho.Resistiu, Avaliar(historico, candidato, fuso: TimeZoneInfo.Utc).Tentativa("É o horário").Desfecho);
    }

    [Fact]
    public void Entre_as_pausas_vale_a_pior()
    {
        // Entre a primeira e a segunda do dia há 40 min parados. Só com a pausa de 30 a segunda abre outra sessão, e aí a
        // diferença some; com 120 e 240, continua igual.
        var historico = Montar(120, i => (i % 3) switch { 0 => 60, 1 => 160, _ => 110 }, i => Inicio.AddDays(i / 3).AddMinutes((i % 3) switch
        {
            0 => 0,
            1 => 80,
            _ => 125,
        }));

        var primeira = Avaliar(historico, NaPrimeira with { OutrasTentativas = [Tentativas.OutrasPausas] });
        var tentativa = primeira.Tentativa("Depende da pausa");

        Assert.Equal(Desfecho.Derrubou, tentativa.Desfecho);
        Assert.Null(primeira.Certeza);
        Assert.Contains("com 30 min", tentativa.Resultado);
        Assert.Contains("com 120 min", tentativa.Resultado);
        Assert.Contains("com 240 min", tentativa.Resultado);
    }

    [Fact]
    public void A_sorte_da_mira_troca_so_com_quem_estava_no_mesmo_elo()
    {
        // Ele causa 31 a mais que o único do seu elo, e o mesmo que a média dos nove
        var historico = PorDia(40, _ => 131, (p, _) =>
        {
            p.Elo("eu", 20).Elo("b1", 20).Agente("eu", "Jett").Agente("b1", "Jett");
            foreach (var outro in (string[])["r2", "r3", "r4", "r5", "b2", "b3", "b4", "b5"])
                p.Elo(outro, 21);
            return p.Round(Time.Red, r =>
            {
                r.Dano("eu", 131).Dano("b1", 100);
                foreach (var outro in (string[])["r2", "r3", "r4", "r5", "b2", "b3", "b4", "b5"])
                    r.Dano(outro, 170);
            });
        });

        var avaliacao = Avaliar(historico, Adr with { Regua = Regua.MesmoElo });

        Assert.InRange(avaliacao.Referencia, 95, 105);
        Assert.Equal(Desfecho.Resistiu, avaliacao.Tentativa("Pode ser sorte").Desfecho);
    }

    [Theory]
    [InlineData(-1.0, 1.0, 0.1, Sinal.Igual)] // no meio de uma margem estreita
    [InlineData(-2.0, 2.0, 0.1, Sinal.Incerto)] // no meio de uma margem larga
    [InlineData(-0.1, 1.9, 0.9, Sinal.Incerto)] // a margem passa do zero por pouco
    [InlineData(0.1, 1.9, 1.0, Sinal.Incerto)] // separou do acaso, mas alguma tentativa derrubou
    public void Sem_certeza_o_sinal_diz_se_e_igual_ou_se_ainda_nao_da_para_saber(double de, double ate, double diferenca, Sinal sinal)
    {
        var avaliacao = new Avaliacao
        {
            Candidato = Adr,
            Regua = Regua.Partida,
            Comparacao = new Comparacao(10 + diferenca, 10, 1, 1, new Margem(de, ate)),
            Margem = new Margem(de, ate),
            Fator = 1,
            Partidas = 100,
            PartidasDoHistorico = 200,
            Testados = 1,
        };

        Assert.Equal(sinal, avaliacao.Sinal);
    }

    [Fact]
    public void Vitorias_so_apoiam_quando_apontam_para_o_mesmo_lado()
    {
        // Rende menos na primeira de cada dupla
        Historico Vencendo(Func<int, bool> venceu) =>
            EmDuplas(120, i => i % 2 == 0 ? 80 : 110, (p, i) => p.VencidaPor(venceu(i) ? Time.Red : Time.Blue));

        Assert.Equal("Vitórias: 0 em 60 partidas, contra 60 em 60.", Apoiar(Vencendo(i => i % 2 == 1))!.Frase);
        Assert.EndsWith("contra 31 em 60. Sozinha, essa diferença ainda pode ser acaso.", Apoiar(Vencendo(i => i % 4 == 0 || i % 4 == 1 || i == 3))!.Frase);
        Assert.Null(Apoiar(Vencendo(i => i % 2 == 0)));

        static Apoio? Apoiar(Historico historico) =>
            Apoios.Vitorias(new Banca(historico, TimeZoneInfo.Utc), Avaliar(historico, NaPrimeira));
    }

    [Theory]
    [InlineData(1, "Kills por partida acima da média dos outros nove.")]
    [InlineData(0, "Kills por partida acima da média dos outros nove; com o sinal de menos, abaixo.")]
    public void Kills_do_apoio_sao_por_partida(int naPrimeira, string frase)
    {
        // Todo inimigo mata um por partida, e ele mata mais nas que não abrem a dupla. São onze rounds.
        var historico = EmDuplas(120, i => i % 2 == 0 ? 80 : 110, (p, i) => p
            .Rounds(i % 2 == 0 ? naPrimeira : 5, Time.Red, r => r.Kill(10, "eu", "b1"))
            .Rounds(i % 2 == 0 ? 10 - naPrimeira : 5, Time.Red, r => r.Kill(10, "b1", "r2")));

        var apoio = Apoios.KillsAMais(new Banca(historico, TimeZoneInfo.Utc), Avaliar(historico, NaPrimeira))!;

        // Os outros nove somam as kills que ele não fez
        Assert.StartsWith(frase, apoio.Frase);
        Assert.Equal(naPrimeira - (10 - naPrimeira) / 9.0, apoio.Valor, 1e-6);
        Assert.Equal(5 - 5 / 9.0, apoio.Referencia, 1e-6);
    }

    [Fact]
    public void Sessao_cai_quando_a_explicacao_e_o_agente()
    {
        // Abre a sessão quase sempre de Sage, e é de Sage que ele rende menos
        var historico = EmDuplas(120, i => EDeSage(i) ? 80 : 110, (p, i) => p.Agente("eu", EDeSage(i) ? "Sage" : "Jett"));

        var primeira = Avaliar(historico, NaPrimeira);

        Assert.Null(primeira.Certeza);
        Assert.Equal(Desfecho.Derrubou, primeira.Tentativa("É por causa do agente").Desfecho);

        static bool EDeSage(int i) => i % 2 == 0 ? i % 10 != 0 : i % 10 == 1;
    }

    [Fact]
    public void Sessao_que_muda_com_a_pausa_nao_resiste()
    {
        // Entre as duas do dia há 90 min: são duas sessões com 60, uma só com 120. Só a primeira do dia vai mal.
        var historico = Montar(120, i => i % 4 == 0 ? 60 : 110, i => Inicio.AddDays(i / 4).AddMinutes((i % 4) switch
        {
            0 => 0,
            1 => 45,
            2 => 45 + 40 + 90,
            _ => 45 + 40 + 90 + 45,
        }));

        var primeira = Avaliar(historico, NaPrimeira with { OutrasTentativas = [Tentativas.OutrasPausas] });

        Assert.Equal(Desfecho.Resistiu, primeira.Tentativa("Depende da pausa").Desfecho);

        // Ao contrário, só a segunda sessão do dia vai mal: com 120 min ela deixa de existir, e a diferença vira
        var naSegunda = Montar(120, i => i % 4 == 2 ? 60 : 110, i => historico.Partidas[i].Inicio);

        var caiu = Avaliar(naSegunda, NaPrimeira with { OutrasTentativas = [Tentativas.OutrasPausas] });

        Assert.Null(caiu.Certeza);
        Assert.Equal(Desfecho.Derrubou, caiu.Tentativa("Depende da pausa").Desfecho);
    }

    [Fact]
    public void Agente_cai_quando_a_explicacao_e_a_primeira_da_sessao()
    {
        var historico = EmDuplas(
            120, i => i % 2 == 0 ? 80 : 110, (p, i) => p.Agente("eu", i % 2 == 0 && i % 10 != 0 ? "Sage" : "Jett"));

        var sage = Avaliar(historico, Adr with
        {
            Recorte = Recorte.ComAgente("Sage"),
            Regua = Regua.SiMesmo,
            OutrasTentativas = [Tentativas.ForaDaPrimeira],
        });

        Assert.Null(sage.Certeza);
        Assert.Equal(Desfecho.Derrubou, sage.Tentativa("É por cair na primeira").Desfecho);
    }

    [Fact]
    public void Agente_cai_quando_a_explicacao_e_a_fase()
    {
        // Nas fases ruins ele joga mais de Sage; dentro de cada fase, a Sage rende o mesmo que a Jett
        var historico = PorDia(120, i => FaseRuim(i) ? 80 : 110, (p, i) => DeSageOuJett(p, DeSage(i)));

        var sage = Avaliar(historico, NaSage);

        Assert.True(sage.Margem.SeparaDoAcaso);
        Assert.Null(sage.Certeza);
        Assert.Equal(Desfecho.Derrubou, sage.Tentativa("É só uma fase").Desfecho);

        static bool DeSage(int i) => FaseRuim(i) ? i % 3 != 0 : i % 3 == 0;
    }

    [Fact]
    public void Agente_ruim_resiste_a_fase_quando_e_pior_que_os_outros_da_mesma_epoca()
    {
        // A mesma divisão de agentes, sem fase ruim: é a Sage que rende menos
        var historico = PorDia(120, i => DeSage(i) ? 80 : 110, (p, i) => DeSageOuJett(p, DeSage(i)));

        var sage = Avaliar(historico, NaSage);

        Assert.Equal(Certeza.Alta, sage.Certeza);
        Assert.Equal(Desfecho.Resistiu, sage.Tentativa("É só uma fase").Desfecho);
        Assert.Matches(@"sobra uma diferença de -(2[89]|3[012])\.$", sage.Tentativa("É só uma fase").Resultado);

        static bool DeSage(int i) => FaseRuim(i) ? i % 3 != 0 : i % 3 == 0;
    }

    [Theory]
    [InlineData(80, 110, "ruim")]
    [InlineData(120, 90, "boa")]
    public void Sem_outros_agentes_na_mesma_epoca_e_so_para_ficar_de_olho(int comSage, int comJett, string fase)
    {
        // Meses inteiros com um agente só: pode ser o agente, pode ser o mês
        var historico = PorDia(120, i => DeSage(i) ? comSage : comJett, (p, i) => DeSageOuJett(p, DeSage(i)));

        var sage = Avaliar(historico, NaSage);
        var tentativa = sage.Tentativa("É só uma fase");

        Assert.Equal(Certeza.Baixa, sage.Certeza);
        Assert.Equal(Desfecho.QuaseCaiu, tentativa.Desfecho);
        Assert.Equal("Não dá para saber: as partidas com outros agentes na mesma época são poucas ou variam demais.", tentativa.Resultado);
        Assert.EndsWith($"pode ter sido só uma fase {fase}", tentativa.Falta);

        static bool DeSage(int i) => i / 30 % 2 == 0;
    }

    [Fact]
    public void Trocar_de_agente_em_blocos_curtos_basta_para_separar_o_agente_da_fase()
    {
        // De cinco em cinco: cada grupo de dez tem uma troca só, mas todos dizem o mesmo
        var historico = PorDia(120, i => DeSage(i) ? 80 : 110, (p, i) => DeSageOuJett(p, DeSage(i)));

        var sage = Avaliar(historico, NaSage);

        Assert.Equal(Certeza.Alta, sage.Certeza);

        static bool DeSage(int i) => i / 5 % 2 == 0;
    }

    [Fact]
    public void Poucas_trocas_de_agente_nao_separam_o_agente_da_fase()
    {
        // De quinze em quinze: só quatro grupos de dez têm os dois agentes
        var historico = PorDia(120, i => DeSage(i) ? 80 : 110, (p, i) => DeSageOuJett(p, DeSage(i)));

        var sage = Avaliar(historico, NaSage);

        Assert.Equal(Certeza.Baixa, sage.Certeza);
        Assert.Equal(Desfecho.QuaseCaiu, sage.Tentativa("É só uma fase").Desfecho);

        static bool DeSage(int i) => i / 15 % 2 == 0;
    }

    [Fact]
    public void Blocos_que_nao_concordam_entre_si_ainda_podem_ser_fase()
    {
        // Em cada grupo de dez, cinco de Sage e cinco de Jett. A Sage vai muito pior em oito grupos e muito melhor em quatro
        var historico = PorDia(120, i => DeSage(i) == (i / 10 % 3 != 2) ? 70 : 110, (p, i) => DeSageOuJett(p, DeSage(i)));

        var fase = Avaliar(historico, NaSage).Tentativa("É só uma fase");

        Assert.Equal(Desfecho.QuaseCaiu, fase.Desfecho);
        Assert.StartsWith("Não dá para saber", fase.Resultado);

        static bool DeSage(int i) => i / 5 % 2 == 0;
    }

    [Fact]
    public void O_que_sobra_na_epoca_e_ainda_pode_ser_acaso_tira_a_certeza_alta()
    {
        // A fase explica mais da metade, e o que é da Sage mal passa da variação de um dia para o outro
        var historico = PorDia(120, Dano, (p, i) => DeSageOuJett(p, DeSage(i)));

        var fase = Avaliar(historico, NaSage).Tentativa("É só uma fase");

        Assert.Equal(Desfecho.NaoFechou, fase.Desfecho);
        Assert.Equal("parte da diferença pode ser da fase", fase.Falta);

        static bool DeSage(int i) => FaseRuim(i) ? i % 3 != 0 : i % 3 == 0;
        static double Dano(int i) => (FaseRuim(i) ? 70 : 110) - (DeSage(i) ? 7 : 0) + (i % 2 == 0 ? 20 : -20);
    }

    [Fact]
    public void Uma_partida_com_outro_agente_por_epoca_diz_pouco_demais()
    {
        // Fases de 20: em uma só Jett, na outra Sage com uma Jett a cada dez. O dia dele varia muito mais que essa Jett sozinha
        var historico = PorDia(80, Dano, (p, i) => DeSageOuJett(p, DeSage(i)));

        var fase = Avaliar(historico, NaSage).Tentativa("É só uma fase");

        Assert.Equal(Desfecho.QuaseCaiu, fase.Desfecho);
        Assert.StartsWith("Não dá para saber", fase.Resultado);

        static bool DeSage(int i) => FaseRuim(i) && i % 10 != 5;
        static double Dano(int i) => DeSage(i) ? (i % 2 == 0 ? 40 : 120) : FaseRuim(i) ? 90 : 110;
    }

    [Fact]
    public void Epoca_com_os_dois_lados_equilibrados_pesa_mais()
    {
        // Cinco contra cinco, diferença de -2; nove contra um, diferença de +1
        bool[] doRecorte = [.. Enumerable.Range(0, 20).Select(i => i < 10 ? i % 2 == 0 : i != 15)];
        Razao[] porPartida = [.. doRecorte.Select((dentro, i) => Razao.Uma(dentro ? (i < 10 ? -2 : 1) : 0))];

        var (diferenca, _, _) = Embaralhamento.DentroDasEpocas(porPartida, doRecorte, partidasPorEpoca: 10, vezes: 100)!.Value;

        Assert.Equal((2.5 * -2 + 0.9 * 1) / (2.5 + 0.9), diferenca, 9);
    }

    [Theory]
    [InlineData(0, Certeza.Alta, nameof(Desfecho.Resistiu), "a menos")] // só toma FD
    [InlineData(6, null, nameof(Desfecho.Derrubou), "a mais")] // toma mais FD, mas faz ainda mais FB
    public void FD_so_e_defeito_se_ele_nao_compensa_com_FB(
        int fbACadaDez, Certeza? certeza, string desfecho, string lado)
    {
        // A cada dez rounds de ataque, dois começam com a morte dele; os aliados não tomam nenhuma FD
        var historico = PorDia(40, _ => 100, (p, _) =>
        {
            for (var i = 0; i < 10; i++)
            {
                var (autor, vitima) = i < 2 ? ("b1", "eu") : i < 2 + fbACadaDez ? ("eu", "b2") : ($"r{2 + i % 4}", $"b{1 + i % 5}");
                p.Round(Time.Red, r => r.Kill(10, autor, vitima));
            }

            // Fecha o primeiro tempo e joga oito rounds de defesa sem kill, que não entram na conta do ataque
            return p.Rounds(9, Time.Red, _ => { });
        });
        var fd = Candidatos.Para(historico).Single(c => c.Id == "fd-ataque");

        var avaliacao = Avaliar(historico, fd);

        var estilo = avaliacao.Tentativa("É só estilo");
        Assert.Equal(desfecho, estilo.Desfecho.ToString());

        // Dez partidas têm 120 rounds de ataque
        var porRound = historico.Analisar().Medicao(Metricas.SaldoDeAbertura, fd.Recorte)!.ContraOAgente!.Diferenca;
        Assert.Equal(
            $"Somando as FB e tirando as FD, a cada 10 partidas você fica com {Escala.Numero(Math.Abs(120 * porRound), 1)} {lado} que quem joga com os mesmos agentes.",
            estilo.Resultado);
        Assert.Equal(certeza, avaliacao.Certeza);
    }

    [Theory]
    [InlineData(9, 0)]
    [InlineData(10, 1)]
    public void So_julga_com_dez_partidas_na_situacao(int partidas, int julgados)
    {
        var historico = PorDia(40, _ => 100, (p, i) => p.Agente("eu", i < partidas ? "Neon" : "Jett"));
        var neon = Adr with { Recorte = Recorte.ComAgente("Neon"), Regua = Regua.SiMesmo };

        Assert.Equal(julgados, new Avaliador(new Banca(historico, TimeZoneInfo.Utc)).Avaliar([neon]).Count);
    }

    [Theory]
    [InlineData(9, "Partida")]
    [InlineData(10, "MesmoElo")]
    public void A_regua_do_elo_pede_dez_pessoas_do_mesmo_elo(int comMesmoElo, string esperada)
    {
        // b1 está no elo dele e causa 150; os outros, em outro elo, causam 100
        var historico = PorDia(30, _ => 100, (p, i) => p
            .Elo("eu", 20).Elo("b1", i < comMesmoElo ? 20 : 21)
            .Round(Time.Red, r => r.Dano("eu", 100).Dano("b1", 200)));

        var avaliacao = Avaliar(historico, Adr with { Regua = Regua.MesmoElo });

        Assert.Equal(esperada, avaliacao.Regua.ToString());
        if (esperada == "MesmoElo")
            Assert.InRange(avaliacao.Referencia, 145, 155);
    }

    [Fact]
    public void A_mesma_pessoa_em_dez_partidas_nao_vale_por_dez()
    {
        // Dez em 240 são poucas para jogar junto, mas é uma pessoa só
        var historico = PorDia(240, _ => 100, (p, i) => i < 10 ? p.Elo("eu", 20).Elo("b1", 20).ComAmigo("b1") : p.Elo("eu", 20));

        Assert.True(historico.Partidas[0].EDesconhecido(5));
        Assert.Equal(Regua.Partida, Avaliar(historico, Adr with { Regua = Regua.MesmoElo }).Regua);
    }

    [Theory]
    [InlineData(4, "Partida")]
    [InlineData(5, "MesmoElo")]
    public void Dez_pessoas_em_menos_de_cinco_partidas_nao_dao_margem(int partidas, string esperada)
    {
        var historico = PorDia(30, _ => 100, (p, i) => i < partidas
            ? p.Elo("eu", 20).Elo("b1", 20).Elo("b2", 20).Elo("b3", 20)
            : p.Elo("eu", 20));

        Assert.Equal(esperada, Avaliar(historico, Adr with { Regua = Regua.MesmoElo }).Regua.ToString());
    }

    [Theory]
    [InlineData("MesmoElo")]
    [InlineData("Agente")]
    public void O_que_o_amigo_de_sempre_faz_nao_muda_a_comparacao_nem_a_sorte(string regua)
    {
        var fraco = Com(danoDoAmigo: 50);
        var forte = Com(danoDoAmigo: 400);

        Assert.InRange(fraco.Referencia, 95, 105);
        Assert.NotEmpty(fraco.Tentativas);
        Assert.Equal((fraco.Comparacao, fraco.Certeza), (forte.Comparacao, forte.Certeza));
        Assert.Equal(fraco.Tentativas, forte.Tentativas);

        Avaliacao Com(int danoDoAmigo) => Avaliar(
            PorDia(40, _ => 108, (p, _) => p
                .ComAmigo("r2").Elo("eu", 20).Elo("r2", 20).Elo("b1", 20).Elo("b2", 20)
                .Agente("eu", "Jett").Agente("r2", "Jett").Agente("b1", "Jett")
                .Round(Time.Red, r => r.Dano("eu", 108).Dano("r2", danoDoAmigo).Dano("b1", 100).Dano("b2", 100))),
            Adr with { Regua = Enum.Parse<Regua>(regua) });
    }

    [Fact]
    public void A_sorte_usa_a_mesma_regua_do_agente_que_a_comparacao()
    {
        // Só nove partidas com outra Jett, que faz igual a ele: a régua é a dos duelistas, e a Raze faz bem mais
        var historico = PorDia(40, _ => 100, (p, i) => p
            .Agente("eu", "Jett").Agente("b1", i < 9 ? "Jett" : "Sova").Agente("b2", "Raze")
            .Round(Time.Red, r => r.Dano("eu", 100).Dano("b1", 100).Dano("b2", 180)));

        var avaliacao = Avaliar(historico, Adr with { Regua = Regua.Agente });

        Assert.InRange(avaliacao.Referencia, 125, 140);
        Assert.Equal(Desfecho.Resistiu, avaliacao.Tentativa("Pode ser sorte").Desfecho);
    }

    [Fact]
    public void A_sorte_do_agente_tambem_conta_pessoas()
    {
        // Dez partidas com outra Jett, mas uma pessoa só, que faz igual a ele: a régua é a dos duelistas, e a Raze faz bem mais
        var historico = PorDia(240, _ => 100, (p, i) => (i < 10 ? p.ComAmigo("b1") : p)
            .Agente("eu", "Jett").Agente("b1", i < 10 ? "Jett" : "Sova").Agente("b2", "Raze")
            .Round(Time.Red, r => r.Dano("eu", 100).Dano("b1", 100).Dano("b2", 180)));

        var avaliacao = Avaliar(historico, Adr with { Regua = Regua.Agente });

        Assert.InRange(avaliacao.Referencia, 125, 145);
        Assert.Equal(Desfecho.Resistiu, avaliacao.Tentativa("Pode ser sorte").Desfecho);
    }

    [Fact]
    public void Custo_leva_a_diferenca_de_cada_round_para_dez_partidas()
    {
        // Com o round que PorDia já põe, são 21 por partida
        var historico = PorDia(40, _ => 80, (p, _) => p.Rounds(20, Time.Red, r =>
        {
            foreach (var j in (string[])["r2", "r3", "r4", "r5", "b1", "b2", "b3", "b4", "b5"])
                r.Dano(j, 100);
            r.Dano("eu", 80);
        }));

        var avaliacao = Avaliar(historico, Adr);

        // O peso diz que um ponto de ADR vale 0,01 round em cada round: em dez partidas de 21, são 2,1 por ponto
        Assert.InRange(avaliacao.Diferenca, -22, -18);
        Assert.Equal(-avaliacao.Diferenca * 0.01 * 21 * 10, avaliacao.Custo, 9);
    }

    /// <summary>Fases de 20 partidas, uma ruim e uma boa.</summary>
    private static bool FaseRuim(int i) => i / 20 % 2 == 0;

    /// <summary>Do outro lado sempre há uma Sage, para haver com quem comparar.</summary>
    private static PartidaFabricada DeSageOuJett(PartidaFabricada partida, bool deSage) =>
        partida.Agente("eu", deSage ? "Sage" : "Jett").Agente("b1", "Sage");

    private static readonly Candidato NaSage = Adr with
    {
        Recorte = Recorte.ComAgente("Sage"),
        Regua = Regua.SiMesmo,
        OutrasTentativas = [Tentativas.ForaDaFase],
    };

    /// <summary>Duas partidas coladas por dia, sempre no mesmo horário.</summary>
    private static Historico EmDuplas(
        int quantas, Func<int, double> meu, Func<Testes.Analise.PartidaFabricada, int, Testes.Analise.PartidaFabricada> mudar) =>
        Montar(quantas, meu, i => Inicio.AddDays(i / 2).AddMinutes(45 * (i % 2)), mudar);
}
