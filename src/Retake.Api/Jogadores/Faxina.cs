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
        bool Sumiu(Acompanhado jogador) => jogador.Ficha.VisitadoEm < limite;
        var apagados = 0;
        foreach (var jogador in registro.Todos.Where(Sumiu).ToArray())
        {
            // Quem voltou depois da lista não sai
            if (!registro.Apagar(jogador, Sumiu))
                continue;

            apagados++;
            if (fila.De(jogador) is { } busca)
                fila.Tirar(busca);
        }

        var soltas = registro.ApagarSoltas(limite);
        atendimento.NicksNovos.Limpar();
        atendimento.Autorizacoes.Limpar();
        buscador.SemConta.Limpar();
        if (apagados + soltas > 0)
            Limpou(apagados + soltas, disco.Usado / Limites.Mega);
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
