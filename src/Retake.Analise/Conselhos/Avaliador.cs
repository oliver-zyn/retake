namespace Retake.Analise.Conselhos;

/// <summary>Mede os candidatos, tenta derrubar cada um e diz com que certeza os que ficaram podem ser ditos.</summary>
internal sealed class Avaliador(Banca banca)
{
    /// <param name="candidatos">Todos contam no desconto por ter procurado muito.</param>
    /// <param name="interessa">Quais julgar, que é a parte demorada. Sem ele, todos.</param>
    /// <returns>Só os que têm amostra para julgar, inclusive os que caíram.</returns>
    public IReadOnlyList<Avaliacao> Avaliar(IEnumerable<Candidato> candidatos, Func<Candidato, bool>? interessa = null)
    {
        var medidos = candidatos.Where(banca.TemAmostra).AsParallel().AsOrdered().Select(Medir).OfType<Avaliacao>().ToArray();
        return
        [
            .. medidos
                .Where(a => interessa is null || interessa(a.Candidato))
                .AsParallel()
                .AsOrdered()
                .Select(a => Julgar(a with { Testados = medidos.Length })),
        ];
    }

    private Avaliacao? Medir(Candidato candidato)
    {
        var regua = banca.ReguaPara(candidato);
        if (banca.Comparar(candidato.Metrica, candidato.Recorte, regua, candidato.Contra) is not { Margem: { } margem } comparacao)
            return null;

        return new Avaliacao
        {
            Candidato = candidato,
            Regua = regua,
            Comparacao = comparacao,
            Margem = margem,
            Fator = banca.Fator(candidato.Metrica),
            Partidas = banca.PartidasCom(candidato.Metrica, candidato.Recorte).Length,
            PartidasDoHistorico = banca.Historico.Partidas.Count,
            Testados = 0,
        };
    }

    private Avaliacao Julgar(Avaliacao avaliacao)
    {
        if (!avaliacao.Margem.SeparaDoAcaso)
            return avaliacao;

        var tentativas = new List<ResultadoDaTentativa>();
        Tentativa[] todas =
        [
            Conselhos.Tentativas.Metades,
            Conselhos.Tentativas.MesmoAgente,
            .. avaliacao.Candidato.OutrasTentativas,
            Conselhos.Tentativas.Sorte,
        ];

        foreach (var tentar in todas)
        {
            var resultado = tentar(banca, avaliacao);
            tentativas.Add(resultado);
            if (resultado.Desfecho == Desfecho.Derrubou)
                return avaliacao with { Tentativas = tentativas };
        }

        return avaliacao with
        {
            Tentativas = tentativas,
            Certeza = CertezaDe(tentativas),
            Custo = banca.Custos.RoundsEmDezPartidas * Math.Abs(avaliacao.Diferenca) * avaliacao.Candidato.Peso(banca.Custos),
        };
    }

    /// <summary>
    /// Alta se resistiu a tudo; média se alguma não fechou. Com chance de sorte acima do teto da média, só merece atenção
    /// quando nenhuma outra tentativa deixou dúvida.
    /// </summary>
    private static Certeza? CertezaDe(List<ResultadoDaTentativa> tentativas)
    {
        var abertas = tentativas.Where(t => t.Desfecho != Desfecho.Resistiu).Select(t => t.Desfecho).ToArray();
        return abertas switch
        {
            [] => Certeza.Alta,
            [Desfecho.QuaseCaiu] => Certeza.Baixa,
            _ when abertas.Contains(Desfecho.QuaseCaiu) => null,
            _ => Certeza.Media,
        };
    }
}
