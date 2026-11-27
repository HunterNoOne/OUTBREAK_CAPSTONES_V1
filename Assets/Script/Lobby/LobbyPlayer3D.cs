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

        [Networked, OnChangedRender(nameof(OnMap2OwnershipChanged))]
        public NetworkBool HasPurchasedMap2 { get; set; }

        [Header("UI")]
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI roleText;

        private void OnEnable()
        {
            PlayerProfileManager.OnNicknameChanged -= HandleNicknameChanged;
            PlayerProfileManager.OnNicknameChanged += HandleNicknameChanged;
        }

        private void OnDisable()
        {
            PlayerProfileManager.OnNicknameChanged -= HandleNicknameChanged;
        }

        private void HandleNicknameChanged(string newName)
        {
            if (Object != null && Object.IsValid && (Object.HasInputAuthority || (Object.HasStateAuthority && Runner != null && Runner.IsServer)))
            {
                if (Object.HasStateAuthority)
                {
                    PlayerName = newName;
                }
                else
                {
                    RpcSetPlayerInfo(newName);
                }
            }
        }

        public override void Spawned()
        {
            if (Object.HasInputAuthority || (Object.HasStateAuthority && Runner != null && Runner.IsServer))
            {
                // I am the local player
                string myName = PlayerProfileManager.GetNickname();
                bool hasMap2 = LobbyShopManager.IsMapPurchased(1);

                if (Object.HasStateAuthority)
                {
                    PlayerName = myName;
                    HasPurchasedMap2 = hasMap2;
                }
                else
                {
                    RpcSetPlayerInfo(myName);
                    RpcSetMap2Purchased(hasMap2);
                }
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

            }
            
            UpdateUI();
            var rosterInit = FindAnyObjectByType<LobbyPlayerRosterModule>();
            if (rosterInit != null) rosterInit.RefreshRoster();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            base.Despawned(runner, hasState);
            var roster = FindAnyObjectByType<LobbyPlayerRosterModule>();
            if (roster != null) roster.RefreshRoster();
        }

        [Rpc(RpcSources.InputAuthority | RpcSources.StateAuthority, RpcTargets.StateAuthority)]
        public void RpcSetPlayerInfo(string name)
        {
            PlayerName = name;
        }

        [Rpc(RpcSources.InputAuthority | RpcSources.StateAuthority, RpcTargets.StateAuthority)]
        public void RpcSetReady(NetworkBool ready)
        {
            IsReady = ready;
        }

        [Rpc(RpcSources.InputAuthority | RpcSources.StateAuthority, RpcTargets.StateAuthority)]
        public void RpcSetMap2Purchased(NetworkBool purchased)
        {
            HasPurchasedMap2 = purchased;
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
        }

        private void OnPlayerInfoChanged()
        {
            UpdateUI();
            var roster = FindAnyObjectByType<LobbyPlayerRosterModule>();
            if (roster != null) roster.RefreshRoster();
        }

        private void OnSelectedMapChanged()
        {
            var mapModule = FindAnyObjectByType<LobbyMapModule>();
            if (mapModule != null) mapModule.SetMapIndex(SelectedMapIndex);
        }

        private void OnMap2OwnershipChanged()
        {
            var matchStart = FindAnyObjectByType<LobbyMatchStartModule>();
            if (matchStart != null) matchStart.RefreshMatchButtonState();
        }

        public static void SyncLocalMap2OwnershipToNetwork()
        {
            bool hasMap2 = LobbyShopManager.IsMapPurchased(1);
            var players = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            if (players != null)
            {
                foreach (var p in players)
                {
                    if (p != null && p.Object != null && p.Object.IsValid)
                    {
                        if (p.Object.HasInputAuthority || (p.Object.HasStateAuthority && p.Runner != null && p.Runner.IsServer))
                        {
                            if (p.Object.HasStateAuthority)
                            {
                                p.HasPurchasedMap2 = hasMap2;
                            }
                            else
                            {
                                p.RpcSetMap2Purchased(hasMap2);
                            }
                            break;
                        }
                    }
                }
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
                roleText.text = Role == PlayerRole.Unassigned ? "Waiting for assigning Role..." : Role.ToString();
        }
    }
}
