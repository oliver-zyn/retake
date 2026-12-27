using Retake.Analise;

namespace Retake.Testes.Analise;

/// <summary>
/// Monta uma partida para teste. No Red jogam "eu" e "r2" a "r5"; no Blue, "b1" a "b5". O Red começa no ataque. Quem o
/// teste não menciona fica parado na origem do mapa, com full buy e sem dano. Fora "eu" e os amigos, "b1" é outra pessoa em
/// cada partida.
/// </summary>
public sealed class PartidaFabricada
{
    public static readonly JogadorId Eu = new("eu");

    private static readonly string[] Red = ["eu", "r2", "r3", "r4", "r5"];
    private static readonly string[] Blue = ["b1", "b2", "b3", "b4", "b5"];

    private readonly Dictionary<string, string?> _agentes = [];
    private readonly Dictionary<string, int> _habilidades = [];
    private readonly Dictionary<string, Elo> _elos = [];
    private readonly HashSet<string> _amigos = [];
    private readonly List<Round> _rounds = [];
    private string _id = Guid.NewGuid().ToString();
    private DateTimeOffset _inicio = new(2026, 1, 10, 20, 0, 0, TimeSpan.Zero);
    private TimeSpan _duracao = TimeSpan.FromMinutes(40);
    private string _mapa = "Haven";
    private bool _ranked = true;
    private bool _semMim;
    private Time? _vencedor = Time.Red;

    public PartidaFabricada ComId(string id) => Com(() => _id = id);

    public PartidaFabricada No(string mapa) => Com(() => _mapa = mapa);

    public PartidaFabricada Em(DateTimeOffset inicio, int minutos = 40) =>
        Com(() => (_inicio, _duracao) = (inicio, TimeSpan.FromMinutes(minutos)));

    public PartidaFabricada ForaDaRanked() => Com(() => _ranked = false);

    public PartidaFabricada SemMim() => Com(() => _semMim = true);

    public PartidaFabricada Agente(string jogador, string? agente) => Com(() => _agentes[jogador] = agente);

    /// <summary>A mesma pessoa em todas as partidas em que é declarado.</summary>
    public PartidaFabricada ComAmigo(string jogador) => Com(() => _amigos.Add(jogador));

    /// <summary>Quem não é mencionado fica sem elo.</summary>
    public PartidaFabricada Elo(string jogador, int ordem) =>
        Com(() => _elos[jogador] = new Elo(ordem, $"Elo {ordem}"));

    /// <summary>Sem isto, quem ganha é o Red, seja qual for o placar. Nulo é empate.</summary>
    public PartidaFabricada VencidaPor(Time? vencedor) => Com(() => _vencedor = vencedor);

    public PartidaFabricada Habilidades(string jogador, int total) => Com(() => _habilidades[jogador] = total);

    public PartidaFabricada Round(Time vencedor, Action<RoundFabricado>? montar = null)
    {
        var round = new RoundFabricado(_rounds.Count, vencedor, [.. Red, .. Blue]);
        montar?.Invoke(round);
        _rounds.Add(round.Montar());
        return this;
    }

    public PartidaFabricada Rounds(int quantos, Time vencedor, Action<RoundFabricado>? montar = null)
    {
        for (var i = 0; i < quantos; i++)
            Round(vencedor, montar);

        return this;
    }

    public Partida Montar() => new()
    {
        Id = _id,
        Inicio = _inicio,
        Duracao = _duracao,
        Mapa = _mapa,
        Ranked = _ranked,
        Vencedor = _vencedor,
        Jogadores = [.. Red.Where(j => !_semMim || j != "eu").Select(j => Jogador(j, Time.Red)), .. Blue.Select(j => Jogador(j, Time.Blue))],
        Rounds = [.. _rounds.Select(ComOsIds)],
    };

    private JogadorId Id(string jogador) => new(jogador == "eu" || _amigos.Contains(jogador) ? jogador : $"{jogador}-{_id}");

    private JogadorId Id(JogadorId jogador) => Id(jogador.Valor);

    private Round ComOsIds(Round round) => round with
    {
        Atuacoes = [.. round.Atuacoes.Select(a => a with { Jogador = Id(a.Jogador) })],
        Kills =
        [
            .. round.Kills.Select(k => k with
            {
                Autor = k.Autor is { } autor ? Id(autor) : null,
                Vitima = Id(k.Vitima),
                Assistentes = [.. k.Assistentes.Select(Id)],
                Posicoes = k.Posicoes.ToDictionary(p => Id(p.Key), p => p.Value),
            }),
        ],
    };

    private Jogador Jogador(string id, Time time) => new()
    {
        Id = Id(id),
        Time = time,
        Agente = _agentes.GetValueOrDefault(id, "Sova"),
        HabilidadesUsadas = _habilidades.TryGetValue(id, out var total) ? total : null,
        Elo = _elos.GetValueOrDefault(id),
    };

    private PartidaFabricada Com(Action mudar)
    {
        mudar();
        return this;
    }
}

public sealed class RoundFabricado(int numero, Time vencedor, string[] jogadores)
{
    private readonly Dictionary<string, Atuacao> _atuacoes = jogadores.ToDictionary(
        j => j,
        j => new Atuacao { Jogador = new JogadorId(j), ValorDaCompra = 3900 });

    private readonly Dictionary<JogadorId, Posicao> _vivos = jogadores.ToDictionary(
        j => new JogadorId(j),
        _ => new Posicao(0, 0));

    private readonly List<Kill> _kills = [];
    private double? _plant;
    private double? _defuse;

    /// <summary>Põe o jogador a tantos metros da origem, da próxima kill em diante.</summary>
    public RoundFabricado Longe(string jogador, double metros) => Em(jogador, new Posicao(metros, 0));

    /// <summary>O mesmo, em um ponto qualquer do mapa.</summary>
    public RoundFabricado Em(string jogador, Posicao onde)
    {
        _vivos[new JogadorId(jogador)] = onde;
        return this;
    }

    /// <summary>Os tiros são os do autor que acertaram a vítima no round, e quantos deles na cabeça.</summary>
    public RoundFabricado Kill(
        double segundo,
        string? autor,
        string vitima,
        string? assistencia = null,
        string? arma = null,
        (int NaCabeca, int Acertados) tiros = default)
    {
        var morto = new JogadorId(vitima);
        var local = _vivos.GetValueOrDefault(morto);
        _vivos.Remove(morto);
        _kills.Add(new Kill
        {
            Instante = TimeSpan.FromSeconds(segundo),
            Autor = autor is null ? null : new JogadorId(autor),
            Vitima = morto,
            Arma = arma,
            TirosNaCabeca = tiros.NaCabeca,
            TirosAcertados = tiros.Acertados,
            Assistentes = assistencia is null ? [] : [new JogadorId(assistencia)],
            LocalDaVitima = local,
            Posicoes = new Dictionary<JogadorId, Posicao>(_vivos),
        });
        return this;
    }

    public RoundFabricado Suicidio(double segundo, string jogador) => Kill(segundo, jogador, jogador);

    public RoundFabricado Revive(string jogador) => Longe(jogador, 0);

    public RoundFabricado Plant(double segundo)
    {
        _plant = segundo;
        return this;
    }

    public RoundFabricado Defuse(double segundo)
    {
        _defuse = segundo;
        return this;
    }

    public RoundFabricado Dano(string jogador, int dano) => Mudar(jogador, a => a with { Dano = dano });

    public RoundFabricado Tiros(string jogador, int naCabeca, int acertados) =>
        Mudar(jogador, a => a with { TirosNaCabeca = naCabeca, TirosAcertados = acertados });

    public RoundFabricado Score(string jogador, int score) => Mudar(jogador, a => a with { Score = score });

    public RoundFabricado Arma(string jogador, string? arma) => Mudar(jogador, a => a with { Arma = arma });

    public RoundFabricado Compra(string jogador, int? valor) => Mudar(jogador, a => a with { ValorDaCompra = valor });

    public RoundFabricado CompraDoTime(Time time, int valor)
    {
        foreach (var jogador in jogadores.Where(j => (j[0] == 'b') == (time == Time.Blue)))
            Compra(jogador, valor);

        return this;
    }

    public RoundFabricado Afk(string jogador) => Mudar(jogador, a => a with { Afk = true });

    public Round Montar() => new()
    {
        Numero = numero,
        Vencedor = vencedor,
        Atacante = AtacanteDoRound(numero),
        PlantEm = _plant is { } plant ? TimeSpan.FromSeconds(plant) : null,
        DefuseEm = _defuse is { } defuse ? TimeSpan.FromSeconds(defuse) : null,
        Atuacoes = [.. _atuacoes.Values],
        Kills = _kills,
    };

    /// <summary>Doze rounds de cada lado e, na prorrogação, um de cada vez.</summary>
    private static Time AtacanteDoRound(int numero) => numero switch
    {
        < 12 => Time.Red,
        < 24 => Time.Blue,
        _ => numero % 2 == 0 ? Time.Red : Time.Blue,
    };

    private RoundFabricado Mudar(string jogador, Func<Atuacao, Atuacao> mudanca)
    {
        _atuacoes[jogador] = mudanca(_atuacoes[jogador]);
        return this;
    }
}
