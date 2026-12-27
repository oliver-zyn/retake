using Retake.Analise.Conselhos;

namespace Retake.Testes.Conselhos;

/// <summary>A procura de lugares do mapa contra partidas em que se sabe onde ele morre mais.</summary>
public class SimulacaoDeLugaresTestes
{
    [Fact]
    public void Sem_lugar_ruim_quase_nunca_aparece_um_nem_para_quem_vai_muito_mais_a_um_deles()
    {
        double[] preferencias = [1, 3, 6];
        var comLugar = Enumerable.Range(0, 100)
            .AsParallel()
            .Count(i => LugaresDe(20_000 + i, new PerfilDeLugares { Preferencia = preferencias[i % 3] }).Count > 0);

        Assert.InRange(comLugar, 0, 5);
    }

    [Fact]
    public void Quem_morre_mais_em_todo_lugar_nao_tem_um_lugar_ruim()
    {
        var comLugar = Enumerable.Range(0, 40)
            .AsParallel()
            .Count(i => LugaresDe(30_000 + i, new PerfilDeLugares(), habilidade: -1.2).Count > 0);

        Assert.InRange(comLugar, 0, 2);
    }

    [Theory]
    [InlineData(2.2, 10)] // ele morre em 24% das kills com ele ali, e os outros, em 11%
    [InlineData(4, 32)] // 33% contra 11%
    public void Acha_o_lugar_ruim_tanto_mais_quanto_pior_ele_e(double risco, int noMinimo)
    {
        var lugar = new PerfilDeLugares { Preferencia = 6, NaDefesaDaCorrode = "A Main", Risco = risco };
        var achados = Enumerable.Range(0, 40)
            .AsParallel()
            .Count(i => LugaresDe(5000 + i, lugar).Any(l => l.Id == "corrode-defesa-a-main"));

        Assert.InRange(achados, noMinimo, 40);
    }

    private static IReadOnlyList<LugarParaRever> LugaresDe(int semente, PerfilDeLugares lugares, double habilidade = 0) =>
        LugaresDoMapa.Montar(Simulador.Historico(semente, partidas: 200, new Perfil { Lugares = lugares, Habilidade = habilidade }));
}
