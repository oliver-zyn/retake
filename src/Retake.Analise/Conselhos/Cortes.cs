namespace Retake.Analise.Conselhos;

/// <summary>
/// Os números das últimas partidas, ao lado dos de todas. Passam pelas mesmas contas e pelos mesmos mínimos. Os conselhos não:
/// eles precisam de muitas partidas para separar defeito de acaso.
/// </summary>
internal static class Cortes
{
    /// <summary>Quantas partidas cada corte olha.</summary>
    private static readonly int[] Tamanhos = [100, 50, 20];

    /// <param name="banca">A de todas as partidas.</param>
    /// <param name="fase">Sem conselhos, a nota fala dos pontos fortes.</param>
    /// <param name="numeros">Os de todas.</param>
    /// <param name="mira">A de todas.</param>
    /// <param name="mapas">Os de todas.</param>
    public static Filtro Montar(Banca banca, Fase fase, IReadOnlyList<Numero> numeros, Mira mira, Mapas mapas) => new(
        "O filtro de partidas vale para os números, as armas e os mapas. "
        + $"{(fase == Fase.Completo ? "Os conselhos" : "Os pontos fortes")} usam sempre todas as suas partidas.",
        [
            .. Tamanhos
                .Where(quantas => quantas < banca.Historico.Partidas.Count)
                .Select(quantas => Montar(banca, quantas, numeros, mira, mapas)),
        ]);

    private static Corte Montar(Banca todas, int quantas, IReadOnlyList<Numero> numerosDeTodas, Mira miraDeTodas, Mapas mapasDeTodas)
    {
        var historico = todas.Historico.Ultimas(quantas);
        var banca = new Banca(historico, todas.Fuso);
        var avaliador = new Avaliador(banca);
        var numeros = Numeros.MontarAoLadoDeSempre(avaliador, banca, todas, quantas);
        var mira = Resumos.DaMira(
            historico, avaliador.Avaliar(Candidatos.Para(historico), c => Metricas.HeadshotsPorArma.Values.Contains(c.Metrica)));
        var mapas = Resumos.DosMapas(historico);

        return new Corte
        {
            Partidas = quantas,
            Amostra = Resumos.DaAmostra(historico, todas.Fuso),
            Resumo = OQueMudou(numeros, quantas, todas.Historico.Partidas.Count - quantas),
            Numeros = numeros,
            NumerosQueFaltam = Numeros.QueFaltam(numeros, numerosDeTodas),
            MelhorArma = EscolhaDeArma.Montar(banca, mira),
            Mira = mira with { Faltam = ArmasQueFaltam(mira, miraDeTodas) },
            Mapas = mapas with
            {
                Faltam = mapas.Melhor is null && mapasDeTodas.Melhor is not null && !TemDoisJulgados(mapas)
                    ? $"Para dizer o melhor e o pior mapa, faltam partidas: são precisas {Resumos.MinimoNoMapa} em pelo menos dois mapas."
                    : null,
            },
            Explicacoes = [.. Explicacoes.DosNumeros(numeros, banca)],
        };
    }

    internal static string OQueMudou(IReadOnlyList<Numero> numeros, int quantas, int antigas)
    {
        if (antigas < Banca.MinimoDePartidas)
            return $"Estas {quantas} são quase todas as suas partidas: ainda não dá para ver mudança.";

        string[] melhoraram = [.. numeros.Where(n => n.Sempre?.Sinal == Sinal.Forte).Select(n => n.Nome)];
        string[] pioraram = [.. numeros.Where(n => n.Sempre?.Sinal == Sinal.Fraco).Select(n => n.Nome)];
        if (melhoraram.Length + pioraram.Length == 0)
            return "Tudo igual ao de sempre: as diferenças que aparecem podem ser só oscilação.";

        var resto = melhoraram.Length + pioraram.Length < numeros.Count ? " O resto está igual ao de sempre." : "";
        // Com oito números, um ou outro passa da margem por sorte mesmo quando nada mudou
        var cautela = melhoraram.Length + pioraram.Length == 1 ? " Um número só que mudou ainda pode ser acaso." : "";
        return (Frase("Melhorou", melhoraram) + Frase("Piorou", pioraram)).TrimEnd() + resto + cautela;

        static string Frase(string verbo, string[] nomes) => nomes.Length == 0 ? "" : $"{verbo}: {Escala.Lista(nomes)}. ";
    }

    private static string? ArmasQueFaltam(Mira mira, Mira deTodas)
    {
        string[] faltam = [.. deTodas.Armas.Select(a => a.Arma).Except(mira.Armas.Select(a => a.Arma))];
        return faltam.Length == 0
            ? null
            : $"Sem HS% de {Escala.Lista(faltam)}: faltam partidas. São precisas {Banca.MinimoDePartidas} com kill de cada arma.";
    }

    private static bool TemDoisJulgados(Mapas mapas) =>
        mapas.Lista.Count(m => m.Vitorias + m.Derrotas + m.Empates >= Resumos.MinimoNoMapa) >= 2;
}
