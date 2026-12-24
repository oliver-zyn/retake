namespace Retake.Analise;

/// <summary>Refaz as somas do jogador e da referência com cada partida contada <paramref name="vezes"/>[i] vezes.</summary>
internal delegate (Razao Jogador, Razao Referencia) Comparador(ReadOnlySpan<int> vezes);

/// <summary>
/// Margem de erro por bootstrap: sorteia, com repetição, partidas inteiras, porque os rounds da mesma partida não são
/// independentes. Todas as métricas usam os mesmos sorteios, tirados de uma semente fixa.
/// </summary>
internal sealed class Sorteio
{
    public const int Sorteios = 1000;
    private const int Semente = 7;

    /// <summary>Com menos que isto, sortear repete quase sempre as mesmas partidas e a margem sai estreita demais.</summary>
    private const int MinimoDePartidas = 5;

    private readonly int[] _todas;
    private readonly int[][] _sorteadas;

    /// <param name="escolhidas">As posições das partidas do subconjunto.</param>
    /// <param name="total">Quantas partidas há no histórico inteiro.</param>
    /// <param name="sorteios">Zero quando só interessa o valor: a margem sai nula.</param>
    public Sorteio(IReadOnlyList<int> escolhidas, int total, int sorteios = Sorteios)
    {
        _todas = new int[total];
        foreach (var partida in escolhidas)
            _todas[partida] = 1;

        var acaso = new Random(Semente);
        _sorteadas = new int[sorteios][];
        for (var s = 0; s < sorteios; s++)
        {
            _sorteadas[s] = new int[total];
            for (var i = 0; i < escolhidas.Count; i++)
                _sorteadas[s][escolhidas[acaso.Next(escolhidas.Count)]]++;
        }
    }

    /// <summary>Quantas vezes cada partida entra na conta sem sorteio: uma, se for do subconjunto.</summary>
    public ReadOnlySpan<int> Todas => _todas;

    /// <param name="comparador">A conta a repetir em cada sorteio.</param>
    /// <param name="partidas">Em quantas partidas há amostra nos dois lados da comparação.</param>
    /// <returns>Nulo quando não há amostra em um dos lados.</returns>
    public Comparacao? Comparar(Comparador comparador, int partidas)
    {
        var (jogador, referencia) = comparador(_todas);
        if (jogador.Amostra == 0 || referencia.Amostra == 0)
            return null;

        var margem = partidas < MinimoDePartidas || _sorteadas.Length == 0 ? (Margem?)null : MargemDe(comparador);
        return new Comparacao(jogador.Valor, referencia.Valor, jogador.Amostra, referencia.Amostra, margem);
    }

    private Margem MargemDe(Comparador comparador)
    {
        var diferencas = new List<double>(_sorteadas.Length);
        foreach (var vezes in _sorteadas)
        {
            // Um sorteio pode deixar de fora todas as partidas de um recorte pequeno
            var (jogador, referencia) = comparador(vezes);
            var diferenca = jogador.Valor - referencia.Valor;
            if (double.IsFinite(diferenca))
                diferencas.Add(diferenca);
        }

        diferencas.Sort();
        return new Margem(diferencas[(int)(diferencas.Count * 0.025)], diferencas[(int)(diferencas.Count * 0.975)]);
    }
}
