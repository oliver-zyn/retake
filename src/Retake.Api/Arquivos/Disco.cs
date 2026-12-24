namespace Retake.Api.Arquivos;

/// <summary>Grava, apaga e sabe quanto espaço está em uso, sem varrer a pasta a cada pergunta.</summary>
internal sealed class Disco(string raiz)
{
    private const string Temporario = ".tmp";

    private long _usado;

    public string Raiz { get; } = raiz;

    public long Usado => Interlocked.Read(ref _usado);

    /// <summary>Conta o que já existe e joga fora o que uma queda deixou pela metade.</summary>
    public void Abrir()
    {
        var pasta = Directory.CreateDirectory(Raiz);
        foreach (var arquivo in pasta.EnumerateFiles("*", SearchOption.AllDirectories))
        {
            if (arquivo.Name.EndsWith(Temporario, StringComparison.Ordinal))
                arquivo.Delete();
            else
                _usado += arquivo.Length;
        }
    }

    /// <summary>Grava ao lado e troca no fim: uma queda no meio deixa o arquivo antigo inteiro.</summary>
    public void Gravar(string arquivo, ReadOnlySpan<byte> conteudo)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(arquivo)!);
        var temporario = $"{arquivo}.{Guid.NewGuid():N}{Temporario}";
        try
        {
            using (var destino = new FileStream(temporario, FileMode.CreateNew, FileAccess.Write))
            {
                destino.Write(conteudo);
                destino.Flush(flushToDisk: true);
            }

            var antes = Tamanho(arquivo);
            File.Move(temporario, arquivo, overwrite: true);
            Interlocked.Add(ref _usado, conteudo.Length - antes);
        }
        catch
        {
            File.Delete(temporario);
            throw;
        }
    }

    public void Apagar(string arquivo)
    {
        if (!File.Exists(arquivo))
            return;

        var tamanho = Tamanho(arquivo);
        File.Delete(arquivo);
        Interlocked.Add(ref _usado, -tamanho);
    }

    public void ApagarPasta(string pasta)
    {
        if (!Directory.Exists(pasta))
            return;

        foreach (var arquivo in Directory.EnumerateFiles(pasta, "*", SearchOption.AllDirectories).ToArray())
            Apagar(arquivo);

        Directory.Delete(pasta, recursive: true);
    }

    private static long Tamanho(string arquivo) => new FileInfo(arquivo) is { Exists: true } existe ? existe.Length : 0;
}
