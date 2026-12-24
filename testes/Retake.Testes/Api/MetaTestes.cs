using System.Net;
using System.Text.Json.Nodes;
using Retake.Testes.Conselhos;

namespace Retake.Testes.Api;

public class MetaTestes
{
    private const string Fulano = "Fulano de Tal#BR1";
    private const string Ponto = "primeira-da-sessao";

    private static readonly Contrato Contrato = Contrato.Ler();

    [Fact]
    public async Task Do_parcial_ao_relatorio_com_meta_e_partida_nova()
    {
        await using var servidor = await Servidor.Abrir(limites: l => l with { Partidas = 160 });
        var jogador = servidor.Henrik.Criar(Fulano, 170, Relatorios.FrioNaPrimeira);
        servidor.Henrik.Demora = TimeSpan.FromMilliseconds(150);
        var navegador = servidor.Navegador();
        await navegador.Analisar(Fulano);

        var buscando = await navegador.Esperar(Fulano, r => r.Consulta?["progresso"]?["parcial"] is not null);
        Conferir(buscando);
        Assert.Equal("numeros", buscando.Ler<string>("consulta.progresso.parcial.fase"));
        Assert.Equal(160, buscando.Ler<int>("consulta.progresso.limite"));
        Assert.InRange(buscando.Ler<double>("consulta.progresso.segundosPorPartida"), 0.001, 1);

        var pronto = await navegador.EsperarPronto(Fulano);
        Conferir(pronto);
        Assert.Equal("completo", pronto.Ler<string>("consulta.relatorio.fase"));
        Assert.Equal(160, pronto.Ler<int>("consulta.relatorio.amostra.partidas"));

        var assumida = await navegador.Assumir(Fulano, Ponto);
        Assert.Equal(HttpStatusCode.OK, assumida.Codigo);
        Assert.Empty(Contrato.Conferir("Evolucao", assumida.Texto));
        Assert.Empty(assumida.Ler<object[]>("depois"));

        // A primeira do dia é a que a meta conta
        servidor.Relogio.Pular(TimeSpan.FromDays(2));
        jogador.Jogar(servidor.Relogio.GetUtcNow());
        servidor.Relogio.Pular(TimeSpan.FromHours(1));
        var depois = await navegador.Esperar(Fulano, r => r.Corpo?["meta"]?["depois"]?.AsArray().Count == 1);
        Conferir(depois);
        Assert.Equal("poucas", depois.Ler<string>("meta.situacao"));

        // Desfazer e assumir de novo continua de onde estava, também depois de reiniciar
        Assert.Equal(HttpStatusCode.NoContent, (await navegador.Desfazer(Fulano)).Codigo);
        Assert.Null((await navegador.Painel(Fulano)).Corpo!["meta"]);
        await servidor.Desligar();
        await servidor.Ligar();
        Assert.Single((await navegador.Assumir(Fulano, Ponto)).Ler<object[]>("depois"));
        Assert.Equal(depois.Corpo!["meta"]!.ToJsonString(), (await navegador.Painel(Fulano)).Corpo!["meta"]!.ToJsonString());

        await SoDesteNavegador(servidor, navegador);
    }

    [Fact]
    public async Task Com_a_janela_cheia_assumir_de_novo_recomeca_com_o_relatorio_de_agora()
    {
        await using var servidor = await Servidor.Abrir();
        var jogador = servidor.Henrik.Criar(Fulano, 160, Relatorios.FrioNaPrimeira);
        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(Fulano);
        var primeira = await navegador.Assumir(Fulano, Ponto);
        for (var dia = 0; dia < 20; dia++)
        {
            servidor.Relogio.Pular(TimeSpan.FromDays(1));
            jogador.Jogar(servidor.Relogio.GetUtcNow());
        }

        servidor.Relogio.Pular(TimeSpan.FromHours(1));
        await navegador.Painel(Fulano);
        var fechada = await navegador.EsperarPronto(Fulano);
        Assert.Equal(20, fechada.Ler<object[]>("meta.depois").Length);
        Assert.NotEqual("poucas", fechada.Ler<string>("meta.situacao"));

        // Fora do relatório, não há com que recomeçar: vale o veredito
        await servidor.Desligar();
        var arquivo = Path.Combine(servidor.Dados, servidor.Arquivos.Single(a => a.EndsWith("relatorio.json", StringComparison.Ordinal)));
        var relatorio = await File.ReadAllTextAsync(arquivo, TestContext.Current.CancellationToken);
        var semProposta = JsonNode.Parse(relatorio)!;
        semProposta["propostas"] = new JsonArray();
        await File.WriteAllTextAsync(arquivo, semProposta.ToJsonString(), TestContext.Current.CancellationToken);
        await servidor.Ligar();
        Assert.Equal(fechada.Corpo!["meta"]!.ToJsonString(), (await navegador.Assumir(Fulano, Ponto)).Corpo!.ToJsonString());

        await File.WriteAllTextAsync(arquivo, relatorio, TestContext.Current.CancellationToken);
        var nova = await navegador.Assumir(Fulano, Ponto);
        Assert.Empty(nova.Ler<object[]>("depois"));
        Assert.Equal("poucas", nova.Ler<string>("situacao"));
        Assert.Equal(AlvoNoRelatorio(fechada), nova.Ler<double>("alvo"));
        Assert.Equal(20, nova.Ler<object[]>("antes").Length);
        Assert.True(Datas(nova)[0] > Datas(primeira)[^1]);

        // A contagem nova anda, e com ela aberta assumir de novo não a zera
        servidor.Relogio.Pular(TimeSpan.FromDays(1));
        jogador.Jogar(servidor.Relogio.GetUtcNow());
        servidor.Relogio.Pular(TimeSpan.FromHours(1));
        await navegador.Esperar(Fulano, r => r.Corpo?["meta"]?["depois"]?.AsArray().Count == 1);
        Assert.Single((await navegador.Assumir(Fulano, Ponto)).Ler<object[]>("depois"));

        static DateTimeOffset[] Datas(Resposta evolucao) =>
            [.. evolucao.Ler<JsonNode[]>("antes").Select(m => (DateTimeOffset)m["data"]!)];

        static double AlvoNoRelatorio(Resposta painel) => (double)painel.Consulta!["relatorio"]!["consertar"]!.AsArray()
            .Single(p => (string)p!["id"]! == Ponto)!["meta"]!["alvo"]!;
    }

    private static async Task SoDesteNavegador(Servidor servidor, Navegador navegador)
    {
        var outro = servidor.Navegador();
        Assert.Null((await outro.Analisar(Fulano)).Corpo!["meta"]);

        var sumiu = await outro.Assumir(Fulano, "ponto-que-nao-ha");
        Assert.Equal((HttpStatusCode.NotFound, "pontoSumiu"), (sumiu.Codigo, sumiu.Erro));

        // O outro apaga os dados do jogador, e a meta de quem não apagou continua
        Assert.Equal(HttpStatusCode.NoContent, (await outro.Apagar(Fulano)).Codigo);
        Assert.Equal("semAutorizacao", (await navegador.Painel(Fulano)).Erro);
        Assert.Single(servidor.Arquivos);
        servidor.Henrik.Demora = TimeSpan.Zero;
        var devolta = await navegador.AnalisarAteOFim(Fulano);
        Assert.Single(devolta.Ler<object[]>("meta.depois"));

        Assert.Equal(HttpStatusCode.NoContent, (await navegador.Apagar(Fulano)).Codigo);
        Assert.Empty(servidor.Arquivos);
        Assert.Empty(servidor.Pastas);
    }

    private static void Conferir(Resposta painel) => Assert.Empty(Contrato.Conferir("Painel", painel.Texto));
}
