namespace Retake.Analise.Conselhos;

// O formato que as telas leem. Mudar um nome ou tipo aqui muda o JSON: o teste do contrato acusa.

/// <summary>Como a tela escreve o número. Saldo e porcento já vêm multiplicados.</summary>
public enum UnidadeNaTela
{
    /// <summary>Rounds a cada dez partidas.</summary>
    Saldo,

    /// <summary>De 0 a 100.</summary>
    Porcento,

    PorPartida,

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
    public int Versao { get; } = 8;

    public required AmostraDoRelatorio Amostra { get; init; }

    public required Fase Fase { get; init; }

    public required int FaltamParaConselhos { get; init; }

    /// <summary>Duas frases, ou uma só, a do ponto forte, na fase dos números.</summary>
    public required string Resumo { get; init; }

    /// <summary>As ranked da última vez em que ele jogou. Não muda com o filtro.</summary>
    public required UltimaSessao UltimaSessao { get; init; }

    /// <summary>Até três, o que mais custa primeiro. Vazio na fase completa quer dizer nada a consertar.</summary>
    public required IReadOnlyList<Ponto> Consertar { get; init; }

    /// <summary>Até quatro.</summary>
    public required IReadOnlyList<Ponto> Manter { get; init; }

    /// <summary>Até dois, o mais certo primeiro. Vazio quando nenhum lugar passa em tudo, e aí a seção não existe.</summary>
    public required IReadOnlyList<LugarParaRever> Lugares { get; init; }

    public required IReadOnlyList<Numero> Numeros { get; init; }

    public required MelhorArma MelhorArma { get; init; }

    public required Mira Mira { get; init; }

    public required Mapas Mapas { get; init; }

    /// <summary>O que quer dizer cada número e cada palavra que as telas usam.</summary>
    public required IReadOnlyList<Explicacao> Explicacoes { get; init; }

    /// <summary>Os números só das últimas partidas. Já vêm prontos: trocar de corte não pede nada ao servidor.</summary>
    public required Filtro Filtro { get; init; }
}

/// <param name="Nota">Até onde o filtro vale, e que os conselhos não mudam com ele.</param>
/// <param name="Cortes">Do maior para o menor. Só os que têm menos partidas que o relatório: vazio com 20.</param>
public sealed record Filtro(string Nota, IReadOnlyList<Corte> Cortes);

/// <summary>O que se lê do relatório, só com as últimas partidas. Os mínimos de cada parte são os mesmos.</summary>
public sealed record Corte
{
    public required int Partidas { get; init; }

    public required AmostraDoRelatorio Amostra { get; init; }

    /// <summary>O que mudou em relação a todas as partidas.</summary>
    public required string Resumo { get; init; }

    public required IReadOnlyList<Numero> Numeros { get; init; }

    /// <summary>Quais números ficaram sem amostra. Nulo quando nenhum ficou.</summary>
    public required string? NumerosQueFaltam { get; init; }

    public required MelhorArma MelhorArma { get; init; }

    public required Mira Mira { get; init; }

    public required Mapas Mapas { get; init; }

    /// <summary>Só as dos números, com os exemplos destas partidas.</summary>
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

public enum ResultadoDaPartida
{
    Vitoria,
    Derrota,
    Empate,
}

/// <param name="Em">Quando começou a primeira das partidas.</param>
/// <param name="Partidas">Em ordem. Sempre há uma, pelo menos.</param>
public sealed record UltimaSessao(DateTimeOffset Em, IReadOnlyList<PartidaDaSessao> Partidas);

/// <param name="Mapa">O nome dele.</param>
/// <param name="Agente">O que ele jogou. Nulo quando a API não diz.</param>
/// <param name="Resultado">Quem se rende perde com o placar que estiver.</param>
/// <param name="Ganhos">Os rounds que o time dele ganhou jogando.</param>
/// <param name="Perdidos">Os que perdeu.</param>
/// <param name="Rounds">Só os jogados, em ordem.</param>
public sealed record PartidaDaSessao(
    string Mapa, string? Agente, ResultadoDaPartida Resultado, int Ganhos, int Perdidos, IReadOnlyList<RoundDaPartida> Rounds);

/// <param name="Ganhou">Se foi do time dele.</param>
/// <param name="Lado">O do time dele.</param>
public sealed record RoundDaPartida(bool Ganhou, Lado Lado);

public sealed record Ponto
{
    /// <summary>O mesmo em todo relatório: serve de endereço.</summary>
    public required string Id { get; init; }

    public required string Titulo { get; init; }

    public required string Frase { get; init; }

    /// <summary>O principal da frase, para ficar embaixo do título.</summary>
    public required string Curta { get; init; }

    /// <summary>De que agente ele fala. Nulo quando não é de um só.</summary>
    public required string? Agente { get; init; }

    public required Sinal Sinal { get; init; }

    public required Certeza Certeza { get; init; }

    /// <summary>Nulo na certeza alta.</summary>
    public required string? PorQueNaoMais { get; init; }

    public required double Valor { get; init; }

    public required double Referencia { get; init; }

    /// <summary>De que parte do jogo dele é o valor, ou "você" quando a comparação é com os outros.</summary>
    public required string RotuloValor { get; init; }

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

/// <param name="Rotulo">O nome da barra.</param>
/// <param name="Valor">Uma diferença, nunca a taxa.</param>
/// <param name="Margem">A da diferença.</param>
/// <param name="Partidas">De quantas saiu.</param>
/// <param name="Destaque">Se é a do ponto.</param>
/// <param name="Taxas">Os dois números de onde saiu a diferença. Só nos gráficos que mostram os dois, e aí em todas as barras.</param>
public sealed record Barra(string Rotulo, double Valor, Margem Margem, int Partidas, bool Destaque, Taxas? Taxas);

public sealed record Taxas(double Voce, double Outros);

public sealed record Apoio(
    string Frase,
    double Valor,
    double Referencia,
    string RotuloValor,
    string RotuloReferencia,
    UnidadeNaTela Unidade);

public sealed record TentativaDeDerrubar(string Teste, string Resultado, bool Resistiu);

public sealed record Causa(string Palpite, string Ressalva);

/// <param name="Titulo">Quanto tempo e o quê.</param>
/// <param name="Frase">O treino inteiro, para a prova.</param>
/// <param name="Curta">O principal dele, para caber junto do conselho no celular.</param>
public sealed record Treino(string Titulo, string Frase, string Curta);

/// <summary>Um lugar do mapa em que ele morre fora do normal. Fica fora do que consertar: vale para um lado de um mapa.</summary>
/// <param name="Id">O mesmo em todo relatório: "abyss-ataque-a-main".</param>
/// <param name="Titulo">Onde: "A Main, no ataque da Abyss".</param>
/// <param name="Chamada">O mesmo, como aviso: "Abyss, ataque: cuidado no A Main".</param>
/// <param name="Frase">O que acontece ali, com a taxa dele e a dos outros.</param>
/// <param name="Curta">O principal da frase, em casos em vez de taxas.</param>
/// <param name="Certeza">Alta ou média.</param>
/// <param name="PorQueNaoMais">Nulo na certeza alta.</param>
/// <param name="Rever">O que olhar no replay, com o palpite da causa.</param>
/// <param name="Desenho">O mapa, com as mortes dele.</param>
public sealed record LugarParaRever(
    string Id,
    string Titulo,
    string Chamada,
    string Frase,
    string Curta,
    Certeza Certeza,
    string? PorQueNaoMais,
    string Rever,
    DesenhoDoMapa Desenho);

/// <summary>
/// O mapa visto de cima, em traços de SVG já prontos: um só para cada parte, por mais mortes que haja. Dos outros jogadores só
/// sai o chão, que é a soma de por onde todos passaram.
/// </summary>
/// <param name="Descricao">Para quem não vê o desenho.</param>
/// <param name="Legenda">O que são os pontos.</param>
/// <param name="Largura">A da área do desenho, na unidade dos traços.</param>
/// <param name="Altura">A da área do desenho.</param>
/// <param name="Chao">O contorno do mapa, para preencher.</param>
/// <param name="Mortes">Um ponto em cada morte de que a frase fala.</param>
/// <param name="Outras">Um ponto em cada outra morte dele no mesmo lado do mapa.</param>
/// <param name="Lugar">Onde fica o lugar de que a frase fala.</param>
/// <param name="Sites">Onde escrever as letras deles.</param>
public sealed record DesenhoDoMapa(
    string Descricao,
    string Legenda,
    int Largura,
    int Altura,
    string Chao,
    string Mortes,
    string Outras,
    NomeNoDesenho Lugar,
    IReadOnlyList<NomeNoDesenho> Sites);

public sealed record NomeNoDesenho(string Nome, double X, double Y);

/// <param name="Id">Também o da explicação dele.</param>
/// <param name="Nome">Como o jogo e os sites de stats o chamam.</param>
/// <param name="Significado">Em poucas palavras, para ficar sempre à vista.</param>
/// <param name="Valor">O do jogador.</param>
/// <param name="Outros">O dos outros nove.</param>
/// <param name="MargemDaDiferenca">Onde a diferença entre os dois pode estar.</param>
/// <param name="MaiorEMelhor">Falso para a FD.</param>
/// <param name="Sinal">O lado, para o desenho.</param>
/// <param name="Veredito">O lado em palavras: "Na média", "Acima, sem certeza", "Ainda não dá para dizer".</param>
/// <param name="Detalhe">A margem de erro em uma frase.</param>
/// <param name="Unidade">Como escrever os números.</param>
/// <param name="Sempre">O mesmo número em todas as partidas. Só nos cortes.</param>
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
    UnidadeNaTela Unidade,
    Sempre? Sempre);

/// <param name="Valor">Em todas as partidas.</param>
/// <param name="Sinal">Forte se melhorou, fraco se piorou, igual se a diferença pode ser acaso.</param>
/// <param name="Veredito">"Melhorou", "Piorou" ou "Igual ao de sempre".</param>
/// <param name="Detalhe">A margem da diferença em uma frase.</param>
public sealed record Sempre(double Valor, Sinal Sinal, string Veredito, string Detalhe);

/// <param name="Id">O do número, ou "saldo", "certeza" e "sessao".</param>
/// <param name="Nome">A palavra explicada.</param>
/// <param name="OQueE">O que ela quer dizer.</param>
/// <param name="Exemplo">Com os números de quem lê.</param>
public sealed record Explicacao(string Id, string Nome, string OQueE, string Exemplo);

/// <param name="Titulo">A resposta: "Jogue de Vandal" ou "Tanto faz: escolha a que você gosta".</param>
/// <param name="Frase">As duas taxas, ou quanto falta para compará-las.</param>
/// <param name="Recomendada">Nula no empate e com poucos duelos.</param>
/// <param name="Armas">Da mais usada para a menos. Vandal, Phantom e as que têm HS% em <see cref="Mira"/> sempre estão.</param>
/// <param name="Conta">A diferença entre as duas e a margem dela. Nula com poucos duelos.</param>
/// <param name="Distancia">Se ele ganha mais de perto ou de longe com as duas. Nula com poucos duelos em uma das distâncias.</param>
public sealed record MelhorArma(
    string Titulo,
    string Frase,
    string? Recomendada,
    IReadOnlyList<ArmaNoDuelo> Armas,
    string? Conta,
    DueloPorDistancia? Distancia)
{
    public string ComoContamos { get; } =
        "Duelo aqui é kill com a arma ou morte com ela na mão, contra quem estava de arma forte, como Vandal, Phantom ou "
        + "Operator. A arma na mão é a que você comprou; o round em que você matou com outra não entra.";
}

/// <param name="Frase">As duas taxas. Só diz que uma distância está na frente quando a margem da diferença não passa pelo zero.</param>
/// <param name="Curta">O principal da frase.</param>
/// <param name="Conta">Que duelos entram, quantos são e a margem da diferença.</param>
public sealed record DueloPorDistancia(string Frase, string Curta, string Conta);

/// <param name="Arma">O nome dela.</param>
/// <param name="Duelos">Quantos ele teve contra arma forte.</param>
/// <param name="Taxa">Quantos por cento ele ganhou. Nula com poucos duelos.</param>
/// <param name="Outros">O mesmo, dos outros nove com a mesma arma. Nula com poucos duelos.</param>
public sealed record ArmaNoDuelo(string Arma, int Duelos, double? Taxa, double? Outros);

/// <param name="Armas">Só as que ele usou em partidas bastantes para ter margem de erro.</param>
/// <param name="Faltam">Nos cortes, as armas que têm HS% em todas as partidas e nestas não.</param>
public sealed record Mira(IReadOnlyList<MiraDaArma> Armas, string? Faltam)
{
    /// <summary>O que o HS% de uma arma conta e com quem é comparado.</summary>
    public required string ComoContamos { get; init; }
}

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
/// <param name="Faltam">Nos cortes, por que não há melhor nem pior quando em todas as partidas há.</param>
public sealed record Mapas(IReadOnlyList<ResultadoNoMapa> Lista, string? Melhor, string? Pior, string? Faltam);

public sealed record ResultadoNoMapa(string Mapa, int Vitorias, int Derrotas, int Empates);
