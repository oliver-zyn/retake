using Retake.Api.Arquivos;

namespace Retake.Api.Jogadores;

/// <summary>De hora em hora, tira do disco quem não volta há muito tempo e da memória o que venceu.</summary>
internal sealed partial class Faxina(
    Registro registro,
    Fila fila,
    Buscador buscador,
    Atendimento atendimento,
    Disco disco,
    Configuracao configuracao,
    TimeProvider relogio,
    ILogger<Faxina> log) : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromHours(1);

    public void Limpar()
    {
        var limite = relogio.GetUtcNow().AddDays(-configuracao.Limites.DiasSemVisita);
        var sumidos = registro.Todos.Where(j => j.Ficha.VisitadoEm < limite).ToArray();
        foreach (var jogador in sumidos)
        {
            registro.Apagar(jogador, pasta => pasta.ApagarTudo());
            if (fila.De(jogador) is { } busca)
                fila.Tirar(busca);
        }

        var soltas = registro.ApagarSoltas(limite);
        atendimento.NicksNovos.Limpar();
        atendimento.Autorizacoes.Limpar();
        buscador.SemConta.Limpar();
        if (sumidos.Length + soltas > 0)
            Limpou(sumidos.Length + soltas, disco.Usado / Limites.Mega);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var relogioDeParede = new PeriodicTimer(Intervalo, relogio);
        do
        {
            try
            {
                Limpar();
            }
            catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
            {
                FaxinaFalhou(erro);
            }
        }
        while (await relogioDeParede.WaitForNextTickAsync(stoppingToken));
    }

    [LoggerMessage(LogLevel.Information, "{Jogadores} jogadores sem visita saíram do disco, que ficou com {Megas} MB")]
    private partial void Limpou(int jogadores, long megas);

    [LoggerMessage(LogLevel.Error, "A faxina falhou")]
    private partial void FaxinaFalhou(Exception erro);
}
