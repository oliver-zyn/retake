namespace Retake.Analise.Conselhos;

/// <summary>Outros números que podem reforçar um achado. Os que apontam para o outro lado não aparecem.</summary>
internal static class Apoios
{
    private const string Ressalva = " Sozinha, essa diferença ainda pode ser acaso.";

    public static Apoio? Vitorias(Banca banca, Avaliacao achado)
    {
        var recorte = achado.Candidato.Recorte;
        if (banca.CompararPartidas(p => p.Venceu, recorte) is not { } vitorias || !MesmoLado(achado, vitorias.Diferenca))
            return null;

        var (dentro, fora) = (vitorias.AmostraDoJogador, vitorias.AmostraDaReferencia);
        return new Apoio(
            $"Vitórias: {vitorias.Jogador * dentro:0} em {dentro} partidas, contra {vitorias.Referencia * fora:0} em {fora}."
            + RessalvaDe(vitorias),
            100 * vitorias.Jogador,
            100 * vitorias.Referencia,
            achado.RotuloDoValor,
            achado.RotuloDaReferencia,
            UnidadeNaTela.Porcento);
    }

    /// <summary>Por partida: por round, a diferença seria de centésimos.</summary>
    public static Apoio? KillsAMais(Banca banca, Avaliacao achado)
    {
        if (banca.Comparar(Metricas.Kills, achado.Candidato.Recorte, achado.Regua) is not { } kills || !MesmoLado(achado, kills.Diferenca))
            return null;

        var (dele, resto) = (kills.Jogador * banca.Custos.RoundsPorPartida, kills.Referencia * banca.Custos.RoundsPorPartida);
        var abaixo = Math.Min(UnidadeNaTela.PorPartida.Arredondar(dele), UnidadeNaTela.PorPartida.Arredondar(resto)) < 0;
        return new Apoio(
            $"Kills por partida acima da média dos outros nove{(abaixo ? "; com o sinal de menos, abaixo" : "")}." + RessalvaDe(kills),
            dele,
            resto,
            achado.RotuloDoValor,
            achado.RotuloDaReferencia,
            UnidadeNaTela.PorPartida);
    }

    /// <summary>Um candidato da mesma história, que por isso não vira outro ponto.</summary>
    public static Apoio DaMesmaHistoria(Avaliacao outro) => new(
        $"{outro.Candidato.Nome}: a mesma história." + RessalvaDe(outro.Comparacao),
        outro.Valor,
        outro.Referencia,
        outro.RotuloDoValor,
        outro.RotuloDaReferencia,
        outro.Unidade);

    private static bool MesmoLado(Avaliacao achado, double diferenca) => diferenca != 0 && diferenca > 0 == achado.Forte;

    private static string RessalvaDe(Comparacao comparacao) =>
        comparacao.Margem is { SeparaDoAcaso: true } ? "" : Ressalva;
}
