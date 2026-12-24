using System.Text.Json.Serialization;
using Retake.Analise;
using Retake.Analise.Conselhos;

namespace Retake.Api.Arquivos;

/// <summary>O <c>jogador.json</c>: quem é, quem autorizou e em que pé está a busca.</summary>
internal sealed record Ficha
{
    public required string Puuid { get; init; }

    /// <summary>Como a fonte escreve, com a tag.</summary>
    public required string Nick { get; init; }

    public required string Regiao { get; init; }

    public required string Plataforma { get; init; }

    /// <summary>A <see cref="Analise.Nick.Chave"/> de cada jeito de escrever que levou a esta conta.</summary>
    public required IReadOnlyList<string> Apelidos { get; init; }

    /// <summary>Quando a fonte confirmou que o nick é desta conta. Nick trocado pode passar a ser de outra pessoa.</summary>
    public required DateTimeOffset ConferidaEm { get; init; }

    public required DateTimeOffset VisitadoEm { get; init; }

    public required IReadOnlyList<Autorizacao> Autorizacoes { get; init; }

    public Andamento Busca { get; init; } = new();

    [JsonIgnore]
    public Conta Conta => new(new JogadorId(Puuid), Analise.Nick.Ler(Nick)!, Regiao, Plataforma);

    public bool AutorizadaPor(string navegador) => Autorizacoes.Any(a => a.Navegador == navegador);
}

/// <param name="Navegador">O identificador do navegador já embaralhado: quem lê o disco não consegue se passar por ele.</param>
/// <param name="Em">Quando a caixa foi marcada.</param>
internal sealed record Autorizacao(string Navegador, DateTimeOffset Em);

/// <summary>Até onde a busca foi, para continuar dali depois de reiniciar.</summary>
internal sealed record Andamento
{
    public bool EmCurso { get; init; }

    /// <summary>De que posição do histórico vem a próxima página.</summary>
    public int Proximo { get; init; }

    /// <summary>
    /// O começo da partida mais nova na última vez em que a busca chegou ao fim. Dela para trás está tudo salvo: uma busca
    /// nova pode parar ali.
    /// </summary>
    public DateTimeOffset? Marco { get; init; }

    /// <summary>O começo da partida mais nova já vista, também no meio de uma busca.</summary>
    public DateTimeOffset? MaisNova { get; init; }

    /// <summary>Nulo enquanto a primeira busca não chega ao fim.</summary>
    public DateTimeOffset? TerminouEm { get; init; }
}

/// <summary>O <c>relatorio.json</c>: a última análise e de que ela saiu.</summary>
internal sealed record Analisado
{
    public required DateTimeOffset Em { get; init; }

    /// <summary>Quantas partidas havia salvas. Outra quantidade agora quer dizer que há o que analisar.</summary>
    public required int Salvas { get; init; }

    /// <summary>Que versão da análise escreveu. Uma versão nova refaz a conta na próxima visita.</summary>
    public required string Motor { get; init; }

    /// <summary>Falso quando a primeira busca ainda estava no meio.</summary>
    public required bool ComTudo { get; init; }

    /// <summary>Quantas ranked deu para ler.</summary>
    public required int Ranked { get; init; }

    /// <summary>Nulo com menos de 20 ranked.</summary>
    public required Relatorio? Relatorio { get; init; }

    /// <summary>As metas que o relatório propõe, prontas para assumir sem refazer a conta.</summary>
    public required IReadOnlyList<MetaAssumida> Propostas { get; init; }
}

/// <summary>O arquivo de metas de um navegador.</summary>
internal sealed record Metas
{
    /// <summary>A que está valendo. Nulo depois de desfazer.</summary>
    public string? Atual { get; init; }

    /// <summary>Uma por ponto, também as desfeitas: a de janela aberta continua de onde estava ao ser assumida de novo.</summary>
    public IReadOnlyList<MetaAssumida> Todas { get; init; } = [];

    [JsonIgnore]
    public MetaAssumida? Valendo => Todas.FirstOrDefault(m => m.PontoId == Atual);
}
