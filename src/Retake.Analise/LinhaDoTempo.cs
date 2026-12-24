namespace Retake.Analise;

/// <summary>Uma morte no round, por qualquer causa, e o que ela mudou no estado.</summary>
internal sealed record Baixa(Kill Kill, Time TimeDaVitima, Time? TimeDoAutor, Estado Antes, Estado Depois)
{
    /// <summary>
    /// Verdadeiro quando a morte veio depois do defuse, da explosão, do fim do tempo ou da eliminação de um time. Ela
    /// vale para o K/D, mas não muda mais a chance de vencer o round.
    /// </summary>
    public required bool RoundJaDecidido { get; init; }

    public TimeSpan Instante => Kill.Instante;

    /// <summary>Falso em suicídio, queda, explosão da spike e kill de time.</summary>
    public bool PorInimigo => TimeDoAutor is { } autor && autor != TimeDaVitima;
}

/// <summary>Reconta um round em ordem: quem morreu, quando a spike foi plantada e por que estados o round passou.</summary>
internal sealed class LinhaDoTempo
{
    private static readonly TimeSpan JanelaDoTrade = TimeSpan.FromSeconds(5);

    private readonly IReadOnlyDictionary<JogadorId, Time> _times;
    private readonly Kill[] _kills;
    private readonly List<Baixa> _baixas = [];
    private readonly List<Estado> _estados = [Estado.Inicial];

    public LinhaDoTempo(Round round, IReadOnlyDictionary<JogadorId, Time> times)
    {
        _times = times;
        _kills = [.. round.Kills.OrderBy(k => k.Instante)];
        Round = round;
        PlantEm = round.PlantEm <= Round.TempoDoRound ? round.PlantEm : null;
        var decididoEm = round.DefuseEm ?? PlantEm + Round.TempoDaSpike ?? Round.TempoDoRound;

        var estado = Estado.Inicial;
        var mortos = new HashSet<JogadorId>();
        foreach (var kill in _kills)
        {
            if (!estado.SpikePlantada && kill.Instante > PlantEm)
                estado = Plantar(estado);

            // Quem revive pode morrer de novo. A API não diz quando ele voltou, então só a primeira morte muda o estado.
            if (!times.TryGetValue(kill.Vitima, out var timeDaVitima) || !mortos.Add(kill.Vitima))
                continue;

            var antes = estado;
            estado = antes.SemUm(round.LadoDe(timeDaVitima));
            var jaDecidido = kill.Instante > decididoEm || antes.Decidido;
            if (!jaDecidido)
                _estados.Add(estado);

            _baixas.Add(new Baixa(kill, timeDaVitima, TimeDoAutor(kill), antes, estado) { RoundJaDecidido = jaDecidido });
        }

        if (PlantEm is not null && !estado.SpikePlantada)
            Plantar(estado);

        AberturaDoRound = _baixas.Find(b => b.PorInimigo);
    }

    public Round Round { get; }

    /// <summary>Nulo também quando o plant só terminou depois do fim do tempo, e por isso não valeu.</summary>
    public TimeSpan? PlantEm { get; }

    public IReadOnlyList<Baixa> Baixas => _baixas;

    /// <summary>Os estados por que o round passou enquanto ainda estava em disputa.</summary>
    public IReadOnlyList<Estado> Estados => _estados;

    /// <summary>A primeira kill de um time no outro: o FB de quem matou e o FD de quem morreu.</summary>
    public Baixa? AberturaDoRound { get; }

    /// <summary>
    /// A kill que fez o trade desta morte: quem matou morreu em até 5 s para o time da vítima. Vale também se ele já
    /// tinha morrido e revivido antes.
    /// </summary>
    public Kill? TradeDe(Baixa morte) => !morte.PorInimigo
        ? null
        : Array.Find(_kills, k => k.Vitima == morte.Kill.Autor
            && TimeDoAutor(k) == morte.TimeDaVitima
            && k.Instante >= morte.Instante
            && k.Instante - morte.Instante <= JanelaDoTrade);

    private Time? TimeDoAutor(Kill kill) =>
        kill.Autor is { } autor && _times.TryGetValue(autor, out var time) ? time : null;

    private Estado Plantar(Estado estado)
    {
        estado = estado with { SpikePlantada = true };
        _estados.Add(estado);
        return estado;
    }
}
