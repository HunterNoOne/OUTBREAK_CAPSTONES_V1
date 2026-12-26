using System;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Outbreak.Api.Services;
using Outbreak.Api.Services.Session;
using Xunit;

namespace Outbreak.Api.Tests;

public class SessionManagementTests
{
    [Fact]
    public async Task MemorySessionCache_GetAsync_CachesResultOnMiss()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        int loaderCalls = 0;
        var cache = new MemorySessionCache(memoryCache, (uid, _) =>
        {
            loaderCalls++;
            return Task.FromResult<UserSessionState?>(new UserSessionState("sess-1", false));
        });

        var first = await cache.GetAsync("uid-1");
        var second = await cache.GetAsync("uid-1");

        Assert.NotNull(first);
        Assert.Equal("sess-1", first!.ActiveSessionId);
        Assert.False(first.IsBanned);
        Assert.Equal(first, second);
        Assert.Equal(1, loaderCalls);
    }

    [Fact]
    public async Task MemorySessionCache_SetAndInvalidate_UpdatesAndClearsCache()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        int loaderCalls = 0;
        var cache = new MemorySessionCache(memoryCache, (uid, _) =>
        {
            loaderCalls++;
            return Task.FromResult<UserSessionState?>(new UserSessionState($"loaded-{loaderCalls}", true));
        });

        cache.Set("uid-1", new UserSessionState("manual-sess", false));
        var fromSet = await cache.GetAsync("uid-1");
        Assert.Equal("manual-sess", fromSet?.ActiveSessionId);
        Assert.Equal(0, loaderCalls);

        cache.Invalidate("uid-1");
        var afterInvalidate = await cache.GetAsync("uid-1");
        Assert.Equal("loaded-1", afterInvalidate?.ActiveSessionId);
        Assert.True(afterInvalidate?.IsBanned);
        Assert.Equal(1, loaderCalls);
    }

    [Fact]
    public async Task ConnectionManager_RegisterKickAndUnregister_ManagesLifecycleAndCloseCodes()
    {
        var manager = new InMemorySessionConnectionManager(NullLogger<InMemorySessionConnectionManager>.Instance);
        var socket = new FakeWebSocket();

        await manager.RegisterAsync("uid-1", "sess-1", socket);
        Assert.True(manager.IsOnline("uid-1"));

        await manager.KickAsync("uid-1", "session_mismatch", "Logged in elsewhere");

        Assert.False(manager.IsOnline("uid-1"));
        Assert.Equal(InMemorySessionConnectionManager.CloseStatusSessionMismatch, socket.ClosedStatus);
        Assert.Equal("session_mismatch", socket.ClosedDescription);
        Assert.Single(socket.SentMessages);

        using var doc = JsonDocument.Parse(socket.SentMessages[0]);
        Assert.Equal("kicked", doc.RootElement.GetProperty("type").GetString());
        Assert.Equal("session_mismatch", doc.RootElement.GetProperty("reason").GetString());
        Assert.Equal("Logged in elsewhere", doc.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public async Task ConnectionManager_KickBanned_UsesCloseCode4003()
    {
        var manager = new InMemorySessionConnectionManager(NullLogger<InMemorySessionConnectionManager>.Instance);
        var socket = new FakeWebSocket();

        await manager.RegisterAsync("uid-ban", "sess-ban", socket);
        await manager.KickAsync("uid-ban", "banned", "Account banned");

        Assert.False(manager.IsOnline("uid-ban"));
        Assert.Equal(InMemorySessionConnectionManager.CloseStatusBanned, socket.ClosedStatus);
    }

    [Fact]
    public async Task ConnectionManager_UnregisterStaleSocket_DoesNotRemoveNewerSocket()
    {
        var manager = new InMemorySessionConnectionManager(NullLogger<InMemorySessionConnectionManager>.Instance);
        var oldSocket = new FakeWebSocket();
        var newSocket = new FakeWebSocket();

        await manager.RegisterAsync("uid-1", "sess-1", oldSocket);
        await manager.RegisterAsync("uid-1", "sess-2", newSocket);

        Assert.Equal(InMemorySessionConnectionManager.CloseStatusSessionMismatch, oldSocket.ClosedStatus);
        Assert.True(manager.IsOnline("uid-1"));

        await manager.UnregisterAsync("uid-1", oldSocket);
        Assert.True(manager.IsOnline("uid-1"));

        await manager.UnregisterAsync("uid-1", newSocket);
        Assert.False(manager.IsOnline("uid-1"));
    }

    [Fact]
    public async Task FirebaseRequestAuthenticator_WithValidSession_ReturnsUid()
    {
        var fakeCache = new StubSessionCache(new Dictionary<string, UserSessionState>
        {
            ["uid-1"] = new("sess-1", false)
        });
        var authenticator = new FirebaseRequestAuthenticator(fakeCache, null!, NullLogger<FirebaseRequestAuthenticator>.Instance);

        var context = new DefaultHttpContext();
        context.Request.Headers["X-User-Uid"] = "uid-1";
        context.Request.Headers["X-Session-Id"] = "sess-1";

        string? result = await authenticator.AuthenticateAsync(context.Request);
        Assert.Equal("uid-1", result);
    }

    [Fact]
    public async Task FirebaseRequestAuthenticator_WithMismatchedOrBannedSession_ReturnsNull()
    {
        var fakeCache = new StubSessionCache(new Dictionary<string, UserSessionState>
        {
            ["uid-1"] = new("sess-current", false),
            ["uid-banned"] = new("sess-banned", true)
        });
        var authenticator = new FirebaseRequestAuthenticator(fakeCache, null!, NullLogger<FirebaseRequestAuthenticator>.Instance);

        var mismatchContext = new DefaultHttpContext();
        mismatchContext.Request.Headers["X-User-Uid"] = "uid-1";
        mismatchContext.Request.Headers["X-Session-Id"] = "sess-old";
        Assert.Null(await authenticator.AuthenticateAsync(mismatchContext.Request));

        var bannedContext = new DefaultHttpContext();
        bannedContext.Request.Headers["X-User-Uid"] = "uid-banned";
        bannedContext.Request.Headers["X-Session-Id"] = "sess-banned";
        Assert.Null(await authenticator.AuthenticateAsync(bannedContext.Request));
    }

    private sealed class StubSessionCache : ISessionCache
    {
        private readonly Dictionary<string, UserSessionState> _store;

        public StubSessionCache(Dictionary<string, UserSessionState> store)
        {
            _store = store;
        }

        public Task<UserSessionState?> GetAsync(string uid, CancellationToken ct = default)
        {
            return Task.FromResult(_store.TryGetValue(uid, out var state) ? state : null);
        }

        public void Set(string uid, UserSessionState state) => _store[uid] = state;

        public void Invalidate(string uid) => _store.Remove(uid);
    }

    private sealed class FakeWebSocket : WebSocket
    {
        private WebSocketState _state = WebSocketState.Open;

        public List<string> SentMessages { get; } = new();
        public WebSocketCloseStatus? ClosedStatus { get; private set; }
        public string? ClosedDescription { get; private set; }

        public override WebSocketCloseStatus? CloseStatus => ClosedStatus;
        public override string? CloseStatusDescription => ClosedDescription;
        public override WebSocketState State => _state;
        public override string? SubProtocol => null;

        public override void Abort() => _state = WebSocketState.Aborted;

        public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken)
        {
            ClosedStatus = closeStatus;
            ClosedDescription = statusDescription;
            _state = WebSocketState.Closed;
            return Task.CompletedTask;
        }

        public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken)
            => CloseAsync(closeStatus, statusDescription, cancellationToken);

        public override void Dispose() => _state = WebSocketState.Closed;

        public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken)
            => Task.FromResult(new WebSocketReceiveResult(0, WebSocketMessageType.Close, true));

        public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken)
        {
            SentMessages.Add(Encoding.UTF8.GetString(buffer.Array!, buffer.Offset, buffer.Count));
            return Task.CompletedTask;
        }
    }
}
