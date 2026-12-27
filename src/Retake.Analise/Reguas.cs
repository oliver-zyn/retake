namespace Retake.Analise;

/// <summary>As três comparações de cada métrica, para um subconjunto das partidas.</summary>
internal sealed class Reguas(IReadOnlyList<PartidaDoHistorico> partidas, Sorteio sorteio)
{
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

            grupos.Add((SoCom(agente, serie), outros));
        }

        return sorteio.Comparar(ContraOsGrupos(grupos), grupos.Sum(g => ComAmostra(g.Jogador)));
    }

    /// <summary>Falso quando quase não havia ninguém do mesmo elo nas partidas dele, sem contar quem joga sempre com ele.</summary>
    public bool TemMesmoElo(Serie serie) => SomarQuem(serie, (partida, lugar) => partida.EDesconhecidoDoMesmoElo(lugar)) is not null;

    /// <summary>Contra os desconhecidos que estavam no mesmo elo do jogador em cada partida.</summary>
    public Comparacao? ContraOElo(Serie serie) => Comparar(serie.Jogador, serie.OutrosDoMesmoElo);

    /// <summary>Contra todos os desconhecidos das partidas, seja qual for o elo. Nula sem gente bastante.</summary>
    public Comparacao? ContraDesconhecidos(Serie serie) =>
        SomarQuem(serie, (partida, lugar) => partida.EDesconhecido(lugar)) is { } outros ? Comparar(serie.Jogador, outros) : null;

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

    /// <summary>
    /// Ele em uma situação contra ele em outra, descontado de cada uma o que faz nela quem joga com os mesmos agentes.
    /// </summary>
    public Comparacao? EntreSiContraOAgente(Serie uma, Serie outra)
    {
        var grupos = new List<(Razao[] Jogador, Razao[] Referencia)>[] { [], [] };
        foreach (var agente in partidas.Select(p => p.Agente).OfType<string>().Distinct())
        {
            if (ReferenciaPara(agente, uma) is not { } naUma || ReferenciaPara(agente, outra) is not { } naOutra)
                continue;

            grupos[0].Add((SoCom(agente, uma), naUma));
            grupos[1].Add((SoCom(agente, outra), naOutra));
        }

        var (daUma, daOutra) = (ContraOsGrupos(grupos[0]), ContraOsGrupos(grupos[1]));
        return sorteio.Comparar(
            vezes => (Sobra(daUma(vezes)), Sobra(daOutra(vezes))),
            grupos.Min(g => g.Sum(x => ComAmostra(x.Jogador))));

        static Razao Sobra((Razao Jogador, Razao Referencia) conta) => Vantagem(conta.Jogador, conta.Referencia);
    }

    /// <summary>
    /// Uma situação contra a outra só dentro de cada grupo de casos parecidos. O grupo pesa pelo que informa: um caso contra
    /// nove diz menos que cinco contra cinco.
    /// </summary>
    public Comparacao? DentroDosGrupos(IReadOnlyList<(Razao[] Uma, Razao[] Outra)> grupos)
    {
        return sorteio.Comparar(Juntar, Math.Min(ComAmostra(Todos(g => g.Uma)), ComAmostra(Todos(g => g.Outra))));

        (Razao Uma, Razao Outra) Juntar(ReadOnlySpan<int> vezes)
        {
            double naUma = 0, naOutra = 0, pesos = 0;
            foreach (var grupo in grupos)
            {
                var (uma, outra) = (Somar(grupo.Uma, vezes), Somar(grupo.Outra, vezes));
                if (uma.Amostra == 0 || outra.Amostra == 0)
                    continue;

                var peso = uma.Amostra * outra.Amostra / (uma.Amostra + outra.Amostra);
                naUma += peso * uma.Valor;
                naOutra += peso * outra.Valor;
                pesos += peso;
            }

            return (new Razao(naUma, pesos), new Razao(naOutra, pesos));
        }

        Razao[] Todos(Func<(Razao[] Uma, Razao[] Outra), Razao[]> lado) =>
            [.. partidas.Select((_, i) => grupos.Aggregate(Razao.SemAmostra, (soma, g) => soma + lado(g)[i]))];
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

    private Razao[] SoCom(string agente, Serie serie) =>
        [.. serie.Jogador.Select((r, i) => partidas[i].Agente == agente ? r : Razao.SemAmostra)];

    private Razao[]? ReferenciaPara(string agente, Serie serie)
    {
        return Com(outro => outro == agente)
            ?? (Agentes.FuncaoDe(agente) is { } funcao ? Com(outro => Agentes.FuncaoDe(outro) == funcao) : null);

        Razao[]? Com(Func<string?, bool> agenteServe) => SomarQuem(serie, (partida, lugar) =>
            partida.EDesconhecido(lugar) && agenteServe(partida.Dados.Jogadores[lugar].Agente));
    }

    /// <returns>Por partida. Nula quando não é gente bastante para servir de régua.</returns>
    private Razao[]? SomarQuem(Serie serie, Func<PartidaDoHistorico, int, bool> serve)
    {
        var somas = new Razao[partidas.Count];
        var gente = new GenteDaRegua();
        for (var i = 0; i < somas.Length; i++)
        {
            var jogadores = partidas[i].Dados.Jogadores;
            for (var lugar = 0; lugar < jogadores.Count; lugar++)
            {
                if (!serve(partidas[i], lugar) || serie.De(i, lugar) is not { Amostra: > 0 } razao)
                    continue;

                somas[i] += razao;
                if (sorteio.Todas[i] > 0)
                    gente.Contar(i, jogadores[lugar].Id);
            }
        }

        return gente.Basta ? somas : null;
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
