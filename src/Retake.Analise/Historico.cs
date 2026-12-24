namespace Retake.Analise;

/// <summary>
/// As partidas ranked de um jogador, já somadas por métrica, recorte e partida. A leitura acontece uma vez só;
/// <see cref="Analisar"/> pode ser repetido com quantos subconjuntos se quiser.
/// </summary>
public sealed class Historico
{
    internal static readonly TimeSpan PausaEntreSessoes = TimeSpan.FromMinutes(60);

    /// <summary>Outros jeitos de dizer onde uma sessão acaba, para saber se um achado depende dos 60 minutos.</summary>
    internal static readonly TimeSpan[] OutrasPausas =
        [TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(120), TimeSpan.FromMinutes(240)];

    private readonly JogadorId _jogador;
    private readonly PartidaDoHistorico[] _partidas;
    private readonly int[] _lugarDoJogador;
    private readonly Dictionary<Recorte, Dictionary<Metrica, Serie>> _series = [];

    private Historico(PartidaDoHistorico[] partidas, JogadorId jogador)
    {
        _jogador = jogador;
        _partidas = partidas;

        var linhas = _partidas
            .Select(p => p.Dados.Rounds.Select(r => new LinhaDoTempo(r, p.Times)).ToArray())
            .ToArray();

        _lugarDoJogador = [.. _partidas.Select(p => p.Dados.Jogadores.Index().First(j => j.Item.Id == jogador).Index)];
        Chances = new TabelaDeChances(linhas.SelectMany(l => l));

        for (var i = 0; i < _partidas.Length; i++)
            Somar(i, linhas[i]);
    }

    /// <summary>Em ordem de data.</summary>
    public IReadOnlyList<PartidaDoHistorico> Partidas => _partidas;

    /// <summary>Sai do histórico inteiro, também quando a análise é de um subconjunto.</summary>
    public TabelaDeChances Chances { get; }

    /// <summary>Em que lugar de <see cref="Partida.Jogadores"/> o jogador analisado está, partida a partida.</summary>
    internal IReadOnlyList<int> LugarDoJogador => _lugarDoJogador;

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
            .SelectMany(recorte => recorte.Value.Where(m => !m.Key.SoParaOCusto).Select(m => (Recorte: recorte.Key, Metrica: m.Key, Serie: m.Value)))
            .AsParallel()
            .AsOrdered()
            .Select(x => Medir(x.Metrica, x.Recorte, x.Serie, reguas, escolhidas))
            .OfType<Medicao>()
            .ToArray();

        return new Resultado(escolhidas.Length, escolhidas.Sum(i => _partidas[i].Dados.Rounds.Count), medicoes);
    }

    /// <summary>Nula quando ninguém tem amostra dessa métrica nesse recorte.</summary>
    internal Serie? SerieDe(Metrica metrica, Recorte recorte) =>
        _series.GetValueOrDefault(recorte)?.GetValueOrDefault(metrica);

    private static IEnumerable<PartidaDoHistorico> ComPosicaoNaSessao(IEnumerable<Partida> emOrdem, JogadorId jogador)
    {
        TimeSpan[] pausas = [PausaEntreSessoes, .. OutrasPausas];
        var posicoes = pausas.ToDictionary(p => p, _ => 0);
        DateTimeOffset? fimDaAnterior = null;
        foreach (var partida in emOrdem)
        {
            var parado = partida.Inicio - fimDaAnterior;
            posicoes = posicoes.ToDictionary(p => p.Key, p => parado < p.Key ? p.Value + 1 : 1);
            fimDaAnterior = partida.Inicio + partida.Duracao;
            yield return new PartidaDoHistorico(partida, jogador, posicoes);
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
        var lugares = partida.Dados.Jogadores.Index().ToDictionary(j => j.Item.Id, j => (j.Index, j.Item));
        var vantagemDoRed = 0;

        foreach (var linha in linhas)
        {
            foreach (var atuacao in linha.Round.Atuacoes)
            {
                if (atuacao.Afk || !lugares.TryGetValue(atuacao.Jogador, out var lugar))
                    continue;

                var (indiceDoLugar, jogador) = lugar;

                var vantagem = jogador.Time == Time.Red ? vantagemDoRed : -vantagemDoRed;
                Somar(indice, indiceDoLugar, new Participacao(partida, jogador, atuacao, linha, Chances, vantagem));
            }

            vantagemDoRed += linha.Round.Vencedor == Time.Red ? 1 : -1;
        }
    }

    private void Somar(int indice, int lugar, Participacao participacao)
    {
        var jogador = participacao.Jogador;
        var mesmoElo = jogador.Elo is not null && jogador.Elo == _partidas[indice].Elo;
        var razoes = Metricas.Todas.Concat(Metricas.DoCusto)
            .Select(m => (Metrica: m, Razao: m.Medir(participacao)))
            .Where(r => r.Razao != Razao.SemAmostra)
            .ToArray();
        foreach (var recorte in Recorte.De(participacao))
        {
            foreach (var (metrica, razao) in razoes)
            {
                if ((metrica.SoDaPartidaInteira && recorte.DivideAPartida) || (metrica.SoParaOCusto && recorte != Recorte.Geral))
                    continue;

                var serie = AbrirSerie(recorte, metrica);
                if (jogador.Id == _jogador)
                    serie.SomarJogador(indice, lugar, razao);
                else
                    serie.SomarOutro(indice, lugar, jogador.Agente, mesmoElo, razao);
            }
        }
    }

    private Serie AbrirSerie(Recorte recorte, Metrica metrica)
    {
        if (!_series.TryGetValue(recorte, out var porMetrica))
            _series[recorte] = porMetrica = [];

        if (!porMetrica.TryGetValue(metrica, out var serie))
            porMetrica[metrica] = serie = new Serie(_partidas.Length, guardarCadaUm: !recorte.DescreveSoOJogador);

        return serie;
    }
}
