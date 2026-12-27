using System.Globalization;
using System.Text;

namespace Retake.Analise.Lugares;

/// <summary>
/// O chão de um mapa visto de cima, tirado de onde os jogadores pisaram nas próprias partidas, na mesma posição do minimapa. Só
/// guarda quais quadrados foram pisados, e não por quem.
/// </summary>
internal sealed class Planta
{
    /// <summary>O lado de cada quadrado, em metros. Menor que isto, as falhas de amostra viram buracos.</summary>
    private const double Lado = 1.25;

    /// <summary>Em quadrados, para o contorno não encostar na borda do desenho.</summary>
    private const int Folga = 2;

    private readonly HashSet<(int X, int Y)> _chao;
    private readonly (int X, int Y) _canto;

    /// <param name="posicoes">Pelo menos uma.</param>
    public Planta(IEnumerable<Posicao> posicoes)
    {
        _chao = MaiorPedaco(SemFalhas([.. posicoes.Select(Quadrado)]));
        _canto = (_chao.Min(q => q.X) - Folga, _chao.Min(q => q.Y) - Folga);
        Largura = _chao.Max(q => q.X) + 1 + Folga - _canto.X;
        Altura = _chao.Max(q => q.Y) + 1 + Folga - _canto.Y;
    }

    public int Largura { get; }

    public int Altura { get; }

    /// <summary>Onde a posição cai no desenho.</summary>
    public (double X, double Y) Ponto(Posicao posicao)
    {
        var (x, y) = NoPapel(posicao);
        return (Math.Round(x - _canto.X, 1), Math.Round(y - _canto.Y, 1));
    }

    /// <summary>Um traço de SVG com um ponto em cada posição: aparece com a ponta da linha redonda.</summary>
    public string Pontos(IEnumerable<Posicao> posicoes) => string.Concat(
        posicoes.Select(Ponto).Select(p => string.Create(CultureInfo.InvariantCulture, $"M{p.X} {p.Y}h0")));

    /// <summary>
    /// O contorno do chão num traço de SVG só, com os buracos. Ele anda pelas bordas dos quadrados, sempre com o chão à direita:
    /// pesa muito menos que um desenho por quadrado.
    /// </summary>
    public string Contorno()
    {
        var bordas = new Dictionary<(int X, int Y), List<(int X, int Y)>>();
        foreach (var (x, y) in _chao.OrderBy(q => q.Y).ThenBy(q => q.X))
        {
            Borda((x, y - 1), (x, y), (x + 1, y));
            Borda((x + 1, y), (x + 1, y), (x + 1, y + 1));
            Borda((x, y + 1), (x + 1, y + 1), (x, y + 1));
            Borda((x - 1, y), (x, y + 1), (x, y));
        }

        var traco = new StringBuilder();
        foreach (var comeco in bordas.Keys.ToArray())
        {
            while (bordas[comeco].Count > 0)
                Contornar(comeco);
        }

        return traco.ToString();

        void Borda((int, int) vizinho, (int, int) de, (int, int) ate)
        {
            if (_chao.Contains(vizinho))
                return;

            if (!bordas.TryGetValue(de, out var saidas))
                bordas[de] = saidas = [];
            saidas.Add(ate);
        }

        void Contornar((int X, int Y) comeco)
        {
            traco.Append(CultureInfo.InvariantCulture, $"M{comeco.X - _canto.X} {comeco.Y - _canto.Y}");
            var (aqui, passo) = (comeco, (X: 0, Y: 0));
            do
            {
                var saidas = bordas[aqui];
                var proximo = saidas[^1];
                saidas.RemoveAt(saidas.Count - 1);
                var novo = (X: proximo.X - aqui.X, Y: proximo.Y - aqui.Y);
                if (passo != (0, 0) && Math.Sign(novo.X) == Math.Sign(passo.X) && Math.Sign(novo.Y) == Math.Sign(passo.Y))
                {
                    passo = (passo.X + novo.X, passo.Y + novo.Y);
                }
                else
                {
                    Andar(passo);
                    passo = novo;
                }

                aqui = proximo;
            }
            while (aqui != comeco);

            // O último passo volta ao começo: quem fecha é o "z"
            traco.Append('z');
        }

        void Andar((int X, int Y) passo)
        {
            if (passo.X != 0)
                traco.Append(CultureInfo.InvariantCulture, $"h{passo.X}");
            else if (passo.Y != 0)
                traco.Append(CultureInfo.InvariantCulture, $"v{passo.Y}");
        }
    }

    /// <summary>O minimapa do jogo tem os eixos trocados em relação às coordenadas.</summary>
    private static (double X, double Y) NoPapel(Posicao posicao) => (posicao.Y / Lado, -posicao.X / Lado);

    private static (int X, int Y) Quadrado(Posicao posicao)
    {
        var (x, y) = NoPapel(posicao);
        return ((int)Math.Floor(x), (int)Math.Floor(y));
    }

    /// <summary>Engorda um quadrado para cada lado e emagrece de volta: tapa os que ninguém pisou por acaso.</summary>
    private static HashSet<(int X, int Y)> SemFalhas(HashSet<(int X, int Y)> pisados)
    {
        var gordo = pisados.SelectMany(EmVolta).ToHashSet();
        return [.. gordo.Where(q => EmVolta(q).All(gordo.Contains))];
    }

    private static IEnumerable<(int X, int Y)> EmVolta((int X, int Y) q) =>
        from x in Enumerable.Range(q.X - 1, 3)
        from y in Enumerable.Range(q.Y - 1, 3)
        select (x, y);

    /// <summary>O resto são quedas para fora do mapa.</summary>
    private static HashSet<(int X, int Y)> MaiorPedaco(HashSet<(int X, int Y)> quadrados)
    {
        HashSet<(int X, int Y)> maior = [];
        var faltam = quadrados.ToHashSet();
        while (faltam.Count > maior.Count)
        {
            var pedaco = new HashSet<(int X, int Y)>();
            var fila = new Queue<(int X, int Y)>([faltam.First()]);
            faltam.Remove(fila.Peek());
            while (fila.TryDequeue(out var q))
            {
                pedaco.Add(q);
                foreach (var vizinho in EmVolta(q).Where(faltam.Remove))
                    fila.Enqueue(vizinho);
            }

            if (pedaco.Count > maior.Count)
                maior = pedaco;
        }

        return maior;
    }
}
