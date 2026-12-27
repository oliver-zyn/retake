namespace Retake.Analise;

/// <param name="Venceu">Se quem matou foi ele.</param>
/// <param name="Distancia">Entre os dois, em metros.</param>
/// <param name="Arma">A dele.</param>
/// <param name="DoOutro">A do inimigo.</param>
internal readonly record struct DueloDeRifle(bool Venceu, double Distancia, string Arma, string DoOutro);

/// <summary>
/// Um jogador em um round, com o que as métricas precisam saber dele. Quem estava AFK no round não tem participação.
/// </summary>
internal sealed class Participacao
{
    private readonly LinhaDoTempo _round;
    private readonly TabelaDeChances _chances;

    public Participacao(
        PartidaDoHistorico partida,
        Jogador jogador,
        Atuacao atuacao,
        LinhaDoTempo round,
        TabelaDeChances chances,
        int vantagemNoPlacar)
    {
        _round = round;
        _chances = chances;
        Partida = partida;
        Jogador = jogador;
        Atuacao = atuacao;
        VantagemNoPlacar = vantagemNoPlacar;
        Lado = round.Round.LadoDe(jogador.Time);
        Morte = round.Baixas.FirstOrDefault(b => b.Kill.Vitima == jogador.Id);
        Kills = [.. round.Baixas.Where(b => b.PorInimigo && b.Kill.Autor == jogador.Id)];

        // Várias métricas perguntam o mesmo, e são dezenas de milhares de participações
        RecebeuTrade = Morte is { } morte && round.TradeDe(morte) is not null;
        DistanciaDoAliadoAoMorrer = MedirDistanciaDoAliado();
        Duelos = [.. ListarDuelos()];
        DuelosDeRifle = [.. ListarDuelosDeRifle()];
        SaldoDasKills = Kills.Sum(Mudanca);
        Saldo = SaldoDasKills + (Morte is null ? 0 : Mudanca(Morte));
        CompraMediaDosAliados = CompraMedia(a => a.Jogador != Jogador.Id && Partida.TimeDe(a.Jogador) == Jogador.Time);
    }

    public PartidaDoHistorico Partida { get; }

    public Jogador Jogador { get; }

    public Atuacao Atuacao { get; }

    public Lado Lado { get; }

    /// <summary>Rounds de vantagem do time dele antes de este round começar. Negativo quando está perdendo.</summary>
    public int VantagemNoPlacar { get; }

    public Baixa? Morte { get; }

    public IReadOnlyList<Baixa> Kills { get; }

    public bool Pistol => _round.Round.Pistol;

    public bool Venceu => _round.Round.Vencedor == Jogador.Time;

    /// <summary>As kills dele com a arma, em inimigos. A de quem reviveu e morreu de novo conta outra vez.</summary>
    public IEnumerable<Kill> KillsCom(string arma) => _round.Round.Kills.Where(k =>
        k.Autor == Jogador.Id && k.Arma == arma && Partida.TimeDe(k.Vitima) is { } time && time != Jogador.Time);

    /// <summary>Verdadeiro também para quem não matou. A kill sem arma conhecida não conta contra.</summary>
    public bool SoMatouCom(string arma) => SoMatouCom(Jogador.Id, arma);

    private bool SoMatouCom(JogadorId jogador, string arma) =>
        _round.Round.Kills.All(k => k.Autor != jogador || k.Arma is null || k.Arma == arma);

    /// <summary>
    /// Os duelos que acabaram em kill com a arma ou em morte com ela na mão, contra arma forte. A API só diz a arma da compra:
    /// quem matou com outra trocou no meio do round, e não dá para saber com qual estava.
    /// </summary>
    public Razao DuelosContraArmaForte(string arma)
    {
        if (Atuacao.Arma != arma || !SoMatouCom(arma))
            return Razao.SemAmostra;

        var ganhos = KillsCom(arma).Count(k =>
            _round.Round.Atuacoes.FirstOrDefault(a => a.Jogador == k.Vitima)?.Arma is { } dela && Armas.Fortes.Contains(dela));
        var perdidos = _round.Round.Kills.Count(k =>
            k.Vitima == Jogador.Id
            && k.Arma is { } dele && Armas.Fortes.Contains(dele)
            && k.Autor is { } autor && Partida.TimeDe(autor) is { } time && time != Jogador.Time);
        return new Razao(ganhos, ganhos + perdidos);
    }

    public bool FezFirstBlood => _round.AberturaDoRound is { } abertura && abertura.Kill.Autor == Jogador.Id;

    public bool SofreuFirstDeath => _round.AberturaDoRound is { } abertura && abertura.Kill.Vitima == Jogador.Id;

    public bool DeuAssistencia => _round.Baixas.Any(b => b.Kill.Assistentes.Contains(Jogador.Id));

    public bool RecebeuTrade { get; }

    /// <summary>As mortes de aliados, por inimigo, com este jogador vivo a até <paramref name="metros"/>.</summary>
    public IEnumerable<Baixa> MortesDeAliadosAte(double metros) => _round.Baixas.Where(b =>
        b.PorInimigo
        && b.TimeDaVitima == Jogador.Time
        && b.Kill.Vitima != Jogador.Id
        && b.Kill.LocalDaVitima is { } local
        && b.Kill.Posicoes.TryGetValue(Jogador.Id, out var posicao)
        && posicao.DistanciaAte(local) <= metros);

    public bool FezTradeDe(Baixa morte) => _round.TradeDe(morte)?.Autor == Jogador.Id;

    /// <summary>Distância do aliado vivo mais perto quando um inimigo matou este jogador.</summary>
    public double? DistanciaDoAliadoAoMorrer { get; }

    /// <summary>Os duelos que terminaram em kill, dele ou do inimigo, com a distância entre os dois.</summary>
    public IReadOnlyList<(bool Venceu, double Distancia)> Duelos { get; }

    /// <summary>
    /// Os duelos em que os dois compraram Vandal ou Phantom e a kill foi com uma delas. Quem matou com outra arma no round
    /// trocou no meio dele, e não dá para saber com qual estava. Como a regra é a mesma para quem ganha e para quem perde, os
    /// dez juntos ganham sempre metade.
    /// </summary>
    public IReadOnlyList<DueloDeRifle> DuelosDeRifle { get; }

    private double? MedirDistanciaDoAliado()
    {
        if (Morte is not { PorInimigo: true, Kill: { LocalDaVitima: { } local } kill })
            return null;

        return kill.Posicoes
            .Where(p => p.Key != Jogador.Id && Partida.TimeDe(p.Key) == Jogador.Time)
            .Min(p => (double?)p.Value.DistanciaAte(local));
    }

    private IEnumerable<(bool Venceu, double Distancia)> ListarDuelos()
    {
        var baixas = Morte is { PorInimigo: true } morte ? Kills.Append(morte) : Kills;
        foreach (var baixa in baixas)
        {
            if (baixa.Kill is { LocalDaVitima: { } local, Autor: { } autor } kill
                && kill.Posicoes.TryGetValue(autor, out var posicao))
            {
                yield return (autor == Jogador.Id, posicao.DistanciaAte(local));
            }
        }
    }

    private IEnumerable<DueloDeRifle> ListarDuelosDeRifle()
    {
        if (RifleDe(Jogador.Id) is not { } dele)
            yield break;

        var baixas = Morte is { PorInimigo: true } morte ? Kills.Append(morte) : Kills;
        foreach (var baixa in baixas)
        {
            if (baixa.Kill is { Arma: Armas.Vandal or Armas.Phantom, LocalDaVitima: { } local, Autor: { } autor } kill
                && kill.Posicoes.TryGetValue(autor, out var posicao)
                && RifleDe(autor == Jogador.Id ? kill.Vitima : autor) is { } doOutro)
            {
                yield return new DueloDeRifle(autor == Jogador.Id, posicao.DistanciaAte(local), dele, doOutro);
            }
        }
    }

    /// <returns>Nulo para quem não comprou um rifle ou matou com outra arma no round.</returns>
    private string? RifleDe(JogadorId jogador)
    {
        var arma = _round.Round.Atuacoes.FirstOrDefault(a => a.Jogador == jogador)?.Arma;
        return arma is not null && Armas.Rifles.Contains(arma) && SoMatouCom(jogador, arma) ? arma : null;
    }

    /// <summary>Quanto as kills e a morte dele mudaram a chance de o time vencer o round.</summary>
    public double Saldo { get; }

    public double SaldoDasKills { get; }

    /// <summary>O mesmo que <see cref="Saldo"/>, só com a spike plantada. Nulo se ele não chegou vivo até lá.</summary>
    public double? SaldoDepoisDoPlant()
    {
        if (_round.PlantEm is not { } plant || Morte?.Instante <= plant)
            return null;

        return Kills.Where(k => k.Instante > plant).Sum(Mudanca) + (Morte is null ? 0 : Mudanca(Morte));
    }

    /// <summary>
    /// Em clutch (sozinho contra um ou mais), 1 pela vitória ou 0 pela derrota, menos a chance que havia quando ele
    /// ficou sozinho. Assim, ganhar um 1v3 vale mais que ganhar um 1v1.
    /// </summary>
    public double? ClutchContraOEsperado()
    {
        var ficouSozinho = _round.Baixas.FirstOrDefault(b =>
            !b.RoundJaDecidido && b.TimeDaVitima == Jogador.Time && b.Depois.Vivos(Lado) == 1);

        if (ficouSozinho is null || Morte?.Instante <= ficouSozinho.Instante)
            return null;

        return (Venceu ? 1 : 0) - _chances.Chance(Lado, ficouSozinho.Depois);
    }

    /// <summary>Sem a dele: uma compra muito fraca puxaria a média do time para baixo e esconderia a si mesma.</summary>
    public double? CompraMediaDosAliados { get; }

    public double? CompraMediaDosInimigos() => CompraMedia(a =>
        Partida.TimeDe(a.Jogador) is { } time && time != Jogador.Time);

    private double? CompraMedia(Func<Atuacao, bool> deQuem) =>
        _round.Round.Atuacoes.Where(deQuem).Average(a => a.ValorDaCompra);

    private double Mudanca(Baixa baixa) => baixa.RoundJaDecidido
        ? 0
        : _chances.Chance(Lado, baixa.Depois) - _chances.Chance(Lado, baixa.Antes);
}
