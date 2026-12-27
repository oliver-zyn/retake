namespace Retake.Analise.Lugares;

/// <summary>
/// Junta os casos do jogador e os dos outros em um lugar e pergunta: tirando ao acaso tantos casos quantos são os dele, com que
/// chance vêm tantas mortes ou mais? É a conta exata, porque ali os casos são poucos.
/// </summary>
internal sealed class Sorte
{
    /// <summary>A chance de cada número de mortes ou mais, do mais raro para o mais comum.</summary>
    private readonly List<double> _caudas = [];

    public Sorte(Razao dele, Razao outros)
    {
        var (casosDele, mortesDele) = ((int)dele.Amostra, (int)dele.Soma);
        var (casosDosOutros, mortesDosOutros) = ((int)outros.Amostra, (int)Math.Round(outros.Soma));
        var mortes = mortesDele + mortesDosOutros;
        var cauda = 0.0;
        Chance = 1;
        for (var quantas = Math.Min(casosDele, mortes); quantas >= Math.Max(0, mortes - casosDosOutros); quantas--)
        {
            cauda += Math.Exp(
                Combinacoes(casosDele, quantas)
                + Combinacoes(casosDosOutros, mortes - quantas)
                - Combinacoes(casosDele + casosDosOutros, mortes));
            _caudas.Add(cauda);
            if (quantas == mortesDele)
                Chance = cauda;
        }
    }

    /// <summary>A do que aconteceu.</summary>
    public double Chance { get; }

    /// <summary>Com que chance este lugar, por sorte, dá algo tão improvável quanto isto. Poucos casos nem sempre conseguem.</summary>
    public double ChanceDeAte(double chance) => _caudas.LastOrDefault(c => c <= chance * (1 + 1e-9));

    /// <summary>O logaritmo de quantos jeitos há de escolher.</summary>
    private static double Combinacoes(int de, int quantos) => LogDoFatorial(de) - LogDoFatorial(quantos) - LogDoFatorial(de - quantos);

    private static double LogDoFatorial(int n)
    {
        // Stirling com a primeira correção erra menos de 1e-7 a partir daqui
        if (n >= Exatos.Length)
            return (n * Math.Log(n)) - n + (0.5 * Math.Log(2 * Math.PI * n)) + (1 / (12.0 * n));

        return Exatos[n];
    }

    private static readonly double[] Exatos = Fatoriais(256);

    private static double[] Fatoriais(int quantos)
    {
        var logs = new double[quantos];
        for (var i = 1; i < quantos; i++)
            logs[i] = logs[i - 1] + Math.Log(i);

        return logs;
    }
}
