using System.Net;
using Retake.Analise;
using Retake.Analise.Conselhos;
using Retake.Api.Arquivos;
using Retake.Api.Http;

namespace Retake.Api.Jogadores;

/// <summary>O que as telas pedem. Nada aqui espera a fonte nem a análise, a não ser a primeira resposta de um nick novo.</summary>
internal sealed class Atendimento(
    Registro registro,
    Fila fila,
    Buscador buscador,
    Analista analista,
    Disco disco,
    IFonteDePartidas fonte,
    Configuracao configuracao,
    TimeProvider relogio)
{
    /// <summary>Quase sempre dá para dizer na hora se o nick existe. Se a fonte demora, a tela de busca assume.</summary>
    private static readonly TimeSpan EsperaPelaConta = TimeSpan.FromSeconds(8);

    private static readonly TimeSpan EntreAnotacoesDeVisita = TimeSpan.FromHours(1);

    private static readonly TimeSpan EsperaPelaFila = TimeSpan.FromMinutes(2);

    private static readonly TimeSpan DepoisDeQuebrar = TimeSpan.FromMinutes(5);

    private readonly Lock _entrada = new();

    public LimitePorIp NicksNovos { get; } = new(configuracao.Limites.NicksNovosPorHora, relogio);

    public LimitePorIp Autorizacoes { get; } = new(configuracao.Limites.AutorizacoesPorHora, relogio);

    private bool BuscaLigada => configuracao.Chave is not null;

    /// <summary>Guarda a autorização e começa a busca, se for hora.</summary>
    public async Task<Painel> Analisar(Nick nick, string navegador, IPAddress ip, CancellationToken cancelar)
    {
        while (true)
        {
            if (registro.Achar(nick, out var jogador))
            {
                if (!jogador.Ficha.AutorizadaPor(navegador) && Autorizacoes.Contar(ip) is { } falta)
                    throw RecusaException.MuitosPedidos(falta);

                if (Autorizar(jogador, navegador))
                    return Montar(jogador, navegador);

                continue;
            }

            if (!BuscaLigada)
                throw RecusaException.BuscaDesligada();

            if (buscador.SemConta.Tem(nick))
                return new Painel(new NaoEncontrado(), null);

            var busca = EntrarNaFila(nick, ip);
            if (!busca.Autorizar(navegador, relogio.GetUtcNow()))
                continue;

            await Task.WhenAny(busca.Respondida.Task, Task.Delay(EsperaPelaConta, relogio, cancelar));
            cancelar.ThrowIfCancellationRequested();
            return Consultar(nick, navegador);
        }
    }

    public Painel Consultar(Nick nick, string navegador)
    {
        if (registro.Achar(nick, out var jogador))
            return Montar(jogador, navegador);

        if (fila.De(nick) is { } busca && busca.Consultar(navegador, relogio.GetUtcNow()))
        {
            return new Painel(
                busca.ForaDesde is { } desde
                    ? new ForaDoAr(desde, null)
                    : new Buscando(new Progresso(0, configuracao.Limites.Partidas, SegundosPorPartida(busca, 0), null)),
                null);
        }

        // Entre as duas perguntas acima, a conta pode ter sido achada
        if (registro.Achar(nick, out jogador))
            return Montar(jogador, navegador);

        return buscador.SemConta.Tem(nick) ? new Painel(new NaoEncontrado(), null) : throw RecusaException.SemAutorizacao();
    }

    /// <summary>A pessoa pediu para buscar partidas novas: diferente da visita, a recusa tem de ser dita.</summary>
    public Painel Atualizar(Nick nick, string navegador)
    {
        var jogador = Exigir(nick, navegador);
        lock (jogador.Trava)
        {
            if (fila.De(jogador) is null)
            {
                if (!BuscaLigada)
                    throw RecusaException.BuscaDesligada();

                if (FaltaParaBuscar(jogador) is { } falta)
                    throw RecusaException.AtualizadoAgora(falta);

                if (!fila.Entrar(new Busca(jogador.Ficha.Conta.Nick, jogador)))
                    throw RecusaException.FilaCheia(EsperaPelaFila);
            }
        }

        return Montar(jogador, navegador);
    }

    /// <summary>
    /// Assumir de novo continua a contagem aberta. A que já teve veredito dá lugar a uma nova, se o ponto ainda está no
    /// relatório.
    /// </summary>
    public Evolucao AssumirMeta(Nick nick, string navegador, string? ponto)
    {
        var jogador = Exigir(nick, navegador);
        lock (jogador.Trava)
        {
            ExigirQueExista(jogador);
            var metas = jogador.Pasta.LerMetas(navegador);
            var meta = metas.Todas.FirstOrDefault(m => m.PontoId == ponto);
            if (meta is not { Fechada: false })
            {
                var proposta = jogador.Pasta.LerRelatorio()?.Propostas.FirstOrDefault(p => p.PontoId == ponto);
                meta = proposta is null
                    ? meta ?? throw RecusaException.PontoSumiu()
                    : proposta with { AssumidaEm = relogio.GetUtcNow() };
                metas = metas with { Todas = [.. metas.Todas.Where(m => m.PontoId != ponto), meta] };
            }

            jogador.Pasta.Gravar(navegador, metas with { Atual = meta.PontoId });
            return Acompanhamento.Relatar(meta, configuracao.Fuso);
        }
    }

    public void DesfazerMeta(Nick nick, string navegador)
    {
        var jogador = Exigir(nick, navegador);
        lock (jogador.Trava)
        {
            ExigirQueExista(jogador);
            var metas = jogador.Pasta.LerMetas(navegador);
            if (metas.Atual is not null)
                jogador.Pasta.Gravar(navegador, metas with { Atual = null });
        }
    }

    /// <returns>Verdadeiro quando não sobrou nada deste navegador em jogador nenhum.</returns>
    public bool Apagar(Nick nick, string navegador)
    {
        if (fila.De(nick) is { } pedida && pedida.Desautorizar(navegador))
            fila.Tirar(pedida);

        if (registro.Achar(nick, out var jogador))
        {
            if (!jogador.Ficha.AutorizadaPor(navegador))
                throw RecusaException.SemAutorizacao();

            registro.Apagar(jogador, pasta => pasta.ApagarTudoDe(navegador));
            if (fila.De(jogador) is { } busca)
                fila.Tirar(busca);
        }

        return !registro.Todos.Any(j => j.Ficha.AutorizadaPor(navegador));
    }

    private Busca EntrarNaFila(Nick nick, IPAddress ip)
    {
        // Dois pedidos seguidos do mesmo nick entram na mesma busca
        lock (_entrada)
        {
            if (fila.De(nick) is { } jaPedida)
                return jaPedida;

            if (disco.Usado + configuracao.Limites.EspacoPorJogador * (fila.QuantosNovos() + 1) > configuracao.Limites.TetoDeDisco)
                throw RecusaException.SemEspaco();

            if (fila.Quantas >= configuracao.Limites.TamanhoDaFila)
                throw RecusaException.FilaCheia(EsperaPelaFila);

            if (NicksNovos.Contar(ip) is { } falta)
                throw RecusaException.MuitosNicks(falta);

            var busca = new Busca(nick, null);
            return fila.Entrar(busca) ? busca : throw RecusaException.FilaCheia(EsperaPelaFila);
        }
    }

    private bool Autorizar(Acompanhado jogador, string navegador)
    {
        lock (jogador.Trava)
        {
            if (jogador.Apagado)
                return false;

            var agora = relogio.GetUtcNow();
            jogador.Mudar(f => f with
            {
                VisitadoEm = agora,
                Autorizacoes = [.. f.Autorizacoes.Where(a => a.Navegador != navegador), new Autorizacao(navegador, agora)],
            });
            return true;
        }
    }

    private Acompanhado Exigir(Nick nick, string navegador) =>
        registro.Achar(nick, out var jogador) && jogador.Ficha.AutorizadaPor(navegador)
            ? jogador
            : throw RecusaException.SemAutorizacao();

    private static void ExigirQueExista(Acompanhado jogador)
    {
        if (jogador.Apagado)
            throw RecusaException.SemAutorizacao();
    }

    private Painel Montar(Acompanhado jogador, string navegador)
    {
        lock (jogador.Trava)
        {
            if (jogador.Apagado || !jogador.Ficha.AutorizadaPor(navegador))
                throw RecusaException.SemAutorizacao();

            var agora = relogio.GetUtcNow();
            if (agora - jogador.Ficha.VisitadoEm > EntreAnotacoesDeVisita)
                jogador.Mudar(f => f with { VisitadoEm = agora });

            // Sem lugar na fila, a visita vê o que já há: a próxima consulta da tela tenta outra vez
            if (BuscaLigada && fila.De(jogador) is null && FaltaParaBuscar(jogador) is null)
                fila.Entrar(new Busca(jogador.Ficha.Conta.Nick, jogador));

            var analisado = jogador.Pasta.LerRelatorio();
            var terminou = jogador.Ficha.Busca.TerminouEm;
            if (terminou is not null && Buscador.PrecisaAnalisar(jogador, analisado) && !analista.Tem(jogador)
                && !(agora - jogador.AnaliseFalhouEm < DepoisDeQuebrar))
            {
                analista.Pedir(jogador);
            }

            var meta = jogador.Pasta.LerMetas(navegador).Valendo;
            return new Painel(
                MontarConsulta(jogador, analisado, terminou),
                meta is null ? null : Acompanhamento.Relatar(meta, configuracao.Fuso));
        }
    }

    private Consulta MontarConsulta(Acompanhado jogador, Analisado? analisado, DateTimeOffset? terminou)
    {
        var busca = fila.De(jogador);
        var analisando = analista.Tem(jogador);
        if (terminou is null)
        {
            var salvo = analisado?.Relatorio is { } relatorio ? new Salvo(analisado.Em, relatorio) : null;
            if (jogador.ForaDesde is { } desde)
                return new ForaDoAr(desde, salvo);

            if (!BuscaLigada)
                return salvo is null ? throw RecusaException.BuscaDesligada() : new ForaDoAr(relogio.GetUtcNow(), salvo);
        }

        if (terminou is not { } em || (analisando && analisado is not { ComTudo: true }))
        {
            var baixadas = Math.Min(jogador.Salvas.Count, configuracao.Limites.Partidas);
            return new Buscando(new Progresso(
                baixadas,
                configuracao.Limites.Partidas,
                busca is null ? 0 : SegundosPorPartida(busca, baixadas),
                analisado?.Relatorio));
        }

        if (analisado is null)
            throw RecusaException.Falhou();

        var atualizacao = new Atualizacao(em, busca is not null || analisando, jogador.ForaDesde);
        return analisado.Relatorio is { } pronto
            ? new Pronta(pronto, atualizacao)
            : new SemRelatorio(analisado.Ranked, atualizacao);
    }

    /// <returns>Nulo quando já dá para buscar partidas novas.</returns>
    private TimeSpan? FaltaParaBuscar(Acompanhado jogador)
    {
        var falta = jogador.Ficha.Busca.TerminouEm + configuracao.Limites.EntreBuscas - relogio.GetUtcNow();
        return falta > TimeSpan.Zero ? falta : null;
    }

    private double SegundosPorPartida(Busca busca, int baixadas)
    {
        var consultas = fila.ConsultasAteAcabar(busca, PaginasQueFaltam, relogio.GetUtcNow());
        return fonte.Estimar(consultas).TotalSeconds / Math.Max(1, configuracao.Limites.Partidas - baixadas);
    }

    private int PaginasQueFaltam(Busca busca)
    {
        var andamento = busca.Jogador?.Ficha.Busca ?? new Andamento();
        var partidas = configuracao.Limites.Partidas - andamento.Proximo;
        return andamento.Marco is not null ? 1 : Math.Max(1, (int)Math.Ceiling((double)partidas / fonte.PartidasPorPagina));
    }
}
