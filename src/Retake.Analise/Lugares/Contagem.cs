namespace Retake.Analise.Lugares;

/// <summary>O que se mede em um lugar do mapa.</summary>
internal enum Medida
{
    /// <summary>De cada kill do round com o jogador ali, quantas foram a morte dele. Ir muito a um lugar não conta contra.</summary>
    Morte,

    /// <summary>Das mortes ali com aliado vivo, quantas ficaram sem trade.</summary>
    SemTrade,

    /// <summary>De cada primeira kill do round com o jogador ali, quantas foram a FD dele.</summary>
    FirstDeath,
}

/// <summary>Um lugar em um lado de um mapa.</summary>
/// <param name="Mapa">O nome do mapa.</param>
/// <param name="Lado">O do jogador no round.</param>
/// <param name="Nome">O do <see cref="Callout"/>.</param>
internal sealed record Lugar(string Mapa, Lado Lado, string Nome);

/// <summary>Uma morte do jogador e onde ele estava.</summary>
internal readonly record struct MorteNoLugar(string Lugar, Posicao Onde, bool FirstDeath, bool SemTrade);

/// <summary>
/// O que aconteceu com cada jogador em cada lugar, partida a partida. Cada kill é uma foto do round: diz onde estava cada vivo
/// e quem morreu.
/// </summary>
internal sealed class Contagem
{
    public static readonly Medida[] Medidas = Enum.GetValues<Medida>();

    private static readonly Lado[] Lados = Enum.GetValues<Lado>();

    private readonly IReadOnlyList<PartidaDoHistorico> _partidas;

    /// <summary>Por partida e jogador: lado, lugar e medida, nessa ordem.</summary>
    private readonly Razao[][][] _contas;

    /// <summary>Onde começam os lugares do mapa de cada partida.</summary>
    private readonly int[] _comecos;

    public Contagem(IReadOnlyList<PartidaDoHistorico> partidas)
    {
        _partidas = partidas;
        _contas = [.. partidas.Select(Contar)];

        var mapas = partidas.Select(p => p.Mapa).Distinct().Order(StringComparer.Ordinal).ToArray();
        Lugares = [.. mapas.SelectMany(m => Lados.SelectMany(lado => Callouts.De(m).Select(c => new Lugar(m, lado, c.Nome))))];
        _comecos = [.. partidas.Select(p => Lugares.TakeWhile(l => l.Mapa != p.Mapa).Count() * Medidas.Length)];
    }

    /// <summary>Os dos mapas jogados, com os de cada mapa em seguida. Vazio quando nenhum mapa é conhecido.</summary>
    public IReadOnlyList<Lugar> Lugares { get; }

    /// <summary>Quantas contas há: uma por lugar e medida.</summary>
    public int Quantas => Lugares.Count * Medidas.Length;

    public static int Indice(int lugar, Medida medida) => (lugar * Medidas.Length) + (int)medida;

    /// <summary>As contas de um jogador em uma partida. A primeira é a de número <paramref name="comeco"/> entre todas.</summary>
    public ReadOnlySpan<Razao> De(int partida, int jogador, out int comeco)
    {
        comeco = _comecos[partida];
        return _contas[partida][jogador];
    }

    /// <summary>Uma conta só, em uma partida. Sem amostra quando ela é de outro mapa.</summary>
    public Razao De(int partida, int jogador, int indice)
    {
        var contas = De(partida, jogador, out var comeco);
        return indice >= comeco && indice < comeco + contas.Length ? contas[indice - comeco] : Razao.SemAmostra;
    }

    /// <summary>As mortes do jogador analisado por inimigo em um lado de um mapa, uma a uma.</summary>
    public IEnumerable<MorteNoLugar> MortesEm(string mapa, Lado lado)
    {
        var callouts = Callouts.De(mapa);
        foreach (var partida in _partidas.Where(p => p.Mapa == mapa))
        {
            var eu = partida.Dados.Jogadores[partida.Lugar];
            foreach (var round in partida.Dados.Rounds.Where(r => r.LadoDe(eu.Time) == lado))
            {
                var linha = new LinhaDoTempo(round, partida.Times);
                if (linha.Baixas.FirstOrDefault(b => b.Kill.Vitima == eu.Id) is not { PorInimigo: true, Kill.LocalDaVitima: { } onde } morte
                    || EstavaAfk(round, eu.Id)
                    || Callouts.MaisPerto(callouts, onde) is not { } lugar)
                {
                    continue;
                }

                yield return new MorteNoLugar(
                    callouts[lugar].Nome,
                    onde,
                    FirstDeath: morte == linha.AberturaDoRound,
                    SemTrade: TinhaAliadoVivo(round, morte) && linha.TradeDe(morte) is null);
            }
        }
    }

    private static bool EstavaAfk(Round round, JogadorId jogador) => round.Atuacoes.Any(a => a.Afk && a.Jogador == jogador);

    private static bool TinhaAliadoVivo(Round round, Baixa baixa) => baixa.Depois.Vivos(round.LadoDe(baixa.TimeDaVitima)) > 0;

    private static Razao[][] Contar(PartidaDoHistorico partida)
    {
        var callouts = Callouts.De(partida.Mapa);
        var jogadores = partida.Dados.Jogadores;
        var contas = jogadores.Select(_ => new Razao[Lados.Length * callouts.Count * Medidas.Length]).ToArray();
        if (callouts.Count == 0)
            return contas;

        var lugares = jogadores.Index().ToDictionary(j => j.Item.Id, j => j.Index);
        foreach (var round in partida.Dados.Rounds)
        {
            var linha = new LinhaDoTempo(round, partida.Times);
            var afk = round.Atuacoes.Where(a => a.Afk).Select(a => a.Jogador).ToHashSet();
            foreach (var baixa in linha.Baixas)
            {
                foreach (var (vivo, onde) in baixa.Kill.Posicoes)
                {
                    if (vivo != baixa.Kill.Vitima)
                        Contar(vivo, onde, morreu: false);
                }

                if (baixa.Kill.LocalDaVitima is { } local)
                    Contar(baixa.Kill.Vitima, local, morreu: baixa.PorInimigo);

                void Contar(JogadorId quem, Posicao onde, bool morreu)
                {
                    if (afk.Contains(quem)
                        || !lugares.TryGetValue(quem, out var jogador)
                        || Callouts.MaisPerto(callouts, onde) is not { } perto)
                    {
                        return;
                    }

                    var lado = Array.IndexOf(Lados, round.LadoDe(jogadores[jogador].Time));
                    var lugar = (lado * callouts.Count) + perto;
                    contas[jogador][Indice(lugar, Medida.Morte)] += Razao.Uma(morreu);
                    if (baixa == linha.AberturaDoRound)
                        contas[jogador][Indice(lugar, Medida.FirstDeath)] += Razao.Uma(morreu);

                    if (morreu && TinhaAliadoVivo(round, baixa))
                        contas[jogador][Indice(lugar, Medida.SemTrade)] += Razao.Uma(linha.TradeDe(baixa) is null);
                }
            }
        }

        return contas;
    }
}
