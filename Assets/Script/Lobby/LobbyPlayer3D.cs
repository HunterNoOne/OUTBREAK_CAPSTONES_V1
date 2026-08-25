using Fusion;
using OUTBREAK.Core;
using UnityEngine;
using TMPro;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Represents a player in the 3D Lobby. Synchronizes Name and Role.
    /// </summary>
    public class LobbyPlayer3D : NetworkBehaviour
    {
        [Networked, OnChangedRender(nameof(OnPlayerInfoChanged))]
        public string PlayerName { get; set; }

        [Networked, OnChangedRender(nameof(OnPlayerInfoChanged))]
        public PlayerRole Role { get; set; }

        [Networked]
        public NetworkBool IsReady { get; set; }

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
            
            UpdateUI();
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        public void RpcSetPlayerInfo(string name)
        {
            PlayerName = name;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        public void RpcSetRole(PlayerRole newRole)
        {
            Role = newRole;
        }

        private void OnPlayerInfoChanged()
        {
            UpdateUI();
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
