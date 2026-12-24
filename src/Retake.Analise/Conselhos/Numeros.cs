namespace Retake.Analise.Conselhos;

/// <summary>Os números principais, contra os outros nove da partida. Passam pelas mesmas tentativas dos conselhos.</summary>
internal static class Numeros
{
    private static readonly IReadOnlyList<(string Id, string Nome, Metrica Metrica, bool MaiorEMelhor, UnidadeNaTela Unidade)> Todos =
    [
        ("adr", "ADR", Metricas.Adr, true, UnidadeNaTela.Inteiro),
        ("acs", "ACS", Metricas.Acs, true, UnidadeNaTela.Inteiro),
        ("kd", "K/D", Metricas.KillsPorMorte, true, UnidadeNaTela.Razao),
        ("kast", "KAST", Metricas.Kast, true, UnidadeNaTela.Porcento),
        ("hs", "HS%", Metricas.Headshots, true, UnidadeNaTela.Porcento),
        ("fb", "FB por round", Metricas.FirstBlood, true, UnidadeNaTela.PorRound),
        ("fd", "FD por round", Metricas.FirstDeath, false, UnidadeNaTela.PorRound),
        ("trades", "Trades feitos", Metricas.TradeFeito, true, UnidadeNaTela.Porcento),
    ];

    public static IReadOnlyList<Numero> Montar(Avaliador avaliador)
    {
        var avaliacoes = avaliador
            .Avaliar(Todos.Select(n => new Candidato
            {
                Id = n.Id,
                Nome = n.Nome,
                Historia = n.Id,
                Metrica = n.Metrica,
                Regua = Regua.Partida,
                MaiorEMelhor = n.MaiorEMelhor,
                Peso = _ => 0,
            }))
            .ToDictionary(a => a.Candidato.Id);

        return [.. Todos.Where(n => avaliacoes.ContainsKey(n.Id)).Select(n => Montar(avaliacoes[n.Id], n.Unidade))];
    }

    private static Numero Montar(Avaliacao a, UnidadeNaTela unidade) => new(
        a.Candidato.Id,
        a.Candidato.Nome,
        a.Comparacao.Jogador * unidade.Fator(),
        a.Comparacao.Referencia * unidade.Fator(),
        a.Margem.Vezes(unidade.Fator()),
        a.Candidato.MaiorEMelhor,
        a.Sinal,
        a.Certeza ?? Certeza.Baixa,
        unidade);
}
