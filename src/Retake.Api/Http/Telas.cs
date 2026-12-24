using Microsoft.Extensions.FileProviders;

namespace Retake.Api.Http;

/// <summary>Serve o build das telas e devolve o <c>index.html</c> nos endereços que só existem dentro dele.</summary>
internal static class Telas
{
    private const string Entrada = "index.html";

    private const string SemBuild = "As telas ainda não foram construídas. Na pasta web, rode: npm ci && npm run build";

    /// <summary>Ao lado do programa quando publicado; em desenvolvimento, o build mais perto, subindo as pastas.</summary>
    public static string? AcharPasta()
    {
        for (var pasta = new DirectoryInfo(AppContext.BaseDirectory); pasta is not null; pasta = pasta.Parent)
        {
            foreach (var candidata in (string[])["wwwroot", Path.Combine("web", "dist")])
            {
                var caminho = Path.Combine(pasta.FullName, candidata);
                if (File.Exists(Path.Combine(caminho, Entrada)))
                    return caminho;
            }
        }

        return null;
    }

    public static void ServirTelas(this WebApplication app, string? pasta)
    {
        if (pasta is not null)
        {
            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new PhysicalFileProvider(pasta),
                OnPrepareResponse = resposta => resposta.Context.Response.Headers.CacheControl =
                    // O nome de cada arquivo daqui muda junto com o conteúdo
                    resposta.Context.Request.Path.StartsWithSegments("/assets") ? "public, max-age=31536000, immutable" : "no-cache",
            });
        }

        app.MapFallback(async (HttpContext contexto) =>
        {
            var (pedido, resposta) = (contexto.Request, contexto.Response);
            if (pedido.Path.StartsWithSegments("/api"))
                throw RecusaException.NaoExiste();

            var leitura = HttpMethods.IsGet(pedido.Method) || HttpMethods.IsHead(pedido.Method);
            if (!leitura || Path.HasExtension(pedido.Path))
            {
                resposta.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            if (pasta is null)
            {
                resposta.StatusCode = StatusCodes.Status503ServiceUnavailable;
                resposta.ContentType = "text/plain; charset=utf-8";
                await resposta.WriteAsync(SemBuild);
                return;
            }

            // A tela de "página não existe" também está no index.html
            resposta.StatusCode = ETela(pedido.Path) ? StatusCodes.Status200OK : StatusCodes.Status404NotFound;
            resposta.ContentType = "text/html; charset=utf-8";
            resposta.Headers.CacheControl = "no-cache";
            await resposta.SendFileAsync(Path.Combine(pasta, Entrada));
        });
    }

    /// <summary>Os mesmos endereços de <c>web/src/rota.tsx</c>.</summary>
    private static bool ETela(PathString caminho) =>
        (caminho.Value ?? "").Split('/', StringSplitOptions.RemoveEmptyEntries) is [] or ["relatorio"] or ["evolucao"] or ["ponto", _];
}
