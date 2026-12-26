using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public sealed class WebSocketSessionTransport : ISessionTransport
{
    private const int CloseCodeSessionMismatch = 4001;
    private const int CloseCodeBanned = 4003;
    private const int ReceiveBufferSize = 4096;

    [Serializable]
    private class SessionServerMessage
    {
        public string type;
        public string reason;
        public string message;
        public int coins = -1;
        public string source;
        public long orderCode;
    }

    public event Action<string, string> OnKicked;
    public static event Action OnShopCatalogUpdated;
    public static event Action<int, string, long> OnCoinsUpdated;

    private readonly ExponentialBackoffPolicy _backoff;
    private readonly object _socketLock = new object();
    private ClientWebSocket _activeSocket;

    public WebSocketSessionTransport(ExponentialBackoffPolicy backoff = null)
    {
        _backoff = backoff ?? new ExponentialBackoffPolicy();
    }

    public async Task ConnectAsync(string wsUrl, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(wsUrl))
            return;

        _backoff.Reset();
        var uri = new Uri(wsUrl);

        while (!ct.IsCancellationRequested)
        {
            using var socket = new ClientWebSocket();
            SetActiveSocket(socket);

            try
            {
                await socket.ConnectAsync(uri, ct).ConfigureAwait(false);
                _backoff.Reset();

                bool shouldStop = await ReceiveLoopAsync(socket, ct).ConfigureAwait(false);
                if (shouldStop)
                    return;
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[WebSocketSessionTransport] Connection error: {ex.Message}");
            }
            finally
            {
                ClearActiveSocket(socket);
            }

            if (ct.IsCancellationRequested)
                return;

            TimeSpan delay = _backoff.NextDelay();
            try
            {
                await Task.Delay(delay, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    public async Task DisconnectAsync()
    {
        ClientWebSocket socket;
        lock (_socketLock)
        {
            socket = _activeSocket;
            _activeSocket = null;
        }

        if (socket == null)
            return;

        try
        {
            if (socket.State == WebSocketState.Open || socket.State == WebSocketState.CloseReceived)
            {
                using var closeCts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client disconnect", closeCts.Token)
                    .ConfigureAwait(false);
            }
        }
        catch
        {
        }
    }

    private async Task<bool> ReceiveLoopAsync(ClientWebSocket socket, CancellationToken ct)
    {
        var buffer = new byte[ReceiveBufferSize];

        while (socket.State == WebSocketState.Open && !ct.IsCancellationRequested)
        {
            using var ms = new MemoryStream();
            WebSocketReceiveResult result;

            do
            {
                result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), ct).ConfigureAwait(false);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    return HandleCloseStatus(result.CloseStatus ?? socket.CloseStatus, result.CloseStatusDescription ?? socket.CloseStatusDescription);
                }

                if (result.Count > 0)
                    ms.Write(buffer, 0, result.Count);
            }
            while (!result.EndOfMessage);

            if (result.MessageType == WebSocketMessageType.Text)
            {
                string payload = Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length);
                if (TryHandleKickedMessage(payload))
                    return true;
            }
        }

        if (socket.CloseStatus.HasValue)
            return HandleCloseStatus(socket.CloseStatus, socket.CloseStatusDescription);

        return false;
    }

    private bool TryHandleKickedMessage(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return false;

        try
        {
            SessionServerMessage msg = JsonUtility.FromJson<SessionServerMessage>(json);
            if (msg != null && string.Equals(msg.type, "kicked", StringComparison.OrdinalIgnoreCase))
            {
                OnKicked?.Invoke(msg.reason ?? string.Empty, msg.message ?? string.Empty);
                return true;
            }
            if (msg != null && string.Equals(msg.type, "shop_catalog_updated", StringComparison.OrdinalIgnoreCase))
            {
                Debug.Log("[WebSocketSessionTransport] Received shop_catalog_updated push from server!");
                OnShopCatalogUpdated?.Invoke();
                return false;
            }
            if (msg != null && string.Equals(msg.type, "coins_updated", StringComparison.OrdinalIgnoreCase) && msg.coins >= 0)
            {
                Debug.Log($"[WebSocketSessionTransport] Received coins_updated push: {msg.coins} (source={msg.source}, order={msg.orderCode})");
                OnCoinsUpdated?.Invoke(msg.coins, msg.source ?? string.Empty, msg.orderCode);
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[WebSocketSessionTransport] Failed to parse message: {ex.Message}");
        }

        return false;
    }

    private bool HandleCloseStatus(WebSocketCloseStatus? status, string description)
    {
        if (!status.HasValue)
            return false;

        int code = (int)status.Value;
        if (code == CloseCodeSessionMismatch)
        {
            OnKicked?.Invoke("session_mismatch", description ?? string.Empty);
            return true;
        }

        if (code == CloseCodeBanned)
        {
            OnKicked?.Invoke("banned", description ?? string.Empty);
            return true;
        }

        return false;
    }

    private void SetActiveSocket(ClientWebSocket socket)
    {
        lock (_socketLock)
        {
            _activeSocket = socket;
        }
    }

    private void ClearActiveSocket(ClientWebSocket socket)
    {
        lock (_socketLock)
        {
            if (ReferenceEquals(_activeSocket, socket))
                _activeSocket = null;
        }
    }
}
