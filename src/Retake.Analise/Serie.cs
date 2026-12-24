namespace Retake.Analise;

/// <summary>
/// Uma métrica em um recorte, somada partida a partida. É daqui que saem o valor, as réguas e a margem de erro de
/// qualquer subconjunto, sem reler as partidas.
/// </summary>
internal sealed class Serie(int partidas, bool guardarCadaUm)
{
    /// <summary>Com quantos jogadores a partida é guardada um a um. Mais que isto não existe em ranked.</summary>
    public const int Lugares = 10;

    private readonly Dictionary<string, Razao[]> _porAgente = [];
    private readonly Dictionary<Funcao, Razao[]> _porFuncao = [];

    public Razao[] Jogador { get; } = new Razao[partidas];

    /// <summary>Os outros nove juntos.</summary>
    public Razao[] Outros { get; } = new Razao[partidas];

    /// <summary>Só os outros que estavam no mesmo elo do jogador naquela partida.</summary>
    public Razao[] OutrosDoMesmoElo { get; } = new Razao[partidas];

    /// <summary>
    /// Os dez, um a um, <see cref="Lugares"/> por partida, na ordem de <see cref="Partida.Jogadores"/>. Vazio nos
    /// recortes que só descrevem o jogador analisado.
    /// </summary>
    public Razao[] CadaUm { get; } = guardarCadaUm ? new Razao[partidas * Lugares] : [];

    public Razao[]? OutrosComAgente(string agente) => _porAgente.GetValueOrDefault(agente);

    public Razao[]? OutrosNaFuncao(Funcao funcao) => _porFuncao.GetValueOrDefault(funcao);

    public void SomarJogador(int partida, int lugar, Razao razao)
    {
        Jogador[partida] += razao;
        Guardar(partida, lugar, razao);
    }

    public void SomarOutro(int partida, int lugar, string? agente, bool mesmoElo, Razao razao)
    {
        Outros[partida] += razao;
        Guardar(partida, lugar, razao);

        if (mesmoElo)
            OutrosDoMesmoElo[partida] += razao;

        if (agente is null)
            return;

        SomarEm(_porAgente, agente, partida, razao);
        if (Agentes.FuncaoDe(agente) is { } funcao)
            SomarEm(_porFuncao, funcao, partida, razao);
    }

    private void Guardar(int partida, int lugar, Razao razao)
    {
        if (CadaUm.Length > 0 && lugar < Lugares)
            CadaUm[partida * Lugares + lugar] += razao;
    }

    private void SomarEm<TChave>(Dictionary<TChave, Razao[]> grupos, TChave chave, int partida, Razao razao)
        where TChave : notnull
    {
        if (!grupos.TryGetValue(chave, out var somas))
            grupos[chave] = somas = new Razao[partidas];

        somas[partida] += razao;
    }
}
