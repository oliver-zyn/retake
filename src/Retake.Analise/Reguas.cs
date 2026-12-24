namespace Retake.Analise;

/// <summary>As três comparações de cada métrica, para um subconjunto das partidas.</summary>
internal sealed class Reguas(IReadOnlyList<PartidaDoHistorico> partidas, Sorteio sorteio)
{
    /// <summary>Em quantas partidas alguém tem de ter jogado com o agente (ou na função) para servir de régua.</summary>
    private const int MinimoDeReferencia = 10;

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

    /// <summary>O que o jogador fez além do que os outros fariam com a mesma amostra, na mesma partida.</summary>
    private static Razao Vantagem(Razao jogador, Razao outros) => jogador.Amostra == 0 || outros.Amostra == 0
        ? Razao.SemAmostra
        : jogador with { Soma = jogador.Soma - outros.Valor * jogador.Amostra };

    private Comparacao? Comparar(Razao[] jogador, Razao[] referencia) => sorteio.Comparar(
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
        if (serie.OutrosComAgente(agente) is { } mesmoAgente && ComAmostra(mesmoAgente) >= MinimoDeReferencia)
            return mesmoAgente;

        return Agentes.FuncaoDe(agente) is { } funcao
            && serie.OutrosNaFuncao(funcao) is { } mesmaFuncao
            && ComAmostra(mesmaFuncao) >= MinimoDeReferencia
                ? mesmaFuncao
                : null;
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
