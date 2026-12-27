using Retake.Analise;
using Retake.Analise.Conselhos;
using Retake.Testes.Analise;

namespace Retake.Testes.Conselhos;

/// <summary>
/// Partidas de um round só em que cada jogador causa um dano conhecido, para testar uma regra do motor de cada vez.
/// </summary>
internal static class Sinteticas
{
    public static readonly DateTimeOffset Inicio = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    /// <summary>Um ponto de ADR vale 0,01 round em cada round.</summary>
    public static readonly Candidato Adr = new()
    {
        Id = "adr",
        Nome = "ADR",
        Historia = "adr",
        Metrica = Metricas.Adr,
        Regua = Regua.Partida,
        Peso = _ => 0.01,
        Fraco = _ => new Conserto("Cause mais dano", "", "", "o dano", "", new Treino("", "", "")),
        Forte = _ => new Elogio("Continue causando dano", "", "", "o dano"),
    };

    public static readonly Candidato NaPrimeira = Adr with
    {
        Id = "primeira",
        Recorte = Recorte.NaSessao(1),
        Regua = Regua.SiMesmo,
    };

    /// <summary>Uma partida por dia. Os outros causam 100, com 10 para mais ou para menos.</summary>
    /// <param name="quantas">Quantas partidas.</param>
    /// <param name="meu">O dano dele em cada partida, antes da mesma variação dos outros.</param>
    /// <param name="mudar">O que mais mudar na partida.</param>
    public static Historico PorDia(
        int quantas, Func<int, double> meu, Func<PartidaFabricada, int, PartidaFabricada>? mudar = null) =>
        Montar(quantas, meu, i => Inicio.AddDays(i), mudar);

    public static Historico Montar(
        int quantas,
        Func<int, double> meu,
        Func<int, DateTimeOffset> quando,
        Func<PartidaFabricada, int, PartidaFabricada>? mudar = null)
    {
        var acaso = new Random(3);
        return Contas.Historico([.. Enumerable.Range(0, quantas).Select(i =>
        {
            var partida = new PartidaFabricada().ComId($"{i:000}").Em(quando(i)).Round(Time.Red, r =>
            {
                r.Dano("eu", (int)meu(i) + acaso.Next(-10, 11));
                foreach (var outro in (string[])["r2", "r3", "r4", "r5", "b1", "b2", "b3", "b4", "b5"])
                    r.Dano(outro, 100 + acaso.Next(-10, 11));
            });
            return mudar?.Invoke(partida, i) ?? partida;
        })]);
    }

    public static Avaliacao Avaliar(Historico historico, Candidato candidato, int outrosTestados = 0, TimeZoneInfo? fuso = null) =>
        new Avaliador(new Banca(historico, fuso ?? TimeZoneInfo.Utc))
            .Avaliar([candidato, .. Enumerable.Repeat(candidato, outrosTestados)])[0];

    public static ResultadoDaTentativa Tentativa(this Avaliacao avaliacao, string comecoDoTeste) =>
        avaliacao.Tentativas.Single(t => t.Teste.StartsWith(comecoDoTeste, StringComparison.Ordinal));
}
