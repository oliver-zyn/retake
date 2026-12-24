namespace Retake.Analise.Conselhos;

/// <summary>Os gráficos que um candidato pode declarar. Todos mostram diferença, com o zero como régua.</summary>
internal static class Graficos
{
    /// <summary>Quanto ele fez além dos outros nove, recorte a recorte.</summary>
    /// <param name="titulo">O que o gráfico mede.</param>
    /// <param name="recortes">Um para cada barra.</param>
    /// <param name="doMaiorParaOMenor">Para recortes sem ordem própria, como os agentes. A sessão fica na ordem do jogo.</param>
    public static Func<Banca, Candidato, Grafico?> Vantagem(
        string titulo, IEnumerable<Recorte> recortes, bool doMaiorParaOMenor = false) =>
        (banca, candidato) => Montar(
            titulo,
            "Rounds a mais ou a menos que os outros nove da partida, a cada 10 partidas de cada tipo.",
            candidato,
            recortes.Select(r => (r.Nome, candidato.Metrica, r, banca.Vantagem(candidato.Metrica, r))),
            banca,
            doMaiorParaOMenor);

    /// <summary>A mesma métrica em vários recortes, na régua do candidato.</summary>
    public static Func<Banca, Candidato, Grafico?> Diferenca(
        string titulo, Metrica metrica, IEnumerable<(string Rotulo, Recorte Recorte)> barras) =>
        Diferenca(titulo, [.. barras.Select(b => (b.Rotulo, metrica, b.Recorte))]);

    /// <summary>Várias medidas, na régua do candidato.</summary>
    public static Func<Banca, Candidato, Grafico?> Diferenca(
        string titulo, IReadOnlyList<(string Rotulo, Metrica Metrica, Recorte Recorte)> barras) =>
        (banca, candidato) => Montar(
            titulo,
            $"Pontos acima ou abaixo {DeQuem(banca.ReguaPara(candidato))}.",
            candidato,
            barras.Select(b => (b.Rotulo, b.Metrica, b.Recorte,
                banca.Comparar(b.Metrica, b.Recorte, banca.ReguaPara(candidato with { Metrica = b.Metrica })))),
            banca);

    private static Grafico? Montar(
        string titulo,
        string legenda,
        Candidato candidato,
        IEnumerable<(string Rotulo, Metrica Metrica, Recorte Recorte, Comparacao? Comparacao)> barras,
        Banca banca,
        bool doMaiorParaOMenor = false)
    {
        var unidade = candidato.Metrica.Unidade.NaTela();
        var prontas = new List<Barra>();
        foreach (var (rotulo, metrica, recorte, comparacao) in barras)
        {
            // Sem margem, a barra pareceria mais certa que as outras
            if (comparacao is not { Margem: { } margem })
                continue;

            var fator = banca.Fator(metrica);
            prontas.Add(new Barra(
                rotulo,
                comparacao.Diferenca * fator,
                margem.Vezes(fator),
                banca.PartidasCom(metrica, recorte).Length,
                Destaque: metrica == candidato.Metrica && recorte == candidato.Recorte));
        }

        if (doMaiorParaOMenor)
            prontas = [.. prontas.OrderByDescending(b => b.Valor)];

        return prontas.Count < 2 ? null : new Grafico(titulo, legenda, unidade, prontas);
    }

    private static string DeQuem(Regua regua) => regua switch
    {
        Regua.Agente => "de quem joga com os mesmos agentes",
        Regua.MesmoElo => "de quem estava no mesmo elo",
        _ => "dos outros nove da partida",
    };
}
