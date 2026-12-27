using System.Globalization;
using System.Text.RegularExpressions;
using Retake.Analise;
using Retake.Analise.Conselhos;
using Retake.Testes.Analise;
using static Retake.Testes.Conselhos.Sinteticas;

namespace Retake.Testes.Conselhos;

/// <summary>O filtro das últimas partidas.</summary>
public class CortesTestes
{
    private static readonly IReadOnlyList<Partida> Partidas = Simulador.Partidas(semente: 1, quantas: 200, Relatorios.FrioNaPrimeira);

    private static readonly Relatorio Frio = Relatorios.De(semente: 1, partidas: 200, Relatorios.FrioNaPrimeira);

    [Theory]
    [InlineData(100)]
    [InlineData(50)]
    [InlineData(20)]
    public void Cada_corte_tem_os_numeros_de_quem_so_jogou_aquelas_partidas(int quantas)
    {
        var corte = CorteDe(Frio, quantas);

        var soAquelas = Conselheiro.Relatar(Historico.Criar(Partidas.TakeLast(quantas), Simulador.Eu), TimeZoneInfo.Utc);

        Assert.Equal(soAquelas.Amostra, corte.Amostra);
        Assert.Equal(soAquelas.Numeros, corte.Numeros.Select(n => n with { Sempre = null }));
        Assert.Equal(soAquelas.Explicacoes.Take(soAquelas.Numeros.Count), corte.Explicacoes);
        Assert.Equal(soAquelas.Mapas.Lista, corte.Mapas.Lista);
        Assert.Equal((soAquelas.Mapas.Melhor, soAquelas.Mapas.Pior), (corte.Mapas.Melhor, corte.Mapas.Pior));
        Assert.Equal(soAquelas.MelhorArma.Armas, corte.MelhorArma.Armas);
        Assert.Equal(
            (soAquelas.MelhorArma.Titulo, soAquelas.MelhorArma.Frase, soAquelas.MelhorArma.Conta, soAquelas.MelhorArma.Distancia),
            (corte.MelhorArma.Titulo, corte.MelhorArma.Frase, corte.MelhorArma.Conta, corte.MelhorArma.Distancia));
        Assert.Equal(soAquelas.Mira.ComoContamos, corte.Mira.ComoContamos);
        Assert.Equal(soAquelas.Mira.Armas.Select(SemOLado), corte.Mira.Armas.Select(SemOLado));

        // O lado da mira desconta quantos pontos foram testados, e os da sessão dependem do histórico inteiro
        static MiraDaArma SemOLado(MiraDaArma a) => a with { Sinal = Sinal.Igual, Veredito = "", Detalhe = "" };
    }

    [Theory]
    [InlineData(100)]
    [InlineData(50)]
    [InlineData(20)]
    public void Cada_numero_traz_o_de_todas_e_a_margem_na_mesma_unidade(int quantas)
    {
        var corte = CorteDe(Frio, quantas);

        Assert.Equal(8, corte.Numeros.Count);
        Assert.All(corte.Numeros, n =>
        {
            var deTodas = Frio.Numeros.Single(t => t.Id == n.Id).Valor;
            Assert.Equal(deTodas, n.Sempre!.Valor, 1e-9);
            var margem = Regex.Match(n.Sempre.Detalhe, @"entre (\S+) e ([^\s:]*\d)");
            var folga = n.Unidade is UnidadeNaTela.Razao ? 0.006 : n.Unidade is UnidadeNaTela.PorPartida ? 0.06 : 0.6;
            Assert.InRange(n.Valor - deTodas, Ler(margem.Groups[1]) - folga, Ler(margem.Groups[2]) + folga);
            Assert.True(Ler(margem.Groups[2]) - Ler(margem.Groups[1]) >= folga, n.Sempre.Detalhe);
            Assert.Equal(n.Unidade == UnidadeNaTela.Porcento, n.Sempre.Detalhe.Contains(" pontos", StringComparison.Ordinal));
        });

        static double Ler(Group numero) => double.Parse(numero.Value, CultureInfo.GetCultureInfo("pt-BR"));
    }

    [Fact]
    public void Arma_que_so_tem_hs_em_todas_nao_entra_nas_armas_do_corte()
    {
        // Só nas partidas antigas ele mata de Guardian
        var relatorio = Relatar(PorDia(60, _ => 100, (p, i) => i >= 40 ? p : p
            .Round(Time.Red, r => r.Arma("eu", "Guardian").Kill(10, "eu", "b1", arma: "Guardian", tiros: (1, 4)))
            .Round(Time.Red, r => r.Kill(10, "b1", "r2", arma: "Guardian", tiros: (1, 4)))));

        Assert.Contains(relatorio.MelhorArma.Armas, a => a.Arma == "Guardian");
        Assert.DoesNotContain(CorteDe(relatorio, 20).MelhorArma.Armas, a => a.Arma == "Guardian");
    }

    [Theory]
    [InlineData(119, 110)]
    [InlineData(38, 130)]
    [InlineData(58, 110)]
    public void Mudanca_que_some_no_arredondamento_nao_e_dita(int semente, int partidas)
    {
        var corte = CorteDe(Relatorios.De(semente, partidas), 100);

        var fd = corte.Numeros.Single(n => n.Id == "fd");
        Assert.Equal(fd.Unidade.Escrever(fd.Valor), fd.Unidade.Escrever(fd.Sempre!.Valor));
        Assert.Equal((Sinal.Igual, "Igual ao de sempre"), (fd.Sempre.Sinal, fd.Sempre.Veredito));
        Assert.Equal("A diferença para o de sempre é pequena demais para aparecer no número.", fd.Sempre.Detalhe);
        Assert.DoesNotContain("FD por partida", corte.Resumo);
    }

    [Fact]
    public void Partida_mais_longa_nao_vira_piora_na_fd()
    {
        // Morre primeiro em um de cada dois rounds, e depois em dois de cada dez: por partida, o número sobe
        var corte = CorteDe(
            Relatar(PorDia(120, _ => 100, (p, i) => i < 100
                ? p.Round(Time.Red, r => r.Kill(5, "b1", "eu"))
                : p.Rounds(2, Time.Red, r => r.Kill(5, "b1", "eu")).Rounds(7, Time.Red, r => r.Kill(5, "b1", "r2")))),
            20);

        var fd = corte.Numeros.Single(n => n.Id == "fd");
        Assert.True(fd.Valor > fd.Sempre!.Valor);
        Assert.Equal((Sinal.Igual, "Igual ao de sempre"), (fd.Sempre.Sinal, fd.Sempre.Veredito));
        Assert.Equal("O número mudou porque as partidas tiveram outro tamanho. Por round, você não piorou.", fd.Sempre.Detalhe);
        Assert.DoesNotContain("FD por partida", corte.Resumo);
    }

    [Fact]
    public void Partida_mais_longa_nao_vira_melhora_na_fb()
    {
        var corte = CorteDe(
            Relatar(PorDia(120, _ => 100, (p, i) => i < 100
                ? p.Round(Time.Red, r => r.Kill(5, "eu", "b1"))
                : p.Rounds(2, Time.Red, r => r.Kill(5, "eu", "b1")).Rounds(7, Time.Red, r => r.Kill(5, "b1", "r2")))),
            20);

        var fb = corte.Numeros.Single(n => n.Id == "fb");
        Assert.True(fb.Valor > fb.Sempre!.Valor);
        Assert.Equal("Igual ao de sempre", fb.Sempre.Veredito);
        Assert.Equal("O número mudou porque as partidas tiveram outro tamanho. Por round, você não melhorou.", fb.Sempre.Detalhe);
    }

    /// <summary>Nestes três históricos, descontar só as armas mudaria o veredito de uma delas.</summary>
    [Theory]
    [InlineData(2, 50)]
    [InlineData(7, 100)]
    [InlineData(28, 50)]
    public void O_lado_da_mira_desconta_todos_os_pontos_testados(int semente, int quantas)
    {
        var historico = Simulador.Historico(semente, 120).Ultimas(quantas);
        var completa = Resumos.DaMira(
            historico, new Avaliador(new Banca(historico, TimeZoneInfo.Utc)).Avaliar(Candidatos.Para(historico)));

        Assert.NotEmpty(completa.Armas);
        Assert.Equal(completa.Armas, CorteDe(Relatorios.De(semente, 120), quantas).Mira.Armas);
    }

    [Fact]
    public void As_datas_do_corte_saem_no_fuso_pedido()
    {
        var fuso = TimeZoneInfo.CreateCustomTimeZone("longe", TimeSpan.FromHours(13), null, null);

        var relatorio = Conselheiro.Relatar(PorDia(30, _ => 100), fuso);

        var amostra = CorteDe(relatorio, 20).Amostra;
        Assert.Equal((fuso.BaseUtcOffset, fuso.BaseUtcOffset), (amostra.De.Offset, amostra.Ate.Offset));
    }

    [Fact]
    public void As_ultimas_da_comparacao_sao_as_do_corte()
    {
        var historico = PorDia(60, i => 3 * i);

        var comparacao = new Banca(historico, TimeZoneInfo.Utc).CompararAsUltimas(20, Metricas.Adr);

        Assert.Equal(Adr(CorteDe(Relatar(historico), 20)).Valor, comparacao!.Jogador, 1e-9);
    }

    [Fact]
    public void A_sessao_e_a_chance_de_vencer_sao_as_do_historico_inteiro()
    {
        // Quatro partidas seguidas por dia: a mais velha do corte é a terceira do dia
        var historico = Montar(24, _ => 100, i => Inicio.AddDays(i / 4).AddMinutes(40 * (i % 4)));

        var corte = historico.Ultimas(22);

        Assert.Equal([3, 4, 1], corte.Partidas.Take(3).Select(p => p.PosicaoNaSessao));
        Assert.Same(historico.Chances, corte.Chances);
    }

    [Fact]
    public void Analisar_as_ultimas_e_o_mesmo_que_filtrar_por_data()
    {
        var historico = Simulador.Historico(1, 40);
        var desde = historico.Partidas[^25].Inicio;

        var corte = historico.Ultimas(25).Analisar();
        var filtrado = historico.Analisar(p => p.Inicio >= desde);

        Assert.Equal((filtrado.Partidas, filtrado.Rounds), (corte.Partidas, corte.Rounds));
        Assert.Equal(filtrado.Medicoes.Count, corte.Medicoes.Count);
        Assert.All(filtrado.Medicoes, m => Assert.Equal((m.Valor, m.Amostra, m.Partidas), Resumir(corte.Medicao(m.Metrica, m.Recorte)!)));

        static (double Valor, double Amostra, int Partidas) Resumir(Medicao m) => (m.Valor, m.Amostra, m.Partidas);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(21, 20)]
    [InlineData(30, 20)]
    [InlineData(50, 20)]
    [InlineData(100, 50, 20)]
    [InlineData(101, 100, 50, 20)]
    public void So_ha_corte_com_menos_partidas_que_o_historico(int partidas, params int[] cortes) =>
        Assert.Equal(cortes, Relatar(PorDia(partidas, _ => 100)).Filtro.Cortes.Select(c => c.Partidas));

    [Fact]
    public void Quem_tem_30_partidas_ve_as_ultimas_20_com_os_mesmos_minimos()
    {
        var relatorio = Relatorios.De(semente: 1, partidas: 30);
        var corte = Assert.Single(relatorio.Filtro.Cortes);

        Assert.Equal((Fase.Numeros, 20, 20), (relatorio.Fase, corte.Partidas, corte.Amostra.Partidas));
        Assert.StartsWith("O filtro de partidas vale", relatorio.Filtro.Nota);
        Assert.EndsWith("Os pontos fortes usam sempre todas as suas partidas.", relatorio.Filtro.Nota);
        Assert.All(corte.Numeros, n => Assert.NotNull(n.Sempre));
        Assert.All(corte.MelhorArma.Armas, a => Assert.Equal(a.Duelos >= 100, a.Taxa is not null));
    }

    [Fact]
    public void Melhora_de_verdade_e_dita()
    {
        // 100 de dano por cem partidas, 130 nas últimas vinte
        var corte = CorteDe(Relatar(PorDia(120, i => i < 100 ? 100 : 130)), 20);

        var adr = Adr(corte);
        Assert.Equal(("Melhorou", Sinal.Forte), (adr.Sempre!.Veredito, adr.Sempre.Sinal));
        Assert.InRange(adr.Valor, 125, 135);
        Assert.InRange(adr.Sempre.Valor, 102, 108);
        Assert.Matches(@"^A diferença para o de sempre fica entre \+\d+ e \+\d+\.$", adr.Sempre.Detalhe);
        Assert.StartsWith("Melhorou: ADR.", corte.Resumo);
    }

    [Fact]
    public void Piora_tambem()
    {
        var corte = CorteDe(Relatar(PorDia(120, i => i < 100 ? 100 : 70)), 20);

        Assert.Equal(("Piorou", Sinal.Fraco), (Adr(corte).Sempre!.Veredito, Adr(corte).Sempre!.Sinal));
        Assert.StartsWith("Piorou: ADR.", corte.Resumo);
    }

    [Fact]
    public void Oscilacao_nao_vira_melhora()
    {
        // Dias bons e ruins do mesmo tamanho o tempo todo. Nas últimas vinte, por acaso, caiu um dia bom a mais
        var corte = CorteDe(Relatar(PorDia(120, i => i == 119 || i % 2 == 0 ? 140 : 60)), 20);

        var adr = Adr(corte);
        Assert.True(adr.Valor > adr.Sempre!.Valor + 2);
        Assert.Equal(("Igual ao de sempre", Sinal.Igual), (adr.Sempre.Veredito, adr.Sempre.Sinal));
        Assert.EndsWith("pode ser só oscilação.", adr.Sempre.Detalhe);
        Assert.StartsWith("Tudo igual ao de sempre", corte.Resumo);
    }

    [Fact]
    public void Morrer_menos_vezes_primeiro_e_melhora()
    {
        // A primeira morte do round é a dele em metade das partidas; nas últimas vinte, em nenhuma
        var corte = CorteDe(
            Relatar(PorDia(120, _ => 100, (p, i) => p.Round(Time.Red, r =>
            {
                if (i < 100 && i % 2 == 0)
                    r.Kill(5, "b1", "eu");
                else
                    r.Kill(5, "b1", "r2");
            }))),
            20);

        var fd = corte.Numeros.Single(n => n.Id == "fd");
        Assert.True(fd.Valor < fd.Sempre!.Valor);
        Assert.Equal("Melhorou", fd.Sempre.Veredito);
        Assert.Contains("FD por partida", corte.Resumo);
    }

    [Fact]
    public void Com_quase_todas_as_partidas_no_corte_nao_ha_mudanca_a_ver()
    {
        var corte = CorteDe(Relatar(PorDia(25, i => i < 5 ? 40 : 200)), 20);

        Assert.Equal("Igual ao de sempre", Adr(corte).Sempre!.Veredito);
        Assert.Equal("Só 5 partidas ficam de fora destas 20: é pouco para ver mudança.", Adr(corte).Sempre!.Detalhe);
        Assert.StartsWith("Estas 20 são quase todas as suas partidas", corte.Resumo);
    }

    [Theory]
    [InlineData(29, "Igual ao de sempre")]
    [InlineData(30, "Melhorou")]
    public void Com_dez_partidas_fora_do_corte_ja_da_para_ver_mudanca(int partidas, string veredito) =>
        Assert.Equal(veredito, Adr(CorteDe(Relatar(PorDia(partidas, i => i < partidas - 20 ? 40 : 200)), 20)).Sempre!.Veredito);

    [Theory]
    [InlineData("Tudo igual ao de sempre: as diferenças que aparecem podem ser só oscilação.", Sinal.Igual, Sinal.Igual, Sinal.Igual)]
    [InlineData("Melhorou: ADR. O resto está igual ao de sempre. Um número só que mudou ainda pode ser acaso.", Sinal.Forte, Sinal.Igual, Sinal.Igual)]
    [InlineData("Piorou: K/D. O resto está igual ao de sempre. Um número só que mudou ainda pode ser acaso.", Sinal.Igual, Sinal.Igual, Sinal.Fraco)]
    [InlineData("Melhorou: ADR e ACS. O resto está igual ao de sempre.", Sinal.Forte, Sinal.Forte, Sinal.Igual)]
    [InlineData("Melhorou: ADR. Piorou: ACS e K/D.", Sinal.Forte, Sinal.Fraco, Sinal.Fraco)]
    public void O_resumo_diz_o_que_mudou(string esperado, params Sinal[] sinais)
    {
        var numeros = Frio.Numeros.Zip(sinais, (n, sinal) => n with { Sempre = new Sempre(0, sinal, "", "") });

        Assert.Equal(esperado, Cortes.OQueMudou([.. numeros], quantas: 20, antigas: 100));
    }

    [Fact]
    public void Amostra_pequena_diz_que_faltam_partidas_e_nao_da_taxa()
    {
        // Phantom e Bind param cinco partidas depois de o corte começar
        var relatorio = Relatar(PorDia(120, _ => 100, (p, i) =>
        {
            var (arma, mapa) = i < 105 ? ("Phantom", i % 2 == 0 ? "Bind" : "Haven") : ("Vandal", "Haven");
            return p.No(mapa).Rounds(mapa == "Bind" ? 5 : 1, Time.Red, r => r
                .Arma("eu", arma).Arma("b1", "Vandal")
                .Kill(10, "eu", "b1", arma: arma, tiros: (1, 4))
                .Kill(12, "b2", "r2", arma: arma, tiros: (1, 4)));
        }));
        var corte = CorteDe(relatorio, 20);

        Assert.Contains(relatorio.Mira.Armas, a => a.Arma == "Phantom");
        Assert.Equal(["Vandal"], corte.Mira.Armas.Select(a => a.Arma));
        Assert.Equal("Sem HS% de Phantom: faltam partidas. São precisas 10 com kill de cada arma.", corte.Mira.Faltam);

        Assert.All(corte.MelhorArma.Armas, a => Assert.Null(a.Taxa));
        Assert.StartsWith("Com menos de 100 duelos", corte.MelhorArma.Frase);
        Assert.Equal(corte.MelhorArma.Armas.Sum(a => a.Duelos), corte.Amostra.Rounds - 20);
    }

    [Fact]
    public void Mapas_com_poucas_partidas_no_corte_nao_tem_melhor_nem_pior()
    {
        // Ganha tudo no Bind e perde tudo no Haven, mas nas últimas vinte só jogou três no Bind
        var relatorio = Relatar(PorDia(60, _ => 100, (p, i) => i < 40 ? i % 2 == 0 ? NoBind(p) : NoHaven(p) : i < 43 ? NoBind(p) : NoHaven(p)));
        var corte = CorteDe(relatorio, 20);

        Assert.Equal(("Bind", "Haven", null), (relatorio.Mapas.Melhor, relatorio.Mapas.Pior, relatorio.Mapas.Faltam));
        Assert.Equal((null, null), (corte.Mapas.Melhor, corte.Mapas.Pior));
        Assert.Contains("faltam partidas: são precisas 10", corte.Mapas.Faltam);

        static PartidaFabricada NoBind(PartidaFabricada p) => p.No("Bind").VencidaPor(Time.Red);
        static PartidaFabricada NoHaven(PartidaFabricada p) => p.No("Haven").VencidaPor(Time.Blue);
    }

    [Fact]
    public void Mapas_empatados_no_corte_nao_sao_falta_de_partidas()
    {
        // Antes ganhava no Bind e perdia no Haven; nas últimas vinte, dez em cada um, ganhou todas
        var relatorio = Relatar(PorDia(60, _ => 100, (p, i) => i % 2 == 0
            ? p.No("Bind").VencidaPor(Time.Red)
            : p.No("Haven").VencidaPor(i < 40 ? Time.Blue : Time.Red)));

        Assert.Equal(("Bind", "Haven"), (relatorio.Mapas.Melhor, relatorio.Mapas.Pior));
        Assert.Equal((null, null, null), Resumir(CorteDe(relatorio, 20).Mapas));
    }

    [Fact]
    public void Mapas_que_ja_empatam_em_todas_nao_pedem_mais_partidas_no_corte()
    {
        var relatorio = Relatar(PorDia(60, _ => 100, (p, i) => p.No(i % 2 == 0 ? "Bind" : "Haven").VencidaPor(Time.Red)));
        var soUmMapa = Relatar(PorDia(60, _ => 100, (p, i) => p.No(i < 40 && i % 2 == 0 ? "Bind" : "Haven").VencidaPor(Time.Red)));

        Assert.All([relatorio, soUmMapa], r => Assert.Equal((null, null, null), Resumir(r.Mapas)));
        Assert.All([relatorio, soUmMapa], r => Assert.Equal((null, null, null), Resumir(CorteDe(r, 20).Mapas)));
    }

    [Fact]
    public void Numero_sem_amostra_no_corte_e_nomeado()
    {
        var relatorio = Relatorios.De(semente: 1, partidas: 200);
        var corte = CorteDe(relatorio, 20);

        Assert.Null(corte.NumerosQueFaltam);
        Assert.Null(Numeros.QueFaltam(corte.Numeros, relatorio.Numeros));
        Assert.Equal(
            "Faltam partidas para dizer: FB por partida, FD por partida e Trades feitos.",
            Numeros.QueFaltam([.. corte.Numeros.Take(5)], relatorio.Numeros));
    }

    [Fact]
    public void Os_conselhos_sao_os_mesmos_e_a_nota_diz_isso()
    {
        // O corte não tem onde pôr conselho: os do relatório são os únicos que existem
        Assert.NotEmpty(Frio.Consertar);
        Assert.DoesNotContain(typeof(Corte).GetProperties(), p => p.PropertyType == typeof(IReadOnlyList<Ponto>));
        Assert.Equal(
            "O filtro de partidas vale para os números, as armas e os mapas. Os conselhos usam sempre todas as suas partidas.", Frio.Filtro.Nota);
        Assert.All(Frio.Numeros, n => Assert.Null(n.Sempre));
    }

    private static (string? Melhor, string? Pior, string? Faltam) Resumir(Mapas mapas) => (mapas.Melhor, mapas.Pior, mapas.Faltam);

    private static Relatorio Relatar(Historico historico) => Conselheiro.Relatar(historico, TimeZoneInfo.Utc);

    private static Corte CorteDe(Relatorio relatorio, int quantas) => relatorio.Filtro.Cortes.Single(c => c.Partidas == quantas);

    private static Numero Adr(Corte corte) => corte.Numeros.Single(n => n.Id == "adr");
}
