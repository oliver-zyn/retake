using Retake.Analise.Conselhos;
using Retake.Terminal;
using Retake.Testes.Conselhos;

namespace Retake.Testes.Terminal;

/// <summary>O texto do terminal diz o mesmo que o relatório.</summary>
public class ImpressoraDoRelatorioTestes
{
    private static readonly Relatorio Frio = Relatorios.De(semente: 1, partidas: 200, Relatorios.FrioNaPrimeira);

    [Theory]
    [InlineData(true, "resistiu    O teste? O resultado.")]
    [InlineData(false, "não fechou  O teste? O resultado.")]
    public void Diz_se_cada_tentativa_resistiu(bool resistiu, string linha)
    {
        var ponto = Frio.Consertar[0] with { Tentativas = [new TentativaDeDerrubar("O teste?", "O resultado.", resistiu)] };

        Assert.Contains(linha, Imprimir(Frio with { Consertar = [ponto], Manter = [] }));
    }

    [Fact]
    public void Custo_vai_junto_da_frase_e_por_partida()
    {
        var texto = Imprimir(Frio with { Consertar = [Frio.Consertar[0] with { Frase = "A frase.", Efeito = "Custa 2 rounds." }], Manter = [] });

        Assert.Contains("A frase. Custa 2 rounds.", texto);
    }

    [Fact]
    public void Nada_sai_a_cada_cem_rounds()
    {
        Relatorio[] todos = [Frio, Relatorios.ComCertezaMedia, Relatorios.De(semente: 1, partidas: 200, new Perfil { IsoladoAMais = 0.25 })];

        Assert.All(todos, r => Assert.DoesNotMatch("cada (100|cem)|100 jogados", Imprimir(r) + RelatorioEmJson.Escrever(r)));
    }

    [Fact]
    public void Marca_o_melhor_e_o_pior_mapa()
    {
        var texto = Imprimir(Frio with
        {
            Mapas = new Mapas([new("Bind", 9, 1, 0), new("Haven", 5, 5, 0), new("Lotus", 1, 8, 1)], "Bind", "Lotus"),
        });

        Assert.Matches(@"(?m)^Bind +9V +1D +melhor\r?$", texto);
        Assert.Matches(@"(?m)^Haven +5V +5D\r?$", texto);
        Assert.Matches(@"(?m)^Lotus +1V +8D +1E +pior\r?$", texto);
    }

    [Fact]
    public void Diz_a_certeza_e_por_que_nao_e_maior()
    {
        var ponto = Frio.Consertar[0];
        var texto = Imprimir(Frio with
        {
            Consertar =
            [
                ponto,
                ponto with { Certeza = Certeza.Media, PorQueNaoMais = "Falta uma coisa." },
                ponto with { Certeza = Certeza.Baixa, PorQueNaoMais = "Falta outra." },
            ],
        });

        Assert.Matches(@"(?m)^ +Certeza alta\.\r?$", texto);
        Assert.Contains("Certeza média. Falta uma coisa.", texto);
        Assert.Contains("Certeza baixa. Falta outra.", texto);
        Assert.Contains($"3. {ponto.Titulo} (fique de olho)", texto);
        Assert.DoesNotContain($"2. {ponto.Titulo} (fique de olho)", texto);
    }

    [Theory]
    [InlineData(Sinal.Forte, "*")]
    [InlineData(Sinal.Fraco, "*")]
    [InlineData(Sinal.Incerto, "?")]
    [InlineData(Sinal.Igual, "")]
    public void Marca_so_o_que_resistiu(Sinal sinal, string marca)
    {
        var texto = Imprimir(Frio with { Numeros = [Frio.Numeros[0] with { Sinal = sinal }] });
        var linha = texto.Split('\n').Single(l => l.StartsWith("ADR", StringComparison.Ordinal)).TrimEnd();

        Assert.EndsWith(marca.Length == 0 ? "]" : "] " + marca, linha);
    }

    private static string Imprimir(Relatorio relatorio)
    {
        using var saida = new StringWriter();
        new ImpressoraDoRelatorio(saida).Imprimir(relatorio);
        return saida.ToString();
    }
}
