namespace Retake.Analise.Conselhos;

/// <summary>Os gráficos que um candidato pode declarar. Mostram a diferença, com o zero como régua, ou os dois números dela.</summary>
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

    /// <summary>Várias taxas dele, cada uma ao lado da dos outros nove da partida.</summary>
    public static Func<Banca, Candidato, Grafico?> DuasTaxas(
        string titulo, string legenda, IReadOnlyList<(string Rotulo, Metrica Metrica)> barras) =>
        (banca, candidato) => Montar(
            titulo,
            legenda,
            candidato,
            barras.Select(b => (b.Rotulo, b.Metrica, Recorte.Geral, banca.Comparar(b.Metrica, Recorte.Geral, Regua.Partida))),
            banca,
            comTaxas: true);

    private static Grafico? Montar(
        string titulo,
        string legenda,
        Candidato candidato,
        IEnumerable<(string Rotulo, Metrica Metrica, Recorte Recorte, Comparacao? Comparacao)> barras,
        Banca banca,
        bool doMaiorParaOMenor = false,
        bool comTaxas = false)
    {
        var unidade = candidato.Metrica.Unidade.NaTela();
        var prontas = new List<Barra>();
        foreach (var (rotulo, metrica, recorte, comparacao) in barras)
        {
            // Sem margem, a barra pareceria mais certa que as outras
            if (comparacao is not { Margem: { } margem })
                continue;

            var fator = banca.Fator(metrica);
            var taxas = comTaxas ? new Taxas(comparacao.Jogador * fator, comparacao.Referencia * fator) : null;
            prontas.Add(new Barra(
                rotulo,
                // Ao lado das taxas, a diferença é a dos números escritos, para a conta de quem lê fechar
                taxas is null ? comparacao.Diferenca * fator : unidade.Arredondar(taxas.Voce) - unidade.Arredondar(taxas.Outros),
                margem.Vezes(fator),
                banca.PartidasCom(metrica, recorte).Length,
                Destaque: metrica == candidato.Metrica && recorte == candidato.Recorte,
                taxas));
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
