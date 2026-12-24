using Retake.Analise;
using Retake.Api.Jogadores;

namespace Retake.Testes.Api;

public class FilaTestes
{
    private const string Fulano = "Fulano de Tal#BR1";
    private const string Beltrano = "Beltrano#0001";

    [Fact]
    public async Task Reinicio_no_meio_continua_de_onde_parou_e_olha_o_comeco_de_novo()
    {
        await using var servidor = await Servidor.Abrir();
        var jogador = servidor.Henrik.CriarOco(Fulano, 100);
        var chegou = new TaskCompletionSource();
        servidor.Henrik.Interferir = async (contexto, consulta) =>
        {
            if (consulta is not { Tipo: "partidas", Inicio: 50 })
                return false;

            chegou.TrySetResult();
            await Task.Delay(Timeout.Infinite, contexto.RequestAborted);
            return true;
        };
        var navegador = servidor.Navegador();
        await navegador.Analisar(Fulano);
        await chegou.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

        await servidor.Desligar();
        servidor.Henrik.Interferir = null;
        jogador.JogarOca(servidor.Relogio.GetUtcNow());
        var antes = servidor.Henrik.Consultas.Count;
        await servidor.Ligar();
        await navegador.EsperarPronto(Fulano);

        Assert.Equal([50, 60, 70, 80, 90, 100, 110, 0], servidor.Paginas(antes));
        Assert.Equal(101, servidor.Salvas());
    }

    [Fact]
    public async Task Dois_jogadores_se_revezam_e_o_limite_vale_para_os_dois_juntos()
    {
        await using var servidor = await Servidor.Abrir(new() { ["CONSULTAS_POR_MINUTO"] = "30" });
        servidor.Henrik.ComLimite = true;
        servidor.Henrik.CustoDaPagina = 2;
        var fulano = servidor.Henrik.CriarOco(Fulano, 260);
        var beltrano = servidor.Henrik.CriarOco(Beltrano, 260);

        var (um, dois) = (servidor.Navegador(), servidor.Navegador());
        await Task.WhenAll(um.Analisar(Fulano), dois.Analisar(Beltrano));
        await servidor.Relogio.Correr(Task.WhenAll(um.EsperarPronto(Fulano), dois.EsperarPronto(Beltrano)), segundosPorPasso: 0.5);

        var consultas = servidor.Henrik.Consultas;
        Assert.Equal(42, consultas.Count);
        Assert.DoesNotContain(consultas, c => c.Codigo == 429);
        HenrikDev.LimiteDeConsultasTestes.Conferir(consultas, porMinuto: 30);

        // Nenhum dos dois espera o outro acabar
        var paginas = consultas.Where(c => c.Tipo == "partidas").Select(c => c.Puuid).ToList();
        Assert.InRange(paginas.LastIndexOf(fulano.Puuid) - paginas.LastIndexOf(beltrano.Puuid), -3, 3);
    }

    [Fact]
    public async Task Quem_volta_por_uma_partida_nao_espera_as_200_de_outro()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 20);
        servidor.Henrik.CriarOco(Beltrano, 200);
        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(Fulano);
        servidor.Relogio.Pular(TimeSpan.FromMinutes(6));

        servidor.Henrik.Demora = TimeSpan.FromMilliseconds(30);
        await servidor.Navegador().Analisar(Beltrano);
        await navegador.Atualizar(Fulano);
        await navegador.EsperarPronto(Fulano);

        Assert.InRange(servidor.Henrik.Consultas.Count(c => c.Tipo == "partidas"), 4, 12);
    }

    [Fact]
    public async Task Dois_pedidos_seguidos_do_mesmo_nick_sao_uma_busca_so()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.Demora = TimeSpan.FromMilliseconds(50);
        servidor.Henrik.CriarOco(Fulano, 30);
        var navegadores = Enumerable.Range(0, 6).Select(_ => servidor.Navegador()).ToArray();

        var respostas = await Task.WhenAll(navegadores.Select((n, i) => n.Analisar(i % 2 == 0 ? Fulano : "FULANO  de tal # br1")));

        Assert.All(respostas, r => Assert.Equal("buscando", r.Situacao));
        await Task.WhenAll(navegadores.Select(n => n.EsperarPronto(Fulano)));
        Assert.Single(servidor.Henrik.Consultas, c => c.Tipo == "conta");
        Assert.Equal([0, 10, 20, 30], servidor.Paginas());
        Assert.Single(servidor.Pastas);
    }

    /// <summary>Senão, quem pergunta logo depois da resposta ainda acha a busca na fila e lê "buscando".</summary>
    [Fact]
    public async Task Quem_pediu_um_nick_que_nao_existe_so_e_avisado_quando_a_busca_ja_saiu_da_fila()
    {
        await using var servidor = await Servidor.Abrir();
        var solta = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        servidor.Henrik.Interferir = async (_, _) =>
        {
            await solta.Task;
            return false;
        };
        var pedido = servidor.Navegador().Analisar(Fulano);
        await Espera.Ate(() => servidor.Henrik.Consultas.Count == 1, "a consulta da conta");

        // A fila chama esta conta com a trava dela na mão: enquanto a conta não volta, nenhuma busca sai
        var avisadoAntes = false;
        var fila = servidor.Servico<Fila>();
        fila.ConsultasAteAcabar(new Busca(Nick.Ler(Beltrano)!, null), busca =>
        {
            if (busca.Nick.PorExtenso == Fulano)
            {
                solta.SetResult();
                avisadoAntes = SpinWait.SpinUntil(() => busca.Respondida.Task.IsCompleted, TimeSpan.FromSeconds(1));
            }

            return 1;
        }, servidor.Relogio.GetUtcNow());

        Assert.True(solta.Task.IsCompleted);
        Assert.False(avisadoAntes);
        Assert.Equal("naoEncontrado", (await pedido).Situacao);
        Assert.Equal(0, fila.Quantas);
    }

    [Fact]
    public async Task Relatorio_em_curso_nao_grava_nada_depois_de_o_servidor_parar()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 3);
        await servidor.Navegador().AnalisarAteOFim(Fulano);
        var analista = servidor.Servico<Analista>();
        var jogador = servidor.Servico<Registro>().Todos.Single();

        string[]? noDisco = null;
        Task desligar;
        lock (jogador.Trava)
        {
            analista.Pedir(jogador);
            Thread.Sleep(100);
            desligar = Task.Run(servidor.Desligar, TestContext.Current.CancellationToken);
            if (SpinWait.SpinUntil(() => desligar.IsCompleted, TimeSpan.FromSeconds(1)))
                noDisco = Gravados();
        }

        await desligar;
        noDisco ??= Gravados();
        await Task.Delay(300, TestContext.Current.CancellationToken);
        Assert.Equal(noDisco, Gravados());

        string[] Gravados() =>
            [.. servidor.Arquivos.Order(StringComparer.Ordinal).Select(a => $"{a} {File.GetLastWriteTimeUtc(Path.Combine(servidor.Dados, a)):O}")];
    }
}
