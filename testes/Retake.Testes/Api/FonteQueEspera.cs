using System.Collections;
using Retake.Analise;

namespace Retake.Testes.Api;

/// <summary>Um ponto em que a análise para até o teste mandar seguir.</summary>
internal sealed class Parada : IDisposable
{
    private readonly ManualResetEventSlim _solta = new();

    public bool Chegou { get; private set; }

    public void Esperar()
    {
        Chegou = true;
        _solta.Wait(TimeSpan.FromSeconds(60));
    }

    public void Soltar() => _solta.Set();

    public void Dispose() => _solta.Dispose();
}

/// <param name="original">De onde as partidas vêm.</param>
/// <param name="parada">Onde esperar.</param>
/// <param name="naConta">Falso para com a primeira partida ainda por ler; verdadeiro, com todas lidas e a conta começando.</param>
internal sealed class FonteQueEspera(IFonteDePartidas original, Parada parada, bool naConta) : IFonteDePartidas, IDisposable
{
    public int PartidasPorPagina => original.PartidasPorPagina;

    public Task<Conta?> AcharConta(Nick nick, CancellationToken cancelar) => original.AcharConta(nick, cancelar);

    public Task<IReadOnlyList<PartidaBaixada>> BaixarPagina(Conta conta, int inicio, CancellationToken cancelar) =>
        original.BaixarPagina(conta, inicio, cancelar);

    public TimeSpan Estimar(int consultas) => original.Estimar(consultas);

    public Partida Ler(Stream conteudo)
    {
        if (!naConta)
            parada.Esperar();

        var partida = original.Ler(conteudo);
        return naConta ? partida with { Jogadores = new ListaQueEspera(partida.Jogadores, parada) } : partida;
    }

    public void Dispose() => (original as IDisposable)?.Dispose();
}

/// <summary>Ler uma partida não olha os jogadores dela; a conta começa por eles.</summary>
internal sealed class ListaQueEspera(IReadOnlyList<Jogador> original, Parada parada) : IReadOnlyList<Jogador>
{
    public int Count => original.Count;

    public Jogador this[int index] => original[index];

    public IEnumerator<Jogador> GetEnumerator()
    {
        parada.Esperar();
        return original.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
