using System.Threading.Channels;
using Retake.Analise;
using Retake.Analise.Conselhos;
using Retake.Api.Arquivos;

namespace Retake.Api.Jogadores;

/// <summary>
/// Refaz os relatórios, um por vez, numa linha própria: a conta leva segundos de processador, e nem a busca nem as
/// respostas esperam por ela.
/// </summary>
internal sealed partial class Analista(
    IFonteDePartidas fonte, Configuracao configuracao, TimeProvider relogio, ILogger<Analista> log) : BackgroundService
{
    /// <summary>Muda quando o código da análise muda: relatório de outra versão é refeito na próxima visita.</summary>
    public static readonly string Motor = typeof(Conselheiro).Assembly.ManifestModule.ModuleVersionId.ToString("N");

    /// <summary>Cada partida aberta pesa 400 KB de texto. Ler todas de uma vez não caberia no contêiner.</summary>
    private static readonly int LeiturasAoMesmoTempo = Math.Clamp(Environment.ProcessorCount, 1, 4);

    private readonly Channel<Acompanhado> _pedidos = Channel.CreateUnbounded<Acompanhado>();
    private readonly Lock _trava = new();
    private readonly HashSet<Acompanhado> _esperando = [];
    private Acompanhado? _agora;

    public bool Ocupado
    {
        get
        {
            lock (_trava)
                return _agora is not null || _esperando.Count > 0;
        }
    }

    /// <summary>Pedir de novo quem já está esperando não muda nada: a conta usa o que houver no disco quando chegar a vez.</summary>
    public void Pedir(Acompanhado jogador)
    {
        lock (_trava)
        {
            if (_esperando.Add(jogador))
                _pedidos.Writer.TryWrite(jogador);
        }
    }

    public bool Tem(Acompanhado jogador)
    {
        lock (_trava)
            return _agora == jogador || _esperando.Contains(jogador);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var jogador in _pedidos.Reader.ReadAllAsync(stoppingToken))
        {
            lock (_trava)
            {
                _esperando.Remove(jogador);
                _agora = jogador;
            }

            try
            {
                // Ao encerrar, não espera a conta acabar: o relatório antigo continua inteiro no disco
                await Task.Factory
                    .StartNew(() => Analisar(jogador, stoppingToken), stoppingToken, TaskCreationOptions.LongRunning, TaskScheduler.Default)
                    .WaitAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // A conta largada no meio não grava mais, mas a que já estava gravando termina antes de o processo sair
                lock (jogador.Trava)
                    return;
            }
            catch (Exception erro) when (erro is not OperationCanceledException)
            {
                jogador.AnaliseFalhouEm = relogio.GetUtcNow();
                RelatorioFalhou(erro);
            }
            finally
            {
                lock (_trava)
                    _agora = null;
            }
        }
    }

    private void Analisar(Acompanhado jogador, CancellationToken encerrar)
    {
        var comeco = relogio.GetTimestamp();
        string[] nomes;
        lock (jogador.Trava)
            nomes = [.. jogador.Salvas];

        // Lidas do disco uma a uma com a trava, e traduzidas fora dela
        var lidas = nomes.AsParallel().WithDegreeOfParallelism(LeiturasAoMesmoTempo)
            .Select(nome => (Nome: nome, Partida: Ler(jogador, nome, encerrar)))
            .Where(l => l.Partida is not null)
            .OrderByDescending(l => l.Partida!.Inicio)
            .ThenBy(l => l.Nome, StringComparer.Ordinal)
            .ToArray();

        if (jogador.Fim.IsCancellationRequested || encerrar.IsCancellationRequested)
            return;

        var usadas = lidas.Take(configuracao.Limites.Partidas).Select(l => l.Partida!);
        var historico = Historico.Criar(usadas, new JogadorId(jogador.Ficha.Puuid));
        var ranked = historico.Partidas.Count;
        var relatorio = ranked < Conselheiro.MinimoParaRelatorio ? null : Conselheiro.Relatar(historico, configuracao.Fuso);
        var acompanhamento = new Acompanhamento(historico);
        var propostas = relatorio is null ? [] : acompanhamento.Propor(relatorio);

        lock (jogador.Trava)
        {
            if (jogador.Apagado || encerrar.IsCancellationRequested)
                return;

            foreach (var velha in lidas.Skip(configuracao.Limites.Partidas))
            {
                jogador.Pasta.ApagarPartida(velha.Nome);
                jogador.Salvas.Remove(velha.Nome);
            }

            foreach (var navegador in jogador.Pasta.NavegadoresComMeta())
            {
                var metas = jogador.Pasta.LerMetas(navegador);
                jogador.Pasta.Gravar(navegador, metas with { Todas = [.. metas.Todas.Select(acompanhamento.Atualizar)] });
            }

            jogador.Pasta.Gravar(new Analisado
            {
                Em = relogio.GetUtcNow(),
                Salvas = nomes.Length - Math.Max(0, lidas.Length - configuracao.Limites.Partidas),
                Motor = Motor,
                ComTudo = jogador.Ficha.Busca.TerminouEm is not null,
                Ranked = ranked,
                Relatorio = relatorio,
                Propostas = propostas,
            });
        }

        RelatorioPronto(ranked, nomes.Length - lidas.Length, relogio.GetElapsedTime(comeco).TotalSeconds);
    }

    /// <returns>Nula para a partida que não dá para ler: ela fica de fora, sem derrubar as outras.</returns>
    private Partida? Ler(Acompanhado jogador, string nome, CancellationToken encerrar)
    {
        try
        {
            Stream conteudo;
            lock (jogador.Trava)
            {
                if (jogador.Apagado || encerrar.IsCancellationRequested)
                    return null;

                conteudo = jogador.Pasta.Abrir(nome);
            }

            using (conteudo)
                return fonte.Ler(conteudo);
        }
        catch (Exception erro) when (erro is FormatException or IOException or InvalidDataException)
        {
            return null;
        }
    }

    [LoggerMessage(LogLevel.Information, "Relatório pronto com {Ranked} ranked em {Segundos:0.0} s; {Recusadas} partidas ficaram de fora")]
    private partial void RelatorioPronto(int ranked, int recusadas, double segundos);

    [LoggerMessage(LogLevel.Error, "O relatório falhou")]
    private partial void RelatorioFalhou(Exception erro);
}
