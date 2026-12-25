using Retake.Analise;
using Retake.Analise.Conselhos;
using Retake.Api.Arquivos;
using Retake.Api.Http;
using Retake.Api.Jogadores;
using Retake.HenrikDev;

namespace Retake.Api;

internal static partial class Aplicacao
{
    /// <summary>O maior pedido é uma conta e um id de ponto.</summary>
    private const int TamanhoDoPedido = 4096;

    /// <summary>O Docker espera 10 segundos antes de matar o processo.</summary>
    private static readonly TimeSpan TempoParaEncerrar = TimeSpan.FromSeconds(8);

    /// <param name="args">Os argumentos do processo.</param>
    /// <param name="valores">O <c>.env</c>. Variável de ambiente vale mais.</param>
    /// <param name="ajustar">Para os testes trocarem peças antes de montar.</param>
    /// <returns>Pronta para rodar em <see cref="Configuracao.Escuta"/>.</returns>
    public static WebApplication Criar(
        string[] args,
        IEnumerable<KeyValuePair<string, string?>> valores,
        Func<WebApplicationBuilder, Configuracao, Configuracao>? ajustar = null)
    {
        // A conta usa todos os processadores. Sem linhas de sobra, as respostas esperariam por ela
        ThreadPool.GetMinThreads(out var linhas, out var portas);
        ThreadPool.SetMinThreads(Math.Max(linhas, 2 * Environment.ProcessorCount + 8), portas);

        var builder = WebApplication.CreateSlimBuilder(args);
        ((IConfigurationBuilder)builder.Configuration).Sources.Insert(
            0, new Microsoft.Extensions.Configuration.Memory.MemoryConfigurationSource { InitialData = valores });
        builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);

        var configuracao = Configuracao.Ler(builder.Configuration);
        builder.WebHost.ConfigureKestrel(kestrel =>
        {
            kestrel.AddServerHeader = false;
            kestrel.Limits.MaxRequestBodySize = TamanhoDoPedido;
        });

        var servicos = builder.Services;
        servicos.ConfigureHttpJsonOptions(json => RelatorioEmJson.Configurar(json.SerializerOptions));
        servicos.Configure<RouteHandlerOptions>(rotas => rotas.ThrowOnBadRequest = true);
        servicos.Configure<HostOptions>(host => host.ShutdownTimeout = TempoParaEncerrar);
        servicos.AddResponseCompression(compressao => compressao.EnableForHttps = true);

        servicos.AddSingleton(_ => configuracao);
        servicos.AddSingleton(TimeProvider.System);
        servicos.AddSingleton(_ => new Disco(Path.Combine(configuracao.Dados, "jogadores")));
        servicos.AddSingleton(_ => new Fila(configuracao.Limites.TamanhoDaFila));
        servicos.AddSingleton<IFonteDePartidas>(s => CriarFonte(configuracao, s.GetRequiredService<TimeProvider>()));
        servicos.AddSingleton<Registro>();
        servicos.AddSingleton<Espaco>();
        servicos.AddSingleton<Atendimento>();
        servicos.AddSingleton<Analista>().AddHostedService(s => s.GetRequiredService<Analista>());
        servicos.AddSingleton<Buscador>().AddHostedService(s => s.GetRequiredService<Buscador>());
        servicos.AddSingleton<Faxina>().AddHostedService(s => s.GetRequiredService<Faxina>());
        configuracao = ajustar?.Invoke(builder, configuracao) ?? configuracao;

        var app = builder.Build();
        app.Services.GetRequiredService<Registro>().Abrir();
        if (configuracao.Chave is not null)
            app.Services.GetRequiredService<Buscador>().Retomar();

        app.UseResponseCompression();
        app.Use((contexto, seguir) =>
        {
            contexto.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
            return seguir(contexto);
        });
        app.UseRecusas();
        app.MapearApi(configuracao);
        app.ServirTelas(configuracao.Telas);
        app.Urls.Add(configuracao.Escuta);
        if (configuracao.Chave is null)
            SemChave(app.Logger);

        return app;
    }

    [LoggerMessage(LogLevel.Warning, "Sem HENRIK_API_KEY: a busca de partidas está desligada")]
    private static partial void SemChave(ILogger log);

    private static ClienteHenrikDev CriarFonte(Configuracao configuracao, TimeProvider relogio)
    {
        var padrao = new OpcoesDaHenrikDev { Chave = configuracao.Chave ?? "" };
        var http = new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(10) })
        {
            // Quem conta o tempo é o cliente, consulta por consulta
            Timeout = Timeout.InfiniteTimeSpan,
        };
        return new ClienteHenrikDev(http, new OpcoesDaHenrikDev
        {
            Chave = padrao.Chave,
            Endereco = configuracao.EnderecoDaFonte ?? padrao.Endereco,
            ConsultasPorMinuto = configuracao.ConsultasPorMinuto,
        }, relogio);
    }
}
