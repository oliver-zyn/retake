namespace Retake.Analise;

public enum Unidade
{
    /// <summary>De 0 a 1.</summary>
    Fracao,

    /// <summary>Quantas vezes por round.</summary>
    PorRound,

    Dano,

    /// <summary>Pontos de combate.</summary>
    Score,

    /// <summary>Uma quantidade para cada unidade de outra, como no K/D.</summary>
    Proporcao,

    Metros,

    /// <summary>Chance de vencer o round: 0,02 são dois rounds a cada cem.</summary>
    ChanceDeRound,
}

/// <summary>
/// Uma conta sobre a participação de um jogador em um round. O valor de um período é a soma de tudo dividida pela
/// amostra inteira, e não a média das médias de cada round.
/// </summary>
public sealed class Metrica
{
    internal Metrica(string nome, Unidade unidade, Func<Participacao, Razao> medir)
    {
        Nome = nome;
        Unidade = unidade;
        Medir = medir;
    }

    public string Nome { get; }

    public Unidade Unidade { get; }

    internal Func<Participacao, Razao> Medir { get; }

    /// <summary>A API só dá o total da partida; dividi-lo por lado ou placar seria inventar o dado.</summary>
    internal bool SoDaPartidaInteira { get; init; }

    /// <summary>Não descreve o jogador: serve para dizer quantos rounds vale um ponto a consertar.</summary>
    internal bool SoParaOCusto { get; init; }

    public override string ToString() => Nome;
}

/// <summary>Uma soma e o tamanho da amostra que a formou. Amostra zero é "não se aplica".</summary>
internal readonly record struct Razao(double Soma, double Amostra)
{
    public static readonly Razao SemAmostra = new(0, 0);

    public double Valor => Soma / Amostra;

    public static Razao Uma(double valor) => new(valor, 1);

    public static Razao Uma(double? valor) => valor is { } v ? Uma(v) : SemAmostra;

    public static Razao Uma(bool aconteceu) => new(aconteceu ? 1 : 0, 1);

    public static Razao De<T>(IEnumerable<T> casos, Func<T, bool> aconteceu)
    {
        var razao = SemAmostra;
        foreach (var caso in casos)
            razao += Uma(aconteceu(caso));

        return razao;
    }

    public static Razao operator +(Razao a, Razao b) => new(a.Soma + b.Soma, a.Amostra + b.Amostra);

    public static Razao operator -(Razao a, Razao b) => new(a.Soma - b.Soma, a.Amostra - b.Amostra);
}
