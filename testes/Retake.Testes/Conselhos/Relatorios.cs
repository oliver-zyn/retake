using System.Collections.Concurrent;
using Retake.Analise.Conselhos;

namespace Retake.Testes.Conselhos;

/// <summary>Relatórios de históricos inventados, guardados para que vários testes olhem o mesmo sem refazer a conta.</summary>
internal static class Relatorios
{
    public static readonly Perfil FrioNaPrimeira = new() { QuedaNaPrimeira = 0.8 };

    private static readonly ConcurrentDictionary<(int, int, Perfil), Lazy<Relatorio>> Prontos = [];

    public static Relatorio ComCertezaMedia => De(semente: 4, partidas: 200, new Perfil { Habilidade = 0.3 });

    public static Relatorio De(int semente, int partidas, Perfil? perfil = null)
    {
        perfil ??= new Perfil();
        return Prontos.GetOrAdd(
            (semente, partidas, perfil),
            _ => new Lazy<Relatorio>(() =>
                Conselheiro.Relatar(Simulador.Historico(semente, partidas, perfil), TimeZoneInfo.Utc))).Value;
    }
}
