namespace Retake.Analise.Conselhos;

/// <summary>
/// O que quer dizer cada palavra do relatório, com um exemplo feito dos números de quem lê. Aqui, e não nas telas, para o
/// terminal e o site explicarem igual.
/// </summary>
internal static class Explicacoes
{
    public const string Saldo = "saldo";
    public const string Certeza = "certeza";
    public const string Sessao = "sessao";

    /// <summary>Vida de quem está com o colete cheio.</summary>
    private const double VidaComColete = 150;

    private const double VidaSemColete = 100;

    /// <param name="numeros">Um número sem amostra não aparece, e a explicação dele também não.</param>
    /// <param name="primeiro">O primeiro ponto do relatório, que serve de exemplo de certeza. Nulo se não há nenhum.</param>
    /// <param name="banca">De onde saem o saldo e as sessões.</param>
    public static IReadOnlyList<Explicacao> Montar(IReadOnlyList<Numero> numeros, Ponto? primeiro, Banca banca) =>
    [
        .. DosNumeros(numeros, banca),
        DoSaldo(banca),
        DaCerteza(primeiro),
        DaSessao(banca.Historico),
    ];

    public static IEnumerable<Explicacao> DosNumeros(IReadOnlyList<Numero> numeros, Banca banca) =>
        numeros.Select(n => DoNumero(n, banca.Custos.RoundsPorPartida));

    private static Explicacao DoNumero(Numero n, double roundsPorPartida)
    {
        var valor = n.Unidade.Escrever(n.Valor);
        return n.Id switch
        {
            "adr" => new Explicacao(
                n.Id,
                n.Nome,
                "ADR é o dano que você causa por round, em média.",
                $"Com {valor}, em cada round você tira {valor} de vida: {ComparadoAUmInimigo(n.Valor)}."),
            "acs" => new Explicacao(
                n.Id,
                n.Nome,
                "ACS é a média, por round, dos pontos de combate do placar. O jogo dá pontos por dano, por kill e por ajudar o time, e a kill feita cedo no round vale mais.",
                $"Seu ACS é {valor}. O dos outros nove das suas partidas é {n.Unidade.Escrever(n.Outros)}."),
            "kd" => new Explicacao(
                n.Id,
                n.Nome,
                "K/D é quantas kills você faz para cada morte sua. Em 1,00, as duas empatam.",
                $"Com {valor}, a cada 100 mortes você faz {Inteiro(100 * n.Valor)} kills."),
            "kast" => new Explicacao(
                n.Id,
                n.Nome,
                "KAST é a parte dos rounds em que você fez pelo menos uma destas coisas: kill, assistência, sobreviver ou morrer e ter trade.",
                $"Com {valor}, você conseguiu alguma delas em {CercaDe(n.Valor / 100 * roundsPorPartida)} dos {Inteiro(roundsPorPartida)} rounds de uma partida sua."),
            "hs" => new Explicacao(
                n.Id,
                n.Nome,
                "HS% é a parte dos tiros certeiros que pega na cabeça. Tiro que erra não conta. O HS% geral soma todas as armas; o de uma arma só, como no Tracker, conta os tiros em quem você matou com ela.",
                $"Com {valor}, de cada 10 tiros que você acerta, {CercaDe(n.Valor / 10)} {(Arredondar(n.Valor / 10) == 1 ? "é" : "são")} na cabeça."),
            "fb" => new Explicacao(
                n.Id,
                n.Nome,
                "FB, de first blood, é a primeira kill do round. Quem faz deixa o time com um a mais.",
                $"Com {valor} por partida, {EmQuantosRounds(n.Valor, roundsPorPartida, "a primeira kill é sua")}."),
            "fd" => new Explicacao(
                n.Id,
                n.Nome,
                "FD, de first death, é a primeira morte do round. Quem toma deixa o time com um a menos. Aqui, quanto menos, melhor.",
                $"Com {valor} por partida, {EmQuantosRounds(n.Valor, roundsPorPartida, "o primeiro a morrer é você")}."),
            "trades" => new Explicacao(
                n.Id,
                n.Nome,
                "Trade é matar, em até 5 segundos, quem acabou de matar um aliado. Contam as mortes de aliado a até 20 metros de você.",
                $"Com {valor}, de cada 10 dessas mortes você faz o trade em {CercaDe(n.Valor / 10)}."),
            _ => throw new ArgumentOutOfRangeException(nameof(n), n.Id, "Número sem explicação."),
        };
    }

    private static Explicacao DoSaldo(Banca banca)
    {
        var diferenca = banca.Comparar(Metricas.Saldo, Recorte.Geral, Regua.Partida)?.Diferenca * banca.Fator(Metricas.Saldo) ?? 0;
        return new Explicacao(
            Saldo,
            "Saldo",
            "Cada kill sua aumenta a chance de o time vencer o round, e a sua morte diminui. O saldo soma essas mudanças e compara com os outros nove. Ele sai em rounds para dar o tamanho, mas é conta de chance: não são rounds que apareceram no placar.",
            $"Somando tudo o que você jogou, você rende {Escala.Rounds(diferenca)} {(diferenca < 0 ? "a menos" : "a mais")} que os outros nove a cada 10 partidas.");
    }

    private static Explicacao DaCerteza(Ponto? primeiro) => new(
        Certeza,
        "Certeza",
        "Antes de dizer algo, testamos se não é sorte, se não é o agente e se repete na metade antiga e na nova das suas partidas. Certeza alta passou em todos os testes. Média não fechou algum. Baixa ainda pode ser sorte: é só para ficar de olho.",
        primeiro is null
            ? "Nenhum ponto seu passou nos testes ainda."
            : $"“{primeiro.Titulo}” passou em {primeiro.Tentativas.Count(t => t.Resistiu)} de {primeiro.Tentativas.Count} testes: certeza {NomeDa(primeiro.Certeza)}.");

    private static Explicacao DaSessao(Historico historico)
    {
        var primeiras = historico.Partidas.Count(p => p.PosicaoNaSessao == 1);
        return new Explicacao(
            Sessao,
            "Sessão",
            "Sessão é uma sequência de partidas sem parar por 1 hora ou mais. O site só busca ranked: DM ou unrated antes não contam.",
            $"Das suas {historico.Partidas.Count} ranked, {primeiras} {(primeiras == 1 ? "abriu" : "abriram")} uma sessão.");
    }

    private static string ComparadoAUmInimigo(double dano) => dano switch
    {
        < VidaSemColete => "menos que um inimigo sem colete",
        < VidaComColete - 10 => "mais que um inimigo sem colete, menos que um com o colete cheio",
        < VidaComColete - 3 => "quase um inimigo com o colete cheio",
        < VidaComColete + 3 => "um inimigo com o colete cheio",
        < VidaComColete + 30 => "pouco mais que um inimigo com o colete cheio",
        _ => "bem mais que um inimigo com o colete cheio",
    };

    private static string NomeDa(Certeza certeza) => certeza switch
    {
        Conselhos.Certeza.Alta => "alta",
        Conselhos.Certeza.Media => "média",
        _ => "baixa",
    };

    private static double Arredondar(double valor) => Math.Round(valor, MidpointRounding.AwayFromZero);

    private static string Inteiro(double valor) => Escala.Numero(valor, 0);

    private static string CercaDe(double quantos) => $"cerca de {Inteiro(quantos)}";

    private static string EmQuantosRounds(double porPartida, double roundsPorPartida, string oQue) => Arredondar(porPartida * 10) == 0
        ? $"quase nunca {oQue}"
        : Arredondar(roundsPorPartida / porPartida) is var rounds && rounds <= 1 ? $"em quase todo round {oQue}"
        : $"{oQue} em cerca de 1 a cada {Inteiro(rounds)} rounds";
}
