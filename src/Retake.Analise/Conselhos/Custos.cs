namespace Retake.Analise.Conselhos;

/// <summary>
/// Quanto vale em rounds cada coisa que se mede. Tudo sai das próprias partidas: da tabela de chance e do que aconteceu
/// com os outros nove.
/// </summary>
internal sealed class Custos(Historico historico)
{
    private readonly double _rounds = Somar(historico.SerieDe(Metricas.Saldo, Recorte.Geral)?.Jogador).Amostra;

    /// <summary>
    /// Leva uma conta por round para a medida das telas: 0,009 round a menos em cada um, com 21,5 por partida, são uns 2 a
    /// cada 10 partidas.
    /// </summary>
    public double RoundsEmDezPartidas => 10 * RoundsPorPartida;

    public double RoundsPorPartida => _rounds / historico.Partidas.Count;

    /// <summary>Quantas vezes por round jogado a situação aparece para ele: 0,5 é um round sim, um não.</summary>
    public double CasosPorRound(Metrica metrica, Recorte recorte) =>
        Somar(historico.SerieDe(metrica, recorte)?.Jogador).Amostra / _rounds;

    /// <summary>Quantas vezes a situação aparece em uma partida dele, em média.</summary>
    public double CasosPorPartida(Metrica metrica) => RoundsPorPartida * CasosPorRound(metrica, Recorte.Geral);

    /// <summary>Em que parte dos rounds ele entrou com a arma.</summary>
    public double RoundsCom(string arma) =>
        Somar(historico.SerieDe(Metricas.RoundsComArma[arma], Recorte.Geral)?.Jogador).Soma / _rounds;

    /// <summary>
    /// Um ponto de HS% por arma, que conta só os tiros em quem ele matou, vale menos que um ponto contado em todos os tiros,
    /// de onde sai o preço: a primeira conta dá números maiores para a mesma mira.
    /// </summary>
    public double Mira => DosOutros(Metricas.HeadshotsDasQuatro) is var nasKills and > 0
        ? SaldoPorUnidade(Metricas.TodosOsTirosDasQuatro, Metricas.SaldoComAsQuatro)
            * DosOutros(Metricas.TodosOsTirosDasQuatro) / nasKills
        : 0;

    public double Kill => DosOutros(Metricas.ValorDaKill);

    /// <summary>Entre vencer e perder um duelo há duas kills: a que ele deixa de fazer e a que ele dá.</summary>
    public double Duelo => 2 * Kill;

    /// <summary>Abrir o round com um a menos.</summary>
    public double FirstDeath(Lado lado) =>
        historico.Chances.Chance(lado, Estado.Inicial) - historico.Chances.Chance(lado, Estado.Inicial.SemUm(lado));

    /// <summary>Abrir o round com um a mais.</summary>
    public double FirstBlood(Lado lado) =>
        historico.Chances.Chance(lado, Estado.Inicial.SemUm(lado == Lado.Ataque ? Lado.Defesa : Lado.Ataque))
        - historico.Chances.Chance(lado, Estado.Inicial);

    /// <summary>Longe do time, a morte tem menos chance de trade.</summary>
    public double MorteIsolada =>
        Math.Max(0, DosOutros(Metricas.TradeComAliadoPerto) - DosOutros(Metricas.TradeEmMorteIsolada)) * Kill;

    public double CompraFraca =>
        Math.Max(0, DosOutros(Metricas.SaldoNaCompraCerta) - DosOutros(Metricas.SaldoNaCompraFraca));

    /// <summary>
    /// Quanto o saldo dos outros sobe quando a métrica sobe uma unidade, entre quem joga com o mesmo agente. Mostra o que
    /// anda junto, não a causa.
    /// </summary>
    public double SaldoPorUnidade(Metrica metrica, Metrica saldo)
    {
        if (historico.SerieDe(metrica, Recorte.Geral) is not { } x || historico.SerieDe(saldo, Recorte.Geral) is not { } y)
            return 0;

        var porAgente = new Dictionary<string, List<(double X, double Y, double Peso)>>();
        for (var i = 0; i < historico.Partidas.Count; i++)
        {
            foreach (var (lugar, jogador) in historico.Partidas[i].Dados.Jogadores.Index())
            {
                var (doX, doY) = (x.De(i, lugar), y.De(i, lugar));
                if (lugar == historico.Partidas[i].Lugar || jogador.Agente is not { } agente
                    || doX.Amostra == 0 || doY.Amostra == 0)
                {
                    continue;
                }

                if (!porAgente.TryGetValue(agente, out var casos))
                    porAgente[agente] = casos = [];

                casos.Add((doX.Valor, doY.Valor, doX.Amostra));
            }
        }

        double juntos = 0, sozinho = 0;
        foreach (var casos in porAgente.Values)
        {
            var peso = casos.Sum(c => c.Peso);
            var mediaX = casos.Sum(c => c.Peso * c.X) / peso;
            var mediaY = casos.Sum(c => c.Peso * c.Y) / peso;
            juntos += casos.Sum(c => c.Peso * (c.X - mediaX) * (c.Y - mediaY));
            sozinho += casos.Sum(c => c.Peso * (c.X - mediaX) * (c.X - mediaX));
        }

        return sozinho == 0 ? 0 : Math.Max(0, juntos / sozinho);
    }

    private double DosOutros(Metrica metrica) =>
        Somar(historico.SerieDe(metrica, Recorte.Geral)?.Outros) is { Amostra: > 0 } total ? total.Valor : 0;

    private static Razao Somar(Razao[]? porPartida) =>
        (porPartida ?? []).Aggregate(Razao.SemAmostra, (soma, r) => soma + r);
}
