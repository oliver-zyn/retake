using System.Text;
using System.Text.Json.Nodes;
using Retake.Terminal;
using Retake.Testes.HenrikDev;

namespace Retake.Testes.Terminal;

public sealed class AplicacaoTestes : IDisposable
{
    private static readonly TimeZoneInfo Brasil = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    private readonly DirectoryInfo _pasta = Directory.CreateTempSubdirectory("retake-testes-");
    private readonly StringWriter _saida = new();
    private readonly StringWriter _erros = new();

    private string Partidas => _pasta.CreateSubdirectory("partidas").FullName;

    private string Conta => Path.Combine(_pasta.FullName, "conta.json");

    public AplicacaoTestes()
    {
        for (var i = 0; i < 6; i++)
            Gravar($"{i}.json", PartidaEmJson.Nova($"p{i}", $"2026-01-1{i}T20:00:00.000Z").ToJsonString());

        File.WriteAllText(Conta, $$"""{ "puuid": "{{PartidaEmJson.Puuids[0]}}" }""");
    }

    public void Dispose()
    {
        _pasta.Delete(recursive: true);
        _saida.Dispose();
        _erros.Dispose();
    }

    [Fact]
    public void Imprime_metricas_e_recortes_nas_tres_reguas()
    {
        Assert.Equal(0, Executar(Partidas, "--conta", Conta, "--tabelas"));

        Assert.StartsWith("6 partidas, 12 rounds, de 10/01/2026 a 15/01/2026. 6 vitórias.", _saida.ToString());
        Assert.Matches(@"(?m)^ADR +140,0 +12 +140,0 +0,0 \[0,0; 0,0\]", _saida.ToString());
        Assert.Matches(@"(?m)^Métrica +valor +amostra +partida +agente +resto", _saida.ToString());
        Assert.Contains("Saldo, por recorte", _saida.ToString());
        Assert.Contains("Haven, ataque", _saida.ToString());
        Assert.Empty(_erros.ToString());
    }

    [Fact]
    public void Nao_mostra_puuid_nem_nick_de_ninguem()
    {
        Gravar("quebrada.json", "{ \"players\": \"puuid-inventado-0\" }");

        Executar(Partidas, "--conta", Conta, "--recortes", "todas");

        Assert.DoesNotContain("inventado", _saida.ToString() + _erros);
    }

    [Fact]
    public void Aceita_o_puuid_por_variavel_de_ambiente()
    {
        var codigo = Aplicacao.Executar(
            [Partidas, "--tabelas"],
            nome => nome == "RETAKE_PUUID" ? PartidaEmJson.Puuids[0] : null,
            TimeZoneInfo.Utc,
            _saida,
            _erros);

        Assert.Equal(0, codigo);
    }

    [Fact]
    public void Arquivo_quebrado_fica_de_fora_com_aviso()
    {
        Gravar("quebrada.json", "{");

        Assert.Equal(0, Executar(Partidas, "--conta", Conta, "--tabelas"));

        Assert.StartsWith("6 partidas", _saida.ToString());
        Assert.Contains("quebrada.json ficou de fora", _erros.ToString());
    }

    [Fact]
    public void Partida_que_perde_rounds_fica_de_fora_do_total_com_aviso()
    {
        var semVencedor = PartidaEmJson.Nova("torta", "2026-01-20T20:00:00.000Z");
        semVencedor["rounds"]![0]!["winning_team"] = null;
        Gravar("torta.json", semVencedor.ToJsonString());
        Gravar("vazia.json", PartidaEmJson.Nova("vazia", "2026-01-21T20:00:00.000Z").ComRounds().ToJsonString());

        Assert.Equal(0, Executar(Partidas, "--conta", Conta, "--tabelas"));

        Assert.StartsWith("6 partidas, 12 rounds", _saida.ToString());
        Assert.Contains("torta.json ficou de fora. Só deu para ler 1 dos 2 rounds.", _erros.ToString());
        Assert.Contains("vazia.json ficou de fora. Nenhum round foi jogado.", _erros.ToString());
    }

    [Fact]
    public void Partida_antiga_sem_o_campo_do_lado_conta_todos_os_rounds()
    {
        var antiga = PartidaEmJson.Nova("antiga", "2026-01-20T20:00:00.000Z");
        foreach (var round in antiga["rounds"]!.AsArray())
            round!["winning_team_role"] = null;
        Gravar("antiga.json", antiga.ToJsonString());

        Assert.Equal(0, Executar(Partidas, "--conta", Conta, "--tabelas"));

        Assert.StartsWith("7 partidas, 14 rounds", _saida.ToString());
        Assert.Empty(_erros.ToString());
    }

    [Fact]
    public void Arquivo_preso_por_outro_programa_fica_de_fora_com_aviso()
    {
        Gravar("presa.json", "{}");
        using var preso = new FileStream(
            Path.Combine(Partidas, "presa.json"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        Assert.Equal(0, Executar(Partidas, "--conta", Conta, "--tabelas"));

        Assert.StartsWith("6 partidas", _saida.ToString());
        Assert.Contains("presa.json ficou de fora", _erros.ToString());
    }

    [Fact]
    public void Aceita_conta_gravada_com_BOM_como_faz_o_PowerShell()
    {
        File.WriteAllText(Conta, File.ReadAllText(Conta), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        Assert.Equal(0, Executar(Partidas, "--conta", Conta, "--tabelas"));
    }

    [Fact]
    public void Datas_saem_no_fuso_de_quem_joga()
    {
        // 21h30 do dia 9 no Brasil
        Gravar("noite.json", PartidaEmJson.Nova("noite", "2026-01-10T00:30:00.000Z").ToJsonString());

        Executar(Partidas, "--conta", Conta, "--tabelas");

        Assert.StartsWith("7 partidas, 14 rounds, de 09/01/2026 a 15/01/2026.", _saida.ToString());
    }

    [Fact]
    public void Asterisco_marca_so_a_margem_que_nao_passa_pelo_zero()
    {
        for (var i = 0; i < 6; i++)
        {
            var json = PartidaEmJson.Nova($"p{i}", $"2026-01-1{i}T20:00:00.000Z");
            foreach (var round in json["rounds"]!.AsArray())
                round!["stats"]![0]!["damage_events"]!.AsArray().Add(new JsonObject { ["damage"] = 50 });

            Gravar($"{i}.json", json.ToJsonString());
        }

        Executar(Partidas, "--conta", Conta, "--tabelas");

        Assert.Matches(@"(?m)^ADR +190,0 +12 +140,0 +\+50,0 \[\+50,0; \+50,0\]\*", _saida.ToString());
        Assert.Matches(@"(?m)^HS% +0,250 +48 +0,250 +0,000 \[0,000; 0,000\] ", _saida.ToString());
    }

    [Fact]
    public void Abre_por_recorte_a_metrica_pedida()
    {
        Assert.Equal(0, Executar(Partidas, "--conta", Conta, "--recortes", "trade f"));

        Assert.Contains("Trade feito (aliado a até 20 m), por recorte", _saida.ToString());
        Assert.DoesNotContain("Saldo, por recorte", _saida.ToString());
    }

    [Fact]
    public void Sem_opcao_nenhuma_imprime_o_relatorio()
    {
        GravarPartidas(20);

        Assert.Equal(0, Executar(Partidas, "--conta", Conta));

        Assert.StartsWith("20 partidas ranked, 40 rounds, 20 vitórias. De 10/01/2026 a 29/01/2026. Ascendant 2.", _saida.ToString());
        Assert.Contains("Faltam 80 partidas para os conselhos", _saida.ToString());
        Assert.DoesNotContain("CONSERTE PRIMEIRO", _saida.ToString());
        Assert.Matches(@"(?m)^ACS +250 +250", _saida.ToString());
        Assert.Contains("Dos tiros que acertaram quem você matou com a arma, quantos foram na cabeça.", _saida.ToString());
        Assert.Matches(@"(?m)^Phantom +50,0% +25,0% .* 40 kills", _saida.ToString());
        Assert.Matches(@"(?m)^Haven +20V +0D", _saida.ToString());
    }

    [Fact]
    public void Com_json_grava_tambem_o_relatorio_no_arquivo()
    {
        GravarPartidas(20);
        var arquivo = Path.Combine(_pasta.FullName, "relatorio.json");
        File.WriteAllText(arquivo, "um relatório antigo");

        Assert.Equal(0, Executar(Partidas, "--conta", Conta, "--json", arquivo));

        var json = JsonNode.Parse(File.ReadAllText(arquivo))!;
        Assert.Equal((3, "numeros"), (json["versao"]!.GetValue<int>(), json["fase"]!.GetValue<string>()));
        Assert.Contains("NÚMEROS", _saida.ToString());
        Assert.False(File.Exists(arquivo + ".tmp"));
    }

    [Fact]
    public void Com_ultimas_os_numeros_sao_so_delas()
    {
        GravarPartidas(30);

        Assert.Equal(0, Executar(Partidas, "--conta", Conta, "--ultimas", "20"));

        Assert.StartsWith("30 partidas ranked, 60 rounds", _saida.ToString());
        Assert.Contains("ÚLTIMAS 20 PARTIDAS", _saida.ToString());
        Assert.Contains("20 partidas ranked, 40 rounds, 20 vitórias. De 20/01/2026 a 08/02/2026.", _saida.ToString());
        Assert.Matches(@"(?m)^Haven +20V +0D", _saida.ToString());
    }

    [Theory]
    [InlineData("50", "Com 30 partidas, --ultimas pode ser 20.")]
    [InlineData("30", "Com 30 partidas, --ultimas pode ser 20.")]
    [InlineData("-5", "O valor de --ultimas é um número de partidas.")]
    [InlineData("vinte", "O valor de --ultimas é um número de partidas.")]
    public void Ultimas_que_nao_existem_sao_erro_e_dizem_quais_ha(string quantas, string esperado)
    {
        GravarPartidas(30);
        var arquivo = Path.Combine(_pasta.FullName, "relatorio.json");

        Assert.Equal(1, Executar(Partidas, "--conta", Conta, "--json", arquivo, "--ultimas", quantas));

        Assert.StartsWith(esperado, _erros.ToString());
        Assert.Empty(_saida.ToString());
        Assert.False(File.Exists(arquivo));
    }

    [Fact]
    public void Ultimas_com_as_tabelas_e_erro()
    {
        GravarPartidas(30);

        Assert.Equal(1, Executar(Partidas, "--conta", Conta, "--tabelas", "--ultimas", "20"));

        Assert.StartsWith("--ultimas vale para o relatório, não para as tabelas.", _erros.ToString());
    }

    [Fact]
    public void Menos_de_vinte_partidas_e_erro_e_nao_grava_nada()
    {
        GravarPartidas(19);
        var arquivo = Path.Combine(_pasta.FullName, "relatorio.json");

        Assert.Equal(1, Executar(Partidas, "--conta", Conta, "--json", arquivo));

        Assert.Equal("Há 19 partidas ranked. O relatório precisa de pelo menos 20.", _erros.ToString().Trim());
        Assert.Empty(_saida.ToString());
        Assert.False(File.Exists(arquivo));
    }

    [Fact]
    public void Json_que_nao_da_para_gravar_e_erro()
    {
        GravarPartidas(20);

        Assert.Equal(1, Executar(Partidas, "--conta", Conta, "--json", Path.Combine(_pasta.FullName, "nao-existe", "r.json")));

        Assert.Contains("Não deu para gravar", _erros.ToString());
    }

    [Fact]
    public void Json_num_caminho_que_o_sistema_recusa_e_erro_e_nao_derruba()
    {
        // Uma pasta no lugar do arquivo temporário falha em qualquer sistema, como um nome inválido no Windows
        GravarPartidas(20);
        var arquivo = Path.Combine(_pasta.FullName, "r.json");
        Directory.CreateDirectory(arquivo + ".tmp");

        Assert.Equal(1, Executar(Partidas, "--conta", Conta, "--json", arquivo));

        Assert.Contains("Não deu para gravar", _erros.ToString());
        Assert.False(File.Exists(arquivo));
    }

    [Fact]
    public void Relatorio_nao_leva_puuid_nick_nem_tag_de_ninguem()
    {
        GravarPartidas(20);
        var arquivo = Path.Combine(_pasta.FullName, "relatorio.json");

        Executar(Partidas, "--conta", Conta, "--json", arquivo);

        Assert.DoesNotContain("inventado", _saida.ToString() + _erros + File.ReadAllText(arquivo));
    }

    public static TheoryData<string[], string> UsosErrados => new()
    {
        { [], "Falta a pasta" },
        { ["PASTA"], "Falta dizer quem é o jogador" },
        { ["pasta-que-nao-existe", "--conta", "CONTA"], "não existe" },
        { ["PASTA", "--conta", "conta-que-nao-existe.json"], "Não deu para abrir" },
        { ["PASTA", "--conta"], "Falta o valor de --conta" },
        { ["PASTA", "--conta", ""], "Falta o valor de --conta" },
        { ["PASTA", "--conta", "CONTA", "--json"], "Falta o valor de --json" },
        { ["PASTA", "--conta", "CONTA", "--recortes", "sorte"], "Métrica desconhecida" },
        { ["PASTA", "outra"], "a mais ou desconhecido" },
    };

    [Theory]
    [MemberData(nameof(UsosErrados))]
    public void Uso_errado_explica_o_motivo_e_sai_com_erro(string[] args, string motivo)
    {
        var codigo = Executar([.. args.Select(a => a switch { "PASTA" => Partidas, "CONTA" => Conta, _ => a })]);

        Assert.Equal(1, codigo);
        Assert.Contains(motivo, _erros.ToString());
        Assert.Contains("Uso:", _erros.ToString());
    }

    [Fact]
    public void Jogador_que_nao_esta_nas_partidas_e_erro()
    {
        File.WriteAllText(Conta, """{ "puuid": "outra-pessoa" }""");

        Assert.Equal(1, Executar(Partidas, "--conta", Conta, "--tabelas"));
        Assert.Contains("Nenhuma partida ranked", _erros.ToString());
    }

    private int Executar(params string[] args) =>
        Aplicacao.Executar(args, _ => null, Brasil, _saida, _erros);

    private void GravarPartidas(int quantas)
    {
        for (var i = 0; i < quantas; i++)
        {
            // Um duelo para cada lado, para haver mira dele e dos outros
            var partida = PartidaEmJson.Nova($"p{i}", $"{new DateTime(2026, 1, 10).AddDays(i):yyyy-MM-dd}T20:00:00.000Z");
            partida["kills"]!.AsArray().Add(PartidaEmJson.Kill(1, autor: 6, vitima: 0));
            foreach (var (jogador, tiros) in ((int, JsonObject)[])[(0, PartidaEmJson.Tiros(5, 1, 1)), (6, PartidaEmJson.Tiros(0, 1, 3))])
                partida["rounds"]![1]!["stats"]![jogador]!["damage_events"]!.AsArray().Add(tiros);

            Gravar($"{i}.json", partida.ToJsonString());
        }
    }

    private void Gravar(string nome, string conteudo) => File.WriteAllText(Path.Combine(Partidas, nome), conteudo);
}
