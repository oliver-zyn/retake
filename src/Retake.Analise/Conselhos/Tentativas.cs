namespace Retake.Analise.Conselhos;

internal enum Desfecho
{
    Resistiu,

    /// <summary>Aponta para o mesmo lado, mas sem força para dizer com certeza.</summary>
    NaoFechou,

    /// <summary>A chance de ser sorte é alta demais. Sobra, no máximo, como "fique de olho".</summary>
    QuaseCaiu,

    /// <summary>A diferença sumiu ou virou: o achado não vai para o relatório.</summary>
    Derrubou,
}

/// <param name="Teste">A pergunta que a tentativa faz.</param>
/// <param name="Resultado">O que se viu, com números.</param>
/// <param name="Desfecho">O que isso faz com o achado.</param>
/// <param name="Falta">Completa "Não é mais certo porque ...". Só quando não fechou.</param>
internal sealed record ResultadoDaTentativa(string Teste, string Resultado, Desfecho Desfecho, string Falta);

internal delegate ResultadoDaTentativa Tentativa(Banca banca, Avaliacao avaliacao);

/// <summary>Os jeitos de derrubar um achado. Cada um procura outra explicação para a diferença.</summary>
internal static class Tentativas
{
    private const double ChanceAceita = 0.05;

    /// <summary>O teto da certeza média, já descontado o número de candidatos. Acima dele, só "fique de olho".</summary>
    private const double ChanceTolerada = 0.10;

    private const int VezesContraASorte = 5000;
    private const int VezesPorGrupo = 2000;

    /// <summary>Poucas, para a forma ser quase a mesma do começo ao fim, e bastantes para caberem dois agentes.</summary>
    private const int PartidasPorEpoca = 10;

    /// <summary>Abaixo desta parte da diferença, o que sobrou já não é o mesmo achado.</summary>
    private const double ParteQueTemDeSobrar = 1 / 3.0;

    /// <summary>
    /// As metades são das partidas em que a situação aparece, e não do calendário: um agente que ele só começou a jogar
    /// no fim também tem uma metade antiga.
    /// </summary>
    public static ResultadoDaTentativa Metades(Banca banca, Avaliacao avaliacao)
    {
        const string teste = "Repete na metade antiga e na nova?";
        var c = avaliacao.Candidato;
        var partidas = banca.PartidasCom(c.Metrica, c.Recorte);
        var corte = partidas[partidas.Length / 2];
        var antiga = banca.CompararSo(i => i < corte, c.Metrica, c.Recorte, avaliacao.Regua, c.Contra)?.Diferenca;
        var nova = banca.CompararSo(i => i >= corte, c.Metrica, c.Recorte, avaliacao.Regua, c.Contra)?.Diferenca;
        if (antiga is not { } a || nova is not { } n)
        {
            return new ResultadoDaTentativa(
                teste, "Não há partidas bastantes para dividir em duas.", Desfecho.NaoFechou, "são poucas partidas para dividir em duas metades");
        }

        var menor = Math.Min(a * Math.Sign(avaliacao.Diferenca), n * Math.Sign(avaliacao.Diferenca));
        return new ResultadoDaTentativa(
            teste,
            $"Diferença de {Escrever(avaliacao, a)} na antiga e de {Escrever(avaliacao, n)} na nova.",
            menor <= 0 ? Desfecho.Derrubou
                : menor >= ParteQueTemDeSobrar * Math.Abs(avaliacao.Diferenca) ? Desfecho.Resistiu
                : Desfecho.NaoFechou,
            "em uma das metades das partidas a diferença é bem menor");
    }

    public static ResultadoDaTentativa MesmoAgente(Banca banca, Avaliacao avaliacao)
    {
        const string teste = "É por causa do agente?";
        const string falta = "contra quem joga com os mesmos agentes a diferença ainda pode ser acaso";
        var c = avaliacao.Candidato;
        if (avaliacao.Regua == Regua.Agente)
        {
            return new ResultadoDaTentativa(
                teste, "Não: a comparação já é só com quem joga com os mesmos agentes ou na mesma função.", Desfecho.Resistiu, "");
        }

        if (avaliacao.Regua == Regua.SiMesmo && c.Recorte.Dimensao != Dimensao.Agente)
            return EntreIguais(banca, avaliacao, teste, "com o mesmo agente", "parte da diferença pode ser do agente", p => p.Agente);

        if (banca.Comparar(c.Metrica, c.Recorte, Regua.Agente, c.Contra) is not { Margem: { } margem } contraOAgente)
        {
            return new ResultadoDaTentativa(
                teste, "Não há gente bastante com os mesmos agentes para comparar.", Desfecho.NaoFechou, "falta gente com os mesmos agentes para comparar");
        }

        var desfecho = Pesar(avaliacao, contraOAgente.Diferenca, margem.SeparaDoAcaso);

        // Ir melhor que os outros com o agente não muda que ele rende menos que os seus: só tira a certeza
        if (desfecho == Desfecho.Derrubou && c.Recorte.Dimensao == Dimensao.Agente)
            desfecho = Desfecho.NaoFechou;

        if (c.Contra is not null)
        {
            return new ResultadoDaTentativa(
                teste,
                $"Comparando só duelos com o mesmo agente, e tirando o que também muda para quem joga com ele, {Sobra(avaliacao, contraOAgente)}",
                desfecho,
                "parte da diferença pode ser do agente");
        }

        return new ResultadoDaTentativa(
            teste,
            $"Contra quem joga com {(c.Recorte.Dimensao == Dimensao.Agente ? c.Recorte.Nome : "os mesmos agentes")}, "
            + $"a diferença é de {Escrever(avaliacao, contraOAgente.Diferenca)}, com margem de "
            + $"{Escrever(avaliacao, margem.De)} a {Escrever(avaliacao, margem.Ate)}.",
            desfecho,
            falta);
    }

    /// <summary>Desconta o número de candidatos: testando trinta coisas, uma ou duas parecem defeito por sorte.</summary>
    public static ResultadoDaTentativa Sorte(Banca banca, Avaliacao avaliacao)
    {
        var c = avaliacao.Candidato;
        var chance = avaliacao.Regua switch
        {
            Regua.SiMesmo => Embaralhamento.ChanceTrocandoAsPartidas(
                Vantagens(banca, avaliacao), DoRecorte(banca, avaliacao), _ => null, VezesContraASorte).Chance,
            Regua.OutraSituacao => Embaralhamento.ChanceTrocandoAsSituacoes(
                banca.Serie(c.Metrica, c.Recorte)!.Jogador, banca.Serie(c.Contra!, c.Recorte)!.Jogador, VezesContraASorte),
            _ => banca.Embaralhamento.ChanceTrocandoOJogador(
                banca.Serie(c.Metrica, c.Recorte)!, avaliacao.Regua, VezesContraASorte),
        };

        var descontada = Math.Min(1, chance * avaliacao.Testados);
        var desfecho = descontada <= ChanceAceita ? Desfecho.Resistiu
            : descontada <= ChanceTolerada ? Desfecho.NaoFechou
            : Desfecho.QuaseCaiu;
        return new ResultadoDaTentativa(
            "Pode ser sorte?",
            $"Embaralhamos as partidas {Escala.Numero(VezesContraASorte, 0)} vezes para ver o que a sorte faz sozinha. "
            + $"Como testamos {avaliacao.Testados} pontos, a chance de este ser acaso é de {Porcento(descontada)}.",
            desfecho,
            $"testamos {avaliacao.Testados} pontos, e uma diferença assim ainda {(desfecho == Desfecho.QuaseCaiu ? "sai fácil" : "pode sair")} por sorte");
    }

    /// <summary>Quem defende mais, ou segura ângulo longo em um mapa só, pode ganhar mais de longe sem ter nada de errado de perto.</summary>
    public static ResultadoDaTentativa MesmoLadoDoMapa(Banca banca, Avaliacao avaliacao)
    {
        var c = avaliacao.Candidato;
        return EntreCasosIguais(
            avaliacao,
            banca.CompararDentro(
                from mapa in banca.Historico.Partidas.Select(p => p.Mapa).Distinct()
                from lado in Enum.GetValues<Lado>()
                let recorte = Recorte.NoMapa(mapa, lado)
                select (banca.Serie(c.Metrica, recorte), banca.Serie(c.Contra!, recorte))),
            "É o lado ou o mapa?",
            "do mesmo lado do mesmo mapa",
            "parte da diferença pode ser do lado ou do mapa");
    }

    /// <summary>A Vandal mata com menos tiros de longe, e a Phantom atira mais rápido de perto.</summary>
    /// <param name="porArmas">As duas situações em cada par de armas, a dele e a do inimigo.</param>
    public static Tentativa MesmasArmas(IEnumerable<(Metrica Uma, Metrica Contra)> porArmas) => (banca, avaliacao) =>
        EntreCasosIguais(
            avaliacao,
            banca.CompararDentro(porArmas.Select(m => (banca.Serie(m.Uma, Recorte.Geral), banca.Serie(m.Contra, Recorte.Geral)))),
            "É a arma?",
            "com as mesmas duas armas, a sua e a do inimigo",
            "parte da diferença pode ser da arma");

    public static ResultadoDaTentativa OutrasPausas(Banca banca, Avaliacao avaliacao)
    {
        var vantagens = Vantagens(banca, avaliacao);
        var desfecho = Desfecho.Resistiu;
        var diferencas = new List<string>();
        foreach (var pausa in Historico.OutrasPausas)
        {
            bool[] doRecorte =
                [.. banca.Historico.Partidas.Select(p => Recorte.NaSessao(p.PosicaoCom(pausa)) == avaliacao.Candidato.Recorte)];
            var (chance, _) = Embaralhamento.ChanceTrocandoAsPartidas(vantagens, doRecorte, _ => null, VezesPorGrupo);
            var diferenca = Embaralhamento.Diferenca(vantagens, doRecorte);
            diferencas.Add($"{Escrever(avaliacao, diferenca)} com {pausa.TotalMinutes:0} min");
            desfecho = (Desfecho)Math.Max((int)desfecho, (int)Pesar(avaliacao, diferenca, chance < ChanceAceita));
        }

        return new ResultadoDaTentativa(
            "Depende da pausa que separa as sessões?",
            $"Contamos uma sessão nova depois de 60 min parado. Com outras pausas: {string.Join(", ", diferencas)}.",
            desfecho,
            "depende de quanto tempo parado separa uma sessão da outra");
    }

    public static ResultadoDaTentativa MesmoHorario(Banca banca, Avaliacao avaliacao) => EntreIguais(
        banca,
        avaliacao,
        "É o horário?",
        "na mesma faixa de 4 horas do dia",
        "parte da diferença pode ser do horário",
        p => TimeZoneInfo.ConvertTime(p.Inicio, banca.Fuso).Hour / 4);

    public static ResultadoDaTentativa ForaDaPrimeira(Banca banca, Avaliacao avaliacao) => EntreIguais(
        banca,
        avaliacao,
        "É por cair na primeira da sessão?",
        "na mesma altura da sessão",
        "parte da diferença pode ser da primeira da sessão",
        p => p.PosicaoNaSessao == 1);

    /// <summary>
    /// Quem joga um agente por fases pode ter pegado uma fase ruim, e não um agente ruim. Sem outros agentes na mesma
    /// época, ou quando as épocas não concordam entre si, não há como separar as duas coisas.
    /// </summary>
    public static ResultadoDaTentativa ForaDaFase(Banca banca, Avaliacao avaliacao)
    {
        const string teste = "É só uma fase?";
        var naEpoca = Embaralhamento.DentroDasEpocas(
            Vantagens(banca, avaliacao), DoRecorte(banca, avaliacao), PartidasPorEpoca, VezesPorGrupo);

        // Se o acaso sozinho alcança a diferença inteira, a comparação não diria nada
        if (naEpoca is not { } n || n.Acaso > Math.Abs(avaliacao.Diferenca))
        {
            return new ResultadoDaTentativa(
                teste,
                "Não dá para saber: as partidas com outros agentes na mesma época são poucas ou variam demais.",
                Desfecho.QuaseCaiu,
                $"as partidas com outros agentes na mesma época são poucas ou variam demais, e pode ter sido só uma fase {(avaliacao.Forte ? "boa" : "ruim")}");
        }

        return new ResultadoDaTentativa(
            teste,
            $"Comparando só partidas da mesma época, de {PartidasPorEpoca} em {PartidasPorEpoca}, sobra uma diferença de {Escrever(avaliacao, n.Diferenca)}.",
            Pesar(avaliacao, n.Diferenca, n.Chance < ChanceAceita),
            "parte da diferença pode ser da fase");
    }

    /// <summary>Quem abre mais rounds faz mais FB e toma mais FD. Só é defeito, ou virtude, se a conta toda pender.</summary>
    public static ResultadoDaTentativa AberturaInteira(Banca banca, Avaliacao avaliacao)
    {
        const string teste = "É só estilo de quem abre o round?";
        const string falta = "FB e FD juntos ainda não pendem claramente para um lado";
        if (banca.Comparar(Metricas.SaldoDeAbertura, avaliacao.Candidato.Recorte, avaliacao.Regua) is not { Margem: { } margem } abertura)
            return new ResultadoDaTentativa(teste, "Não há amostra para somar FB e FD.", Desfecho.NaoFechou, falta);

        var aCada10 = abertura.Diferenca * banca.Custos.RoundsEmDezPartidas
            * banca.Custos.CasosPorRound(Metricas.SaldoDeAbertura, avaliacao.Candidato.Recorte);
        var mesmoLado = abertura.Diferenca > 0 == avaliacao.Forte && abertura.Diferenca != 0;
        return new ResultadoDaTentativa(
            teste,
            $"Somando as FB e tirando as FD, a cada 10 partidas você fica com {Escala.Numero(Math.Abs(aCada10), 1)} "
            + $"{(aCada10 < 0 ? "a menos" : "a mais")} que quem joga com os mesmos agentes.",
            !mesmoLado ? Desfecho.Derrubou : margem.SeparaDoAcaso ? Desfecho.Resistiu : Desfecho.NaoFechou,
            falta);
    }

    /// <summary>Compara só partidas parecidas entre si e vê o que sobra da diferença.</summary>
    private static ResultadoDaTentativa EntreIguais(
        Banca banca, Avaliacao avaliacao, string teste, string onde, string falta, Func<PartidaDoHistorico, object?> grupo)
    {
        var (chance, resta) = Embaralhamento.ChanceTrocandoAsPartidas(
            Vantagens(banca, avaliacao), DoRecorte(banca, avaliacao), i => grupo(banca.Historico.Partidas[i]), VezesPorGrupo);

        return new ResultadoDaTentativa(
            teste,
            $"Comparando só partidas {onde}, sobra uma diferença de {Escrever(avaliacao, resta)}.",
            Pesar(avaliacao, resta, chance < ChanceAceita),
            falta);
    }

    /// <summary>O mesmo, para o que muda dentro da partida: em vez de partidas parecidas, duelos parecidos.</summary>
    private static ResultadoDaTentativa EntreCasosIguais(
        Avaliacao avaliacao, Comparacao? dentro, string teste, string quais, string falta) =>
        dentro is not { Margem: { } margem }
            ? new ResultadoDaTentativa(teste, $"Não há duelos bastantes {quais} para comparar.", Desfecho.NaoFechou, falta)
            : new ResultadoDaTentativa(
                teste,
                $"Comparando só duelos {quais}, {Sobra(avaliacao, dentro)}",
                Pesar(avaliacao, dentro.Diferenca, margem.SeparaDoAcaso),
                falta);

    private static string Sobra(Avaliacao avaliacao, Comparacao comparacao) =>
        $"sobra uma diferença de {Escrever(avaliacao, comparacao.Diferenca)}, com margem de "
        + $"{Escrever(avaliacao, comparacao.Margem!.Value.De)} a {Escrever(avaliacao, comparacao.Margem.Value.Ate)}.";

    private static Desfecho Pesar(Avaliacao avaliacao, double sobrou, bool separaDoAcaso)
    {
        if (sobrou * Math.Sign(avaliacao.Diferenca) < ParteQueTemDeSobrar * Math.Abs(avaliacao.Diferenca))
            return Desfecho.Derrubou;

        return separaDoAcaso ? Desfecho.Resistiu : Desfecho.NaoFechou;
    }

    private static Razao[] Vantagens(Banca banca, Avaliacao avaliacao) =>
        Reguas.VantagemPorPartida(banca.Serie(avaliacao.Candidato.Metrica, Recorte.Geral)!);

    private static bool[] DoRecorte(Banca banca, Avaliacao avaliacao)
    {
        var doRecorte = banca.PartidasCom(avaliacao.Candidato.Metrica, avaliacao.Candidato.Recorte).ToHashSet();
        return [.. Enumerable.Range(0, banca.Historico.Partidas.Count).Select(doRecorte.Contains)];
    }

    private static string Escrever(Avaliacao avaliacao, double diferenca) =>
        avaliacao.Unidade.EscreverDiferenca(diferenca * avaliacao.Fator);

    private static string Porcento(double chance) =>
        chance < 0.001 ? "menos de 0,1%" : Escala.Numero(100 * chance, 1) + "%";
}
