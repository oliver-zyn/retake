using System.Globalization;
using Retake.Analise;
using Retake.Analise.Conselhos;

namespace Retake.Terminal;

/// <summary>Escreve o relatório para ler no terminal. Usa só o que está nele, como as telas.</summary>
internal sealed class ImpressoraDoRelatorio(TextWriter saida)
{
    private const int Largura = 100;

    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");

    public void Imprimir(Relatorio relatorio)
    {
        var a = relatorio.Amostra;
        var elos = a.EloMenor == a.EloMaior ? a.EloMenor : $"{a.EloMenor} a {a.EloMaior}";
        saida.WriteLine(string.Create(
            Brasil,
            $"{a.Partidas} partidas ranked, {a.Rounds:N0} rounds, {a.Vitorias} vitórias. De {a.De:dd/MM/yyyy} a {a.Ate:dd/MM/yyyy}. {elos}."));
        saida.WriteLine();
        Paragrafo(relatorio.Resumo, "");

        if (relatorio.Fase == Fase.Completo)
            Pontos("CONSERTE PRIMEIRO", relatorio.Consertar, "Nada a consertar.");

        Pontos("CONTINUE FAZENDO", relatorio.Manter, "Nada se separou do acaso ainda.");
        Numeros(relatorio.Numeros);
        Mira(relatorio.Mira);
        Mapas(relatorio.Mapas);

        saida.WriteLine();
        saida.WriteLine("* diferença que resistiu às tentativas de derrubar. ? parece diferença, mas ainda pode ser acaso.");
        Paragrafo("Saldo é quanto suas kills e mortes mexeram na chance de o time vencer, em rounds a cada 100.", "");
    }

    private void Pontos(string titulo, IReadOnlyList<Ponto> pontos, string seNaoHouver)
    {
        Secao(titulo);
        if (pontos.Count == 0)
            saida.WriteLine(seNaoHouver);

        foreach (var (i, ponto) in pontos.Index())
        {
            if (i > 0)
                saida.WriteLine();

            Escrever(i + 1, ponto);
        }
    }

    private void Escrever(int ordem, Ponto p)
    {
        saida.WriteLine($"{ordem}. {p.Titulo}{(p.Certeza == Certeza.Baixa ? " (fique de olho)" : "")}");
        Paragrafo(p.Frase);
        Paragrafo(
            $"{Valor(p.Unidade, p.Valor)}, contra {Valor(p.Unidade, p.Referencia)} ({p.RotuloReferencia}). "
            + $"Diferença entre {ComSinal(p.MargemDaDiferenca.De, p.Unidade)} e {ComSinal(p.MargemDaDiferenca.Ate, p.Unidade)}"
            + $"{(p.Unidade == UnidadeNaTela.Porcento ? " pontos" : "")}. "
            + $"{(p.Sinal == Sinal.Forte ? "Ganho" : "Custo")}: {Valor(UnidadeNaTela.Saldo, p.Custo)} a cada 100 rounds jogados.");
        Paragrafo($"Certeza {Nome(p.Certeza)}. {p.PorQueNaoMais}".TrimEnd());

        if (p.Grafico is { } grafico)
        {
            Paragrafo($"{grafico.Titulo}. {grafico.Legenda}");
            foreach (var b in grafico.Barras)
            {
                saida.WriteLine(
                    $"     {(b.Destaque ? ">" : " ")} {b.Rotulo,-24} {ComSinal(b.Valor, grafico.Unidade),7}  "
                    + $"[{ComSinal(b.Margem.De, grafico.Unidade)}; {ComSinal(b.Margem.Ate, grafico.Unidade)}]  {b.Partidas} partidas");
            }
        }

        foreach (var apoio in p.Apoio)
        {
            Paragrafo(
                $"Também: {apoio.Frase} {Valor(apoio.Unidade, apoio.Valor)} ({apoio.RotuloValor}), "
                + $"{Valor(apoio.Unidade, apoio.Referencia)} ({apoio.RotuloReferencia}).");
        }

        Paragrafo("Tentamos derrubar:");
        foreach (var t in p.Tentativas)
            Paragrafo($"{(t.Resistiu ? "resistiu  " : "não fechou")}  {t.Teste} {t.Resultado}", "     ", "                 ");

        if (p.Causa is { } causa)
            Paragrafo($"Palpite: {causa.Palpite} {causa.Ressalva}");

        if (p.Treino is { } treino)
            Paragrafo($"Treino: {treino.Titulo}. {treino.Frase}");

        if (p.Meta is { } meta)
            Paragrafo($"Meta: {meta.Titulo}. {meta.Frase}");
    }

    private void Numeros(IReadOnlyList<Numero> numeros)
    {
        Secao("NÚMEROS");
        saida.WriteLine($"{"",-16}{"você",8}{"outros",9}   margem da diferença");
        foreach (var n in numeros)
        {
            saida.WriteLine(
                $"{n.Nome,-16}{Valor(n.Unidade, n.Valor),8}{Valor(n.Unidade, n.Outros),9}   "
                + $"{Intervalo(n.MargemDaDiferenca, n.Unidade)} {Marca(n.Sinal)}".TrimEnd());
        }
    }

    private void Mira(Mira mira)
    {
        Secao("MIRA");
        saida.WriteLine($"HS% contra: {mira.Elo}");
        if (mira.Armas.Count == 0)
            saida.WriteLine("Ainda não há tiros bastantes com Vandal, Phantom, Guardian ou Sheriff.");

        else
            Paragrafo("Conta todos os tiros que acertaram. O Tracker, por arma, só conta os dados em quem você matou: lá o HS% sai maior.", "");

        foreach (var a in mira.Armas)
        {
            saida.WriteLine(
                $"{a.Arma,-16}{Valor(UnidadeNaTela.Porcento, a.Valor),8}{Valor(UnidadeNaTela.Porcento, a.Media),9}   "
                + $"{Intervalo(a.MargemDaDiferenca, UnidadeNaTela.Porcento)} {Marca(a.Sinal)}".TrimEnd()
                + string.Create(Brasil, $"  {a.Tiros:N0} tiros"));
        }
    }

    private void Mapas(Mapas mapas)
    {
        Secao("MAPAS");
        foreach (var m in mapas.Lista)
        {
            var nota = m.Mapa == mapas.Melhor ? "melhor" : m.Mapa == mapas.Pior ? "pior" : "";
            var empates = m.Empates > 0 ? $"{m.Empates}E" : "";
            saida.WriteLine($"{m.Mapa,-16}{m.Vitorias,3}V {m.Derrotas,3}D {empates,3}  {nota}".TrimEnd());
        }
    }

    private void Secao(string titulo)
    {
        saida.WriteLine();
        saida.WriteLine(titulo);
        saida.WriteLine();
    }

    private void Paragrafo(string texto, string recuo = "   ", string? recuoDasOutras = null)
    {
        var linha = recuo;
        var vazia = true;
        foreach (var palavra in texto.Split(' '))
        {
            if (!vazia && linha.Length + 1 + palavra.Length > Largura)
            {
                saida.WriteLine(linha);
                (linha, vazia) = (recuoDasOutras ?? recuo, true);
            }

            linha += vazia ? palavra : " " + palavra;
            vazia = false;
        }

        saida.WriteLine(linha);
    }

    private static string Intervalo(Margem margem, UnidadeNaTela unidade) =>
        $"[{ComSinal(margem.De, unidade)}; {ComSinal(margem.Ate, unidade)}]";

    private static string Marca(Sinal sinal) => sinal switch
    {
        Sinal.Forte or Sinal.Fraco => "*",
        Sinal.Incerto => "?",
        _ => "",
    };

    private static string Nome(Certeza certeza) => certeza switch
    {
        Certeza.Alta => "alta",
        Certeza.Media => "média",
        _ => "baixa",
    };

    private static string ComSinal(double valor, UnidadeNaTela unidade)
    {
        // Entre porcentagens a diferença é em pontos, e um "%" ali pareceria outra conta
        var texto = Valor(unidade, valor).TrimEnd('%');
        return texto.Any(c => c is >= '1' and <= '9') && valor > 0 ? "+" + texto : texto;
    }

    private static string Valor(UnidadeNaTela unidade, double valor)
    {
        var casas = unidade switch
        {
            UnidadeNaTela.Inteiro => 0,
            UnidadeNaTela.Saldo or UnidadeNaTela.Porcento => 1,
            _ => 2,
        };

        // Somar zero tira o sinal de "-0,0"
        var texto = (Math.Round(valor, casas, MidpointRounding.AwayFromZero) + 0.0).ToString("N" + casas, Brasil);
        return unidade == UnidadeNaTela.Porcento ? texto + "%" : texto;
    }
}
