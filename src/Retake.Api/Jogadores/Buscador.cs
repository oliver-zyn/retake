using Retake.Analise;
using Retake.Analise.Conselhos;
using Retake.Api.Arquivos;

namespace Retake.Api.Jogadores;

/// <summary>Faz as consultas da fila, uma de cada vez: é o único que fala com a fonte.</summary>
internal sealed partial class Buscador(
    Fila fila,
    Registro registro,
    Analista analista,
    IFonteDePartidas fonte,
    Configuracao configuracao,
    TimeProvider relogio,
    ILogger<Buscador> log) : BackgroundService
{
    /// <summary>De quantas em quantas partidas o relatório parcial é refeito.</summary>
    private const int EntreParciais = 20;

    /// <summary>Uma falha solta não quer dizer nada. Só com estas seguidas a tela fala em fonte fora do ar.</summary>
    private const int FalhasParaAvisar = 3;

    /// <summary>
    /// Umas meia hora de tentativas. Depois disso, só a próxima visita faz tentar de novo. A busca de um nick novo existe só
    /// na fila: ela continua enquanto alguém a acompanha.
    /// </summary>
    private const int MaximoDeFalhas = 13;

    /// <summary>De quanto em quanto tempo confirmar que o nick ainda é da mesma conta.</summary>
    private static readonly TimeSpan ValidadeDoNick = TimeSpan.FromDays(7);

    private static readonly TimeSpan PrimeiraPausa = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan MaiorPausa = TimeSpan.FromMinutes(5);

    /// <summary>A tela pergunta a cada 45 segundos, e uma aba no fundo, a cada minuto.</summary>
    private static readonly TimeSpan SemNinguemOlhando = TimeSpan.FromMinutes(10);

    /// <summary>Os nicks que a fonte disse não existir, e até quando acreditar nisso.</summary>
    public SemConta SemConta { get; } = new(relogio);

    /// <summary>O que estava no meio quando o processo parou continua de onde estava.</summary>
    public void Retomar()
    {
        foreach (var jogador in registro.Todos.Where(j => j.Ficha.Busca.EmCurso))
            fila.Entrar(new Busca(jogador.Ficha.Conta.Nick, jogador), mesmoCheia: true);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var busca = await fila.Pegar(relogio, stoppingToken);
            try
            {
                using var parar = CancellationTokenSource.CreateLinkedTokenSource(
                    stoppingToken, busca.Desistencia.Token, busca.Jogador?.Fim.Token ?? CancellationToken.None);
                var acabou = await DarUmPasso(busca, parar.Token);
                busca.Falhas = 0;
                if (acabou)
                    fila.Tirar(busca);
                else
                    fila.Devolver(busca);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (OperationCanceledException)
            {
                fila.Tirar(busca);
            }
            catch (Exception erro)
            {
                if (erro is FonteForaDoArException)
                    FonteFora(erro.Message);
                else
                    BuscaFalhou(erro);

                Adiar(busca);
            }
        }
    }

    /// <returns>Verdadeiro quando não há mais o que buscar.</returns>
    private async Task<bool> DarUmPasso(Busca busca, CancellationToken cancelar)
    {
        if (busca.Jogador is not { } jogador)
            return await AcharConta(busca, cancelar);

        if (relogio.GetUtcNow() - jogador.Ficha.ConferidaEm > ValidadeDoNick)
        {
            await ConferirNick(jogador, cancelar);
            return jogador.Apagado;
        }

        var inicio = jogador.Ficha.Busca.Proximo;
        var pagina = await fonte.BaixarPagina(jogador.Ficha.Conta, inicio, cancelar);
        var acabou = Guardar(busca, jogador, inicio, pagina);
        PedirAnalise(jogador, acabou);
        return acabou;
    }

    private async Task<bool> AcharConta(Busca busca, CancellationToken cancelar)
    {
        var conta = await fonte.AcharConta(busca.Nick, cancelar);
        cancelar.ThrowIfCancellationRequested();
        if (conta is null)
            SemConta.Lembrar(busca.Nick);

        busca.Decidir(autorizacoes =>
        {
            var jogador = conta is null ? null : registro.Registrar(conta, busca.Nick, autorizacoes);

            // A mesma conta, escrita de outro jeito, pode já estar na fila
            if (jogador is not null && fila.De(jogador) is null)
                return jogador;

            // Antes de avisar quem espera: a pergunta seguinte ainda a acharia na fila e ouviria "buscando"
            fila.Tirar(busca);
            return null;
        });
        return busca.Jogador is null;
    }

    private async Task ConferirNick(Acompanhado jogador, CancellationToken cancelar)
    {
        var nick = jogador.Ficha.Conta.Nick;
        var conta = await fonte.AcharConta(nick, cancelar);
        var aindaEDele = conta?.Id == jogador.Ficha.Conta.Id;
        lock (jogador.Trava)
        {
            if (jogador.Apagado)
                return;

            jogador.Mudar(f => f with
            {
                ConferidaEm = relogio.GetUtcNow(),
                Nick = aindaEDele ? conta!.Nick.PorExtenso : f.Nick,
                Regiao = aindaEDele ? conta!.Regiao : f.Regiao,
            });
        }

        // O nick passou para outra pessoa: quem o digitar tem de cair na conta dela
        if (conta is not null && !aindaEDele)
            registro.Esquecer(jogador, nick);
    }

    /// <returns>Verdadeiro quando a busca chegou ao fim.</returns>
    private bool Guardar(Busca busca, Acompanhado jogador, int inicio, IReadOnlyList<PartidaBaixada> pagina)
    {
        lock (jogador.Trava)
        {
            if (jogador.Apagado)
                throw new OperationCanceledException();

            var repetida = true;
            foreach (var partida in pagina)
            {
                repetida &= !busca.Vistas.Add(partida.Id);
                var nome = PastaDoJogador.NomeDaPartida(partida.Id);
                if (jogador.Salvas.Contains(nome))
                    continue;

                jogador.Pasta.Salvar(nome, partida);
                jogador.Salvas.Add(nome);
            }

            jogador.ForaDesde = null;
            var antes = jogador.Ficha.Busca;
            var maisNova = pagina.Select(p => (DateTimeOffset?)p.Inicio).Append(antes.MaisNova).Max();
            var proximo = inicio + fonte.PartidasPorPagina;
            var chegou = repetida || proximo >= configuracao.Limites.Partidas || pagina.Any(p => p.Inicio <= antes.Marco);

            // Enquanto esteve parada, ele pode ter jogado: falta olhar o começo do histórico outra vez
            var acabou = chegou && !busca.Retomada;
            if (chegou)
            {
                busca.Retomada = false;
                busca.Vistas.Clear();
            }

            jogador.Mudar(f => f with
            {
                Busca = new Andamento
                {
                    EmCurso = !acabou,
                    Proximo = chegou ? 0 : proximo,
                    MaisNova = maisNova,
                    Marco = chegou ? maisNova : antes.Marco,
                    TerminouEm = acabou ? relogio.GetUtcNow() : antes.TerminouEm,
                },
            });
            if (acabou)
                BuscaTerminou(jogador.Salvas.Count);

            return acabou;
        }
    }

    private void PedirAnalise(Acompanhado jogador, bool acabou)
    {
        lock (jogador.Trava)
        {
            var salvas = jogador.Salvas.Count;
            var primeira = jogador.Ficha.Busca.TerminouEm is null;
            var haMuitas = salvas >= Conselheiro.MinimoParaRelatorio && salvas - jogador.PedidasParaAnalise >= EntreParciais;
            if (!acabou && !(primeira && haMuitas))
                return;

            if (acabou && !PrecisaAnalisar(jogador, jogador.Pasta.LerRelatorio()))
                return;

            jogador.PedidasParaAnalise = salvas;
            analista.Pedir(jogador);
        }
    }

    /// <summary>Verdadeiro quando o relatório guardado não é o que a análise de agora faria.</summary>
    public static bool PrecisaAnalisar(Acompanhado jogador, Analisado? analisado) =>
        analisado is not { ComTudo: true } || analisado.Salvas != jogador.Salvas.Count || analisado.Motor != Analista.Motor;

    /// <summary>
    /// A falha pode ser só deste jogador: ele espera, e os outros seguem. A espera dobra a cada vez.
    /// </summary>
    private void Adiar(Busca busca)
    {
        var agora = relogio.GetUtcNow();
        busca.FalhaDesde = busca.Falhas++ == 0 ? agora : busca.FalhaDesde;
        if (busca.Falhas >= FalhasParaAvisar)
        {
            busca.ForaDesde ??= busca.FalhaDesde;
            busca.Respondida.TrySetResult();
            if (busca.Jogador is { } jogador)
                jogador.ForaDesde ??= busca.FalhaDesde;
        }

        var acompanhada = busca.Jogador is null && busca.VistaDesde(agora - SemNinguemOlhando);
        if (busca.Falhas >= MaximoDeFalhas && !acompanhada)
        {
            fila.Tirar(busca);
            return;
        }

        var pausa = PrimeiraPausa * Math.Pow(2, Math.Min(busca.Falhas, MaximoDeFalhas) - 1);
        busca.NaoAntesDe = agora + (pausa < MaiorPausa ? pausa : MaiorPausa);
        fila.Devolver(busca);
    }

    [LoggerMessage(LogLevel.Information, "Busca terminou com {Partidas} partidas guardadas")]
    private partial void BuscaTerminou(int partidas);

    [LoggerMessage(LogLevel.Warning, "{Motivo}")]
    private partial void FonteFora(string motivo);

    [LoggerMessage(LogLevel.Error, "A busca falhou")]
    private partial void BuscaFalhou(Exception erro);
}

/// <summary>Nicks que não existem, lembrados por pouco tempo: errar de novo o mesmo nick não gasta outra consulta.</summary>
internal sealed class SemConta(TimeProvider relogio)
{
    private static readonly TimeSpan Validade = TimeSpan.FromMinutes(10);

    private readonly Lock _trava = new();
    private readonly Dictionary<string, DateTimeOffset> _ate = [];

    public void Lembrar(Nick nick)
    {
        lock (_trava)
            _ate[nick.Chave] = relogio.GetUtcNow() + Validade;
    }

    public bool Tem(Nick nick)
    {
        lock (_trava)
            return _ate.TryGetValue(nick.Chave, out var ate) && relogio.GetUtcNow() < ate;
    }

    public void Limpar()
    {
        lock (_trava)
        {
            foreach (var (chave, ate) in _ate.ToArray())
            {
                if (relogio.GetUtcNow() >= ate)
                    _ate.Remove(chave);
            }
        }
    }
}
