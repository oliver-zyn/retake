using System.Collections;
using Retake.Api.Arquivos;
using Retake.Api.Jogadores;

namespace Retake.Testes.Api;

public class FaxinaTestes
{
    private const string Fulano = "Fulano de Tal#BR1";
    private const string Beltrano = "Beltrano#0001";

    [Fact]
    public async Task Quem_volta_durante_a_limpeza_nao_e_apagado()
    {
        await using var servidor = await Servidor.Abrir();
        var (sumido, voltou) = await DoisSumidos(servidor);
        var (registro, fila) = (servidor.Servico<Registro>(), servidor.Servico<Fila>());
        var agora = servidor.Relogio.GetUtcNow();
        servidor.Henrik.ForaDoAr = true;
        using var aviso = sumido.Fim.Token.Register(() =>
        {
            voltou.Mudar(f => f.Visitada(agora));
            Assert.True(fila.Entrar(new Busca(voltou.Ficha.Conta.Nick, voltou)));
        });

        servidor.Servico<Faxina>().Limpar();

        Assert.True(sumido.Apagado);
        Assert.Same(voltou, Assert.Single(registro.Todos));
        Assert.Single(servidor.Pastas);
        Assert.Equal(3, servidor.Salvas());
        Assert.NotNull(fila.De(voltou));
        Assert.Contains(servidor.Log, l => l.Contains(" 1 jogadores sem visita", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Quem_sai_por_outro_caminho_e_volta_durante_a_limpeza_nao_perde_os_dados_novos()
    {
        await using var servidor = await Servidor.Abrir();
        var (sumido, voltou) = await DoisSumidos(servidor);
        var registro = servidor.Servico<Registro>();
        Acompanhado? novo = null;
        using var aviso = sumido.Fim.Token.Register(() =>
        {
            var conta = voltou.Ficha.Conta;
            Assert.True(registro.Apagar(voltou));
            novo = registro.Registrar(conta, conta.Nick, new Dictionary<string, DateTimeOffset>());
        });

        servidor.Servico<Faxina>().Limpar();

        Assert.Same(novo, Assert.Single(registro.Todos));
        Assert.Single(servidor.Pastas);
        Assert.Contains(servidor.Log, l => l.Contains(" 1 jogadores sem visita", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Atualizar_de_quem_acabou_de_ser_apagado_nao_entra_na_fila()
    {
        await using var servidor = await Servidor.Abrir();
        servidor.Henrik.CriarOco(Fulano, 3);
        var navegador = servidor.Navegador();
        await navegador.AnalisarAteOFim(Fulano);
        var (registro, fila) = (servidor.Servico<Registro>(), servidor.Servico<Fila>());
        await Espera.Ate(() => fila.Quantas == 0, "a busca acabar");
        servidor.Relogio.Pular(TimeSpan.FromMinutes(6));

        // Sem quem consuma a fila, o que entrar nela fica à vista
        await servidor.Servico<Buscador>().StopAsync(TestContext.Current.CancellationToken);

        // Apaga logo depois de a autorização ser conferida, e antes de a trava do jogador ser pega
        var jogador = registro.Todos[0];
        var autorizacoes = new AoTerminarDeLer<Autorizacao>([.. jogador.Ficha.Autorizacoes]);
        jogador.Mudar(f => f with { Autorizacoes = autorizacoes });
        autorizacoes.Gancho = () => registro.Apagar(jogador);

        var resposta = await navegador.Atualizar(Fulano);

        Assert.True(jogador.Apagado);
        Assert.Equal("semAutorizacao", resposta.Erro);
        Assert.Equal(0, fila.Quantas);
    }

    /// <returns>Os dois na ordem em que a limpeza os vê.</returns>
    private static async Task<(Acompanhado, Acompanhado)> DoisSumidos(Servidor servidor)
    {
        foreach (var nick in (string[])[Fulano, Beltrano])
        {
            servidor.Henrik.CriarOco(nick, 3);
            await servidor.Navegador().AnalisarAteOFim(nick);
        }

        await Espera.Ate(
            () => servidor.Servico<Fila>().Quantas == 0 && !servidor.Servico<Analista>().Ocupado, "a busca e a análise acabarem");

        // Sem adiantar o relógio, que dispararia também a faxina de hora em hora
        var todos = servidor.Servico<Registro>().Todos;
        var agora = servidor.Relogio.GetUtcNow();
        foreach (var jogador in todos)
            jogador.Mudar(f => f with { VisitadoEm = agora.AddDays(-31) });

        return (todos[0], todos[1]);
    }

    /// <summary>Roda o gancho uma vez, quando alguém acaba de percorrer a lista.</summary>
    private sealed class AoTerminarDeLer<T>(T[] itens) : IReadOnlyList<T>
    {
        public Action? Gancho { get; set; }

        public int Count => itens.Length;

        public T this[int index] => itens[index];

        public IEnumerator<T> GetEnumerator()
        {
            try
            {
                foreach (var item in itens)
                    yield return item;
            }
            finally
            {
                var gancho = Gancho;
                Gancho = null;
                gancho?.Invoke();
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
