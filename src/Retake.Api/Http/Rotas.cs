using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using Retake.Analise;
using Retake.Api.Arquivos;
using Retake.Api.Jogadores;

namespace Retake.Api.Http;

/// <summary>Os endereços da API. A conta vai sempre no corpo: endereço acaba em log de proxy e no histórico.</summary>
internal static partial class Rotas
{
    private const string Cookie = "retake-navegador";
    private const int DiasDoCookie = 365;

    public static void MapearApi(this WebApplication app, Configuracao configuracao)
    {
        app.MapGet("/saude", () => new { ok = true });
        app.MapGet("/robots.txt", () => "User-agent: *\nDisallow: /\n");

        var api = app.MapGroup("/api");
        api.MapGet("/situacao", () => new { buscaLigada = configuracao.Chave is not null });

        api.MapPost("/analisar", async (PedidoDeAnalise pedido, HttpContext contexto, Atendimento atendimento) =>
        {
            if (!pedido.Autorizo)
                throw RecusaException.SemAceite();

            var nick = LerNick(pedido.Conta);
            var navegador = LerCookie(contexto) ?? RandomNumberGenerator.GetHexString(32, lowercase: true);
            var painel = await atendimento.Analisar(
                nick, PastaDoJogador.Resumir(navegador), LerIp(contexto, configuracao), contexto.RequestAborted);
            GravarCookie(contexto, navegador, configuracao);
            return painel;
        });

        api.MapPost("/painel", (PedidoDaConta pedido, HttpContext contexto, Atendimento atendimento) =>
            atendimento.Consultar(LerNick(pedido.Conta), Navegador(contexto)));

        api.MapPost("/atualizar", (PedidoDaConta pedido, HttpContext contexto, Atendimento atendimento) =>
            atendimento.Atualizar(LerNick(pedido.Conta), Navegador(contexto)));

        api.MapPost("/meta", (PedidoDeMeta pedido, HttpContext contexto, Atendimento atendimento) =>
            atendimento.AssumirMeta(LerNick(pedido.Conta), Navegador(contexto), pedido.PontoId));

        api.MapPost("/meta/desfazer", (PedidoDaConta pedido, HttpContext contexto, Atendimento atendimento) =>
        {
            atendimento.DesfazerMeta(LerNick(pedido.Conta), Navegador(contexto));
            return Results.NoContent();
        });

        api.MapPost("/apagar", (PedidoDaConta pedido, HttpContext contexto, Atendimento atendimento) =>
        {
            if (atendimento.Apagar(LerNick(pedido.Conta), Navegador(contexto)))
                contexto.Response.Cookies.Delete(Cookie);

            return Results.NoContent();
        });
    }

    /// <summary>Transforma recusa e defeito na resposta que as telas entendem.</summary>
    public static void UseRecusas(this WebApplication app)
    {
        var log = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Retake.Api");
        app.Use(async (contexto, seguir) =>
        {
            RecusaException recusa;
            try
            {
                await seguir(contexto);

                // Para corpo grande demais, o ASP.NET só põe o código, sem exceção nem texto
                if (contexto.Response.StatusCode != StatusCodes.Status413PayloadTooLarge)
                    return;

                recusa = RecusaException.PedidoInvalido();
            }
            catch (RecusaException erro)
            {
                recusa = erro;
            }
            catch (BadHttpRequestException)
            {
                recusa = RecusaException.PedidoInvalido();
            }
            catch (OperationCanceledException) when (contexto.RequestAborted.IsCancellationRequested)
            {
                return;
            }
            catch (Exception erro)
            {
                PedidoFalhou(log, erro);
                recusa = RecusaException.Falhou();
            }

            if (contexto.Response.HasStarted)
                return;

            contexto.Response.StatusCode = recusa.Codigo;
            if (recusa.TentarEm is { } espera)
                contexto.Response.Headers.RetryAfter = ((int)Math.Ceiling(espera.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

            await contexto.Response.WriteAsJsonAsync(new RespostaDeRecusa(recusa.Motivo, recusa.Message));
        });
    }

    private static Nick LerNick(string? conta) => Nick.Ler(conta) ?? throw RecusaException.NickInvalido();

    /// <summary>Sem cookie, vale um navegador que nunca autorizou nada.</summary>
    private static string Navegador(HttpContext contexto) => PastaDoJogador.Resumir(LerCookie(contexto) ?? "");

    private static string? LerCookie(HttpContext contexto) =>
        contexto.Request.Cookies[Cookie] is { Length: 32 } valor && valor.All(char.IsAsciiHexDigitLower) ? valor : null;

    private static void GravarCookie(HttpContext contexto, string navegador, Configuracao configuracao) =>
        contexto.Response.Cookies.Append(Cookie, navegador, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Secure = contexto.Request.IsHttps
                || (configuracao.AtrasDeProxy && contexto.Request.Headers["X-Forwarded-Proto"].ToString() == "https"),
            MaxAge = TimeSpan.FromDays(DiasDoCookie),
            Path = "/",
            IsEssential = true,
        });

    /// <summary>
    /// O último endereço do <c>X-Forwarded-For</c> é o que o proxy viu. Os de antes dele quem escreve é o visitante.
    /// </summary>
    private static IPAddress LerIp(HttpContext contexto, Configuracao configuracao)
    {
        var ultimo = configuracao.AtrasDeProxy
            ? contexto.Request.Headers["X-Forwarded-For"].ToString().Split(',')[^1].Trim()
            : "";
        return IPAddress.TryParse(ultimo, out var ip) ? ip : contexto.Connection.RemoteIpAddress ?? IPAddress.None;
    }

    [LoggerMessage(LogLevel.Error, "O pedido falhou")]
    private static partial void PedidoFalhou(ILogger log, Exception erro);
}

// Classes, e não records: o ToString de um record escreveria a conta inteira num log de depuração.

internal sealed class PedidoDaConta
{
    public string? Conta { get; init; }
}

internal sealed class PedidoDeAnalise
{
    public string? Conta { get; init; }

    public bool Autorizo { get; init; }
}

internal sealed class PedidoDeMeta
{
    public string? Conta { get; init; }

    public string? PontoId { get; init; }
}
