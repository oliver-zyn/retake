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

    public static readonly Metrica DueloDeAbertura = new("Duelo de abertura vencido", Unidade.Fracao, p =>
        p.FezFirstBlood || p.SofreuFirstDeath ? Razao.Uma(p.FezFirstBlood) : Razao.SemAmostra);

    /// <summary>
    /// Matar de novo quem reviveu não conta, para combinar com o saldo; por isso dá um pouco menos que o placar do jogo.
    /// </summary>
    public static readonly Metrica Kills = new("Kills", Unidade.PorRound, p => Razao.Uma(p.Kills.Count));

    public static readonly Metrica Mortes = new("Mortes", Unidade.PorRound, p => Razao.Uma(p.Morte is not null));

    public static readonly Metrica Adr = new("ADR", Unidade.Dano, p => Razao.Uma(p.Atuacao.Dano));

    /// <summary>Rounds com kill, assistência, sobrevivência ou trade recebido.</summary>
    public static readonly Metrica Kast = new("KAST", Unidade.Fracao, p =>
        Razao.Uma(p.Kills.Count > 0 || p.DeuAssistencia || p.Morte is null || p.RecebeuTrade));

    public static readonly Metrica Headshots = new("HS%", Unidade.Fracao, p =>
        new Razao(p.Atuacao.TirosNaCabeca, p.Atuacao.TirosAcertados));

    /// <summary>Das mortes com algum aliado vivo para fazer o trade, quantas tiveram.</summary>
    public static readonly Metrica TradeRecebido = new("Trade recebido", Unidade.Fracao, p =>
        p.Morte is { PorInimigo: true } morte && morte.Depois.Vivos(p.Lado) > 0
            ? Razao.Uma(p.RecebeuTrade)
            : Razao.SemAmostra);

    /// <summary>Das mortes de aliados que aconteceram por perto, em quantas ele fez o trade.</summary>
    public static readonly Metrica TradeFeito = new("Trade feito (aliado a até 20 m)", Unidade.Fracao, p =>
        Razao.De(p.MortesDeAliadosAte(MetrosParaTradar), p.FezTradeDe));

    public static readonly Metrica MorteIsolada = new("Morte isolada (aliado a 25 m ou mais)", Unidade.Fracao, p =>
        p.DistanciaDoAliadoAoMorrer() is { } distancia
            ? Razao.Uma(distancia >= MetrosDeMorteIsolada)
            : Razao.SemAmostra);

    public static readonly Metrica DistanciaDoAliado = new("Distância do aliado ao morrer", Unidade.Metros, p =>
        Razao.Uma(p.DistanciaDoAliadoAoMorrer()));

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
        p.Atuacao.ValorDaCompra is { } compra && p.CompraMedia(doProprioTime: true) >= CompraDeFullBuy
            ? Razao.Uma(compra < CompraFracaDemais)
            : Razao.SemAmostra);

    /// <summary>Inclui o pistol, em que a compra de todos é baixa.</summary>
    public static readonly Metrica KillsEmEco = new("Kills em eco", Unidade.PorRound, p =>
        p.Atuacao.ValorDaCompra < CompraDeEco ? Razao.Uma(p.Kills.Count) : Razao.SemAmostra);

    /// <summary>Full buy dele contra full buy do adversário.</summary>
    public static readonly Metrica KillsEmFullBuy = new("Kills em full buy", Unidade.PorRound, p =>
        p.Atuacao.ValorDaCompra >= CompraDeFullBuy && p.CompraMedia(doProprioTime: false) >= CompraDeFullBuy
            ? Razao.Uma(p.Kills.Count)
            : Razao.SemAmostra);

    /// <summary>Sem a ultimate. O total da partida é repartido por igual entre os rounds que ele jogou.</summary>
    public static readonly Metrica Habilidades = new("Habilidades", Unidade.PorRound, p =>
        Razao.Uma((double?)p.Jogador.HabilidadesUsadas / p.Partida.RoundsJogadosPor(p.Jogador.Id)))
    {
        SoDaPartidaInteira = true,
    };

    public static IReadOnlyList<Metrica> Todas { get; } =
    [
        FirstBlood,
        FirstDeath,
        DueloDeAbertura,
        Kills,
        Mortes,
        Adr,
        Kast,
        Headshots,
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

    private static Metrica DueloEntre(string nome, double de, double ate) => new(nome, Unidade.Fracao, p =>
        Razao.De(p.Duelos().Where(d => d.Distancia >= de && d.Distancia < ate), d => d.Venceu));
}
