namespace Retake.Testes.Api;

public class ContasTestes
{
    private const string Fulano = "Fulano de Tal#BR1";

    [Fact]
    public async Task Nick_que_nao_existe_e_dito_na_hora_e_lembrado_por_um_tempo()
    {
        await using var servidor = await Servidor.Abrir();
        var navegador = servidor.Navegador();

        Assert.Equal("naoEncontrado", (await navegador.Analisar(Fulano)).Situacao);
        Assert.Equal("naoEncontrado", (await navegador.Analisar(Fulano)).Situacao);
        Assert.Equal("naoEncontrado", (await navegador.Painel(Fulano)).Situacao);
        Assert.Single(servidor.Henrik.Consultas);
        Assert.Empty(servidor.Arquivos);

        servidor.Relogio.Pular(TimeSpan.FromMinutes(11));
        servidor.Henrik.CriarOco(Fulano, 3);
        Assert.Equal("buscando", (await navegador.Analisar(Fulano)).Situacao);
    }

    [Fact]
    public async Task Nick_trocado_no_jogo_continua_na_mesma_pasta()
    {
        await using var servidor = await Servidor.Abrir();
        var jogador = servidor.Henrik.CriarOco(Fulano, 15);
        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(Fulano);

        jogador.Nick = Retake.Analise.Nick.Ler("Nome Novo#BR1")!;
        await navegador.AnalisarAteOFim("Nome Novo#BR1");

        Assert.Single(servidor.Pastas);
        Assert.Equal(15, servidor.Salvas());
    }

    [Fact]
    public async Task Nick_que_passou_para_outra_conta_leva_a_ela()
    {
        await using var servidor = await Servidor.Abrir();
        var antigo = servidor.Henrik.CriarOco(Fulano, 5);
        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(Fulano);

        antigo.Nick = Retake.Analise.Nick.Ler("Nome Novo#BR1")!;
        servidor.Henrik.CriarOco(Fulano, 7);
        servidor.Relogio.Pular(TimeSpan.FromDays(8));
        await navegador.Painel(Fulano);
        await navegador.Esperar(Fulano, r => r.Erro == "semAutorizacao");
        await navegador.AnalisarAteOFim(Fulano);

        Assert.Equal(2, servidor.Pastas.Count());
        Assert.Equal(12, servidor.Salvas());
    }
}
