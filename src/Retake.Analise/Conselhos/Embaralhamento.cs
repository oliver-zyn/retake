namespace Retake.Analise.Conselhos;

/// <summary>
/// Desfaz de propósito a ligação que um achado aponta e conta com que frequência uma diferença daquele tamanho aparece
/// mesmo assim. A semente é fixa: a mesma entrada dá sempre a mesma chance.
/// </summary>
internal sealed class Embaralhamento(Historico historico)
{
    private const int Semente = 11;

    /// <summary>
    /// Em cada partida, um dos dez é sorteado para fazer o papel do jogador. Se ele joga como os outros, trocar quem é
    /// quem não muda nada.
    /// </summary>
    public double ChanceTrocandoOJogador(Serie serie, Regua regua, int vezes)
    {
        var conta = regua == Regua.Agente ? ContaPorAgente(serie) : ContaNaPartida(serie, regua == Regua.MesmoElo);
        var observada = conta([.. historico.Partidas.Select(p => p.Lugar)]);

        var acaso = new Random(Semente);
        var lugares = new int[historico.Partidas.Count];
        var sorteadas = new double[vezes];
        for (var v = 0; v < vezes; v++)
        {
            for (var i = 0; i < lugares.Length; i++)
                lugares[i] = acaso.Next(historico.Partidas[i].Dados.Jogadores.Count);

            sorteadas[v] = conta(lugares);
        }

        return ChanceDe(observada, 0, sorteadas);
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
            {
                for (var i = partidas.Length - 1; i > 0; i--)
                {
                    var (a, b) = (partidas[i], partidas[acaso.Next(i + 1)]);
                    (embaralhado[a], embaralhado[b]) = (embaralhado[b], embaralhado[a]);
                }
            }

            sorteadas[v] = Diferenca(porPartida, embaralhado);
        }

        var explicadaPeloGrupo = sorteadas.Average();
        return (ChanceDe(observada, explicadaPeloGrupo, sorteadas), observada - explicadaPeloGrupo);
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

    private Func<int[], double> ContaNaPartida(Serie serie, bool soMesmoElo)
    {
        var lugares = historico.Lugares;
        var outros = new Razao[historico.Partidas.Count * lugares];
        for (var i = 0; i < historico.Partidas.Count; i++)
        {
            var jogadores = historico.Partidas[i].Dados.Jogadores;
            for (var a = 0; a < jogadores.Count; a++)
            {
                for (var b = 0; b < jogadores.Count; b++)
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

    private Func<int[], double> ContaPorAgente(Serie serie)
    {
        var lugares = historico.Lugares;
        var grupos = new Dictionary<object, int>();
        var agenteDe = new int[historico.Partidas.Count * lugares];
        var funcaoDe = new int[agenteDe.Length];
        Array.Fill(agenteDe, -1);
        Array.Fill(funcaoDe, -1);

        var totais = new List<Razao>();
        var partidasDoGrupo = new List<HashSet<int>>();
        for (var i = 0; i < historico.Partidas.Count; i++)
        {
            foreach (var (lugar, jogador) in historico.Partidas[i].Dados.Jogadores.Index())
            {
                var posicao = i * lugares + lugar;
                agenteDe[posicao] = Juntar(jogador.Agente, i, serie.De(i, lugar));
                funcaoDe[posicao] = Juntar(Agentes.FuncaoDe(jogador.Agente), i, serie.De(i, lugar));
            }
        }

        // O mesmo critério da régua: quem jogou com o agente ou, com poucas partidas dele, na mesma função
        var reguaDe = agenteDe.Zip(funcaoDe, (a, f) => Serve(a) ? a : Serve(f) ? f : -1).ToArray();

        return escolhidos =>
        {
            var dele = new Razao[totais.Count];
            var outros = totais.ToArray();
            for (var i = 0; i < escolhidos.Length; i++)
            {
                var posicao = i * lugares + escolhidos[i];
                var razao = serie.De(i, escolhidos[i]);
                if (agenteDe[posicao] >= 0)
                    outros[agenteDe[posicao]] -= razao;
                if (funcaoDe[posicao] >= 0)
                    outros[funcaoDe[posicao]] -= razao;
                if (reguaDe[posicao] >= 0)
                    dele[reguaDe[posicao]] += razao;
            }

            double soma = 0, amostra = 0;
            for (var g = 0; g < dele.Length; g++)
            {
                if (dele[g].Amostra == 0 || outros[g].Amostra <= 0)
                    continue;

                soma += dele[g].Soma - outros[g].Valor * dele[g].Amostra;
                amostra += dele[g].Amostra;
            }

            return amostra == 0 ? 0 : soma / amostra;
        };

        bool Serve(int grupo) => grupo >= 0 && partidasDoGrupo[grupo].Count >= Reguas.MinimoDeReferencia;

        int Juntar(object? chave, int partida, Razao razao)
        {
            if (chave is null)
                return -1;

            if (!grupos.TryGetValue(chave, out var grupo))
            {
                grupos[chave] = grupo = totais.Count;
                totais.Add(Razao.SemAmostra);
                partidasDoGrupo.Add([]);
            }

            totais[grupo] += razao;
            if (razao.Amostra > 0)
                partidasDoGrupo[grupo].Add(partida);

            return grupo;
        }
    }
}
