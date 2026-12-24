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

    public static Apoio? KillsAMais(Banca banca, Avaliacao achado) =>
        banca.Comparar(Metricas.Kills, achado.Candidato.Recorte, achado.Regua) is { } kills && MesmoLado(achado, kills.Diferenca)
            ? new Apoio(
                "Kills por round acima da média dos outros nove." + RessalvaDe(kills),
                kills.Jogador,
                kills.Referencia,
                achado.RotuloDoValor,
                achado.RotuloDaReferencia,
                UnidadeNaTela.PorRound)
            : null;

    /// <summary>Um candidato da mesma história, que por isso não vira outro ponto.</summary>
    public static Apoio DaMesmaHistoria(Avaliacao outro) => new(
        $"{outro.Candidato.Nome} aponta para o mesmo lado." + RessalvaDe(outro.Comparacao),
        outro.Valor,
        outro.Referencia,
        outro.RotuloDoValor,
        outro.RotuloDaReferencia,
        outro.Unidade);

    private static bool MesmoLado(Avaliacao achado, double diferenca) => diferenca != 0 && diferenca > 0 == achado.Forte;

    private static string RessalvaDe(Comparacao comparacao) =>
        comparacao.Margem is { SeparaDoAcaso: true } ? "" : Ressalva;
}
