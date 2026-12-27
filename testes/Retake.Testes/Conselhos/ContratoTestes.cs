using System.Text.Json.Nodes;
using Retake.Analise.Conselhos;

namespace Retake.Testes.Conselhos;

/// <summary>O JSON gerado contra o arquivo que as telas usam, campo a campo.</summary>
public class ContratoTestes
{
    private static readonly Contrato Contrato = Contrato.Ler();

    private static readonly Relatorio Cheio = Relatorios.De(semente: 1, partidas: 200, Relatorios.FrioNaPrimeira);

    [Fact]
    public void Relatorio_completo_cumpre_o_contrato()
    {
        // Sem um exemplo de cada parte, o teste passaria sem olhar para ela
        var ponto = Cheio.Consertar[0];
        Assert.NotNull(ponto.Grafico);
        Assert.NotNull(ponto.Causa);
        Assert.NotNull(ponto.Treino);
        Assert.NotEmpty(ponto.Apoio);
        Assert.NotEmpty(ponto.Tentativas);
        Assert.NotEmpty(Cheio.Mira.Armas);
        Assert.NotNull(Cheio.Mapas.Melhor);
        Assert.NotNull(Cheio.MelhorArma.Conta);
        Assert.NotNull(Cheio.MelhorArma.Distancia);
        Assert.NotEmpty(ponto.Termos);
        Assert.Equal([100, 50, 20], Cheio.Filtro.Cortes.Select(c => c.Partidas));
        Assert.All(Cheio.Filtro.Cortes, c => Assert.NotNull(c.Numeros[0].Sempre));

        Assert.Empty(Contrato.Conferir("Relatorio", RelatorioEmJson.Escrever(Cheio)));
    }

    [Fact]
    public void Grafico_com_as_duas_taxas_cumpre_o_contrato()
    {
        var comTaxas = Relatorios.De(semente: 1, partidas: 200, new Perfil { QuedaDeLonge = 0.9 });

        Assert.Contains(comTaxas.Consertar, p => p.Grafico?.Barras.All(b => b.Taxas is not null) == true);
        Assert.Empty(Contrato.Conferir("Relatorio", RelatorioEmJson.Escrever(comTaxas)));
    }

    [Fact]
    public void Lugar_com_o_desenho_do_mapa_cumpre_o_contrato()
    {
        var lugares = LugaresDoMapa.Montar(LugaresDoMapaTestes.ComLugarRuim());

        Assert.NotEmpty(Assert.Single(lugares).Desenho.Sites);
        Assert.Empty(Contrato.Conferir("Relatorio", RelatorioEmJson.Escrever(Cheio with { Lugares = lugares })));
    }

    [Fact]
    public void Relatorio_com_todos_os_nulos_e_listas_vazias_cumpre_o_contrato()
    {
        var vazio = Cheio with
        {
            UltimaSessao = Cheio.UltimaSessao with { Partidas = [Cheio.UltimaSessao.Partidas[0] with { Agente = null, Rounds = [] }] },
            Consertar = [Cheio.Consertar[0] with { PorQueNaoMais = null, Grafico = null, Causa = null, Treino = null, Apoio = [] }],
            Manter = [],
            Lugares = [],
            MelhorArma = new MelhorArma("", "", null, [new ArmaNoDuelo("Vandal", 3, null, null)], null, null),
            Mira = Cheio.Mira with { Armas = [] },
            Mapas = new Mapas([], null, null, null),
            Filtro = Cheio.Filtro with
            {
                Cortes =
                [
                    Cheio.Filtro.Cortes[0] with
                    {
                        Numeros = [],
                        NumerosQueFaltam = "",
                        Mira = Cheio.Mira with { Faltam = "" },
                        Mapas = Cheio.Mapas with { Faltam = "" },
                    },
                ],
            },
        };

        Assert.Empty(Contrato.Conferir("Relatorio", RelatorioEmJson.Escrever(vazio)));
    }

    [Fact]
    public void Toda_opcao_de_unidade_certeza_sinal_e_fase_existe_no_contrato()
    {
        foreach (var unidade in Enum.GetValues<UnidadeNaTela>())
            Assert.Empty(Conferir(Cheio with { Numeros = [Cheio.Numeros[0] with { Unidade = unidade }] }));
        foreach (var certeza in Enum.GetValues<Certeza>())
            Assert.Empty(Conferir(Cheio with { Consertar = [Cheio.Consertar[0] with { Certeza = certeza }] }));
        foreach (var sinal in Enum.GetValues<Sinal>())
            Assert.Empty(Conferir(Cheio with { Numeros = [Cheio.Numeros[0] with { Sinal = sinal }] }));
        foreach (var resultado in Enum.GetValues<ResultadoDaPartida>())
        {
            var partida = Cheio.UltimaSessao.Partidas[0] with { Resultado = resultado };
            Assert.Empty(Conferir(Cheio with { UltimaSessao = Cheio.UltimaSessao with { Partidas = [partida] } }));
        }

        foreach (var fase in Enum.GetValues<Fase>())
            Assert.Empty(Conferir(Cheio with { Fase = fase }));

        static IReadOnlyList<string> Conferir(Relatorio r) => Contrato.Conferir("Relatorio", RelatorioEmJson.Escrever(r));
    }

    public static TheoryData<string, string> Quebras => new()
    {
        { "falta", "falta Relatorio.resumo" },
        { "sobra", "sobra Relatorio.nota" },
        { "tipo", "Relatorio.amostra.partidas devia ser número" },
        { "nulo", "Relatorio.resumo devia ser texto" },
        { "opcao", "Relatorio.fase não é nenhuma das opções" },
        { "margem", "Relatorio.numeros[0].margemDaDiferenca devia ter 2 valores" },
        { "dentro", "falta Relatorio.consertar[0].treino.titulo" },
        { "versao", "Relatorio.versao devia ser 8" },
    };

    [Theory]
    [MemberData(nameof(Quebras))]
    public void A_conferencia_acusa_cada_tipo_de_quebra(string quebra, string esperado)
    {
        var json = JsonNode.Parse(RelatorioEmJson.Escrever(Cheio))!.AsObject();
        Action quebrar = quebra switch
        {
            "falta" => () => json.Remove("resumo"),
            "sobra" => () => json["nota"] = 1,
            "tipo" => () => json["amostra"]!["partidas"] = "200",
            "nulo" => () => json["resumo"] = null,
            "opcao" => () => json["fase"] = "Completo",
            "margem" => () => json["numeros"]![0]!["margemDaDiferenca"]!.AsArray().Add(1),
            "dentro" => () => json["consertar"]![0]!["treino"]!.AsObject().Remove("titulo"),
            _ => () => json["versao"] = 1,
        };
        quebrar();

        Assert.Contains(Contrato.Conferir("Relatorio", json.ToJsonString()), e => e.StartsWith(esperado, StringComparison.Ordinal));
    }

    [Fact]
    public void Datas_saem_em_ISO_com_o_fuso_de_quem_joga()
    {
        var brasil = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        var historico = Simulador.Historico(semente: 1, partidas: 20);

        var json = JsonNode.Parse(RelatorioEmJson.Escrever(Conselheiro.Relatar(historico, brasil)))!;

        var de = json["amostra"]!["de"]!.GetValue<string>();
        Assert.Matches(@"^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d-03:00$", de);
        Assert.Equal(historico.Partidas[0].Inicio, DateTimeOffset.Parse(de, null));
    }

    [Fact]
    public void Acento_sai_como_acento()
    {
        Assert.Contains("sessão", RelatorioEmJson.Escrever(Cheio));
    }
}
