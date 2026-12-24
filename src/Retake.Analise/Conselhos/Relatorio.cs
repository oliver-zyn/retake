namespace Retake.Analise.Conselhos;

// O formato que as telas leem. Mudar um nome ou tipo aqui muda o JSON: o teste do contrato acusa.

/// <summary>Como a tela escreve o número. Saldo e porcento já vêm multiplicados.</summary>
public enum UnidadeNaTela
{
    /// <summary>Rounds a cada dez partidas.</summary>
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
    /// "Fique de olho": a margem fica de um lado só do zero, mas o mais provável ainda é ser sorte.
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
    public int Versao { get; } = 2;

    public required AmostraDoRelatorio Amostra { get; init; }

    public required Fase Fase { get; init; }

    public required int FaltamParaConselhos { get; init; }

    public required string Resumo { get; init; }

    /// <summary>Até três, o que mais custa primeiro. Vazio na fase completa quer dizer nada a consertar.</summary>
    public required IReadOnlyList<Ponto> Consertar { get; init; }

    /// <summary>Até quatro.</summary>
    public required IReadOnlyList<Ponto> Manter { get; init; }

    public required IReadOnlyList<Numero> Numeros { get; init; }

    public required MelhorArma MelhorArma { get; init; }

    public required Mira Mira { get; init; }

    public required Mapas Mapas { get; init; }

    /// <summary>O que quer dizer cada número e cada palavra que as telas usam.</summary>
    public required IReadOnlyList<Explicacao> Explicacoes { get; init; }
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

    /// <summary>Rounds perdidos, ou ganhos nos pontos fortes, a cada dez partidas.</summary>
    public required double Custo { get; init; }

    /// <summary>O custo em uma frase: "Custa cerca de 2 rounds a cada 10 partidas."</summary>
    public required string Efeito { get; init; }

    public required Grafico? Grafico { get; init; }

    public required IReadOnlyList<Apoio> Apoio { get; init; }

    public required IReadOnlyList<TentativaDeDerrubar> Tentativas { get; init; }

    /// <summary>As palavras dele que quem está chegando não conhece: os ids das explicações.</summary>
    public required IReadOnlyList<string> Termos { get; init; }

    public required Causa? Causa { get; init; }

    public required Treino? Treino { get; init; }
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

/// <param name="Id">Também o da explicação dele.</param>
/// <param name="Nome">Como o jogo e os sites de stats o chamam.</param>
/// <param name="Significado">Em poucas palavras, para ficar sempre à vista.</param>
/// <param name="Valor">O do jogador.</param>
/// <param name="Outros">O dos outros nove.</param>
/// <param name="MargemDaDiferenca">Onde a diferença entre os dois pode estar.</param>
/// <param name="MaiorEMelhor">Falso para a FD.</param>
/// <param name="Sinal">O lado, para o desenho.</param>
/// <param name="Veredito">O lado em palavras: "Na média", "Ainda não dá para dizer".</param>
/// <param name="Detalhe">A margem de erro em uma frase.</param>
/// <param name="Unidade">Como escrever os números.</param>
public sealed record Numero(
    string Id,
    string Nome,
    string Significado,
    double Valor,
    double Outros,
    Margem MargemDaDiferenca,
    bool MaiorEMelhor,
    Sinal Sinal,
    string Veredito,
    string Detalhe,
    UnidadeNaTela Unidade);

/// <param name="Id">O do número, ou "saldo", "certeza" e "sessao".</param>
/// <param name="Nome">A palavra explicada.</param>
/// <param name="OQueE">O que ela quer dizer.</param>
/// <param name="Exemplo">Com os números de quem lê.</param>
public sealed record Explicacao(string Id, string Nome, string OQueE, string Exemplo);

/// <param name="Titulo">A resposta: "Jogue de Vandal" ou "Tanto faz: escolha a que você gosta".</param>
/// <param name="Frase">As duas taxas, ou quanto falta para compará-las.</param>
/// <param name="Recomendada">Nula no empate e com poucos duelos.</param>
/// <param name="Armas">Da mais usada para a menos. Vandal e Phantom sempre estão.</param>
/// <param name="Conta">A diferença entre as duas e a margem dela. Nula com poucos duelos.</param>
public sealed record MelhorArma(
    string Titulo, string Frase, string? Recomendada, IReadOnlyList<ArmaNoDuelo> Armas, string? Conta)
{
    public string ComoContamos { get; } =
        "Duelo aqui é kill com a arma ou morte com ela na mão, contra quem estava de arma forte, como Vandal, Phantom ou "
        + "Operator. A arma na mão é a que você comprou; o round em que você matou com outra não entra.";
}

/// <param name="Arma">O nome dela.</param>
/// <param name="Duelos">Quantos ele teve contra arma forte.</param>
/// <param name="Taxa">Quantos por cento ele ganhou. Nula com poucos duelos.</param>
/// <param name="Outros">O mesmo, dos outros nove com a mesma arma. Nula com poucos duelos.</param>
public sealed record ArmaNoDuelo(string Arma, int Duelos, double? Taxa, double? Outros);

/// <param name="Elo">Contra quem as armas são comparadas.</param>
/// <param name="Armas">Só as que ele usou em partidas bastantes para ter margem de erro.</param>
public sealed record Mira(string Elo, IReadOnlyList<MiraDaArma> Armas);

public sealed record MiraDaArma(
    string Arma,
    double Valor,
    double Media,
    Margem MargemDaDiferenca,
    int Kills,
    Sinal Sinal,
    string Veredito,
    string Detalhe);

/// <param name="Lista">Do melhor para o pior.</param>
/// <param name="Melhor">Nulo se menos de dois mapas têm partidas bastantes ou se todos empatam.</param>
/// <param name="Pior">Nulo nos mesmos casos.</param>
public sealed record Mapas(IReadOnlyList<ResultadoNoMapa> Lista, string? Melhor, string? Pior);

public sealed record ResultadoNoMapa(string Mapa, int Vitorias, int Derrotas, int Empates);
