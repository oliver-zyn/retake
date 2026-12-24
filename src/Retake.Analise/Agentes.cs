namespace Retake.Analise;

public enum Funcao
{
    Duelista,
    Controlador,
    Iniciador,
    Sentinela,
}

public static class Agentes
{
    private static readonly Dictionary<string, Funcao> Funcoes = new()
    {
        ["Iso"] = Funcao.Duelista,
        ["Jett"] = Funcao.Duelista,
        ["Neon"] = Funcao.Duelista,
        ["Phoenix"] = Funcao.Duelista,
        ["Raze"] = Funcao.Duelista,
        ["Reyna"] = Funcao.Duelista,
        ["Waylay"] = Funcao.Duelista,
        ["Yoru"] = Funcao.Duelista,
        ["Astra"] = Funcao.Controlador,
        ["Brimstone"] = Funcao.Controlador,
        ["Clove"] = Funcao.Controlador,
        ["Harbor"] = Funcao.Controlador,
        ["Miks"] = Funcao.Controlador,
        ["Omen"] = Funcao.Controlador,
        ["Viper"] = Funcao.Controlador,
        ["Breach"] = Funcao.Iniciador,
        ["Fade"] = Funcao.Iniciador,
        ["Gekko"] = Funcao.Iniciador,
        ["KAY/O"] = Funcao.Iniciador,
        ["Skye"] = Funcao.Iniciador,
        ["Sova"] = Funcao.Iniciador,
        ["Tejo"] = Funcao.Iniciador,
        ["Chamber"] = Funcao.Sentinela,
        ["Cypher"] = Funcao.Sentinela,
        ["Deadlock"] = Funcao.Sentinela,
        ["Killjoy"] = Funcao.Sentinela,
        ["Sage"] = Funcao.Sentinela,
        ["Veto"] = Funcao.Sentinela,
        ["Vyse"] = Funcao.Sentinela,
    };

    /// <summary>Nulo para agente lançado depois desta lista: ele fica fora da comparação por função.</summary>
    public static Funcao? FuncaoDe(string? agente) =>
        agente is not null && Funcoes.TryGetValue(agente, out var funcao) ? funcao : null;
}
