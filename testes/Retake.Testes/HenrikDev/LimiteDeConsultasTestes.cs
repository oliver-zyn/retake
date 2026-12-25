using Retake.Analise;
using Retake.HenrikDev;

namespace Retake.Testes.HenrikDev;

public sealed class LimiteDeConsultasTestes : IAsyncLifetime
{
    private static readonly Nick Nick = Nick.Ler("Fulano de Tal#BR1")!;

    private readonly Relogio _relogio = new();
    private HenrikDeMentira _api = null!;
    private ClienteHenrikDev _cliente = null!;

    private static CancellationToken Parar => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _api = await HenrikDeMentira.Abrir(relogio: _relogio);
        _cliente = new ClienteHenrikDev(
            new HttpClient { Timeout = Timeout.InfiniteTimeSpan },
            new OpcoesDaHenrikDev { Chave = HenrikDeMentira.Chave, Endereco = _api.Endereco, TempoLimite = TimeSpan.FromDays(1) },
            _relogio);
    }

    public async ValueTask DisposeAsync()
    {
        _cliente.Dispose();
        await _api.DisposeAsync();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(11)]
    public async Task Nunca_passa_do_limite_mesmo_com_pagina_cara(int custo)
    {
        _api.ComLimite = true;
        _api.CustoDaPagina = custo;
        _api.CriarOco("Fulano de Tal#BR1", 400);
        var conta = (await _cliente.AcharConta(Nick, Parar))!;

        // Todas de uma vez: quem segura é o cliente
        await _relogio.Correr(Task.WhenAll(Enumerable.Range(0, 40).Select(i => _cliente.BaixarPagina(conta, i * 10, Parar))));

        Assert.Equal(41, _api.Consultas.Count);
        Assert.DoesNotContain(_api.Consultas, c => c.Codigo == 429);
    }

    [Fact]
    public async Task Sem_os_cabecalhos_vale_a_conta_propria_de_30_por_minuto()
    {
        _api.CriarOco("Fulano de Tal#BR1", 1);

        await _relogio.Correr(Task.WhenAll(Enumerable.Range(0, 70).Select(_ => _cliente.AcharConta(Nick, Parar))));

        Conferir(_api.Consultas, porMinuto: 30);
    }

    /// <summary>O atraso é de verdade e só vem depois da estimativa, como quando outro programa ocupa a máquina no meio.</summary>
    [Theory]
    [InlineData(4, 0)]
    [InlineData(4, 50)]
    [InlineData(11, 0)]
    public async Task A_estimativa_acompanha_o_que_a_busca_leva(int custoDaPagina, int milissegundosDeAtraso)
    {
        var atraso = 0;
        _api.Interferir = async (_, _) =>
        {
            await Task.Delay(atraso, Parar);
            return false;
        };
        _api.ComLimite = true;
        _api.CustoDaPagina = custoDaPagina;
        _api.CriarOco("Fulano de Tal#BR1", 400);
        var conta = (await _cliente.AcharConta(Nick, Parar))!;
        for (var i = 0; i < 8; i++)
            await _relogio.CorrerSoAsEsperas(_cliente.BaixarPagina(conta, i * 10, Parar), TimeSpan.FromMinutes(2));

        var estimado = _cliente.Estimar(20);
        atraso = milissegundosDeAtraso;
        var comeco = _relogio.GetUtcNow();
        for (var i = 8; i < 28; i++)
            await _relogio.CorrerSoAsEsperas(_cliente.BaixarPagina(conta, i * 10, Parar), TimeSpan.FromMinutes(2));

        var levou = _relogio.GetUtcNow() - comeco;
        Assert.InRange(estimado / levou, 0.6, 1.6);
    }

    /// <summary>
    /// Na HenrikDev de verdade, 200 partidas de quem ela ainda não tinha levaram de 3 min 11 s a 5 min, e as páginas de quem ela
    /// já tinha saíram quase de graça.
    /// </summary>
    [Fact]
    public async Task A_estimativa_de_uma_busca_inteira_nao_promete_menos_que_os_5_minutos_de_quem_e_novo()
    {
        Assert.InRange(_cliente.Estimar(20), TimeSpan.FromMinutes(4), TimeSpan.FromMinutes(6));

        _api.ComLimite = true;
        _api.CriarOco("Fulano de Tal#BR1", 200);
        var conta = (await _cliente.AcharConta(Nick, Parar))!;
        for (var i = 0; i < 10; i++)
            await _cliente.BaixarPagina(conta, i * 10, Parar);

        Assert.InRange(_cliente.Estimar(20), TimeSpan.FromMinutes(4), TimeSpan.FromMinutes(6));
    }

    /// <summary>Em nenhum minuto, comece onde começar, há consultas demais.</summary>
    internal static void Conferir(IReadOnlyList<HenrikDeMentira.Consulta> consultas, int porMinuto)
    {
        var instantes = consultas.Select(c => c.Em).Order().ToArray();
        for (var i = porMinuto; i < instantes.Length; i++)
        {
            var espaco = instantes[i] - instantes[i - porMinuto];
            Assert.True(espaco >= TimeSpan.FromMinutes(1), $"{porMinuto + 1} consultas em {espaco.TotalSeconds:0.0} s");
        }
    }
}
