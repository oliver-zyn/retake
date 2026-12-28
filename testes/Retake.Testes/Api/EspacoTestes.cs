using System.Net;
using System.Text.Json.Nodes;
using Retake.Analise;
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

    /// <summary>
    /// Mais do que uma ficha encolhe quando as datas dela mudam, até oito bytes em cada uma, e menos do que qualquer jogador
    /// ocupa.
    /// </summary>
    private const int Folga = 200;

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

    [Theory]
    [InlineData("o formulário")]
    [InlineData("outro nick da mesma conta")]
    public async Task Digitar_o_nick_outra_vez_mais_tarde_tambem_e_voltar(string por)
    {
        await using var servidor = await Abrir();
        await Chegar(servidor, Fulano);
        servidor.Relogio.Pular(TimeSpan.FromHours(2));
        if (por != "o formulário")
            servidor.Henrik.Achar(Nick.Ler(Fulano)!)!.Nick = Nick.Ler("Mudou de Nome#BR1")!;

        var agora = por == "o formulário" ? Fulano : "Mudou de Nome#BR1";
        await Chegar(servidor, agora);
        servidor.Relogio.Pular(TimeSpan.FromDays(6));
        await NoTeto(servidor);
        Assert.Equal("semEspaco", (await servidor.Navegador().Analisar(Novo)).Erro);
        Assert.Equal([agora], Guardados(servidor));

        servidor.Relogio.Pular(TimeSpan.FromDays(2));
        Assert.Equal(HttpStatusCode.OK, (await servidor.Navegador().Analisar(Novo)).Codigo);
        Assert.Equal([Novo], Guardados(servidor));
    }

    [Fact]
    public async Task Digitar_o_nick_de_novo_em_minutos_ainda_e_a_mesma_visita()
    {
        await using var servidor = await Abrir();
        await Chegar(servidor, Fulano);
        servidor.Relogio.Pular(TimeSpan.FromMinutes(10));
        await Chegar(servidor, Fulano);
        await NoTeto(servidor);
        servidor.Relogio.Pular(TimeSpan.FromHours(25));

        Assert.Equal(HttpStatusCode.OK, (await servidor.Navegador().Analisar(Novo)).Codigo);
        Assert.Equal([Novo], Guardados(servidor));
    }

    [Fact]
    public async Task Se_um_arquivo_nao_sai_vai_o_seguinte()
    {
        await using var servidor = await Abrir();
        await Chegar(servidor, Fulano);
        var arquivo = Path.Combine(servidor.Dados, servidor.Arquivos.First(a => a.EndsWith(".json.gz", StringComparison.Ordinal)));
        servidor.Relogio.Pular(TimeSpan.FromHours(2));
        await Chegar(servidor, Beltrano);
        servidor.Relogio.Pular(TimeSpan.FromDays(2));
        await NoTeto(servidor);

        using (ApagarTestes.Prender(arquivo))
            Assert.Equal(HttpStatusCode.OK, (await servidor.Navegador().Analisar(Novo)).Codigo);

        Assert.Equal([Fulano, Novo], Guardados(servidor));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Quem_esta_na_fila_nao_sai(bool fichaEncolhe)
    {
        await using var servidor = await Abrir();
        var navegador = await Chegar(servidor, Fulano);
        await NoTeto(servidor);
        servidor.Relogio.SemFracao = fichaEncolhe;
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Quem_volta_enquanto_se_decide_nao_e_apagado(bool fichaEncolhe)
    {
        await using var servidor = await Abrir();
        await Chegar(servidor, Fulano);
        await NoTeto(servidor);
        servidor.Relogio.SemFracao = fichaEncolhe;
        servidor.Relogio.Pular(TimeSpan.FromDays(2));
        var espaco = servidor.Servico<Espaco>();
        var jogador = servidor.Servico<Registro>().Todos[0];
        var (agora, linha, perguntas) = (servidor.Relogio.GetUtcNow(), Environment.CurrentManagedThreadId, 0);

        // A hora é vista uma vez para listar quem pode sair e outra na hora de apagar: a visita cai entre as duas
        servidor.Relogio.AoPerguntarem = () =>
        {
            if (Environment.CurrentManagedThreadId == linha && ++perguntas == 2)
                jogador.Mudar(f => f.Visitada(agora));
        };
        var coube = espaco.Abrir();
        servidor.Relogio.AoPerguntarem = null;

        Assert.Equal([Fulano], Guardados(servidor));
        Assert.Equal(3, servidor.Salvas());
        Assert.False(coube);
    }

    [Fact]
    public async Task Quem_entra_na_fila_enquanto_se_decide_nao_e_apagado()
    {
        await using var servidor = await Abrir();
        await Chegar(servidor, Fulano);
        await NoTeto(servidor);
        servidor.Henrik.ForaDoAr = true;
        servidor.Relogio.Pular(TimeSpan.FromDays(2));
        var (espaco, fila) = (servidor.Servico<Espaco>(), servidor.Servico<Fila>());
        var jogador = servidor.Servico<Registro>().Todos[0];
        var (linha, perguntas) = (Environment.CurrentManagedThreadId, 0);

        // Sem a visita, para só a fila o segurar. Entra depois da lista de quem pode sair e antes de apagar
        servidor.Relogio.AoPerguntarem = () =>
        {
            if (Environment.CurrentManagedThreadId == linha && ++perguntas == 2)
                Assert.True(fila.Entrar(new Busca(jogador.Ficha.Conta.Nick, jogador)));
        };
        Assert.False(espaco.Abrir());
        servidor.Relogio.AoPerguntarem = null;

        Assert.NotNull(fila.De(jogador));
        Assert.Equal([Fulano], Guardados(servidor));
        Assert.Equal(3, servidor.Salvas());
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
    private async Task NoTeto(Servidor servidor, int passa = Folga)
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
