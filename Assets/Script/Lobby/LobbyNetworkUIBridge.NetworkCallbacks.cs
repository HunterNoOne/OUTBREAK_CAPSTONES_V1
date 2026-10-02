using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using TMPro;
using UnityEngine;

namespace OUTBREAK.Lobby
{
    public partial class LobbyNetworkUIBridge : INetworkRunnerCallbacks
    {

        #region INetworkRunnerCallbacks Implementation

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            Debug.Log($"<color=#00F5FF>[LobbyUIBridge] OnPlayerJoined: {player}</color>");
            RegisterRunnerCallbacks(runner);
            EnsureSingleAudioListener();
            RefreshPlayerListUI();

            // Nếu là Host và có người chơi khác tham gia, đồng bộ ngay Map hiện tại tới người chơi đó
            if (runner != null && runner.IsServer && player != runner.LocalPlayer)
            {
                try
                {
                    var key = ReliableKey.FromInts(1337, 0, 0, 0);
                    byte[] payload = new byte[] { (byte)lastSyncedMapIndex };
                    runner.SendReliableDataToPlayer(player, key, payload);
                    Debug.Log($"<color=#00F5FF>[LobbyUIBridge] Host đã gửi map hiện tại ({lastSyncedMapIndex + 1}) tới người chơi mới {player.PlayerId}</color>");
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[LobbyUIBridge] Lỗi gửi map ban đầu: {ex.Message}");
                }
            }
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            Debug.Log($"<color=#FF5555>[LobbyUIBridge] OnPlayerLeft: {player}</color>");
            EnsureSingleAudioListener();
            RefreshPlayerListUI();
        }

        public void OnInput(NetworkRunner runner, NetworkInput input) { }
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
        {
            Debug.Log($"<color=#FF5555>[LobbyUIBridge] OnShutdown: {shutdownReason}</color>");
            SetLobbyState(false);
        }
        void INetworkRunnerCallbacks.OnConnectedToServer(NetworkRunner runner)
        {
            Debug.Log("<color=#00F5FF>[LobbyUIBridge] OnConnectedToServer</color>");
            RegisterRunnerCallbacks(runner);
            RefreshPlayerListUI();

            // Phía Client: Gửi tín hiệu hỏi Host về Map hiện tại
            if (runner != null && !runner.IsServer)
            {
                try
                {
                    var key = ReliableKey.FromInts(1338, 0, 0, 0);
                    runner.SendReliableDataToServer(key, new byte[] { 1 });
                    Debug.Log("<color=#00F5FF>[LobbyUIBridge] Client đã gửi yêu cầu đồng bộ Map tới Host.</color>");
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[LobbyUIBridge] Lỗi gửi yêu cầu map tới Host: {ex.Message}");
                }
            }
        }
        void INetworkRunnerCallbacks.OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
        {
            Debug.Log($"<color=#FF5555>[LobbyUIBridge] OnDisconnectedFromServer: {reason}</color>");
            SetLobbyState(false);
        }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
        {
            Debug.LogError($"[LobbyUIBridge] OnConnectFailed: {reason}");
            SetLobbyState(false);
        }
        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data)
        {
            int k0, k1, k2, k3;
            key.GetInts(out k0, out k1, out k2, out k3);

            if (k0 == 1337 && data.Array != null && data.Count > 0)
            {
                int mapIdx = data.Array[data.Offset];
                Debug.Log($"<color=#00F5FF>[LobbyUIBridge] Phía Client nhận đồng bộ Map {mapIdx + 1} từ Host qua Photon ReliableData.</color>");
                UpdateMapSelectionVisual(mapIdx);
            }
            else if (k0 == 1338 && runner != null && runner.IsServer)
            {
                try
                {
                    var keyOut = ReliableKey.FromInts(1337, 0, 0, 0);
                    byte[] payload = new byte[] { (byte)lastSyncedMapIndex };
                    runner.SendReliableDataToPlayer(player, keyOut, payload);
                    Debug.Log($"<color=#00F5FF>[LobbyUIBridge] Host đã trả lời Map {lastSyncedMapIndex + 1} cho Player {player.PlayerId}.</color>");
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[LobbyUIBridge] Lỗi gửi phản hồi map: {ex.Message}");
                }
            }
        }
        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
        public void OnSceneLoadDone(NetworkRunner runner) { }
        public void OnSceneLoadStart(NetworkRunner runner) { }
        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }

        #endregion
    }
}