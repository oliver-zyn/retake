namespace Retake.Analise.Conselhos;

/// <summary>Mede uma meta com a mesma conta que achou o problema, partida por partida.</summary>
public sealed class Acompanhamento
{
    private readonly Historico _historico;
    private readonly Reguas _reguas;

    public Acompanhamento(Historico historico)
    {
        var quantas = historico.Partidas.Count;
        _historico = historico;
        _reguas = new Reguas(historico.Partidas, new Sorteio([.. Enumerable.Range(0, quantas)], quantas, sorteios: 0));
    }

    /// <summary>As metas que os pontos do relatório propõem, prontas para assumir.</summary>
    public IReadOnlyList<MetaAssumida> Propor(Relatorio relatorio) =>
    [
        .. relatorio.Consertar
            .Where(ponto => ponto.Meta is not null)
            .Select(ponto => Propor(ponto, ponto.Meta!, Candidatos.ComId(ponto.Id, _historico)!)),
    ];

    /// <summary>
    /// Refaz as medidas de depois da meta. As de partidas que já saíram do histórico ficam como estavam: a janela tem de
    /// poder se completar mesmo que demore. Janela cheia não muda mais: o veredito já foi dado.
    /// </summary>
    public MetaAssumida Atualizar(MetaAssumida meta)
    {
        if (meta.AssumidaEm is not { } desde || meta.Depois.Count >= meta.Janela
            || Candidatos.ComId(meta.PontoId, _historico) is not { } candidato
            || ComecoDoQueDaParaMedir(candidato) is not { } comeco)
            return meta;

        var guardadas = meta.Depois.Where(m => m.Data < comeco);
        var novas = Medir(candidato).Where(m => m.Data > desde && m.Data >= comeco);
        return meta with { Depois = [.. guardadas.Concat(novas).Take(meta.Janela)] };
    }

    /// <param name="meta">A meta assumida, com as medidas em dia.</param>
    /// <param name="fuso">Onde ele joga. Decide as datas.</param>
    public static Evolucao Relatar(MetaAssumida meta, TimeZoneInfo fuso)
    {
        var (media, margem) = MediaDe(meta.Depois);
        var situacao = meta.Depois.Count < meta.Janela ? SituacaoDaMeta.Poucas
            : Chegou(meta, media!.Value) ? SituacaoDaMeta.Bateu
            : SituacaoDaMeta.NaoBateu;

        return new Evolucao
        {
            PontoId = meta.PontoId,
            Titulo = meta.Titulo,
            Frase = Frase(meta, media, margem, situacao),
            TituloGrafico = meta.TituloGrafico,
            Unidade = meta.Unidade,
            Alvo = meta.Alvo,
            Janela = meta.Janela,
            RotuloJanela = meta.RotuloJanela,
            Media = media,
            Margem = margem,
            MediaAntes = MediaDe(meta.Antes).Media ?? 0,
            Antes = NaTela(meta.Antes),
            Depois = NaTela(meta.Depois),
            Situacao = situacao,
        };

        PontoDaEvolucao[] NaTela(IEnumerable<Medida> medidas) =>
            [.. medidas.Select(m => new PontoDaEvolucao(TimeZoneInfo.ConvertTime(m.Data, fuso), m.Soma / m.Amostra))];
    }

    private MetaAssumida Propor(Ponto ponto, Meta meta, Candidato candidato) => new()
    {
        PontoId = ponto.Id,
        Titulo = ponto.Titulo,
        TituloGrafico = candidato.Nome,
        Unidade = meta.Unidade,
        MaiorEMelhor = candidato.MaiorEMelhor,
        Alvo = meta.Alvo,
        Janela = meta.Janela,
        RotuloJanela = meta.RotuloJanela,
        Antes = [.. Medir(candidato).TakeLast(meta.Janela)],
    };

    /// <summary>
    /// O histórico corta uma sessão no meio, e a partida em que ele começa parece a primeira dela. Quem depende da posição na
    /// sessão só é medido a partir da seguinte.
    /// </summary>
    private DateTimeOffset? ComecoDoQueDaParaMedir(Candidato candidato) =>
        (candidato.Recorte.Dimensao is Dimensao.Sessao
            ? _historico.Partidas.Skip(1).FirstOrDefault(p => p.PosicaoNaSessao == 1)
            : _historico.Partidas is [var maisAntiga, ..] ? maisAntiga : null)?.Inicio;

    /// <summary>Uma medida por partida em que a situação do candidato apareceu, em ordem de data.</summary>
    internal IEnumerable<Medida> Medir(Candidato candidato)
    {
        if (_historico.SerieDe(candidato.Metrica, candidato.Recorte) is not { } serie)
            return [];

        var porPartida = candidato.Regua switch
        {
            Regua.SiMesmo => Reguas.VantagemPorPartida(serie),
            Regua.Agente => _reguas.OndeHaMesmoAgente(serie),
            _ => serie.Jogador,
        };

        var fator = candidato.Metrica.Unidade.NaTela().Fator();
        return _historico.Partidas
            .Zip(porPartida, (partida, razao) => new Medida(partida.Inicio, razao.Soma * fator, razao.Amostra))
            .Where(m => m.Amostra > 0);
    }

    private static (double? Media, Margem? Margem) MediaDe(IReadOnlyList<Medida> medidas)
    {
        var sorteio = new Sorteio([.. Enumerable.Range(0, medidas.Count)], medidas.Count);
        var comparacao = sorteio.Comparar(Somar, medidas.Count);
        return (comparacao?.Jogador, comparacao?.Margem);

        // Contra zero, a margem da diferença é a da própria média
        (Razao, Razao) Somar(ReadOnlySpan<int> vezes)
        {
            var total = Razao.SemAmostra;
            for (var i = 0; i < vezes.Length; i++)
                total += new Razao(vezes[i] * medidas[i].Soma, vezes[i] * medidas[i].Amostra);

            return (total, new Razao(0, 1));
        }
    }

    /// <summary>Compara o que a tela mostra: "média 2,0" com "meta 2,0" é meta batida.</summary>
    private static bool Chegou(MetaAssumida meta, double media)
    {
        var naTela = meta.Unidade.Arredondar(media);
        return meta.MaiorEMelhor ? naTela >= meta.Alvo : naTela <= meta.Alvo;
    }

    private static string Frase(MetaAssumida meta, double? media, Margem? margem, SituacaoDaMeta situacao)
    {
        if (media is not { } valor)
            return $"Meta assumida. Vale a média das próximas {meta.Janela} {meta.RotuloJanela}.";

        var unidade = meta.Unidade;
        var (escrita, alvo) = (unidade.Escrever(valor), unidade.Escrever(meta.Alvo));
        var lado = meta.MaiorEMelhor ? "acima de" : "abaixo de";
        return situacao switch
        {
            SituacaoDaMeta.Bateu =>
                $"Em {meta.Janela} {meta.RotuloJanela}, a média foi {escrita}. A meta era {lado} {alvo}: está funcionando.",
            SituacaoDaMeta.NaoBateu =>
                $"Em {meta.Janela} {meta.RotuloJanela}, a média foi {escrita}. A meta era {lado} {alvo}: o treino não bastou, e a causa pode ser outra.",
            _ => $"Com {meta.Depois.Count} de {meta.Janela} {meta.RotuloJanela}, a média é {escrita}. "
                + (Chegou(meta, valor) ? "Já chega na meta, mas ainda é pouco" : "Ainda não chega na meta, e é cedo para dizer")
                + (margem is { } m ? $": a média real pode estar entre {unidade.Escrever(m.De)} e {unidade.Escrever(m.Ate)}." : "."),
        };
    }
}
