using System.Text.Json;
using Retake.Analise;

namespace Retake.HenrikDev;

/// <summary>Traduz o JSON de uma partida da API da HenrikDev (v4) para o domínio.</summary>
public static class LeitorDePartidas
{
    private const string FilaRanked = "competitive";
    private const string Rendicao = "Surrendered";
    private const string TipoArma = "Weapon";
    private const double UnidadesPorMetro = 100;

    private const int RoundsPorTempo = 12;

    /// <summary>Abaixo dele, o "elo" é Unrated ou um número que o jogo não usa.</summary>
    private const int PrimeiroElo = 3;

    /// <summary>
    /// A explosão da spike vem como 999 ou mais de dano do morto em si mesmo. O total de dano da própria API não a soma.
    /// </summary>
    private const int DanoDaExplosao = 999;

    /// <exception cref="FormatException">
    /// O texto não é JSON, falta algo sem o qual não há partida ou, na ranked, os rounds lidos não são os do placar.
    /// </exception>
    public static Partida Ler(Stream json)
    {
        try
        {
            var partida = JsonSerializer.Deserialize(json, ContratoV4.Default.PartidaV4);
            return Traduzir(partida ?? throw new FormatException("O arquivo está vazio."));
        }
        catch (JsonException erro)
        {
            throw new FormatException("O arquivo não é uma partida da HenrikDev (v4).", erro);
        }
    }

    private static Partida Traduzir(PartidaV4 partida)
    {
        var metadados = Exigir(partida.Metadata, "metadata");
        var kills = SemNulos(partida.Kills).ToLookup(k => k.Round);
        var ranked = metadados.Queue?.Id == FilaRanked;
        Round[] rounds = [.. SemNulos(partida.Rounds).Select(r => Traduzir(r, kills[r.Id])).OfType<Round>()];
        if (ranked)
            Conferir(rounds, partida);

        return new Partida
        {
            Id = Exigir(metadados.MatchId, "metadata.match_id"),
            Inicio = metadados.StartedAt ?? throw Falta("metadata.started_at"),
            Duracao = TimeSpan.FromMilliseconds(metadados.GameLengthInMs ?? throw Falta("metadata.game_length_in_ms")),
            Mapa = Exigir(metadados.Map?.Name, "metadata.map.name"),
            Ranked = ranked,
            Vencedor = TimeDe(SemNulos(partida.Teams).FirstOrDefault(t => t.Won == true)?.TeamId),
            Jogadores =
            [
                .. SemNulos(Exigir(partida.Players, "players")).Select(Traduzir).OfType<Jogador>().DistinctBy(j => j.Id),
            ],
            Rounds = rounds,
        };
    }

    /// <summary>
    /// Uma partida que perdeu rounds ainda contaria vitória e derrota, e os números sairiam errados sem ninguém notar. É
    /// melhor recusá-la. Só na ranked: outros modos não têm esses rounds e servem apenas para achar as sessões.
    /// </summary>
    private static void Conferir(Round[] lidos, PartidaV4 partida)
    {
        var jogados = SemNulos(partida.Rounds).Count(r => r.Result != Rendicao);
        if (jogados == 0)
            throw new FormatException("Nenhum round foi jogado.");

        if (lidos.Length != jogados)
            throw new FormatException($"Só deu para ler {lidos.Length} dos {jogados} rounds.");

        foreach (var time in SemNulos(partida.Teams))
        {
            var ganhos = lidos.Count(r => r.Vencedor == TimeDe(time.TeamId));
            if (time.Rounds?.Won is { } noPlacar && noPlacar != ganhos)
                throw new FormatException($"O placar dá {noPlacar} rounds a um time, e a lista de rounds, {ganhos}.");
        }
    }

    private static Jogador? Traduzir(JogadorV4 jogador)
    {
        if (IdDe(jogador.Puuid) is not { } id || TimeDe(jogador.TeamId) is not { } time)
            return null;

        return new Jogador
        {
            Id = id,
            Time = time,
            Agente = jogador.Agent?.Name,
            HabilidadesUsadas = jogador.AbilityCasts is { } h ? h.Grenade + h.Ability1 + h.Ability2 : null,
            Elo = jogador.Tier is { Id: >= PrimeiroElo and var ordem, Name: { } nome } ? new Elo(ordem, nome) : null,
        };
    }

    /// <returns>
    /// Nulo quando o round não foi jogado. O <c>result</c> vazio não é um deles: é o round que a defesa ganhou por tempo.
    /// </returns>
    private static Round? Traduzir(RoundV4 round, IEnumerable<KillV4> kills)
    {
        if (round.Result == Rendicao || TimeDe(round.WinningTeam) is not { } vencedor)
            return null;

        var danos = SemNulos(round.Stats)
            .SelectMany(a => SemNulos(a.DamageEvents).Select(d => (De: IdDe(a.Player?.Puuid), Em: IdDe(d.Player?.Puuid), Dano: d)))
            .ToLookup(d => (d.De, d.Em), d => d.Dano);

        return new Round
        {
            Numero = round.Id,
            Vencedor = vencedor,
            Atacante = AtacanteDe(round, vencedor),
            PlantEm = InstanteDe(round.Plant?.RoundTimeInMs),
            DefuseEm = InstanteDe(round.Defuse?.RoundTimeInMs),
            Atuacoes = [.. SemNulos(round.Stats).Select(Traduzir).OfType<Atuacao>()],
            Kills = [.. kills.Select(k => Traduzir(k, danos)).OfType<Kill>()],
        };
    }

    /// <summary>
    /// O lado que a API diz. Sem ele, o time que plantou, que só pode ser o atacante; sem plant, o número do round.
    /// </summary>
    private static Time AtacanteDe(RoundV4 round, Time vencedor) => LadoDe(round.WinningTeamRole) switch
    {
        Lado.Ataque => vencedor,
        Lado.Defesa => Adversario(vencedor),
        _ => TimeDe(round.Plant?.Player?.Team) ?? AtacantePeloNumero(round.Id),
    };

    /// <summary>Red ataca no primeiro tempo e Blue no segundo. Na prorrogação alternam, com Red primeiro.</summary>
    private static Time AtacantePeloNumero(int numero) => numero switch
    {
        < RoundsPorTempo => Time.Red,
        < 2 * RoundsPorTempo => Time.Blue,
        _ => numero % 2 == 0 ? Time.Red : Time.Blue,
    };

    private static Atuacao? Traduzir(AtuacaoV4 atuacao)
    {
        if (IdDe(atuacao.Player?.Puuid) is not { } jogador)
            return null;

        var numeros = atuacao.Stats;
        var naCabeca = numeros?.Headshots ?? 0;
        return new Atuacao
        {
            Jogador = jogador,
            Afk = atuacao.WasAfk ?? false,
            Dano = SemNulos(atuacao.DamageEvents)
                .Where(d => !(d.Damage >= DanoDaExplosao && IdDe(d.Player?.Puuid) == jogador))
                .Sum(d => d.Damage ?? 0),
            Score = numeros?.Score ?? 0,
            TirosNaCabeca = naCabeca,
            TirosAcertados = naCabeca + (numeros?.Bodyshots ?? 0) + (numeros?.Legshots ?? 0),
            ValorDaCompra = atuacao.Economy?.LoadoutValue,
            Arma = atuacao.Economy?.Weapon?.Name,
        };
    }

    private static Kill? Traduzir(KillV4 kill, ILookup<(JogadorId?, JogadorId?), DanoV4> danos)
    {
        if (IdDe(kill.Victim?.Puuid) is not { } vitima || InstanteDe(kill.TimeInRoundInMs) is not { } instante)
            return null;

        var posicoes = new Dictionary<JogadorId, Posicao>();
        foreach (var local in SemNulos(kill.PlayerLocations))
        {
            if (IdDe(local.Player?.Puuid) is { } jogador && PosicaoDe(local.Location) is { } posicao)
                posicoes[jogador] = posicao;
        }

        var autor = IdDe(kill.Killer?.Puuid);
        var naVitima = autor is null ? [] : danos[(autor, vitima)];
        var naCabeca = naVitima.Sum(d => d.Headshots ?? 0);
        return new Kill
        {
            Instante = instante,
            Autor = autor,
            Vitima = vitima,
            Arma = kill.Weapon is { Type: null or TipoArma } arma ? arma.Name : null,
            TirosNaCabeca = naCabeca,
            TirosAcertados = naCabeca + naVitima.Sum(d => (d.Bodyshots ?? 0) + (d.Legshots ?? 0)),
            Assistentes = [.. SemNulos(kill.Assistants).Select(a => IdDe(a.Puuid)).OfType<JogadorId>()],
            LocalDaVitima = PosicaoDe(kill.Location),
            Posicoes = posicoes,
        };
    }

    private static JogadorId? IdDe(string? puuid) => string.IsNullOrEmpty(puuid) ? null : new JogadorId(puuid);

    private static Time? TimeDe(string? time) => time switch
    {
        "Red" => Time.Red,
        "Blue" => Time.Blue,
        _ => null,
    };

    private static Lado? LadoDe(string? papel) => papel switch
    {
        "Attacker" => Lado.Ataque,
        "Defender" => Lado.Defesa,
        _ => null,
    };

    private static Time Adversario(Time time) => time == Time.Red ? Time.Blue : Time.Red;

    private static TimeSpan? InstanteDe(long? milissegundos) =>
        milissegundos is { } ms ? TimeSpan.FromMilliseconds(ms) : null;

    private static Posicao? PosicaoDe(PontoV4? ponto) => ponto is { X: { } x, Y: { } y }
        ? new Posicao(x / UnidadesPorMetro, y / UnidadesPorMetro)
        : null;

    private static IEnumerable<T> SemNulos<T>(IEnumerable<T?>? itens)
        where T : class => (itens ?? []).OfType<T>();

    private static T Exigir<T>(T? valor, string campo)
        where T : class => valor ?? throw Falta(campo);

    private static FormatException Falta(string campo) => new($"Falta o campo {campo}.");
}
