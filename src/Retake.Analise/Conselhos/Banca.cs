namespace Retake.Analise.Conselhos;

/// <summary>O que é preciso para medir um candidato e tentar derrubá-lo.</summary>
internal sealed class Banca
{
    /// <summary>Com menos partidas que isto na situação, não há o que julgar.</summary>
    public const int MinimoDePartidas = 10;

    private readonly Reguas _reguas;

    public Banca(Historico historico, TimeZoneInfo fuso)
    {
        Historico = historico;
        Fuso = fuso;
        Custos = new Custos(historico);
        Embaralhamento = new Embaralhamento(historico);
        _reguas = ReguasCom(_ => true, Sorteio.Sorteios);
    }

    public Historico Historico { get; }

    public TimeZoneInfo Fuso { get; }

    public Custos Custos { get; }

    public Embaralhamento Embaralhamento { get; }

    /// <summary>A régua declarada ou, se for a do elo e não houver gente do mesmo elo, a da partida.</summary>
    public Regua ReguaPara(Candidato candidato) =>
        candidato.Regua == Regua.MesmoElo
        && Serie(candidato.Metrica, candidato.Recorte) is { } serie
        && !_reguas.TemMesmoElo(serie)
            ? Regua.Partida
            : candidato.Regua;

    /// <summary>
    /// O que leva a métrica para a unidade da tela. O que sai em rounds ou por partida já conta quanto a situação aparece: um
    /// round perdido no pós-plant é um round perdido, e as kills em eco são as dos rounds de eco que ele joga, em média.
    /// </summary>
    public double Fator(Metrica metrica) => metrica.Unidade.NaTela() switch
    {
        UnidadeNaTela.Saldo => Custos.RoundsEmDezPartidas * Custos.CasosPorRound(metrica, Recorte.Geral),
        UnidadeNaTela.PorPartida => Custos.CasosPorPartida(metrica),
        var unidade => unidade.Fator(),
    };

    /// <summary>Com margem de erro. Nula sem amostra.</summary>
    /// <param name="metrica">O que medir.</param>
    /// <param name="recorte">Em que parte do jogo.</param>
    /// <param name="regua">Contra quem.</param>
    /// <param name="contra">
    /// A outra situação dele. Com ela, a régua do agente diz se a distância entre as duas também existe em quem joga igual.
    /// </param>
    public Comparacao? Comparar(Metrica metrica, Recorte recorte, Regua regua, Metrica? contra = null) =>
        Comparar(_reguas, metrica, recorte, regua, contra);

    /// <summary>Ele com ele mesmo: uma medida contra a outra, no jogo todo.</summary>
    public Comparacao? CompararEntreSi(Metrica uma, Metrica outra) =>
        Serie(uma, Recorte.Geral) is { } a && Serie(outra, Recorte.Geral) is { } b ? _reguas.Comparar(a.Jogador, b.Jogador) : null;

    /// <summary>Uma medida dele contra a outra só entre casos parecidos: em cada par, as duas são do mesmo grupo.</summary>
    public Comparacao? CompararDentro(IEnumerable<(Serie? Uma, Serie? Outra)> grupos) => _reguas.DentroDosGrupos(
        [.. grupos.Where(g => g is { Uma: not null, Outra: not null }).Select(g => (g.Uma!.Jogador, g.Outra!.Jogador))]);

    /// <summary>Só o valor, em uma parte das partidas.</summary>
    public Comparacao? CompararSo(
        Func<int, bool> partidas, Metrica metrica, Recorte recorte, Regua regua, Metrica? contra = null) =>
        Comparar(ReguasCom(partidas, sorteios: 0), metrica, recorte, regua, contra);

    /// <summary>
    /// Ele nas últimas partidas contra ele em todas. O sorteio é um só para os dois lados: as últimas também estão no todo, e a
    /// margem fica de um lado do zero exatamente quando a diferença para as mais antigas ficaria.
    /// </summary>
    public Comparacao? CompararAsUltimas(int quantas, Metrica metrica)
    {
        if (Serie(metrica, Recorte.Geral) is not { } serie)
            return null;

        var antigas = Historico.Partidas.Count - quantas;
        return _reguas.Comparar([.. serie.Jogador.Select((r, i) => i < antigas ? Razao.SemAmostra : r)], serie.Jogador);
    }

    /// <summary>Quanto ele fez além dos outros nove no recorte, com a margem desse valor.</summary>
    public Comparacao? Vantagem(Metrica metrica, Recorte recorte) =>
        Serie(metrica, recorte) is { } serie ? _reguas.SoAVantagem(serie) : null;

    /// <summary>Uma conta por partida inteira, como a de vitórias, no recorte e no resto.</summary>
    public Comparacao? CompararPartidas(Func<PartidaDoHistorico, bool> aconteceu, Recorte recorte)
    {
        var doRecorte = PartidasCom(Metricas.Saldo, recorte).ToHashSet();
        var razoes = Historico.Partidas.Select(p => Razao.Uma(aconteceu(p))).ToArray();
        return _reguas.Comparar(
            [.. razoes.Select((r, i) => doRecorte.Contains(i) ? r : Razao.SemAmostra)],
            [.. razoes.Select((r, i) => doRecorte.Contains(i) ? Razao.SemAmostra : r)]);
    }

    /// <summary>Em quais partidas ele tem amostra, em ordem de data.</summary>
    public int[] PartidasCom(Metrica metrica, Recorte recorte) => Serie(metrica, recorte) is { } serie
        ? [.. Enumerable.Range(0, serie.Jogador.Length).Where(i => serie.Jogador[i].Amostra > 0)]
        : [];

    public bool TemAmostra(Candidato candidato)
    {
        var noRecorte = PartidasCom(candidato.Metrica, candidato.Recorte).Length;
        var noResto = PartidasCom(candidato.Metrica, Recorte.Geral).Length - noRecorte;
        return noRecorte >= MinimoDePartidas
            && (candidato.Regua != Regua.SiMesmo || noResto >= MinimoDePartidas)
            && (candidato.Contra is not { } contra || PartidasCom(contra, candidato.Recorte).Length >= MinimoDePartidas);
    }

    /// <summary>
    /// Verdadeiro quando a diferença de um recorte contra o resto some sem as partidas do outro: o resto só parecia pior,
    /// ou melhor, por causa delas.
    /// </summary>
    public bool EReflexo(Avaliacao achado, Avaliacao doOutro)
    {
        var (c, outro) = (achado.Candidato, doOutro.Candidato);
        if (achado.Regua != Regua.SiMesmo || doOutro.Regua != Regua.SiMesmo || c.Recorte.Dimensao != outro.Recorte.Dimensao)
            return false;

        var tiradas = PartidasCom(outro.Metrica, outro.Recorte).ToHashSet();
        var noResto = PartidasCom(c.Metrica, Recorte.Geral).Except(PartidasCom(c.Metrica, c.Recorte)).Except(tiradas).Count();
        return noResto < MinimoDePartidas
            || Comparar(ReguasCom(i => !tiradas.Contains(i), Sorteio.Sorteios), c.Metrica, c.Recorte, Regua.SiMesmo, contra: null)
                is not { Margem.SeparaDoAcaso: true } semElas
            || semElas.Diferenca > 0 != achado.Diferenca > 0;
    }

    public Serie? Serie(Metrica metrica, Recorte recorte) => Historico.SerieDe(metrica, recorte);

    private Reguas ReguasCom(Func<int, bool> partidas, int sorteios)
    {
        int[] escolhidas = [.. Enumerable.Range(0, Historico.Partidas.Count).Where(partidas)];
        return new Reguas(Historico.Partidas, new Sorteio(escolhidas, Historico.Partidas.Count, sorteios));
    }

    private Comparacao? Comparar(Reguas reguas, Metrica metrica, Recorte recorte, Regua regua, Metrica? contra)
    {
        if (Serie(metrica, recorte) is not { } serie || Serie(metrica, Recorte.Geral) is not { } geral)
            return null;

        if (contra is not null)
        {
            return Serie(contra, recorte) is not { } outra ? null
                : regua == Regua.Agente ? reguas.EntreSiContraOAgente(serie, outra)
                : reguas.Comparar(serie.Jogador, outra.Jogador);
        }

        return regua switch
        {
            Regua.Partida => reguas.ContraAPartida(serie),
            Regua.Agente => reguas.ContraOAgente(serie, recorte.DescreveSoOJogador ? geral : serie),
            Regua.MesmoElo => reguas.ContraOElo(serie),
            Regua.SiMesmo => reguas.ContraSiMesmo(serie, geral),
            _ => throw new ArgumentOutOfRangeException(nameof(regua), regua, "Régua desconhecida."),
        };
    }
}
