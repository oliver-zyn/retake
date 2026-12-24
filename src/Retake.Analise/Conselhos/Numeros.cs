namespace Retake.Analise.Conselhos;

/// <summary>Os números principais, contra os outros nove da partida. Passam pelas mesmas tentativas dos conselhos.</summary>
internal static class Numeros
{
    private static readonly IReadOnlyList<(string Id, string Nome, string Significado, Metrica Metrica, bool MaiorEMelhor, UnidadeNaTela Unidade)> Todos =
    [
        ("adr", "ADR", "Dano que você causa por round.", Metricas.Adr, true, UnidadeNaTela.Inteiro),
        ("acs", "ACS", "Pontos de combate do placar, por round.", Metricas.Acs, true, UnidadeNaTela.Inteiro),
        ("kd", "K/D", "Kills para cada morte sua.", Metricas.KillsPorMorte, true, UnidadeNaTela.Razao),
        ("kast", "KAST", "Rounds em que você ajudou de algum jeito.", Metricas.Kast, true, UnidadeNaTela.Porcento),
        ("hs", "HS%", "Tiros certeiros que pegam na cabeça.", Metricas.Headshots, true, UnidadeNaTela.Porcento),
        ("fb", "FB por round", "A primeira kill do round é sua.", Metricas.FirstBlood, true, UnidadeNaTela.PorRound),
        ("fd", "FD por round", "A primeira morte do round é a sua. Menos é melhor.", Metricas.FirstDeath, false, UnidadeNaTela.PorRound),
        ("trades", "Trades feitos", "Você mata quem acabou de matar um aliado perto.", Metricas.TradeFeito, true, UnidadeNaTela.Porcento),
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

        return [.. Todos.Where(n => avaliacoes.ContainsKey(n.Id)).Select(n => Montar(avaliacoes[n.Id], n.Significado, n.Unidade))];
    }

    private static Numero Montar(Avaliacao a, string significado, UnidadeNaTela unidade) => new(
        a.Candidato.Id,
        a.Candidato.Nome,
        significado,
        a.Comparacao.Jogador * unidade.Fator(),
        a.Comparacao.Referencia * unidade.Fator(),
        a.Margem.Vezes(unidade.Fator()),
        a.Candidato.MaiorEMelhor,
        a.Sinal,
        Vereditos.De(a.Sinal, a.Candidato.MaiorEMelhor),
        Vereditos.Detalhe(a.Sinal, a.Margem.Vezes(unidade.Fator()), unidade),
        unidade);
}
