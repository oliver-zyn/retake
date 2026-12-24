using System.Text.Json;
using System.Text.Json.Nodes;
using Retake.Analise;

namespace Retake.DeMentira;

/// <summary>Escreve uma partida inventada como a HenrikDev (v4) a escreveria, só com os campos que a análise lê.</summary>
public static class PartidaParaJson
{
    /// <param name="partida">A partida do simulador.</param>
    /// <param name="id">O id que ela terá na API.</param>
    /// <param name="inicio">Quando ela começou.</param>
    /// <param name="puuid">O id do jogador no lugar de <see cref="Simulador.Eu"/>.</param>
    public static byte[] Escrever(Partida partida, string id, DateTimeOffset inicio, string puuid)
    {
        return JsonSerializer.SerializeToUtf8Bytes(new JsonObject
        {
            ["metadata"] = new JsonObject
            {
                ["match_id"] = id,
                ["map"] = Nome(partida.Mapa),
                ["game_length_in_ms"] = (long)partida.Duracao.TotalMilliseconds,
                ["started_at"] = inicio.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", null),
                ["queue"] = new JsonObject { ["id"] = "competitive" },
            },
            ["players"] = Lista(partida.Jogadores, j => new JsonObject
            {
                ["puuid"] = Id(j.Id),
                ["name"] = "Inventado",
                ["tag"] = "0000",
                ["team_id"] = j.Time.ToString(),
                ["agent"] = Nome(j.Agente),
                ["tier"] = new JsonObject { ["id"] = j.Elo!.Ordem, ["name"] = j.Elo.Nome },
                ["ability_casts"] = new JsonObject { ["grenade"] = j.HabilidadesUsadas, ["ability1"] = 0, ["ability2"] = 0 },
            }),
            ["teams"] = Lista(Enum.GetValues<Time>(), time => new JsonObject
            {
                ["team_id"] = time.ToString(),
                ["won"] = partida.Vencedor == time,
                ["rounds"] = new JsonObject { ["won"] = partida.Rounds.Count(r => r.Vencedor == time) },
            }),
            ["rounds"] = Lista(partida.Rounds, Round),
            ["kills"] = new JsonArray([.. partida.Rounds.SelectMany(r => r.Kills.Select(k => Kill(r, k)))]),
        });

        JsonObject Round(Round r) => new()
        {
            ["id"] = r.Numero,
            ["result"] = "Elimination",
            ["winning_team"] = r.Vencedor.ToString(),
            ["winning_team_role"] = r.Vencedor == r.Atacante ? "Attacker" : "Defender",
            ["plant"] = r.PlantEm is { } plant ? new JsonObject { ["round_time_in_ms"] = (long)plant.TotalMilliseconds } : null,
            ["defuse"] = r.DefuseEm is { } defuse ? new JsonObject { ["round_time_in_ms"] = (long)defuse.TotalMilliseconds } : null,
            ["stats"] = Lista(r.Atuacoes, a => new JsonObject
            {
                ["player"] = Quem(a.Jogador),
                ["damage_events"] = new JsonArray(
                [
                    new JsonObject { ["damage"] = a.Dano },
                    .. r.Kills.Where(k => k.Autor == a.Jogador).Select(k => new JsonObject
                    {
                        ["player"] = Quem(k.Vitima),
                        ["damage"] = 0,
                        ["headshots"] = k.TirosNaCabeca,
                        ["bodyshots"] = k.TirosAcertados - k.TirosNaCabeca,
                    }),
                ]),
                ["stats"] = new JsonObject
                {
                    ["score"] = a.Score,
                    ["headshots"] = a.TirosNaCabeca,
                    ["bodyshots"] = a.TirosAcertados - a.TirosNaCabeca,
                },
                ["economy"] = new JsonObject { ["loadout_value"] = a.ValorDaCompra, ["weapon"] = Nome(a.Arma) },
                ["was_afk"] = a.Afk,
            }),
        };

        JsonObject Kill(Round r, Kill k) => new()
        {
            ["round"] = r.Numero,
            ["time_in_round_in_ms"] = (long)k.Instante.TotalMilliseconds,
            ["killer"] = k.Autor is { } autor ? Quem(autor) : null,
            ["victim"] = Quem(k.Vitima),
            ["weapon"] = Nome(k.Arma),
            ["assistants"] = Lista(k.Assistentes, Quem),
            ["location"] = Local(k.LocalDaVitima ?? default),
            ["player_locations"] = Lista(k.Posicoes, p => new JsonObject { ["player"] = Quem(p.Key), ["location"] = Local(p.Value) }),
        };

        JsonObject Quem(JogadorId jogador) => new() { ["puuid"] = Id(jogador) };

        string Id(JogadorId jogador) => jogador == Simulador.Eu ? puuid : jogador.Valor;
    }

    private static JsonObject Nome(string? nome) => new() { ["name"] = nome };

    /// <summary>A API conta em unidades do mapa: cem são um metro.</summary>
    private static JsonObject Local(Posicao p) => new() { ["x"] = p.X * 100, ["y"] = p.Y * 100 };

    private static JsonArray Lista<T>(IEnumerable<T> itens, Func<T, JsonObject> escrever) => new([.. itens.Select(escrever)]);
}
