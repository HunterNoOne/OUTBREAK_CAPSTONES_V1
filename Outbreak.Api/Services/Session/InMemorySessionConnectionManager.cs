using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace Outbreak.Api.Services.Session;

public sealed class InMemorySessionConnectionManager : ISessionConnectionManager
{
    public const WebSocketCloseStatus CloseStatusSessionMismatch = (WebSocketCloseStatus)4001;
    public const WebSocketCloseStatus CloseStatusBanned = (WebSocketCloseStatus)4003;

    private sealed record ActiveConnection(string SessionId, WebSocket Socket);

    private readonly ConcurrentDictionary<string, ActiveConnection> _connections = new(StringComparer.Ordinal);
    private readonly ILogger<InMemorySessionConnectionManager> _logger;

    public InMemorySessionConnectionManager(ILogger<InMemorySessionConnectionManager> logger)
    {
        _logger = logger;
    }

    public async Task RegisterAsync(string uid, string sessionId, WebSocket socket, CancellationToken ct = default)
    {
        ActiveConnection? previous = null;
        _connections.AddOrUpdate(
            uid,
            _ => new ActiveConnection(sessionId, socket),
            (_, existing) =>
            {
                previous = existing;
                return new ActiveConnection(sessionId, socket);
            });

        if (previous is not null && !ReferenceEquals(previous.Socket, socket))
        {
            if (string.Equals(previous.SessionId, sessionId, StringComparison.Ordinal))
            {
                try
                {
                    if (previous.Socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
                        await previous.Socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Replaced by reconnect", ct);
                }
                catch { }
            }
            else
            {
                await SendKickAndCloseAsync(previous.Socket, "session_mismatch",
                    "Tài khoản của bạn đã được đăng nhập từ một thiết bị khác.", ct);
            }
        }
    }

    public Task UnregisterAsync(string uid, WebSocket socket)
    {
        if (_connections.TryGetValue(uid, out var current) && ReferenceEquals(current.Socket, socket))
        {
            _connections.TryRemove(new KeyValuePair<string, ActiveConnection>(uid, current));
        }

        return Task.CompletedTask;
    }

    public async Task KickAsync(string uid, string reason, string message, CancellationToken ct = default)
    {
        if (!_connections.TryRemove(uid, out var connection))
            return;

        await SendKickAndCloseAsync(connection.Socket, reason, message, ct);
    }

    public async Task SendToUserAsync(string uid, object payload, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(uid) || !_connections.TryGetValue(uid, out var connection))
            return;

        if (connection.Socket.State != WebSocketState.Open)
            return;

        try
        {
            byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(payload);
            await connection.Socket.SendAsync(bytes, WebSocketMessageType.Text, endOfMessage: true, ct);
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or ObjectDisposedException)
        {
            _logger.LogDebug("[SessionWS] SendToUserAsync failed for uid={Uid}: {Message}", uid, ex.Message);
        }
    }

    public async Task BroadcastAsync(string type, string message, CancellationToken ct = default)
    {
        string payload = JsonSerializer.Serialize(new { type, message });
        byte[] bytes = Encoding.UTF8.GetBytes(payload);
        var segment = new ArraySegment<byte>(bytes);
        int sent = 0;

        foreach (var kvp in _connections)
        {
            var socket = kvp.Value.Socket;
            if (socket.State != WebSocketState.Open) continue;
            try
            {
                await socket.SendAsync(segment, WebSocketMessageType.Text, endOfMessage: true, ct);
                sent++;
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "[SessionWS] Broadcast failed for uid={Uid}", kvp.Key);
            }
        }

        _logger.LogInformation("[SessionWS] Broadcast '{Type}' to {Sent}/{Total} connected clients.", type, sent, _connections.Count);
    }

    public bool IsOnline(string uid)
    {
        return _connections.TryGetValue(uid, out var connection)
            && connection.Socket.State == WebSocketState.Open;
    }

    public static WebSocketCloseStatus ResolveCloseStatus(string reason)
    {
        return string.Equals(reason, "banned", StringComparison.OrdinalIgnoreCase)
            ? CloseStatusBanned
            : CloseStatusSessionMismatch;
    }

    public async Task SendKickAndCloseAsync(
        WebSocket socket,
        string reason,
        string message,
        CancellationToken ct = default)
    {
        if (socket.State is not (WebSocketState.Open or WebSocketState.CloseReceived))
            return;

        try
        {
            string payload = JsonSerializer.Serialize(new
            {
                type = "kicked",
                reason,
                message
            });
            byte[] bytes = Encoding.UTF8.GetBytes(payload);

            if (socket.State == WebSocketState.Open)
            {
                await socket.SendAsync(bytes, WebSocketMessageType.Text, endOfMessage: true, ct);
            }

            if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
            {
                await socket.CloseAsync(ResolveCloseStatus(reason), reason, ct);
            }
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or ObjectDisposedException)
        {
            _logger.LogDebug("WebSocket kick/close ended with {Type}: {Message}", ex.GetType().Name, ex.Message);
        }
    }
}
