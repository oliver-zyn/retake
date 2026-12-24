// A HenrikDev de mentira como programa, para abrir o site sem a chave nem um jogador de verdade.
// O começo do nick diz quem ele é: Exemplo (260 partidas), Sessenta, Novato (12), Zerado (nenhuma ranked) e Caido, para
// quem ela responde com erro. Outro não existe.
using System.Globalization;
using Retake.Analise;
using Retake.DeMentira;

var porta = args.Length > 0 ? int.Parse(args[0], CultureInfo.InvariantCulture) : 13294;
await using var api = await HenrikDeMentira.Abrir(porta);
api.Demora = TimeSpan.FromMilliseconds(300);
api.CriarNaHora = nick => nick.Nome.Split(' ')[0].ToUpperInvariant() switch
{
    "EXEMPLO" => api.Criar(nick.PorExtenso, 260, new Perfil { QuedaNaPrimeira = 0.8 }),
    "SESSENTA" => api.Criar(nick.PorExtenso, 60),
    "NOVATO" or "MMMMMMMMMMMMMMMM" => api.Criar(nick.PorExtenso, 12),
    "ZERADO" => api.Criar(nick.PorExtenso, 0),
    "CAIDO" => Caido(nick),
    _ => null,
};
api.Controle = async contexto =>
{
    var valor = contexto.Request.Query;
    switch (contexto.Request.Path.Value)
    {
        case "/controle/jogar":
            api.Achar(Nick.Ler(valor["nick"])!)!.Jogar(DateTimeOffset.UtcNow);
            break;
        case "/controle/fora":
            api.Achar(Nick.Ler(valor["nick"])!)!.ForaDoAr = valor["sim"] == "1";
            break;
        default:
            return false;
    }

    await contexto.Response.WriteAsync("ok");
    return true;
};

Console.WriteLine($"HenrikDev de mentira em {api.Endereco}. Chave: {HenrikDeMentira.Chave}");
await api.Esperar();

JogadorDeMentira Caido(Nick nick)
{
    var jogador = api.Criar(nick.PorExtenso, 12);
    jogador.ForaDoAr = true;
    return jogador;
}
