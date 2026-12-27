namespace Retake.Analise.Conselhos;

/// <summary>As partes do relatório que são só para ler: a amostra, as duas frases do topo, a mira e os mapas.</summary>
internal static class Resumos
{
    /// <summary>Com menos partidas que isto, o melhor mapa seria só o da última vitória.</summary>
    public const int MinimoNoMapa = 10;

    public static AmostraDoRelatorio DaAmostra(Historico historico, TimeZoneInfo fuso)
    {
        var elos = ElosDe(historico);
        return new AmostraDoRelatorio(
            historico.Partidas.Count,
            historico.Partidas.Sum(p => p.Dados.Rounds.Count),
            historico.Partidas.Count(p => p.Venceu),
            TimeZoneInfo.ConvertTime(historico.Partidas[0].Inicio, fuso),
            TimeZoneInfo.ConvertTime(historico.Partidas[^1].Inicio, fuso),
            elos.Menor,
            elos.Maior);
    }

    public static UltimaSessao DaUltimaSessao(Historico historico, TimeZoneInfo fuso)
    {
        var sessao = historico.Partidas[^1].Sessao;
        PartidaDoHistorico[] partidas = [.. historico.Partidas.Where(p => p.Sessao == sessao)];
        return new UltimaSessao(TimeZoneInfo.ConvertTime(partidas[0].Inicio, fuso), [.. partidas.Select(DaSessao)]);
    }

    private static PartidaDaSessao DaSessao(PartidaDoHistorico partida)
    {
        var time = partida.Dados.Jogadores[partida.Lugar].Time;
        RoundDaPartida[] rounds = [.. partida.Dados.Rounds.Select(r => new RoundDaPartida(r.Vencedor == time, r.LadoDe(time)))];
        var ganhos = rounds.Count(r => r.Ganhou);
        return new PartidaDaSessao(
            partida.Mapa,
            partida.Agente,
            partida.Empatou ? ResultadoDaPartida.Empate : partida.Venceu ? ResultadoDaPartida.Vitoria : ResultadoDaPartida.Derrota,
            ganhos,
            rounds.Length - ganhos,
            rounds);
    }

    /// <summary>
    /// O que consertar e o que manter. Sem partidas para os conselhos, só a segunda frase: quantas faltam está em
    /// <see cref="Relatorio.FaltamParaConselhos"/>, e quem mostra o relatório é que diz.
    /// </summary>
    /// <param name="consertar">Os pontos escolhidos, em ordem.</param>
    /// <param name="manter">Os pontos escolhidos, em ordem.</param>
    /// <param name="todas">
    /// Também as que não viraram ponto: uma delas pode custar mais que o primeiro, e a frase não pode dizer que não.
    /// </param>
    /// <param name="faltam">Quantas partidas faltam para os conselhos.</param>
    /// <param name="testados">Quantos candidatos tinham amostra.</param>
    public static string EmDuasFrases(
        List<Avaliacao> consertar, List<Avaliacao> manter, IReadOnlyList<Avaliacao> todas, int faltam, int testados)
    {
        var achados = todas.Where(a => a.Certeza is Certeza.Alta or Certeza.Media).ToArray();
        var fracos = achados.Where(a => !a.Forte).Union(consertar).ToArray();
        var fortes = achados.Where(a => a.Forte && !a.SoContraSiMesmo).ToArray();

        var primeira = consertar switch
        {
            [] => $"Nada a consertar: testamos {testados} pontos e nenhum defeito se separou do acaso.",
            [{ Certeza: Certeza.Baixa } deOlho, ..] =>
                $"Nada a consertar com certeza, mas fique de olho: {NoConserto(deOlho)}.",
            [var primeiro, ..] when TemOMaiorCusto(primeiro, fracos) =>
                $"O que mais custa rounds a você é {NoConserto(primeiro)}: {Escala.Rounds(primeiro.Custo)} a cada 10 partidas.",

            [var primeiro, ..] => $"O primeiro ponto a consertar é {NoConserto(primeiro)}: custa {Escala.Rounds(primeiro.Custo)} a cada "
                + $"10 partidas{(EMaisCertoQueOsMaisCaros(primeiro, fracos) ? " e é mais certo que os que custam mais" : "")}.",
        };

        var contraOsOutros = manter.Where(a => !a.SoContraSiMesmo).ToArray();
        var segunda = (contraOsOutros, manter) switch
        {
            ([var primeiro, ..], _) when TemOMaiorCusto(primeiro, fortes) => $"O que você faz de melhor é {NoElogio(primeiro)}.",
            ([var primeiro, ..], _) => $"O seu primeiro ponto forte é {NoElogio(primeiro)}"
                + $"{(EMaisCertoQueOsMaisCaros(primeiro, fortes) ? ", mais certo que os que rendem mais" : "")}.",
            (_, [var soContraSi, ..]) =>
                $"Um ponto a seu favor é {NoElogio(soContraSi)}, mas ali você ainda fica abaixo dos outros da partida.",
            _ => "Nenhum ponto forte se separou do acaso ainda.",
        };

        return faltam > 0 ? segunda : primeira + " " + segunda;
    }

    /// <summary>Só as armas com margem de erro, da mais usada para a menos.</summary>
    public static Mira DaMira(Historico historico, IReadOnlyList<Avaliacao> avaliacoes)
    {
        var armas = Metricas.HeadshotsPorArma
            .Select(par => (Arma: par.Key, Avaliacao: avaliacoes.FirstOrDefault(a => a.Candidato.Metrica == par.Value)))
            .Where(par => par.Avaliacao is not null)
            .Select(par => (par.Arma, Avaliacao: par.Avaliacao!))
            .OrderByDescending(par => par.Avaliacao.Comparacao.AmostraDoJogador)
            .ToArray();

        var elos = ElosDe(historico);
        var elo = elos.Menor == elos.Maior ? elos.Menor : $"{elos.Menor} a {elos.Maior}";
        string[] semElo = [.. armas.Where(a => a.Avaliacao.Regua != Regua.MesmoElo).Select(a => a.Arma)];

        var media = semElo.Length == armas.Length ? "os outros nove da partida"
            : semElo.Length == 0 ? elo
            : $"{elo} ({string.Join(" e ", semElo)}: os outros nove da partida)";
        return new Mira(
            [
                .. armas.Select(a => new MiraDaArma(
                    a.Arma,
                    a.Avaliacao.Valor,
                    a.Avaliacao.Referencia,
                    a.Avaliacao.MargemNaTela,
                    (int)historico.SerieDe(Metricas.KillsComArma[a.Arma], Recorte.Geral)!.Jogador.Sum(r => r.Soma),
                    a.Avaliacao.Sinal,
                    Vereditos.De(a.Avaliacao.Sinal, a.Avaliacao.Margem),
                    Vereditos.Detalhe(a.Avaliacao.Sinal, a.Avaliacao.MargemNaTela, a.Avaliacao.Unidade))),
            ],
            null)
        {
            ComoContamos = "HS% de cada arma, como no Tracker: dos tiros que acertaram quem você matou com ela, quantos foram na "
                + $"cabeça. Média de comparação: {media}.",
        };
    }

    public static Mapas DosMapas(Historico historico)
    {
        var lista = historico.Partidas
            .GroupBy(p => p.Mapa)
            .Select(m => new ResultadoNoMapa(
                m.Key,
                m.Count(p => p.Venceu),
                m.Count(p => !p.Venceu && !p.Empatou),
                m.Count(p => p.Empatou)))
            .OrderByDescending(Aproveitamento)
            .ThenByDescending(Partidas)
            .ThenBy(m => m.Mapa, StringComparer.Ordinal)
            .ToArray();

        var julgados = lista.Where(m => Partidas(m) >= MinimoNoMapa).ToArray();
        var haDiferenca = julgados.Length > 0 && Aproveitamento(julgados[0]) > Aproveitamento(julgados[^1]);
        return new Mapas(lista, haDiferenca ? julgados[0].Mapa : null, haDiferenca ? julgados[^1].Mapa : null, null);
    }

    private static int Partidas(ResultadoNoMapa mapa) => mapa.Vitorias + mapa.Derrotas + mapa.Empates;

    /// <summary>O empate vale meia vitória.</summary>
    private static double Aproveitamento(ResultadoNoMapa mapa) => (mapa.Vitorias + mapa.Empates / 2.0) / Partidas(mapa);

    private static (string Menor, string Maior) ElosDe(Historico historico)
    {
        var elos = historico.Partidas.Select(p => p.Elo).OfType<Elo>().OrderBy(e => e.Ordem).ToArray();
        return elos is [var menor, ..] ? (menor.Nome, elos[^1].Nome) : ("Sem elo", "Sem elo");
    }

    private static bool TemOMaiorCusto(Avaliacao avaliacao, IEnumerable<Avaliacao> todas) =>
        todas.All(outra => outra.Custo <= avaliacao.Custo);

    private static bool EMaisCertoQueOsMaisCaros(Avaliacao avaliacao, IEnumerable<Avaliacao> todas) =>
        todas.Where(outra => outra.Custo > avaliacao.Custo).All(outra => outra.Certeza > avaliacao.Certeza);

    private static string NoElogio(Avaliacao a) => a.Candidato.Forte!(a.Fatos).NoResumo;

    private static string NoConserto(Avaliacao a) => a.Candidato.Fraco!(a.Fatos).NoResumo;
}
