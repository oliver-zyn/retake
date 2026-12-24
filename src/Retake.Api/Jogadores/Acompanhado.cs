using Retake.Api.Arquivos;

namespace Retake.Api.Jogadores;

/// <summary>
/// Um jogador guardado. Quem mexe na pasta, na ficha ou nas partidas dele segura a <see cref="Trava"/>, e confere
/// <see cref="Apagado"/> antes de gravar: a busca e a análise correm enquanto ele apaga os dados.
/// </summary>
internal sealed class Acompanhado(string id, PastaDoJogador pasta, Ficha ficha)
{
    /// <summary>O nome da pasta. Não diz quem ele é.</summary>
    public string Id { get; } = id;

    public Lock Trava { get; } = new();

    public PastaDoJogador Pasta { get; } = pasta;

    public Ficha Ficha { get; private set; } = ficha;

    /// <summary>Os nomes das partidas no disco.</summary>
    public HashSet<string> Salvas { get; } = [.. pasta.Partidas()];

    /// <summary>Desde quando a fonte falha para ele. Nulo quando a última consulta deu certo.</summary>
    public DateTimeOffset? ForaDesde { get; set; }

    /// <summary>Quantas partidas havia na última vez em que se pediu a análise.</summary>
    public int PedidasParaAnalise { get; set; }

    /// <summary>Quando a análise quebrou. Sem isto, cada consulta da tela a faria quebrar de novo.</summary>
    public DateTimeOffset? AnaliseFalhouEm { get; set; }

    public bool Apagado { get; private set; }

    /// <summary>Interrompe a busca quando os dados são apagados.</summary>
    public CancellationTokenSource Fim { get; } = new();

    /// <summary>Muda a ficha na memória e no disco.</summary>
    public void Mudar(Func<Ficha, Ficha> mudanca)
    {
        Ficha = mudanca(Ficha);
        Pasta.Gravar(Ficha);
    }

    public void Apagar(Action<PastaDoJogador> apagar)
    {
        try
        {
            apagar(Pasta);
            Apagado = true;
        }
        catch
        {
            // Parte pode ter saído antes da falha
            Salvas.Clear();
            Salvas.UnionWith(Pasta.Partidas());
            throw;
        }
    }
}
