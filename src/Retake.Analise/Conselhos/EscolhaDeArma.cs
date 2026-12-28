namespace Retake.Analise.Conselhos;

/// <summary>
/// Com que arma ele ganha mais duelos. Só para ler: não entra na ordem do que consertar. A escolha é só entre Vandal e Phantom,
/// que custam o mesmo e servem para o mesmo; as outras aparecem para dar a medida. Com essas duas, diz também se ele ganha
/// mais de perto ou de longe.
/// </summary>
internal static class EscolhaDeArma
{
    /// <summary>Com cem duelos, a taxa fica a menos de dez pontos da verdadeira em 95% das vezes. Está medido em docs/ALGORITMO.md.</summary>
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
                null,
                PorDistancia(banca));
        }

        var taxas = $"você ganha {Porcento(vandal.Taxa.Value)} dos duelos com a Vandal e {Porcento(phantom.Taxa.Value)} com a Phantom";
        if (!margem.SeparaDoAcaso)
        {
            return new MelhorArma(
                "Tanto faz: escolha a que você gosta",
                $"Contra arma forte, {taxas}. A diferença pode ser acaso.",
                null,
                armas,
                $"A Vandal menos a Phantom fica entre {Pontos(margem.De)} e {Pontos(margem.Ate)} pontos. Como o zero está no meio, nenhuma das duas está na frente.",
                PorDistancia(banca));
        }

        var melhor = comparacao.Diferenca > 0 ? Armas.Vandal : Armas.Phantom;
        return new MelhorArma(
            $"Jogue de {melhor}",
            $"Contra arma forte, {taxas}.",
            melhor,
            armas,
            $"A Vandal menos a Phantom fica entre {Pontos(margem.De)} e {Pontos(margem.Ate)} pontos. O zero fica de fora, e por isso dá para escolher.",
            PorDistancia(banca));
    }

    /// <summary>Os duelos de Vandal e Phantom dele, de perto e de longe. Nulo sem o mínimo em cada distância.</summary>
    public static (Razao Perto, Razao Longe)? DuelosDeRifle(Historico historico)
    {
        var perto = Somar(historico.SerieDe(Metricas.RiflePerto, Recorte.Geral)?.Jogador);
        var longe = Somar(historico.SerieDe(Metricas.RifleLonge, Recorte.Geral)?.Jogador);
        return perto.Amostra >= MinimoDeDuelos && longe.Amostra >= MinimoDeDuelos ? (perto, longe) : null;
    }

    private static DueloPorDistancia? PorDistancia(Banca banca)
    {
        if (DuelosDeRifle(banca.Historico) is not { } duelos
            || banca.CompararEntreSi(Metricas.RiflePerto, Metricas.RifleLonge) is not { Margem: { } margem } comparacao)
        {
            return null;
        }

        var (perto, longe) = (Porcento(100 * duelos.Perto.Valor), Porcento(100 * duelos.Longe.Valor));
        return new DueloPorDistancia(
            !margem.SeparaDoAcaso
                ? $"Você ganha {perto} dos duelos de perto, até 10 m, e {longe} de longe, a mais de 25 m. A diferença pode ser acaso."
                : comparacao.Diferenca > 0
                    ? $"Você ganha mais duelos de perto: {perto} até 10 m, contra {longe} de longe, a mais de 25 m."
                    : $"Você ganha mais duelos de longe: {longe} a mais de 25 m, contra {perto} de perto, até 10 m.",
            !margem.SeparaDoAcaso
                ? $"De rifle, {perto} de perto e {longe} de longe: pode ser acaso."
                : comparacao.Diferenca > 0
                    ? $"De rifle, você ganha mais de perto: {perto}, contra {longe} de longe."
                    : $"De rifle, você ganha mais de longe: {longe}, contra {perto} de perto.",
            "Na distância só entram duelos em que os dois estavam de Vandal ou Phantom: "
            + $"{Escala.Numero(duelos.Perto.Amostra, 0)} de perto e {Escala.Numero(duelos.Longe.Amostra, 0)} de longe. "
            + $"De perto menos de longe fica entre {Pontos(margem.De)} e {Pontos(margem.Ate)} pontos.");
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
