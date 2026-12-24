using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Retake.Analise;
using Retake.Analise.Conselhos;

namespace Retake.Api.Arquivos;

/// <summary>
/// Tudo o que se guarda de um jogador. Não se protege de duas chamadas ao mesmo tempo: quem usa segura a trava do
/// jogador, também para ler. Assim nenhum arquivo está aberto quando a pasta é apagada.
/// </summary>
internal sealed partial class PastaDoJogador(string pasta, Disco disco)
{
    private const string Comprimida = ".json.gz";
    private const string SemComprimir = ".json";

    private string ArquivoDaFicha => Path.Combine(pasta, "jogador.json");

    private string ArquivoDoRelatorio => Path.Combine(pasta, "relatorio.json");

    private string PastaDasPartidas => Path.Combine(pasta, "partidas");

    private string PastaDasMetas => Path.Combine(pasta, "metas");

    public Ficha? LerFicha() => Ler<Ficha>(ArquivoDaFicha);

    public void Gravar(Ficha ficha) => Escrever(ArquivoDaFicha, ficha);

    public Analisado? LerRelatorio() => Ler<Analisado>(ArquivoDoRelatorio);

    public void Gravar(Analisado analisado) => Escrever(ArquivoDoRelatorio, analisado);

    public Metas LerMetas(string navegador) => Ler<Metas>(ArquivoDasMetas(navegador)) ?? new Metas();

    public void Gravar(string navegador, Metas metas) => Escrever(ArquivoDasMetas(navegador), metas);

    public IReadOnlyList<string> NavegadoresComMeta() => Directory.Exists(PastaDasMetas)
        ? [.. Directory.EnumerateFiles(PastaDasMetas, "*" + SemComprimir).Select(a => Path.GetFileNameWithoutExtension(a))]
        : [];

    /// <summary>Os nomes das partidas salvas. Uma partida copiada para cá sem comprimir também vale.</summary>
    public IEnumerable<string> Partidas() => Directory.Exists(PastaDasPartidas)
        ? Directory.EnumerateFiles(PastaDasPartidas)
            .Select(a => Path.GetFileName(a))
            .Select(a => a.EndsWith(Comprimida, StringComparison.Ordinal) ? a[..^Comprimida.Length]
                : a.EndsWith(SemComprimir, StringComparison.Ordinal) ? a[..^SemComprimir.Length]
                : null)
            .OfType<string>()
        : [];

    public void Salvar(string nome, PartidaBaixada partida)
    {
        using var comprimida = new MemoryStream();
        using (var gzip = new GZipStream(comprimida, CompressionLevel.Optimal, leaveOpen: true))
            gzip.Write(partida.Conteudo);

        disco.Gravar(ArquivoDaPartida(nome, Comprimida), comprimida.GetBuffer().AsSpan(0, (int)comprimida.Length));
    }

    /// <returns>A partida pronta para ler, já fora do disco.</returns>
    public Stream Abrir(string nome)
    {
        var comprimida = ArquivoDaPartida(nome, Comprimida);
        return File.Exists(comprimida)
            ? new GZipStream(new MemoryStream(File.ReadAllBytes(comprimida)), CompressionMode.Decompress)
            : new MemoryStream(File.ReadAllBytes(ArquivoDaPartida(nome, SemComprimir)));
    }

    public void ApagarPartida(string nome)
    {
        disco.Apagar(ArquivoDaPartida(nome, Comprimida));
        disco.Apagar(ArquivoDaPartida(nome, SemComprimir));
    }

    /// <summary>
    /// A ficha sai por último: enquanto ela existe, também depois de reiniciar, dá para achar o jogador e terminar de apagar.
    /// </summary>
    public void ApagarTudo()
    {
        disco.ApagarPasta(PastaDasMetas);
        ApagarOQueDaParaBaixarDeNovo();
        disco.ApagarPasta(pasta);
    }

    /// <summary>
    /// Apaga tudo menos as metas dos outros navegadores. O site não tem senha: sem esta exceção, qualquer um apagaria a meta
    /// de outra pessoa, que é o que não dá para baixar de novo.
    /// </summary>
    public void ApagarTudoDe(string navegador)
    {
        disco.Apagar(ArquivoDasMetas(navegador));
        if (NavegadoresComMeta().Count == 0)
        {
            ApagarTudo();
            return;
        }

        ApagarOQueDaParaBaixarDeNovo();
    }

    /// <summary>O id vem de fora e vira nome de arquivo: o que não parece um id é trocado por um resumo dele.</summary>
    public static string NomeDaPartida(string id) => IdComum().IsMatch(id) ? id : Resumir(id);

    /// <summary>
    /// Um nome que não diz de quem é. Serve para a pasta, no lugar do puuid, e para o navegador, no lugar do que está no
    /// cookie.
    /// </summary>
    public static string Resumir(string segredo) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(segredo)))[..32];

    private void ApagarOQueDaParaBaixarDeNovo()
    {
        disco.Apagar(ArquivoDoRelatorio);
        disco.ApagarPasta(PastaDasPartidas);
        disco.Apagar(ArquivoDaFicha);
    }

    private string ArquivoDasMetas(string navegador) => Path.Combine(PastaDasMetas, navegador + SemComprimir);

    private string ArquivoDaPartida(string nome, string extensao) => Path.Combine(PastaDasPartidas, nome + extensao);

    /// <returns>Nulo também quando o arquivo está quebrado ou é de uma versão que não dá mais para ler.</returns>
    private static T? Ler<T>(string arquivo)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllBytes(arquivo), RelatorioEmJson.Opcoes);
        }
        catch (Exception erro) when (erro is FileNotFoundException or DirectoryNotFoundException or JsonException)
        {
            return null;
        }
    }

    private void Escrever<T>(string arquivo, T conteudo) =>
        disco.Gravar(arquivo, JsonSerializer.SerializeToUtf8Bytes(conteudo, RelatorioEmJson.Opcoes));

    [GeneratedRegex("^[A-Za-z0-9-]{1,64}$")]
    private static partial Regex IdComum();
}
