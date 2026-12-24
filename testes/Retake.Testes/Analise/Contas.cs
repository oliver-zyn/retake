using Retake.Analise;

namespace Retake.Testes.Analise;

internal static class Contas
{
    public static Historico Historico(params PartidaFabricada[] partidas) =>
        Retake.Analise.Historico.Criar(partidas.Select(p => p.Montar()), PartidaFabricada.Eu);

    /// <summary>Mede uma métrica em um round só, em que o Red ataca.</summary>
    public static Medicao? NoRound(Metrica metrica, Action<RoundFabricado> montar, Time vencedor = Time.Red) =>
        Historico(new PartidaFabricada().Round(vencedor, montar)).Analisar().Medicao(metrica, Recorte.Geral);

    /// <summary>O mesmo, em um round em que o Red defende.</summary>
    public static Medicao? NaDefesa(Metrica metrica, Action<RoundFabricado> montar, Time vencedor = Time.Red) =>
        Historico(new PartidaFabricada().Rounds(12, Time.Red).Round(vencedor, montar))
            .Analisar()
            .Medicao(metrica, Recorte.Defesa);
}
