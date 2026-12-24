using System.Text.Json;
using Retake.Analise;
using Retake.Analise.Conselhos;

namespace Retake.Testes.Conselhos;

public class AcompanhamentoTestes
{
    private static readonly IReadOnlyList<Partida> Partidas = Simulador.Partidas(1, 260, Relatorios.FrioNaPrimeira);

    private static readonly Historico Antes = Historico.Criar(Partidas.Take(200), Simulador.Eu);

    private static readonly DateTimeOffset Hoje = Partidas[199].Inicio.AddMinutes(1);

    private static MetaAssumida Proposta => new Acompanhamento(Antes)
        .Propor(Conselheiro.Relatar(Antes, TimeZoneInfo.Utc))
        .Single(m => m.PontoId == "primeira-da-sessao");

    private static MetaAssumida Assumida => Proposta with { AssumidaEm = Hoje };

    [Fact]
    public void As_medidas_juntas_dao_o_valor_que_achou_cada_problema()
    {
        var perfil = new Perfil
        {
            QuedaNaPrimeira = 0.8,
            HeadshotsAMenos = 0.12,
            EntradasPerdidas = 0.3,
            HabilidadesAMenos = 0.4,
            IsoladoAMais = 0.3,
            AgenteRuim = "Neon",
            QuedaNoAgente = 0.9,
        };
        var historico = Simulador.Historico(semente: 3, partidas: 200, perfil);
        var acompanhamento = new Acompanhamento(historico);
        var avaliacoes = new Avaliador(new Banca(historico, TimeZoneInfo.Utc)).Avaliar(Candidatos.Para(historico));

        Assert.Equal(4, avaliacoes.Select(a => a.Regua).Distinct().Count());
        Assert.All(avaliacoes, a =>
        {
            var medidas = acompanhamento.Medir(a.Candidato).ToArray();
            Assert.Equal(a.Valor, medidas.Sum(m => m.Soma) / medidas.Sum(m => m.Amostra), 1e-9);
            Assert.Equal(a.Partidas, medidas.Length);
        });
    }

    [Fact]
    public void A_proposta_leva_o_que_a_tela_precisa_quando_o_ponto_sair_do_relatorio()
    {
        var ponto = Conselheiro.Relatar(Antes, TimeZoneInfo.Utc).Consertar.Single(p => p.Id == "primeira-da-sessao");

        Assert.Equal(ponto.Titulo, Proposta.Titulo);
        Assert.Equal(ponto.Meta!.Alvo, Proposta.Alvo);
        Assert.Equal("Saldo da primeira da sessão", Proposta.TituloGrafico);
        Assert.Equal("primeiras partidas da sessão", Proposta.RotuloJanela);
        Assert.Equal(20, Proposta.Antes.Count);
        Assert.Null(Proposta.AssumidaEm);
    }

    [Fact]
    public void Sem_partida_nova_a_meta_ainda_nao_tem_media()
    {
        var evolucao = Acompanhamento.Relatar(new Acompanhamento(Antes).Atualizar(Assumida), TimeZoneInfo.Utc);

        Assert.Null(evolucao.Media);
        Assert.Null(evolucao.Margem);
        Assert.Empty(evolucao.Depois);
        Assert.Equal(20, evolucao.Antes.Count);
        Assert.Equal(SituacaoDaMeta.Poucas, evolucao.Situacao);
        Assert.Equal("Meta assumida. Vale a média das próximas 20 primeiras partidas da sessão.", evolucao.Frase);
    }

    [Fact]
    public void So_partida_que_comecou_depois_da_meta_e_da_situacao_dela_conta()
    {
        var depois = Historico.Criar(Partidas, Simulador.Eu);
        var primeiras = depois.Partidas.Where(p => p.PosicaoNaSessao == 1 && p.Inicio > Hoje).Select(p => p.Inicio).ToArray();

        var meta = new Acompanhamento(depois).Atualizar(Assumida);

        Assert.InRange(primeiras.Length, 5, 19);
        Assert.Equal(primeiras, meta.Depois.Select(m => m.Data));
        var evolucao = Acompanhamento.Relatar(meta, TimeZoneInfo.Utc);
        Assert.NotNull(evolucao.Margem);
        Assert.Equal(meta.Depois.Sum(m => m.Soma) / meta.Depois.Sum(m => m.Amostra), evolucao.Media!.Value, 1e-9);
        Assert.StartsWith($"Com {primeiras.Length} de 20 primeiras partidas da sessão, a média é", evolucao.Frase);
    }

    [Fact]
    public void Medida_de_partida_que_saiu_do_historico_continua_valendo()
    {
        var velha = new Medida(Hoje.AddMinutes(1), 10, 20);
        var recentes = Historico.Criar(Partidas.Skip(215), Simulador.Eu);

        // A mais antiga só parece a primeira da sessão: o histórico foi cortado ali
        var esperadas = recentes.Partidas.Skip(1).Count(p => p.PosicaoNaSessao == 1);

        var meta = new Acompanhamento(recentes).Atualizar(Assumida with { Depois = [velha] });

        Assert.Equal(velha, meta.Depois[0]);
        Assert.Equal(1 + esperadas, meta.Depois.Count);
        Assert.Equal(meta.Depois, new Acompanhamento(recentes).Atualizar(meta).Depois);
    }

    [Fact]
    public void Agente_que_quase_nao_aparece_mais_ainda_e_medido()
    {
        var partidas = Partidas.Take(30).ToArray();
        var historico = Historico.Criar(partidas, Simulador.Eu);
        var agente = historico.Partidas.CountBy(p => p.Agente!).First(a => a.Value < Banca.MinimoDePartidas);
        var meta = Assumida with { PontoId = $"agente-{agente.Key.ToLowerInvariant()}", AssumidaEm = DateTimeOffset.MinValue };

        Assert.Equal(agente.Value, new Acompanhamento(historico).Atualizar(meta).Depois.Count);
    }

    [Theory]
    [InlineData(true, 2.0, SituacaoDaMeta.Bateu)]
    [InlineData(true, 1.96, SituacaoDaMeta.Bateu)]
    [InlineData(true, 1.94, SituacaoDaMeta.NaoBateu)]
    [InlineData(false, 2.04, SituacaoDaMeta.Bateu)]
    [InlineData(false, 2.06, SituacaoDaMeta.NaoBateu)]
    public void Com_a_janela_cheia_o_veredito_segue_o_numero_da_tela(bool maiorEMelhor, double media, SituacaoDaMeta esperada)
    {
        var meta = Com(20, _ => media) with { Alvo = 2, MaiorEMelhor = maiorEMelhor };

        var evolucao = Acompanhamento.Relatar(meta, TimeZoneInfo.Utc);

        Assert.Equal(esperada, evolucao.Situacao);
        Assert.Contains(maiorEMelhor ? "acima de 2,0" : "abaixo de 2,0", evolucao.Frase);
    }

    [Fact]
    public void Passar_da_janela_nao_muda_o_veredito()
    {
        var depois = Historico.Criar(Partidas, Simulador.Eu);

        var meta = new Acompanhamento(depois).Atualizar(Assumida with { AssumidaEm = Partidas[0].Inicio });

        Assert.Equal(20, meta.Depois.Count);
        Assert.Equal(depois.Partidas.Where(p => p.PosicaoNaSessao == 1).Skip(1).First().Inicio, meta.Depois[0].Data);
    }

    [Fact]
    public void Com_menos_de_cinco_medidas_nao_ha_margem_nem_na_frase()
    {
        var evolucao = Acompanhamento.Relatar(Com(4, i => i), TimeZoneInfo.Utc);

        Assert.Null(evolucao.Margem);
        Assert.EndsWith("ainda é pouco.", Acompanhamento.Relatar(Com(4, _ => 50), TimeZoneInfo.Utc).Frase);
        Assert.EndsWith("é cedo para dizer.", Acompanhamento.Relatar(Com(4, _ => -50), TimeZoneInfo.Utc).Frase);
    }

    [Fact]
    public void Cumpre_o_contrato_e_escreve_a_data_no_fuso_de_quem_joga()
    {
        var brasil = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        var contrato = Contrato.Ler();

        foreach (var meta in (MetaAssumida[])[Assumida, Com(3, i => i), Com(20, i => i)])
        {
            var json = JsonSerializer.Serialize(Acompanhamento.Relatar(meta, brasil), RelatorioEmJson.Opcoes);
            Assert.Empty(contrato.Conferir("Evolucao", json));
            Assert.Contains("-03:00", json);
        }
    }

    [Fact]
    public void Sem_partida_nenhuma_fica_como_estava()
    {
        var vazio = Historico.Criar([], Simulador.Eu);

        Assert.Equal(Assumida.PontoId, new Acompanhamento(vazio).Atualizar(Assumida).PontoId);
    }

    private static MetaAssumida Com(int medidas, Func<int, double> valor) => Assumida with
    {
        Depois = [.. Enumerable.Range(0, medidas).Select(i => new Medida(Hoje.AddDays(i + 1), valor(i) * 20, 20))],
    };

    [Theory]
    [InlineData(8)]
    [InlineData(30)]
    public void Com_o_historico_andando_so_a_primeira_de_verdade_conta_e_a_janela_cheia_nao_muda(int partidasPorAnalise)
    {
        var todas = Simulador.Partidas(1, 520, Relatorios.FrioNaPrimeira);
        var primeiras = Historico.Criar(todas, Simulador.Eu).Partidas
            .Where(p => p.PosicaoNaSessao == 1 && p.Inicio > todas[199].Inicio)
            .Select(p => p.Inicio)
            .Take(20);
        var meta = Assumida with { AssumidaEm = todas[199].Inicio };
        MetaAssumida? cheia = null;

        for (var fim = 200; fim <= todas.Count; fim += partidasPorAnalise)
        {
            meta = new Acompanhamento(Historico.Criar(todas.Skip(fim - 200).Take(200), Simulador.Eu)).Atualizar(meta);
            if (meta.Depois.Count == meta.Janela)
                cheia ??= meta;
        }

        Assert.Equal(primeiras, meta.Depois.Select(m => m.Data));
        Assert.Equal(cheia!.Depois, meta.Depois);
    }
}
