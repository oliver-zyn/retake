using Retake.Analise;
using Retake.Analise.Conselhos;

namespace Retake.Testes.Conselhos;

/// <summary>O algoritmo inteiro contra partidas em que se sabe a resposta.</summary>
public class SimulacaoTestes
{
    public static TheoryData<string> Defeitos => [.. PorDefeito.Keys];

    private static readonly Dictionary<string, Perfil> PorDefeito = new()
    {
        ["primeira-da-sessao"] = Relatorios.FrioNaPrimeira,
        ["quarta-da-sessao-em-diante"] = new() { QuedaDaQuartaEmDiante = 0.8 },
        ["agente-neon"] = new() { AgenteRuim = "Neon", QuedaNoAgente = 0.9 },
        ["mira-vandal"] = new() { HeadshotsAMenos = 0.09 },
        ["fd-ataque"] = new() { EntradasPerdidas = 0.12 },
        ["morte-isolada"] = new() { IsoladoAMais = 0.25 },
        ["trade-feito"] = new() { TradesPerdidos = 0.8 },
        ["retake"] = new() { QuedaNoRetake = 2 },
        ["duelo-longe"] = new() { QuedaDeLonge = 0.9 },
        ["compra-fraca"] = new() { CompraFracaAMais = 0.25 },
    };

    [Theory]
    [MemberData(nameof(Defeitos))]
    public void Acha_o_defeito_plantado_e_o_poe_em_primeiro(string id)
    {
        var relatorio = Relatorios.De(semente: 1, partidas: 200, PorDefeito[id]);

        Assert.Equal((id, Certeza.Alta, Sinal.Fraco), PrimeiroDe(relatorio));
    }

    [Theory]
    [InlineData("Jett", "Neon", "Phoenix", "Clove", "Chamber")]
    [InlineData("Jett", "Neon")] // com poucos agentes, a régua de quem joga igual é curta e varia mais
    public void Sem_defeito_quase_nunca_ha_conselho_de_certeza_alta_ou_media(params string[] agentes)
    {
        const int historicos = 200;
        var certezas = Enumerable.Range(0, historicos)
            .AsParallel()
            .Select(i => Conselheiro
                .Relatar(Simulador.Historico(1000 + i, partidas: 100, new Perfil { Agentes = agentes }), TimeZoneInfo.Utc)
                .Consertar.Select(p => p.Certeza).ToArray())
            .ToArray();

        Assert.InRange(certezas.Count(c => c.Contains(Certeza.Alta)), 0, historicos * 5 / 100);
        Assert.InRange(certezas.Count(c => c.Contains(Certeza.Media)), 0, historicos * 10 / 100);
    }

    [Fact]
    public void Amigos_de_mira_boa_nao_mandam_treinar_uma_mira_que_esta_na_media()
    {
        var perfil = new Perfil { Amigos = [new Amigo { HeadshotsAMais = 0.07 }, new Amigo { HeadshotsAMais = 0.07 }] };
        var miras = Enumerable.Range(0, 24)
            .AsParallel()
            .SelectMany(semente => MirasDe(Simulador.Historico(semente, partidas: 200, perfil)))
            .Where(a => !a.Forte && a.Certeza is not null)
            .Select(a => a.Certeza!.Value)
            .ToArray();

        // Sem amigo nenhum, a certeza baixa também aparece em alguns
        Assert.DoesNotContain(Certeza.Alta, miras);
        Assert.DoesNotContain(Certeza.Media, miras);
        Assert.InRange(miras.Length, 0, 2);

        static IEnumerable<Avaliacao> MirasDe(Historico historico) => new Avaliador(new Banca(historico, TimeZoneInfo.Utc))
            .Avaliar(Candidatos.Para(historico), c => c.Regua == Regua.MesmoElo);
    }

    [Theory]
    [InlineData(0.1)]
    [InlineData(-0.09)] // eles miram tão mal quanto ele
    public void Mira_ruim_continua_a_aparecer_com_amigos_de_sempre(double aMais)
    {
        var amigo = new Amigo { HeadshotsAMais = aMais };
        var relatorio = Relatorios.De(semente: 1, partidas: 200, new Perfil { HeadshotsAMenos = 0.09, Amigos = [amigo, amigo] });

        Assert.Contains(relatorio.Consertar, p => (p.Id, p.Certeza) == ("mira-vandal", Certeza.Alta));
    }

    [Fact]
    public void Amigo_que_so_joga_de_um_agente_nao_vira_a_media_do_agente()
    {
        var relatorio = Relatorios.De(semente: 1, partidas: 200, new Perfil
        {
            Agentes = ["Omen", "Jett", "Neon", "Phoenix", "Chamber"],
            Amigos = [new Amigo { Agente = "Omen", HabilidadesAMais = 0.5 }],
        });

        Assert.DoesNotContain(relatorio.Consertar, p => p.Id == "habilidades");
    }

    [Theory]
    [InlineData(1003)]
    [InlineData(1007)]
    [InlineData(1016)]
    public void Mira_um_pouco_baixa_nao_esconde_o_defeito_mais_caro(int semente)
    {
        var relatorio = Relatorios.De(semente, partidas: 200, new Perfil { QuedaDeLonge = 0.9, HeadshotsAMenos = 0.03 });

        Assert.Equal("duelo-longe", relatorio.Consertar[0].Id);
        Assert.StartsWith("O que mais custa rounds a você é o duelo de longe", relatorio.Resumo);

        // Quem já virou ponto não volta como apoio de outro
        var frases = relatorio.Consertar.SelectMany(p => p.Apoio).Select(a => a.Frase).ToArray();
        Assert.All(relatorio.Mira.Armas.Where(m => relatorio.Consertar.Any(p => p.Titulo.EndsWith(" " + m.Arma, StringComparison.Ordinal))),
            m => Assert.DoesNotContain(frases, f => f.StartsWith($"HS% de {m.Arma}", StringComparison.Ordinal)));
    }

    [Fact]
    public void Quem_joga_um_agente_de_cada_vez_nao_leva_a_culpa_da_fase_para_o_agente()
    {
        // Os três rendem o mesmo; o que muda, de 20 em 20 partidas, é o quanto ele está jogando
        string[] agentes = ["Jett", "Omen", "Sova"];
        var certezas = AgentesAConsertar(historicos: 30, (acaso, _) => new Perfil { Agentes = [agentes[acaso.Next(3)]] });

        Assert.DoesNotContain(certezas, c => c.Certeza is Certeza.Alta or Certeza.Media);
        Assert.InRange(certezas.Length, 0, 2);
    }

    [Fact]
    public void Agente_ruim_continua_a_aparecer_quando_ele_o_joga_por_fases()
    {
        // Em uma de cada três fases, sete em dez partidas são de Neon
        const int historicos = 12;
        string[] semNeon = ["Jett", "Phoenix", "Clove", "Chamber"];
        string[] comNeon = [.. Enumerable.Repeat("Neon", 7), "Jett", "Clove", "Chamber"];
        var certezas = AgentesAConsertar(historicos, (_, fase) =>
            new Perfil { Agentes = fase % 3 == 1 ? comNeon : semNeon, AgenteRuim = "Neon", QuedaNoAgente = 0.9 });

        Assert.All(certezas, c => Assert.Equal("agente-neon", c.Id));
        Assert.InRange(certezas.Count(c => c.Certeza == Certeza.Alta), historicos - 1, historicos);
    }

    [Fact]
    public void Sem_lugar_ruim_quase_nunca_aparece_um_nem_para_quem_vai_muito_mais_a_um_deles()
    {
        double[] preferencias = [1, 3, 6];
        var comLugar = Enumerable.Range(0, 100)
            .AsParallel()
            .Count(i => LugaresDe(20_000 + i, new PerfilDeLugares { Preferencia = preferencias[i % 3] }).Count > 0);

        Assert.InRange(comLugar, 0, 5);
    }

    [Fact]
    public void Quem_morre_mais_em_todo_lugar_nao_tem_um_lugar_ruim()
    {
        var comLugar = Enumerable.Range(0, 40)
            .AsParallel()
            .Count(i => LugaresDe(30_000 + i, new PerfilDeLugares(), habilidade: -1.2).Count > 0);

        Assert.InRange(comLugar, 0, 2);
    }

    [Theory]
    [InlineData(2.2, 10)] // ele morre em 24% das kills com ele ali, e os outros, em 11%
    [InlineData(4, 32)] // 33% contra 11%
    public void Acha_o_lugar_ruim_tanto_mais_quanto_pior_ele_e(double risco, int noMinimo)
    {
        var lugar = new PerfilDeLugares { Preferencia = 6, NaDefesaDaCorrode = "A Main", Risco = risco };
        var achados = Enumerable.Range(0, 40)
            .AsParallel()
            .Count(i => LugaresDe(5000 + i, lugar).Any(l => l.Id == "corrode-defesa-a-main"));

        Assert.InRange(achados, noMinimo, 40);
    }

    [Fact]
    public void Quem_e_melhor_em_tudo_tem_pontos_a_manter_e_nada_com_certeza_a_consertar()
    {
        var relatorio = Relatorios.De(semente: 2, partidas: 200, new Perfil { Habilidade = 0.6 });

        Assert.DoesNotContain(relatorio.Consertar, p => p.Certeza == Certeza.Alta);
        Assert.Contains(relatorio.Manter, p => p.Certeza == Certeza.Alta);
        Assert.All(relatorio.Numeros.Where(n => n.Id is "adr" or "acs" or "kd"), n => Assert.Equal(Sinal.Forte, n.Sinal));
    }

    [Fact]
    public void Quem_ganha_o_mesmo_de_perto_e_de_longe_quase_nunca_recebe_o_conselho_de_rifle()
    {
        var certezas = ConselhosDeRifle(50_000, historicos: 100, new Perfil());

        Assert.InRange(certezas.Count(c => c.Certeza == Certeza.Alta), 0, 2);
        Assert.InRange(certezas.Length, 0, 5);
    }

    [Theory]
    [InlineData("rifle-perto", 0.51, 0)]
    [InlineData("rifle-longe", 0, 0.51)]
    public void Dez_pontos_entre_perto_e_longe_quase_sempre_sao_achados(string id, double dePerto, double deLonge)
    {
        var certezas = ConselhosDeRifle(60_000, historicos: 40, new Perfil { QuedaDePerto = dePerto, QuedaDeLonge = deLonge });

        Assert.All(certezas, c => Assert.Equal(id, c.Id));
        Assert.InRange(certezas.Length, 32, 40);
    }

    /// <summary>Contra os outros ele empata de perto: só a comparação com ele mesmo mostra o que há para ganhar.</summary>
    [Fact]
    public void Quem_e_bom_so_de_longe_le_o_conselho_de_rifle_no_relatorio()
    {
        var perfil = new Perfil { Habilidade = 0.5, QuedaDePerto = 0.51 };
        var comConselho = Enumerable.Range(0, 20)
            .AsParallel()
            .Count(i => Relatorios.De(90_000 + i, partidas: 200, perfil).Consertar.Any(p => p.Id == "rifle-perto"));

        Assert.InRange(comConselho, 15, 20);
    }

    private static (string Id, Certeza Certeza)[] ConselhosDeRifle(int semente, int historicos, Perfil perfil) =>
    [
        .. Enumerable.Range(semente, historicos)
            .AsParallel()
            .Select(s => Simulador.Historico(s, partidas: 200, perfil))
            .SelectMany(h => new Avaliador(new Banca(h, TimeZoneInfo.Utc))
                .Avaliar(Candidatos.Para(h), c => c.Regua == Regua.OutraSituacao))
            .Where(a => a.Certeza is not null)
            .Select(a => (a.Candidato.Id, a.Certeza!.Value)),
    ];

    /// <summary>Dez fases de 20 partidas. Em cada uma ele está um pouco melhor ou pior em tudo.</summary>
    private static (string Id, Certeza Certeza)[] AgentesAConsertar(int historicos, Func<Random, int, Perfil> naFase)
    {
        return [.. Enumerable.Range(0, historicos).AsParallel().SelectMany(Julgar)];

        IEnumerable<(string, Certeza)> Julgar(int semente)
        {
            var acaso = new Random(500 + semente);
            var historico = Historico.Criar([.. Enumerable.Range(0, 10).SelectMany(fase => Fase(semente, fase, acaso))], Simulador.Eu);
            return new Avaliador(new Banca(historico, TimeZoneInfo.Utc))
                .Avaliar(Candidatos.Para(historico), c => c.Recorte.Dimensao == Dimensao.Agente)
                .Where(a => !a.Forte && a.Certeza is not null)
                .Select(a => (a.Candidato.Id, a.Certeza!.Value));
        }

        IEnumerable<Partida> Fase(int semente, int fase, Random acaso)
        {
            var normal = Math.Sqrt(-2 * Math.Log(1 - acaso.NextDouble())) * Math.Cos(2 * Math.PI * acaso.NextDouble());
            var perfil = naFase(acaso, fase) with { Habilidade = 0.2 * normal };
            return Simulador.Partidas(semente * 100 + fase, 20, perfil, prefixo: $"{fase}-")
                .Select(p => p with { Inicio = p.Inicio.AddDays(40 * fase) });
        }
    }

    private static IReadOnlyList<LugarParaRever> LugaresDe(int semente, PerfilDeLugares lugares, double habilidade = 0) =>
        LugaresDoMapa.Montar(Simulador.Historico(semente, partidas: 200, new Perfil { Lugares = lugares, Habilidade = habilidade }));

    private static (string, Certeza, Sinal) PrimeiroDe(Relatorio relatorio) =>
        relatorio.Consertar is [var primeiro, ..] ? (primeiro.Id, primeiro.Certeza, primeiro.Sinal) : ("nada", default, default);
}
