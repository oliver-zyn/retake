namespace Retake.Analise.Conselhos;

// O formato que as telas leem. Mudar um nome ou tipo aqui muda o JSON: o teste do contrato acusa.

/// <summary>Como a tela escreve o número. Saldo e porcento já vêm multiplicados por cem.</summary>
public enum UnidadeNaTela
{
    /// <summary>Rounds a cada cem.</summary>
    Saldo,

    /// <summary>De 0 a 100.</summary>
    Porcento,

    PorRound,

    Inteiro,

    /// <summary>K/D.</summary>
    Razao,
}

public enum Certeza
{
    /// <summary>Resistiu a todas as tentativas de derrubar.</summary>
    Alta,

    /// <summary>A margem fica de um lado só do zero, mas alguma tentativa não fechou.</summary>
    Media,

    /// <summary>
    /// Em um ponto, é "fique de olho": a margem fica de um lado só do zero, mas o mais provável ainda é ser sorte. Em um
    /// número, não dá para dizer que ele difere dos outros.
    /// </summary>
    Baixa,
}

public enum Sinal
{
    Fraco,
    Forte,

    /// <summary>Parece diferente, mas ainda pode ser acaso.</summary>
    Incerto,

    Igual,
}

public enum Fase
{
    /// <summary>De 20 a 99 partidas: números e pontos fortes, sem conselho.</summary>
    Numeros,

    Completo,
}

public sealed record Relatorio
{
    public int Versao { get; } = 1;

    public required AmostraDoRelatorio Amostra { get; init; }

    public required Fase Fase { get; init; }

    public required int FaltamParaConselhos { get; init; }

    public required string Resumo { get; init; }

    /// <summary>Até três, o que mais custa primeiro. Vazio na fase completa quer dizer nada a consertar.</summary>
    public required IReadOnlyList<Ponto> Consertar { get; init; }

    /// <summary>Até quatro.</summary>
    public required IReadOnlyList<Ponto> Manter { get; init; }

    public required IReadOnlyList<Numero> Numeros { get; init; }

    public required Mira Mira { get; init; }

    public required Mapas Mapas { get; init; }
}

public sealed record AmostraDoRelatorio(
    int Partidas,
    int Rounds,
    int Vitorias,
    DateTimeOffset De,
    DateTimeOffset Ate,
    string EloMenor,
    string EloMaior);

public sealed record Ponto
{
    /// <summary>O mesmo em todo relatório: serve de endereço.</summary>
    public required string Id { get; init; }

    public required string Titulo { get; init; }

    public required string Frase { get; init; }

    public required Sinal Sinal { get; init; }

    public required Certeza Certeza { get; init; }

    /// <summary>Nulo na certeza alta.</summary>
    public required string? PorQueNaoMais { get; init; }

    public required double Valor { get; init; }

    public required double Referencia { get; init; }

    public required string RotuloReferencia { get; init; }

    public required UnidadeNaTela Unidade { get; init; }

    public required Margem MargemDaDiferenca { get; init; }

    /// <summary>Rounds perdidos, ou ganhos nos pontos fortes, a cada cem jogados.</summary>
    public required double Custo { get; init; }

    public required Grafico? Grafico { get; init; }

    public required IReadOnlyList<Apoio> Apoio { get; init; }

    public required IReadOnlyList<TentativaDeDerrubar> Tentativas { get; init; }

    public required Causa? Causa { get; init; }

    public required Treino? Treino { get; init; }

    public required Meta? Meta { get; init; }
}

public sealed record Grafico(string Titulo, string Legenda, UnidadeNaTela Unidade, IReadOnlyList<Barra> Barras);

public sealed record Barra(string Rotulo, double Valor, Margem Margem, int Partidas, bool Destaque);

public sealed record Apoio(
    string Frase,
    double Valor,
    double Referencia,
    string RotuloValor,
    string RotuloReferencia,
    UnidadeNaTela Unidade);

public sealed record TentativaDeDerrubar(string Teste, string Resultado, bool Resistiu);

public sealed record Causa(string Palpite, string Ressalva);

public sealed record Treino(string Titulo, string Frase);

public sealed record Meta(
    string Titulo,
    string Frase,
    double Alvo,
    double Atual,
    UnidadeNaTela Unidade,
    int Janela,
    string RotuloJanela);

public sealed record Numero(
    string Id,
    string Nome,
    double Valor,
    double Outros,
    Margem MargemDaDiferenca,
    bool MaiorEMelhor,
    Sinal Sinal,
    Certeza Certeza,
    UnidadeNaTela Unidade);

/// <param name="Elo">Contra quem as armas são comparadas.</param>
/// <param name="Armas">Só as que ele usou em partidas bastantes para ter margem de erro.</param>
public sealed record Mira(string Elo, IReadOnlyList<MiraDaArma> Armas);

public sealed record MiraDaArma(
    string Arma,
    double Valor,
    double Media,
    Margem MargemDaDiferenca,
    int Tiros,
    Sinal Sinal,
    Certeza Certeza);

/// <param name="Lista">Do melhor para o pior.</param>
/// <param name="Melhor">Nulo se menos de dois mapas têm partidas bastantes ou se todos empatam.</param>
/// <param name="Pior">Nulo nos mesmos casos.</param>
public sealed record Mapas(IReadOnlyList<ResultadoNoMapa> Lista, string? Melhor, string? Pior);

public sealed record ResultadoNoMapa(string Mapa, int Vitorias, int Derrotas, int Empates);
