using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Features;
using Retake.Analise;

namespace Retake.DeMentira;

/// <summary>
/// Faz o papel da API da HenrikDev, com partidas inventadas: os mesmos endereços, a paginação, o limite por minuto e os
/// erros que ela dá.
/// </summary>
public sealed class HenrikDeMentira : IAsyncDisposable
{
    public const string Chave = "chave-de-mentira";

    private const int PorPagina = 10;

    private readonly WebApplication _app;
    private readonly TimeProvider _relogio;
    private readonly ConcurrentBag<JogadorDeMentira> _jogadores = [];
    private readonly Lock _trava = new();
    private readonly List<Consulta> _consultas = [];
    private DateTimeOffset _zeraEm;
    private int _gastas;

    private HenrikDeMentira(int porta, TimeProvider? relogio)
    {
        _relogio = relogio ?? TimeProvider.System;
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        _app = builder.Build();
        _app.Urls.Add($"http://127.0.0.1:{porta}");
        _app.Run(Responder);
    }

    /// <param name="Tipo">"conta" ou "partidas".</param>
    /// <param name="Puuid">Nulo para conta que não existe.</param>
    /// <param name="Inicio">De que posição do histórico, nas de partidas.</param>
    /// <param name="Codigo">O que foi respondido.</param>
    /// <param name="Em">Quando.</param>
    public sealed record Consulta(string Tipo, string? Puuid, int Inicio, int Codigo, DateTimeOffset Em);

    public Uri Endereco => new(_app.Urls.First());

    /// <summary>Quanto cada resposta demora.</summary>
    public TimeSpan Demora { get; set; }

    public int LimitePorMinuto { get; set; } = 30;

    /// <summary>Quantas consultas do limite uma página de partidas gasta.</summary>
    public int CustoDaPagina { get; set; } = 1;

    /// <summary>Sem ele, nada é recusado nem há cabeçalho de limite.</summary>
    public bool ComLimite { get; set; }

    /// <summary>Todas as respostas viram 500.</summary>
    public bool ForaDoAr { get; set; }

    /// <summary>Responde no lugar da API. Devolve falso para deixar a resposta de sempre.</summary>
    public Func<HttpContext, Consulta, Task<bool>>? Interferir { get; set; }

    /// <summary>Cria o jogador na primeira vez em que um nick desconhecido é procurado. Nulo quando ele não existe.</summary>
    public Func<Nick, JogadorDeMentira?>? CriarNaHora { get; set; }

    public IReadOnlyList<Consulta> Consultas
    {
        get
        {
            lock (_trava)
                return [.. _consultas];
        }
    }

    public static async Task<HenrikDeMentira> Abrir(int porta = 0, TimeProvider? relogio = null)
    {
        var api = new HenrikDeMentira(porta, relogio);
        await api._app.StartAsync();
        return api;
    }

    public JogadorDeMentira Criar(string nick, int partidas, Perfil? perfil = null, int semente = 1) =>
        Guardar(new JogadorDeMentira(Nick.Ler(nick)!, partidas, perfil, semente, _relogio.GetUtcNow()));

    /// <summary>
    /// As partidas só têm id e data, e a análise não consegue ler nenhuma: para provar a busca sem gastar com a conta.
    /// </summary>
    public JogadorDeMentira CriarOco(string nick, int partidas) =>
        Guardar(new JogadorDeMentira(Nick.Ler(nick)!, partidas, _relogio.GetUtcNow()));

    public JogadorDeMentira? Achar(Nick nick) => _jogadores.FirstOrDefault(j => j.Nick.Chave == nick.Chave);

    /// <summary>Até mandarem o processo parar.</summary>
    public Task Esperar() => _app.WaitForShutdownAsync();

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    /// <summary>Para o programa acrescentar os endereços de controle.</summary>
    public Func<HttpContext, Task<bool>>? Controle { get; set; }

    private JogadorDeMentira Guardar(JogadorDeMentira jogador)
    {
        _jogadores.Add(jogador);
        return jogador;
    }

    private async Task Responder(HttpContext contexto)
    {
        if (Controle is not null && await Controle(contexto))
            return;

        var alvo = new Uri("http://x" + contexto.Features.Get<IHttpRequestFeature>()!.RawTarget);
        string[] partes = [.. alvo.AbsolutePath.Trim('/').Split('/').Select(Uri.UnescapeDataString)];
        JogadorDeMentira? jogador = null;
        Consulta consulta;
        if (partes is ["valorant", "v2", "account", var nome, var tag])
        {
            jogador = Nick.Ler($"{nome}#{tag}") is { } nick ? Achar(nick) ?? CriarNaHora?.Invoke(nick) : null;
            consulta = new Consulta("conta", jogador?.Puuid, 0, 0, default);
        }
        else if (partes is ["valorant", "v4", "by-puuid", "matches", var regiao, var plataforma, var puuid])
        {
            jogador = _jogadores.FirstOrDefault(j => (j.Puuid, j.Regiao, j.Plataforma) == (puuid, regiao, plataforma));
            var inicio = int.Parse(contexto.Request.Query["start"]!, CultureInfo.InvariantCulture);
            consulta = new Consulta("partidas", puuid, inicio, 0, default);
        }
        else
        {
            contexto.Response.StatusCode = 418;
            return;
        }

        if (Demora > TimeSpan.Zero)
            await Task.Delay(Demora, _relogio, contexto.RequestAborted);

        var codigo = contexto.Request.Headers.Authorization != Chave ? 401
            : !CabeNoLimite(contexto, consulta) ? 429
            : ForaDoAr || jogador?.ForaDoAr == true ? 500
            : jogador is null ? 404
            : 200;

        // Anotada antes da resposta: quem espera a resposta já encontra a consulta na lista
        lock (_trava)
            _consultas.Add(consulta with { Codigo = codigo, Em = _relogio.GetUtcNow() });

        if (Interferir is not null && await Interferir(contexto, consulta))
            return;

        contexto.Response.StatusCode = codigo;
        contexto.Response.ContentType = "application/json";
        if (codigo != 200)
            await contexto.Response.WriteAsync($$"""{ "status": {{codigo}}, "errors": [{ "message": "de mentira" }] }""");
        else if (consulta.Tipo == "conta")
            await contexto.Response.WriteAsJsonAsync(new { status = 200, data = Conta(jogador!) });
        else
            await EscreverPagina(contexto.Response, jogador!.Pagina(consulta.Inicio, PorPagina));
    }

    public static async Task EscreverPagina(HttpResponse resposta, IEnumerable<byte[]> partidas)
    {
        using var corpo = new MemoryStream();
        corpo.Write("""{ "status": 200, "data": ["""u8);
        foreach (var (i, partida) in partidas.Index())
        {
            if (i > 0)
                corpo.Write(","u8);
            corpo.Write(partida);
        }

        corpo.Write("] }"u8);
        await resposta.Body.WriteAsync(corpo.GetBuffer().AsMemory(0, (int)corpo.Length));
    }

    private static object Conta(JogadorDeMentira jogador) => new
    {
        puuid = jogador.Puuid,
        region = jogador.Regiao,
        name = jogador.Nick.Nome,
        tag = jogador.Nick.Tag,
        platforms = jogador.Plataforma == "pc" ? (string[])["PC", "CONSOLE"] : ["CONSOLE"],
    };

    private bool CabeNoLimite(HttpContext contexto, Consulta consulta)
    {
        if (!ComLimite)
            return true;

        lock (_trava)
        {
            var agora = _relogio.GetUtcNow();
            if (agora >= _zeraEm)
                (_zeraEm, _gastas) = (agora + TimeSpan.FromMinutes(1), 0);

            var custo = consulta.Tipo == "partidas" ? CustoDaPagina : 1;
            var cabe = _gastas + custo <= LimitePorMinuto;
            _gastas += cabe ? custo : 0;

            var cabecalhos = contexto.Response.Headers;
            cabecalhos["x-ratelimit-limit"] = LimitePorMinuto.ToString(CultureInfo.InvariantCulture);
            cabecalhos["x-ratelimit-remaining"] = (LimitePorMinuto - _gastas).ToString(CultureInfo.InvariantCulture);
            cabecalhos["x-ratelimit-reset"] = Math.Ceiling((_zeraEm - agora).TotalSeconds).ToString(CultureInfo.InvariantCulture);
            return cabe;
        }
    }
}

/// <summary>Uma conta inventada, com o histórico dela.</summary>
public sealed class JogadorDeMentira
{
    private readonly Lock _trava = new();
    private readonly Perfil? _perfil;

    /// <summary>Da mais velha para a mais nova.</summary>
    private readonly List<byte[]> _partidas = [];

    internal JogadorDeMentira(Nick nick, int partidas, Perfil? perfil, int semente, DateTimeOffset agora)
    {
        Nick = nick;
        _perfil = perfil;
        if (partidas == 0)
            return;

        // Em dias inteiros, para a hora do dia de cada partida continuar a mesma
        var simuladas = Simulador.Partidas(semente, partidas, perfil);
        var dias = Math.Floor((agora.AddHours(-3) - simuladas[^1].Inicio).TotalDays);
        _partidas.AddRange(simuladas.AsParallel().AsOrdered().Select((p, i) => PartidaParaJson.Escrever(p, IdDa(i), p.Inicio.AddDays(dias), Puuid)));
    }

    internal JogadorDeMentira(Nick nick, int partidas, DateTimeOffset agora)
    {
        Nick = nick;
        for (var i = 0; i < partidas; i++)
            JogarOca(agora.AddHours(i - partidas));
    }

    /// <summary>Muda quando ele troca de nome no jogo.</summary>
    public Nick Nick { get; set; }

    /// <summary>As consultas sobre ele viram 500.</summary>
    public bool ForaDoAr { get; set; }

    public string Regiao { get; set; } = "na";

    /// <summary>Como vai no endereço das partidas: <c>pc</c> ou <c>console</c>.</summary>
    public string Plataforma { get; set; } = "pc";

    public string Puuid { get; } = Guid.NewGuid().ToString();

    public int Quantas
    {
        get
        {
            lock (_trava)
                return _partidas.Count;
        }
    }

    public void Jogar(DateTimeOffset quando)
    {
        lock (_trava)
        {
            var nova = Simulador.Partidas(1000 + _partidas.Count, 1, _perfil)[0];
            _partidas.Add(PartidaParaJson.Escrever(nova, IdDa(_partidas.Count), quando, Puuid));
        }
    }

    public void JogarOca(DateTimeOffset quando)
    {
        lock (_trava)
        {
            var partida = new { metadata = new { match_id = IdDa(_partidas.Count), started_at = quando.UtcDateTime } };
            _partidas.Add(JsonSerializer.SerializeToUtf8Bytes(partida));
        }
    }

    /// <summary>Da mais nova para a mais velha.</summary>
    public IReadOnlyList<byte[]> Pagina(int inicio, int tamanho)
    {
        lock (_trava)
            return [.. Enumerable.Reverse(_partidas).Skip(inicio).Take(tamanho)];
    }

    /// <summary>A da posição, contada da mais velha.</summary>
    public string IdDa(int posicao) => $"{Puuid[..23]}-{posicao:000000000000}";
}
