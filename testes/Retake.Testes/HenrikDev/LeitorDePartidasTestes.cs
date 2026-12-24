using System.Text;
using System.Text.Json.Nodes;
using Retake.Analise;
using Retake.HenrikDev;

namespace Retake.Testes.HenrikDev;

public class LeitorDePartidasTestes
{
    [Fact]
    public void Traduz_a_partida_para_o_dominio()
    {
        var partida = PartidaEmJson.Nova().Ler();
        var kill = partida.Rounds[1].Kills.Single();
        var atuacao = partida.Rounds[0].Atuacoes[0];

        Assert.Equal(("partida-1", "Haven", true), (partida.Id, partida.Mapa, partida.Ranked));
        Assert.Equal(new DateTimeOffset(2026, 1, 10, 20, 0, 0, TimeSpan.Zero), partida.Inicio);
        Assert.Equal(TimeSpan.FromMinutes(30), partida.Duracao);
        Assert.Equal(Time.Red, partida.Vencedor);
        Assert.Equal(10, partida.Jogadores.Count);
        Assert.Equal((Time.Red, Time.Red), (partida.Rounds[0].Vencedor, partida.Rounds[0].Atacante));
        Assert.Equal(TimeSpan.FromSeconds(40), partida.Rounds[0].PlantEm);
        Assert.Equal((140, 1, 4, 3900), (atuacao.Dano, atuacao.TirosNaCabeca, atuacao.TirosAcertados, atuacao.ValorDaCompra));
        Assert.Equal(TimeSpan.FromMilliseconds(15_805), kill.Instante);
        Assert.Equal(new JogadorId(PartidaEmJson.Puuids[0]), kill.Autor);
        Assert.Equal([new JogadorId(PartidaEmJson.Puuids[1])], kill.Assistentes);
    }

    [Fact]
    public void Le_o_score_a_arma_da_compra_a_da_kill_e_o_elo()
    {
        var json = PartidaEmJson.Nova();
        json["kills"]![0]!["weapon"]!["name"] = "Vandal";

        var partida = json.Ler();
        var atuacao = partida.Rounds[0].Atuacoes[0];

        Assert.Equal((250, "Phantom"), (atuacao.Score, atuacao.Arma));
        Assert.Equal("Vandal", partida.Rounds[0].Kills[0].Arma);
        Assert.Equal(new Elo(22, "Ascendant 2"), partida.Jogadores[0].Elo);
    }

    [Fact]
    public void Kill_traz_os_tiros_do_autor_que_acertaram_a_vitima()
    {
        var json = PartidaEmJson.Nova();
        var danos = json["rounds"]![0]!["stats"]![0]!["damage_events"]!.AsArray();
        danos.Add(Em(5, cabeca: 1, corpo: 2, perna: 1));
        danos.Add(Em(5, cabeca: 1, corpo: 0, perna: null));
        danos.Add(Em(6, cabeca: 7, corpo: 7, perna: 7));

        // Os da vítima no autor não são da kill, e o outro round não tem tiro nenhum
        json["rounds"]![0]!["stats"]![5]!["damage_events"]!.AsArray().Add(Em(0, cabeca: 9, corpo: 9, perna: 9));

        var rounds = json.Ler().Rounds;

        Assert.Equal((2, 5), (rounds[0].Kills[0].TirosNaCabeca, rounds[0].Kills[0].TirosAcertados));
        Assert.Equal((0, 0), (rounds[1].Kills[0].TirosNaCabeca, rounds[1].Kills[0].TirosAcertados));

        static JsonObject Em(int vitima, int? cabeca, int? corpo, int? perna) => new()
        {
            ["player"] = PartidaEmJson.Referencia(vitima),
            ["damage"] = 10,
            ["headshots"] = cabeca,
            ["bodyshots"] = corpo,
            ["legshots"] = perna,
        };
    }

    [Theory]
    [InlineData("Weapon", "Phantom")]
    [InlineData("Ability", null)]
    [InlineData("Melee", null)]
    public void So_kill_de_arma_diz_a_arma(string tipo, string? arma)
    {
        var json = PartidaEmJson.Nova();
        json["kills"]![0]!["weapon"]!["type"] = tipo;

        Assert.Equal(arma, json.Ler().Rounds[0].Kills[0].Arma);
    }

    [Fact]
    public void Unrated_nao_e_um_elo()
    {
        var json = PartidaEmJson.Nova();
        json["players"]![0]!["tier"] = new JsonObject { ["id"] = 0, ["name"] = "Unrated" };
        json["players"]![1]!["tier"] = null;
        json["players"]![2]!["tier"] = new JsonObject { ["id"] = 3, ["name"] = "Iron 1" };

        Assert.Equal([null, null, new Elo(3, "Iron 1")], json.Ler().Jogadores.Take(3).Select(j => j.Elo));
    }

    [Fact]
    public void Cem_unidades_do_mapa_sao_um_metro()
    {
        var kill = PartidaEmJson.Nova().Ler().Rounds[0].Kills[0];

        Assert.Equal(new Posicao(10, -5), kill.LocalDaVitima);
        Assert.Equal(12, kill.Posicoes.Single().Value.DistanciaAte(kill.LocalDaVitima!.Value));
    }

    [Fact]
    public void Soma_as_tres_habilidades_do_total_da_partida_sem_a_ultimate()
    {
        Assert.Equal(321, PartidaEmJson.Nova().Ler().Jogadores[0].HabilidadesUsadas);
    }

    [Fact]
    public void Total_de_habilidades_incompleto_e_desconhecido_e_nao_menor()
    {
        var json = PartidaEmJson.Nova();
        json["players"]![0]!["ability_casts"]!.AsObject().Remove("ability1");
        json["players"]![1]!["ability_casts"] = null;

        var jogadores = json.Ler().Jogadores;

        Assert.Null(jogadores[0].HabilidadesUsadas);
        Assert.Null(jogadores[1].HabilidadesUsadas);
    }

    [Fact]
    public void Morrer_na_explosao_da_spike_nao_e_dano_causado()
    {
        var json = PartidaEmJson.Nova();
        var danos = json["rounds"]![0]!["stats"]![0]!["damage_events"]!.AsArray();
        danos.Add(new JsonObject { ["player"] = PartidaEmJson.Referencia(0), ["damage"] = 999 });
        danos.Add(new JsonObject { ["player"] = PartidaEmJson.Referencia(0), ["damage"] = 30 });

        // Os 140 de sempre e a queda de 30, que o jogo também soma
        Assert.Equal(170, json.Ler().Rounds[0].Atuacoes[0].Dano);
    }

    [Fact]
    public void Le_o_AFK_e_o_instante_do_defuse()
    {
        var json = PartidaEmJson.Nova();
        json["rounds"]![0]!["stats"]![3]!["was_afk"] = true;
        json["rounds"]![0]!["defuse"] = new JsonObject { ["round_time_in_ms"] = 61_500 };

        var round = json.Ler().Rounds[0];

        Assert.Equal([3], round.Atuacoes.Index().Where(a => a.Item.Afk).Select(a => a.Index));
        Assert.Equal(TimeSpan.FromSeconds(61.5), round.DefuseEm);
    }

    [Fact]
    public void Item_nulo_em_qualquer_lista_e_ignorado()
    {
        var json = PartidaEmJson.Nova();
        var round = json["rounds"]![0]!;
        JsonNode?[] listas =
        [
            json["players"], json["teams"], json["rounds"], json["kills"],
            round["stats"], round["stats"]![0]!["damage_events"],
            json["kills"]![0]!["assistants"], json["kills"]![0]!["player_locations"],
        ];
        foreach (var lista in listas)
            lista!.AsArray().Insert(0, null);

        var partida = json.Ler();

        Assert.Equal((10, 2), (partida.Jogadores.Count, partida.Rounds.Count));
        Assert.Equal(140, partida.Rounds[0].Atuacoes[0].Dano);
        Assert.Single(partida.Rounds[0].Kills[0].Assistentes);
        Assert.Single(partida.Rounds[0].Kills[0].Posicoes);
    }

    [Fact]
    public void Jogador_repetido_entra_uma_vez_so()
    {
        var json = PartidaEmJson.Nova();
        json["players"]!.AsArray().Add(json["players"]![0]!.DeepClone());

        Assert.Equal(10, json.Ler().Jogadores.Count);
    }

    [Fact]
    public void Round_entregue_por_rendicao_nao_foi_jogado()
    {
        var json = PartidaEmJson.Nova();
        json["rounds"]![1]!["result"] = "Surrendered";
        json["teams"]![0]!["rounds"]!["won"] = 1;

        Assert.Equal(0, Assert.Single(json.Ler().Rounds).Numero);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Round_ganho_por_tempo_vem_sem_resultado_e_conta(string? resultado)
    {
        var porTempo = PartidaEmJson.Round(1);
        porTempo["result"] = resultado;
        porTempo["winning_team"] = "Blue";
        porTempo["winning_team_role"] = "Defender";

        var round = PartidaEmJson.Nova().ComRounds(PartidaEmJson.Round(0), porTempo).Ler().Rounds[1];

        Assert.Equal((Time.Blue, Time.Red), (round.Vencedor, round.Atacante));
    }

    [Theory]
    [InlineData(0, "Red")]
    [InlineData(11, "Red")] // último do primeiro tempo
    [InlineData(12, "Blue")]
    [InlineData(23, "Blue")] // último do segundo
    [InlineData(24, "Red")] // a prorrogação alterna a cada round
    [InlineData(25, "Blue")]
    [InlineData(26, "Red")]
    public void Sem_o_campo_do_lado_quem_ataca_sai_do_numero_do_round(int numero, string atacante)
    {
        // As partidas de até setembro de 2026 vêm assim. Quem venceu não diz nada sobre o lado.
        foreach (var vencedor in (string[])["Red", "Blue"])
        {
            var round = SemLado(numero, vencedor, quemPlantou: null);

            Assert.Equal(atacante, PartidaEmJson.Nova().ComRounds(round).Ler().Rounds[0].Atacante.ToString());
        }
    }

    [Theory]
    [InlineData(null, Time.Blue)] // Blue plantou no primeiro tempo: ataca quem plantou
    [InlineData("Attacker", Time.Red)] // com o campo presente, vale o campo
    [InlineData("Defender", Time.Blue)]
    [InlineData("um valor novo", Time.Blue)]
    public void Quem_plantou_desmente_o_numero_do_round_mas_nao_o_campo(string? papel, Time atacante)
    {
        var round = SemLado(numero: 3, vencedor: "Red", quemPlantou: "Blue");
        round["winning_team_role"] = papel;

        Assert.Equal(atacante, PartidaEmJson.Nova().ComRounds(round).Ler().Rounds[0].Atacante);
    }

    [Fact]
    public void Partida_antiga_e_nova_dao_os_mesmos_rounds()
    {
        // Vinte e seis rounds, com vencedor alternado a cada três: nos dois formatos, mesmo placar e mesmos lados
        var nova = Enumerable.Range(0, 26).Select(i =>
        {
            var round = SemLado(i, i % 3 == 0 ? "Red" : "Blue", quemPlantou: null);
            var redAtaca = i < 12 || i is 24;
            round["winning_team_role"] = redAtaca == (i % 3 == 0) ? "Attacker" : "Defender";
            return round;
        }).ToArray();
        var antiga = nova.Select(r => r.DeepClone().AsObject()).ToArray();
        foreach (var round in antiga)
            round["winning_team_role"] = null;

        var (daNova, daAntiga) = (PartidaEmJson.Nova().ComRounds(nova).Ler(), PartidaEmJson.Nova().ComRounds(antiga).Ler());

        Assert.Equal(26, daAntiga.Rounds.Count);
        Assert.Equal((9, 17), (daAntiga.Rounds.Count(r => r.Vencedor == Time.Red), daAntiga.Rounds.Count(r => r.Vencedor == Time.Blue)));
        Assert.Equal(daNova.Rounds.Select(r => r.Atacante), daAntiga.Rounds.Select(r => r.Atacante));
    }

    [Fact]
    public void Ranked_que_perde_round_e_recusada()
    {
        var json = PartidaEmJson.Nova();
        json["rounds"]![0]!["winning_team"] = null;

        Assert.Equal("Só deu para ler 1 dos 2 rounds.", Assert.Throws<FormatException>(() => json.Ler()).Message);
    }

    [Fact]
    public void Ranked_com_rounds_que_nao_batem_com_o_placar_e_recusada()
    {
        // Um round sumiu da lista, mas o placar o conta
        var json = PartidaEmJson.Nova();
        json["rounds"]!.AsArray().RemoveAt(1);

        Assert.Equal(
            "O placar dá 2 rounds a um time, e a lista de rounds, 1.", Assert.Throws<FormatException>(() => json.Ler()).Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Ranked_sem_nenhum_round_jogado_e_recusada(bool rendida)
    {
        var entregue = PartidaEmJson.Round(0);
        entregue["result"] = "Surrendered";
        var json = PartidaEmJson.Nova().ComRounds(rendida ? [entregue] : []);

        Assert.Equal("Nenhum round foi jogado.", Assert.Throws<FormatException>(() => json.Ler()).Message);
    }

    [Fact]
    public void Outro_modo_sem_rounds_ainda_serve_para_achar_a_sessao()
    {
        var json = PartidaEmJson.Nova().ComRounds();
        json["metadata"]!["queue"]!["id"] = "deathmatch";

        Assert.Empty(json.Ler().Rounds);
    }

    [Fact]
    public void Outro_modo_de_jogo_nao_e_ranked()
    {
        var json = PartidaEmJson.Nova();
        json["metadata"]!["queue"]!["id"] = "unrated";

        Assert.False(json.Ler().Ranked);
    }

    [Fact]
    public void Empate_nao_tem_vencedor()
    {
        var json = PartidaEmJson.Nova();
        json["teams"]![0]!["won"] = false;

        Assert.Null(json.Ler().Vencedor);
    }

    [Fact]
    public void Campo_nulo_onde_a_API_costuma_falhar_nao_derruba_a_leitura()
    {
        var json = PartidaEmJson.Nova();
        json["metadata"]!["queue"] = null;
        json["teams"] = null;
        json["players"]![0]!["agent"] = null;
        AnularTudo(json["rounds"]![0]!["stats"]![0]!, menos: "player");
        json["rounds"]![1]!["stats"] = null;
        json["rounds"]![1]!["plant"] = null;
        AnularTudo(json["kills"]![0]!, menos: ["round", "victim", "time_in_round_in_ms"]);
        json["kills"]![1]!["victim"] = null;

        var partida = json.Ler();
        var atuacao = partida.Rounds[0].Atuacoes[0];
        var kill = Assert.Single(partida.Rounds[0].Kills);

        Assert.Null(partida.Jogadores[0].Agente);
        Assert.Equal((0, 0, null, false), (atuacao.Dano, atuacao.TirosAcertados, atuacao.ValorDaCompra, atuacao.Afk));
        Assert.Null(kill.Autor);
        Assert.Null(kill.LocalDaVitima);
        Assert.Empty(kill.Posicoes);
        Assert.Empty(partida.Rounds[1].Kills);
        Assert.Empty(partida.Rounds[1].Atuacoes);
    }

    [Theory]
    [InlineData("match_id")]
    [InlineData("map")]
    [InlineData("started_at")]
    [InlineData("game_length_in_ms")]
    public void Sem_o_essencial_a_partida_e_recusada_dizendo_o_que_faltou(string campo)
    {
        var json = PartidaEmJson.Nova();
        json["metadata"]![campo] = null;

        Assert.Contains(campo, Assert.Throws<FormatException>(() => json.Ler()).Message);
    }

    [Theory]
    [InlineData("isto não é JSON")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    public void Texto_que_nao_e_partida_e_recusado(string texto)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(texto));

        Assert.Throws<FormatException>(() => LeitorDePartidas.Ler(stream));
    }

    private static JsonObject SemLado(int numero, string vencedor, string? quemPlantou)
    {
        var round = PartidaEmJson.Round(numero);
        round["winning_team"] = vencedor;
        round["winning_team_role"] = null;
        round["plant"] = quemPlantou is null ? null : new JsonObject
        {
            ["round_time_in_ms"] = 40_000,
            ["player"] = new JsonObject { ["puuid"] = "puuid-inventado", ["team"] = quemPlantou },
        };
        return round;
    }

    private static void AnularTudo(JsonNode objeto, params string[] menos)
    {
        foreach (var campo in objeto.AsObject().Select(p => p.Key).Except(menos).ToArray())
            objeto[campo] = null;
    }
}
