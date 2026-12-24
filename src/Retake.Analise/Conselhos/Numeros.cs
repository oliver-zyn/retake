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
        ("fb", "FB por partida", "A primeira kill do round é sua.", Metricas.FirstBlood, true, UnidadeNaTela.PorPartida),
        ("fd", "FD por partida", "A primeira morte do round é a sua. Menos é melhor.", Metricas.FirstDeath, false, UnidadeNaTela.PorPartida),
        ("trades", "Trades feitos", "Você mata quem acabou de matar um aliado perto.", Metricas.TradeFeito, true, UnidadeNaTela.Porcento),
    ];

    public static IReadOnlyList<Numero> Montar(Avaliador avaliador, Banca banca)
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

        return [.. Todos.Where(n => avaliacoes.ContainsKey(n.Id)).Select(n => Montar(avaliacoes[n.Id], n.Significado, n.Unidade, Fator(n.Unidade, banca)))];
    }

    /// <summary>
    /// Os das últimas partidas, cada um ao lado do que ele é em todas. Só diz que mudou quando a margem da diferença fica de um
    /// lado do zero e a diferença aparece no número escrito.
    /// </summary>
    /// <param name="avaliador">O das últimas partidas.</param>
    /// <param name="ultimas">A banca das últimas partidas.</param>
    /// <param name="todas">A banca de todas.</param>
    /// <param name="quantas">Quantas são as últimas.</param>
    public static IReadOnlyList<Numero> MontarAoLadoDeSempre(Avaliador avaliador, Banca ultimas, Banca todas, int quantas) =>
    [
        .. Montar(avaliador, ultimas).Select(n => n with { Sempre = Comparar(n, Todos.Single(t => t.Id == n.Id).Metrica, ultimas, todas, quantas) }),
    ];

    /// <summary>Os que têm amostra em todas as partidas, mas não nas últimas.</summary>
    public static string? QueFaltam(IReadOnlyList<Numero> nasUltimas, IReadOnlyList<Numero> emTodas)
    {
        string[] faltam = [.. emTodas.Where(n => nasUltimas.All(u => u.Id != n.Id)).Select(n => n.Nome)];
        return faltam.Length == 0 ? null : $"Faltam partidas para dizer: {Escala.Lista(faltam)}.";
    }

    private static Sempre? Comparar(Numero numero, Metrica metrica, Banca ultimas, Banca todas, int quantas)
    {
        if (todas.CompararAsUltimas(quantas, metrica) is not { Margem: { } crua } comparacao)
            return null;

        var antigas = todas.Historico.Partidas.Count - quantas;
        var margem = crua.Vezes(Fator(numero.Unidade, ultimas));
        var deTodas = comparacao.Referencia * Fator(numero.Unidade, todas);

        // Por partida, o tamanho das partidas também mexe no número: quem mudou só por isso não melhorou nem piorou
        var escrita = numero.Unidade.Arredondar(numero.Valor) - numero.Unidade.Arredondar(deTodas);
        var aoContrario = escrita != 0 && escrita > 0 != comparacao.Diferenca > 0;
        var aparece = escrita != 0 && !aoContrario;
        var mudou = antigas >= Banca.MinimoDePartidas && margem.SeparaDoAcaso && aparece;
        var sinal = !mudou ? Sinal.Igual : margem.De > 0 == numero.MaiorEMelhor ? Sinal.Forte : Sinal.Fraco;
        return new Sempre(
            deTodas,
            sinal,
            Vereditos.DeSempre(sinal),
            antigas < Banca.MinimoDePartidas
                ? $"Só {(antigas == 1 ? "1 partida fica" : $"{antigas} partidas ficam")} de fora destas {quantas}: é pouco para ver mudança."
                : (margem.SeparaDoAcaso, aoContrario, aparece) switch
                {
                    (true, true, _) =>
                        $"O número mudou porque as partidas tiveram outro tamanho. Por round, você não {(escrita > 0 == numero.MaiorEMelhor ? "melhorou" : "piorou")}.",
                    (true, _, false) => "A diferença para o de sempre é pequena demais para aparecer no número.",
                    _ => Vereditos.DetalheDeSempre(sinal, margem, numero.Unidade),
                });
    }

    private static double Fator(UnidadeNaTela unidade, Banca banca) =>
        unidade == UnidadeNaTela.PorPartida ? banca.Custos.RoundsPorPartida : unidade.Fator();

    private static Numero Montar(Avaliacao a, string significado, UnidadeNaTela unidade, double fator) => new(
        a.Candidato.Id,
        a.Candidato.Nome,
        significado,
        a.Comparacao.Jogador * fator,
        a.Comparacao.Referencia * fator,
        a.Margem.Vezes(fator),
        a.Candidato.MaiorEMelhor,
        a.Sinal,
        Vereditos.De(a.Sinal, a.Margem, a.Candidato.MaiorEMelhor),
        Vereditos.Detalhe(a.Sinal, a.Margem.Vezes(fator), unidade),
        unidade,
        null);
}
