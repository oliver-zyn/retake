using System.Diagnostics.CodeAnalysis;
using Retake.Analise;
using Retake.Api.Arquivos;

namespace Retake.Api.Jogadores;

/// <summary>
/// Quem está guardado, achado pelo nick ou pela conta. Dois jeitos de escrever o mesmo nick, ou um nick novo da mesma conta,
/// levam à mesma pasta. Pega a trava daqui antes da trava do jogador, e nunca o contrário.
/// </summary>
internal sealed partial class Registro(Disco disco, TimeProvider relogio, ILogger<Registro> log)
{
    private const int MaximoDeApelidos = 5;

    private readonly Lock _trava = new();
    private readonly Dictionary<string, Acompanhado> _porId = [];
    private readonly Dictionary<string, Acompanhado> _porApelido = [];

    public IReadOnlyList<Acompanhado> Todos
    {
        get
        {
            lock (_trava)
                return [.. _porId.Values];
        }
    }

    /// <summary>Lê do disco quem já estava guardado.</summary>
    public void Abrir()
    {
        disco.Abrir();
        var semFicha = 0;
        foreach (var pasta in new DirectoryInfo(disco.Raiz).EnumerateDirectories())
        {
            var doJogador = new PastaDoJogador(pasta.FullName, disco);
            if (doJogador.LerFicha() is { } ficha)
                Guardar(new Acompanhado(pasta.Name, doJogador, ficha));
            else
                semFicha++;
        }

        Abertos(_porId.Count, semFicha, disco.Usado / Limites.Mega);
    }

    public bool Achar(Nick nick, [NotNullWhen(true)] out Acompanhado? jogador)
    {
        lock (_trava)
            return _porApelido.TryGetValue(nick.Chave, out jogador);
    }

    /// <summary>Junta o nick, e quem o autorizou, à conta que a fonte achou. Cria a pasta se a conta é nova.</summary>
    public Acompanhado Registrar(Conta conta, Nick escrito, IReadOnlyDictionary<string, DateTimeOffset> autorizacoes)
    {
        var agora = relogio.GetUtcNow();
        var id = PastaDoJogador.Resumir(conta.Id.Valor);
        lock (_trava)
        {
            // O nick pode ter sido de outra conta, que trocou de nome
            foreach (var chave in (string[])[escrito.Chave, conta.Nick.Chave])
            {
                if (_porApelido.TryGetValue(chave, out var antigo) && antigo.Id != id)
                    TirarApelido(antigo, chave);
            }

            if (_porId.TryGetValue(id, out var jogador))
            {
                lock (jogador.Trava)
                {
                    var mesmoNick = jogador.Ficha.Conta.Nick.Chave == conta.Nick.Chave;
                    string[] apelidos = [escrito.Chave, conta.Nick.Chave, .. mesmoNick ? jogador.Ficha.Apelidos : []];
                    foreach (var sobra in jogador.Ficha.Apelidos)
                        _porApelido.Remove(sobra);

                    jogador.Mudar(f => f.Visitada(agora) with
                    {
                        Nick = conta.Nick.PorExtenso,
                        Regiao = conta.Regiao,
                        Plataforma = conta.Plataforma,
                        Apelidos = [.. apelidos.Distinct().Take(MaximoDeApelidos)],
                        ConferidaEm = agora,
                        Autorizacoes = Juntar(f.Autorizacoes, autorizacoes),
                    });
                }
            }
            else
            {
                var pasta = new PastaDoJogador(Path.Combine(disco.Raiz, id), disco);
                var ficha = new Ficha
                {
                    Puuid = conta.Id.Valor,
                    Nick = conta.Nick.PorExtenso,
                    Regiao = conta.Regiao,
                    Plataforma = conta.Plataforma,
                    Apelidos = [.. ((string[])[escrito.Chave, conta.Nick.Chave]).Distinct()],
                    ConferidaEm = agora,
                    VisitadoEm = agora,
                    SoUmaVisita = true,
                    Autorizacoes = Juntar([], autorizacoes),
                    Busca = new Andamento { EmCurso = true },
                };
                pasta.Gravar(ficha);
                jogador = new Acompanhado(id, pasta, ficha);
            }

            Guardar(jogador);
            return jogador;
        }
    }

    /// <summary>O nick não é mais desta conta.</summary>
    public void Esquecer(Acompanhado jogador, Nick nick)
    {
        lock (_trava)
        {
            if (_porApelido.TryGetValue(nick.Chave, out var atual) && atual == jogador)
                TirarApelido(jogador, nick.Chave);
        }
    }

    /// <summary>
    /// Depois disto ninguém mais o acha, e nada mais é gravado na pasta dele. Se um arquivo não sai, ele continua aqui, para
    /// dar para apagar de novo.
    /// </summary>
    /// <param name="jogador">Quem apagar.</param>
    /// <param name="seAinda">Perguntado com a trava dele: quem voltou enquanto se decidia não sai.</param>
    /// <returns>Falso quando não era mais para apagar, ou já estava apagado.</returns>
    public bool Apagar(Acompanhado jogador, Func<Acompanhado, bool>? seAinda = null)
    {
        lock (_trava)
        {
            lock (jogador.Trava)
            {
                // Quem já saiu pode ter voltado com o mesmo Id e a mesma pasta, que agora são de outro
                if (jogador.Apagado || seAinda?.Invoke(jogador) == false)
                    return false;

                jogador.Apagar();
            }

            _porId.Remove(jogador.Id);
            foreach (var apelido in _porApelido.Where(a => a.Value == jogador).Select(a => a.Key).ToArray())
                _porApelido.Remove(apelido);
        }

        // Fora das travas: quem estava esperando continua na hora, e vai querer uma delas
        jogador.Fim.Cancel();
        return true;
    }

    /// <summary>
    /// Pastas sem ficha: a versão antiga deixava uma assim ao apagar os dados do jogador. Saem quando ninguém mexe nelas há
    /// tempo demais.
    /// </summary>
    public int ApagarSoltas(DateTimeOffset paradasDesde)
    {
        lock (_trava)
        {
            var soltas = new DirectoryInfo(disco.Raiz).EnumerateDirectories()
                .Where(p => !_porId.ContainsKey(p.Name)
                    && p.EnumerateFiles("*", SearchOption.AllDirectories).All(a => a.LastWriteTimeUtc < paradasDesde))
                .ToArray();
            foreach (var pasta in soltas)
                disco.ApagarPasta(pasta.FullName);

            return soltas.Length;
        }
    }

    private void Guardar(Acompanhado jogador)
    {
        _porId[jogador.Id] = jogador;
        foreach (var apelido in jogador.Ficha.Apelidos)
            _porApelido[apelido] = jogador;
    }

    private void TirarApelido(Acompanhado jogador, string chave)
    {
        _porApelido.Remove(chave);
        lock (jogador.Trava)
            jogador.Mudar(f => f with { Apelidos = [.. f.Apelidos.Where(a => a != chave)] });
    }

    private static Autorizacao[] Juntar(
        IReadOnlyList<Autorizacao> antigas, IReadOnlyDictionary<string, DateTimeOffset> novas) =>
        [.. antigas.Where(a => !novas.ContainsKey(a.Navegador)), .. novas.Select(n => new Autorizacao(n.Key, n.Value))];

    [LoggerMessage(LogLevel.Information, "{Jogadores} jogadores guardados, {SemFicha} pastas sem ficha legível, {Megas} MB em disco")]
    private partial void Abertos(int jogadores, int semFicha, long megas);
}
