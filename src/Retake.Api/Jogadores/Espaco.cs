using Retake.Api.Arquivos;

namespace Retake.Api.Jogadores;

/// <summary>
/// Mantém o disco dentro do teto. Quando um jogador novo não cabe, sai antes quem só veio uma vez, do mais antigo para o mais
/// novo, e só depois quem voltou e sumiu. Quem está na fila, em análise ou esteve aqui há pouco não sai.
/// </summary>
internal sealed partial class Espaco(
    Disco disco,
    Registro registro,
    Fila fila,
    Analista analista,
    Configuracao configuracao,
    TimeProvider relogio,
    ILogger<Espaco> log)
{
    /// <summary>Quem veio uma vez pode estar com o relatório aberto, ou voltar no dia seguinte.</summary>
    private static readonly TimeSpan DepoisDaUnicaVisita = TimeSpan.FromDays(1);

    private static readonly TimeSpan DepoisDeVoltar = TimeSpan.FromDays(7);

    /// <summary>Quanto passa do teto com mais um jogador. Quem já está na fila tem o espaço reservado.</summary>
    private long Falta =>
        disco.Usado + configuracao.Limites.EspacoPorJogador * (fila.QuantosNovos() + 1) - configuracao.Limites.TetoDeDisco;

    /// <summary>Se cabe mais um, apagando alguém se for preciso. Não apaga nada.</summary>
    public bool Pode()
    {
        var falta = Falta;
        foreach (var jogador in falta > 0 ? QuemPodeSair() : [])
        {
            lock (jogador.Trava)
                falta -= jogador.Pasta.Tamanho();

            if (falta <= 0)
                break;
        }

        return falta <= 0;
    }

    /// <summary>Apaga só o que for preciso para caber mais um.</summary>
    /// <returns>Falso se não coube: alguém voltou, ou um arquivo não saiu.</returns>
    public bool Abrir()
    {
        var sairam = 0;
        foreach (var jogador in Falta > 0 ? QuemPodeSair() : [])
        {
            try
            {
                sairam += registro.Apagar(jogador, PodeSair) ? 1 : 0;
            }
            catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
            {
                NaoSaiu(erro);
            }

            if (Falta <= 0)
                break;
        }

        if (sairam > 0)
            Abriu(sairam, disco.Usado / Limites.Mega);

        return Falta <= 0;
    }

    private Acompanhado[] QuemPodeSair() =>
        [.. registro.Todos.Where(PodeSair).OrderByDescending(j => j.Ficha.SoUmaVisita).ThenBy(j => j.Ficha.VisitadoEm)];

    private bool PodeSair(Acompanhado jogador)
    {
        var parado = relogio.GetUtcNow() - jogador.Ficha.VisitadoEm;
        return parado > (jogador.Ficha.SoUmaVisita ? DepoisDaUnicaVisita : DepoisDeVoltar)
            && fila.De(jogador) is null
            && !analista.Tem(jogador);
    }

    [LoggerMessage(LogLevel.Information, "{Jogadores} jogadores saíram para abrir espaço no disco, que ficou com {Megas} MB")]
    private partial void Abriu(int jogadores, long megas);

    [LoggerMessage(LogLevel.Error, "Um jogador não saiu do disco")]
    private partial void NaoSaiu(Exception erro);
}
