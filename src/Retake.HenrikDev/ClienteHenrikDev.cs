using System.Buffers.Text;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Retake.Analise;

namespace Retake.HenrikDev;

/// <summary>
/// Busca contas e partidas na API da HenrikDev. Uma consulta por vez, para que o limite valha para todos juntos. Só espera
/// e pede de novo quando a API manda; do resto, quem usa decide. O endereço das consultas leva nick e puuid: ele nunca
/// entra em mensagem de erro.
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
        if (await Pedir(caminho, cancelar) is not { } resposta)
            return null;

        var dados = JsonElement.Parse(resposta.Span);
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

        // Para quem nunca jogou ranked, a API responde que não achou
        if (await Pedir(caminho, cancelar) is not { } dados)
            return [];

        if (dados.Span[0] != '[')
            throw new FonteForaDoArException("a página veio sem a lista de partidas");

        return [.. Itens(dados).Select(Embrulhar).OfType<PartidaBaixada>()];
    }

    public Partida Ler(Stream conteudo) => LeitorDePartidas.Ler(conteudo);

    public TimeSpan Estimar(int consultas) => _ritmo.Estimar(consultas);

    public void Dispose()
    {
        http.Dispose();
        _umaPorVez.Dispose();
    }

    private static PartidaBaixada? Embrulhar(ReadOnlyMemory<byte> partida)
    {
        if (Campo(partida, "metadata") is not { } cru
            || JsonElement.Parse(cru.Span) is var metadados && metadados.ValueKind != JsonValueKind.Object
            || Texto(metadados, "match_id") is not { Length: > 0 } id
            || !metadados.TryGetProperty("started_at", out var quando)
            || quando.ValueKind != JsonValueKind.String
            || !quando.TryGetDateTimeOffset(out var inicio))
        {
            return null;
        }

        return new PartidaBaixada(id, inicio, partida.ToArray());
    }

    /// <returns>O texto do campo <c>data</c>. Nulo quando a API diz que não existe.</returns>
    private async Task<ReadOnlyMemory<byte>?> Pedir(string caminho, CancellationToken cancelar)
    {
        await _umaPorVez.WaitAsync(cancelar);
        try
        {
            var recusas = 0;
            while (true)
            {
                await _ritmo.EsperarAVez(cancelar);
                var (codigo, dados, motivo) = await PedirUmaVez(caminho, cancelar);
                switch (codigo)
                {
                    case 200:
                        return dados;

                    // Nick com caractere que o jogo não aceita é nick que não existe
                    case 400 or 404:
                        return null;

                    case 401 or 403:
                        throw new FonteForaDoArException("a chave foi recusada");

                    case 429 when ++recusas < MaximoDeRecusas:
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
    private async Task<(int Codigo, ReadOnlyMemory<byte> Dados, string Motivo)> PedirUmaVez(string caminho, CancellationToken cancelar)
    {
        using var limite = new CancellationTokenSource(opcoes.TempoLimite, relogio);
        using var parar = CancellationTokenSource.CreateLinkedTokenSource(cancelar, limite.Token);
        using var pedido = new HttpRequestMessage(HttpMethod.Get, new Uri(opcoes.Endereco, caminho));
        pedido.Headers.TryAddWithoutValidation("Authorization", opcoes.Chave);
        pedido.Headers.TryAddWithoutValidation("Accept", "application/json");

        var comeco = relogio.GetTimestamp();
        try
        {
            using var resposta = await http.SendAsync(pedido, HttpCompletionOption.ResponseHeadersRead, parar.Token);
            var codigo = (int)resposta.StatusCode;
            ReadOnlyMemory<byte> dados = default;
            if (codigo == 200)
            {
                using var corpo = new MemoryStream();
                await resposta.Content.CopyToAsync(corpo, parar.Token);
                (codigo, dados) = Abrir(corpo.GetBuffer().AsMemory(0, (int)corpo.Length));
            }

            var zeraEm = Segundos(resposta, "x-ratelimit-reset") ?? Segundos(resposta, "retry-after");
            if (codigo == (int)HttpStatusCode.TooManyRequests)
                _ritmo.Parar(zeraEm);
            else
                _ritmo.Anotar(Inteiro(resposta, "x-ratelimit-remaining"), zeraEm, relogio.GetElapsedTime(comeco));

            if (codigo == 200)
                return (200, dados, "");

            return (codigo, default, codigo == 0 ? "a resposta veio com erro no corpo" : $"resposta {codigo}");
        }
        catch (OperationCanceledException) when (!cancelar.IsCancellationRequested)
        {
            return (0, default, "o tempo esgotou");
        }
        catch (JsonException)
        {
            return (0, default, "a resposta não é um JSON");
        }
        catch (Exception erro) when (erro is HttpRequestException or IOException)
        {
            return (0, default, "sem conexão");
        }
        finally
        {
            _ritmo.Contar();
        }
    }

    /// <summary>A API também responde 200 com o erro dentro.</summary>
    private static (int Codigo, ReadOnlyMemory<byte> Dados) Abrir(ReadOnlyMemory<byte> corpo)
    {
        var dados = Campo(corpo, "data");
        if (Campo(corpo, "status") is { } status && Utf8Parser.TryParse(status.Span, out int codigo, out _) && codigo >= 400)
            return (codigo, default);

        var temErro = Campo(corpo, "errors") is { } erros && erros.Span[0] == '[' && Itens(erros).Count > 0;
        return temErro || dados is null ? (0, default) : (200, dados.Value);
    }

    /// <summary>
    /// O texto de um campo, sem montar o objeto em volta. Uma página tem 4 MB, e o <see cref="JsonDocument"/> dela alugaria
    /// mais 15 do <c>ArrayPool</c>, que os guarda para cada linha de execução: falta memória para a análise.
    /// </summary>
    private static ReadOnlyMemory<byte>? Campo(ReadOnlyMemory<byte> objeto, string nome)
    {
        var leitor = new Utf8JsonReader(objeto.Span);
        ReadOnlyMemory<byte>? valor = null;
        while (leitor.Read())
        {
            if (leitor.TokenType != JsonTokenType.PropertyName)
            {
                // Lista na raiz: pular, para nenhum campo de dentro dela passar por campo do objeto
                if (leitor.TokenType == JsonTokenType.StartArray)
                    leitor.Skip();

                continue;
            }

            var achou = leitor.ValueTextEquals(nome);
            leitor.Read();
            var inicio = (int)leitor.TokenStartIndex;
            leitor.Skip();
            if (achou)
                valor = objeto[inicio..(int)leitor.BytesConsumed];
        }

        return valor;
    }

    private static List<ReadOnlyMemory<byte>> Itens(ReadOnlyMemory<byte> lista)
    {
        var leitor = new Utf8JsonReader(lista.Span);
        var itens = new List<ReadOnlyMemory<byte>>();
        leitor.Read();
        while (leitor.Read() && leitor.TokenType != JsonTokenType.EndArray)
        {
            var inicio = (int)leitor.TokenStartIndex;
            leitor.Skip();
            itens.Add(lista[inicio..(int)leitor.BytesConsumed]);
        }

        return itens;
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
