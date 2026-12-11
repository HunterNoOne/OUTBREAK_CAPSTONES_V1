using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Outbreak.Api.Services.Session;

namespace Outbreak.Api.Middleware;

public sealed class SessionWebSocketMiddleware
{
    private const string SessionPath = "/ws/session";

    private readonly RequestDelegate _next;
    private readonly ISessionCache _sessionCache;
    private readonly ISessionConnectionManager _connections;
    private readonly ILogger<SessionWebSocketMiddleware> _logger;

    public SessionWebSocketMiddleware(
        RequestDelegate next,
        ISessionCache sessionCache,
        ISessionConnectionManager connections,
        ILogger<SessionWebSocketMiddleware> logger)
    {
        _next = next;
        _sessionCache = sessionCache;
        _connections = connections;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.Equals(SessionPath, StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        string? uid = context.Request.Query["uid"].FirstOrDefault()
            ?? context.Request.Headers["X-User-Uid"].FirstOrDefault();
        string? sessionId = context.Request.Query["sessionId"].FirstOrDefault()
            ?? context.Request.Headers["X-Session-Id"].FirstOrDefault();

        using WebSocket socket = await context.WebSockets.AcceptWebSocketAsync();

        if (string.IsNullOrWhiteSpace(uid) || string.IsNullOrWhiteSpace(sessionId))
        {
            await RejectSocketAsync(
                socket,
                "session_mismatch",
                "Phiên đăng nhập không hợp lệ.",
                context.RequestAborted);
            return;
        }

        UserSessionState? state = await _sessionCache.GetAsync(uid, context.RequestAborted);
        if (state is { IsBanned: true })
        {
            _logger.LogWarning("Rejected WebSocket session for banned user uid={Uid}", uid);
            await RejectSocketAsync(
                socket,
                "banned",
                "Tài khoản của bạn đã bị khóa.",
                context.RequestAborted);
            return;
        }

        if (state is null
            || string.IsNullOrEmpty(state.ActiveSessionId)
            || !string.Equals(state.ActiveSessionId, sessionId, StringComparison.Ordinal))
        {
            _logger.LogWarning("Rejected WebSocket session mismatch for uid={Uid}", uid);
            await RejectSocketAsync(
                socket,
                "session_mismatch",
                "Tài khoản của bạn đã được đăng nhập từ một thiết bị khác.",
                context.RequestAborted);
            return;
        }

        await _connections.RegisterAsync(uid, sessionId, socket, context.RequestAborted);

        try
        {
            byte[] buffer = new byte[1024];
            while (socket.State == WebSocketState.Open && !context.RequestAborted.IsCancellationRequested)
            {
                WebSocketReceiveResult result = await socket.ReceiveAsync(buffer, context.RequestAborted);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    if (socket.State == WebSocketState.CloseReceived)
                    {
                        await socket.CloseAsync(
                            WebSocketCloseStatus.NormalClosure,
                            "Closed by client",
                            context.RequestAborted);
                    }
                    break;
                }
            }
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException)
        {
            _logger.LogDebug("WebSocket session loop ended for uid={Uid}: {Message}", uid, ex.Message);
        }
        finally
        {
            await _connections.UnregisterAsync(uid, socket);
        }
    }

    private async Task RejectSocketAsync(
        WebSocket socket,
        string reason,
        string message,
        CancellationToken ct)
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
                await socket.CloseAsync(
                    InMemorySessionConnectionManager.ResolveCloseStatus(reason),
                    reason,
                    ct);
            }
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or ObjectDisposedException)
        {
            _logger.LogDebug("WebSocket reject close ended with {Type}: {Message}", ex.GetType().Name, ex.Message);
        }
    }
}
