using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OUTBREAK.Lobby.QuizBattle
{
    /// <summary>
    /// Standalone scene manager for Scene_QuizBattle.
    /// Auto-opens QuizBattleController, handles 1v1 Quick Matchmaking via Photon Fusion
    /// (separate CustomLobbyName "QuizBattle1v1", max 2 players), and returns to Trieu_Lobby_V3 on Close.
    /// </summary>
    public class QuizBattleStandaloneManager : MonoBehaviour, INetworkRunnerCallbacks
    {
        [SerializeField] private QuizBattleController controller;
        [SerializeField] private string returnSceneName = "Trieu_Lobby_V3";
        [SerializeField] private string matchmakingLobbyName = "QuizBattle1v1";

        private NetworkRunner _runner;
        private bool _isConnecting;
        private bool _matchStarted;

        private void Start()
        {
            if (controller == null)
                controller = FindFirstObjectByType<QuizBattleController>(FindObjectsInactive.Include);

            if (controller == null) return;
            controller.OnModalClosed += HandleModalClosed;
            controller.OnLocalPvpReadyChanged += HandleStandalonePvpReady;
            controller.Open();
        }

        private void OnDestroy()
        {
            if (controller != null)
            {
                controller.OnModalClosed -= HandleModalClosed;
                controller.OnLocalPvpReadyChanged -= HandleStandalonePvpReady;
            }
            _ = ShutdownRunnerAsync();
        }

        private void HandleModalClosed()
        {
            _ = ReturnToLobbyAsync();
        }

        private void HandleStandalonePvpReady(bool ready)
        {
            if (ready) _ = StartQuickMatchAsync();
            else _ = ShutdownRunnerAsync();
        }

        private async Task StartQuickMatchAsync()
        {
            if (_isConnecting) return;
            _isConnecting = true;
            _matchStarted = false;

            try
            {
                await ShutdownRunnerAsync();

                var go = new GameObject("QuizBattle_QuickMatchRunner");
                _runner = go.AddComponent<NetworkRunner>();
                _runner.ProvideInput = false;
                _runner.AddCallbacks(this);

                var result = await _runner.StartGame(new StartGameArgs
                {
                    GameMode = GameMode.AutoHostOrClient,
                    CustomLobbyName = matchmakingLobbyName,
                    PlayerCount = 2,
                    SceneManager = go.AddComponent<NetworkSceneManagerDefault>()
                });

                if (!result.Ok)
                {
                    Debug.LogWarning($"[QuizBattleStandalone] QuickMatch failed: {result.ShutdownReason}");
                    await ShutdownRunnerAsync();
                }
            }
            finally
            {
                _isConnecting = false;
            }
        }

        private async Task ShutdownRunnerAsync()
        {
            if (_runner == null) return;
            var r = _runner;
            _runner = null;
            _matchStarted = false;
            if (r.IsRunning) await r.Shutdown();
            if (r != null) Destroy(r.gameObject);
        }

        private async Task ReturnToLobbyAsync()
        {
            await ShutdownRunnerAsync();
            SceneManager.LoadScene(returnSceneName);
        }

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            int count = 0;
            foreach (var _ in runner.ActivePlayers) count++;
            if (count >= 2 && !_matchStarted && controller != null)
            {
                _matchStarted = true;
                QuizBattleNetworkBridge.RPC_SetPvpReady(runner, runner.LocalPlayer, true);
            }
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            if (_matchStarted && controller != null && controller.IsMatchActive && controller.IsPvpMode)
                controller.ReceiveRemoteForfeit();
        }

        public void OnInput(NetworkRunner runner, NetworkInput input) { }
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) { }
        public void OnConnectedToServer(NetworkRunner runner) { }
        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data) { }
        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
        public void OnSceneLoadDone(NetworkRunner runner) { }
        public void OnSceneLoadStart(NetworkRunner runner) { }
        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    }
}
