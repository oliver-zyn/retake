using Microsoft.Extensions.Configuration;
using Retake.Api;

namespace Retake.Testes.Api;

public class ConfiguracaoTestes
{
    [Theory]
    [InlineData(null, "http://localhost:3284")]
    [InlineData(" ", "http://localhost:3284")]
    [InlineData("8080", "http://*:8080")]
    public void Escuta_na_porta_que_mandarem_e_sem_ela_so_neste_computador(string? porta, string esperada) =>
        Assert.Equal(esperada, Ler("PORT", porta).Escuta);

    [Theory]
    [InlineData("abc")]
    [InlineData("-1")]
    public void Numero_errado_e_dito_ao_abrir(string porta) =>
        Assert.Contains("PORT", Assert.Throws<InvalidOperationException>(() => Ler("PORT", porta)).Message, StringComparison.Ordinal);

    private static Configuracao Ler(string nome, string? valor) =>
        Configuracao.Ler(new ConfigurationBuilder().AddInMemoryCollection([new(nome, valor)]).Build());
}
