using System.Net;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Retake.Analise;

namespace Retake.HenrikDev;

/// <summary>
/// Busca contas e partidas na API da HenrikDev. Uma consulta por vez, para que o limite valha para todos juntos. O endereço
/// das consultas leva nick e puuid: ele nunca entra em mensagem de erro.
/// </summary>
/// <param name="http">Sem registro de pedidos: o do <c>IHttpClientFactory</c> escreveria o endereço no log.</param>
/// <param name="opcoes">A chave, o limite e as esperas.</param>
/// <param name="relogio">Quem conta as esperas.</param>
public sealed partial class ClienteHenrikDev(HttpClient http, OpcoesDaHenrikDev opcoes, TimeProvider relogio)
    : IFonteDePartidas, IDisposable
{
    /// <summary>A API é quem diz quanto esperar depois de um 429. Mais que isto seguido não é excesso, é defeito.</summary>
    private const int MaximoDeRecusas = 5;

    private readonly Ritmo _ritmo = new(opcoes.ConsultasPorMinuto, relogio);
    private readonly SemaphoreSlim _umaPorVez = new(1);

    public int PartidasPorPagina => 10;

    public async Task<Conta?> AcharConta(Nick nick, CancellationToken cancelar)
    {
        var caminho = $"/valorant/v2/account/{Uri.EscapeDataString(nick.Nome)}/{Uri.EscapeDataString(nick.Tag)}";
        using var resposta = await Pedir(caminho, cancelar);
        if (resposta is null)
            return null;

        var dados = resposta.RootElement.GetProperty("data");
        if (dados.ValueKind != JsonValueKind.Object || Texto(dados, "puuid") is not { Length: > 0 } puuid)
            throw new FonteForaDoArException("a conta veio sem id");

        if (Texto(dados, "region") is not { } regiao || !Regiao().IsMatch(regiao))
            throw new FonteForaDoArException("a conta veio sem região");

        var console = dados.TryGetProperty("platforms", out var plataformas)
            && plataformas.ValueKind == JsonValueKind.Array
            && plataformas.EnumerateArray().FirstOrDefault() is { ValueKind: JsonValueKind.String } primeira
            && primeira.GetString()!.Contains("console", StringComparison.OrdinalIgnoreCase);

        var atual = Nick.Ler($"{Texto(dados, "name")}#{Texto(dados, "tag")}") ?? nick;
        return new Conta(new JogadorId(puuid), atual, regiao, console ? "console" : "pc");
    }

    public async Task<IReadOnlyList<PartidaBaixada>> BaixarPagina(Conta conta, int inicio, CancellationToken cancelar)
    {
        var caminho = $"/valorant/v4/by-puuid/matches/{conta.Regiao}/{conta.Plataforma}/{Uri.EscapeDataString(conta.Id.Valor)}"
            + $"?mode=competitive&size={PartidasPorPagina}&start={inicio}";
        using var resposta = await Pedir(caminho, cancelar);

        // Para quem nunca jogou ranked, a API responde que não achou
        if (resposta is null)
            return [];

        var dados = resposta.RootElement.GetProperty("data");
        if (dados.ValueKind != JsonValueKind.Array)
            throw new FonteForaDoArException("a página veio sem a lista de partidas");

        return [.. dados.EnumerateArray().Select(Embrulhar).OfType<PartidaBaixada>()];
    }

    public Partida Ler(Stream conteudo) => LeitorDePartidas.Ler(conteudo);

    public TimeSpan Estimar(int consultas) => _ritmo.Estimar(consultas);

    public void Dispose()
    {
        http.Dispose();
        _umaPorVez.Dispose();
    }

    private static PartidaBaixada? Embrulhar(JsonElement partida)
    {
        if (partida.ValueKind != JsonValueKind.Object
            || !partida.TryGetProperty("metadata", out var metadados)
            || metadados.ValueKind != JsonValueKind.Object
            || Texto(metadados, "match_id") is not { Length: > 0 } id
            || !metadados.TryGetProperty("started_at", out var quando)
            || quando.ValueKind != JsonValueKind.String
            || !quando.TryGetDateTimeOffset(out var inicio))
        {
            return null;
        }

        return new PartidaBaixada(id, inicio, JsonMarshal.GetRawUtf8Value(partida).ToArray());
    }

    /// <returns>Nulo quando a API diz que não existe.</returns>
    private async Task<JsonDocument?> Pedir(string caminho, CancellationToken cancelar)
    {
        await _umaPorVez.WaitAsync(cancelar);
        try
        {
            int falhas = 0, recusas = 0;
            while (true)
            {
                await _ritmo.EsperarAVez(cancelar);
                var (codigo, corpo, motivo) = await PedirUmaVez(caminho, cancelar);
                switch (codigo)
                {
                    case 200:
                        return corpo;

                    // Nick com caractere que o jogo não aceita é nick que não existe
                    case 400 or 404:
                        return null;

                    // Insistir não muda a resposta, e gastaria o limite
                    case 401 or 403:
                        throw new FonteForaDoArException("a chave foi recusada");

                    case 429 when ++recusas < MaximoDeRecusas:
                        break;

                    case not 429 when ++falhas < opcoes.Tentativas:
                        await Task.Delay(opcoes.PausaEntreTentativas * Math.Pow(2, falhas - 1), relogio, cancelar);
                        break;

                    default:
                        throw new FonteForaDoArException(motivo);
                }
            }
        }
        finally
        {
            _umaPorVez.Release();
        }
    }

    /// <returns>O código 200 só quando o corpo também diz que deu certo. Zero quando não houve resposta que se entenda.</returns>
    private async Task<(int Codigo, JsonDocument? Corpo, string Motivo)> PedirUmaVez(string caminho, CancellationToken cancelar)
    {
        using var limite = new CancellationTokenSource(opcoes.TempoLimite, relogio);
        using var parar = CancellationTokenSource.CreateLinkedTokenSource(cancelar, limite.Token);
        using var pedido = new HttpRequestMessage(HttpMethod.Get, new Uri(opcoes.Endereco, caminho));
        pedido.Headers.TryAddWithoutValidation("Authorization", opcoes.Chave);
        pedido.Headers.TryAddWithoutValidation("Accept", "application/json");

        var comeco = relogio.GetTimestamp();
        JsonDocument? corpo = null;
        try
        {
            using var resposta = await http.SendAsync(pedido, HttpCompletionOption.ResponseHeadersRead, parar.Token);
            var codigo = (int)resposta.StatusCode;
            if (codigo == 200)
            {
                await using var conteudo = await resposta.Content.ReadAsStreamAsync(parar.Token);
                corpo = await JsonDocument.ParseAsync(conteudo, cancellationToken: parar.Token);
                codigo = CodigoNoCorpo(corpo);
            }

            var zeraEm = Segundos(resposta, "x-ratelimit-reset") ?? Segundos(resposta, "retry-after");
            if (codigo == (int)HttpStatusCode.TooManyRequests)
                _ritmo.Parar(zeraEm);
            else
                _ritmo.Anotar(Inteiro(resposta, "x-ratelimit-remaining"), zeraEm, relogio.GetElapsedTime(comeco));

            if (codigo == 200)
                return (200, corpo, "");

            corpo?.Dispose();
            return (codigo, null, codigo == 0 ? "a resposta veio com erro no corpo" : $"resposta {codigo}");
        }
        catch (OperationCanceledException) when (!cancelar.IsCancellationRequested)
        {
            return (0, null, "o tempo esgotou");
        }
        catch (JsonException)
        {
            return (0, null, "a resposta não é um JSON");
        }
        catch (Exception erro) when (erro is HttpRequestException or IOException)
        {
            return (0, null, "sem conexão");
        }
        finally
        {
            _ritmo.Contar();
        }
    }

    /// <summary>A API também responde 200 com o erro dentro.</summary>
    private static int CodigoNoCorpo(JsonDocument corpo)
    {
        var raiz = corpo.RootElement;
        if (raiz.ValueKind != JsonValueKind.Object)
            return 0;

        var status = raiz.TryGetProperty("status", out var s) && s.ValueKind == JsonValueKind.Number && s.TryGetInt32(out var n) ? n : 200;
        if (status >= 400)
            return status;

        var temErro = raiz.TryGetProperty("errors", out var erros)
            && erros.ValueKind == JsonValueKind.Array && erros.GetArrayLength() > 0;
        return temErro || !raiz.TryGetProperty("data", out _) ? 0 : 200;
    }

    private static string? Texto(JsonElement objeto, string campo) =>
        objeto.TryGetProperty(campo, out var valor) && valor.ValueKind == JsonValueKind.String ? valor.GetString() : null;

    private static int? Inteiro(HttpResponseMessage resposta, string cabecalho) =>
        resposta.Headers.TryGetValues(cabecalho, out var valores) && int.TryParse(valores.First(), out var n) ? n : null;

    private static TimeSpan? Segundos(HttpResponseMessage resposta, string cabecalho) =>
        Inteiro(resposta, cabecalho) is { } n ? TimeSpan.FromSeconds(n) : null;

    [GeneratedRegex("^[a-z]{2,8}$")]
    private static partial Regex Regiao();
}
