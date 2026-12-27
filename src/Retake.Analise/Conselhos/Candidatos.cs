namespace Retake.Analise.Conselhos;

/// <summary>
/// Tudo o que pode virar conselho. Um candidato novo entra aqui, com a medida, a régua e os textos; o motor não muda.
/// </summary>
internal static class Candidatos
{
    private const string Sessao = "sessao";
    private const string Abertura = "abertura";
    private const string Junto = "junto";
    private const string Duelo = "duelo";

    private static readonly Distancia Perto = new(
        "perto",
        "de perto, até 10 m",
        Metricas.DueloPerto,
        "De perto, entre com a mira já no canto",
        "Você entra correndo ou abre dois ângulos de uma vez, e o inimigo atira primeiro.",
        new Treino(
            "15 minutos de entrada de canto",
            "10 minutos numa partida personalizada, entrando em cada site com a mira já no canto, um ângulo por vez. Depois 5 minutos de DM só de perto: pare, spray curto e reposiciona.",
            "Entre nos sites com a mira já no canto. Depois, DM só de perto."));

    private static readonly Distancia Media = new(
        "medio",
        "a média distância, de 10 a 25 m",
        Metricas.DueloMedio,
        "A média distância, pare antes de atirar",
        "Você começa a atirar antes de parar de andar.",
        new Treino(
            "15 minutos de parar e atirar",
            "5 minutos de bots no range andando de lado: pare e só então atire. Depois 10 minutos de DM com rajadas de dois ou três tiros, sempre parado.",
            "Bots andando de lado: pare e só então atire. Depois, DM."));

    private static readonly Distancia Longe = new(
        "longe",
        "de longe, a mais de 25 m",
        Metricas.DueloLonge,
        "De longe, atire de um em um e saia",
        "Você segura o spray a uma distância em que ele não acerta, ou fica no aberto depois do primeiro tiro.",
        new Treino(
            "15 minutos de duelo de longe",
            "5 minutos de bots no range, na maior distância, um tiro por vez. Depois 10 minutos de DM só em ângulo longo: um ou dois tiros e volte para trás da parede.",
            "Bots na maior distância, um tiro por vez. Depois, DM de longe."));

    /// <summary>Com tantas partidas com o agente, falta de prática já não explica ir mal com ele.</summary>
    private const int PartidasDeQuemTemPratica = 30;

    public static IReadOnlyList<Candidato> Para(Historico historico) =>
    [
        PrimeiraDaSessao,
        DaQuartaEmDiante,
        .. AgentesDe(historico).Select(NoAgente),
        FirstDeath(Lado.Ataque, "Espere a flash para entrar no ataque",
            "Você entra ou abre o ângulo antes de a flash ou a smoke sair, a sua ou a do time.",
            new Treino(
                "10 minutos de entrada com um aliado",
                "Numa partida personalizada, entre dez vezes em cada site logo depois da flash ou da smoke, nunca antes.",
                "Numa personalizada, entre logo depois da flash, nunca antes.")),
        FirstDeath(Lado.Defesa, "Na defesa, atire e troque de ângulo",
            "Você segura o mesmo ângulo depois de ser visto, ou avança sem ninguém para fazer o trade.",
            new Treino(
                "10 minutos de DM trocando de ângulo",
                "Depois de cada duelo, ganho ou perdido, mude de lugar antes do próximo. Nunca dois peeks seguidos no mesmo ângulo.",
                "Depois de cada duelo, mude de lugar antes do próximo.")),
        FirstBlood(Lado.Ataque, "Dispute mais aberturas no ataque",
            "Você espera o time abrir e chega quando o primeiro duelo já acabou."),
        FirstBlood(Lado.Defesa, "Na defesa, pegue o primeiro duelo",
            "Você joga recuado e deixa o ataque ganhar espaço de graça."),
        TradeFeito,
        TradeRecebido,
        MorteIsolada,
        DueloA(Perto),
        DueloA(Media),
        DueloA(Longe),
        .. RifleNaPiorDistancia(historico),
        PosPlant,
        Retake,
        Clutch,
        CompraFraca,
        Eco,
        .. Metricas.HeadshotsPorArma.Keys.Select(MiraCom),
        Habilidades,
    ];

    private static Candidato PrimeiraDaSessao { get; } = NaSessao(1) with
    {
        Id = "primeira-da-sessao",
        Nome = "Saldo da primeira da sessão",
        RotuloDoValor = "na primeira",
        Fraco = f => new Conserto(
            "Aqueça antes da primeira",
            $"Na primeira partida da sessão você rende menos que nas outras: {f.Distancia} a menos a cada 10 primeiras partidas{f.MesmoAssim}.",
            NasPrimeiras(f, "a menos"),
            "a primeira partida da sessão",
            "Falta de aquecimento: você entra frio e só engrena depois.",
            new Treino(
                "15 minutos antes da ranked",
                "5 minutos de bots no range e 10 minutos de DM, com a arma que você mais compra. Só depois entre na fila.",
                "5 minutos de bots no range e 10 minutos de DM."))
        {
            Ressalva = "As partidas mostram a queda, não o motivo. Se aquecer e nada mudar, não era isso.",
        },
        Forte = f => new Elogio(
            "Mantenha o que você faz antes da primeira",
            $"Na primeira partida da sessão você rende mais que nas outras: {f.Distancia} a mais a cada 10 primeiras partidas{f.MesmoAssim}.",
            NasPrimeiras(f, "a mais"),
            "a primeira partida da sessão"),
    };

    private static Candidato DaQuartaEmDiante { get; } = NaSessao(4) with
    {
        Id = "quarta-da-sessao-em-diante",
        Nome = "Saldo da quarta partida seguida em diante",
        RotuloDoValor = "da quarta em diante",
        Fraco = f => new Conserto(
            "Pare depois da terceira",
            $"Da quarta partida seguida em diante você rende menos que antes: {f.Distancia} a menos a cada 10 dessas partidas{f.MesmoAssim}.",
            DaQuarta(f, "a menos"),
            "o que vem depois da terceira partida seguida",
            "Cansaço: a atenção cai antes de você perceber.",
            new Treino(
                "Pausa de 10 minutos depois da terceira",
                "Levante, beba água e fique longe da tela. Volte só se ainda estiver com vontade; senão, acabou por hoje.",
                "Fique longe da tela. Volte só se ainda estiver com vontade.")),
        Forte = f => new Elogio(
            "Deixe tempo para mais de três partidas",
            $"Da quarta partida seguida em diante você rende mais que antes: {f.Distancia} a mais a cada 10 dessas partidas{f.MesmoAssim}.",
            DaQuarta(f, "a mais"),
            "o fim das sessões longas"),
    };

    private static Candidato TradeFeito { get; } = new()
    {
        Id = "trade-feito",
        Nome = "Trades feitos",
        Historia = Junto,
        Metrica = Metricas.TradeFeito,
        Termos = ["trades"],
        Regua = Regua.Agente,
        Peso = c => c.CasosPorRound(Metricas.TradeFeito, Recorte.Geral) * c.Kill,
        Fraco = f => new Conserto(
            "Mire em quem acabou de matar seu aliado",
            $"Quando um aliado morre perto, você faz o trade em {f.Valor} das vezes. Quem joga com os mesmos agentes, em {f.Referencia}.",
            TradesFeitos(f),
            "o trade que você não faz",
            "Você está perto, mas olhando para outro lado, ou recua quando o aliado cai.",
            new Treino(
                "10 minutos de trade no Team Deathmatch",
                "Escolha um aliado e fique a um passo dele a partida toda. Ele trocou tiro, você mira em quem atirou nele.",
                "Fique a um passo de um aliado e mire em quem atirar nele.")),
        Forte = f => new Elogio(
            "Continue entrando junto para fazer o trade",
            $"Quando um aliado morre perto, você faz o trade em {f.Valor} das vezes. Quem joga com os mesmos agentes, em {f.Referencia}.",
            TradesFeitos(f),
            "fazer o trade"),
    };

    private static Candidato TradeRecebido { get; } = new()
    {
        Id = "trade-recebido",
        Nome = "Mortes com trade",
        Historia = Junto,
        Metrica = Metricas.TradeRecebido,
        Termos = ["trades"],
        Regua = Regua.Agente,
        Peso = c => c.CasosPorRound(Metricas.TradeRecebido, Recorte.Geral) * c.Kill,
        Fraco = f => new Conserto(
            "Só dê peek com alguém para fazer o trade",
            $"Das suas mortes, {f.Valor} têm trade. De quem joga com os mesmos agentes, {f.Referencia}.",
            MortesComTrade(f),
            "a morte sem trade",
            "Você briga onde o time não enxerga, ou antes de ele chegar.",
            new Treino(
                "10 minutos de peek em dupla no Team Deathmatch",
                "Só dê peek com um aliado olhando o mesmo ângulo que você. Ninguém olhando, espere ou mude de lugar.",
                "Só dê peek com um aliado olhando o mesmo ângulo que você.")),
        Forte = f => new Elogio(
            "Continue brigando onde o time alcança",
            $"Das suas mortes, {f.Valor} têm trade. De quem joga com os mesmos agentes, {f.Referencia}.",
            MortesComTrade(f),
            "morrer com trade"),
    };

    private static Candidato MorteIsolada { get; } = new()
    {
        Id = "morte-isolada",
        Nome = "Mortes isoladas",
        Historia = Junto,
        PuxaAHistoria = true,
        Metrica = Metricas.MorteIsolada,
        Regua = Regua.Agente,
        MaiorEMelhor = false,
        Peso = c => c.CasosPorRound(Metricas.MorteIsolada, Recorte.Geral) * c.MorteIsolada,
        Fraco = f => new Conserto(
            "Chegue perto do time antes do duelo",
            $"Em {f.Valor} das suas mortes o aliado mais perto estava a 25 m ou mais. Com os mesmos agentes, o normal é {f.Referencia}.",
            $"{f.Curtos.Valor} das suas mortes são longe do time. O normal: {f.Curtos.Referencia}.",
            "a morte longe do time",
            "Lurk ou rotação longa demais: quando o duelo começa, ninguém chega a tempo.",
            new Treino(
                "10 minutos de minimapa no Team Deathmatch",
                "Antes de cada duelo, olhe o minimapa. Sem aliado perto, recue até ter um e só então brigue.",
                "Olhe o minimapa antes do duelo. Sem aliado perto, recue.")),
        Forte = f => new Elogio(
            "Continue jogando perto do time",
            $"Só {f.Valor} das suas mortes são a 25 m ou mais de um aliado. Com os mesmos agentes, o normal é {f.Referencia}.",
            $"Só {f.Curtos.Valor} das suas mortes são longe do time. O normal: {f.Curtos.Referencia}.",
            "jogar perto do time"),
    };

    private static Candidato PosPlant { get; } = new()
    {
        Id = "pos-plant",
        Nome = "Saldo no pós-plant",
        Historia = "pos-plant",
        Metrica = Metricas.SaldoNoPosPlant,
        Termos = [Explicacoes.Saldo],
        Regua = Regua.Partida,
        Peso = c => c.CasosPorRound(Metricas.SaldoNoPosPlant, Recorte.Geral),
        Fraco = f => new Conserto(
            "No pós-plant, deixe o defuse vir até você",
            "No ataque, com a spike plantada, você rende menos que os outros da partida.",
            "No ataque, com a spike plantada, você rende menos que os outros.",
            "o pós-plant",
            "Você sai para caçar kill quando o tempo já joga a seu favor.",
            new Treino(
                "15 minutos de pós-plant",
                "Numa partida personalizada, plante e ache dois lugares por site de onde dá para ver a spike e fugir. Decore um por mapa.",
                "Ache dois lugares por site de onde dá para ver a spike e fugir.")),
        Forte = f => new Elogio(
            "Continue jogando o pós-plant com calma",
            "No ataque, com a spike plantada, você rende mais que os outros da partida.",
            "No ataque, com a spike plantada, você rende mais que os outros.",
            "o pós-plant"),
    };

    private static Candidato Retake { get; } = new()
    {
        Id = "retake",
        Nome = "Saldo no retake",
        Historia = "retake",
        Metrica = Metricas.SaldoNoRetake,
        Termos = [Explicacoes.Saldo],
        Regua = Regua.Partida,
        Peso = c => c.CasosPorRound(Metricas.SaldoNoRetake, Recorte.Geral),
        Fraco = f => new Conserto(
            "No retake, espere o time para entrar",
            "Na defesa, com a spike plantada, você rende menos que os outros da partida.",
            "Na defesa, com a spike plantada, você rende menos que os outros.",
            "o retake",
            "Você entra sozinho, um de cada vez, em vez de junto com o time.",
            new Treino(
                "15 minutos de retake",
                "Numa partida personalizada, faça a rota de retake de cada site do seu pior mapa e conte os segundos até a spike. É o tempo que dá para esperar.",
                "Faça a rota de cada site e conte os segundos até a spike.")),
        Forte = f => new Elogio(
            "Continue indo para o retake",
            "Na defesa, com a spike plantada, você rende mais que os outros da partida.",
            "Na defesa, com a spike plantada, você rende mais que os outros.",
            "o retake"),
    };

    private static Candidato Clutch { get; } = new()
    {
        Id = "clutch",
        Nome = "Clutch contra o esperado",
        Historia = "clutch",
        Metrica = Metricas.Clutch,
        Regua = Regua.Partida,
        Peso = c => c.CasosPorRound(Metricas.Clutch, Recorte.Geral),
        Fraco = f => new Conserto(
            "No clutch, pegue um duelo de cada vez",
            "Sozinho contra um ou mais, você ganha menos rounds do que os outros da partida, já descontada a chance que havia em cada clutch.",
            "Sozinho contra um ou mais, você ganha menos que os outros.",
            "o clutch",
            "Pressa: você se mostra para dois inimigos ao mesmo tempo.",
            new Treino(
                "10 minutos de DM só com 1v1",
                "Antes de cada peek, escolha um ângulo que mostre um inimigo só. Apareceram dois, recue e comece de novo.",
                "Antes do peek, escolha um ângulo que mostre um inimigo só.")),
        Forte = f => new Elogio(
            "Continue jogando o clutch sem pressa",
            "Sozinho contra um ou mais, você ganha mais rounds do que os outros da partida, já descontada a chance que havia em cada clutch.",
            "Sozinho contra um ou mais, você ganha mais que os outros.",
            "o clutch"),
    };

    private static Candidato CompraFraca { get; } = new()
    {
        Id = "compra-fraca",
        Nome = "Compra fraca com o time em full buy",
        Historia = "economia",
        Metrica = Metricas.CompraFraca,
        Regua = Regua.Partida,
        MaiorEMelhor = false,
        Peso = c => c.CasosPorRound(Metricas.CompraFraca, Recorte.Geral) * c.CompraFraca,
        Fraco = f => new Conserto(
            "Compre junto com o time",
            $"Com o time em full buy, você entra com compra fraca em {f.Valor} dos rounds. Os outros da partida, em {f.Referencia}.",
            $"Time em full buy, e você com compra fraca em {f.Curtos.Valor} dos rounds. Os outros, {f.Curtos.Referencia}.",
            "a compra fora do time",
            "Você força sozinho num round e fica sem dinheiro no seguinte.",
            new Treino(
                "Três segundos na tela de compra",
                "Nas próximas partidas, antes de comprar, olhe o dinheiro dos quatro. Se dois não têm full buy, guarde; se têm, peça uma arma.",
                "Olhe o dinheiro dos quatro. Se dois não têm full buy, guarde.")),
        Forte = f => new Elogio(
            "Continue comprando junto com o time",
            $"Com o time em full buy, você entra com compra fraca em só {f.Valor} dos rounds. Os outros da partida, em {f.Referencia}.",
            $"Compra fraca em só {f.Curtos.Valor} dos rounds de full buy. Os outros, {f.Curtos.Referencia}.",
            "comprar junto com o time"),
    };

    private static Candidato Eco { get; } = new()
    {
        Id = "eco",
        Nome = "Kills em eco por partida",
        Historia = "eco",
        Metrica = Metricas.KillsEmEco,
        Regua = Regua.Partida,
        Peso = c => c.CasosPorRound(Metricas.KillsEmEco, Recorte.Geral) * c.Kill,
        Fraco = f => new Conserto(
            "No eco, espere o inimigo chegar perto",
            KillsEmEco(f, "a menos"),
            PorPartida("Kills em eco", f),
            "o eco",
            "Você aceita duelo de longe, onde a arma barata perde para o rifle.",
            new Treino(
                "10 minutos de DM de pistola",
                "Só Ghost ou Sheriff, e só duelo a menos de 15 m: escolha cantos fechados e espere.",
                "Só Ghost ou Sheriff, e só duelo a menos de 15 m.")),
        Forte = f => new Elogio(
            "Continue arrancando kill no eco",
            KillsEmEco(f, "a mais"),
            PorPartida("Kills em eco", f),
            "o eco"),
    };

    private static Candidato Habilidades { get; } = new()
    {
        Id = "habilidades",
        Nome = "Habilidades por partida",
        Historia = "habilidades",
        Metrica = Metricas.Habilidades,
        Regua = Regua.Agente,
        Peso = c => c.CasosPorRound(Metricas.Habilidades, Recorte.Geral)
            * c.SaldoPorUnidade(Metricas.Habilidades, Metricas.Saldo),
        Fraco = f => new Conserto(
            "Gaste as habilidades antes do duelo",
            HabilidadesUsadas(f, "a menos"),
            PorPartida("Habilidades", f),
            "a habilidade que sobra no fim do round",
            "Você guarda para depois, e o round acaba com elas na mão.",
            new Treino(
                "15 minutos com o agente que você mais joga",
                "Numa partida personalizada, decore dois usos por site: um para entrar e um para segurar. Use os dois em todo round.",
                "Decore dois usos por site: um para entrar e um para segurar.")),
        Forte = f => new Elogio(
            "Continue gastando as habilidades",
            HabilidadesUsadas(f, "a mais"),
            PorPartida("Habilidades", f),
            "o uso das habilidades"),
    };

    private static Candidato NaSessao(int posicao) => new()
    {
        Id = "",
        Nome = "",
        Historia = Sessao,
        Metrica = Metricas.Saldo,
        Recorte = Recorte.NaSessao(posicao),
        Termos = [Explicacoes.Sessao, Explicacoes.Saldo],
        Regua = Regua.SiMesmo,
        Peso = c => c.CasosPorRound(Metricas.Saldo, Recorte.NaSessao(posicao)),
        OutrasTentativas = [Tentativas.OutrasPausas, Tentativas.MesmoHorario],
        Grafico = Graficos.Vantagem(
            "Saldo por partida da sessão", Enumerable.Range(1, 4).Select(Recorte.NaSessao)),
        Apoios = [Apoios.Vitorias, Apoios.KillsAMais],
    };

    private static Candidato NoAgente(string agente) => new()
    {
        Id = "agente-" + ParaEndereco(agente),
        Nome = $"Saldo com {agente}",
        Agente = agente,
        Historia = "agente-" + ParaEndereco(agente),
        Metrica = Metricas.Saldo,
        Recorte = Recorte.ComAgente(agente),
        Termos = [Explicacoes.Saldo],
        Regua = Regua.SiMesmo,
        RotuloDoValor = $"com {agente}",
        RotuloDoResto = "outros agentes",
        Peso = c => c.CasosPorRound(Metricas.Saldo, Recorte.ComAgente(agente)),
        OutrasTentativas = [Tentativas.ForaDaPrimeira, Tentativas.ForaDaFase],
        Grafico = (banca, candidato) =>
            Graficos.Vantagem("Saldo por agente", AgentesDe(banca.Historico).Select(Recorte.ComAgente), doMaiorParaOMenor: true)(banca, candidato),
        Apoios = [Apoios.Vitorias, Apoios.KillsAMais],
        Fraco = f => f.Partidas < PartidasDeQuemTemPratica ? SemPratica(agente, f) : ComPratica(agente, f),
        Forte = f => new Elogio(
            f.SoContraSiMesmo ? $"Entre os seus agentes, prefira {agente}"
                : f.ParteDasPartidas >= 0.5 ? $"Continue escolhendo {agente}"
                : $"Escolha {agente} sempre que der",
            $"Em {f.Partidas} partidas com {agente}, você rendeu mais que com os seus outros agentes: {f.Distancia} a mais a cada 10 dessas partidas{f.MesmoAssim}.",
            DezCom(agente, f, "a mais"),
            $"jogar com {agente}"),
    };

    /// <summary>Nem toda partida tem os mesmos rounds de eco: a conta é a da média dele, e a frase diz qual é.</summary>
    private static string KillsEmEco(Fatos f, string lado) =>
        $"Em eco e pistol, você faz {Escala.Contar(f.Tamanho, "kill", "kills")} {lado} por partida que os outros: {f.Valor} contra {f.Referencia}. "
        + $"É a conta de uma partida média sua, com {Escala.Rounds(f.CasosPorPartida)} desses.";

    private static string HabilidadesUsadas(Fatos f, string lado) =>
        $"Você usa {Escala.Contar(f.Tamanho, "habilidade", "habilidades")} {lado} por partida que quem joga com os mesmos agentes: "
        + $"{f.Valor} contra {f.Referencia}, em partidas do mesmo tamanho.";

    private static Conserto SemPratica(string agente, Fatos f) => new(
        // Quem ainda vai melhor que a partida não precisa largar o agente
        f.SoContraSiMesmo ? TrocarQuandoDer(agente) : $"Tire {agente} da ranked por enquanto",
        RendeMenos(agente, f),
        DezCom(agente, f, "a menos"),
        $"jogar com {agente}",
        "Pouca prática recente com o kit: a cabeça fica nas habilidades e não no duelo.",
        new Treino(
            $"20 minutos com {agente} fora da ranked",
            $"10 minutos no range com o kit e 10 minutos de DM com {agente}. Volte para a ranked quando as habilidades saírem sem pensar.",
            "10 minutos no range com o kit e 10 minutos de DM."));

    private static Conserto ComPratica(string agente, Fatos f) => new(
        TrocarQuandoDer(agente),
        RendeMenos(agente, f),
        DezCom(agente, f, "a menos"),
        $"jogar com {agente}",
        $"Com {f.Partidas} partidas, falta de prática não explica. O que {agente} pede no round talvez não combine com o seu jeito de jogar.",
        new Treino(
            $"15 minutos revendo uma derrota com {agente}",
            "Olhe só as suas mortes: onde você estava e que habilidade ainda tinha. Escolha uma coisa para mudar na próxima.",
            "Olhe só as suas mortes e escolha uma coisa para mudar."));

    private static string DezCom(string agente, Fatos f, string lado) =>
        $"A cada 10 partidas de {agente}, {f.Curtos.Distancia} {lado}{(f.SoContraSiMesmo ? " que com os outros agentes" : "")}.";

    private static string NasPrimeiras(Fatos f, string lado) =>
        $"A cada 10 primeiras partidas, {f.Curtos.Distancia} {lado} que nas outras.";

    private static string DaQuarta(Fatos f, string lado) =>
        $"A cada 10 partidas da quarta em diante, {f.Curtos.Distancia} {lado} que antes.";

    private static string TradesFeitos(Fatos f) => $"Trade em {f.Curtos.Valor} das vezes. Os outros, {f.Curtos.Referencia}.";

    private static string MortesComTrade(Fatos f) => $"{f.Curtos.Valor} das suas mortes têm trade. As dos outros, {f.Curtos.Referencia}.";

    private static string PorPartida(string oQue, Fatos f) => $"{oQue} por partida: {f.Curtos.Valor}. Os outros, {f.Curtos.Referencia}.";

    private static string FirstBloods(Fatos f, Lado lado) =>
        $"FB em {f.Curtos.Valor} dos rounds de {NomeDo(lado)}. Os outros, {f.Curtos.Referencia}.";

    private static string DuelosGanhos(Distancia distancia, Fatos f) =>
        $"Você ganha {f.Curtos.Valor} {NoComeco(distancia)}. Os outros, {f.Curtos.Referencia}.";

    private static string Headshots(Fatos f) =>
        $"Seu HS% é {f.Curtos.Valor}. {(f.MesmoElo ? "No seu elo" : "Os outros")}, {f.Curtos.Referencia}.";

    private static string TrocarQuandoDer(string agente) => $"Troque {agente} por outro agente quando der";

    private static string RendeMenos(string agente, Fatos f) =>
        $"Em {f.Partidas} partidas com {agente}, você rendeu menos que com os seus outros agentes: {f.Distancia} a menos a cada 10 dessas partidas{f.MesmoAssim}.";

    private static Candidato FirstDeath(Lado lado, string titulo, string palpite, Treino treino) => new()
    {
        Id = $"fd-{NomeDo(lado)}",
        Nome = $"FD {No(lado)}",
        Historia = Abertura,
        Metrica = Metricas.FirstDeath,
        Termos = ["fd"],
        Recorte = RecorteDo(lado),
        Regua = Regua.Agente,
        MaiorEMelhor = false,
        Peso = c => c.CasosPorRound(Metricas.FirstDeath, RecorteDo(lado)) * c.FirstDeath(lado),
        OutrasTentativas = [Tentativas.AberturaInteira],
        Grafico = Graficos.Diferenca(
            "FD por lado", Metricas.FirstDeath, [("Ataque", Recorte.Ataque), ("Defesa", Recorte.Defesa)]),
        Fraco = f => new Conserto(
            titulo,
            $"Você toma a FD em {f.Valor} dos rounds de {NomeDo(lado)}. Quem joga com os mesmos agentes, em {f.Referencia}.",
            $"FD em {f.Curtos.Valor} dos rounds de {NomeDo(lado)}. Os outros, {f.Curtos.Referencia}.",
            $"a FD {No(lado)}",
            palpite,
            treino),
        Forte = f => new Elogio(
            lado == Lado.Ataque ? "Continue entrando na hora certa no ataque" : "Continue segurando vivo o começo da defesa",
            $"Você toma a FD em só {f.Valor} dos rounds de {NomeDo(lado)}. Quem joga com os mesmos agentes, em {f.Referencia}.",
            $"FD em só {f.Curtos.Valor} dos rounds de {NomeDo(lado)}. Os outros, {f.Curtos.Referencia}.",
            $"não tomar a FD {No(lado)}"),
    };

    private static Candidato FirstBlood(Lado lado, string titulo, string palpite) => new()
    {
        Id = $"fb-{NomeDo(lado)}",
        Nome = $"FB {No(lado)}",
        Historia = Abertura,
        Metrica = Metricas.FirstBlood,
        Termos = ["fb"],
        Recorte = RecorteDo(lado),
        Regua = Regua.Agente,
        Peso = c => c.CasosPorRound(Metricas.FirstBlood, RecorteDo(lado)) * c.FirstBlood(lado),
        OutrasTentativas = [Tentativas.AberturaInteira],
        Grafico = Graficos.Diferenca(
            "FB por lado", Metricas.FirstBlood, [("Ataque", Recorte.Ataque), ("Defesa", Recorte.Defesa)]),
        Fraco = f => new Conserto(
            titulo,
            $"Você faz a FB em {f.Valor} dos rounds de {NomeDo(lado)}. Quem joga com os mesmos agentes, em {f.Referencia}.",
            FirstBloods(f, lado),
            $"a FB que falta {No(lado)}",
            palpite,
            new Treino(
                "15 minutos de DM procurando o duelo",
                "Não segure ângulo: ande até o próximo inimigo, pare e atire primeiro. Conte só as kills em que você viu antes.",
                "Ande até o inimigo, pare e atire primeiro.")),
        Forte = f => new Elogio(
            $"Continue abrindo o round {No(lado)}",
            $"Você faz a FB em {f.Valor} dos rounds de {NomeDo(lado)}. Quem joga com os mesmos agentes, em {f.Referencia}.",
            FirstBloods(f, lado),
            $"a FB {No(lado)}"),
    };

    private static Candidato DueloA(Distancia distancia) => new()
    {
        Id = "duelo-" + distancia.Id,
        Nome = $"Duelos ganhos {distancia.Onde}",
        Historia = Duelo,
        PodeSeSeparar = true,
        Metrica = distancia.Duelo,
        Regua = Regua.Partida,
        Peso = c => c.CasosPorRound(distancia.Duelo, Recorte.Geral) * c.Duelo,
        Grafico = Graficos.DuasTaxas(
            "Duelos ganhos por distância",
            "De cada 100 duelos, quantos você ganha e quantos os outros nove da partida ganham.",
            [("Perto", Metricas.DueloPerto), ("Médio", Metricas.DueloMedio), ("Longe", Metricas.DueloLonge)]),
        Fraco = f => new Conserto(
            distancia.Titulo,
            $"Você ganha {f.Valor} dos duelos {distancia.Onde}. Os outros da partida, {f.Referencia}.",
            DuelosGanhos(distancia, f),
            $"o duelo {distancia.Onde}",
            distancia.Palpite,
            distancia.Treino),
        Forte = f => new Elogio(
            $"Procure o duelo {distancia.Onde}",
            $"Você ganha {f.Valor} dos duelos {distancia.Onde}. Os outros da partida, {f.Referencia}.",
            DuelosGanhos(distancia, f),
            $"o duelo {distancia.Onde}"),
    };

    /// <summary>
    /// De perto contra de longe é uma pergunta só: entra um candidato, o da distância em que ele vai pior. Os dois lados dela
    /// contariam em dobro no desconto por ter procurado muito.
    /// </summary>
    private static IEnumerable<Candidato> RifleNaPiorDistancia(Historico historico)
    {
        if (EscolhaDeArma.DuelosDeRifle(historico) is not { } duelos)
            return [];

        return duelos.Perto.Valor < duelos.Longe.Valor
            ? [RifleA(Perto, Metricas.RiflePerto, Longe, Metricas.RifleLonge, Metricas.RiflesPorArmas)]
            : [RifleA(Longe, Metricas.RifleLonge, Perto, Metricas.RiflePerto, Metricas.RiflesPorArmas.Select(m => (m.Longe, m.Perto)))];
    }

    private static Candidato RifleA(
        Distancia pior, Metrica naPior, Distancia melhor, Metrica naMelhor, IEnumerable<(Metrica Pior, Metrica Melhor)> porArmas) => new()
        {
            Id = "rifle-" + pior.Id,
            Nome = $"Duelos de Vandal e Phantom {pior.Onde}",
            // Fora da história do duelo: mira ruim pesa em toda distância, e não explica ir pior em uma delas
            Historia = "distancia",
            NaoCabeCom = a => a.Candidato.Metrica == pior.Duelo || (!a.Forte && a.Candidato.Metrica == melhor.Duelo),
            Metrica = naPior,
            Contra = naMelhor,
            Regua = Regua.OutraSituacao,
            RotuloDoValor = NoComeco(pior),
            RotuloDoResto = NoComeco(melhor),
            Peso = c => c.CasosPorRound(naPior, Recorte.Geral) * c.Duelo,
            OutrasTentativas = [Tentativas.MesmoLadoDoMapa, Tentativas.MesmasArmas(porArmas)],
            // Sem gráfico, a prova mostra as duas taxas dele e a margem entre elas. As dos outros responderiam outra pergunta
            Fraco = f => new Conserto(
                pior.Titulo,
                $"Com os dois de Vandal ou Phantom, você ganha {f.Valor} dos duelos {pior.Onde}, e {f.Referencia} {melhor.Onde}.",
                $"De rifle, você ganha {f.Curtos.Valor} {NoComeco(pior)} e {f.Curtos.Referencia} {NoComeco(melhor)}.",
                $"o duelo de Vandal ou Phantom {pior.Onde}",
                pior.Palpite,
                pior.Treino),
        };

    /// <summary>"de perto, até 10 m" vira "de perto".</summary>
    private static string NoComeco(Distancia distancia) => distancia.Onde.Split(',')[0];

    private static Candidato MiraCom(string arma) => new()
    {
        Id = "mira-" + ParaEndereco(arma),
        Nome = $"HS% de {arma}",
        Historia = Duelo,
        PuxaAHistoria = true,
        PodeSeSeparar = true,
        Metrica = Metricas.HeadshotsPorArma[arma],
        Termos = ["hs"],
        Regua = Regua.MesmoElo,
        Peso = c => c.RoundsCom(arma) * c.Mira,
        Grafico = Graficos.Diferenca(
            "HS% por arma", [.. Metricas.HeadshotsPorArma.Select(m => (m.Key, m.Value, Recorte.Geral))]),
        Fraco = f => new Conserto(
            $"Treine a mira com a {arma}",
            $"Seu HS% de {arma} é {f.Valor}. A média {(f.MesmoElo ? "de quem estava no seu elo" : "dos outros da partida")} é {f.Referencia}.",
            Headshots(f),
            $"a mira com a {arma}",
            "A mira anda baixa entre um duelo e outro, e o primeiro tiro sai no peito.",
            new Treino(
                "15 minutos de mira antes da ranked",
                $"5 minutos de bots no range, só tiro na cabeça. Depois 10 minutos de DM só de {arma}, sem spray: um ou dois tiros e reposiciona.",
                "Bots no range, só tiro na cabeça. Depois, DM sem spray.")),
        Forte = f => new Elogio(
            $"Compre a {arma} sempre que der",
            $"Seu HS% de {arma} é {f.Valor}. A média {(f.MesmoElo ? "de quem estava no seu elo" : "dos outros da partida")} é {f.Referencia}.",
            Headshots(f),
            $"a mira com a {arma}"),
    };

    /// <summary>Os que ele jogou em partidas bastantes para julgar, em ordem alfabética.</summary>
    private static IEnumerable<string> AgentesDe(Historico historico) => historico.Partidas
        .Select(p => p.Agente)
        .OfType<string>()
        .CountBy(a => a)
        .Where(a => a.Value >= Banca.MinimoDePartidas)
        .Select(a => a.Key)
        .Order(StringComparer.Ordinal);

    /// <summary>"KAY/O" vira "kay-o".</summary>
    private static string ParaEndereco(string nome) =>
        string.Concat(nome.Select(c => char.IsAsciiLetterOrDigit(c) ? char.ToLowerInvariant(c) : '-'));

    private static Recorte RecorteDo(Lado lado) => lado == Lado.Ataque ? Recorte.Ataque : Recorte.Defesa;

    private static string NomeDo(Lado lado) => lado == Lado.Ataque ? "ataque" : "defesa";

    private static string No(Lado lado) => lado == Lado.Ataque ? "no ataque" : "na defesa";

    /// <summary>Uma faixa de distância entre os dois do duelo, com o que dizer a quem perde nela.</summary>
    private sealed record Distancia(string Id, string Onde, Metrica Duelo, string Titulo, string Palpite, Treino Treino);
}
