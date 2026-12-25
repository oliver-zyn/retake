namespace Retake.Api;

/// <summary>O que muda de uma instalação para outra. Tudo vem de variável de ambiente ou do <c>.env</c>.</summary>
internal sealed record Configuracao
{
    /// <summary>
    /// Quem escolhe a porta está num servidor. Sem escolha, é o computador de alguém, e a rede não precisa ver.
    /// </summary>
    public required string Escuta { get; init; }

    /// <summary>A pasta onde fica tudo o que é guardado.</summary>
    public required string Dados { get; init; }

    /// <summary>A pasta do build das telas. Nula quando ele não foi feito.</summary>
    public string? Telas { get; init; }

    /// <summary>Nula desliga a busca: quem já tem relatório continua a vê-lo.</summary>
    public string? Chave { get; init; }

    public Uri? EnderecoDaFonte { get; init; }

    public int ConsultasPorMinuto { get; init; } = 30;

    /// <summary>Só com um proxy na frente dá para acreditar no <c>X-Forwarded-For</c>.</summary>
    public bool AtrasDeProxy { get; init; }

    /// <summary>Onde os jogadores jogam: decide as datas e a faixa de horário do relatório.</summary>
    public required TimeZoneInfo Fuso { get; init; }

    public Limites Limites { get; init; } = new();

    public static Configuracao Ler(IConfiguration valores)
    {
        var padrao = new Limites();
        return new Configuracao
        {
            Escuta = Texto("PORT") is null ? "http://localhost:3284" : $"http://*:{Numero("PORT", 0)}",
            Dados = Path.GetFullPath(Texto("DADOS") ?? "dados"),
            Telas = Http.Telas.AcharPasta(),
            Chave = Texto("HENRIK_API_KEY"),
            EnderecoDaFonte = Texto("HENRIK_API_URL") is { } endereco ? new Uri(endereco) : null,
            ConsultasPorMinuto = Numero("CONSULTAS_POR_MINUTO", 30),
            AtrasDeProxy = Texto("TRUST_PROXY") == "1",
            Fuso = TimeZoneInfo.FindSystemTimeZoneById(Texto("FUSO") ?? "America/Sao_Paulo"),
            Limites = new Limites
            {
                NicksNovosPorHora = Numero("NICKS_POR_HORA", padrao.NicksNovosPorHora),
                AutorizacoesPorHora = Numero("AUTORIZACOES_POR_HORA", padrao.AutorizacoesPorHora),
                TamanhoDaFila = Numero("TAMANHO_DA_FILA", padrao.TamanhoDaFila),
                EntreBuscas = TimeSpan.FromSeconds(Numero("SEGUNDOS_ENTRE_BUSCAS", (int)padrao.EntreBuscas.TotalSeconds)),
                TetoDeDisco = Numero("TETO_DE_DISCO_MB", (int)(padrao.TetoDeDisco / Limites.Mega)) * Limites.Mega,
                DiasSemVisita = Numero("DIAS_SEM_VISITA", padrao.DiasSemVisita),
            },
        };

        string? Texto(string nome) => valores[nome] is { } valor && !string.IsNullOrWhiteSpace(valor) ? valor.Trim() : null;

        int Numero(string nome, int seFaltar) => Texto(nome) switch
        {
            null => seFaltar,
            { } texto when int.TryParse(texto, out var n) && n >= 0 => n,
            _ => throw new InvalidOperationException($"{nome} precisa ser um número inteiro, zero ou mais."),
        };
    }
}

/// <summary>O site é aberto e sem senha: é isto que o protege.</summary>
internal sealed record Limites
{
    public const long Mega = 1024 * 1024;

    /// <summary>Por endereço de IP. Conta também o nick que não existe, porque ele gasta uma consulta.</summary>
    public int NicksNovosPorHora { get; init; } = 5;

    /// <summary>Por endereço de IP: navegadores novos pedindo nicks que já estão guardados ou na fila.</summary>
    public int AutorizacoesPorHora { get; init; } = 30;

    public int TamanhoDaFila { get; init; } = 20;

    /// <summary>De um mesmo jogador.</summary>
    public TimeSpan EntreBuscas { get; init; } = TimeSpan.FromMinutes(5);

    public long TetoDeDisco { get; init; } = 2048 * Mega;

    /// <summary>O que 200 partidas e o relatório ocupam, com folga. É reservado para quem ainda está na fila.</summary>
    public long EspacoPorJogador { get; init; } = 8 * Mega;

    public int DiasSemVisita { get; init; } = 30;

    public int Partidas { get; init; } = 200;
}
