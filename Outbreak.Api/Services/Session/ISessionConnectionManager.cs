using System.Net.WebSockets;

namespace Outbreak.Api.Services.Session;

public interface ISessionConnectionManager
{
    Task RegisterAsync(string uid, string sessionId, WebSocket socket, CancellationToken ct = default);
    Task UnregisterAsync(string uid, WebSocket socket);
    Task KickAsync(string uid, string reason, string message, CancellationToken ct = default);
    Task SendToUserAsync(string uid, object payload, CancellationToken ct = default);
    Task BroadcastAsync(string type, string message, CancellationToken ct = default);
    bool IsOnline(string uid);
}
