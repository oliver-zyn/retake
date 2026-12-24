using System.Net;

namespace Retake.Testes.Api;

public class ApagarTestes
{
    private const string Fulano = "Fulano de Tal#BR1";

    [Fact]
    public async Task Apagar_durante_a_busca_para_a_busca_e_nada_volta_ao_disco()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 200);
        servidor.Henrik.Demora = TimeSpan.FromMilliseconds(40);
        var navegador = servidor.Navegador();
        await navegador.Analisar(Fulano);
        await Espera.Ate(() => servidor.Salvas() >= 30, "algumas partidas");

        var resposta = await navegador.Apagar(Fulano);

        Assert.Equal(HttpStatusCode.NoContent, resposta.Codigo);
        Assert.Empty(servidor.Arquivos);
        Assert.Contains(resposta.Mensagem.Headers.GetValues("Set-Cookie"), c => c.Contains("expires=Thu, 01 Jan 1970", StringComparison.Ordinal));
        var antes = servidor.Henrik.Consultas.Count;
        await Task.Delay(400, TestContext.Current.CancellationToken);
        Assert.Empty(servidor.Arquivos);
        Assert.InRange(servidor.Henrik.Consultas.Count - antes, 0, 1);

        // Buscar de novo começa do zero
        servidor.Henrik.Demora = TimeSpan.Zero;
        await navegador.AnalisarAteOFim(Fulano);
        Assert.Equal(200, servidor.Salvas());
    }

    [Fact]
    public async Task Apagar_antes_de_a_fonte_dizer_quem_e_desiste_da_busca()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 200);
        var navegador = servidor.Navegador();
        await navegador.Analisar("Ninguem#0000");
        servidor.Henrik.Interferir = async (contexto, _) =>
        {
            await Task.Delay(Timeout.Infinite, contexto.RequestAborted);
            return true;
        };
        var pedido = navegador.Analisar(Fulano);
        await Espera.Ate(() => servidor.Henrik.Consultas.Count == 2, "a consulta da conta");
        servidor.Relogio.Pular(TimeSpan.FromSeconds(9));
        Assert.Equal("buscando", (await pedido).Situacao);

        await navegador.Apagar(Fulano);
        servidor.Henrik.Interferir = null;

        await Espera.Ate(() => servidor.Servico<Retake.Api.Jogadores.Fila>().Quantas == 0, "a desistência");
        Assert.Empty(servidor.Arquivos);
        Assert.Equal("semAutorizacao", (await navegador.Painel(Fulano)).Erro);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(700)]
    public async Task Apagar_durante_a_analise_nao_deixa_relatorio_para_tras(int milissegundosDepois)
    {
        await using var servidor = await Servidor.Abrir(limites: l => l with { Partidas = 100 });
        servidor.Henrik.Criar(Fulano, 100);
        var navegador = servidor.Navegador();
        await navegador.Analisar(Fulano);
        await Espera.Ate(() => servidor.Log.Any(l => l.Contains("Busca terminou", StringComparison.Ordinal)), "o fim da busca");

        // Primeiro com a análise lendo as partidas, depois com ela já fazendo a conta
        await Task.Delay(milissegundosDepois, TestContext.Current.CancellationToken);
        Assert.True(servidor.Servico<Retake.Api.Jogadores.Analista>().Ocupado);
        await navegador.Apagar(Fulano);

        await Espera.Ate(() => !servidor.Servico<Retake.Api.Jogadores.Analista>().Ocupado, "a análise parar");
        Assert.Empty(servidor.Arquivos);
        Assert.DoesNotContain(servidor.Log, l => l.StartsWith("Error", StringComparison.Ordinal));
    }

    [Fact]
    public async Task So_apaga_quem_autorizou()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 3);
        await servidor.Navegador().AnalisarAteOFim(Fulano);

        var recusa = await servidor.Navegador().Apagar(Fulano);

        Assert.Equal((HttpStatusCode.Forbidden, "semAutorizacao"), (recusa.Codigo, recusa.Erro));
        Assert.Equal(3, servidor.Salvas());
    }
}
