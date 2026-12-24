using System.Text.Json.Serialization;

namespace Retake.Analise.Conselhos;

/// <summary>
/// A meta de um ponto, com o que já foi medido. Guarda o que o ponto dizia no dia: ele pode sair do relatório, e é o que se
/// espera de uma meta batida.
/// </summary>
public sealed record MetaAssumida
{
    public required string PontoId { get; init; }

    public required string Titulo { get; init; }

    public required string TituloGrafico { get; init; }

    public required UnidadeNaTela Unidade { get; init; }

    public required bool MaiorEMelhor { get; init; }

    public required double Alvo { get; init; }

    public required int Janela { get; init; }

    public required string RotuloJanela { get; init; }

    /// <summary>Nula enquanto é só uma proposta do relatório.</summary>
    public DateTimeOffset? AssumidaEm { get; init; }

    /// <summary>As últimas medidas de antes da meta, no máximo uma janela.</summary>
    public required IReadOnlyList<Medida> Antes { get; init; }

    /// <summary>As primeiras medidas depois dela, no máximo uma janela.</summary>
    public IReadOnlyList<Medida> Depois { get; init; } = [];

    /// <summary>A janela encheu: o veredito está dado, e não muda mais.</summary>
    [JsonIgnore]
    public bool Fechada => Depois.Count >= Janela;
}

/// <summary>O que uma partida somou para a meta. O valor de um período é a soma dividida pela amostra inteira.</summary>
/// <param name="Data">Quando a partida começou.</param>
/// <param name="Soma">Na unidade da tela.</param>
/// <param name="Amostra">Quantos casos: rounds, mortes, tiros, conforme a medida.</param>
public sealed record Medida(DateTimeOffset Data, double Soma, double Amostra);

/// <summary>O acompanhamento de uma meta, no formato que as telas leem.</summary>
public sealed record Evolucao
{
    public required string PontoId { get; init; }

    public required string Titulo { get; init; }

    public required string Frase { get; init; }

    public required string TituloGrafico { get; init; }

    public required UnidadeNaTela Unidade { get; init; }

    public required double Alvo { get; init; }

    public required int Janela { get; init; }

    public required string RotuloJanela { get; init; }

    /// <summary>Nula enquanto não há medida.</summary>
    public required double? Media { get; init; }

    /// <summary>Onde a média pode estar, com 95%. Nula com poucas medidas.</summary>
    public required Margem? Margem { get; init; }

    public required double MediaAntes { get; init; }

    public required IReadOnlyList<PontoDaEvolucao> Antes { get; init; }

    public required IReadOnlyList<PontoDaEvolucao> Depois { get; init; }

    public required SituacaoDaMeta Situacao { get; init; }
}

public sealed record PontoDaEvolucao(DateTimeOffset Data, double Valor);

public enum SituacaoDaMeta
{
    /// <summary>Ainda faltam medidas para completar a janela.</summary>
    Poucas,

    Bateu,

    NaoBateu,
}
