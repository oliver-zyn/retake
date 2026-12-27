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

        Ponto[] aConsertar = [.. consertar.Select(a => MontarConserto(a, foraDosPontos, banca))];
        Ponto[] aManter = [.. manter.Select(a => MontarElogio(a, foraDosPontos, banca))];
        var numeros = Numeros.Montar(avaliador, banca);
        var mira = Resumos.DaMira(historico, avaliacoes);
        var mapas = Resumos.DosMapas(historico);

        return new Relatorio
        {
            Amostra = Resumos.DaAmostra(historico, fuso),
            Fase = fase,
            FaltamParaConselhos = faltam,
            Resumo = Resumos.EmDuasFrases(consertar, manter, avaliacoes, faltam, testados),
            UltimaSessao = Resumos.DaUltimaSessao(historico, fuso),
            Consertar = aConsertar,
            Manter = aManter,
            Lugares = fase == Fase.Completo ? LugaresDoMapa.Montar(historico) : [],
            Numeros = numeros,
            MelhorArma = EscolhaDeArma.Montar(banca, mira),
            Mira = mira,
            Mapas = mapas,
            Explicacoes = Explicacoes.Montar(numeros, aConsertar.Concat(aManter).FirstOrDefault(), banca),
            Filtro = Cortes.Montar(banca, fase, numeros, mira, mapas),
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
        var fracos = SoOsQueCabemJuntos(UmPorHistoria(avaliacoes.Where(PodeConsertar), aCausaPuxa: true));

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
            && (a.Candidato.PodeSeSeparar || !jaContadas.Contains(a.Candidato.Historia))
            && !consertar.Any(c => c.Candidato.NaoCabeCom(a)));

        return [.. UmPorHistoria(fortes, aCausaPuxa: false).Take(MaximoAManter)];
    }

    /// <summary>Tira o que repete ou desmente outro. Fica o que mais custa, e "fique de olho" perde para qualquer um.</summary>
    private static List<Avaliacao> SoOsQueCabemJuntos(List<Avaliacao> doMaisCaro)
    {
        var ficam = new List<Avaliacao>();
        foreach (var a in doMaisCaro.OrderBy(a => a.Certeza == Certeza.Baixa))
        {
            if (!ficam.Any(outro => outro.Candidato.NaoCabeCom(a) || a.Candidato.NaoCabeCom(outro)))
                ficam.Add(a);
        }

        return ficam;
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
        return Montar(a, foraDosPontos, banca, texto.Titulo, texto.Frase, texto.Curta) with
        {
            Causa = new Causa(texto.Palpite, texto.Ressalva),
            Treino = texto.Treino,
        };
    }

    private static Ponto MontarElogio(Avaliacao a, Avaliacao[] foraDosPontos, Banca banca)
    {
        var texto = a.Candidato.Forte!(a.Fatos);
        return Montar(a, foraDosPontos, banca, texto.Titulo, texto.Frase, texto.Curta);
    }

    private static Ponto Montar(Avaliacao a, Avaliacao[] foraDosPontos, Banca banca, string titulo, string frase, string curta)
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
            Curta = curta,
            Agente = a.Candidato.Agente,
            Sinal = a.Sinal,
            Certeza = a.Certeza!.Value,
            PorQueNaoMais = PorQueNaoMais(a.Tentativas.Where(t => t.Desfecho != Desfecho.Resistiu).Select(t => t.Falta)),
            Valor = a.Valor,
            Referencia = a.Referencia,
            RotuloValor = a.RotuloDoValor,
            RotuloReferencia = a.RotuloDaReferencia,
            Unidade = a.Unidade,
            MargemDaDiferenca = a.MargemNaTela,
            Custo = a.Custo,
            Efeito = a.Efeito,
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
            Termos = a.Candidato.Termos,
            Causa = null,
            Treino = null,
        };
    }

    /// <returns>Nula sem faltas, que é a certeza alta.</returns>
    internal static string? PorQueNaoMais(IEnumerable<string> faltas) =>
        string.Join("; e porque ", faltas) is { Length: > 0 } todas ? $"Não é mais certo porque {todas}." : null;
}

/// <summary>Não há partidas bastantes nem para mostrar os números.</summary>
public sealed class PoucasPartidasException(int partidas) : Exception(
    $"Há {partidas} partidas ranked. O relatório precisa de pelo menos {Conselheiro.MinimoParaRelatorio}.")
{
    public int Partidas { get; } = partidas;
}
