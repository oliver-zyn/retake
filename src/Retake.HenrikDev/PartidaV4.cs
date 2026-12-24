using System.Text.Json.Serialization;

namespace Retake.HenrikDev;

// O contrato de GET /valorant/v4/match, só com o que a análise usa. Tudo é anulável porque a API não promete nada:
// campos e itens de lista somem ou vêm nulos conforme a partida.

internal sealed record PartidaV4(
    MetadadosV4? Metadata,
    IReadOnlyList<JogadorV4?>? Players,
    IReadOnlyList<TimeV4?>? Teams,
    IReadOnlyList<RoundV4?>? Rounds,
    IReadOnlyList<KillV4?>? Kills);

internal sealed record MetadadosV4(
    string? MatchId,
    NomeV4? Map,
    long? GameLengthInMs,
    DateTimeOffset? StartedAt,
    FilaV4? Queue);

internal sealed record NomeV4(string? Name);

/// <summary>Numa kill, o <c>type</c> diz se foi arma, habilidade, faca, spike ou queda.</summary>
internal sealed record ArmaV4(string? Name, string? Type);

internal sealed record FilaV4(string? Id);

internal sealed record JogadorV4(string? Puuid, string? TeamId, NomeV4? Agent, HabilidadesV4? AbilityCasts, EloV4? Tier);

internal sealed record EloV4(int? Id, string? Name);

/// <summary>
/// No total da partida, os campos são <c>ability1</c> e <c>ability2</c>. Dentro do round são <c>ability_1</c> e
/// <c>ability_2</c>, e vêm sempre nulos.
/// </summary>
internal sealed record HabilidadesV4(int? Grenade, int? Ability1, int? Ability2);

internal sealed record TimeV4(string? TeamId, bool? Won, PlacarV4? Rounds);

/// <summary>Não conta os rounds entregues por rendição.</summary>
internal sealed record PlacarV4(int? Won);

/// <summary>O <c>winning_team_role</c> só vem preenchido nas partidas mais novas: nas de até setembro de 2026 é nulo.</summary>
internal sealed record RoundV4(
    int Id,
    string? Result,
    string? WinningTeam,
    string? WinningTeamRole,
    PlantV4? Plant,
    EventoV4? Defuse,
    IReadOnlyList<AtuacaoV4?>? Stats);

internal sealed record EventoV4(long? RoundTimeInMs);

internal sealed record PlantV4(long? RoundTimeInMs, QuemPlantouV4? Player);

internal sealed record QuemPlantouV4(string? Team);

internal sealed record AtuacaoV4(
    ReferenciaV4? Player,
    IReadOnlyList<DanoV4?>? DamageEvents,
    NumerosV4? Stats,
    EconomiaV4? Economy,
    bool? WasAfk);

internal sealed record ReferenciaV4(string? Puuid);

/// <summary>Quanto o jogador causou em outro no round. O <c>player</c> é quem levou.</summary>
internal sealed record DanoV4(ReferenciaV4? Player, int? Damage, int? Headshots, int? Bodyshots, int? Legshots);

internal sealed record NumerosV4(int? Score, int? Headshots, int? Bodyshots, int? Legshots);

internal sealed record EconomiaV4(int? LoadoutValue, NomeV4? Weapon);

internal sealed record KillV4(
    int? Round,
    long? TimeInRoundInMs,
    ReferenciaV4? Killer,
    ReferenciaV4? Victim,
    ArmaV4? Weapon,
    IReadOnlyList<ReferenciaV4?>? Assistants,
    PontoV4? Location,
    IReadOnlyList<LocalDeJogadorV4?>? PlayerLocations);

internal sealed record PontoV4(double? X, double? Y);

internal sealed record LocalDeJogadorV4(ReferenciaV4? Player, PontoV4? Location);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[JsonSerializable(typeof(PartidaV4))]
internal sealed partial class ContratoV4 : JsonSerializerContext;
