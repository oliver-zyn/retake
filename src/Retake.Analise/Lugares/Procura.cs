using Retake.Analise.Conselhos;

namespace Retake.Analise.Lugares;

/// <summary>Um lugar em que o jogador morre fora do normal.</summary>
/// <param name="Lugar">Onde.</param>
/// <param name="Medida">Em quê.</param>
/// <param name="Jogador">A taxa dele.</param>
/// <param name="Outros">A dos desconhecidos no mesmo lugar e lado.</param>
/// <param name="Chance">De a procura inteira achar algo assim por sorte.</param>
/// <param name="Certeza">Alta ou média: abaixo disso, o lugar não aparece.</param>
/// <param name="Faltas">O que não fechou. Vazio na certeza alta.</param>
internal sealed record Achado(
    Lugar Lugar, Medida Medida, Razao Jogador, Razao Outros, double Chance, Certeza Certeza, IReadOnlyList<string> Faltas);

/// <summary>
/// Procura os lugares em que o jogador morre mais do que se espera dele. O esperado é a taxa dos desconhecidos ali vezes o quanto
/// ele morre mais, ou menos, que eles no jogo todo: quem morre mais em tudo não ganha um lugar por isso.
/// </summary>
internal sealed class Procura
{
    private const double ChanceAceita = 0.05;

    /// <summary>
    /// O maior teto em que, nos históricos simulados sem lugar ruim, no máximo 5 em 100 mostram algum. Com 0,10 passa disso.
    /// </summary>
    private const double ChanceTolerada = 0.07;

    /// <summary>Abaixo desta parte da diferença, o que sobrou já não é o mesmo achado.</summary>
    private const double ParteQueTemDeSobrar = 1 / 3.0;

    /// <summary>Com menos casos esperados que isto, uma morte a mais ou a menos muda tudo.</summary>
    private const double MinimoDeCasosEsperados = 5;

    private const int MinimoDosOutros = 20;

    private readonly IReadOnlyList<PartidaDoHistorico> _partidas;
    private readonly Contagem _contagem;

    /// <summary>O que os desconhecidos somam em cada conta.</summary>
    private readonly Razao[] _desconhecidos;

    public Procura(IReadOnlyList<PartidaDoHistorico> partidas, Contagem contagem)
    {
        _partidas = partidas;
        _contagem = contagem;
        _desconhecidos = new Razao[contagem.Quantas];
        for (var i = 0; i < partidas.Count; i++)
        {
            for (var jogador = 0; jogador < partidas[i].Dados.Jogadores.Count; jogador++)
            {
                if (partidas[i].EDesconhecido(jogador))
                    Somar(_desconhecidos, i, jogador);
            }
        }
    }

    /// <summary>Do menos provável de ser sorte para o mais. Cada lugar aparece uma vez, na medida que mais se destaca.</summary>
    public IReadOnlyList<Achado> Achar()
    {
        if (_contagem.Quantas == 0)
            return [];

        var dele = new Razao[_contagem.Quantas];
        var partidas = new int[dele.Length];
        for (var i = 0; i < _partidas.Count; i++)
        {
            Somar(dele, i, _partidas[i].Lugar);
            var contas = _contagem.De(i, _partidas[i].Lugar, out var comeco);
            for (var c = 0; c < contas.Length; c++)
                partidas[comeco + c] += contas[c].Amostra > 0 ? 1 : 0;
        }

        var niveis = Niveis(dele, _desconhecidos);
        var testes = new Sorte?[dele.Length];
        for (var i = 0; i < testes.Length; i++)
        {
            var (outros, nivel) = (_desconhecidos[i], niveis[i % niveis.Length]);
            if (partidas[i] >= Banca.MinimoDePartidas
                && outros.Amostra >= MinimoDosOutros
                && Math.Min(1, outros.Valor * nivel) * dele[i].Amostra >= MinimoDeCasosEsperados)
            {
                testes[i] = new Sorte(dele[i], outros with { Soma = Math.Min(outros.Amostra, outros.Soma * nivel) });
            }
        }

        var procurados = testes.Chunk(Contagem.Medidas.Length).Count(doLugar => doLugar.Any(t => t is not null));
        return
        [
            .. Enumerable.Range(0, testes.Length)
                .Where(i => testes[i] is not null)
                .Select(i => (Indice: i, Chance: ChanceNaProcura(testes, i)))
                .Where(x => x.Chance <= ChanceTolerada)
                .Select(x => Julgar(x.Indice, dele[x.Indice], niveis[x.Indice % niveis.Length], x.Chance, procurados))
                .OfType<Achado>()
                .OrderBy(a => a.Certeza)
                .ThenBy(a => a.Chance)
                .DistinctBy(a => a.Lugar),
        ];
    }

    /// <summary>
    /// A chance de a procura inteira achar, só por sorte, algo tão improvável quanto isto. As três medidas dividem o desconto por
    /// igual, tenham muitos lugares ou poucos: senão a que tem mais esconderia as outras.
    /// </summary>
    private static double ChanceNaProcura(Sorte?[] testes, int indice)
    {
        var medidas = Contagem.Medidas.Length;
        var lugares = new int[medidas];
        for (var i = 0; i < testes.Length; i++)
            lugares[i % medidas] += testes[i] is null ? 0 : 1;

        var descontada = testes[indice]!.Chance * lugares[indice % medidas];
        var nenhum = 1.0;
        for (var i = 0; i < testes.Length; i++)
            nenhum *= 1 - (testes[i]?.ChanceDeAte(descontada / lugares[i % medidas]) ?? 0);

        return 1 - nenhum;
    }

    /// <summary>Por medida, quantas vezes mais que os desconhecidos ele morre no jogo todo.</summary>
    private static double[] Niveis(Razao[] dele, Razao[] outros)
    {
        var teve = new double[Contagem.Medidas.Length];
        var teria = new double[teve.Length];
        for (var i = 0; i < dele.Length; i++)
        {
            if (outros[i].Amostra < MinimoDosOutros)
                continue;

            teve[i % teve.Length] += dele[i].Soma;
            teria[i % teve.Length] += dele[i].Amostra * outros[i].Valor;
        }

        return [.. teve.Zip(teria, (a, b) => b == 0 ? 1 : a / b)];
    }

    private void Somar(Razao[] somas, int partida, int jogador)
    {
        var contas = _contagem.De(partida, jogador, out var comeco);
        for (var i = 0; i < contas.Length; i++)
            somas[comeco + i] += contas[i];
    }

    private Achado? Julgar(int indice, Razao dele, double nivel, double chance, int procurados)
    {
        // Contra quem é comparado na frase: morrer menos que os outros no resto do jogo não faz a taxa deles parecer menor
        var serie = SerieDe(indice, Math.Max(1, nivel));
        var reguas = new Reguas(_partidas, new Sorteio([.. Enumerable.Range(0, _partidas.Count)], _partidas.Count));
        if (reguas.ContraDesconhecidos(serie) is not { Margem: { De: > 0 } } comparacao)
            return null;

        var faltas = new List<string>();
        if (chance > ChanceAceita)
            faltas.Add($"procuramos em {procurados} lugares, e uma diferença assim ainda pode sair por sorte");

        var (antiga, nova) = Metades(serie);
        if (antiga <= 0 || nova <= 0)
            return null;
        if (antiga is null || nova is null)
            faltas.Add("são poucas partidas para dividir em duas metades");
        else if (Math.Min(antiga.Value, nova.Value) < ParteQueTemDeSobrar * comparacao.Diferenca)
            faltas.Add("em uma das metades das partidas a diferença é bem menor");

        var comOAgente = reguas.ContraOAgente(serie, serie);
        if (comOAgente is null)
            faltas.Add("falta gente com os mesmos agentes para comparar");
        else if (comOAgente.Diferenca < ParteQueTemDeSobrar * comparacao.Diferenca)
            return null;
        else if (comOAgente.Margem is not { De: > 0 })
            faltas.Add("contra quem joga com os mesmos agentes a diferença ainda pode ser acaso");

        return new Achado(
            _contagem.Lugares[indice / Contagem.Medidas.Length],
            Contagem.Medidas[indice % Contagem.Medidas.Length],
            dele,
            _desconhecidos[indice],
            chance,
            faltas.Count == 0 ? Certeza.Alta : Certeza.Media,
            faltas);
    }

    /// <returns>A diferença em cada metade das partidas em que ele esteve ali. Nula sem gente bastante para comparar.</returns>
    private (double? Antiga, double? Nova) Metades(Serie serie)
    {
        int[] comEle = [.. Enumerable.Range(0, _partidas.Count).Where(i => serie.Jogador[i].Amostra > 0)];
        var corte = comEle[comEle.Length / 2];
        return (Na(i => i < corte), Na(i => i >= corte));

        double? Na(Func<int, bool> metade)
        {
            int[] escolhidas = [.. Enumerable.Range(0, _partidas.Count).Where(metade)];
            return new Reguas(_partidas, new Sorteio(escolhidas, _partidas.Count, sorteios: 0)).ContraDesconhecidos(serie)?.Diferenca;
        }
    }

    private Serie SerieDe(int indice, double nivel)
    {
        var serie = new Serie(_partidas.Count, _partidas.Max(p => p.Dados.Jogadores.Count));
        for (var i = 0; i < _partidas.Count; i++)
        {
            for (var jogador = 0; jogador < _partidas[i].Dados.Jogadores.Count; jogador++)
            {
                var razao = _contagem.De(i, jogador, indice);
                if (razao.Amostra == 0)
                    continue;

                if (jogador == _partidas[i].Lugar)
                    serie.SomarJogador(i, jogador, razao);
                else
                    serie.SomarOutro(i, jogador, mesmoElo: false, razao with { Soma = razao.Soma * nivel });
            }
        }

        return serie;
    }
}
