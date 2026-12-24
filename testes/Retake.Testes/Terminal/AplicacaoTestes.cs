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
        Assert.Equal(0, Executar(Partidas, "--conta", Conta));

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
            [Partidas],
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

        Assert.Equal(0, Executar(Partidas, "--conta", Conta));

        Assert.StartsWith("6 partidas", _saida.ToString());
        Assert.Contains("quebrada.json ficou de fora", _erros.ToString());
    }

    [Fact]
    public void Arquivo_preso_por_outro_programa_fica_de_fora_com_aviso()
    {
        Gravar("presa.json", "{}");
        using var preso = new FileStream(
            Path.Combine(Partidas, "presa.json"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        Assert.Equal(0, Executar(Partidas, "--conta", Conta));

        Assert.StartsWith("6 partidas", _saida.ToString());
        Assert.Contains("presa.json ficou de fora", _erros.ToString());
    }

    [Fact]
    public void Aceita_conta_gravada_com_BOM_como_faz_o_PowerShell()
    {
        File.WriteAllText(Conta, File.ReadAllText(Conta), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        Assert.Equal(0, Executar(Partidas, "--conta", Conta));
    }

    [Fact]
    public void Datas_saem_no_fuso_de_quem_joga()
    {
        // 21h30 do dia 9 no Brasil
        Gravar("noite.json", PartidaEmJson.Nova("noite", "2026-01-10T00:30:00.000Z").ToJsonString());

        Executar(Partidas, "--conta", Conta);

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

        Executar(Partidas, "--conta", Conta);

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

    public static TheoryData<string[], string> UsosErrados => new()
    {
        { [], "Falta a pasta" },
        { ["PASTA"], "Falta dizer quem é o jogador" },
        { ["pasta-que-nao-existe", "--conta", "CONTA"], "não existe" },
        { ["PASTA", "--conta", "conta-que-nao-existe.json"], "Não deu para abrir" },
        { ["PASTA", "--conta"], "Falta o valor de --conta" },
        { ["PASTA", "--conta", ""], "Falta o valor de --conta" },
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

        Assert.Equal(1, Executar(Partidas, "--conta", Conta));
        Assert.Contains("Nenhuma partida ranked", _erros.ToString());
    }

    private int Executar(params string[] args) =>
        Aplicacao.Executar(args, _ => null, Brasil, _saida, _erros);

    private void Gravar(string nome, string conteudo) => File.WriteAllText(Path.Combine(Partidas, nome), conteudo);
}
