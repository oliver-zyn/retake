namespace Retake.Analise;

/// <summary>
/// Uma métrica em um recorte, somada partida a partida. É daqui que saem o valor, as réguas e a margem de erro de
/// qualquer subconjunto, sem reler as partidas.
/// </summary>
/// <param name="partidas">Quantas partidas há no histórico.</param>
/// <param name="lugares">
/// Quantos jogadores guardar um a um em cada partida. Zero nos recortes que só descrevem o jogador analisado.
/// </param>
internal sealed class Serie(int partidas, int lugares)
{
    private readonly Razao[] _cadaUm = new Razao[partidas * lugares];

    private Serie(Serie inteira, int ultimas)
        : this(0, inteira.Lugares)
    {
        _cadaUm = inteira._cadaUm[^(ultimas * inteira.Lugares)..];
        Jogador = inteira.Jogador[^ultimas..];
        Outros = inteira.Outros[^ultimas..];
        OutrosDoMesmoElo = inteira.OutrosDoMesmoElo[^ultimas..];
    }

    public Razao[] Jogador { get; } = new Razao[partidas];

    /// <summary>Os outros nove juntos.</summary>
    public Razao[] Outros { get; } = new Razao[partidas];

    /// <summary>Só os desconhecidos que estavam no mesmo elo do jogador naquela partida.</summary>
    public Razao[] OutrosDoMesmoElo { get; } = new Razao[partidas];

    private int Lugares => lugares;

    /// <summary>Uma cópia só do fim. Quem pede usa e larga: guardar as de todos os recortes dobraria a memória da análise.</summary>
    public Serie Ultimas(int quantas) => new(this, quantas);

    /// <param name="partida">A posição da partida no histórico.</param>
    /// <param name="lugar">A posição do jogador em <see cref="Partida.Jogadores"/>.</param>
    public Razao De(int partida, int lugar) => _cadaUm[partida * lugares + lugar];

    public void SomarJogador(int partida, int lugar, Razao razao)
    {
        Jogador[partida] += razao;
        Guardar(partida, lugar, razao);
    }

    public void SomarOutro(int partida, int lugar, bool mesmoElo, Razao razao)
    {
        Outros[partida] += razao;
        Guardar(partida, lugar, razao);

        if (mesmoElo)
            OutrosDoMesmoElo[partida] += razao;
    }

    private void Guardar(int partida, int lugar, Razao razao)
    {
        if (lugares > 0)
            _cadaUm[partida * lugares + lugar] += razao;
    }
}
