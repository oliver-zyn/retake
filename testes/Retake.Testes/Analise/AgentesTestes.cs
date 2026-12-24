using Retake.Analise;

namespace Retake.Testes.Analise;

public class AgentesTestes
{
    [Theory]
    [InlineData(Funcao.Duelista, "Iso", "Jett", "Neon", "Phoenix", "Raze", "Reyna", "Waylay", "Yoru")]
    [InlineData(Funcao.Controlador, "Astra", "Brimstone", "Clove", "Harbor", "Miks", "Omen", "Viper")]
    [InlineData(Funcao.Iniciador, "Breach", "Fade", "Gekko", "KAY/O", "Skye", "Sova", "Tejo")]
    [InlineData(Funcao.Sentinela, "Chamber", "Cypher", "Deadlock", "Killjoy", "Sage", "Veto", "Vyse")]
    public void Cada_agente_tem_a_sua_funcao(Funcao funcao, params string[] agentes)
    {
        Assert.All(agentes, agente => Assert.Equal(funcao, Agentes.FuncaoDe(agente)));
    }

    [Theory]
    [InlineData("Agente Novo")]
    [InlineData(null)]
    public void Agente_que_nao_esta_na_lista_nao_tem_funcao(string? agente)
    {
        Assert.Null(Agentes.FuncaoDe(agente));
    }
}
