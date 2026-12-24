namespace Retake.Analise.Conselhos;

/// <summary>Transforma um histórico no relatório: o que consertar primeiro, o que manter e os números.</summary>
public static class Conselheiro
{
    /// <summary>Com menos que isto não há relatório.</summary>
    public const int MinimoParaRelatorio = 20;

    /// <summary>Com menos que isto não há conselho, só números e pontos fortes que se sustentem.</summary>
    public const int MinimoParaConselhos = 100;

    private const int MaximoAConsertar = 3;
    private const int MaximoAManter = 4;

    /// <summary>A meta pede dois terços do caminho até a referência: dá para notar, sem exigir a perfeição.</summary>
    private const double ParteDoCaminho = 2 / 3.0;

    /// <summary>
    /// Custando menos que esta parte do que mais custa, a causa provável não explica a história: quem perde de longe por
    /// muito não perde por ter a mira um pouco baixa.
    /// </summary>
    private const double ParteQueACausaExplica = 0.5;

    /// <param name="historico">As partidas do jogador.</param>
    /// <param name="fuso">Onde ele joga. Decide as datas do relatório e a faixa de horário.</param>
    /// <exception cref="PoucasPartidasException">Há menos de <see cref="MinimoParaRelatorio"/> partidas.</exception>
    public static Relatorio Relatar(Historico historico, TimeZoneInfo fuso)
    {
        var partidas = historico.Partidas.Count;
        if (partidas < MinimoParaRelatorio)
            throw new PoucasPartidasException(partidas);

        var fase = partidas < MinimoParaConselhos ? Fase.Numeros : Fase.Completo;
        var banca = new Banca(historico, fuso);
        var avaliador = new Avaliador(banca);
        var avaliacoes = avaliador.Avaliar(Candidatos.Para(historico));
        var testados = avaliacoes.Count;
        if (fase == Fase.Completo)
            avaliacoes = SemReflexos(avaliacoes, banca.EReflexo);

        var consertar = fase == Fase.Completo ? EscolherOQueConsertar(avaliacoes) : [];
        var manter = EscolherOQueManter(avaliacoes, consertar, soCertezaAlta: fase == Fase.Numeros);
        var foraDosPontos = avaliacoes.Except(consertar).Except(manter).ToArray();
        var faltam = Math.Max(0, MinimoParaConselhos - partidas);

        return new Relatorio
        {
            Amostra = Resumos.DaAmostra(historico, fuso),
            Fase = fase,
            FaltamParaConselhos = faltam,
            Resumo = Resumos.EmDuasFrases(consertar, manter, avaliacoes, faltam, testados),
            Consertar = [.. consertar.Select(a => MontarConserto(a, foraDosPontos, banca))],
            Manter = [.. manter.Select(a => MontarElogio(a, foraDosPontos, banca))],
            Numeros = Numeros.Montar(avaliador),
            Mira = Resumos.DaMira(historico, avaliacoes),
            Mapas = Resumos.DosMapas(historico),
        };
    }

    /// <summary>
    /// Quem quase só joga com dois agentes vai mal com um porque vai bem com o outro: é um achado só, visto dos dois
    /// lados. Fica um.
    /// </summary>
    /// <param name="avaliacoes">Todas, inclusive as que caíram.</param>
    /// <param name="eReflexo">Se a primeira some quando se tiram as partidas da segunda.</param>
    internal static IReadOnlyList<Avaliacao> SemReflexos(
        IReadOnlyList<Avaliacao> avaliacoes, Func<Avaliacao, Avaliacao, bool> eReflexo)
    {
        var sobram = avaliacoes.ToList();
        foreach (var fraco in avaliacoes.Where(PodeConsertar))
        {
            foreach (var forte in avaliacoes.Where(PodeManter))
            {
                if (!sobram.Contains(fraco) || !sobram.Contains(forte))
                    continue;

                var (oFraco, oForte) = (eReflexo(fraco, forte), eReflexo(forte, fraco));
                if (oFraco && oForte)
                    sobram.Remove(forte.CustoPesado > fraco.CustoPesado ? fraco : forte);
                else if (oFraco)
                    sobram.Remove(fraco);
                else if (oForte)
                    sobram.Remove(forte);
            }
        }

        return sobram;
    }

    private static bool PodeConsertar(Avaliacao a) => a is { Certeza: not null, Forte: false, Candidato.Fraco: not null };

    private static bool PodeManter(Avaliacao a) =>
        a is { Certeza: Certeza.Alta or Certeza.Media, Forte: true, Candidato.Forte: not null };

    internal static List<Avaliacao> EscolherOQueConsertar(IReadOnlyList<Avaliacao> avaliacoes)
    {
        var fracos = UmPorHistoria(avaliacoes.Where(PodeConsertar), aCausaPuxa: true);

        // "Fique de olho" vai por último e uma vez só, por mais que custasse se fosse verdade
        var certos = fracos.Where(a => a.Certeza != Certeza.Baixa);
        var deOlho = fracos.Where(a => a.Certeza == Certeza.Baixa).Take(1);
        return [.. certos.Concat(deOlho).Take(MaximoAConsertar)];
    }

    internal static List<Avaliacao> EscolherOQueManter(
        IReadOnlyList<Avaliacao> avaliacoes, List<Avaliacao> consertar, bool soCertezaAlta)
    {
        var jaContadas = consertar.Select(a => a.Candidato.Historia).ToHashSet();
        var fortes = avaliacoes.Where(a =>
            PodeManter(a)
            && (a.Certeza == Certeza.Alta || !soCertezaAlta)
            && (a.Candidato.PodeSeSeparar || !jaContadas.Contains(a.Candidato.Historia)));

        return [.. UmPorHistoria(fortes, aCausaPuxa: false).Take(MaximoAManter)];
    }

    /// <summary>
    /// De cada história fica um só, a não ser que a causa provável explique pouco e possa ser outro achado. Sai do que mais
    /// custa para o que menos custa.
    /// </summary>
    /// <param name="avaliacoes">Todas do mesmo lado: ou fracos, ou fortes.</param>
    /// <param name="aCausaPuxa">
    /// Fica a causa da história, e não a parte que mais custa, se ela explica boa parte do custo: é ela que se treina. Nos
    /// pontos fortes não há o que treinar.
    /// </param>
    private static List<Avaliacao> UmPorHistoria(IEnumerable<Avaliacao> avaliacoes, bool aCausaPuxa) =>
    [
        .. avaliacoes
            .GroupBy(a => a.Candidato.Historia)
            .SelectMany(historia => QuemConta([.. historia], aCausaPuxa))
            .OrderByDescending(a => a.CustoPesado)
            .ThenBy(a => a.Candidato.Id, StringComparer.Ordinal),
    ];

    private static IEnumerable<Avaliacao> QuemConta(Avaliacao[] historia, bool aCausaPuxa)
    {
        var doMaisCaro = historia.OrderByDescending(a => a.Certeza != Certeza.Baixa).ThenByDescending(a => a.CustoPesado).ToArray();
        var maisCaro = doMaisCaro[0];
        var causa = doMaisCaro.FirstOrDefault(a => a.Candidato.PuxaAHistoria);
        if (!aCausaPuxa || causa is null || causa == maisCaro || (causa.Certeza == Certeza.Baixa && maisCaro.Certeza != Certeza.Baixa))
            return [maisCaro];

        if (causa.CustoPesado >= ParteQueACausaExplica * maisCaro.CustoPesado)
            return [causa];

        return causa.Candidato.PodeSeSeparar ? [maisCaro, causa] : [maisCaro];
    }

    private static Ponto MontarConserto(Avaliacao a, Avaliacao[] foraDosPontos, Banca banca)
    {
        var texto = a.Candidato.Fraco!(a.Fatos);
        return Montar(a, foraDosPontos, banca, texto.Titulo, texto.Frase) with
        {
            Causa = new Causa(texto.Palpite, texto.Ressalva),
            Treino = texto.Treino,
            Meta = MetaDe(a),
        };
    }

    private static Ponto MontarElogio(Avaliacao a, Avaliacao[] foraDosPontos, Banca banca)
    {
        var texto = a.Candidato.Forte!(a.Fatos);
        return Montar(a, foraDosPontos, banca, texto.Titulo, texto.Frase);
    }

    private static Ponto Montar(Avaliacao a, Avaliacao[] foraDosPontos, Banca banca, string titulo, string frase)
    {
        var daMesmaHistoria = foraDosPontos.Where(outro =>
            outro.Certeza is Certeza.Alta or Certeza.Media
            && outro.Candidato.Historia == a.Candidato.Historia
            && outro.Forte == a.Forte);

        return new Ponto
        {
            Id = a.Candidato.Id,
            Titulo = titulo,
            Frase = frase,
            Sinal = a.Sinal,
            Certeza = a.Certeza!.Value,
            PorQueNaoMais = PorQueNaoMais(a),
            Valor = a.Valor,
            Referencia = a.Referencia,
            RotuloReferencia = a.RotuloDaReferencia,
            Unidade = a.Unidade,
            MargemDaDiferenca = a.MargemNaTela,
            Custo = a.Custo,
            Grafico = a.Candidato.Grafico(banca, a.Candidato),
            Apoio =
            [
                .. a.Candidato.Apoios.Select(apoio => apoio(banca, a)).OfType<Apoio>(),
                .. daMesmaHistoria.Select(Apoios.DaMesmaHistoria),
            ],
            Tentativas =
            [
                .. a.Tentativas.Select(t => new TentativaDeDerrubar(t.Teste, t.Resultado, t.Desfecho == Desfecho.Resistiu)),
            ],
            Causa = null,
            Treino = null,
            Meta = null,
        };
    }

    private static string? PorQueNaoMais(Avaliacao a)
    {
        if (a.Certeza == Certeza.Alta)
            return null;

        var faltas = a.Tentativas.Where(t => t.Desfecho != Desfecho.Resistiu).Select(t => t.Falta);
        return $"Não é mais certo porque {string.Join("; e porque ", faltas)}.";
    }

    private static Meta MetaDe(Avaliacao a)
    {
        var alvo = a.Unidade.Arredondar(a.Valor + ParteDoCaminho * (a.Referencia - a.Valor));
        var lado = a.Candidato.MaiorEMelhor ? "acima de" : "abaixo de";
        return new Meta(
            $"{a.Candidato.Nome} {lado} {a.Unidade.Escrever(alvo)}",
            $"Hoje está em {a.Unidade.Escrever(a.Valor)}. Vale a média das próximas {a.Candidato.JanelaDaMeta} "
            + $"{a.Candidato.RotuloDaJanela}, na mesma conta que achou o problema.",
            alvo,
            a.Valor,
            a.Unidade,
            a.Candidato.JanelaDaMeta,
            a.Candidato.RotuloDaJanela);
    }
}

/// <summary>Não há partidas bastantes nem para mostrar os números.</summary>
public sealed class PoucasPartidasException(int partidas) : Exception(
    $"Há {partidas} partidas ranked. O relatório precisa de pelo menos {Conselheiro.MinimoParaRelatorio}.")
{
    public int Partidas { get; } = partidas;
}
