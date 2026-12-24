using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Retake.Analise;
using Retake.Analise.Conselhos;
using Retake.Api;

namespace Retake.Testes.Api;

/// <summary>
/// O programa inteiro, com rede e disco de verdade, contra uma HenrikDev de mentira. Só a hora é de teste.
/// </summary>
internal sealed class Servidor : IAsyncDisposable
{
    private readonly string _pasta = Path.Combine(Path.GetTempPath(), "retake-testes", Guid.NewGuid().ToString("N"));
    private readonly Dictionary<string, string?> _valores;
    private readonly Func<Limites, Limites>? _limites;
    private readonly ConcurrentBag<Navegador> _navegadores = [];
    private readonly Func<IFonteDePartidas, IFonteDePartidas>? _fonte;
    private WebApplication? _app;
    private string[] _fichasAoDesligar = [];

    private Servidor(
        HenrikDeMentira henrik,
        Relogio relogio,
        Dictionary<string, string?> valores,
        Func<Limites, Limites>? limites,
        Func<IFonteDePartidas, IFonteDePartidas>? fonte)
    {
        (Henrik, Relogio, _valores, _limites, _fonte) = (henrik, relogio, valores, limites, fonte);
        valores["DADOS"] = Dados;
        valores.TryAdd("HENRIK_API_KEY", HenrikDeMentira.Chave);
        valores["HENRIK_API_URL"] = henrik.Endereco.ToString();
        valores.TryAdd("CONSULTAS_POR_MINUTO", "100000");
    }

    public HenrikDeMentira Henrik { get; }

    public Relogio Relogio { get; }

    public string Dados => Path.Combine(_pasta, "dados");

    /// <summary>O build das telas de faz de conta.</summary>
    public string Telas => Path.Combine(_pasta, "telas");

    public Uri Endereco => new(_app!.Urls.First());

    /// <summary>Tudo o que foi para o log, em qualquer nível, de qualquer parte do programa.</summary>
    public ConcurrentQueue<string> Log { get; } = [];

    public IEnumerable<string> Arquivos => Directory.Exists(Dados)
        ? Directory.EnumerateFiles(Dados, "*", SearchOption.AllDirectories).Select(a => Path.GetRelativePath(Dados, a).Replace('\\', '/'))
        : [];

    public IEnumerable<string> Pastas => new DirectoryInfo(Path.Combine(Dados, "jogadores")).EnumerateDirectories().Select(p => p.Name);

    /// <summary>O que havia no disco e o que o programa disse, para uma falha que só aparece de vez em quando se explicar.</summary>
    public string Retrato()
    {
        var falas = Log.Where(l => !l.StartsWith("Trace", StringComparison.Ordinal) && !l.StartsWith("Debug", StringComparison.Ordinal));
        var arquivos = Arquivos.Where(a => !a.Contains("/partidas/", StringComparison.Ordinal));
        return $"No disco: {string.Join(", ", arquivos)}\n{string.Join('\n', falas.TakeLast(40))}";
    }

    /// <summary>De que posição do histórico veio cada página, na ordem.</summary>
    public int[] Paginas(int depoisDe = 0) =>
        [.. Henrik.Consultas.Skip(depoisDe).Where(c => c.Tipo == "partidas" && c.Codigo == 200).Select(c => c.Inicio)];

    /// <summary>Quantas partidas estão no disco.</summary>
    public int Salvas() => Arquivos.Count(a => a.EndsWith(".json.gz", StringComparison.Ordinal));

    /// <param name="valores">As variáveis de ambiente.</param>
    /// <param name="limites">O que não se ajusta por variável.</param>
    /// <param name="fonte">Embrulha a fonte das partidas, para mexer no que a análise lê.</param>
    public static async Task<Servidor> Abrir(
        Dictionary<string, string?>? valores = null,
        Func<Limites, Limites>? limites = null,
        Func<IFonteDePartidas, IFonteDePartidas>? fonte = null)
    {
        var relogio = new Relogio();
        var servidor = new Servidor(await HenrikDeMentira.Abrir(relogio: relogio), relogio, valores ?? [], limites, fonte);
        await servidor.Ligar();
        return servidor;
    }

    public async Task Ligar()
    {
        // Sem isto, a pasta apagada por quem limpou o temporário aparece um minuto depois, como falta de autorização
        var sumidas = _fichasAoDesligar.Except(Fichas()).ToArray();
        Assert.True(sumidas.Length == 0, $"Algo de fora do teste apagou {string.Join(", ", sumidas)} em {Dados}");

        _app = Aplicacao.Criar([], _valores, (builder, configuracao) =>
        {
            builder.Services.AddSingleton<TimeProvider>(Relogio);
            if (_fonte is not null)
            {
                var original = builder.Services.Last(s => s.ServiceType == typeof(IFonteDePartidas)).ImplementationFactory!;
                builder.Services.AddSingleton(s => _fonte((IFonteDePartidas)original(s)));
            }

            builder.Logging.ClearProviders();
            builder.Logging.AddProvider(new Anotador(Log));
            builder.Logging.SetMinimumLevel(LogLevel.Trace);
            builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Trace);
            return configuracao with
            {
                Escuta = "http://127.0.0.1:0",
                Telas = Directory.Exists(Telas) ? Telas : null,
                Limites = _limites?.Invoke(configuracao.Limites) ?? configuracao.Limites,
            };
        });
        await _app.StartAsync(TestContext.Current.CancellationToken);
    }

    public async Task Desligar()
    {
        await _app!.StopAsync(CancellationToken.None);
        await _app.DisposeAsync();
        _app = null;
        _fichasAoDesligar = Fichas();
    }

    private string[] Fichas() => [.. Arquivos.Where(a => a.EndsWith("jogador.json", StringComparison.Ordinal))];

    public T Servico<T>()
        where T : notnull => _app!.Services.GetRequiredService<T>();

    /// <summary>Outro navegador, com os próprios cookies.</summary>
    public Navegador Navegador(string? ip = null)
    {
        var navegador = new Navegador(this, ip);
        _navegadores.Add(navegador);
        return navegador;
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
            await Desligar();

        foreach (var navegador in _navegadores)
            navegador.Dispose();

        await Henrik.DisposeAsync();
        if (Directory.Exists(_pasta))
            Directory.Delete(_pasta, recursive: true);
    }

    private sealed class Anotador(ConcurrentQueue<string> log) : ILoggerProvider, ILogger
    {
        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            log.Enqueue($"{state}");
            return null;
        }

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            log.Enqueue($"{logLevel}: {formatter(state, exception)} {exception}");

        public void Dispose()
        {
        }
    }
}

internal sealed record Resposta(HttpStatusCode Codigo, JsonNode? Corpo, HttpResponseMessage Mensagem, string Texto)
{
    public string? Situacao => (string?)Corpo?["consulta"]?["situacao"];

    public string? Erro => (string?)Corpo?["erro"];

    public JsonNode? Consulta => Corpo?["consulta"];

    public int SegundosParaTentar => (int)Mensagem.Headers.RetryAfter!.Delta!.Value.TotalSeconds;

    public T Ler<T>(string caminho)
    {
        var no = caminho.Split('.').Aggregate(Corpo, (atual, parte) => atual![parte]);
        return no.Deserialize<T>(RelatorioEmJson.Opcoes)!;
    }
}

internal sealed class Navegador : IDisposable
{
    private static readonly TimeSpan Paciencia = TimeSpan.FromSeconds(60);

    private readonly Servidor _servidor;
    private readonly HttpClient _http;

    public Navegador(Servidor servidor, string? ip)
    {
        _servidor = servidor;
        _http = new HttpClient(new HttpClientHandler { CookieContainer = Cookies, AllowAutoRedirect = false });
        if (ip is not null)
            Cabecalhos.Add("X-Forwarded-For", ip);
    }

    public CookieContainer Cookies { get; } = new();

    /// <summary>Vão em todos os pedidos, como os que o proxy escreve.</summary>
    public HttpRequestHeaders Cabecalhos => _http.DefaultRequestHeaders;

    private static CancellationToken Parar => TestContext.Current.CancellationToken;

    public Task<Resposta> Analisar(string conta, bool autorizo = true) => Mandar("/api/analisar", new { conta, autorizo });

    public Task<Resposta> Painel(string conta) => Mandar("/api/painel", new { conta });

    public Task<Resposta> Atualizar(string conta) => Mandar("/api/atualizar", new { conta });

    public Task<Resposta> Apagar(string conta) => Mandar("/api/apagar", new { conta });

    public Task<Resposta> Mandar(string caminho, object corpo) => Pedir(HttpMethod.Post, caminho, JsonContent.Create(corpo));

    public async Task<Resposta> Pedir(HttpMethod metodo, string caminho, HttpContent? corpo = null)
    {
        using var pedido = new HttpRequestMessage(metodo, new Uri(_servidor.Endereco, caminho)) { Content = corpo };
        var resposta = await _http.SendAsync(pedido, Parar);
        var texto = await resposta.Content.ReadAsStringAsync(Parar);
        var json = resposta.Content.Headers.ContentType?.MediaType == "application/json" ? JsonNode.Parse(texto) : null;
        return new Resposta(resposta.StatusCode, json, resposta, texto);
    }

    /// <summary>Pergunta pelo painel, como a tela faz, até ele chegar aonde se quer.</summary>
    public Task<Resposta> Esperar(string conta, Func<Resposta, bool> chegou) => Tentar(() => Painel(conta), chegou);

    /// <summary>Espera a busca e a análise acabarem.</summary>
    public Task<Resposta> EsperarPronto(string conta) => Esperar(conta, r =>
        r.Situacao is "pronta" or "semRelatorio" && !(bool)r.Consulta!["atualizacao"]!["emAndamento"]!);

    public async Task<Resposta> AnalisarAteOFim(string conta)
    {
        var resposta = await Analisar(conta);
        Assert.True(resposta.Codigo == HttpStatusCode.OK, resposta.Texto);
        return await EsperarPronto(conta);
    }

    public void Dispose() => _http.Dispose();

    private async Task<Resposta> Tentar(Func<Task<Resposta>> perguntar, Func<Resposta, bool> chegou)
    {
        var limite = DateTime.UtcNow + Paciencia;
        while (true)
        {
            var resposta = await perguntar();
            if (chegou(resposta))
                return resposta;

            if (DateTime.UtcNow >= limite)
                Assert.Fail($"Não chegou. A última resposta: {resposta.Texto[..Math.Min(400, resposta.Texto.Length)]}\n{_servidor.Retrato()}");

            await Task.Delay(20, Parar);
        }
    }
}

internal static class Espera
{
    public static async Task Ate(Func<bool> chegou, string oQue)
    {
        var limite = DateTime.UtcNow.AddSeconds(30);
        while (!chegou())
        {
            Assert.True(DateTime.UtcNow < limite, $"Não aconteceu: {oQue}");
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
    }
}
