using System.Net;
using System.Runtime.Versioning;
using Retake.Api.Jogadores;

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

        await Espera.Ate(() => servidor.Servico<Fila>().Quantas == 0, "a desistência");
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
        Assert.True(servidor.Servico<Analista>().Ocupado);
        await navegador.Apagar(Fulano);

        await Espera.Ate(() => !servidor.Servico<Analista>().Ocupado, "a análise parar");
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

    [Theory]
    [InlineData("jogador.json")]
    [InlineData("relatorio.json")]
    [InlineData(".json.gz")]
    public async Task Se_um_arquivo_esta_preso_a_segunda_tentativa_apaga_o_que_faltou(string preso)
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 25);
        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(Fulano);
        var arquivo = Path.Combine(servidor.Dados, servidor.Arquivos.First(a => a.EndsWith(preso, StringComparison.Ordinal)));

        using (Prender(arquivo))
            Assert.Equal(HttpStatusCode.InternalServerError, (await navegador.Apagar(Fulano)).Codigo);

        // Também se o servidor reiniciar entre uma tentativa e a outra
        await servidor.Desligar();
        await servidor.Ligar();
        Assert.Equal(HttpStatusCode.NoContent, (await navegador.Apagar(Fulano)).Codigo);
        Assert.Empty(servidor.Arquivos);
        await servidor.Desligar();
        await servidor.Ligar();
        Assert.Empty(servidor.Servico<Registro>().Todos);
    }

    [Fact]
    public async Task Apagar_que_falhou_pode_ser_repetido_na_hora()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 25);
        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(Fulano);
        var ficha = Path.Combine(servidor.Dados, servidor.Arquivos.Single(a => a.EndsWith("jogador.json", StringComparison.Ordinal)));

        using (Prender(ficha))
            Assert.Equal(HttpStatusCode.InternalServerError, (await navegador.Apagar(Fulano)).Codigo);

        Assert.Equal(HttpStatusCode.NoContent, (await navegador.Apagar(Fulano)).Codigo);
        Assert.Empty(servidor.Arquivos);
        Assert.Equal("semAutorizacao", (await navegador.Painel(Fulano)).Erro);
    }

    [Fact]
    public async Task Apagar_e_pedir_de_novo_um_nick_que_ainda_esta_na_fila_comeca_outra_busca()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 3);
        servidor.Henrik.ForaDoAr = true;
        var navegador = servidor.Navegador();
        await servidor.Relogio.Correr(navegador.Analisar(Fulano), segundosPorPasso: 1);

        Assert.Equal(HttpStatusCode.NoContent, (await navegador.Apagar(Fulano)).Codigo);
        Assert.Equal(0, servidor.Servico<Fila>().Quantas);

        servidor.Henrik.ForaDoAr = false;
        var pronto = await servidor.Relogio.Correr(Pedir(), segundosPorPasso: 1);
        Assert.Equal((HttpStatusCode.OK, "semRelatorio"), (pronto.Codigo, pronto.Situacao));

        async Task<Resposta> Pedir()
        {
            await navegador.Analisar(Fulano);
            return await navegador.Esperar(Fulano, r => r.Erro is not null || r.Situacao == "semRelatorio");
        }
    }

    [Fact]
    public async Task Um_navegador_desiste_e_a_busca_continua_para_o_outro()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 3);
        servidor.Henrik.ForaDoAr = true;
        var (desiste, fica) = (servidor.Navegador(), servidor.Navegador());
        await servidor.Relogio.Correr(Task.WhenAll(desiste.Analisar(Fulano), fica.Analisar(Fulano)), segundosPorPasso: 1);

        await desiste.Apagar(Fulano);
        servidor.Henrik.ForaDoAr = false;

        Assert.Equal("semRelatorio", (await servidor.Relogio.Correr(fica.EsperarPronto(Fulano), segundosPorPasso: 1)).Situacao);
        Assert.Equal("semAutorizacao", (await desiste.Painel(Fulano)).Erro);
    }

    /// <summary>Faz o sistema recusar que o arquivo seja apagado: cada um tem o seu jeito.</summary>
    private static IDisposable Prender(string arquivo) => OperatingSystem.IsWindows()
        ? new FileStream(arquivo, FileMode.Open, FileAccess.Read, FileShare.Read)
        : new PastaTrancada(Path.GetDirectoryName(arquivo)!);

    [UnsupportedOSPlatform("windows")]
    private sealed class PastaTrancada : IDisposable
    {
        private readonly string _pasta;
        private readonly UnixFileMode _antes;

        public PastaTrancada(string pasta)
        {
            (_pasta, _antes) = (pasta, File.GetUnixFileMode(pasta));
            File.SetUnixFileMode(pasta, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        }

        public void Dispose() => File.SetUnixFileMode(_pasta, _antes);
    }
}
