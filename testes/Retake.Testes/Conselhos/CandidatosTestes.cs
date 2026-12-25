using Retake.Analise;
using Retake.Analise.Conselhos;
using static Retake.Testes.Conselhos.Sinteticas;

namespace Retake.Testes.Conselhos;

/// <summary>O que cada candidato declara. Trocar a régua ou o lado de um deles inventa defeito, ou elogia quem vai mal.</summary>
public class CandidatosTestes
{
    private static readonly Historico Historico = Simulador.Historico(semente: 1, partidas: 100);
    private static readonly Candidato[] Todos = [.. Candidatos.Para(PorDia(20, _ => 100, (p, _) => p.Agente("eu", "KAY/O")))];

    [Fact]
    public void Cada_um_tem_a_medida_a_regua_o_lado_e_as_tentativas_certas()
    {
        string[] esperados =
        [
            "primeira-da-sessao | Saldo | 1ª da sessão | SiMesmo | maior | OutrasPausas, MesmoHorario",
            "quarta-da-sessao-em-diante | Saldo | 4ª da sessão em diante | SiMesmo | maior | OutrasPausas, MesmoHorario",
            "agente-kay-o | Saldo | KAY/O | SiMesmo | maior | ForaDaPrimeira, ForaDaFase",
            "fd-ataque | FD | ataque | Agente | menor | AberturaInteira",
            "fd-defesa | FD | defesa | Agente | menor | AberturaInteira",
            "fb-ataque | FB | ataque | Agente | maior | AberturaInteira",
            "fb-defesa | FB | defesa | Agente | maior | AberturaInteira",
            "trade-feito | Trade feito (aliado a até 20 m) | geral | Agente | maior | ",
            "trade-recebido | Trade recebido | geral | Agente | maior | ",
            "morte-isolada | Morte isolada (aliado a 25 m ou mais) | geral | Agente | menor | ",
            "duelo-perto | Duelo vencido perto (até 10 m) | geral | Partida | maior | ",
            "duelo-medio | " + Metricas.DueloMedio.Nome + " | geral | Partida | maior | ",
            "duelo-longe | " + Metricas.DueloLonge.Nome + " | geral | Partida | maior | ",
            "pos-plant | Saldo no pós-plant (ataque) | geral | Partida | maior | ",
            "retake | Saldo no retake (defesa) | geral | Partida | maior | ",
            "clutch | Clutch contra o esperado | geral | Partida | maior | ",
            "compra-fraca | Compra fraca com o time em full buy | geral | Partida | menor | ",
            "eco | Kills em eco | geral | Partida | maior | ",
            "mira-vandal | HS% de Vandal | geral | MesmoElo | maior | ",
            "mira-phantom | HS% de Phantom | geral | MesmoElo | maior | ",
            "mira-guardian | HS% de Guardian | geral | MesmoElo | maior | ",
            "mira-sheriff | HS% de Sheriff | geral | MesmoElo | maior | ",
            "habilidades | Habilidades | geral | Agente | maior | ",
        ];

        Assert.Equal(esperados, Todos.Select(c =>
            $"{c.Id} | {c.Metrica.Nome} | {c.Recorte.Nome} | {c.Regua} | {(c.MaiorEMelhor ? "maior" : "menor")} | "
            + $"{string.Join(", ", c.OutrasTentativas.Select(t => t.Method.Name))}"));
    }

    [Fact]
    public void Peso_e_quantas_vezes_a_situacao_aparece_vezes_quanto_ela_vale()
    {
        var c = new Custos(Historico);
        double Vezes(Metrica metrica, Recorte? recorte = null) => c.CasosPorRound(metrica, recorte ?? Recorte.Geral);
        double Mira(string arma) => c.RoundsCom(arma) * c.Mira;
        var esperados = new Dictionary<string, double>
        {
            ["primeira-da-sessao"] = Vezes(Metricas.Saldo, Recorte.NaSessao(1)),
            ["quarta-da-sessao-em-diante"] = Vezes(Metricas.Saldo, Recorte.NaSessao(4)),
            ["fd-ataque"] = Vezes(Metricas.FirstDeath, Recorte.Ataque) * c.FirstDeath(Lado.Ataque),
            ["fd-defesa"] = Vezes(Metricas.FirstDeath, Recorte.Defesa) * c.FirstDeath(Lado.Defesa),
            ["fb-ataque"] = Vezes(Metricas.FirstBlood, Recorte.Ataque) * c.FirstBlood(Lado.Ataque),
            ["fb-defesa"] = Vezes(Metricas.FirstBlood, Recorte.Defesa) * c.FirstBlood(Lado.Defesa),
            ["trade-feito"] = Vezes(Metricas.TradeFeito) * c.Kill,
            ["trade-recebido"] = Vezes(Metricas.TradeRecebido) * c.Kill,
            ["morte-isolada"] = Vezes(Metricas.MorteIsolada) * c.MorteIsolada,
            ["duelo-perto"] = Vezes(Metricas.DueloPerto) * c.Duelo,
            ["duelo-medio"] = Vezes(Metricas.DueloMedio) * c.Duelo,
            ["duelo-longe"] = Vezes(Metricas.DueloLonge) * c.Duelo,
            ["pos-plant"] = Vezes(Metricas.SaldoNoPosPlant),
            ["retake"] = Vezes(Metricas.SaldoNoRetake),
            ["clutch"] = Vezes(Metricas.Clutch),
            ["compra-fraca"] = Vezes(Metricas.CompraFraca) * c.CompraFraca,
            ["eco"] = Vezes(Metricas.KillsEmEco) * c.Kill,
            ["mira-vandal"] = Mira("Vandal"),
            ["mira-phantom"] = Mira("Phantom"),
            ["mira-guardian"] = Mira("Guardian"),
            ["mira-sheriff"] = Mira("Sheriff"),
            ["habilidades"] = Vezes(Metricas.Habilidades) * c.SaldoPorUnidade(Metricas.Habilidades, Metricas.Saldo),
        };

        foreach (var candidato in Todos.Where(t => t.Recorte.Dimensao != Dimensao.Agente))
            Assert.Equal(esperados[candidato.Id], candidato.Peso(c), 9);

        var jett = Candidatos.Para(Historico).Single(x => x.Id == "agente-jett");
        Assert.Equal(Vezes(Metricas.Saldo, Recorte.ComAgente("Jett")), jett.Peso(c), 9);
    }

    [Fact]
    public void Abrir_o_round_com_um_a_menos_vale_o_que_a_chance_do_time_cai()
    {
        // Com um a menos no ataque, o ataque vence 2 em 10; com um a menos na defesa, 9 em 10
        var historico = PorDia(40, _ => 100, (p, _) =>
        {
            for (var i = 0; i < 10; i++)
                p.Round(i < 2 ? Time.Red : Time.Blue, r => r.Kill(10, "b1", "r2"));
            for (var i = 0; i < 2; i++)
                p.Round(i < 1 ? Time.Red : Time.Blue, r => r.Kill(10, "r2", "b1"));
            return p;
        });
        var custos = new Custos(historico);
        double Ataque(int noAtaque, int naDefesa) => historico.Chances.Chance(Lado.Ataque, new Estado(noAtaque, naDefesa, false));

        Assert.Equal(Ataque(5, 5) - Ataque(4, 5), custos.FirstDeath(Lado.Ataque), 9);
        Assert.Equal(Ataque(5, 4) - Ataque(5, 5), custos.FirstDeath(Lado.Defesa), 9);
        Assert.Equal(Ataque(5, 4) - Ataque(5, 5), custos.FirstBlood(Lado.Ataque), 9);
        Assert.Equal(Ataque(5, 5) - Ataque(4, 5), custos.FirstBlood(Lado.Defesa), 9);
        Assert.NotEqual(custos.FirstDeath(Lado.Ataque), custos.FirstDeath(Lado.Defesa), 2);
    }

    [Fact]
    public void Duelo_vale_duas_kills_a_que_ele_deixa_de_fazer_e_a_que_ele_da()
    {
        var custos = new Custos(Historico);
        var outros = Historico.SerieDe(Metricas.ValorDaKill, Recorte.Geral)!.Outros.Aggregate((a, b) => a + b);

        Assert.InRange(custos.Kill, 0.05, 0.3);
        Assert.Equal(outros.Valor, custos.Kill, 9);
        Assert.Equal(2 * outros.Valor, custos.Duelo, 9);
    }

    [Fact]
    public void O_preco_da_mira_sai_de_todos_os_tiros_e_nao_so_dos_que_mataram()
    {
        // Todo mundo mata com dois tiros, um na cabeça: nas kills, a mira de b1 é igual todo dia. O que muda é quanto ele
        // acerta na cabeça de quem o matou, e nesses dias o saldo dele muda junto.
        var historico = PorDia(40, _ => 100, (p, i) => p.Round(i % 2 == 0 ? Time.Blue : Time.Red, r =>
        {
            r.Arma("b1", "Vandal").Tiros("b1", i % 2 == 0 ? 6 : 1, 10).Kill(10, "b1", "r2", arma: "Vandal", tiros: (1, 2));
            if (i % 2 != 0)
                r.Kill(20, "r3", "b1");
        }));
        var custos = new Custos(historico);
        var porPonto = custos.SaldoPorUnidade(Metricas.TodosOsTirosDasQuatro, Metricas.SaldoComAsQuatro);

        Assert.True(porPonto > 0);
        Assert.Equal(0, custos.SaldoPorUnidade(Metricas.HeadshotsDasQuatro, Metricas.SaldoComAsQuatro), 9);

        // 7 de 20 em todos os tiros são 0,35; 1 de 2 nas kills é 0,50: o ponto da segunda conta vale 0,7 do da primeira
        Assert.Equal(porPonto * 0.7, custos.Mira, 9);
    }

    [Fact]
    public void Saldo_por_unidade_compara_so_quem_joga_com_o_mesmo_agente()
    {
        // Dentro do agente, cada ponto de dano anda com dois de score. A Sage causa pouco dano e tem score alto: juntando os
        // agentes, pareceria que dano derruba o score.
        var historico = PorDia(40, _ => 100, (p, i) => p
            .Agente("b1", "Sage").Agente("b2", "Jett")
            .Round(Time.Red, r => r
                .Dano("b1", 20 + i).Score("b1", 900 + 2 * (20 + i))
                .Dano("b2", 200 + i).Score("b2", 2 * (200 + i))));

        Assert.Equal(2, new Custos(SoOsDois(historico)).SaldoPorUnidade(Metricas.Adr, Metricas.Acs), 6);

        // Só o segundo round, e só com os dois: os outros ficam sem agente
        static Historico SoOsDois(Historico h) => Retake.Analise.Historico.Criar(
            h.Partidas.Select(p => p.Dados with
            {
                Rounds = [p.Dados.Rounds[1]],
                Jogadores = [.. p.Dados.Jogadores.Select(j => j.Agente is "Sage" or "Jett" ? j : j with { Agente = null })],
            }),
            new JogadorId("eu"));
    }
}
