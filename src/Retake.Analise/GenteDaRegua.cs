namespace Retake.Analise;

/// <summary>
/// Diz se já há gente bastante para servir de régua. Conta pessoas: a mesma em dez partidas mostra como ela joga, e não como
/// se joga.
/// </summary>
internal sealed class GenteDaRegua
{
    public const int MinimoDePessoas = 10;

    private readonly HashSet<JogadorId> _pessoas = [];
    private int _partidas;
    private int _ultima = -1;

    /// <summary>Elas podem vir todas de poucas partidas, e aí não há o que sortear para a margem.</summary>
    public bool Basta => _pessoas.Count >= MinimoDePessoas && _partidas >= Sorteio.MinimoDePartidas;

    /// <param name="partida">A posição da partida no histórico. Todos os de uma vêm em seguida.</param>
    /// <param name="jogador">Quem tem amostra nela.</param>
    public void Contar(int partida, JogadorId jogador)
    {
        if (partida != _ultima)
            (_ultima, _partidas) = (partida, _partidas + 1);

        // Passado o mínimo, guardar cada um só gastaria tempo
        if (_pessoas.Count < MinimoDePessoas)
            _pessoas.Add(jogador);
    }
}
