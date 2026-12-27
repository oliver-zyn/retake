using Retake.Analise;
using Retake.Analise.Lugares;

namespace Retake.DeMentira;

/// <summary>O que há de errado, ou de bom, no jogador inventado. Sem nada, ele joga exatamente como os outros.</summary>
public sealed record Perfil
{
    /// <summary>Quanto ele é melhor que os outros em qualquer duelo. 0,5 leva um duelo igual para 62%.</summary>
    public double Habilidade { get; init; }

    public double QuedaNaPrimeira { get; init; }

    public double QuedaDaQuartaEmDiante { get; init; }

    public string? AgenteRuim { get; init; }

    public double QuedaNoAgente { get; init; }

    /// <summary>Em pontos: 0,08 leva 30% de HS para 22%.</summary>
    public double HeadshotsAMenos { get; init; }

    /// <summary>Em que parte dos rounds de ataque ele se joga na frente e morre primeiro.</summary>
    public double EntradasPerdidas { get; init; }

    /// <summary>Soma-se à chance de estar longe do time ao morrer.</summary>
    public double IsoladoAMais { get; init; }

    public double QuedaNoRetake { get; init; }

    public double QuedaDeLonge { get; init; }

    /// <summary>Em duelo até 10 m. 0,51 leva um duelo igual para 40%.</summary>
    public double QuedaDePerto { get; init; }

    /// <summary>Soma-se à chance de comprar mal com o time em full buy.</summary>
    public double CompraFracaAMais { get; init; }

    /// <summary>Que parte das habilidades ele deixa de usar.</summary>
    public double HabilidadesAMenos { get; init; }

    /// <summary>Que parte dos trades ao alcance dele fica por fazer.</summary>
    public double TradesPerdidos { get; init; }

    public IReadOnlyList<string> Agentes { get; init; } = ["Jett", "Neon", "Phoenix", "Clove", "Chamber"];

    /// <summary>Quem joga sempre no time dele, até quatro. Os outros da mesa são gente nova a cada partida.</summary>
    public IReadOnlyList<Amigo> Amigos { get; init; } = [];

    /// <summary>Nulo para partidas sem mapa: quem morre está sempre no mesmo ponto, e os outros, em volta dele.</summary>
    public PerfilDeLugares? Lugares { get; init; }
}

/// <summary>
/// Põe os dez para andar pelos lugares de cada mapa. Há lugares mais cheios e mais perigosos que outros, iguais para todos.
/// </summary>
public sealed record PerfilDeLugares
{
    /// <summary>Quantas vezes mais que os outros ele escolhe ir ao lugar preferido, um em cada lado de cada mapa.</summary>
    public double Preferencia { get; init; } = 1;

    /// <summary>O lugar preferido dele na defesa da Corrode, no lugar do sorteado.</summary>
    public string? NaDefesaDaCorrode { get; init; }

    /// <summary>Quantas vezes mais que os outros ele entra em duelo naquele lugar da Corrode, e os perde quase todos.</summary>
    public double Risco { get; init; } = 1;
}

/// <summary>Joga no mesmo time e no mesmo elo dele. Sem nada, joga como qualquer desconhecido.</summary>
public sealed record Amigo
{
    /// <summary>Em que parte das partidas ele está.</summary>
    public double Presenca { get; init; } = 0.8;

    /// <summary>Nulo para jogar com o que faltar no time.</summary>
    public string? Agente { get; init; }

    /// <summary>Em pontos: 0,1 leva 30% de HS para 40%. Negativo para quem mira mal.</summary>
    public double HeadshotsAMais { get; init; }

    /// <summary>0,5 é usar metade a mais das habilidades.</summary>
    public double HabilidadesAMais { get; init; }
}

/// <summary>
/// Inventa partidas inteiras, com a mesma regra para os dez: duelos, trades, plant, compras, tiros e sessões. Cada um tem
/// dias bons e ruins, para que o acaso daqui se pareça com o de verdade. A mesma semente dá sempre as mesmas partidas.
/// </summary>
public sealed class Simulador
{
    public static readonly JogadorId Eu = new("eu");

    private const double FormaDoDia = 0.35;
    private const double QuedaNoLugarRuim = 1;

    private static readonly string[] Mapas = ["Abyss", "Bind", "Haven", "Lotus"];
    private static readonly string[] MapasComLugares =
        ["Abyss", "Ascent", "Bind", "Corrode", "Haven", "Icebox", "Lotus", "Split", "Sunset"];

    private static readonly string[] Elos = ["Diamond 3", "Ascendant 1", "Ascendant 2", "Ascendant 3", "Immortal 1"];

    private static readonly string[][] AgentesPorFuncao =
    [
        ["Jett", "Neon", "Phoenix", "Raze", "Reyna"],
        ["Clove", "Omen", "Viper"],
        ["Fade", "Skye", "Sova"],
        ["Chamber", "Cypher", "Killjoy"],
    ];

    private readonly Random _acaso;
    private readonly Perfil _perfil;

    private Simulador(int semente, Perfil perfil) => (_acaso, _perfil) = (new Random(semente), perfil);

    public static Historico Historico(int semente, int partidas, Perfil? perfil = null) =>
        Retake.Analise.Historico.Criar(Partidas(semente, partidas, perfil), Eu);

    /// <param name="semente">A mesma dá sempre as mesmas partidas.</param>
    /// <param name="quantas">Quantas partidas.</param>
    /// <param name="perfil">O que há de errado, ou de bom, no jogador.</param>
    /// <param name="prefixo">Vai no id das partidas e de quem joga nelas. Para juntar várias séries sem repetir ninguém.</param>
    public static IReadOnlyList<Partida> Partidas(int semente, int quantas, Perfil? perfil = null, string prefixo = "")
    {
        var simulador = new Simulador(semente, perfil ?? new Perfil());
        var partidas = new List<Partida>();
        for (var dia = 0; partidas.Count < quantas; dia++)
        {
            var inicio = new DateTimeOffset(2026, 1, 1, 17, 0, 0, TimeSpan.Zero)
                .AddDays(dia)
                .AddMinutes(simulador._acaso.Next(360));

            // De uma a seis partidas por noite, com poucos minutos entre uma e outra
            var naNoite = 1 + simulador._acaso.Next(6);
            for (var posicao = 1; posicao <= naNoite && partidas.Count < quantas; posicao++)
            {
                partidas.Add(simulador.Jogar($"{prefixo}{partidas.Count:0000}", inicio, posicao));
                inicio += partidas[^1].Duracao + TimeSpan.FromMinutes(3 + simulador._acaso.Next(12));
            }
        }

        return partidas;
    }

    private Partida Jogar(string id, DateTimeOffset inicio, int posicaoNaSessao)
    {
        var agentes = Comp(_perfil.Agentes[_acaso.Next(_perfil.Agentes.Count)]).Concat(Comp(null)).ToArray();
        var amigos = _perfil.Amigos.Select(a => _acaso.NextDouble() < a.Presenca ? a : null).ToArray();
        foreach (var (i, amigo) in amigos.Index())
        {
            if (amigo?.Agente is { } dele)
                Escolher(agentes, 1 + i, dele);
        }

        var mesa = Enumerable.Range(0, 10).Select(i => new Boneco
        {
            Id = i == 0 ? Eu : new JogadorId($"{id}-j{i}"),
            Time = i < 5 ? Time.Red : Time.Blue,
            Agente = agentes[i],
            Elo = 1 + _acaso.Next(3),
            Forca = FormaDoDia * Normal(),
            MiraDoDia = 0.03 * Normal(),
            Duelista = Agentes.FuncaoDe(agentes[i]) == Funcao.Duelista,
        }).ToArray();

        var eu = mesa[0];
        foreach (var (i, amigo) in amigos.Index())
        {
            if (amigo is null)
                continue;

            var lugar = mesa[1 + i];
            (lugar.Id, lugar.Elo, lugar.Amigo) = (new JogadorId($"amigo{i}"), eu.Elo, amigo);
            lugar.MiraDoDia += amigo.HeadshotsAMais;
        }

        eu.Forca += _perfil.Habilidade
            - (posicaoNaSessao == 1 ? _perfil.QuedaNaPrimeira : 0)
            - (posicaoNaSessao >= 4 ? _perfil.QuedaDaQuartaEmDiante : 0)
            - (eu.Agente == _perfil.AgenteRuim ? _perfil.QuedaNoAgente : 0);

        // Quem começa atacando é sorteado: atacar é mais difícil aqui, e ele não pode pegar sempre o mesmo lado
        var primeiroAtaque = _acaso.Next(2) == 0 ? Time.Red : Time.Blue;
        var mapa = _perfil.Lugares is null ? null : MapasComLugares[_acaso.Next(MapasComLugares.Length)];
        var rounds = new List<Round>();
        int red = 0, blue = 0;
        while (Math.Max(red, blue) < 13 || Math.Abs(red - blue) < 2)
        {
            rounds.Add(JogarRound(rounds.Count, mesa, primeiroAtaque, mapa));
            _ = rounds[^1].Vencedor == Time.Red ? red++ : blue++;
        }

        return new Partida
        {
            Id = id,
            Inicio = inicio,
            Duracao = TimeSpan.FromMinutes(1.7 * rounds.Count),
            Mapa = mapa ?? Mapas[_acaso.Next(Mapas.Length)],
            Ranked = true,
            Vencedor = red > blue ? Time.Red : Time.Blue,
            Rounds = rounds,
            Jogadores =
            [
                .. mesa.Select(b => new Jogador
                {
                    Id = b.Id,
                    Time = b.Time,
                    Agente = b.Agente,
                    Elo = new Elo(20 + b.Elo, Elos[b.Elo]),
                    HabilidadesUsadas = (int)(rounds.Count * Math.Max(0.5, 2.2 + 0.4 * Normal())
                        * (b == eu ? 1 - _perfil.HabilidadesAMenos : 1 + (b.Amigo?.HabilidadesAMais ?? 0))),
                }),
            ],
        };
    }

    private Round JogarRound(int numero, Boneco[] mesa, Time primeiroAtaque, string? mapa)
    {
        var ataque = numero < 12 || (numero >= 24 && numero % 2 == 0) ? primeiroAtaque : Adversario(primeiroAtaque);
        Comprar(numero, mesa);

        var vivos = mesa.ToList();
        var kills = new List<Kill>();
        var segundo = 8 + 10 * _acaso.NextDouble();
        double plantEm = _acaso.NextDouble() < 0.7 ? 25 + 45 * _acaso.NextDouble() : double.PositiveInfinity;
        double? plantado = null;
        Time vencedor;

        while (true)
        {
            if (mapa is not null)
                Andar(vivos, mapa, ataque, comeco: kills.Count == 0);

            var atacantes = vivos.Where(b => b.Time == ataque).ToArray();
            var defensores = vivos.Where(b => b.Time != ataque).ToArray();
            if (plantado is null && segundo > plantEm && atacantes.Length > 0)
                plantado = plantEm;

            if (defensores.Length == 0 || (plantado is { } p && segundo > p + 45))
                vencedor = ataque;
            else if (atacantes.Length == 0 || (plantado is null && segundo > 100))
                vencedor = Adversario(ataque);
            else
            {
                Duelar(atacantes, defensores, ataque, plantado is not null, kills, vivos, ref segundo);
                segundo += 4 + 14 * _acaso.NextDouble();
                continue;
            }

            break;
        }

        return new Round
        {
            Numero = numero,
            Vencedor = vencedor,
            Atacante = ataque,
            PlantEm = plantado is { } plant ? TimeSpan.FromSeconds(plant) : null,
            DefuseEm = plantado is not null && vencedor != ataque ? TimeSpan.FromSeconds(segundo) : null,
            Atuacoes = [.. mesa.Select(b => Atirar(b, kills))],
            Kills = kills,
        };
    }

    private void Duelar(
        Boneco[] atacantes, Boneco[] defensores, Time ataque, bool plantado, List<Kill> kills, List<Boneco> vivos, ref double segundo)
    {
        var distancia = 4 + 32 * _acaso.NextDouble();
        var atacante = Sortear(atacantes, b => (b.Duelista ? 1.5 : 1) * b.Perigo);
        var defensor = Sortear(defensores, b => (b.Duelista ? 1.2 : 1) * b.Perigo);

        var euNoAtaque = Array.Find(atacantes, b => b.Id == Eu);
        var entrouSozinho = kills.Count == 0 && euNoAtaque is not null && _acaso.NextDouble() < _perfil.EntradasPerdidas;
        if (entrouSozinho)
            atacante = euNoAtaque!;

        if (_perfil.Lugares is not null)
            distancia = atacante.Onde.DistanciaAte(defensor.Onde);

        var vantagem = ForcaEm(atacante, ataque, plantado, distancia) - ForcaEm(defensor, ataque, plantado, distancia);
        var atacanteVence = !entrouSozinho && _acaso.NextDouble() < 1 / (1 + Math.Exp(-vantagem));
        var (autor, vitima) = atacanteVence ? (atacante, defensor) : (defensor, atacante);

        var isolado = _acaso.NextDouble() < 0.22 + (vitima.Id == Eu ? _perfil.IsoladoAMais : 0);
        var morte = Matar(autor, vitima, distancia, isolado, segundo, vivos);
        kills.Add(morte);

        // Quem está perto tenta o trade, em ordem sorteada: o primeiro da lista não pode ter mais chance
        foreach (var aliado in vivos.Where(b => b.Time == vitima.Time).OrderBy(_ => _acaso.Next()).ToArray())
        {
            if (morte.Posicoes[aliado.Id].DistanciaAte(morte.LocalDaVitima!.Value) > (_perfil.Lugares is null ? 20 : 40)
                || _acaso.NextDouble() > 0.17 * (aliado.Id == Eu ? 1 - _perfil.TradesPerdidos : 1))
            {
                continue;
            }

            segundo += 1 + 3 * _acaso.NextDouble();
            kills.Add(Matar(aliado, autor, 4 + 32 * _acaso.NextDouble(), _acaso.NextDouble() < 0.22, segundo, vivos));
            break;
        }
    }

    private double ForcaEm(Boneco b, Time ataque, bool plantado, double distancia)
    {
        var forca = b.Forca;
        if (b.Id == Eu)
        {
            forca -= plantado && b.Time != ataque ? _perfil.QuedaNoRetake : 0;
            forca -= distancia >= 25 ? _perfil.QuedaDeLonge : 0;
            forca -= distancia < 10 ? _perfil.QuedaDePerto : 0;
            forca -= b.NoLugarRuim ? QuedaNoLugarRuim : 0;
        }

        // Arma pior perde mais
        return forca + (b.Compra < 2500 ? -0.8 : 0);
    }

    /// <summary>Cada um vai a um lugar no começo do round e, entre uma kill e outra, às vezes muda.</summary>
    private void Andar(List<Boneco> vivos, string mapa, Time ataque, bool comeco)
    {
        var callouts = Callouts.De(mapa);
        foreach (var b in vivos.Where(_ => comeco || _acaso.NextDouble() < 0.35))
        {
            var lado = b.Time == ataque ? Lado.Ataque : Lado.Defesa;
            var (movimento, perigo) = MapasInventados.De(mapa, lado);
            var ruim = lado == Lado.Defesa && mapa == "Corrode" ? _perfil.Lugares!.NaDefesaDaCorrode : null;
            var preferido = ruim is null ? movimento.Length / 2 : callouts.Index().First(c => c.Item.Nome == ruim).Index;
            var lugar = Sortear(
                [.. Enumerable.Range(0, movimento.Length)],
                i => movimento[i] * (b.Id == Eu && i == preferido ? _perfil.Lugares!.Preferencia : 1));

            b.NoLugarRuim = b.Id == Eu && ruim is not null && lugar == preferido && _perfil.Lugares!.Risco > 1;
            b.Perigo = perigo[lugar] * (b.NoLugarRuim ? _perfil.Lugares!.Risco : 1);
            b.Onde = new Posicao(callouts[lugar].Centro.X + 2 * Normal(), callouts[lugar].Centro.Y + 2 * Normal());
        }
    }

    /// <summary>Sem lugares, a vítima fica na origem do mapa e os outros, em volta dela.</summary>
    private Kill Matar(Boneco autor, Boneco vitima, double distancia, bool isolado, double segundo, List<Boneco> vivos)
    {
        vivos.Remove(vitima);
        var posicoes = _perfil.Lugares is null ? [] : vivos.ToDictionary(b => b.Id, b => b.Onde);
        var primeiroAliado = true;
        foreach (var b in vivos.Where(_ => _perfil.Lugares is null).OrderBy(_ => _acaso.Next()))
        {
            var longe = b == autor ? distancia
                : b.Time != vitima.Time ? 10 + 40 * _acaso.NextDouble()
                : isolado ? 26 + 25 * _acaso.NextDouble()
                : primeiroAliado ? 4 + 18 * _acaso.NextDouble()
                : 6 + 40 * _acaso.NextDouble();
            primeiroAliado &= b.Time != vitima.Time;
            posicoes[b.Id] = new Posicao(b.Time == vitima.Time ? longe : -longe, 0);
        }

        return new Kill
        {
            Instante = TimeSpan.FromSeconds(segundo),
            Autor = autor.Id,
            Vitima = vitima.Id,
            Arma = _acaso.NextDouble() < 0.95 ? autor.Arma : "Classic",
            LocalDaVitima = _perfil.Lugares is null ? default : vitima.Onde,
            Posicoes = posicoes,
        };
    }

    private void Comprar(int numero, Boneco[] mesa)
    {
        foreach (var time in mesa.GroupBy(b => b.Time))
        {
            var pistol = numero is 0 or 12;
            var eco = !pistol && _acaso.NextDouble() < 0.15;
            foreach (var b in time)
            {
                var fraca = !pistol && !eco && _acaso.NextDouble() < 0.05 + (b.Id == Eu ? _perfil.CompraFracaAMais : 0);
                (b.Arma, b.Compra) = pistol ? (Um("Ghost", "Classic", "Sheriff"), 800)
                    : eco || fraca ? (Um("Sheriff", "Ghost"), 1500)
                    : (Um("Vandal", "Vandal", "Vandal", "Phantom", "Phantom", "Guardian"), 4200);
            }
        }
    }

    /// <summary>Cada kill leva dois tiros. O resto acertou quem não morreu.</summary>
    private Atuacao Atirar(Boneco b, List<Kill> doRound)
    {
        int[] dele = [.. Enumerable.Range(0, doRound.Count).Where(i => doRound[i].Autor == b.Id)];
        var kills = dele.Length;
        var chance = 0.29 + b.MiraDoDia + 0.05 * b.Forca
            - (b.Id == Eu && Metricas.HeadshotsPorArma.ContainsKey(b.Arma) ? _perfil.HeadshotsAMenos : 0);
        var acertos = kills * 2 + _acaso.Next(4);
        bool[] naCabeca = [.. Enumerable.Range(0, acertos).Select(_ => _acaso.NextDouble() < chance)];
        foreach (var (i, kill) in dele.Index())
            doRound[kill] = doRound[kill] with { TirosNaCabeca = naCabeca[(2 * i)..(2 * i + 2)].Count(t => t), TirosAcertados = 2 };

        var dano = kills * 140 + _acaso.Next(80);
        return new Atuacao
        {
            Jogador = b.Id,
            Dano = dano,
            Score = dano + kills * 75,
            TirosNaCabeca = naCabeca.Count(t => t),
            TirosAcertados = acertos,
            ValorDaCompra = b.Compra,
            Arma = b.Arma,
        };
    }

    /// <summary>Um agente de cada função e mais um, sem repetir. O pedido entra primeiro.</summary>
    private List<string> Comp(string? pedido)
    {
        var comp = pedido is null ? [] : new List<string> { pedido };
        foreach (var funcao in AgentesPorFuncao)
        {
            if (!funcao.Any(comp.Contains))
                comp.Add(funcao[_acaso.Next(funcao.Length)]);
        }

        while (comp.Count < 5)
        {
            var agente = AgentesPorFuncao[_acaso.Next(4)][_acaso.Next(3)];
            if (!comp.Contains(agente))
                comp.Add(agente);
        }

        if (pedido is not null)
            return comp;

        // Sem embaralhar, o mesmo lugar da mesa teria sempre a mesma função
        return [.. comp.OrderBy(_ => _acaso.Next())];
    }

    /// <summary>Troca de lugar com quem já está com o agente ou, sem ninguém, toma o lugar de quem é da mesma função.</summary>
    private static void Escolher(string[] agentes, int lugar, string agente)
    {
        var doTime = agentes.AsSpan(0, 5);
        if (doTime[0] == agente)
            return;

        var troca = doTime.IndexOf(agente);
        for (var i = 1; i < doTime.Length && troca < 0; i++)
            troca = Agentes.FuncaoDe(doTime[i]) == Agentes.FuncaoDe(agente) ? i : -1;

        troca = troca < 0 ? lugar : troca;
        (doTime[troca], doTime[lugar]) = (doTime[lugar], agente);
    }

    private T Sortear<T>(T[] opcoes, Func<T, double> peso)
    {
        var sorteado = _acaso.NextDouble() * opcoes.Sum(peso);
        foreach (var opcao in opcoes)
        {
            sorteado -= peso(opcao);
            if (sorteado <= 0)
                return opcao;
        }

        return opcoes[^1];
    }

    private string Um(params string[] opcoes) => opcoes[_acaso.Next(opcoes.Length)];

    private double Normal() =>
        Math.Sqrt(-2 * Math.Log(1 - _acaso.NextDouble())) * Math.Cos(2 * Math.PI * _acaso.NextDouble());

    private static Time Adversario(Time time) => time == Time.Red ? Time.Blue : Time.Red;

    private sealed class Boneco
    {
        public required JogadorId Id { get; set; }

        public required Time Time { get; init; }

        public required string Agente { get; init; }

        public required int Elo { get; set; }

        public required bool Duelista { get; init; }

        public required double MiraDoDia { get; set; }

        public Amigo? Amigo { get; set; }

        public double Forca { get; set; }

        public string Arma { get; set; } = "";

        public int Compra { get; set; }

        public Posicao Onde { get; set; }

        /// <summary>Quanto o lugar em que está pesa no sorteio de quem duela.</summary>
        public double Perigo { get; set; } = 1;

        public bool NoLugarRuim { get; set; }
    }

    /// <summary>Quanto cada lugar atrai e quanto é perigoso, em cada lado de cada mapa. O mesmo para todo mundo.</summary>
    private static class MapasInventados
    {
        private static readonly Dictionary<(string, Lado), (double[] Movimento, double[] Perigo)> Prontos =
            MapasComLugares.Index()
                .SelectMany(m => Enum.GetValues<Lado>().Select(lado => (Mapa: m.Item, Lado: lado, Semente: (2 * m.Index) + (int)lado)))
                .ToDictionary(m => (m.Mapa, m.Lado), m => Inventar(Callouts.De(m.Mapa).Count, new Random(m.Semente)));

        public static (double[] Movimento, double[] Perigo) De(string mapa, Lado lado) => Prontos[(mapa, lado)];

        private static (double[] Movimento, double[] Perigo) Inventar(int lugares, Random acaso) => (
            [.. Enumerable.Range(0, lugares).Select(_ => Math.Exp(2 * acaso.NextDouble()))],
            [.. Enumerable.Range(0, lugares).Select(_ => 0.6 + acaso.NextDouble())]);
    }
}
