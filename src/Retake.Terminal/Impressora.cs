using System.Globalization;
using Retake.Analise;

namespace Retake.Terminal;

/// <summary>Escreve as tabelas. Só saem números, mapas e agentes: nunca quem é o jogador nem quem jogou com ele.</summary>
internal sealed class Impressora(TextWriter saida, TimeZoneInfo fuso)
{
    private const int LarguraDoNome = 40;
    private const int LarguraDaRegua = 40;

    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");

    public void Imprimir(Historico historico, Resultado resultado, IReadOnlyList<Metrica> metricasPorRecorte)
    {
        ImprimirResumo(historico, resultado);

        saida.WriteLine();
        ImprimirCabecalho("Métrica");
        foreach (var metrica in Metricas.Todas)
            ImprimirLinha(metrica.Nome, resultado.Medicao(metrica, Recorte.Geral));

        foreach (var metrica in metricasPorRecorte)
            ImprimirRecortes(resultado, metrica);
    }

    private void ImprimirResumo(Historico historico, Resultado resultado)
    {
        var primeira = TimeZoneInfo.ConvertTime(historico.Partidas[0].Inicio, fuso);
        var ultima = TimeZoneInfo.ConvertTime(historico.Partidas[^1].Inicio, fuso);
        var vitorias = historico.Partidas.Count(p => p.Venceu);

        saida.WriteLine(string.Create(
            Brasil,
            $"{resultado.Partidas} partidas, {resultado.Rounds:N0} rounds, de {primeira:dd/MM/yyyy} a {ultima:dd/MM/yyyy}. {vitorias} vitórias."));
        saida.WriteLine("Partida e agente mostram o valor de comparação, a diferença e a margem de 95% dela; resto, só a diferença e a margem.");
        saida.WriteLine("  partida: os outros nove das mesmas partidas");
        saida.WriteLine("  agente:  quem jogou com o mesmo agente ou, sem amostra, na mesma função");
        saida.WriteLine("  resto:   o recorte contra o resto do jogo dele, os dois descontados do que os outros nove fizeram");
        saida.WriteLine("  *        a margem inteira fica de um lado só do zero");
    }

    private void ImprimirRecortes(Resultado resultado, Metrica metrica)
    {
        var medicoes = resultado.Medicoes
            .Where(m => m.Metrica == metrica && m.Recorte != Recorte.Geral)
            .OrderBy(m => m.Recorte.Dimensao)
            .ThenBy(m => m.Recorte.Nome, StringComparer.Ordinal);

        saida.WriteLine();
        ImprimirCabecalho($"{metrica}, por recorte");
        foreach (var medicao in medicoes)
            ImprimirLinha(medicao.Recorte.Nome, medicao);
    }

    private void ImprimirCabecalho(string titulo) => EscreverLinha(
        titulo.PadRight(LarguraDoNome),
        "valor".PadLeft(8),
        "amostra".PadLeft(8),
        "partida".PadLeft(8).PadRight(LarguraDaRegua),
        "agente".PadLeft(8).PadRight(LarguraDaRegua),
        "resto".PadLeft(8));

    private void ImprimirLinha(string nome, Medicao? medicao)
    {
        if (medicao is null)
        {
            EscreverLinha(nome.PadRight(LarguraDoNome), "sem amostra");
            return;
        }

        var formato = medicao.Metrica.Unidade is Unidade.Dano or Unidade.Metros or Unidade.Score ? "F1" : "F3";
        EscreverLinha(
            nome.PadRight(LarguraDoNome),
            medicao.Valor.ToString(formato, Brasil).PadLeft(8),
            medicao.Amostra.ToString("N0", Brasil).PadLeft(8),
            Descrever(medicao.ContraAPartida, formato),
            Descrever(medicao.ContraOAgente, formato),
            Descrever(medicao.ContraSiMesmo, formato, comReferencia: false));
    }

    private static string Descrever(Comparacao? comparacao, string formato, bool comReferencia = true)
    {
        if (comparacao is null)
            return "-".PadLeft(8).PadRight(LarguraDaRegua);

        var valores = Numero(comparacao.Diferenca, sinal: true).PadLeft(8);
        if (comReferencia)
            valores = Numero(comparacao.Referencia).PadLeft(8) + valores;

        var margem = comparacao.Margem is { } m
            ? $" [{Numero(m.De, sinal: true)}; {Numero(m.Ate, sinal: true)}]{(m.SeparaDoAcaso ? "*" : "")}"
            : " (poucas partidas)";

        return (valores + margem).PadRight(LarguraDaRegua);

        string Numero(double valor, bool sinal = false) =>
            (sinal && valor > 0 ? "+" : "") + valor.ToString(formato, Brasil);
    }

    private void EscreverLinha(params string[] colunas) => saida.WriteLine(string.Join("  ", colunas).TrimEnd());
}
