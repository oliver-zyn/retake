namespace Retake.Analise;

/// <summary>De onde vêm as partidas. Quem busca só conhece esta interface, e não a API que está por trás.</summary>
public interface IFonteDePartidas
{
    /// <summary>Quantas partidas uma página traz no máximo.</summary>
    int PartidasPorPagina { get; }

    /// <returns>Nulo quando não existe conta com esse nick.</returns>
    /// <exception cref="FonteForaDoArException">A fonte não respondeu, mesmo depois de insistir.</exception>
    Task<Conta?> AcharConta(Nick nick, CancellationToken cancelar);

    /// <param name="conta">De quem são as partidas.</param>
    /// <param name="inicio">Quantas partidas pular, da mais nova para a mais velha.</param>
    /// <param name="cancelar">Interrompe também a espera pelo limite de consultas.</param>
    /// <returns>Só ranked, da mais nova para a mais velha. Vazia quando o histórico acabou.</returns>
    /// <exception cref="FonteForaDoArException">A fonte não respondeu, mesmo depois de insistir.</exception>
    Task<IReadOnlyList<PartidaBaixada>> BaixarPagina(Conta conta, int inicio, CancellationToken cancelar);

    /// <summary>Lê o que <see cref="BaixarPagina"/> trouxe.</summary>
    /// <exception cref="FormatException">O conteúdo não é uma partida que dê para analisar.</exception>
    Partida Ler(Stream conteudo);

    /// <summary>Quanto devem levar as próximas consultas, contando a espera pelo limite.</summary>
    TimeSpan Estimar(int consultas);
}

/// <param name="Id">Quem é o jogador para a fonte. Não muda quando ele troca de nick.</param>
/// <param name="Nick">O nick de agora, como a fonte o escreve.</param>
/// <param name="Regiao">Onde a fonte guarda as partidas dele.</param>
/// <param name="Plataforma">Computador ou console, como a fonte escreve.</param>
public sealed record Conta(JogadorId Id, Nick Nick, string Regiao, string Plataforma);

/// <param name="Id">O id da partida na fonte.</param>
/// <param name="Inicio">Quando ela começou.</param>
/// <param name="Conteudo">A partida como veio, para poder ser lida de novo quando a análise mudar.</param>
public sealed record PartidaBaixada(string Id, DateTimeOffset Inicio, byte[] Conteudo);

/// <summary>A mensagem nunca traz endereço nem conta: ela vai para o log.</summary>
public sealed class FonteForaDoArException(string motivo) : Exception($"A fonte das partidas não respondeu: {motivo}.");
