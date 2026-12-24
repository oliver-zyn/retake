namespace Retake.Analise;

public enum Dimensao
{
    Geral,
    Lado,
    MapaELado,
    Agente,
    Sessao,
    Placar,
    Pistol,
}

/// <summary>Uma parte do jogo: só o ataque, só a Haven na defesa, só a primeira partida da sessão.</summary>
public sealed record Recorte(Dimensao Dimensao, string Nome)
{
    private const int PlacarFolgado = 3;
    private const int UltimaPosicaoSeparada = 4;

    public static readonly Recorte Geral = new(Dimensao.Geral, "geral");
    public static readonly Recorte Ataque = new(Dimensao.Lado, "ataque");
    public static readonly Recorte Defesa = new(Dimensao.Lado, "defesa");
    public static readonly Recorte Pistol = new(Dimensao.Pistol, "pistol");
    public static readonly Recorte GanhandoPorTres = new(Dimensao.Placar, "ganhando por 3 ou mais");
    public static readonly Recorte PerdendoPorTres = new(Dimensao.Placar, "perdendo por 3 ou mais");
    public static readonly Recorte PlacarPerto = new(Dimensao.Placar, "placar perto");

    /// <summary>
    /// Agente e sessão descrevem o jogador analisado. Dos outros nove, só se sabe que estavam na mesma partida.
    /// </summary>
    internal bool DescreveSoOJogador => Dimensao is Dimensao.Agente or Dimensao.Sessao;

    internal bool DivideAPartida =>
        Dimensao is Dimensao.Lado or Dimensao.MapaELado or Dimensao.Placar or Dimensao.Pistol;

    public static Recorte NoMapa(string mapa, Lado lado) => new(Dimensao.MapaELado, $"{mapa}, {NomeDo(lado)}");

    public static Recorte ComAgente(string agente) => new(Dimensao.Agente, agente);

    /// <summary>Da quarta partida em diante, todas contam juntas.</summary>
    public static Recorte NaSessao(int posicao) => new(
        Dimensao.Sessao,
        posicao < UltimaPosicaoSeparada ? $"{posicao}ª da sessão" : $"{UltimaPosicaoSeparada}ª da sessão em diante");

    /// <summary>Os recortes de que uma participação faz parte. Lado e placar são sempre os do dono dela.</summary>
    internal static IEnumerable<Recorte> De(Participacao p)
    {
        yield return Geral;
        yield return p.Lado == Lado.Ataque ? Ataque : Defesa;
        yield return NoMapa(p.Partida.Mapa, p.Lado);
        yield return p.VantagemNoPlacar switch
        {
            >= PlacarFolgado => GanhandoPorTres,
            <= -PlacarFolgado => PerdendoPorTres,
            _ => PlacarPerto,
        };
        yield return NaSessao(p.Partida.PosicaoNaSessao);

        if (p.Partida.Agente is { } agente)
            yield return ComAgente(agente);

        if (p.Pistol)
            yield return Pistol;
    }

    private static string NomeDo(Lado lado) => lado == Lado.Ataque ? "ataque" : "defesa";
}
