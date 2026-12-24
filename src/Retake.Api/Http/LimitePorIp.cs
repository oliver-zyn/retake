using System.Net;
using System.Net.Sockets;

namespace Retake.Api.Http;

/// <summary>Tantos por hora para cada IP. Vive só na memória: o IP não vai para log nem disco.</summary>
internal sealed class LimitePorIp(int porHora, TimeProvider relogio)
{
    private static readonly TimeSpan Janela = TimeSpan.FromHours(1);

    private readonly Lock _trava = new();
    private readonly Dictionary<IPAddress, Queue<DateTimeOffset>> _usos = [];

    /// <returns>Quanto falta para poder de novo, ou nulo quando pode agora, e já conta este.</returns>
    public TimeSpan? Contar(IPAddress ip)
    {
        var agora = relogio.GetUtcNow();
        var chave = Agrupar(ip);
        lock (_trava)
        {
            if (!_usos.TryGetValue(chave, out var usos))
                _usos[chave] = usos = [];

            Esquecer(usos, agora);
            if (usos.Count >= porHora)
                return usos.TryPeek(out var primeiro) ? primeiro + Janela - agora : Janela;

            usos.Enqueue(agora);
            return null;
        }
    }

    /// <summary>Tira da memória quem não usa há uma hora.</summary>
    public void Limpar()
    {
        var agora = relogio.GetUtcNow();
        lock (_trava)
        {
            foreach (var (ip, usos) in _usos.ToArray())
            {
                Esquecer(usos, agora);
                if (usos.Count == 0)
                    _usos.Remove(ip);
            }
        }
    }

    private static void Esquecer(Queue<DateTimeOffset> usos, DateTimeOffset agora)
    {
        while (usos.TryPeek(out var velho) && agora - velho >= Janela)
            usos.Dequeue();
    }

    /// <summary>Em IPv6, uma casa recebe um bloco /64 inteiro: contar endereço por endereço não limitaria ninguém.</summary>
    private static IPAddress Agrupar(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6)
            return ip.MapToIPv4();

        if (ip.AddressFamily != AddressFamily.InterNetworkV6)
            return ip;

        var bytes = ip.GetAddressBytes();
        bytes.AsSpan(8).Clear();
        return new IPAddress(bytes);
    }
}
