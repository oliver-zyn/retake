namespace Retake.Analise;

/// <summary>
/// As partidas ranked de um jogador, já somadas por métrica, recorte e partida. A leitura acontece uma vez só;
/// <see cref="Analisar"/> pode ser repetido com quantos subconjuntos se quiser.
/// </summary>
public sealed class Historico
{
    private static readonly TimeSpan PausaEntreSessoes = TimeSpan.FromMinutes(60);

    private readonly JogadorId _jogador;
    private readonly PartidaDoHistorico[] _partidas;
    private readonly Dictionary<Recorte, Dictionary<Metrica, Serie>> _series = [];

    private Historico(PartidaDoHistorico[] partidas, JogadorId jogador)
    {
        _jogador = jogador;
        _partidas = partidas;

        var linhas = _partidas
            .Select(p => p.Dados.Rounds.Select(r => new LinhaDoTempo(r, p.Times)).ToArray())
            .ToArray();

        Chances = new TabelaDeChances(linhas.SelectMany(l => l));

        for (var i = 0; i < _partidas.Length; i++)
            Somar(i, linhas[i]);
    }

    /// <summary>Em ordem de data.</summary>
    public IReadOnlyList<PartidaDoHistorico> Partidas => _partidas;

    /// <summary>Sai do histórico inteiro, também quando a análise é de um subconjunto.</summary>
    public TabelaDeChances Chances { get; }

    /// <summary>Partida repetida ou sem o jogador é ignorada. A de outro modo de jogo só conta para a sessão.</summary>
    public static Historico Criar(IEnumerable<Partida> partidas, JogadorId jogador)
    {
        var doJogador = partidas
            .Where(p => p.Jogadores.Any(j => j.Id == jogador))
            .DistinctBy(p => p.Id)
            .OrderBy(p => p.Inicio)
            .ThenBy(p => p.Id, StringComparer.Ordinal);

        // Quem jogou outro modo não estava parado: a sessão é contada antes de ficar só com as ranked
        return new Historico([.. ComPosicaoNaSessao(doJogador, jogador).Where(p => p.Dados.Ranked)], jogador);
    }

    /// <param name="filtro">Quais partidas analisar. Sem ele, todas.</param>
    public Resultado Analisar(Func<PartidaDoHistorico, bool>? filtro = null)
    {
        int[] escolhidas = [.. Enumerable.Range(0, _partidas.Length).Where(i => filtro is null || filtro(_partidas[i]))];
        var reguas = new Reguas(_partidas, new Sorteio(escolhidas, _partidas.Length));

        var medicoes = _series
            .SelectMany(recorte => recorte.Value.Select(m => (Recorte: recorte.Key, Metrica: m.Key, Serie: m.Value)))
            .AsParallel()
            .AsOrdered()
            .Select(x => Medir(x.Metrica, x.Recorte, x.Serie, reguas, escolhidas))
            .OfType<Medicao>()
            .ToArray();

        return new Resultado(escolhidas.Length, escolhidas.Sum(i => _partidas[i].Dados.Rounds.Count), medicoes);
    }

    private static IEnumerable<PartidaDoHistorico> ComPosicaoNaSessao(IEnumerable<Partida> emOrdem, JogadorId jogador)
    {
        var posicao = 0;
        DateTimeOffset? fimDaAnterior = null;
        foreach (var partida in emOrdem)
        {
            posicao = partida.Inicio - fimDaAnterior < PausaEntreSessoes ? posicao + 1 : 1;
            fimDaAnterior = partida.Inicio + partida.Duracao;
            yield return new PartidaDoHistorico(partida, jogador, posicao);
        }
    }

    private Medicao? Medir(Metrica metrica, Recorte recorte, Serie serie, Reguas reguas, int[] escolhidas)
    {
        var total = Razao.SemAmostra;
        var partidas = 0;
        foreach (var i in escolhidas)
        {
            total += serie.Jogador[i];
            partidas += serie.Jogador[i].Amostra > 0 ? 1 : 0;
        }

        if (total.Amostra == 0)
            return null;

        var geral = _series[Recorte.Geral][metrica];
        return new Medicao
        {
            Metrica = metrica,
            Recorte = recorte,
            Valor = total.Valor,
            Amostra = total.Amostra,
            Partidas = partidas,
            ContraAPartida = reguas.ContraAPartida(serie),
            ContraOAgente = reguas.ContraOAgente(serie, recorte.DescreveSoOJogador ? geral : serie),
            ContraSiMesmo = recorte == Recorte.Geral ? null : reguas.ContraSiMesmo(serie, geral),
        };
    }

    private void Somar(int indice, LinhaDoTempo[] linhas)
    {
        var partida = _partidas[indice];
        var jogadores = partida.Dados.Jogadores.ToDictionary(j => j.Id);
        var vantagemDoRed = 0;

        foreach (var linha in linhas)
        {
            foreach (var atuacao in linha.Round.Atuacoes)
            {
                if (atuacao.Afk || !jogadores.TryGetValue(atuacao.Jogador, out var jogador))
                    continue;

                var vantagem = jogador.Time == Time.Red ? vantagemDoRed : -vantagemDoRed;
                Somar(indice, new Participacao(partida, jogador, atuacao, linha, Chances, vantagem));
            }

            vantagemDoRed += linha.Round.Vencedor == Time.Red ? 1 : -1;
        }
    }

    private void Somar(int indice, Participacao participacao)
    {
        var razoes = Metricas.Todas.Select(m => (Metrica: m, Razao: m.Medir(participacao))).ToArray();
        foreach (var recorte in Recorte.De(participacao))
        {
            foreach (var (metrica, razao) in razoes)
            {
                if (razao.Amostra == 0 || (metrica.SoDaPartidaInteira && recorte.DivideAPartida))
                    continue;

                var serie = SerieDe(recorte, metrica);
                if (participacao.Jogador.Id == _jogador)
                    serie.Jogador[indice] += razao;
                else
                    serie.SomarOutro(indice, participacao.Jogador.Agente, razao);
            }
        }
    }

    private Serie SerieDe(Recorte recorte, Metrica metrica)
    {
        if (!_series.TryGetValue(recorte, out var porMetrica))
            _series[recorte] = porMetrica = [];

        if (!porMetrica.TryGetValue(metrica, out var serie))
            porMetrica[metrica] = serie = new Serie(_partidas.Length);

        return serie;
    }
}
