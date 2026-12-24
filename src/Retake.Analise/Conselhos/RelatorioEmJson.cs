using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;

namespace Retake.Analise.Conselhos;

/// <summary>O JSON que as telas leem: camelCase, datas ISO com fuso e números crus.</summary>
public static class RelatorioEmJson
{
    /// <summary>Para quem escreve o relatório, ou a evolução de uma meta, dentro de outro JSON.</summary>
    public static JsonSerializerOptions Opcoes { get; } = Configurar(new JsonSerializerOptions(JsonSerializerDefaults.Web));

    private static readonly JsonSerializerOptions ParaArquivo = new(Opcoes) { WriteIndented = true };

    public static string Escrever(Relatorio relatorio) => JsonSerializer.Serialize(relatorio, ParaArquivo);

    public static JsonSerializerOptions Configurar(JsonSerializerOptions opcoes)
    {
        // Sem isto, todo acento vira \u00e7. O escape de HTML continua
        opcoes.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
        opcoes.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        opcoes.Converters.Add(new MargemEmLista());
        return opcoes;
    }

    /// <summary>No JSON, a margem é o par <c>[menor, maior]</c>.</summary>
    private sealed class MargemEmLista : JsonConverter<Margem>
    {
        public override Margem Read(ref Utf8JsonReader leitor, Type tipo, JsonSerializerOptions opcoes)
        {
            var lados = JsonSerializer.Deserialize<double[]>(ref leitor, opcoes);
            return lados is [var de, var ate] ? new Margem(de, ate) : throw new JsonException("A margem tem dois lados.");
        }

        public override void Write(Utf8JsonWriter escritor, Margem margem, JsonSerializerOptions opcoes)
        {
            escritor.WriteStartArray();
            escritor.WriteNumberValue(margem.De);
            escritor.WriteNumberValue(margem.Ate);
            escritor.WriteEndArray();
        }
    }
}
