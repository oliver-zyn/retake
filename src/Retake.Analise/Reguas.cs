namespace Retake.Analise;

/// <summary>As três comparações de cada métrica, para um subconjunto das partidas.</summary>
internal sealed class Reguas(IReadOnlyList<PartidaDoHistorico> partidas, Sorteio sorteio)
{
    /// <summary>Em quantas partidas alguém tem de ter jogado com o agente (ou na função) para servir de régua.</summary>
    public const int MinimoDeReferencia = 10;

    public Comparacao? ContraAPartida(Serie serie) =>
        Comparar(serie.Jogador, serie.Outros);

    /// <param name="serie">De onde sai o valor do jogador.</param>
    /// <param name="referencia">De onde sai o valor de quem joga com o mesmo agente.</param>
    public Comparacao? ContraOAgente(Serie serie, Serie referencia)
    {
        var grupos = new List<(Razao[] Jogador, Razao[] Referencia)>();
        foreach (var agente in partidas.Select(p => p.Agente).OfType<string>().Distinct())
        {
            if (ReferenciaPara(agente, referencia) is not { } outros)
                continue;

            var jogador = serie.Jogador.Select((r, i) => partidas[i].Agente == agente ? r : Razao.SemAmostra);
            grupos.Add(([.. jogador], outros));
        }

        return sorteio.Comparar(ContraOsGrupos(grupos), grupos.Sum(g => ComAmostra(g.Jogador)));
    }

    /// <summary>Do jogador, só as partidas que <see cref="ContraOAgente"/> consegue comparar.</summary>
    public Razao[] OndeHaMesmoAgente(Serie serie)
    {
        var comReferencia = partidas.Select(p => p.Agente).OfType<string>().Distinct()
            .Where(agente => ReferenciaPara(agente, serie) is not null)
            .ToHashSet();

        return [.. serie.Jogador.Select((r, i) => comReferencia.Contains(partidas[i].Agente ?? "") ? r : Razao.SemAmostra)];
    }

    /// <summary>Falso quando quase não havia ninguém do mesmo elo nas partidas dele.</summary>
    public bool TemMesmoElo(Serie serie) => ComAmostra(serie.OutrosDoMesmoElo) >= MinimoDeReferencia;

    /// <summary>Contra os outros que estavam no mesmo elo do jogador em cada partida.</summary>
    public Comparacao? ContraOElo(Serie serie) => Comparar(serie.Jogador, serie.OutrosDoMesmoElo);

    public Comparacao? ContraSiMesmo(Serie recorte, Serie geral)
    {
        var dentro = new Razao[partidas.Count];
        var resto = new Razao[partidas.Count];
        for (var i = 0; i < partidas.Count; i++)
        {
            dentro[i] = Vantagem(recorte.Jogador[i], recorte.Outros[i]);
            resto[i] = Vantagem(geral.Jogador[i] - recorte.Jogador[i], geral.Outros[i] - recorte.Outros[i]);
        }

        return Comparar(dentro, resto);
    }

    /// <summary>Quanto ele fez além dos outros nove, com a margem desse valor e não a de uma comparação.</summary>
    public Comparacao? SoAVantagem(Serie serie)
    {
        var vantagem = VantagemPorPartida(serie);
        return sorteio.Comparar(vezes => (Somar(vantagem, vezes), new Razao(0, 1)), ComAmostra(vantagem));
    }

    public static Razao[] VantagemPorPartida(Serie serie) =>
        [.. serie.Jogador.Zip(serie.Outros, Vantagem)];

    /// <summary>O que o jogador fez além do que os outros fariam com a mesma amostra, na mesma partida.</summary>
    private static Razao Vantagem(Razao jogador, Razao outros) => jogador.Amostra == 0 || outros.Amostra == 0
        ? Razao.SemAmostra
        : jogador with { Soma = jogador.Soma - outros.Valor * jogador.Amostra };

    public Comparacao? Comparar(Razao[] jogador, Razao[] referencia) => sorteio.Comparar(
        vezes => (Somar(jogador, vezes), Somar(referencia, vezes)),
        Math.Min(ComAmostra(jogador), ComAmostra(referencia)));

    /// <summary>A referência de cada agente pesa tanto quanto o jogador jogou com ele.</summary>
    private static Comparador ContraOsGrupos(List<(Razao[] Jogador, Razao[] Referencia)> grupos) => vezes =>
    {
        var jogador = Razao.SemAmostra;
        var esperado = 0.0;
        var amostraDaReferencia = 0.0;
        foreach (var grupo in grupos)
        {
            var dele = Somar(grupo.Jogador, vezes);
            var dosOutros = Somar(grupo.Referencia, vezes);
            if (dele.Amostra == 0 || dosOutros.Amostra == 0)
                continue;

            jogador += dele;
            esperado += dosOutros.Valor * dele.Amostra;
            amostraDaReferencia += dosOutros.Amostra;
        }

        // A soma é refeita para que o valor seja a média esperada, e a amostra, a de quem serviu de régua
        var media = esperado / jogador.Amostra;
        return (jogador, new Razao(media * amostraDaReferencia, amostraDaReferencia));
    };

    private Razao[]? ReferenciaPara(string agente, Serie serie)
    {
        var mesmoAgente = OutrosQue(serie, outro => outro == agente);
        if (ComAmostra(mesmoAgente) >= MinimoDeReferencia)
            return mesmoAgente;

        if (Agentes.FuncaoDe(agente) is not { } funcao)
            return null;

        var mesmaFuncao = OutrosQue(serie, outro => Agentes.FuncaoDe(outro) == funcao);
        return ComAmostra(mesmaFuncao) >= MinimoDeReferencia ? mesmaFuncao : null;
    }

    private Razao[] OutrosQue(Serie serie, Func<string?, bool> agenteServe)
    {
        var somas = new Razao[partidas.Count];
        for (var i = 0; i < somas.Length; i++)
        {
            foreach (var (lugar, jogador) in partidas[i].Dados.Jogadores.Index())
            {
                if (lugar != partidas[i].Lugar && agenteServe(jogador.Agente))
                    somas[i] += serie.De(i, lugar);
            }
        }

        return somas;
    }

    private int ComAmostra(Razao[] porPartida)
    {
        var partidasComAmostra = 0;
        for (var i = 0; i < porPartida.Length; i++)
        {
            if (sorteio.Todas[i] > 0 && porPartida[i].Amostra > 0)
                partidasComAmostra++;
        }

        return partidasComAmostra;
    }

    private static Razao Somar(Razao[] porPartida, ReadOnlySpan<int> vezes)
    {
        double soma = 0, amostra = 0;
        for (var i = 0; i < porPartida.Length; i++)
        {
            soma += vezes[i] * porPartida[i].Soma;
            amostra += vezes[i] * porPartida[i].Amostra;
        }

        return new Razao(soma, amostra);
    }
}
