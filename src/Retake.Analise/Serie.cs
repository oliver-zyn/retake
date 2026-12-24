namespace Retake.Analise;

/// <summary>
/// Uma métrica em um recorte, somada partida a partida. É daqui que saem o valor, as réguas e a margem de erro de
/// qualquer subconjunto, sem reler as partidas.
/// </summary>
internal sealed class Serie(int partidas)
{
    private readonly Dictionary<string, Razao[]> _porAgente = [];
    private readonly Dictionary<Funcao, Razao[]> _porFuncao = [];

    public Razao[] Jogador { get; } = new Razao[partidas];

    /// <summary>Os outros nove juntos.</summary>
    public Razao[] Outros { get; } = new Razao[partidas];

    public Razao[]? OutrosComAgente(string agente) => _porAgente.GetValueOrDefault(agente);

    public Razao[]? OutrosNaFuncao(Funcao funcao) => _porFuncao.GetValueOrDefault(funcao);

    public void SomarOutro(int partida, string? agente, Razao razao)
    {
        Outros[partida] += razao;

        if (agente is null)
            return;

        SomarEm(_porAgente, agente, partida, razao);
        if (Agentes.FuncaoDe(agente) is { } funcao)
            SomarEm(_porFuncao, funcao, partida, razao);
    }

    private void SomarEm<TChave>(Dictionary<TChave, Razao[]> grupos, TChave chave, int partida, Razao razao)
        where TChave : notnull
    {
        if (!grupos.TryGetValue(chave, out var somas))
            grupos[chave] = somas = new Razao[partidas];

        somas[partida] += razao;
    }
}
