namespace Retake.Analise.Conselhos;

/// <summary>Um candidato medido e o que sobrou dele depois das tentativas de derrubar.</summary>
internal sealed record Avaliacao
{
    /// <summary>Quantos erros-padrão cabem de um lado de uma margem de 95%.</summary>
    private const double DesviosNaMargem = 1.96;

    /// <summary>Onde a margem de 90% deixaria de passar pelo zero.</summary>
    private const double DesviosDaSuspeita = 1.645;

    public required Candidato Candidato { get; init; }

    /// <summary>A que foi mesmo usada: sem gente do mesmo elo, é a da partida.</summary>
    public required Regua Regua { get; init; }

    public required Comparacao Comparacao { get; init; }

    public required Margem Margem { get; init; }

    /// <summary>Leva o valor da métrica para a unidade da tela.</summary>
    public required double Fator { get; init; }

    public required int Partidas { get; init; }

    public required int PartidasDoHistorico { get; init; }

    /// <summary>Contra quantos outros candidatos este disputou. Quanto mais se procura, mais se acha por sorte.</summary>
    public required int Testados { get; init; }

    public IReadOnlyList<ResultadoDaTentativa> Tentativas { get; init; } = [];

    /// <summary>Nula quando não há o que dizer: a diferença não se separa do acaso ou alguma tentativa a derrubou.</summary>
    public Certeza? Certeza { get; init; }

    /// <summary>Rounds a cada dez partidas, contando também as em que a situação não aparece.</summary>
    public double Custo { get; init; }

    public double Diferenca => Comparacao.Diferenca;

    public bool Forte => Diferenca > 0 == Candidato.MaiorEMelhor;

    /// <summary>A margem passa do zero por pouco: não é achado, mas também não dá para chamar de igual.</summary>
    private bool Quase =>
        Math.Abs(Diferenca) * 2 * DesviosNaMargem > DesviosDaSuspeita * (Margem.Ate - Margem.De);

    public Sinal Sinal => Certeza switch
    {
        Conselhos.Certeza.Alta or Conselhos.Certeza.Media => Forte ? Sinal.Forte : Sinal.Fraco,
        Conselhos.Certeza.Baixa => Sinal.Incerto,
        _ => !Quase && Vereditos.CabeNaMedia(Margem, Comparacao.Referencia, Candidato.Metrica) ? Sinal.Igual : Sinal.Incerto,
    };

    public UnidadeNaTela Unidade => Candidato.Metrica.Unidade.NaTela();

    /// <summary>Na unidade da tela, como os próximos.</summary>
    public double Valor => Comparacao.Jogador * Fator;

    public double Referencia => Comparacao.Referencia * Fator;

    public Margem MargemNaTela => Margem.Vezes(Fator);

    public string RotuloDoValor => Candidato.RotuloDoValor;

    public string RotuloDaReferencia => Regua switch
    {
        Regua.Partida => "os outros nove",
        Regua.Agente => "mesmos agentes",
        Regua.MesmoElo => "mesmo elo",
        _ => Candidato.RotuloDoResto,
    };

    /// <summary>
    /// Contra ele mesmo é forte, ou fraco, mas contra os outros da partida é o contrário. Só a régua
    /// <see cref="Regua.SiMesmo"/> esconde isso: nela, o valor já é o que ele fez além dos outros nove.
    /// </summary>
    public bool SoContraSiMesmo =>
        Regua == Regua.SiMesmo && Unidade.Arredondar(Valor) != 0 && Valor > 0 != Diferenca > 0;

    public Fatos Fatos => new(
        Unidade.Escrever(Valor),
        Unidade.Escrever(Referencia),
        Unidade == UnidadeNaTela.Saldo ? Escala.Rounds(Valor - Referencia) : Unidade.Escrever(Math.Abs(Valor - Referencia)),
        Math.Abs(Unidade.Arredondar(Valor) - Unidade.Arredondar(Referencia)),
        Curtos,
        Unidade == UnidadeNaTela.PorPartida ? Fator : 0,
        Partidas,
        (double)Partidas / PartidasDoHistorico,
        Regua == Regua.MesmoElo,
        SoContraSiMesmo,
        !SoContraSiMesmo ? "" : $", mas ainda {(Valor > 0 ? "acima" : "abaixo")} dos outros da partida");

    private Curtos Curtos
    {
        get
        {
            var (valor, referencia) = Unidade.EscreverCurto(Valor, Referencia);
            return new Curtos(valor, referencia, Escala.RoundsEmPoucasPalavras(Valor - Referencia));
        }
    }

    /// <summary>O custo, ou o ganho, dito em uma frase.</summary>
    public string Efeito
    {
        get
        {
            var ressalva = Certeza == Conselhos.Certeza.Baixa ? "se não for acaso, " : "";
            var verbo = Forte ? "rende" : "custa";
            var frase = Regua == Regua.SiMesmo
                ? $"{ressalva}somando todas as suas partidas, {verbo} {Escala.Rounds(Custo)} a cada 10."
                : $"{ressalva}{verbo} {Escala.Rounds(Custo)} a cada 10 partidas.";
            return char.ToUpperInvariant(frase[0]) + frase[1..];
        }
    }

    public double CustoPesado => Custo * Certeza switch
    {
        Conselhos.Certeza.Alta => 1,
        Conselhos.Certeza.Media => 0.6,
        _ => 0.3,
    };
}
