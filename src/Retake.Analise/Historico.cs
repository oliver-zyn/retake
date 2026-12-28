namespace Retake.Analise;

/// <summary>
/// As partidas ranked de um jogador, somadas por métrica, recorte e partida. A soma acontece uma vez só, quando alguém a
/// pede; <see cref="Analisar"/> pode ser repetido com quantos subconjuntos se quiser.
/// </summary>
public sealed class Historico
{
    internal static readonly TimeSpan PausaEntreSessoes = TimeSpan.FromMinutes(60);

    /// <summary>Outros jeitos de dizer onde uma sessão acaba, para saber se um achado depende dos 60 minutos.</summary>
    internal static readonly TimeSpan[] OutrasPausas =
        [TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(120), TimeSpan.FromMinutes(240)];

    /// <summary>Quem está nesta parte das partidas dele joga junto: não é um desconhecido que caiu ali.</summary>
    private const double ParteDeQuemJogaJunto = 0.05;

    /// <summary>Em um histórico curto, encontrar alguém de novo ainda é coincidência.</summary>
    private const int MinimoDeQuemJogaJunto = 3;

    private static readonly Metrica[] Medidas = [.. Metricas.Todas, .. Metricas.Auxiliares];

    private static readonly Dictionary<Metrica, int> IndiceDaMedida =
        Medidas.Index().ToDictionary(m => m.Item, m => m.Index);

    private readonly JogadorId _jogador;
    private readonly PartidaDoHistorico[] _partidas;

    /// <summary>É a parte cara, e os lugares do mapa não a usam. No que é só o fim de outro, são as do inteiro.</summary>
    private readonly Lazy<Dictionary<Recorte, Serie?[]>> _series;

    /// <summary>De onde saem as somas, quando este é só o fim de outro.</summary>
    private readonly Historico? _inteiro;

    private Historico(PartidaDoHistorico[] partidas, JogadorId jogador)
    {
        _jogador = jogador;
        _partidas = partidas;

        var linhas = _partidas
            .Select(p => p.Dados.Rounds.Select(r => new LinhaDoTempo(r, p.Times)).ToArray())
            .ToArray();

        Lugares = _partidas.Select(p => p.Dados.Jogadores.Count).DefaultIfEmpty().Max();
        Chances = new TabelaDeChances(linhas.SelectMany(l => l));

        _series = new(() =>
        {
            var series = new Dictionary<Recorte, Serie?[]>();
            for (var i = 0; i < _partidas.Length; i++)
                Somar(series, i, linhas[i]);

            return series;
        });
    }

    private Historico(Historico inteiro, int ultimas)
    {
        _inteiro = inteiro;
        _series = inteiro._series;
        _jogador = inteiro._jogador;
        _partidas = inteiro._partidas[^ultimas..];
        Lugares = inteiro.Lugares;
        Chances = inteiro.Chances;
    }

    /// <summary>Em ordem de data.</summary>
    public IReadOnlyList<PartidaDoHistorico> Partidas => _partidas;

    /// <summary>Sai do histórico inteiro, também quando a análise é de um subconjunto.</summary>
    public TabelaDeChances Chances { get; }

    /// <summary>Quantos jogadores cabem em uma partida: dez, em ranked.</summary>
    internal int Lugares { get; }

    /// <summary>Partida repetida ou sem o jogador é ignorada. A de outro modo de jogo só conta para a sessão.</summary>
    public static Historico Criar(IEnumerable<Partida> partidas, JogadorId jogador)
    {
        Partida[] doJogador =
        [
            .. partidas
                .Where(p => p.Jogadores.Any(j => j.Id == jogador))
                .DistinctBy(p => p.Id)
                .OrderBy(p => p.Inicio)
                .ThenBy(p => p.Id, StringComparer.Ordinal),
        ];

        // Quem jogou outro modo não estava parado: a sessão é contada antes de ficar só com as ranked
        return new Historico([.. ComPosicaoNaSessao(doJogador, jogador).Where(p => p.Dados.Ranked)], jogador);
    }

    /// <summary>
    /// Só as últimas partidas, sem reler nem somar nada. A posição na sessão, quem joga junto e a tabela de chances continuam
    /// os do histórico inteiro: a terceira partida do dia não vira a primeira por ser a mais velha que sobrou.
    /// </summary>
    internal Historico Ultimas(int quantas) => new(this, quantas);

    /// <param name="filtro">Quais partidas analisar. Sem ele, todas.</param>
    public Resultado Analisar(Func<PartidaDoHistorico, bool>? filtro = null)
    {
        int[] escolhidas = [.. Enumerable.Range(0, _partidas.Length).Where(i => filtro is null || filtro(_partidas[i]))];
        var reguas = new Reguas(_partidas, new Sorteio(escolhidas, _partidas.Length));

        var medicoes = _series.Value.Keys
            .SelectMany(recorte => Metricas.Todas.Select(m => (Recorte: recorte, Metrica: m, Serie: SerieDe(m, recorte))))
            .Where(x => x.Serie is not null)
            .AsParallel()
            .AsOrdered()
            .Select(x => Medir(x.Metrica, x.Recorte, x.Serie!, reguas, escolhidas))
            .OfType<Medicao>()
            .ToArray();

        return new Resultado(escolhidas.Length, escolhidas.Sum(i => _partidas[i].Dados.Rounds.Count), medicoes);
    }

    /// <summary>Nula quando ninguém tem amostra dessa métrica nesse recorte.</summary>
    internal Serie? SerieDe(Metrica metrica, Recorte recorte) => _inteiro is null
        ? _series.Value.GetValueOrDefault(recorte)?[IndiceDaMedida[metrica]]
        : _inteiro.SerieDe(metrica, recorte)?.Ultimas(_partidas.Length);

    private static HashSet<JogadorId> QuemJogaJunto(IReadOnlyCollection<Partida> ranked)
    {
        var minimo = Math.Max(MinimoDeQuemJogaJunto, ParteDeQuemJogaJunto * ranked.Count);
        return [.. ranked.SelectMany(p => p.Jogadores).CountBy(j => j.Id).Where(j => j.Value >= minimo).Select(j => j.Key)];
    }

    private static IEnumerable<PartidaDoHistorico> ComPosicaoNaSessao(IReadOnlyCollection<Partida> emOrdem, JogadorId jogador)
    {
        var jogamJunto = QuemJogaJunto([.. emOrdem.Where(p => p.Ranked)]);
        TimeSpan[] pausas = [PausaEntreSessoes, .. OutrasPausas];
        var posicoes = pausas.ToDictionary(p => p, _ => 0);
        var sessao = 0;
        DateTimeOffset? fimDaAnterior = null;
        foreach (var partida in emOrdem)
        {
            var parado = partida.Inicio - fimDaAnterior;
            posicoes = posicoes.ToDictionary(p => p.Key, p => parado < p.Key ? p.Value + 1 : 1);
            sessao += posicoes[PausaEntreSessoes] == 1 ? 1 : 0;
            fimDaAnterior = partida.Inicio + partida.Duracao;
            yield return new PartidaDoHistorico(partida, jogador, posicoes, sessao, jogamJunto);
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

        var geral = SerieDe(metrica, Recorte.Geral)!;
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

    private void Somar(Dictionary<Recorte, Serie?[]> porRecorte, int indice, LinhaDoTempo[] linhas)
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
                Somar(porRecorte, indice, indiceDoLugar, new Participacao(partida, jogador, atuacao, linha, Chances, vantagem));
            }

            vantagemDoRed += linha.Round.Vencedor == Time.Red ? 1 : -1;
        }
    }

    private void Somar(Dictionary<Recorte, Serie?[]> porRecorte, int indice, int lugar, Participacao participacao)
    {
        var jogador = participacao.Jogador;
        var mesmoElo = _partidas[indice].EDesconhecidoDoMesmoElo(lugar);
        var razoes = Array.ConvertAll(Medidas, m => m.Medir(participacao));
        foreach (var recorte in Recorte.De(participacao))
        {
            if (!porRecorte.TryGetValue(recorte, out var series))
                porRecorte[recorte] = series = new Serie?[Medidas.Length];

            for (var m = 0; m < Medidas.Length; m++)
            {
                var (metrica, razao) = (Medidas[m], razoes[m]);
                if (razao == Razao.SemAmostra
                    || (metrica.SoDaPartidaInteira && recorte.DivideAPartida)
                    || (metrica.SoNoGeral && recorte.Dimensao != Dimensao.Geral))
                {
                    continue;
                }

                var serie = series[m] ??= new Serie(_partidas.Length, recorte.DescreveSoOJogador ? 0 : Lugares);
                if (jogador.Id == _jogador)
                    serie.SomarJogador(indice, lugar, razao);
                else
                    serie.SomarOutro(indice, lugar, mesmoElo, razao);
            }
        }
    }
}
