using Retake.Analise;

namespace Retake.Testes.Analise;

public class NickTestes
{
    [Theory]
    [InlineData("Fulano#BR1", "Fulano", "BR1")]
    [InlineData("  Fulano # BR1 ", "Fulano", "BR1")]
    [InlineData("nome com espaço#1234", "nome com espaço", "1234")]
    [InlineData("a/b\\c#..x", "a/b\\c", "..x")]
    [InlineData("../..#BR1", "../..", "BR1")]
    [InlineData("jogo 🎮#BR1", "jogo 🎮", "BR1")]
    public void Le_o_nick_como_a_pessoa_escreve(string texto, string nome, string tag)
    {
        var nick = Nick.Ler(texto);

        Assert.Equal((nome, tag), (nick?.Nome, nick?.Tag));
        Assert.Equal(nick, Nick.Ler(nick!.PorExtenso));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Fulano")]
    [InlineData("Fulano#")]
    [InlineData("#BR1")]
    [InlineData("ab#BR1")]
    [InlineData("Fulano#BR")]
    [InlineData("Fulano#BRASIL")]
    [InlineData("Fulano#B R1")]
    [InlineData("Fulano#BR1#BR2")]
    [InlineData("nome de mais de 16#BR1")]
    [InlineData("Ful\nano#BR1")]
    [InlineData("Fulano\0#BR1")]
    [InlineData("Fulano\ud83c#BR1")]
    public void Recusa_o_que_nao_e_nick(string? texto) => Assert.Null(Nick.Ler(texto));

    [Fact]
    public void Recusa_texto_enorme() => Assert.Null(Nick.Ler(new string(' ', 5_000_000) + "Fulano#BR1"));

    [Theory]
    [InlineData("FULANO#br1")]
    [InlineData("fulano # Br1")]
    public void Maiuscula_e_espaco_nao_fazem_outro_jogador(string outro) =>
        Assert.Equal(Nick.Ler("Fulano#BR1")!.Chave, Nick.Ler(outro)!.Chave);

    [Fact]
    public void Acento_composto_e_o_mesmo_nick() =>
        Assert.Equal(Nick.Ler("Jo\u00e3o#BR1")!.Chave, Nick.Ler("Joa\u0303o#BR1")!.Chave);

    [Fact]
    public void Nao_aparece_em_texto_nem_dentro_de_outro_objeto()
    {
        var nick = Nick.Ler("Fulano#BR1")!;

        Assert.Equal("(nick)", $"{nick}");
        Assert.DoesNotContain("Fulano", new Conta(new JogadorId("segredo"), nick, "na", "pc").ToString());
        Assert.DoesNotContain("segredo", new Conta(new JogadorId("segredo"), nick, "na", "pc").ToString());
    }
}
