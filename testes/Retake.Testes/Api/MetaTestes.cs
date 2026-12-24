using System.Net;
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
