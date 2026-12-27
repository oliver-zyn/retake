namespace Retake.Analise.Lugares;

/// <summary>Um lugar do mapa pelo nome que o jogo mostra, com o centro dele.</summary>
internal sealed record Callout(string Nome, Posicao Centro)
{
    public Callout(string nome, double x, double y)
        : this(nome, new Posicao(x, y))
    {
    }
}

/// <summary>
/// Os lugares de cada mapa de ranked, em metros. A API das partidas só dá a posição: o nome sai do centro mais próximo.
/// </summary>
internal static class Callouts
{
    /// <summary>Vazio para mapa lançado depois desta tabela: ele fica sem lugares, sem derrubar nada.</summary>
    public static IReadOnlyList<Callout> De(string mapa) => PorMapa.GetValueOrDefault(mapa, []);

    /// <summary>
    /// Em metros. Quem pisa no mapa está sempre mais perto que isto de algum centro; além, é a arena da ult do Iso ou uma queda.
    /// </summary>
    private const double ForaDoMapa = 40;

    /// <returns>O índice do lugar em <see cref="De"/>. Nulo para quem está fora do mapa.</returns>
    public static int? MaisPerto(IReadOnlyList<Callout> lugares, Posicao posicao)
    {
        int? melhor = null;
        var menor = ForaDoMapa * ForaDoMapa;
        for (var i = 0; i < lugares.Count; i++)
        {
            var (x, y) = (lugares[i].Centro.X - posicao.X, lugares[i].Centro.Y - posicao.Y);
            var distancia = (x * x) + (y * y);
            if (distancia < menor)
                (melhor, menor) = (i, distancia);
        }

        return melhor;
    }

    private static readonly Dictionary<string, Callout[]> PorMapa = new()
    {
        ["Abyss"] =
        [
            new("A Bridge", 57, -3.75), new("A Link", 28, -24.5), new("A Lobby", 32.5, 34), new("A Main", 38, 16.5),
            new("A Secret", 37.75, -38.5), new("A Security", 49, -29.75), new("A Site", 43, -2),
            new("A Tower", 30.25, -1.25), new("A Vent", 17, -3.25), new("Attacker Side Spawn", 9.5, 49.5),
            new("B Danger", -58.5, 7), new("B Link", -20, -23.5), new("B Lobby", -36.5, 40.25),
            new("B Main", -44.5, 15.25), new("B Nest", -49.75, 21.5), new("B Site", -44.25, -11.75),
            new("B Tower", -39.25, -25), new("Defender Side Spawn", 9.5, -52.75), new("Mid Bend", -17, 10.75),
            new("Mid Bottom", -4, 5.75), new("Mid Catwalk", 6, 5.25), new("Mid Library", -3.25, -6),
            new("Mid Top", 7.75, -23.75),
        ],
        ["Ascent"] =
        [
            new("A Garden", 37.74, -75.51), new("A Lobby", 44.89, -30.14), new("A Main", 53.22, -47.1),
            new("A Rafters", 61.3, -82.1), new("A Site", 61.54, -66.26), new("A Tree", 39.81, -59.39),
            new("A Window", 40.23, -81.81), new("A Wine", 73.59, -46.89), new("Attacker Side Spawn", 0.6, 0.5),
            new("B Boat House", -44.85, -77.63), new("B Lobby", -14.91, -13.9), new("B Main", -19.84, -58.41),
            new("B Site", -23.44, -75.49), new("Defender Side Spawn", 19.95, -97.45),
            new("Mid Bottom", 11.22, -59.52), new("Mid Catwalk", 23.16, -41.27), new("Mid Courtyard", 12.23, -45.87),
            new("Mid Cubby", 33.87, -51.3), new("Mid Link", -6.32, -42.8), new("Mid Market", 10.89, -73.63),
            new("Mid Pizza", 18.02, -72.62), new("Mid Top", 27.54, -21.3),
        ],
        ["Bind"] =
        [
            new("A Bath", 91.07, 44.5), new("A Cubby", 86.05, 1.75), new("A Exit", 75.5, 58.74),
            new("A Lamps", 106.49, 0.8), new("A Link", 63.66, -10.07), new("A Lobby", 61.13, 31.59),
            new("A Short", 79.83, 8.04), new("A Site", 107.48, 26.64), new("A Teleporter", 94.32, 4.9),
            new("A Tower", 128.73, 25.57), new("Attacker Side Cave", 39.2, 2.57),
            new("Attacker Side Spawn", 1.62, 0.78), new("B Elbow", 112.13, -70.95), new("B Exit", 89.21, -17.63),
            new("B Fountain", 57.37, -53.9), new("B Garden", 91.44, -55.98), new("B Hall", 129.82, -49.42),
            new("B Link", 63.62, -26.21), new("B Long", 76.67, -65.13), new("B Short", 74.24, -30.56),
            new("B Site", 111.08, -48.31), new("B Teleporter", 90.28, -72.24), new("B Window", 88.27, -43.09),
            new("Defender Side Spawn", 146.42, -10.18),
        ],
        ["Breeze"] =
        [
            new("A Bridge", 84, 35.25), new("A Lobby", -12.5, 34), new("A Pyramids", 52, 54.5),
            new("A Ramp", 73, 27.25), new("A Shop", 21.5, 42.5), new("A Site", 48.25, 63.25),
            new("Attacker Side Spawn", -5.75, -4.5), new("B Back", 75.5, -56.75), new("B Elbow", 46.75, -29),
            new("B Main", 35.5, -44.5), new("B Site", 64.5, -56.5), new("B Tunnel", 64.5, -14.5),
            new("B Wall", 85.5, -30), new("B Window", 22.25, -41.75), new("Defender Side Arches", 94, -13),
            new("Defender Side Spawn", 89, 35.25), new("Mid Bottom", 15.75, 4.75), new("Mid Cannon", 29, -18.5),
            new("Mid Hall", 42.57, 24.91), new("Mid Nest", 86.5, 2.75), new("Mid Pillar", 41.75, 4.75),
            new("Mid Top", 61.75, 5.25), new("Mid Wood Doors", 48.25, 25.5),
        ],
        ["Corrode"] =
        [
            new("A Crane", 42.36, -40.45), new("A Elbow", 55.83, -20.74), new("A Link", 17.83, -10.5),
            new("A Lobby", 43.33, 26), new("A Main", 59.33, 12.25), new("A Pocket", 55.83, -7.99),
            new("A Site", 34.58, -18.25), new("A Yard", 43.33, -8), new("Attacker Side Spawn", -0.25, 56.75),
            new("B Arch", -30.99, -44), new("B Elbow", -55.92, -29.25), new("B Link", -12.92, -18.25),
            new("B Lobby", -16.67, 27.75), new("B Main", -27.17, 7.5), new("B Site", -27.17, -11.75),
            new("B Tower", -35.17, -29.25), new("Defender Side Spawn", 0.08, -57.5), new("Mid Bottom", 1.33, 1.75),
            new("Mid Stairs", 1.33, -14.75), new("Mid Top", 1.33, -18.25), new("Mid Window", 1.33, -31),
        ],
        ["Fracture"] =
        [
            new("A Dish", 112.97, 13.92), new("A Door", 58.08, 19.4), new("A Drop", 93.07, 28.26),
            new("A Gate", 129.62, 15.65), new("A Hall", 50.64, 20.58), new("A Link", 85.78, 13.02),
            new("A Main", 58.79, 34.51), new("A Rope", 66.39, 10.53), new("A Site", 81.26, 33.74),
            new("Attacker Side Bridge", 132.04, -7.56), new("Attacker Side Spawn", 43.46, -9.48),
            new("B Arcade", 101.81, -41.79), new("B Bench", 114.73, -28.97), new("B Canteen", 71.11, -31.38),
            new("B Generator", 83.62, -33.8), new("B Link", 91.98, -27.41), new("B Main", 59.67, -53.43),
            new("B Site", 81.78, -59.42), new("B Tower", 91.55, -56.01), new("B Tree", 49.65, -41.09),
            new("B Tunnel", 74.02, -40.58), new("Defender Side Spawn", 91.56, -6.77),
        ],
        ["Haven"] =
        [
            new("A Garden", 31, -46.84), new("A Link", 42.44, -107.16), new("A Lobby", 34.39, -62.6),
            new("A Long", 62.1, -69.01), new("A Sewer", 34.53, -79.16), new("A Site", 63.09, -92.26),
            new("A Tower", 67.21, -104.73), new("Attacker Side Spawn", 17.42, -26.43), new("B Back", 19.66, -106.65),
            new("B Site", 18.85, -92.31), new("C Cubby", -21.2, -65.62), new("C Garage", 1.8, -80),
            new("C Link", -0.88, -100.04), new("C Lobby", -16.42, -57.2), new("C Long", -33.57, -59.91),
            new("C Site", -23.78, -90.11), new("C Window", -0.1, -89.93), new("Defender Side Spawn", 29.46, -127.15),
            new("Mid Courtyard", 18.22, -67.13), new("Mid Doors", 1.51, -62.63), new("Mid Window", 19.5, -55.68),
        ],
        ["Icebox"] =
        [
            new("A Belt", -72, -8.5), new("A Nest", -66.5, 9), new("A Pipes", -61.5, 4.5),
            new("A Rafters", -64.5, 42.5), new("A Screen", -51, 33.25), new("A Site", -64, 32),
            new("Attacker Side Spawn", -39.25, -44.5), new("B Back", 2.51, 42.69), new("B Cubby", 10.5, -9.75),
            new("B Fence", 3.63, 35.95), new("B Garage", -12.5, -14.25), new("B Green", -4.5, -7),
            new("B Hall", 3, 30.5), new("B Hut", -14.25, 44), new("B Kitchen", -22.21, 34.04),
            new("B Orange", -6.32, 17), new("B Site", 17.25, 25.75), new("B Snow Pile", -17.75, 25),
            new("B Snowman", 22.5, 39.6), new("B Tube", -23, 12.75), new("B Yellow", 20.5, -0.25),
            new("Defender Side Spawn", -37.5, 70.75), new("Mid Blue", -28.25, 9.75), new("Mid Boiler", -33.75, 29.25),
            new("Mid Pallet", -44.5, 17.75),
        ],
        ["Lotus"] =
        [
            new("A Door", 56.09, 52.04), new("A Drop", 95.16, 60.93), new("A Hut", 79.17, 55.57),
            new("A Link", 60.11, 20.88), new("A Lobby", 26.86, 29.27), new("A Main", 52.88, 41.6),
            new("A Root", 44.01, 32.94), new("A Rubble", 44.01, 49.18), new("A Site", 77.36, 55.57),
            new("A Stairs", 82.58, 38.61), new("A Top", 92.6, 50.46), new("A Tree", 61.5, 55.57),
            new("Attacker Side Spawn", 14.01, 7.77), new("B Main", 48.77, -0.48), new("B Pillars", 35.65, 6.68),
            new("B Site", 63.68, 6.68), new("B Upper", 76.83, 15.17), new("C Bend", 56.58, -52.81),
            new("C Door", 48.19, -17.53), new("C Gravel", 89.37, -17.52), new("C Hall", 79.02, -42.66),
            new("C Link", 75.04, -13.78), new("C Lobby", 14.04, -15.77), new("C Main", 53.11, -31.48),
            new("C Mound", 38.64, -15.77), new("C Site", 66.77, -42.66), new("C Waterfall", 67.2, -19.94),
            new("Defender Side Spawn", 96.87, 16.98),
        ],
        ["Pearl"] =
        [
            new("A Art", 45.62, 34.07), new("A Dugout", 76.61, 58.54), new("A Flowers", 92.64, 25.07),
            new("A Link", 60.55, 37.83), new("A Main", 63.69, 38.25), new("A Restaurant", 44.3, 28.13),
            new("A Secret", 104.58, 38.32), new("A Site", 66.14, 55.7), new("Attacker Side Spawn", -5.5, -6),
            new("B Club", 8, -14.5), new("B Hall", 74.96, -49.54), new("B Link", 45.03, -5.92),
            new("B Main", 40.5, -43.75), new("B Ramp", 17.5, -38), new("B Screen", 62.6, -50.01),
            new("B Site", 58, -28.5), new("B Tower", 85.33, -28.51), new("B Tunnel", 89.73, -21.55),
            new("Defender Side Records", 89.73, -14.7), new("Defender Side Spawn", 110.92, 3.79),
            new("Defender Side Water", 78.08, 18), new("Mid Connector", 60.47, 18), new("Mid Doors", 47.01, 5.97),
            new("Mid Plaza", 27.5, -3.25), new("Mid Top", 20.75, 7.25),
        ],
        ["Split"] =
        [
            new("A Back", 73.45, -78.58), new("A Lobby", 68.14, -24.58), new("A Main", 62.8, -44.93),
            new("A Rafters", 54.35, -62.58), new("A Ramps", 43.3, -47.5), new("A Screens", 56.49, -88.69),
            new("A Sewer", 48.63, -23.67), new("A Site", 65.89, -67.61), new("A Tower", 46.37, -67.48),
            new("Attacker Side Spawn", 19.02, 0.6), new("B Alley", -11.58, -80.66), new("B Back", -31.07, -74.17),
            new("B Garage", -21.91, -38.48), new("B Link", -0.28, -23.7), new("B Lobby", -12.72, -19.84),
            new("B Rafters", -6.37, -60.71), new("B Site", -21.67, -62.65), new("B Stairs", 10.61, -67.61),
            new("B Tower", 1.69, -52.9), new("Defender Side Spawn", 21.42, -89.65), new("Mid Bottom", 19.23, -28.99),
            new("Mid Mail", 11.55, -48.09), new("Mid Top", 20.22, -45.97), new("Mid Vent", 31.55, -53.39),
        ],
        ["Summit"] =
        [
            new("A Art", 95.25, 99.25), new("A Cave", 95.25, 121.25), new("A Garden", 76.75, 99.25),
            new("A Hall", 95.25, 86), new("A Link", 82.5, 80.5), new("A Lobby", 31.75, 86.25),
            new("A Main", 55, 86.25), new("A Site", 76.75, 116), new("Attacker Side Spawn", 11, -1),
            new("B Drop", 98.5, 0.75), new("B Gym", 105.25, 31), new("B Link", 75, 37.75),
            new("B Lobby", 51.25, 32.25), new("B Main", 65, 18.5), new("B Site", 85.5, 13.75),
            new("B Tower", 101.75, 14.5), new("B Trophy", 90.75, 36.75), new("Defender Side Spawn", 120.75, 61.75),
            new("Mid Bend", 64.75, 78.5), new("Mid Bottom", 75, 58.25), new("Mid Fountain", 56.75, 61.75),
            new("Mid Tiles", 49.61, 42.34), new("Mid Top", 40.25, 65.25), new("Mid Window", 87, 58.25),
        ],
        ["Sunset"] =
        [
            new("A Alley", 34, 36), new("A Elbow", 2, 42), new("A Link", 22, 30), new("A Lobby", -18, 20),
            new("A Main", -4, 22), new("A Site", 10, 32), new("Attacker Side Spawn", -60.25, -4),
            new("B Boba", 22, -48), new("B Lobby", -34, -26), new("B Main", -20, -56.5), new("B Market", -2, -34),
            new("B Site", -6, -58.5), new("Defender Side Spawn", 38.05, -19.89), new("Mid Bottom", -18, -20.25),
            new("Mid Courtyard", -6, -12), new("Mid Tiles", -18, 4), new("Mid Top", 20, -20),
        ],
    };
}
