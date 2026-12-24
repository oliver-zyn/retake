using System.Text;
using System.Text.Json.Nodes;
using Retake.Analise;
using Retake.HenrikDev;

namespace Retake.Testes.HenrikDev;

/// <summary>Uma partida inventada, no formato v4 da HenrikDev, para cada teste mudar o que precisa.</summary>
internal static class PartidaEmJson
{
    public static readonly string[] Puuids = [.. Enumerable.Range(0, 10).Select(i => $"puuid-inventado-{i}")];

    /// <summary>Dois rounds ganhos pelo ataque, com uma kill do primeiro jogador em cada um.</summary>
    public static JsonObject Nova(string id = "partida-1", string inicio = "2026-01-10T20:00:00.000Z") => new()
    {
        ["metadata"] = new JsonObject
        {
            ["match_id"] = id,
            ["map"] = new JsonObject { ["id"] = "mapa", ["name"] = "Haven" },
            ["game_length_in_ms"] = 1_800_000,
            ["started_at"] = inicio,
            ["queue"] = new JsonObject { ["id"] = "competitive", ["name"] = "Competitive" },
        },
        ["players"] = new JsonArray([.. Puuids.Select(Jogador)]),
        ["teams"] = new JsonArray(
            new JsonObject { ["team_id"] = "Red", ["won"] = true, ["rounds"] = Placar(2, 0) },
            new JsonObject { ["team_id"] = "Blue", ["won"] = false, ["rounds"] = Placar(0, 2) }),
        ["rounds"] = new JsonArray(Round(0), Round(1)),
        ["kills"] = new JsonArray(Kill(0), Kill(1)),
    };

    /// <summary>Troca os rounds por estes e acerta o placar.</summary>
    public static JsonObject ComRounds(this JsonObject json, params JsonObject[] rounds)
    {
        json["rounds"] = new JsonArray([.. rounds]);
        var red = rounds.Count(r => (string?)r["winning_team"] == "Red" && (string?)r["result"] != "Surrendered");
        var blue = rounds.Count(r => (string?)r["winning_team"] == "Blue" && (string?)r["result"] != "Surrendered");
        json["teams"]![0]!["rounds"] = Placar(red, blue);
        json["teams"]![1]!["rounds"] = Placar(blue, red);
        return json;
    }

    public static Partida Ler(this JsonNode json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        return LeitorDePartidas.Ler(stream);
    }

    public static JsonObject Referencia(int jogador) => new()
    {
        ["puuid"] = Puuids[jogador],
        ["name"] = $"nick-inventado-{jogador}",
        ["tag"] = "tag",
        ["team"] = jogador < 5 ? "Red" : "Blue",
    };

    private static JsonObject Jogador(string puuid, int i) => new()
    {
        ["puuid"] = puuid,
        ["name"] = $"nick-inventado-{i}",
        ["tag"] = "tag",
        ["team_id"] = i < 5 ? "Red" : "Blue",
        ["agent"] = new JsonObject { ["name"] = "Sova" },
        ["tier"] = new JsonObject { ["id"] = 22, ["name"] = "Ascendant 2" },
        ["ability_casts"] = new JsonObject
        {
            ["grenade"] = 1,
            ["ability1"] = 20,
            ["ability2"] = 300,
            ["ultimate"] = 4000,
        },
    };

    private static JsonObject Placar(int ganhos, int perdidos) => new() { ["won"] = ganhos, ["lost"] = perdidos };

    public static JsonObject Round(int id) => new()
    {
        ["id"] = id,
        ["result"] = "Elimination",
        ["winning_team"] = "Red",
        ["winning_team_role"] = "Attacker",
        ["plant"] = new JsonObject { ["round_time_in_ms"] = 40_000, ["site"] = "A", ["player"] = Referencia(0) },
        ["defuse"] = null,
        ["stats"] = new JsonArray([.. Puuids.Select((_, i) => Atuacao(i))]),
    };

    /// <summary>Os tiros de um jogador que acertaram outro no round.</summary>
    public static JsonObject Tiros(int vitima, int naCabeca, int noCorpo) => new()
    {
        ["player"] = Referencia(vitima),
        ["damage"] = 0,
        ["headshots"] = naCabeca,
        ["bodyshots"] = noCorpo,
        ["legshots"] = 0,
    };

    private static JsonObject Atuacao(int jogador) => new()
    {
        ["player"] = Referencia(jogador),
        ["ability_casts"] = new JsonObject { ["grenade"] = null, ["ability_1"] = null, ["ability_2"] = null },
        ["damage_events"] = new JsonArray(new JsonObject { ["damage"] = 100 }, new JsonObject { ["damage"] = 40 }),
        ["stats"] = new JsonObject { ["score"] = 250, ["headshots"] = 1, ["bodyshots"] = 2, ["legshots"] = 1 },
        ["economy"] = new JsonObject
        {
            ["loadout_value"] = 3900,
            ["weapon"] = new JsonObject { ["name"] = "Phantom", ["type"] = "Weapon" },
        },
        ["was_afk"] = false,
    };

    public static JsonObject Kill(int round, int autor = 0, int vitima = 5) => new()
    {
        ["round"] = round,
        ["time_in_round_in_ms"] = 15_805,
        ["killer"] = Referencia(autor),
        ["victim"] = Referencia(vitima),
        ["assistants"] = new JsonArray(Referencia(1)),
        ["location"] = new JsonObject { ["x"] = 1000, ["y"] = -500 },
        ["weapon"] = new JsonObject { ["name"] = "Phantom", ["type"] = "Weapon" },
        ["player_locations"] = new JsonArray(new JsonObject
        {
            ["player"] = Referencia(0),
            ["location"] = new JsonObject { ["x"] = 1000, ["y"] = 700 },
        }),
    };
}
