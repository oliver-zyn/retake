using System.Globalization;
using Retake.Analise.Conselhos;

namespace Retake.Terminal;

/// <summary>Escreve o relatório para ler no terminal. Usa só o que está nele, como as telas.</summary>
internal sealed class ImpressoraDoRelatorio(TextWriter saida)
{
    private const int Largura = 100;

    private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");

    /// <param name="relatorio">O de todas as partidas.</param>
    /// <param name="corte">De onde tirar os números. Nulo para os de todas.</param>
    public void Imprimir(Relatorio relatorio, Corte? corte = null)
    {
        Amostra(relatorio.Amostra);

        // Com o que consertar, o primeiro ponto já é o resumo
        if (relatorio.Consertar.Count == 0)
        {
            saida.WriteLine();
            Paragrafo(QuantasFaltam(relatorio.FaltamParaConselhos) + relatorio.Resumo, "");
        }

        if (relatorio.Fase == Fase.Completo)
            Pontos("CONSERTE PRIMEIRO", relatorio.Consertar, "Nada a consertar.");

        Pontos("CONTINUE FAZENDO", relatorio.Manter, "Nada se separou do acaso ainda.");
        Lugares(relatorio.Lugares);
        if (corte is not null)
        {
            Secao($"ÚLTIMAS {corte.Partidas} PARTIDAS");
            Paragrafo(relatorio.Filtro.Nota, "");
            Amostra(corte.Amostra);
            Paragrafo(corte.Resumo, "");
        }

        Numeros(corte?.Numeros ?? relatorio.Numeros, corte?.NumerosQueFaltam);
        Armas(corte?.MelhorArma ?? relatorio.MelhorArma, corte?.Mira ?? relatorio.Mira);
        Mapas(corte?.Mapas ?? relatorio.Mapas);
        Explicacoes([
            .. corte?.Explicacoes ?? [],
            .. relatorio.Explicacoes.Where(e => corte is null || relatorio.Numeros.All(n => n.Id != e.Id)),
        ]);
    }

    private static string QuantasFaltam(int faltam) => faltam == 0
        ? ""
        : $"{(faltam == 1 ? "Falta 1 partida" : $"Faltam {faltam} partidas")} para os conselhos: com menos de "
            + $"{Conselheiro.MinimoParaConselhos}, acaso e defeito se confundem. ";

    private void Amostra(AmostraDoRelatorio a)
    {
        var elos = a.EloMenor == a.EloMaior ? a.EloMenor : $"{a.EloMenor} a {a.EloMaior}";
        saida.WriteLine(string.Create(
            Brasil,
            $"{a.Partidas} partidas ranked, {a.Rounds:N0} rounds, {a.Vitorias} vitórias. De {a.De:dd/MM/yyyy} a {a.Ate:dd/MM/yyyy}. {elos}."));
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

    /// <summary>O desenho do mapa fica para as telas.</summary>
    private void Lugares(IReadOnlyList<LugarParaRever> lugares)
    {
        if (lugares.Count == 0)
            return;

        Secao("LUGARES PARA REVER");
        foreach (var (i, lugar) in lugares.Index())
        {
            if (i > 0)
                saida.WriteLine();

            saida.WriteLine(lugar.Titulo);
            Paragrafo(lugar.Frase);
            Paragrafo(lugar.Rever);
            Paragrafo($"Certeza {Nome(lugar.Certeza)}. {lugar.PorQueNaoMais}".TrimEnd());
        }
    }

    private void Escrever(int ordem, Ponto p)
    {
        saida.WriteLine($"{ordem}. {p.Titulo}{(p.Certeza == Certeza.Baixa ? " (fique de olho)" : "")}");
        Paragrafo(p.Frase);
        Paragrafo(p.Efeito);
        Paragrafo(
            $"{EmQue(p.Unidade)}{Valor(p.Unidade, p.Valor)}, contra {Valor(p.Unidade, p.Referencia)} ({p.RotuloReferencia}). "
            + $"A diferença fica entre {ComSinal(p.MargemDaDiferenca.De, p.Unidade)} e {ComSinal(p.MargemDaDiferenca.Ate, p.Unidade)}"
            + $"{(p.Unidade == UnidadeNaTela.Porcento ? " pontos" : "")}.");
        Paragrafo($"Certeza {Nome(p.Certeza)}. {p.PorQueNaoMais}".TrimEnd());

        if (p.Grafico is { } grafico)
        {
            Paragrafo($"{grafico.Titulo}. {grafico.Legenda} Entre colchetes, a margem de erro.");
            foreach (var b in grafico.Barras)
            {
                var taxas = b.Taxas is { } t
                    ? $"{Valor(grafico.Unidade, t.Voce),6} você {Valor(grafico.Unidade, t.Outros),6} outros "
                    : "";
                saida.WriteLine(
                    $"     {(b.Destaque ? ">" : " ")} {b.Rotulo,-24} {taxas}{ComSinal(b.Valor, grafico.Unidade),7}  "
                    + $"[{ComSinal(b.Margem.De, grafico.Unidade)}; {ComSinal(b.Margem.Ate, grafico.Unidade)}]  {b.Partidas} partidas");
            }
        }

        foreach (var apoio in p.Apoio)
        {
            Paragrafo(
                $"Também: {apoio.Frase} {Valor(apoio.Unidade, apoio.Valor)} ({apoio.RotuloValor}), "
                + $"{Valor(apoio.Unidade, apoio.Referencia)} ({apoio.RotuloReferencia}).");
        }

        Paragrafo("Testamos se é verdade:");
        foreach (var t in p.Tentativas)
            Paragrafo($"{(t.Resistiu ? "passou    " : "não fechou")}  {t.Teste} {t.Resultado}", "     ", "                 ");

        if (p.Causa is { } causa)
            Paragrafo($"Palpite: {causa.Palpite} {causa.Ressalva}");

        if (p.Treino is { } treino)
            Paragrafo($"Treino: {treino.Titulo}. {treino.Frase}");
    }

    private void Numeros(IReadOnlyList<Numero> numeros, string? faltam)
    {
        Secao("NÚMEROS");
        saida.WriteLine($"{"",-16}{"você",8}{"outros",9}");
        foreach (var n in numeros)
        {
            saida.WriteLine($"{n.Nome,-16}{Valor(n.Unidade, n.Valor),8}{Valor(n.Unidade, n.Outros),9}   {n.Veredito}. {n.Significado}");
            Paragrafo(n.Detalhe, new string(' ', 36));
            if (n.Sempre is { } sempre)
                Paragrafo($"Em todas: {Valor(n.Unidade, sempre.Valor)}. {sempre.Veredito}. {sempre.Detalhe}", new string(' ', 36));
        }

        if (faltam is not null)
            Paragrafo(faltam, "");
    }

    private void Explicacoes(IReadOnlyList<Explicacao> explicacoes)
    {
        Secao("O QUE QUER DIZER");
        foreach (var e in explicacoes)
            Paragrafo($"{e.Nome}: {e.OQueE} {e.Exemplo}", "", "   ");
    }

    /// <summary>Uma linha por arma: os duelos e, embaixo, o HS% de quem tem.</summary>
    private void Armas(MelhorArma escolha, Mira mira)
    {
        Secao("ARMAS");
        saida.WriteLine($"Vandal ou Phantom? {escolha.Titulo}.");
        Paragrafo(escolha.Frase, "");
        saida.WriteLine();
        saida.WriteLine($"{"",-16}{"você",8}{"outros",9}");
        foreach (var a in escolha.Armas)
        {
            saida.WriteLine(a.Taxa is { } taxa
                ? string.Create(Brasil, $"{a.Arma,-16}{taxa,7:N0}%{(a.Outros is { } outros ? $"{outros:N0}%" : "-"),9}   dos duelos ganhos, em {a.Duelos:N0}")
                : string.Create(Brasil, $"{a.Arma,-16}{"",17}   poucos duelos ainda: {a.Duelos:N0}"));

            if (mira.Armas.FirstOrDefault(m => m.Arma == a.Arma) is not { } hs)
                continue;

            saida.WriteLine(
                $"{"",-16}{Valor(UnidadeNaTela.Porcento, hs.Valor),8}{Valor(UnidadeNaTela.Porcento, hs.Media),9}   de HS%. {hs.Veredito}. "
                + string.Create(Brasil, $"{hs.Kills:N0} kills."));
            Paragrafo(hs.Detalhe, new string(' ', 36));
        }

        if (mira.Faltam is not null)
            Paragrafo(mira.Faltam, "");

        if (escolha.Distancia is { } distancia)
        {
            saida.WriteLine();
            Paragrafo(distancia.Frase, "");
        }

        saida.WriteLine();
        Paragrafo(escolha.ComoContamos, "");
        if (escolha.Conta is { } conta)
            Paragrafo(conta, "");

        if (escolha.Distancia is not null)
            Paragrafo(escolha.Distancia.Conta, "");

        if (mira.Armas.Count > 0)
            Paragrafo(mira.ComoContamos, "");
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

        if (mapas.Faltam is not null)
            Paragrafo(mapas.Faltam, "");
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

    private static string Nome(Certeza certeza) => certeza switch
    {
        Certeza.Alta => "alta",
        Certeza.Media => "média",
        _ => "baixa",
    };

    private static string EmQue(UnidadeNaTela unidade) => unidade switch
    {
        UnidadeNaTela.Saldo => "Rounds a cada 10 partidas: ",
        UnidadeNaTela.PorPartida => "Por partida: ",
        _ => "",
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
            UnidadeNaTela.Saldo or UnidadeNaTela.Porcento or UnidadeNaTela.PorPartida => 1,
            _ => 2,
        };

        // Somar zero tira o sinal de "-0,0"
        var texto = (Math.Round(valor, casas, MidpointRounding.AwayFromZero) + 0.0).ToString("N" + casas, Brasil);
        return unidade == UnidadeNaTela.Porcento ? texto + "%" : texto;
    }
}
