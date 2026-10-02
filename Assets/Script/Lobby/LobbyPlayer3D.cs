using Fusion;
using OUTBREAK.Core;
using UnityEngine;
using TMPro;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Represents a player in the 3D Lobby. Synchronizes Name, Role, Ready status, and Selected Map.
    /// </summary>
    public class LobbyPlayer3D : NetworkBehaviour
    {
        [Networked, OnChangedRender(nameof(OnPlayerInfoChanged))]
        public string PlayerName { get; set; }

        [Networked, OnChangedRender(nameof(OnPlayerInfoChanged))]
        public PlayerRole Role { get; set; }

        [Networked, OnChangedRender(nameof(OnPlayerInfoChanged))]
        public NetworkBool IsReady { get; set; }

        [Networked, OnChangedRender(nameof(OnSelectedMapChanged))]
        public int SelectedMapIndex { get; set; }

        [Header("UI")]
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI roleText;

        public override void Spawned()
        {
            if (Object.HasInputAuthority)
            {
                // I am the local player
                string myName = GameSession.IsAuthenticated ? GameSession.CurrentUser.username : "Guest_" + Random.Range(1000, 9999);
                RpcSetPlayerInfo(myName);
            }

            // Nếu là Client mới kết nối vào phòng, tự động đồng bộ map hiện tại từ Host
            if (!Object.HasStateAuthority)
            {
                var hostPlayer = GetHostPlayer();
                if (hostPlayer != null)
                {
                    var mapMod = FindAnyObjectByType<LobbyMapModule>();
                    if (mapMod != null) mapMod.SetMapIndex(hostPlayer.SelectedMapIndex);
                }

                if (hostPlayer != null && LobbyNetworkUIBridge.Instance != null)
                {
                    LobbyNetworkUIBridge.Instance.ApplyMapSelectionVisual(hostPlayer.SelectedMapIndex);
                }
            }
            
            UpdateUI();
            if (LobbyNetworkUIBridge.Instance != null)
            {
                LobbyNetworkUIBridge.Instance.RefreshPlayerListUI();
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            base.Despawned(runner, hasState);
            if (LobbyNetworkUIBridge.Instance != null)
            {
                LobbyNetworkUIBridge.Instance.RefreshPlayerListUI();
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcSetPlayerInfo(string name)
        {
            PlayerName = name;
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcSetReady(NetworkBool ready)
        {
            IsReady = ready;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        public void RpcSetRole(PlayerRole newRole)
        {
            Role = newRole;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        public void RpcSyncSelectedMap(int mapIndex)
        {
            SelectedMapIndex = mapIndex;
            var mapModule = FindAnyObjectByType<LobbyMapModule>();
            if (mapModule != null) mapModule.SetMapIndex(mapIndex);

            if (LobbyNetworkUIBridge.Instance != null)
            {
                LobbyNetworkUIBridge.Instance.ApplyMapSelectionVisual(mapIndex);
            }
        }

        private void OnPlayerInfoChanged()
        {
            UpdateUI();
            var roster = FindAnyObjectByType<LobbyPlayerRosterModule>();
            if (roster != null) roster.RefreshRoster();

            if (LobbyNetworkUIBridge.Instance != null)
            {
                LobbyNetworkUIBridge.Instance.RefreshPlayerListUI();
            }
        }

        private void OnSelectedMapChanged()
        {
            var mapModule = FindAnyObjectByType<LobbyMapModule>();
            if (mapModule != null) mapModule.SetMapIndex(SelectedMapIndex);

            if (LobbyNetworkUIBridge.Instance != null)
            {
                LobbyNetworkUIBridge.Instance.ApplyMapSelectionVisual(SelectedMapIndex);
            }
        }

        public static LobbyPlayer3D GetHostPlayer()
        {
            var players = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            foreach (var p in players)
            {
                if (p.Object != null && p.Object.HasStateAuthority)
                    return p;
            }
            return null;
        }

        private void UpdateUI()
        {
            if (nameText != null)
                nameText.text = PlayerName;

            if (roleText != null)
                roleText.text = Role == PlayerRole.Unassigned ? "Đang chờ chia Role..." : Role.ToString();
        }
    }
}
