using System.Text.Json;
using System.Text.RegularExpressions;

namespace Retake.Testes.Conselhos;

/// <summary>
/// O <c>contrato.ts</c> que as telas usam, lido do próprio arquivo. Entende só o pedaço de TypeScript que há nele:
/// interfaces, uniões de textos, pares, listas, objetos no meio e "ou nulo".
/// </summary>
internal sealed partial class Contrato
{
    private readonly Dictionary<string, Tipo> _tipos = [];
    private readonly string[] _pedacos;
    private int _posicao;

    private Contrato(string texto)
    {
        _pedacos = [.. Pedaco().Matches(Comentario().Replace(texto, "")).Select(m => m.Value)];
        while (_posicao < _pedacos.Length)
            LerDeclaracao();
    }

    private abstract record Tipo;

    private sealed record Simples(string Nome) : Tipo;

    private sealed record Texto(string Valor) : Tipo;

    private sealed record Lista(Tipo Item) : Tipo;

    private sealed record Par(IReadOnlyList<Tipo> Itens) : Tipo;

    private sealed record Uniao(IReadOnlyList<Tipo> Opcoes) : Tipo;

    private sealed record Objeto(IReadOnlyDictionary<string, Tipo> Campos) : Tipo;

    public static Contrato Ler()
    {
        using var arquivo = typeof(Contrato).Assembly.GetManifestResourceStream("contrato.ts")!;
        using var leitor = new StreamReader(arquivo);
        return new Contrato(leitor.ReadToEnd());
    }

    /// <returns>O que não bate, com o caminho de cada campo. Vazio quando o JSON cumpre o contrato.</returns>
    public IReadOnlyList<string> Conferir(string interfaceDoContrato, string json)
    {
        using var documento = JsonDocument.Parse(json);
        return [.. Erros(new Simples(interfaceDoContrato), documento.RootElement, interfaceDoContrato)];
    }

    private IEnumerable<string> Erros(Tipo tipo, JsonElement valor, string onde) => tipo switch
    {
        Simples("string") => SeNao(valor.ValueKind == JsonValueKind.String, $"{onde} devia ser texto"),
        Simples("number") => SeNao(valor.ValueKind == JsonValueKind.Number, $"{onde} devia ser número"),
        Simples("boolean") => SeNao(valor.ValueKind is JsonValueKind.True or JsonValueKind.False, $"{onde} devia ser sim ou não"),
        Simples("null") => SeNao(valor.ValueKind == JsonValueKind.Null, $"{onde} devia ser nulo"),
        Simples(var nome) when int.TryParse(nome, out var numero) =>
            SeNao(valor.ValueKind == JsonValueKind.Number && valor.GetInt32() == numero, $"{onde} devia ser {numero}"),
        Simples(var nome) => Erros(_tipos[nome], valor, onde),
        Texto(var texto) => SeNao(valor.ValueKind == JsonValueKind.String && valor.GetString() == texto, $"{onde} devia ser '{texto}'"),
        Uniao(var opcoes) => ErrosDaUniao(opcoes, valor, onde),
        Lista(var item) => valor.ValueKind != JsonValueKind.Array
            ? [$"{onde} devia ser lista"]
            : valor.EnumerateArray().SelectMany((v, i) => Erros(item, v, $"{onde}[{i}]")),
        Par(var itens) => valor.ValueKind != JsonValueKind.Array || valor.GetArrayLength() != itens.Count
            ? [$"{onde} devia ter {itens.Count} valores"]
            : valor.EnumerateArray().SelectMany((v, i) => Erros(itens[i], v, $"{onde}[{i}]")),
        Objeto(var campos) => ErrosDoObjeto(campos, valor, onde),
        _ => throw new InvalidOperationException($"Tipo desconhecido: {tipo}"),
    };

    private string[] ErrosDaUniao(IReadOnlyList<Tipo> opcoes, JsonElement valor, string onde)
    {
        var porOpcao = opcoes.Select(o => Erros(o, valor, onde).ToArray()).ToArray();
        return porOpcao.Any(e => e.Length == 0) ? []
            // Um objeto quase certo explica melhor o erro do que "devia ser nulo"
            : valor.ValueKind == JsonValueKind.Object ? porOpcao.MaxBy(e => e.Length)!
            : [$"{onde} não é nenhuma das opções: {valor}"];
    }

    private IEnumerable<string> ErrosDoObjeto(IReadOnlyDictionary<string, Tipo> campos, JsonElement valor, string onde)
    {
        if (valor.ValueKind != JsonValueKind.Object)
            return [$"{onde} devia ser objeto"];

        var presentes = valor.EnumerateObject().ToDictionary(p => p.Name, p => p.Value);
        return
        [
            .. campos.Keys.Except(presentes.Keys).Select(c => $"falta {onde}.{c}"),
            .. presentes.Keys.Except(campos.Keys).Select(c => $"sobra {onde}.{c}"),
            .. campos.Where(c => presentes.ContainsKey(c.Key)).SelectMany(c => Erros(c.Value, presentes[c.Key], $"{onde}.{c.Key}")),
        ];
    }

    private static string[] SeNao(bool certo, string erro) => certo ? [] : [erro];

    private void LerDeclaracao()
    {
        Pular("export");
        var especie = Proximo();
        var nome = Proximo();
        if (especie == "type")
            Pular("=");

        _tipos[nome] = LerTipo();
        if (especie == "type")
            Pular(";");
    }

    private Tipo LerTipo()
    {
        // Uma união em várias linhas começa pela barra
        if (Atual == "|")
            Pular("|");

        var opcoes = new List<Tipo> { LerSemUniao() };
        while (Atual == "|")
        {
            Pular("|");
            opcoes.Add(LerSemUniao());
        }

        return opcoes is [var unica] ? unica : new Uniao(opcoes);
    }

    private Tipo LerSemUniao()
    {
        var pedaco = Proximo();
        Tipo tipo = pedaco switch
        {
            "{" => LerObjeto(),
            "[" => LerPar(),
            _ when pedaco[0] == '\'' => new Texto(pedaco.Trim('\'')),
            _ => new Simples(pedaco),
        };

        while (Atual == "[" && _pedacos[_posicao + 1] == "]")
        {
            _posicao += 2;
            tipo = new Lista(tipo);
        }

        return tipo;
    }

    private Objeto LerObjeto()
    {
        var campos = new Dictionary<string, Tipo>();
        while (Atual != "}")
        {
            var nome = Proximo();
            Pular(":");
            campos[nome] = LerTipo();
            if (Atual == ";")
                Pular(";");
        }

        Pular("}");
        return new Objeto(campos);
    }

    private Par LerPar()
    {
        var itens = new List<Tipo>();
        while (Atual != "]")
        {
            // O nome do item, como em [menor: number, maior: number]
            if (_pedacos[_posicao + 1] == ":")
                _posicao += 2;

            itens.Add(LerTipo());
            if (Atual == ",")
                Pular(",");
        }

        Pular("]");
        return new Par(itens);
    }

    private string? Atual => _posicao < _pedacos.Length ? _pedacos[_posicao] : null;

    private string Proximo() => _pedacos[_posicao++];

    private void Pular(string esperado) => Assert.Equal(esperado, Proximo());

    [GeneratedRegex(@"/\*.*?\*/|//[^\n]*", RegexOptions.Singleline)]
    private static partial Regex Comentario();

    [GeneratedRegex(@"'[^']*'|\w+|[{}\[\]|:;,=]")]
    private static partial Regex Pedaco();
}
