namespace Retake.Analise.Conselhos;

/// <summary>
/// Desfaz de propósito a ligação que um achado aponta e conta com que frequência uma diferença daquele tamanho aparece
/// mesmo assim. A semente é fixa: a mesma entrada dá sempre a mesma chance.
/// </summary>
internal sealed class Embaralhamento(Historico historico)
{
    private const int Semente = 11;

    /// <summary>Com cinco épocas em blocos, mesmo que todas digam o mesmo, a chance de ser acaso passa de 5%.</summary>
    private const int MinimoEmBlocos = 6;

    /// <summary>
    /// Outro faz o papel do jogador, sorteado entre aqueles com quem a régua o compara. Se ele joga como os outros, trocar
    /// quem é quem não muda nada.
    /// </summary>
    public double ChanceTrocandoOJogador(Serie serie, Regua regua, int vezes) => regua == Regua.Agente
        ? ChanceTrocandoComQuemJogaIgual(serie, vezes)
        : ChanceTrocandoNaPartida(serie, regua == Regua.MesmoElo, vezes);

    /// <summary>Em cada partida, sorteia um dos dez. Na régua do elo, quem joga sempre com ele não entra em lado nenhum.</summary>
    private double ChanceTrocandoNaPartida(Serie serie, bool soMesmoElo, int vezes)
    {
        int[][] candidatos =
        [
            .. historico.Partidas.Select(p => Enumerable.Range(0, p.Dados.Jogadores.Count)
                .Where(lugar => !soMesmoElo || lugar == p.Lugar || p.EDesconhecido(lugar))
                .ToArray()),
        ];
        var conta = ContaNaPartida(serie, soMesmoElo, candidatos);
        var observada = conta([.. historico.Partidas.Select(p => p.Lugar)]);

        var acaso = new Random(Semente);
        var lugares = new int[historico.Partidas.Count];
        var sorteadas = new double[vezes];
        for (var v = 0; v < vezes; v++)
        {
            for (var i = 0; i < lugares.Length; i++)
                lugares[i] = candidatos[i][acaso.Next(candidatos[i].Length)];

            sorteadas[v] = conta(lugares);
        }

        return ChanceDe(observada, 0, sorteadas);
    }

    /// <summary>
    /// Em cada partida, joga uma moeda para trocar uma situação pela outra. Se as duas dão no mesmo para ele, a troca não muda
    /// nada. O que ele fez a partida inteira não se separa: kills do mesmo round não são sortes diferentes.
    /// </summary>
    public static double ChanceTrocandoAsSituacoes(Razao[] uma, Razao[] outra, int vezes)
    {
        var (naUma, naOutra) = (uma.Aggregate((a, b) => a + b), outra.Aggregate((a, b) => a + b));
        var media = (naUma + naOutra).Valor;

        // O tanto que cada partida puxa a diferença. A soma de todas é a diferença inteira.
        double[] puxadas =
        [
            .. uma.Zip(outra, (a, b) =>
                (a.Soma - media * a.Amostra) / naUma.Amostra - (b.Soma - media * b.Amostra) / naOutra.Amostra),
        ];

        var acaso = new Random(Semente);
        var sorteadas = new double[vezes];
        for (var v = 0; v < vezes; v++)
        {
            foreach (var puxada in puxadas)
                sorteadas[v] += acaso.Next(2) == 0 ? puxada : -puxada;
        }

        return ChanceDe(puxadas.Sum(), 0, sorteadas);
    }

    /// <summary>Embaralha quais partidas são do recorte.</summary>
    /// <param name="porPartida">O que o jogador fez além dos outros nove em cada partida.</param>
    /// <param name="doRecorte">Quais partidas são do recorte.</param>
    /// <param name="grupo">Só se troca partida com outra do mesmo grupo. Assim o grupo não pode ser a explicação.</param>
    /// <param name="vezes">Quantas vezes embaralhar.</param>
    /// <returns>A chance de acaso e a diferença que sobra depois de descontar o que o grupo explica.</returns>
    public static (double Chance, double Resta) ChanceTrocandoAsPartidas(
        Razao[] porPartida,
        bool[] doRecorte,
        Func<int, object?> grupo,
        int vezes)
    {
        var grupos = Enumerable.Range(0, porPartida.Length)
            .Where(i => porPartida[i].Amostra > 0)
            .GroupBy(grupo, (_, partidas) => partidas.ToArray())
            .ToArray();

        var observada = Diferenca(porPartida, doRecorte);
        var acaso = new Random(Semente);
        var embaralhado = (bool[])doRecorte.Clone();
        var sorteadas = new double[vezes];
        for (var v = 0; v < vezes; v++)
        {
            foreach (var partidas in grupos)
                Trocar(partidas, embaralhado, acaso);

            sorteadas[v] = Diferenca(porPartida, embaralhado);
        }

        var explicadaPeloGrupo = sorteadas.Average();
        return (ChanceDe(observada, explicadaPeloGrupo, sorteadas), observada - explicadaPeloGrupo);
    }

    /// <summary>
    /// Compara o recorte só com partidas da mesma época, e nela sorteia quais são do recorte. Na época que começa toda de um
    /// lado e termina toda do outro, a troca pode ter vindo junto com uma mudança de fase: ali o sorteio troca os dois lados
    /// inteiros, e só o mesmo resultado em várias épocas diz alguma coisa.
    /// </summary>
    /// <param name="porPartida">O que o jogador fez além dos outros nove em cada partida, em ordem de data.</param>
    /// <param name="doRecorte">Quais partidas são do recorte.</param>
    /// <param name="partidasPorEpoca">Quantas partidas seguidas fazem uma época.</param>
    /// <param name="vezes">Quantas vezes embaralhar.</param>
    /// <returns>
    /// A diferença dentro das épocas, a chance de ela ser acaso e o tamanho que o acaso alcança sozinho em 95% das vezes.
    /// Nulo quando faltam épocas com os dois lados.
    /// </returns>
    public static (double Diferenca, double Chance, double Acaso)? DentroDasEpocas(
        Razao[] porPartida, bool[] doRecorte, int partidasPorEpoca, int vezes)
    {
        var porTrocas = Enumerable.Range(0, porPartida.Length)
            .Where(i => porPartida[i].Amostra > 0)
            .Chunk(partidasPorEpoca)
            .ToLookup(epoca => Math.Min(2, epoca.Zip(epoca.Skip(1)).Count(par => doRecorte[par.First] != doRecorte[par.Second])));
        var misturadas = porTrocas[2].ToArray();
        var emBlocos = porTrocas[1].Count() >= MinimoEmBlocos ? porTrocas[1].ToArray() : [];
        int[][] epocas = [.. misturadas, .. emBlocos];
        if (epocas.Length == 0)
            return null;

        var observada = Diferenca(doRecorte);
        var acaso = new Random(Semente);
        var embaralhado = (bool[])doRecorte.Clone();
        var sorteadas = new double[vezes];
        for (var v = 0; v < vezes; v++)
        {
            foreach (var epoca in misturadas)
                Trocar(epoca, embaralhado, acaso);

            foreach (var epoca in emBlocos.Where(_ => acaso.Next(2) == 0))
            {
                foreach (var i in epoca)
                    embaralhado[i] = !embaralhado[i];
            }

            sorteadas[v] = Diferenca(embaralhado);
        }

        var chance = ChanceDe(observada, 0, sorteadas);
        var tamanhos = Array.ConvertAll(sorteadas, Math.Abs);
        Array.Sort(tamanhos);
        return (observada, chance, tamanhos[(int)(0.95 * vezes)]);

        // Cada época pesa pelo que ela informa: uma partida contra nove diz menos que cinco contra cinco
        double Diferenca(bool[] escolhidas)
        {
            double soma = 0, pesos = 0;
            foreach (var epoca in epocas)
            {
                Razao dentro = Razao.SemAmostra, fora = Razao.SemAmostra;
                foreach (var i in epoca)
                {
                    if (escolhidas[i])
                        dentro += porPartida[i];
                    else
                        fora += porPartida[i];
                }

                var peso = dentro.Amostra * fora.Amostra / (dentro.Amostra + fora.Amostra);
                soma += peso * (dentro.Valor - fora.Valor);
                pesos += peso;
            }

            return soma / pesos;
        }
    }

    private static void Trocar(int[] partidas, bool[] doRecorte, Random acaso)
    {
        for (var i = partidas.Length - 1; i > 0; i--)
        {
            var (a, b) = (partidas[i], partidas[acaso.Next(i + 1)]);
            (doRecorte[a], doRecorte[b]) = (doRecorte[b], doRecorte[a]);
        }
    }

    public static double Diferenca(Razao[] porPartida, bool[] doRecorte)
    {
        Razao dentro = Razao.SemAmostra, fora = Razao.SemAmostra;
        for (var i = 0; i < porPartida.Length; i++)
        {
            if (doRecorte[i])
                dentro += porPartida[i];
            else
                fora += porPartida[i];
        }

        return dentro.Valor - fora.Valor;
    }

    /// <summary>
    /// Conta também a própria observação: com número finito de sorteios, a chance nunca é zero.
    /// </summary>
    private static double ChanceDe(double observada, double centro, double[] sorteadas)
    {
        // A folga evita que o arredondamento da soma separe dois valores iguais
        var distancia = Math.Abs(observada - centro) * (1 - 1e-9);
        return (1.0 + sorteadas.Count(s => Math.Abs(s - centro) >= distancia)) / (1 + sorteadas.Length);
    }

    private Func<int[], double> ContaNaPartida(Serie serie, bool soMesmoElo, int[][] candidatos)
    {
        var lugares = historico.Lugares;
        var outros = new Razao[historico.Partidas.Count * lugares];
        for (var i = 0; i < historico.Partidas.Count; i++)
        {
            var jogadores = historico.Partidas[i].Dados.Jogadores;
            foreach (var a in candidatos[i])
            {
                foreach (var b in candidatos[i])
                {
                    if (a != b && (!soMesmoElo || (jogadores[a].Elo is { } elo && elo == jogadores[b].Elo)))
                        outros[i * lugares + a] += serie.De(i, b);
                }
            }
        }

        return escolhidos =>
        {
            Razao dele = Razao.SemAmostra, dosOutros = Razao.SemAmostra;
            for (var i = 0; i < escolhidos.Length; i++)
            {
                dele += serie.De(i, escolhidos[i]);
                dosOutros += outros[i * lugares + escolhidos[i]];
            }

            return dele.Valor - dosOutros.Valor;
        };
    }

    /// <summary>
    /// Junta o que ele e os outros fizeram com cada agente e sorteia quais dessas atuações são as dele. O agente não muda:
    /// quem joga sempre com o mesmo tem uma régua mais curta, e o acaso dela é maior.
    /// </summary>
    private double ChanceTrocandoComQuemJogaIgual(Serie serie, int vezes)
    {
        // Em cada grupo, as atuações dele vêm primeiro
        var grupos = new List<(Razao[] Atuacoes, int Dele, Razao Total)>();
        foreach (var agente in historico.Partidas.Select(p => p.Agente).OfType<string>().Distinct())
        {
            Razao[] dele =
            [
                .. historico.Partidas.Index()
                    .Where(p => p.Item.Agente == agente && serie.Jogador[p.Index].Amostra > 0)
                    .Select(p => serie.Jogador[p.Index]),
            ];
            if (dele.Length > 0 && OutrosComo(agente, serie) is { } outros)
                grupos.Add(([.. dele, .. outros], dele.Length, dele.Concat(outros).Aggregate((a, b) => a + b)));
        }

        var observada = Diferenca();
        var acaso = new Random(Semente);
        var sorteadas = new double[vezes];
        for (var v = 0; v < vezes; v++)
        {
            foreach (var (atuacoes, dele, _) in grupos)
            {
                for (var i = 0; i < dele; i++)
                {
                    var j = acaso.Next(i, atuacoes.Length);
                    (atuacoes[i], atuacoes[j]) = (atuacoes[j], atuacoes[i]);
                }
            }

            sorteadas[v] = Diferenca();
        }

        return ChanceDe(observada, 0, sorteadas);

        double Diferenca()
        {
            double soma = 0, amostra = 0;
            foreach (var (atuacoes, quantas, total) in grupos)
            {
                var dele = Razao.SemAmostra;
                for (var i = 0; i < quantas; i++)
                    dele += atuacoes[i];

                soma += dele.Soma - (total - dele).Valor * dele.Amostra;
                amostra += dele.Amostra;
            }

            return amostra == 0 ? 0 : soma / amostra;
        }
    }

    /// <summary>O mesmo critério da régua: desconhecidos com o agente ou, se são poucos, na mesma função.</summary>
    private Razao[]? OutrosComo(string agente, Serie serie)
    {
        return Com(outro => outro == agente)
            ?? (Agentes.FuncaoDe(agente) is { } funcao ? Com(outro => Agentes.FuncaoDe(outro) == funcao) : null);

        Razao[]? Com(Func<string?, bool> serve)
        {
            var atuacoes = new List<Razao>();
            var gente = new GenteDaRegua();
            foreach (var (i, partida) in historico.Partidas.Index())
            {
                foreach (var (lugar, jogador) in partida.Dados.Jogadores.Index())
                {
                    if (!partida.EDesconhecido(lugar) || !serve(jogador.Agente) || serie.De(i, lugar) is not { Amostra: > 0 } razao)
                        continue;

                    atuacoes.Add(razao);
                    gente.Contar(i, jogador.Id);
                }
            }

            return gente.Basta ? [.. atuacoes] : null;
        }
    }
}
