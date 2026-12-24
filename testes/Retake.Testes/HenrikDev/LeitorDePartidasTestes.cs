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

        Assert.Equal(0, Assert.Single(json.Ler().Rounds).Numero);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Round_ganho_por_tempo_vem_sem_resultado_e_conta(string? resultado)
    {
        var json = PartidaEmJson.Nova();
        json["rounds"]![1]!["result"] = resultado;
        json["rounds"]![1]!["winning_team"] = "Blue";
        json["rounds"]![1]!["winning_team_role"] = "Defender";

        var round = json.Ler().Rounds[1];

        Assert.Equal((Time.Blue, Time.Red), (round.Vencedor, round.Atacante));
    }

    [Theory]
    [InlineData("winning_team")]
    [InlineData("winning_team_role")]
    public void Round_sem_vencedor_ou_sem_lado_fica_de_fora(string campo)
    {
        var json = PartidaEmJson.Nova();
        json["rounds"]![0]![campo] = null;

        Assert.Single(json.Ler().Rounds);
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

    private static void AnularTudo(JsonNode objeto, params string[] menos)
    {
        foreach (var campo in objeto.AsObject().Select(p => p.Key).Except(menos).ToArray())
            objeto[campo] = null;
    }
}
