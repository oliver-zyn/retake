namespace Retake.Api.Http;

/// <summary>Por que o pedido não vai ser atendido. No JSON sai em camelCase, como no contrato com as telas.</summary>
internal enum Motivo
{
    NickInvalido,
    SemAutorizacao,
    BuscaDesligada,
    MuitosNicks,
    MuitosPedidos,
    FilaCheia,
    AtualizadoAgora,
    SemEspaco,
    PontoSumiu,
    PedidoInvalido,
    NaoExiste,
    Falhou,
}

/// <summary>O pedido foi entendido e não vai ser atendido. A mensagem aparece na tela: diz o que houve e o que fazer.</summary>
internal sealed class RecusaException(Motivo motivo, int codigo, string mensagem, TimeSpan? tentarEm = null)
    : Exception(mensagem)
{
    public Motivo Motivo { get; } = motivo;

    public int Codigo { get; } = codigo;

    public TimeSpan? TentarEm { get; } = tentarEm;

    public static RecusaException NickInvalido() => new(Motivo.NickInvalido, 400,
        "Escreva o nick e a tag, como aparecem no jogo: nick#tag.");

    public static RecusaException SemAceite() => new(Motivo.SemAutorizacao, 403,
        "Marque a autorização para continuar. Sem ela, o Retake não busca nada.");

    public static RecusaException SemAutorizacao() => new(Motivo.SemAutorizacao, 403,
        "O Retake não tem mais os dados desse nick, ou este navegador ainda não autorizou a busca. Marque a autorização para buscar de novo.");

    public static RecusaException BuscaDesligada() => new(Motivo.BuscaDesligada, 503,
        "A busca de partidas está desligada neste servidor. Só dá para ver relatório que já estava pronto.");

    public static RecusaException MuitosNicks(TimeSpan falta) => new(Motivo.MuitosNicks, 429,
        $"Você já buscou vários nicks novos na última hora. Dá para buscar outro {DaquiA(falta)}.", falta);

    public static RecusaException MuitosPedidos(TimeSpan falta) => new(Motivo.MuitosPedidos, 429,
        $"Muitos pedidos seguidos vieram da sua rede. Tente de novo {DaquiA(falta)}.", falta);

    public static RecusaException FilaCheia(TimeSpan falta) => new(Motivo.FilaCheia, 503,
        $"Tem gente demais na fila de busca agora. Tente de novo {DaquiA(falta)}.", falta);

    public static RecusaException AtualizadoAgora(TimeSpan falta) => new(Motivo.AtualizadoAgora, 429,
        $"Suas partidas foram buscadas agora há pouco. Dá para buscar de novo {DaquiA(falta)}.", falta);

    public static RecusaException SemEspaco() => new(Motivo.SemEspaco, 503,
        "O Retake está sem espaço para um jogador novo. O espaço abre quando alguém fica um tempo sem voltar: tente de novo amanhã.",
        TimeSpan.FromDays(1));

    public static RecusaException PontoSumiu() => new(Motivo.PontoSumiu, 404,
        "Esse ponto saiu do relatório com as partidas novas. Recarregue a página para ver o de agora.");

    public static RecusaException PedidoInvalido() => new(Motivo.PedidoInvalido, 400,
        "O Retake não entendeu o pedido. Recarregue a página e tente de novo.");

    public static RecusaException NaoExiste() => new(Motivo.NaoExiste, 404, "Esse endereço não existe.");

    public static RecusaException Falhou() => new(Motivo.Falhou, 500,
        "Deu errado do nosso lado. Tente de novo em alguns minutos.");

    private static string DaquiA(TimeSpan falta)
    {
        var minutos = (int)Math.Ceiling(falta.TotalMinutes);
        return falta.TotalSeconds < 60 ? "em menos de um minuto" : $"daqui a {minutos} {(minutos == 1 ? "minuto" : "minutos")}";
    }
}
