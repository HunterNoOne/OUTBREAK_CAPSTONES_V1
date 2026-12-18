using System;
using System.Threading;
using System.Threading.Tasks;

public interface ISessionTransport
{
    event Action<string, string> OnKicked;
    Task ConnectAsync(string wsUrl, CancellationToken ct);
    Task DisconnectAsync();
}
