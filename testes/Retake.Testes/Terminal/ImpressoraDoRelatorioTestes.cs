using Retake.Analise;
using Retake.Analise.Conselhos;
using Retake.Terminal;
using Retake.Testes.Conselhos;

namespace Retake.Testes.Terminal;

/// <summary>O texto do terminal diz o mesmo que o relatório.</summary>
public class ImpressoraDoRelatorioTestes
{
    private static readonly Relatorio Frio = Relatorios.De(semente: 1, partidas: 200, Relatorios.FrioNaPrimeira);

    [Theory]
    [InlineData(true, "passou      O teste? O resultado.")]
    [InlineData(false, "não fechou  O teste? O resultado.")]
    public void Diz_se_cada_tentativa_resistiu(bool resistiu, string linha)
    {
        var ponto = Frio.Consertar[0] with { Tentativas = [new TentativaDeDerrubar("O teste?", "O resultado.", resistiu)] };

        Assert.Contains(linha, Imprimir(Frio with { Consertar = [ponto], Manter = [] }));
    }

    [Fact]
    public void Custo_tem_uma_linha_so_dele()
    {
        var texto = Imprimir(Frio with { Consertar = [Frio.Consertar[0] with { Frase = "A frase.", Efeito = "Custa 2 rounds." }], Manter = [] });

        Assert.Matches(@"(?m)^ +A frase\.\r?\n +Custa 2 rounds\.\r?$", texto);
    }

    [Fact]
    public void Lugar_para_rever_sai_com_a_frase_o_que_olhar_e_a_certeza()
    {
        var lugar = Assert.Single(LugaresDoMapa.Montar(LugaresDoMapaTestes.ComLugarRuim()));

        var texto = UmaLinhaSo(Imprimir(Frio with { Lugares = [lugar] }));

        Assert.Contains($"{lugar.Titulo} {lugar.Frase} {lugar.Rever} Certeza alta.", texto);
        Assert.DoesNotContain(lugar.Desenho.Chao, texto);
    }

    [Fact]
    public void Sem_lugar_para_rever_a_secao_nao_existe()
    {
        Assert.DoesNotContain("lugar", Imprimir(Frio with { Lugares = [] }), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void O_resumo_so_sai_quando_nao_ha_o_que_consertar()
    {
        Assert.DoesNotContain(Frio.Resumo, UmaLinhaSo(Imprimir(Frio)));
        Assert.Contains(Frio.Resumo, UmaLinhaSo(Imprimir(Frio with { Consertar = [] })));
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(1, "Falta 1 partida para os conselhos: com menos de 100, acaso e defeito se confundem. O resumo.")]
    [InlineData(80, "Faltam 80 partidas para os conselhos: com menos de 100, acaso e defeito se confundem. O resumo.")]
    public void Com_menos_de_cem_partidas_diz_quantas_faltam(int faltam, string? esperado)
    {
        var texto = UmaLinhaSo(Imprimir(Frio with { Consertar = [], FaltamParaConselhos = faltam, Resumo = "O resumo." }));

        if (esperado is null)
            Assert.DoesNotContain("para os conselhos", texto);
        else
            Assert.Contains(esperado, texto);
    }

    [Fact]
    public void Cada_arma_aparece_uma_vez_com_os_duelos_e_o_hs()
    {
        var texto = Imprimir(Frio with
        {
            MelhorArma = Frio.MelhorArma with { Armas = [new("Vandal", 1412, 53.4, 49.6), new("Guardian", 40, null, null), new("Sheriff", 30, null, null)] },
            Mira = Frio.Mira with
            {
                Armas = [Frio.Mira.Armas[0] with { Arma = "Guardian", Valor = 33.3, Media = 30.1, Kills = 38, Veredito = "Ainda não dá para dizer" }],
            },
        });

        Assert.Matches(@"(?m)^Vandal +53% +50% +dos duelos ganhos, em 1\.412\r?\nGuardian +poucos duelos ainda: 40\r?\n", texto);
        Assert.Matches(@"(?m)^ +33,3% +30,1% +de HS%\. Ainda não dá para dizer\. 38 kills\.\r?$", texto);
        Assert.Matches(@"(?m)^Sheriff +poucos duelos ainda: 30\r?$", texto);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(texto, "(?m)^Guardian"));
    }

    [Fact]
    public void Fb_por_partida_sai_com_uma_casa()
    {
        var fb = Frio.Numeros.Single(n => n.Id == "fb") with { Valor = 2.41, Outros = 1.96 };

        Assert.Matches("(?m)^FB por partida +2,4 +2,0 ", Imprimir(Frio with { Numeros = [fb] }));
    }

    [Fact]
    public void Grafico_com_taxas_diz_a_dele_e_a_dos_outros()
    {
        var grafico = new Grafico("Duelos", "A legenda.", UnidadeNaTela.Porcento,
            [new Barra("Longe", -9.5, new Margem(-12, -7), 180, Destaque: true, new Taxas(41.2, 50.7))]);

        var texto = Imprimir(Frio with { Consertar = [Frio.Consertar[0] with { Grafico = grafico }], Manter = [] });

        Assert.Matches(@"(?m)^ +> Longe +41,2% você +50,7% outros +-9,5  \[-12,0; -7,0\]  180 partidas\r?$", texto);
    }

    [Fact]
    public void O_que_sai_por_partida_diz_que_e_por_partida()
    {
        var ponto = Frio.Consertar[0] with { Unidade = UnidadeNaTela.PorPartida, Valor = 3.1, Referencia = 4.2 };

        Assert.Contains("Por partida: 3,1, contra 4,2", UmaLinhaSo(Imprimir(Frio with { Consertar = [ponto], Manter = [] })));
    }

    [Fact]
    public void Nada_sai_a_cada_cem_rounds()
    {
        Relatorio[] todos = [Frio, Relatorios.ComCertezaMedia, Relatorios.De(semente: 1, partidas: 200, new Perfil { IsoladoAMais = 0.25 })];

        Assert.All(todos, r => Assert.DoesNotMatch("cada (100|cem) (rounds|jogad|clutch)|100 jogados", Imprimir(r) + RelatorioEmJson.Escrever(r)));
    }

    [Fact]
    public void Marca_o_melhor_e_o_pior_mapa()
    {
        var texto = Imprimir(Frio with
        {
            Mapas = new Mapas([new("Bind", 9, 1, 0), new("Haven", 5, 5, 0), new("Lotus", 1, 8, 1)], "Bind", "Lotus", null),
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

    [Fact]
    public void Diz_tudo_o_que_as_telas_dizem()
    {
        var texto = UmaLinhaSo(Imprimir(Frio));

        Assert.All(Frio.Consertar.Concat(Frio.Manter), p => Assert.Contains($"{p.Frase} {p.Efeito}", texto));
        Assert.All(Frio.Numeros, n => Assert.Contains($"{n.Veredito}. {n.Significado} {n.Detalhe}", texto));
        Assert.All(Frio.Mira.Armas, a => Assert.Contains(a.Detalhe, texto));
        Assert.All(Frio.Explicacoes, e => Assert.Contains($"{e.Nome}: {e.OQueE} {e.Exemplo}", texto));
        Assert.All(
            (string[])[Frio.MelhorArma.Titulo, Frio.MelhorArma.Frase, Frio.MelhorArma.Conta!, Frio.MelhorArma.Distancia!.Frase, Frio.MelhorArma.Distancia.Conta, Frio.MelhorArma.ComoContamos, Frio.Mira.ComoContamos],
            t => Assert.Contains(t, texto));
    }

    [Fact]
    public void Com_corte_troca_os_numeros_e_deixa_os_conselhos_iguais()
    {
        var corte = Frio.Filtro.Cortes[^1] with { NumerosQueFaltam = "Faltam partidas para dizer: ADR." };
        corte = corte with { Mira = corte.Mira with { Faltam = "Sem HS% de Sheriff." }, Mapas = corte.Mapas with { Faltam = "Faltam mapas." } };

        var (todas, cortado) = (Imprimir(Frio), Imprimir(Frio, corte));

        Assert.Equal(AteOsNumeros(todas, "NÚMEROS"), AteOsNumeros(cortado, "ÚLTIMAS 20 PARTIDAS"));
        var texto = UmaLinhaSo(cortado);
        Assert.Contains($"{Frio.Filtro.Nota} 20 partidas ranked", texto);
        Assert.All(
            (string[])[corte.Resumo, corte.NumerosQueFaltam, corte.Mira.Faltam!, corte.Mapas.Faltam!, corte.MelhorArma.Frase],
            t => Assert.Contains(t, texto));
        Assert.All(corte.Numeros, n => Assert.Contains($"{n.Detalhe} Em todas: ", texto));
        Assert.All(corte.Numeros, n => Assert.Contains($"{n.Sempre!.Veredito}. {n.Sempre.Detalhe}", texto));
        Assert.All(corte.Explicacoes, e => Assert.Contains($"{e.Nome}: {e.OQueE} {e.Exemplo}", texto));
        Assert.All(["Saldo: ", "Certeza: ", "Sessão: "], palavra => Assert.Contains(palavra, texto));
        Assert.DoesNotContain(Frio.Numeros[0].Detalhe, texto);

        static string AteOsNumeros(string texto, string titulo) => texto[..texto.IndexOf(titulo, StringComparison.Ordinal)];
    }

    private static string UmaLinhaSo(string texto) =>
        string.Join(' ', texto.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string Imprimir(Relatorio relatorio, Corte? corte = null)
    {
        using var saida = new StringWriter();
        new ImpressoraDoRelatorio(saida).Imprimir(relatorio, corte);
        return saida.ToString();
    }
}
