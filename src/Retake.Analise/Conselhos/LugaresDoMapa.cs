using Retake.Analise.Lugares;

namespace Retake.Analise.Conselhos;

/// <summary>Os lugares em que o jogador morre fora do normal, com as frases e o desenho do mapa.</summary>
internal static class LugaresDoMapa
{
    private const int Maximo = 2;

    private const string Site = " Site";

    public static IReadOnlyList<LugarParaRever> Montar(Historico historico)
    {
        var contagem = new Contagem(historico.Partidas);
        return [.. new Procura(historico.Partidas, contagem).Achar().Take(Maximo).Select(a => Montar(a, historico, contagem))];
    }

    internal static LugarParaRever Montar(Achado achado, Historico historico, Contagem contagem)
    {
        var (mapa, lado, nome) = achado.Lugar;
        return new LugarParaRever(
            $"{mapa} {NomeDo(lado)} {nome}".ToLowerInvariant().Replace(' ', '-'),
            $"{nome}, {NoLado(lado)} da {mapa}",
            $"{mapa}, {NomeDo(lado)}: cuidado no {nome}",
            Frase(achado),
            Curta(achado),
            achado.Certeza,
            Conselheiro.PorQueNaoMais(achado.Faltas),
            Rever(achado.Medida, lado),
            Desenhar(achado, historico, contagem));
    }

    internal static string Frase(Achado achado)
    {
        var (mapa, lado, nome) = achado.Lugar;
        var onde = $"{Maiuscula(NoLado(lado))} da {mapa}";
        var (dele, outros) = (Inteiro(achado.Jogador), Inteiro(achado.Outros));
        return achado.Medida switch
        {
            Medida.FirstDeath => $"{onde}, você é o first death no {nome} {QuantasVezesMais(achado)} que os outros: "
                + $"{dele}% das vezes em que o round abre com você ali, contra {outros}%.",
            Medida.SemTrade => $"{onde}, {dele}% das suas mortes no {nome} ficam sem trade. As dos outros ali, {outros}%.",
            _ => $"{onde}, você morre no {nome} {QuantasVezesMais(achado)} que os outros: a cada 100 kills com você ali, "
                + $"em {dele} quem morre é você. Com os outros ali, em {outros}.",
        };
    }

    /// <summary>Os casos dele, e quantos seriam com a taxa dos outros.</summary>
    internal static string Curta(Achado achado)
    {
        var (dele, casos) = (Escala.Numero(achado.Jogador.Soma, 0), Escala.Numero(achado.Jogador.Amostra, 0));
        var normal = $"O normal: {Escala.Numero(achado.Jogador.Amostra * achado.Outros.Valor, 0)}.";
        return achado.Medida switch
        {
            Medida.FirstDeath => $"Você é o FD em {dele} de {casos} rounds ali. {normal}",
            Medida.SemTrade => $"{dele} das suas {casos} mortes ali ficam sem trade. {normal}",
            _ => $"Em {dele} de {casos} kills ali, quem morre é você. {normal}",
        };
    }

    /// <summary>Em meias vezes: mais que isso a margem não garante.</summary>
    internal static string QuantasVezesMais(Achado achado) => Math.Round(2 * achado.Jogador.Valor / achado.Outros.Valor) switch
    {
        <= 2 => "mais",
        3 => "uma vez e meia mais",
        4 => "duas vezes mais",
        5 => "duas vezes e meia mais",
        6 => "três vezes mais",
        7 => "três vezes e meia mais",
        8 => "quatro vezes mais",
        _ => "mais de quatro vezes mais",
    };

    private static string Rever(Medida medida, Lado lado) => (medida, lado) switch
    {
        (Medida.FirstDeath, Lado.Ataque) =>
            "Reveja os rounds em que você abre por ali. Palpite: você entra antes da flash ou da smoke.",
        (Medida.FirstDeath, _) =>
            "Reveja o primeiro duelo dos rounds em que você fica ali. Palpite: é sempre o mesmo ângulo, e o ataque já chega mirando nele.",
        (Medida.SemTrade, Lado.Ataque) =>
            "Reveja onde estava o time quando você caiu ali. Palpite: você entra antes, e ninguém chega a tempo do trade.",
        (Medida.SemTrade, _) =>
            "Reveja onde estava o time quando você caiu ali. Palpite: você segura o lugar sozinho, longe de quem faria o trade.",
        (_, Lado.Ataque) =>
            "Reveja as suas mortes ali. Palpite: você passa por um ângulo que a defesa segura toda hora, ou para no aberto.",
        _ => "Reveja as suas mortes ali. Palpite: você continua no lugar depois de ser visto, em vez de recuar ou trocar de ângulo.",
    };

    private static DesenhoDoMapa Desenhar(Achado achado, Historico historico, Contagem contagem)
    {
        var (mapa, lado, nome) = achado.Lugar;
        var planta = new Planta(historico.Partidas
            .Where(p => p.Mapa == mapa)
            .SelectMany(p => p.Dados.Rounds)
            .SelectMany(r => r.Kills)
            .SelectMany(k => k.LocalDaVitima is { } local ? k.Posicoes.Values.Append(local) : k.Posicoes.Values));
        var mortes = contagem.MortesEm(mapa, lado).ToLookup(m => m.Lugar == nome && achado.Medida switch
        {
            Medida.FirstDeath => m.FirstDeath,
            Medida.SemTrade => m.SemTrade,
            _ => true,
        });

        NomeNoDesenho Nome(Callout callout, string texto)
        {
            var (x, y) = planta.Ponto(callout.Centro);
            return new NomeNoDesenho(texto, x, y);
        }

        var callouts = Callouts.De(mapa);
        var quais = achado.Medida switch
        {
            Medida.FirstDeath => "first deaths",
            Medida.SemTrade => "mortes sem trade",
            _ => "mortes",
        };
        return new DesenhoDoMapa(
            $"A {mapa} vista de cima, com as suas {mortes[true].Count()} {quais} no {nome} marcadas.",
            $"Em destaque, as suas {mortes[true].Count()} {quais} no {nome}. Os pontos menores são as suas outras mortes {NoLado(lado)}.",
            planta.Largura,
            planta.Altura,
            planta.Contorno(),
            planta.Pontos(mortes[true].Select(m => m.Onde)),
            planta.Pontos(mortes[false].Select(m => m.Onde)),
            Nome(callouts.Single(c => c.Nome == nome), nome),
            [.. callouts.Where(c => c.Nome.EndsWith(Site, StringComparison.Ordinal)).Select(c => Nome(c, c.Nome[..^Site.Length]))]);
    }

    private static int Inteiro(Razao razao) => (int)Math.Round(100 * razao.Valor, MidpointRounding.AwayFromZero);

    private static string NomeDo(Lado lado) => lado == Lado.Ataque ? "ataque" : "defesa";

    private static string NoLado(Lado lado) => lado == Lado.Ataque ? "no ataque" : "na defesa";

    private static string Maiuscula(string texto) => char.ToUpperInvariant(texto[0]) + texto[1..];
}
