namespace Retake.Analise.Conselhos;

/// <summary>
/// Com que arma ele ganha mais duelos. Só para ler: não entra na ordem do que consertar. A escolha é só entre Vandal e Phantom,
/// que custam o mesmo e servem para o mesmo; as outras aparecem para dar a medida.
/// </summary>
internal static class EscolhaDeArma
{
    /// <summary>Com cem duelos, a taxa fica a menos de dez pontos da verdadeira em 95% das vezes. Está medido no README.</summary>
    public const int MinimoDeDuelos = 100;

    /// <param name="banca">De onde saem os duelos.</param>
    /// <param name="mira">Quem tem HS% entra na lista também com poucos duelos: cada arma aparece uma vez só, com tudo dela.</param>
    public static MelhorArma Montar(Banca banca, Mira mira)
    {
        ArmaNoDuelo[] armas =
        [
            .. Armas.DeDuelo
                .Select(arma => Medir(banca, arma))
                .Where(a => a.Taxa is not null || a.Arma is Armas.Vandal or Armas.Phantom || mira.Armas.Any(m => m.Arma == a.Arma))
                .OrderByDescending(a => a.Duelos),
        ];

        var vandal = armas.Single(a => a.Arma == Armas.Vandal);
        var phantom = armas.Single(a => a.Arma == Armas.Phantom);
        if (vandal.Taxa is null || phantom.Taxa is null
            || banca.CompararEntreSi(Metricas.DuelosPorArma[Armas.Vandal], Metricas.DuelosPorArma[Armas.Phantom])
                is not { Margem: { } margem } comparacao)
        {
            return new MelhorArma(
                "Ainda não dá para dizer",
                $"Com menos de {MinimoDeDuelos} duelos, a sorte pesa mais que a arma. Contra arma forte, você tem "
                + $"{Escala.Numero(vandal.Duelos, 0)} com a Vandal e {Escala.Numero(phantom.Duelos, 0)} com a Phantom.",
                null,
                armas,
                null);
        }

        var taxas = $"você ganha {Porcento(vandal.Taxa.Value)} dos duelos com a Vandal e {Porcento(phantom.Taxa.Value)} com a Phantom";
        if (!margem.SeparaDoAcaso)
        {
            return new MelhorArma(
                "Tanto faz: escolha a que você gosta",
                $"Contra arma forte, {taxas}. A diferença pode ser acaso.",
                null,
                armas,
                $"A Vandal menos a Phantom fica entre {Pontos(margem.De)} e {Pontos(margem.Ate)} pontos. Como o zero está no meio, nenhuma das duas está na frente.");
        }

        var melhor = comparacao.Diferenca > 0 ? Armas.Vandal : Armas.Phantom;
        return new MelhorArma(
            $"Jogue de {melhor}",
            $"Contra arma forte, {taxas}.",
            melhor,
            armas,
            $"A Vandal menos a Phantom fica entre {Pontos(margem.De)} e {Pontos(margem.Ate)} pontos. O zero fica de fora, e por isso dá para escolher.");
    }

    private static ArmaNoDuelo Medir(Banca banca, string arma)
    {
        var serie = banca.Serie(Metricas.DuelosPorArma[arma], Recorte.Geral);
        var dele = Somar(serie?.Jogador);
        var outros = Somar(serie?.Outros);
        return dele.Amostra < MinimoDeDuelos
            ? new ArmaNoDuelo(arma, (int)dele.Amostra, null, null)
            : new ArmaNoDuelo(arma, (int)dele.Amostra, 100 * dele.Valor, outros.Amostra < MinimoDeDuelos ? null : 100 * outros.Valor);
    }

    private static Razao Somar(Razao[]? porPartida) =>
        (porPartida ?? []).Aggregate(Razao.SemAmostra, (soma, r) => soma + r);

    private static string Porcento(double taxa) => Escala.Numero(taxa, 0) + "%";

    private static string Pontos(double diferenca)
    {
        var texto = Escala.Numero(100 * diferenca, 1);
        return 100 * diferenca >= 0.05 ? "+" + texto : texto;
    }
}
