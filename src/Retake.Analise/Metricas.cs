namespace Retake.Analise;

/// <summary>Tudo o que se mede. Cada métrica diz, em uma participação, quanto somar e com que amostra.</summary>
public static class Metricas
{
    private const double MetrosParaTradar = 20;
    private const double MetrosDeMorteIsolada = 25;
    private const double MetrosDeDueloMedio = 10;
    private const double MetrosDeDueloLongo = 25;

    private const int CompraDeEco = 2000;
    private const int CompraFracaDemais = 2500;
    private const int CompraDeFullBuy = 3500;

    public static readonly Metrica FirstBlood = new("FB", Unidade.Fracao, p => Razao.Uma(p.FezFirstBlood));

    public static readonly Metrica FirstDeath = new("FD", Unidade.Fracao, p => Razao.Uma(p.SofreuFirstDeath));

    /// <summary>FB menos FD: abrir mais rounds não é defeito de quem também ganha mais aberturas.</summary>
    public static readonly Metrica SaldoDeAbertura = new("FB menos FD", Unidade.PorRound, p =>
        Razao.Uma((p.FezFirstBlood ? 1.0 : 0) - (p.SofreuFirstDeath ? 1 : 0)));

    public static readonly Metrica DueloDeAbertura = new("Duelo de abertura vencido", Unidade.Fracao, p =>
        p.FezFirstBlood || p.SofreuFirstDeath ? Razao.Uma(p.FezFirstBlood) : Razao.SemAmostra);

    /// <summary>
    /// Matar de novo quem reviveu não conta, para combinar com o saldo; por isso dá um pouco menos que o placar do jogo.
    /// </summary>
    public static readonly Metrica Kills = new("Kills", Unidade.PorRound, p => Razao.Uma(p.Kills.Count));

    public static readonly Metrica Mortes = new("Mortes", Unidade.PorRound, p => Razao.Uma(p.Morte is not null));

    public static readonly Metrica Adr = new("ADR", Unidade.Dano, p => Razao.Uma(p.Atuacao.Dano));

    public static readonly Metrica Acs = new("ACS", Unidade.Score, p => Razao.Uma(p.Atuacao.Score));

    public static readonly Metrica KillsPorMorte = new("K/D", Unidade.Proporcao, p =>
        new Razao(p.Kills.Count, p.Morte is null ? 0 : 1));

    /// <summary>Rounds com kill, assistência, sobrevivência ou trade recebido.</summary>
    public static readonly Metrica Kast = new("KAST", Unidade.Fracao, p =>
        Razao.Uma(p.Kills.Count > 0 || p.DeuAssistencia || p.Morte is null || p.RecebeuTrade));

    public static readonly Metrica Headshots = new("HS%", Unidade.Fracao, p =>
        new Razao(p.Atuacao.TirosNaCabeca, p.Atuacao.TirosAcertados));

    /// <summary>As armas de mirar na cabeça. Nas outras, acertar o corpo é o normal e o HS% não diz nada.</summary>
    public static IReadOnlyDictionary<string, Metrica> HeadshotsPorArma { get; } =
        new[] { "Vandal", "Phantom", "Guardian", "Sheriff" }.ToDictionary(arma => arma, HeadshotsCom);

    /// <summary>Das mortes com algum aliado vivo para fazer o trade, quantas tiveram.</summary>
    public static readonly Metrica TradeRecebido = new("Trade recebido", Unidade.Fracao, p =>
        p.Morte is { PorInimigo: true } morte && morte.Depois.Vivos(p.Lado) > 0
            ? Razao.Uma(p.RecebeuTrade)
            : Razao.SemAmostra);

    /// <summary>Das mortes de aliados que aconteceram por perto, em quantas ele fez o trade.</summary>
    public static readonly Metrica TradeFeito = new("Trade feito (aliado a até 20 m)", Unidade.Fracao, p =>
        Razao.De(p.MortesDeAliadosAte(MetrosParaTradar), p.FezTradeDe));

    public static readonly Metrica MorteIsolada = new("Morte isolada (aliado a 25 m ou mais)", Unidade.Fracao, p =>
        p.DistanciaDoAliadoAoMorrer is { } distancia
            ? Razao.Uma(distancia >= MetrosDeMorteIsolada)
            : Razao.SemAmostra);

    public static readonly Metrica DistanciaDoAliado = new("Distância do aliado ao morrer", Unidade.Metros, p =>
        Razao.Uma(p.DistanciaDoAliadoAoMorrer));

    public static readonly Metrica DueloPerto = DueloEntre("Duelo vencido perto (até 10 m)", 0, MetrosDeDueloMedio);

    public static readonly Metrica DueloMedio =
        DueloEntre("Duelo vencido médio (10 a 25 m)", MetrosDeDueloMedio, MetrosDeDueloLongo);

    public static readonly Metrica DueloLonge =
        DueloEntre("Duelo vencido longe (25 m ou mais)", MetrosDeDueloLongo, double.PositiveInfinity);

    public static readonly Metrica Saldo = new("Saldo", Unidade.ChanceDeRound, p => Razao.Uma(p.Saldo));

    public static readonly Metrica SaldoNoPosPlant = new("Saldo no pós-plant (ataque)", Unidade.ChanceDeRound, p =>
        p.Lado == Lado.Ataque ? Razao.Uma(p.SaldoDepoisDoPlant()) : Razao.SemAmostra);

    public static readonly Metrica SaldoNoRetake = new("Saldo no retake (defesa)", Unidade.ChanceDeRound, p =>
        p.Lado == Lado.Defesa ? Razao.Uma(p.SaldoDepoisDoPlant()) : Razao.SemAmostra);

    public static readonly Metrica Clutch = new("Clutch contra o esperado", Unidade.ChanceDeRound, p =>
        Razao.Uma(p.ClutchContraOEsperado()));

    public static readonly Metrica CompraFraca = new("Compra fraca com o time em full buy", Unidade.Fracao, p =>
        p.Atuacao.ValorDaCompra is { } compra && p.CompraMediaDosAliados >= CompraDeFullBuy
            ? Razao.Uma(compra < CompraFracaDemais)
            : Razao.SemAmostra);

    /// <summary>Inclui o pistol, em que a compra de todos é baixa.</summary>
    public static readonly Metrica KillsEmEco = new("Kills em eco", Unidade.PorRound, p =>
        p.Atuacao.ValorDaCompra < CompraDeEco ? Razao.Uma(p.Kills.Count) : Razao.SemAmostra);

    /// <summary>Full buy dele contra full buy do adversário.</summary>
    public static readonly Metrica KillsEmFullBuy = new("Kills em full buy", Unidade.PorRound, p =>
        p.Atuacao.ValorDaCompra >= CompraDeFullBuy && p.CompraMediaDosInimigos() >= CompraDeFullBuy
            ? Razao.Uma(p.Kills.Count)
            : Razao.SemAmostra);

    /// <summary>Sem a ultimate. O total da partida é repartido por igual entre os rounds que ele jogou.</summary>
    public static readonly Metrica Habilidades = new("Habilidades", Unidade.PorRound, p =>
        Razao.Uma((double?)p.Jogador.HabilidadesUsadas / p.Partida.RoundsJogadosPor(p.Jogador.Id)))
    {
        SoDaPartidaInteira = true,
    };

    /// <summary>Quanto uma kill mexe na chance de vencer o round, em média.</summary>
    internal static readonly Metrica ValorDaKill = SoNoGeral("Valor da kill", p =>
        new Razao(p.SaldoDasKills, p.Kills.Count));

    internal static readonly Metrica TradeComAliadoPerto = SoNoGeral("Trade recebido com aliado perto", p =>
        p.DistanciaDoAliadoAoMorrer < MetrosDeMorteIsolada ? Razao.Uma(p.RecebeuTrade) : Razao.SemAmostra);

    internal static readonly Metrica TradeEmMorteIsolada = SoNoGeral("Trade recebido em morte isolada", p =>
        p.DistanciaDoAliadoAoMorrer >= MetrosDeMorteIsolada ? Razao.Uma(p.RecebeuTrade) : Razao.SemAmostra);

    internal static readonly Metrica SaldoNaCompraFraca = SoNoGeral("Saldo em compra fraca", p =>
        CompraFraca.Medir(p) is { Amostra: 1, Soma: 1 } ? Razao.Uma(p.Saldo) : Razao.SemAmostra);

    internal static readonly Metrica SaldoNaCompraCerta = SoNoGeral("Saldo sem compra fraca", p =>
        CompraFraca.Medir(p) is { Amostra: 1, Soma: 0 } ? Razao.Uma(p.Saldo) : Razao.SemAmostra);

    /// <summary>As quatro armas juntas. Só serve para saber quanto vale um ponto de HS%, nunca para comparar pessoas.</summary>
    internal static readonly Metrica HeadshotsDasQuatro = SoNoGeral("HS% das quatro armas", p =>
        HeadshotsPorArma.Values.Aggregate(Razao.SemAmostra, (soma, m) => soma + m.Medir(p)));

    /// <summary>
    /// Todos os tiros dos rounds em que ele entrou com uma das quatro e não matou com outra. O preço da mira sai daqui: olhar
    /// só para quem morreu esconde os duelos perdidos, que é onde a mira ruim custa.
    /// </summary>
    internal static readonly Metrica TodosOsTirosDasQuatro = SoNoGeral("Tiros na cabeça com as quatro armas", p =>
        p.Atuacao.Arma is { } arma && HeadshotsPorArma.ContainsKey(arma) && p.SoMatouCom(arma)
            ? new Razao(p.Atuacao.TirosNaCabeca, p.Atuacao.TirosAcertados)
            : Razao.SemAmostra);

    internal static readonly Metrica SaldoComAsQuatro = SoNoGeral("Saldo com as quatro armas", p =>
        p.Atuacao.Arma is { } arma && HeadshotsPorArma.ContainsKey(arma) ? Razao.Uma(p.Saldo) : Razao.SemAmostra);

    /// <summary>Em que parte dos rounds o jogador entrou com cada arma.</summary>
    internal static readonly IReadOnlyDictionary<string, Metrica> RoundsComArma = HeadshotsPorArma.Keys.ToDictionary(
        arma => arma,
        arma => SoNoGeral($"Rounds com {arma}", p => Razao.Uma(p.Atuacao.Arma == arma)));

    internal static readonly IReadOnlyDictionary<string, Metrica> KillsComArma = HeadshotsPorArma.Keys.ToDictionary(
        arma => arma,
        arma => SoNoGeral($"Kills com {arma}", p => Razao.Uma(p.KillsCom(arma).Count())));

    /// <summary>Contra quem está de arma forte. Só entra o round em que ele não matou com outra arma.</summary>
    internal static readonly IReadOnlyDictionary<string, Metrica> DuelosPorArma = Armas.DeDuelo.ToDictionary(
        arma => arma,
        arma => SoNoGeral($"Duelos ganhos com {arma} contra arma forte", p => p.DuelosContraArmaForte(arma)));

    internal static readonly Metrica RiflePerto = RifleEntre("Duelo de rifle ganho perto (até 10 m)", 0, MetrosDeDueloMedio);

    internal static readonly Metrica RifleMedio =
        RifleEntre("Duelo de rifle ganho médio (10 a 25 m)", MetrosDeDueloMedio, MetrosDeDueloLongo, soNoGeral: true);

    internal static readonly Metrica RifleLonge =
        RifleEntre("Duelo de rifle ganho longe (25 m ou mais)", MetrosDeDueloLongo, double.PositiveInfinity);

    /// <summary>Os duelos de perto e de longe em cada par de armas: a dele e a do inimigo.</summary>
    internal static readonly IReadOnlyList<(Metrica Perto, Metrica Longe)> RiflesPorArmas =
    [
        .. from arma in Armas.Rifles
           from doOutro in Armas.Rifles
           select (
               RifleEntre($"{arma} contra {doOutro}, perto", 0, MetrosDeDueloMedio, soNoGeral: true, (arma, doOutro)),
               RifleEntre($"{arma} contra {doOutro}, longe", MetrosDeDueloLongo, double.PositiveInfinity, soNoGeral: true, (arma, doOutro))),
    ];

    internal static IReadOnlyList<Metrica> Auxiliares { get; } =
    [
        ValorDaKill,
        TradeComAliadoPerto,
        TradeEmMorteIsolada,
        SaldoNaCompraFraca,
        SaldoNaCompraCerta,
        HeadshotsDasQuatro,
        TodosOsTirosDasQuatro,
        SaldoComAsQuatro,
        .. RoundsComArma.Values,
        .. KillsComArma.Values,
        .. DuelosPorArma.Values,
        RiflePerto,
        RifleMedio,
        RifleLonge,
        .. RiflesPorArmas.SelectMany(m => new[] { m.Perto, m.Longe }),
    ];

    public static IReadOnlyList<Metrica> Todas { get; } =
    [
        FirstBlood,
        FirstDeath,
        SaldoDeAbertura,
        DueloDeAbertura,
        Kills,
        Mortes,
        KillsPorMorte,
        Adr,
        Acs,
        Kast,
        Headshots,
        .. HeadshotsPorArma.Values,
        TradeRecebido,
        TradeFeito,
        MorteIsolada,
        DistanciaDoAliado,
        DueloPerto,
        DueloMedio,
        DueloLonge,
        Saldo,
        SaldoNoPosPlant,
        SaldoNoRetake,
        Clutch,
        CompraFraca,
        KillsEmEco,
        KillsEmFullBuy,
        Habilidades,
    ];

    /// <summary>
    /// Como o Tracker: a API não diz de que arma saiu cada tiro, só de que arma foi a kill. Contam os tiros que acertaram
    /// quem ele matou com a arma.
    /// </summary>
    private static Metrica HeadshotsCom(string arma) => new($"HS% de {arma}", Unidade.Fracao, p =>
        p.KillsCom(arma).Aggregate(Razao.SemAmostra, (soma, k) => soma + new Razao(k.TirosNaCabeca, k.TirosAcertados)));

    private static Metrica SoNoGeral(string nome, Func<Participacao, Razao> medir) =>
        new(nome, Unidade.Fracao, medir) { SoNoGeral = true };

    private static Metrica DueloEntre(string nome, double de, double ate) => new(nome, Unidade.Fracao, p =>
        Razao.De(p.Duelos.Where(d => d.Distancia >= de && d.Distancia < ate), d => d.Venceu));

    /// <param name="nome">O da métrica.</param>
    /// <param name="de">Em metros, contando este.</param>
    /// <param name="ate">Em metros, sem contar este.</param>
    /// <param name="soNoGeral">Falso para poder comparar dentro do mesmo lado do mesmo mapa.</param>
    /// <param name="armas">A dele e a do inimigo. Nulas para todas.</param>
    private static Metrica RifleEntre(
        string nome, double de, double ate, bool soNoGeral = false, (string Dele, string DoOutro)? armas = null) =>
        new(nome, Unidade.Fracao, p => Razao.De(
            p.DuelosDeRifle.Where(d =>
                d.Distancia >= de && d.Distancia < ate && (armas is not { } a || a == (d.Arma, d.DoOutro))),
            d => d.Venceu))
        {
            SoNoGeral = soNoGeral,
        };
}
