using System.Diagnostics.Tracing;
using Microsoft.AspNetCore.Http;
using Retake.Analise;
using Retake.HenrikDev;

namespace Retake.Testes.HenrikDev;

public sealed class ClienteHenrikDevTestes : IAsyncLifetime
{
    private static readonly Nick Nick = Nick.Ler("Fulano de Tal#BR1")!;

    private readonly Relogio _relogio = new();
    private HenrikDeMentira _api = null!;
    private ClienteHenrikDev _cliente = null!;

    private static CancellationToken Parar => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _api = await HenrikDeMentira.Abrir(relogio: _relogio);
        _cliente = Abrir(TimeSpan.FromDays(1));
    }

    public async ValueTask DisposeAsync()
    {
        _cliente.Dispose();
        await _api.DisposeAsync();
    }

    [Fact]
    public async Task Acha_a_conta_com_o_nick_escrito_como_no_jogo()
    {
        var jogador = _api.CriarOco("Fulano de Tal#BR1", 3);

        var conta = await _cliente.AcharConta(Nick.Ler("  fulano DE tal # br1 ")!, Parar);

        Assert.Equal(new Conta(new JogadorId(jogador.Puuid), Nick, "na", "pc"), conta);
    }

    [Theory]
    [InlineData("a/../../b#x/y")]
    [InlineData("çãé ñ#日本語")]
    [InlineData("🎯🎯🎯#🎯🎯")]
    [InlineData("50%2F+&?#%20%")]
    public async Task O_nick_chega_inteiro_do_outro_lado(string nick)
    {
        var jogador = _api.CriarOco(nick, 1);

        var conta = await _cliente.AcharConta(Nick.Ler(nick)!, Parar);

        Assert.Equal(jogador.Puuid, conta?.Id.Valor);
    }

    [Fact]
    public async Task Conta_que_nao_existe_vem_nula_e_nao_e_pedida_de_novo()
    {
        Assert.Null(await _cliente.AcharConta(Nick, Parar));
        Assert.Single(_api.Consultas);
    }

    [Fact]
    public async Task Baixa_pagina_por_pagina_e_o_que_baixa_da_para_ler()
    {
        var jogador = _api.Criar("Fulano de Tal#BR1", 12);
        var conta = (await _cliente.AcharConta(Nick, Parar))!;

        var primeira = await _cliente.BaixarPagina(conta, 0, Parar);
        var segunda = await _cliente.BaixarPagina(conta, 10, Parar);

        Assert.Equal(Enumerable.Range(0, 12).Reverse().Select(jogador.IdDa), primeira.Concat(segunda).Select(p => p.Id));
        Assert.Empty(await _cliente.BaixarPagina(conta, 20, Parar));

        var original = Simulador.Partidas(1, 12)[^1];
        var lida = _cliente.Ler(new MemoryStream(primeira[0].Conteudo));
        Assert.Equal(primeira[0].Inicio, lida.Inicio);
        Assert.Equal((original.Mapa, original.Rounds.Count, original.Vencedor), (lida.Mapa, lida.Rounds.Count, lida.Vencedor));
    }

    [Fact]
    public async Task Conta_sem_ranked_tem_pagina_vazia()
    {
        var conta = new Conta(new JogadorId("quem-nunca-jogou"), Nick, "na", "pc");

        Assert.Empty(await _cliente.BaixarPagina(conta, 0, Parar));
    }

    [Fact]
    public async Task Depois_de_um_429_espera_o_que_a_api_mandou_e_tenta_de_novo()
    {
        _api.CriarOco("Fulano de Tal#BR1", 1);
        Interferir(1, async contexto =>
        {
            contexto.Response.StatusCode = 429;
            contexto.Response.Headers["x-ratelimit-reset"] = "20";
            await contexto.Response.WriteAsync("""{ "errors": [] }""");
        });

        Assert.NotNull(await _relogio.Correr(_cliente.AcharConta(Nick, Parar), segundosPorPasso: 1));

        var consultas = _api.Consultas;
        Assert.Equal(2, consultas.Count);
        Assert.InRange((consultas[1].Em - consultas[0].Em).TotalSeconds, 20, 60);
    }

    [Theory]
    [InlineData(500, "{}")]
    [InlineData(503, "não é json")]
    [InlineData(200, """{ "status": 500, "errors": [{ "message": "quebrou" }] }""")]
    [InlineData(200, """{ "status": 200, "errors": [{ "message": "quebrou" }], "data": null }""")]
    [InlineData(200, "<html>manutenção</html>")]
    [InlineData(200, "[]")]
    public async Task Resposta_ruim_e_fonte_fora_do_ar_e_nao_conta_que_nao_existe(int codigo, string corpo)
    {
        _api.CriarOco("Fulano de Tal#BR1", 1);
        Interferir(1, contexto =>
        {
            contexto.Response.StatusCode = codigo;
            return contexto.Response.WriteAsync(corpo);
        });

        var erro = await Assert.ThrowsAsync<FonteForaDoArException>(() => _cliente.AcharConta(Nick, Parar));

        Assert.DoesNotContain("Fulano", erro.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(await _cliente.AcharConta(Nick, Parar));
    }

    [Theory]
    [InlineData("""{ "status": 200, "errors": [{ "message": "quebrou" }], "data": [] }""")]
    [InlineData("""{ "status": 200, "data": {} }""")]
    public async Task Pagina_ruim_nao_passa_por_fim_do_historico(string corpo)
    {
        Interferir(1, contexto => contexto.Response.WriteAsync(corpo));
        var conta = new Conta(new JogadorId("quem-jogou"), Nick, "na", "pc");

        await Assert.ThrowsAsync<FonteForaDoArException>(() => _cliente.BaixarPagina(conta, 0, Parar));
    }

    [Fact]
    public async Task Um_429_atras_do_outro_acaba_em_fonte_fora_do_ar()
    {
        Interferir(int.MaxValue, contexto =>
        {
            contexto.Response.StatusCode = 429;
            return Task.CompletedTask;
        });

        await Assert.ThrowsAsync<FonteForaDoArException>(() => _relogio.Correr(_cliente.AcharConta(Nick, Parar)));

        Assert.Equal(5, _api.Consultas.Count);
    }

    [Fact]
    public async Task Erro_404_dentro_de_um_200_e_conta_que_nao_existe()
    {
        Interferir(1, contexto => contexto.Response.WriteAsync("""{ "status": 404, "errors": [{ "message": "?" }] }"""));

        Assert.Null(await _cliente.AcharConta(Nick, Parar));
    }

    [Fact]
    public async Task Resposta_que_nao_chega_a_tempo_e_abandonada()
    {
        _api.CriarOco("Fulano de Tal#BR1", 1);
        Interferir(int.MaxValue, contexto => Task.Delay(Timeout.Infinite, contexto.RequestAborted));
        using var cliente = Abrir(TimeSpan.FromSeconds(60));

        var erro = await Assert.ThrowsAsync<FonteForaDoArException>(() => _relogio.Correr(cliente.AcharConta(Nick, Parar)));

        Assert.EndsWith("o tempo esgotou.", erro.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Chave_recusada_e_fonte_fora_do_ar_sem_dizer_a_chave()
    {
        using var cliente = Abrir(TimeSpan.FromDays(1), "outra-chave");

        var erro = await Assert.ThrowsAsync<FonteForaDoArException>(() => cliente.AcharConta(Nick, Parar));

        Assert.Single(_api.Consultas);
        Assert.DoesNotContain("outra-chave", erro.ToString(), StringComparison.Ordinal);
    }

    private ClienteHenrikDev Abrir(TimeSpan tempoLimite, string chave = HenrikDeMentira.Chave) => new(
        new HttpClient { Timeout = Timeout.InfiniteTimeSpan },
        new OpcoesDaHenrikDev { Chave = chave, Endereco = _api.Endereco, TempoLimite = tempoLimite },
        _relogio);

    /// <summary>As primeiras respostas saem trocadas.</summary>
    private void Interferir(int vezes, Func<HttpContext, Task> resposta)
    {
        var feitas = 0;
        _api.Interferir = async (contexto, _) =>
        {
            if (Interlocked.Increment(ref feitas) > vezes)
                return false;

            await resposta(contexto);
            return true;
        };
    }

    [Fact]
    public async Task Pagina_inteira_nao_deixa_blocos_grandes_presos_no_pool()
    {
        var jogador = _api.Criar("Fulano de Tal#BR1", 10);
        var conta = new Conta(new JogadorId(jogador.Puuid), Nick, "na", "pc");
        using var alugueis = new Alugueis();

        var pagina = await _cliente.BaixarPagina(conta, 0, Parar);

        Assert.Equal(10, pagina.Count);
        Assert.InRange(pagina.Sum(p => p.Conteudo.Length), 1_000_000, int.MaxValue);
        Assert.InRange(alugueis.Maior, 1, 200_000);
    }

    /// <summary>O maior bloco que este teste, e não os que rodam ao lado, alugou do <c>ArrayPool</c>.</summary>
    private sealed class Alugueis : EventListener
    {
        private static readonly AsyncLocal<bool> DesteTeste = new();

        public Alugueis() => DesteTeste.Value = true;

        public int Maior { get; private set; }

        protected override void OnEventSourceCreated(EventSource eventSource)
        {
            if (eventSource.Name == "System.Buffers.ArrayPoolEventSource")
                EnableEvents(eventSource, EventLevel.Verbose);
        }

        protected override void OnEventWritten(EventWrittenEventArgs eventData)
        {
            if (DesteTeste.Value && eventData is { EventName: "BufferRented", Payload: [_, int tamanho, ..] })
                Maior = Math.Max(Maior, tamanho);
        }
    }
}
