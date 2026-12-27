namespace Retake.Analise.Conselhos;

/// <summary>Com quem o jogador é comparado para dizer se há defeito.</summary>
internal enum Regua
{
    /// <summary>Os outros nove das mesmas partidas.</summary>
    Partida,

    /// <summary>Desconhecidos que jogam com os mesmos agentes. Para o que muda com a função: abrir, usar habilidade, andar junto.</summary>
    Agente,

    /// <summary>Desconhecidos que estavam no mesmo elo na partida ou, sem gente bastante, os outros nove.</summary>
    MesmoElo,

    /// <summary>O resto do jogo dele. Só vale para recortes feitos de partidas inteiras.</summary>
    SiMesmo,

    /// <summary>
    /// Ele mesmo em outra situação das mesmas partidas, a de <see cref="Candidato.Contra"/>: de perto contra de longe.
    /// </summary>
    OutraSituacao,
}

/// <summary>
/// Uma situação que pode virar conselho: o que medir, em que parte do jogo, contra quem e o que dizer. O motor não
/// conhece nenhum candidato pelo nome: para acrescentar um, basta declará-lo em <see cref="Candidatos"/>.
/// </summary>
internal sealed record Candidato
{
    public required string Id { get; init; }

    /// <summary>Como a medida aparece no meio de uma frase: "FD no ataque".</summary>
    public required string Nome { get; init; }

    /// <summary>Candidatos da mesma história não viram dois pontos: um puxa, os outros servem de apoio.</summary>
    public required string Historia { get; init; }

    /// <summary>O agente de que este candidato fala. Nulo quando não é de um só.</summary>
    public string? Agente { get; init; }

    /// <summary>Verdadeiro para a causa provável das outras da mesma história: ela puxa mesmo custando menos.</summary>
    public bool PuxaAHistoria { get; init; }

    /// <summary>
    /// Verdadeiro quando esta parte da história pode ser outro achado: ter boa mira e perder de perto, ou perder de longe por
    /// mais do que a mira explica. Falso quando é o mesmo jeito de jogar, como abrir mais rounds e tomar mais FD.
    /// </summary>
    public bool PodeSeSeparar { get; init; }

    /// <summary>
    /// Os achados de outra história que, ao lado deste, diriam o mesmo ou o contrário. Dos dois fica um: a consertar, o mais
    /// certo e que mais custa; entre consertar e manter, o a consertar.
    /// </summary>
    public Func<Avaliacao, bool> NaoCabeCom { get; init; } = _ => false;

    public required Metrica Metrica { get; init; }

    public Recorte Recorte { get; init; } = Recorte.Geral;

    /// <summary>A outra situação, na régua <see cref="Regua.OutraSituacao"/>. Nas outras réguas, nula.</summary>
    public Metrica? Contra { get; init; }

    public required Regua Regua { get; init; }

    public bool MaiorEMelhor { get; init; } = true;

    /// <summary>
    /// Quantos rounds a cada round jogado custa uma unidade de diferença, contando quanto a situação aparece.
    /// </summary>
    public required Func<Custos, double> Peso { get; init; }

    /// <summary>Além das três que todo candidato enfrenta.</summary>
    public IReadOnlyList<Tentativa> OutrasTentativas { get; init; } = [];

    /// <summary>Como chamar o valor do jogador ao lado da referência.</summary>
    public string RotuloDoValor { get; init; } = "você";

    /// <summary>Como chamar o resto do jogo dele nas réguas em que ele é comparado com ele mesmo.</summary>
    public string RotuloDoResto { get; init; } = "nas outras";

    public Func<Banca, Candidato, Grafico?> Grafico { get; init; } = (_, _) => null;

    public IReadOnlyList<ApoioDeclarado> Apoios { get; init; } = [];

    /// <summary>Os ids das <see cref="Explicacoes"/> que ajudam a entender este ponto.</summary>
    public IReadOnlyList<string> Termos { get; init; } = [];

    /// <summary>Nulo quando ir mal aqui não é algo a consertar.</summary>
    public Func<Fatos, Conserto>? Fraco { get; init; }

    /// <summary>Nulo quando ir bem aqui não é algo a manter.</summary>
    public Func<Fatos, Elogio>? Forte { get; init; }
}

/// <summary>Os números de um achado, já escritos, para entrar nas frases.</summary>
/// <param name="Valor">O do jogador.</param>
/// <param name="Referencia">O de quem serve de régua.</param>
/// <param name="Distancia">A diferença entre os dois, sem sinal.</param>
/// <param name="Tamanho">A distância entre os dois números como estão escritos, para quem conferir a conta.</param>
/// <param name="Curtos">Os três primeiros, para a frase curta.</param>
/// <param name="CasosPorPartida">Quantas vezes a situação aparece em uma partida dele. Só no que sai por partida; no resto, zero.</param>
/// <param name="Partidas">Em quantas partidas a situação apareceu.</param>
/// <param name="ParteDasPartidas">Que parte do histórico são essas partidas, de 0 a 1.</param>
/// <param name="MesmoElo">Se a régua foi mesmo a do elo, e não os outros nove.</param>
/// <param name="SoContraSiMesmo">Se contra os outros da partida o achado é o contrário.</param>
/// <param name="MesmoAssim">Fecha a frase com o que dizem os outros da partida. Vazio se não a desmentem.</param>
internal sealed record Fatos(
    string Valor,
    string Referencia,
    string Distancia,
    double Tamanho,
    Curtos Curtos,
    double CasosPorPartida,
    int Partidas,
    double ParteDasPartidas,
    bool MesmoElo,
    bool SoContraSiMesmo,
    string MesmoAssim);

/// <summary>Os números sem a casa decimal, quando a diferença aparece sem ela.</summary>
internal sealed record Curtos(string Valor, string Referencia, string Distancia);

/// <summary>
/// O que dizer de um ponto a consertar. <see cref="NoResumo"/> completa "o que mais custa rounds a você é ...".
/// </summary>
internal sealed record Conserto(string Titulo, string Frase, string Curta, string NoResumo, string Palpite, Treino Treino)
{
    /// <summary>Quem mostra já diz que é palpite.</summary>
    public string Ressalva { get; init; } = "As partidas mostram o que acontece, não o motivo.";
}

/// <summary>
/// O que dizer de um ponto a manter. <see cref="NoResumo"/> completa "o que você faz de melhor é ...".
/// </summary>
internal sealed record Elogio(string Titulo, string Frase, string Curta, string NoResumo);

/// <summary>Nulo quando o número não aponta para o mesmo lado do achado.</summary>
internal delegate Apoio? ApoioDeclarado(Banca banca, Avaliacao achado);
