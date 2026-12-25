using System.Net;
using System.Text.Json.Nodes;
using Retake.Api;
using Retake.Api.Jogadores;

namespace Retake.Testes.Api;

/// <summary>Um jogador novo com o disco no teto. Todos os outros têm o mesmo tamanho: basta um sair para ele caber.</summary>
public class EspacoTestes
{
    private const string Novo = "Novo#0001";
    private const string Fulano = "Fulano de Tal#BR1";
    private const string Beltrano = "Beltrano#0001";
    private const string Sicrano = "Sicrano#0001";

    private long _teto = long.MaxValue;

    [Fact]
    public async Task Sai_primeiro_quem_so_veio_uma_vez_e_ha_mais_tempo()
    {
        await using var servidor = await Abrir();
        var voltou = await Chegar(servidor, Sicrano);
        servidor.Relogio.Pular(TimeSpan.FromHours(2));
        await voltou.Painel(Sicrano);
        servidor.Relogio.Pular(TimeSpan.FromHours(2));
        await Chegar(servidor, Fulano);
        servidor.Relogio.Pular(TimeSpan.FromHours(2));
        await Chegar(servidor, Beltrano);
        servidor.Relogio.Pular(TimeSpan.FromDays(10));
        await NoTeto(servidor);

        Assert.Equal(HttpStatusCode.OK, (await servidor.Navegador().Analisar(Novo)).Codigo);
        Assert.Equal([Beltrano, Novo, Sicrano], Guardados(servidor));

        await NoTeto(servidor);
        await servidor.Navegador().Analisar("Outro#0001");
        Assert.Equal([Novo, "Outro#0001", Sicrano], Guardados(servidor));

        // Sem mais ninguém de uma visita só, sai quem voltou e sumiu
        await NoTeto(servidor);
        await servidor.Navegador().Analisar("Mais um#0001");
        Assert.Equal(["Mais um#0001", Novo, "Outro#0001"], Guardados(servidor));
    }

    [Theory]
    [InlineData(false, 23)]
    [InlineData(true, 24 * 6)]
    public async Task Quem_esteve_aqui_ha_pouco_nao_sai(bool voltou, int horas)
    {
        await using var servidor = await Abrir();
        var navegador = await Chegar(servidor, Fulano);
        if (voltou)
        {
            servidor.Relogio.Pular(TimeSpan.FromHours(2));
            await navegador.Painel(Fulano);
        }

        servidor.Relogio.Pular(TimeSpan.FromHours(horas));
        await NoTeto(servidor);
        Assert.Equal("semEspaco", (await servidor.Navegador().Analisar(Novo)).Erro);
        Assert.Equal([Fulano], Guardados(servidor));

        servidor.Relogio.Pular(TimeSpan.FromHours(25));
        Assert.Equal(HttpStatusCode.OK, (await servidor.Navegador().Analisar(Novo)).Codigo);
        Assert.Equal([Novo], Guardados(servidor));
    }

    [Fact]
    public async Task Quem_esta_na_fila_nao_sai()
    {
        await using var servidor = await Abrir();
        var navegador = await Chegar(servidor, Fulano);
        await NoTeto(servidor);
        servidor.Relogio.Pular(TimeSpan.FromHours(2));
        servidor.Henrik.Interferir = async (contexto, _) =>
        {
            await Task.Delay(Timeout.Infinite, contexto.RequestAborted);
            return true;
        };
        await navegador.Atualizar(Fulano);
        servidor.Relogio.Pular(TimeSpan.FromDays(8));

        Assert.Equal("semEspaco", (await servidor.Navegador().Analisar(Novo)).Erro);
        Assert.Equal([Fulano], Guardados(servidor));

        servidor.Henrik.Interferir = null;
        await servidor.Relogio.Correr(Sossegar(servidor), segundosPorPasso: 1);
        Assert.Equal(HttpStatusCode.OK, (await servidor.Navegador().Analisar(Novo)).Codigo);
        Assert.Equal([Novo], Guardados(servidor));
    }

    [Fact]
    public async Task Quem_esta_em_analise_nao_sai()
    {
        using var parada = new Parada();
        await using var servidor = await Servidor.Abrir(
            limites: l => l with { TetoDeDisco = Limites.Mega + 100, EspacoPorJogador = Limites.Mega },
            fonte: original => new FonteQueEspera(original, parada, naConta: false));
        servidor.Henrik.Criar(Fulano, 20);
        servidor.Henrik.CriarOco(Novo, 3);
        await servidor.Navegador().Analisar(Fulano);
        await Espera.Ate(() => parada.Chegou && servidor.Servico<Fila>().Quantas == 0, "a análise começar e a busca acabar");
        servidor.Relogio.Pular(TimeSpan.FromHours(25));

        Assert.Equal("semEspaco", (await servidor.Navegador().Analisar(Novo)).Erro);
        Assert.Equal([Fulano], Guardados(servidor));

        parada.Soltar();
        await Espera.Ate(() => !servidor.Servico<Analista>().Ocupado, "a análise acabar");
        Assert.Equal(HttpStatusCode.OK, (await servidor.Navegador().Analisar(Novo)).Codigo);
        Assert.Equal([Novo], Guardados(servidor));
    }

    [Fact]
    public async Task Ficha_da_versao_antiga_vale_como_a_de_quem_voltou()
    {
        await using var servidor = await Abrir();
        await Chegar(servidor, Fulano);
        await servidor.Desligar();
        var arquivo = Path.Combine(servidor.Dados, servidor.Arquivos.Single(a => a.EndsWith("jogador.json", StringComparison.Ordinal)));
        var ficha = JsonNode.Parse(await File.ReadAllTextAsync(arquivo, TestContext.Current.CancellationToken))!.AsObject();
        Assert.True(ficha.Remove("soUmaVisita"));
        await File.WriteAllTextAsync(arquivo, ficha.ToJsonString(), TestContext.Current.CancellationToken);
        await servidor.Ligar();
        await NoTeto(servidor);

        servidor.Relogio.Pular(TimeSpan.FromDays(6));
        Assert.Equal("semEspaco", (await servidor.Navegador().Analisar(Novo)).Erro);

        servidor.Relogio.Pular(TimeSpan.FromDays(2));
        Assert.Equal(HttpStatusCode.OK, (await servidor.Navegador().Analisar(Novo)).Codigo);
    }

    [Fact]
    public async Task Ninguem_sai_se_mesmo_assim_nao_couber()
    {
        await using var servidor = await Abrir();
        await Chegar(servidor, Fulano);
        servidor.Relogio.Pular(TimeSpan.FromDays(2));
        await NoTeto(servidor, passa: 100_000);

        Assert.Equal("semEspaco", (await servidor.Navegador().Analisar(Novo)).Erro);
        Assert.Equal([Fulano], Guardados(servidor));
    }

    [Fact]
    public async Task Pedido_recusado_por_outro_limite_nao_tira_ninguem()
    {
        var valores = new Dictionary<string, string?>();
        await using var servidor = await Abrir(valores);
        await Chegar(servidor, Fulano);
        servidor.Relogio.Pular(TimeSpan.FromDays(2));
        valores["NICKS_POR_HORA"] = "0";
        await NoTeto(servidor);

        Assert.Equal("muitosNicks", (await servidor.Navegador().Analisar(Novo)).Erro);
        Assert.Equal([Fulano], Guardados(servidor));
    }

    [Fact]
    public async Task Quem_volta_enquanto_se_decide_nao_e_apagado()
    {
        await using var servidor = await Abrir();
        await Chegar(servidor, Fulano);
        var registro = servidor.Servico<Registro>();

        Assert.False(registro.Apagar(registro.Todos[0], _ => false));
        Assert.Equal([Fulano], Guardados(servidor));
        Assert.True(registro.Apagar(registro.Todos[0], _ => true));
        Assert.Empty(servidor.Arquivos);
    }

    private async Task<Servidor> Abrir(Dictionary<string, string?>? valores = null)
    {
        var servidor = await Servidor.Abrir(valores, l => l with { TetoDeDisco = _teto, EspacoPorJogador = Limites.Mega });
        foreach (var nick in (string[])[Fulano, Beltrano, Sicrano, Novo, "Outro#0001", "Mais um#0001"])
            servidor.Henrik.CriarOco(nick, 3);

        return servidor;
    }

    private static async Task<Navegador> Chegar(Servidor servidor, string nick)
    {
        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(nick);
        return navegador;
    }

    /// <summary>Reinicia com um teto em que mais um jogador passa por estes bytes.</summary>
    private async Task NoTeto(Servidor servidor, int passa = 1)
    {
        await Sossegar(servidor);
        await servidor.Desligar();
        _teto = servidor.Arquivos.Sum(a => new FileInfo(Path.Combine(servidor.Dados, a)).Length) + Limites.Mega - passa;
        await servidor.Ligar();
    }

    private static async Task<bool> Sossegar(Servidor servidor)
    {
        await Espera.Ate(() => servidor.Servico<Fila>().Quantas == 0 && !servidor.Servico<Analista>().Ocupado, "a busca e a análise acabarem");
        return true;
    }

    private static string[] Guardados(Servidor servidor) =>
        [.. servidor.Servico<Registro>().Todos.Select(j => j.Ficha.Nick).Order(StringComparer.Ordinal)];
}
