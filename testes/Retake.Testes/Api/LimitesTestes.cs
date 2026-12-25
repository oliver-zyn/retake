using System.Net;
using Retake.Api;

namespace Retake.Testes.Api;

public class LimitesTestes
{
    private const string Fulano = "Fulano de Tal#BR1";

    [Fact]
    public async Task Cinco_nicks_novos_por_hora_de_cada_ip()
    {
        await using var servidor = await Servidor.Abrir(new() { ["TRUST_PROXY"] = "1" });
        servidor.Henrik.CriarOco(Fulano, 3);
        await servidor.Navegador("203.0.113.9").AnalisarAteOFim(Fulano);
        var navegador = servidor.Navegador("203.0.113.7");
        for (var i = 0; i < 5; i++)
            Assert.Equal("naoEncontrado", (await navegador.Analisar($"Ninguem {i}#0000")).Situacao);

        servidor.Relogio.Pular(TimeSpan.FromMinutes(20));
        var recusa = await servidor.Navegador("203.0.113.7").Analisar("Mais um#0000");

        Assert.Equal((HttpStatusCode.TooManyRequests, "muitosNicks"), (recusa.Codigo, recusa.Erro));
        Assert.Contains("daqui a 40 minutos", recusa.Ler<string>("mensagem"), StringComparison.Ordinal);
        Assert.InRange(recusa.SegundosParaTentar, 2300, 2400);

        // Nick que já está guardado não gasta consulta, e outro IP não paga por este
        Assert.Equal(HttpStatusCode.OK, (await navegador.Analisar(Fulano)).Codigo);
        Assert.Equal("naoEncontrado", (await servidor.Navegador("203.0.113.8").Analisar("Mais um#0000")).Situacao);

        servidor.Relogio.Pular(TimeSpan.FromMinutes(41));
        Assert.Equal("naoEncontrado", (await navegador.Analisar("Outro mais#0000")).Situacao);
    }

    [Fact]
    public async Task Sem_proxy_o_endereco_que_o_visitante_diz_ter_nao_vale()
    {
        await using var servidor = await Servidor.Abrir(new() { ["NICKS_POR_HORA"] = "1" });

        Assert.Equal("naoEncontrado", (await servidor.Navegador("203.0.113.1").Analisar("Ninguem 1#0000")).Situacao);
        Assert.Equal("muitosNicks", (await servidor.Navegador("203.0.113.2").Analisar("Ninguem 2#0000")).Erro);
    }

    [Fact]
    public async Task Atras_do_proxy_vale_o_endereco_que_ele_escreveu_por_ultimo()
    {
        await using var servidor = await Servidor.Abrir(new() { ["NICKS_POR_HORA"] = "1", ["TRUST_PROXY"] = "1" });

        Assert.Equal("naoEncontrado", (await servidor.Navegador("198.51.100.1, 203.0.113.1").Analisar("Ninguem 1#0000")).Situacao);
        Assert.Equal("muitosNicks", (await servidor.Navegador("198.51.100.2, 203.0.113.1").Analisar("Ninguem 2#0000")).Erro);
    }

    [Fact]
    public async Task Uma_casa_com_ipv6_conta_como_um_endereco_so()
    {
        await using var servidor = await Servidor.Abrir(new() { ["NICKS_POR_HORA"] = "1", ["TRUST_PROXY"] = "1" });

        Assert.Equal("naoEncontrado", (await servidor.Navegador("2001:db8:1:2:aaaa::1").Analisar("Ninguem 1#0000")).Situacao);
        Assert.Equal("muitosNicks", (await servidor.Navegador("2001:db8:1:2:bbbb::9").Analisar("Ninguem 2#0000")).Erro);
        Assert.Equal("naoEncontrado", (await servidor.Navegador("2001:db8:1:3::1").Analisar("Ninguem 3#0000")).Situacao);
    }

    [Fact]
    public async Task Navegadores_novos_demais_no_mesmo_ip_sao_recusados()
    {
        await using var servidor = await Servidor.Abrir(new() { ["AUTORIZACOES_POR_HORA"] = "2" });
        servidor.Henrik.CriarOco(Fulano, 3);
        await servidor.Navegador().AnalisarAteOFim(Fulano);
        await servidor.Navegador().Analisar(Fulano);
        await servidor.Navegador().Analisar(Fulano);

        var recusa = await servidor.Navegador().Analisar(Fulano);

        Assert.Equal((HttpStatusCode.TooManyRequests, "muitosPedidos"), (recusa.Codigo, recusa.Erro));
    }

    [Fact]
    public async Task Navegadores_novos_contam_tambem_enquanto_o_nick_espera_a_fonte()
    {
        const string ip = "203.0.113.9";
        await using var servidor = await Servidor.Abrir(new() { ["AUTORIZACOES_POR_HORA"] = "2", ["TRUST_PROXY"] = "1" });
        servidor.Henrik.CriarOco(Fulano, 3);
        var solta = new TaskCompletionSource();
        servidor.Henrik.Interferir = async (_, consulta) =>
        {
            if (consulta.Tipo == "conta")
                await solta.Task;

            return false;
        };
        var primeiro = servidor.Navegador(ip);
        var primeira = primeiro.Analisar(Fulano);
        await Espera.Ate(() => servidor.Henrik.Consultas.Count == 1, "a consulta da conta");
        servidor.Relogio.Pular(TimeSpan.FromSeconds(9));
        Assert.Equal("buscando", (await primeira).Situacao);

        // Seis de uma vez, e só dois cabem no limite
        var pedidos = Enumerable.Range(0, 6).Select(_ => servidor.Navegador(ip).Analisar(Fulano)).ToArray();
        await Espera.Ate(() => pedidos.Count(p => p.IsCompleted) == 4, "as recusas");
        foreach (var recusado in pedidos.Where(p => p.IsCompleted))
        {
            var recusa = await recusado;
            Assert.Equal((HttpStatusCode.TooManyRequests, "muitosPedidos"), (recusa.Codigo, recusa.Erro));
        }

        // Quem já está na busca pode perguntar de novo, e outro endereço não paga por este
        Task<Resposta>[] aceitos =
            [primeiro.Analisar(Fulano), servidor.Navegador("203.0.113.8").Analisar(Fulano), .. pedidos.Where(p => !p.IsCompleted)];
        solta.SetResult();
        Assert.All(await Task.WhenAll(aceitos), r => Assert.Equal(HttpStatusCode.OK, r.Codigo));

        await primeiro.EsperarPronto(Fulano);
        Assert.Equal(4, servidor.Servico<Retake.Api.Jogadores.Registro>().Todos[0].Ficha.Autorizacoes.Count);
    }

    [Fact]
    public async Task Um_pedido_so_conta_uma_vez_mesmo_que_a_conta_seja_achada_no_meio_dele()
    {
        await using var servidor = await Servidor.Abrir(new() { ["AUTORIZACOES_POR_HORA"] = "1" });
        servidor.Henrik.CriarOco(Fulano, 3);
        var solta = new TaskCompletionSource();
        servidor.Henrik.Interferir = async (_, consulta) =>
        {
            if (consulta.Tipo == "conta")
                await solta.Task;

            return false;
        };
        var primeiro = servidor.Navegador().Analisar(Fulano);
        var fila = servidor.Servico<Retake.Api.Jogadores.Fila>();
        await Espera.Ate(() => fila.Quantas == 1, "a busca começar");
        var busca = fila.De(Retake.Analise.Nick.Ler(Fulano)!)!;

        // O limite pergunta a hora depois de ver o nick na fila: a fonte responde bem ali
        servidor.Relogio.AoPerguntarem = () =>
        {
            if (!solta.Task.IsCompleted && Environment.StackTrace.Contains("LimitePorIp.Contar", StringComparison.Ordinal))
            {
                solta.SetResult();
                busca.Respondida.Task.Wait(TimeSpan.FromSeconds(30));
            }
        };
        var segundo = await servidor.Navegador().Analisar(Fulano);
        servidor.Relogio.AoPerguntarem = null;

        Assert.True(solta.Task.IsCompleted);
        Assert.Equal(HttpStatusCode.OK, segundo.Codigo);
        Assert.Equal(HttpStatusCode.OK, (await primeiro).Codigo);
    }

    [Fact]
    public async Task Fila_cheia_recusa_quem_chega_e_abre_quando_alguem_sai()
    {
        await using var servidor = await Servidor.Abrir(new() { ["TAMANHO_DA_FILA"] = "2" });
        for (var i = 0; i < 3; i++)
            servidor.Henrik.CriarOco($"Fulano {i}#BR1", 200);

        var solta = new TaskCompletionSource();
        servidor.Henrik.Interferir = async (_, consulta) =>
        {
            if (consulta.Tipo == "partidas")
                await solta.Task;

            return false;
        };
        var primeiro = servidor.Navegador();
        await primeiro.Analisar("Fulano 0#BR1");
        var segundo = servidor.Navegador();
        var esperando = segundo.Analisar("Fulano 1#BR1");
        await Espera.Ate(() => servidor.Servico<Retake.Api.Jogadores.Fila>().Quantas == 2, "a fila encher");

        var recusa = await servidor.Navegador().Analisar("Fulano 2#BR1");
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "filaCheia"), (recusa.Codigo, recusa.Erro));
        Assert.Contains("daqui a 2 minutos", recusa.Ler<string>("mensagem"), StringComparison.Ordinal);
        Assert.Equal(120, recusa.SegundosParaTentar);

        solta.SetResult();
        await esperando;
        await primeiro.EsperarPronto("Fulano 0#BR1");
        Assert.Equal(HttpStatusCode.OK, (await servidor.Navegador().Analisar("Fulano 2#BR1")).Codigo);
    }

    [Fact]
    public async Task Atualizar_de_novo_antes_da_hora_diz_quanto_falta()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 3);
        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(Fulano);
        servidor.Relogio.Pular(TimeSpan.FromMinutes(2));

        var recusa = await navegador.Atualizar(Fulano);
        Assert.Equal((HttpStatusCode.TooManyRequests, "atualizadoAgora"), (recusa.Codigo, recusa.Erro));
        Assert.Contains("daqui a 3 minutos", recusa.Ler<string>("mensagem"), StringComparison.Ordinal);

        servidor.Relogio.Pular(TimeSpan.FromSeconds(150));
        Assert.Contains("em menos de um minuto", (await navegador.Atualizar(Fulano)).Ler<string>("mensagem"), StringComparison.Ordinal);

        servidor.Relogio.Pular(TimeSpan.FromSeconds(31));
        Assert.Equal(HttpStatusCode.OK, (await navegador.Atualizar(Fulano)).Codigo);
    }

    [Fact]
    public async Task Disco_cheio_recusa_jogador_novo_e_continua_atendendo_quem_ja_esta()
    {
        // Cabe um por vez: quem ainda está na fila já tem o espaço reservado
        await using var servidor = await Servidor.Abrir(limites: l => l with { TetoDeDisco = Limites.Mega, EspacoPorJogador = Limites.Mega - 4_000 });
        servidor.Henrik.CriarOco(Fulano, 60);
        servidor.Henrik.CriarOco("Beltrano#0001", 3);
        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(Fulano);

        var recusa = await servidor.Navegador().Analisar("Beltrano#0001");
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "semEspaco"), (recusa.Codigo, recusa.Erro));
        Assert.Contains("sem espaço", recusa.Ler<string>("mensagem"), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, (await navegador.Analisar(Fulano)).Codigo);

        // Apagar abre espaço
        await navegador.Apagar(Fulano);
        Assert.Equal(HttpStatusCode.OK, (await servidor.Navegador().Analisar("Beltrano#0001")).Codigo);
    }

    [Fact]
    public async Task O_espaco_contado_e_o_que_esta_no_disco_mesmo_depois_de_reiniciar()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 25);
        await servidor.Navegador().AnalisarAteOFim(Fulano);

        Assert.Equal(NoDisco(), servidor.Servico<Retake.Api.Arquivos.Disco>().Usado);
        await servidor.Desligar();
        File.WriteAllText(Path.Combine(servidor.Dados, "jogadores", "resto.json.tmp"), "queda no meio da gravação");
        await servidor.Ligar();
        Assert.Equal(NoDisco(), servidor.Servico<Retake.Api.Arquivos.Disco>().Usado);
        Assert.DoesNotContain(servidor.Arquivos, a => a.EndsWith(".tmp", StringComparison.Ordinal));

        long NoDisco() => servidor.Arquivos.Sum(a => new FileInfo(Path.Combine(servidor.Dados, a)).Length);
    }

    [Fact]
    public async Task Quem_nao_volta_em_30_dias_sai_do_disco()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 3);
        servidor.Henrik.CriarOco("Beltrano#0001", 3);
        var (sumido, fiel) = (servidor.Navegador(), servidor.Navegador());
        await sumido.AnalisarAteOFim(Fulano);
        await fiel.AnalisarAteOFim("Beltrano#0001");

        servidor.Relogio.Pular(TimeSpan.FromDays(20));
        await fiel.EsperarPronto("Beltrano#0001");
        servidor.Relogio.Pular(TimeSpan.FromDays(9));
        await Task.Delay(100, TestContext.Current.CancellationToken);
        Assert.Equal(2, servidor.Pastas.Count());

        servidor.Relogio.Pular(TimeSpan.FromDays(2));
        await Espera.Ate(() => servidor.Pastas.Count() == 1, "a faxina");
        Assert.Equal("semAutorizacao", (await sumido.Painel(Fulano)).Erro);
        Assert.Equal(HttpStatusCode.OK, (await fiel.Painel("Beltrano#0001")).Codigo);
    }

    [Fact]
    public async Task Quem_esta_na_fila_ja_tem_o_espaco_reservado()
    {
        await using var servidor = await Servidor.Abrir(limites: l => l with { TetoDeDisco = 3 * Limites.Mega, EspacoPorJogador = 2 * Limites.Mega });
        servidor.Henrik.CriarOco(Fulano, 3);
        servidor.Henrik.ForaDoAr = true;
        await servidor.Relogio.Correr(servidor.Navegador().Analisar(Fulano), segundosPorPasso: 1);

        Assert.Empty(servidor.Arquivos);
        Assert.Equal("semEspaco", (await servidor.Navegador().Analisar("Beltrano#0001")).Erro);
    }

    [Fact]
    public async Task Pasta_sem_ficha_que_a_versao_antiga_deixou_sai_depois_de_30_dias()
    {
        await using var servidor = await Servidor.Abrir();
        var solta = Path.Combine(servidor.Dados, "jogadores", new string('a', 32), "metas", new string('b', 32) + ".json");
        Directory.CreateDirectory(Path.GetDirectoryName(solta)!);
        await File.WriteAllTextAsync(solta, "{}", TestContext.Current.CancellationToken);

        servidor.Relogio.Pular(TimeSpan.FromDays(29));
        await Task.Delay(100, TestContext.Current.CancellationToken);
        Assert.True(File.Exists(solta));

        servidor.Relogio.Pular(TimeSpan.FromDays(2));
        await Espera.Ate(() => !servidor.Pastas.Any(), "a faxina");
    }

    [Fact]
    public async Task So_a_pasta_dos_jogadores_e_varrida_ao_abrir()
    {
        await using var servidor = await Servidor.Abrir();
        await servidor.Desligar();
        var alheio = Path.Combine(servidor.Dados, "outra-coisa", "planilha.tmp");
        Directory.CreateDirectory(Path.GetDirectoryName(alheio)!);
        await File.WriteAllTextAsync(alheio, "não é do Retake", TestContext.Current.CancellationToken);
        await servidor.Ligar();

        Assert.True(File.Exists(alheio));
        Assert.Equal(0, servidor.Servico<Retake.Api.Arquivos.Disco>().Usado);
    }
}
