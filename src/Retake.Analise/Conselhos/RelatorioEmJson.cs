using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;

namespace Retake.Analise.Conselhos;

/// <summary>Escreve o relatório no JSON que as telas leem: camelCase, datas ISO com fuso e números crus.</summary>
public static class RelatorioEmJson
{
    private static readonly JsonSerializerOptions Opcoes = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        // Sem isto, todo acento vira \u00e7. O escape de HTML continua
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase), new MargemEmLista() },
    };

    public static string Escrever(Relatorio relatorio) => JsonSerializer.Serialize(relatorio, Opcoes);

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
