using System.Collections.Generic;
using Fusion;
using OUTBREAK.Core;
using OUTBREAK.Game;
using UnityEngine;

namespace OUTBREAK.Lobby
{
    public static class RoleAssigner
    {
        /// <summary>
        /// Auto-assign roles to all players and store in PlayerRoleRegistry for use in GameScene.
        /// Only called by the Host.
        /// </summary>
        public static bool AutoAssignRoles(NetworkRunner runner)
        {
            if (runner == null || !runner.IsServer) return false;

            PlayerRoleRegistry.Clear();

            List<PlayerRef> playersList = new List<PlayerRef>(runner.ActivePlayers);
            bool allowSinglePlayerTest = playersList.Count == 1
                && RoleTestOverride.Instance != null
                && RoleTestOverride.Instance.enableTestMode;
            if (playersList.Count < 2 && !allowSinglePlayerTest)
            {
                Debug.LogError("[RoleAssigner] Không thể bắt đầu trận: cần ít nhất 2 người chơi để có 1 Infected và 1 DCA.");
                return false;
            }

            Shuffle(playersList);

            if (allowSinglePlayerTest)
            {
                PlayerRef testPlayer = playersList[0];
                PlayerRole forcedRole = RoleTestOverride.Instance.forceHostRole;
                PlayerRoleRegistry.SetRole(testPlayer, forcedRole);
                Debug.Log($"[RoleAssigner] TEST MODE: Gán role {forcedRole} cho người chơi duy nhất [{testPlayer}].");
            }
            else
            {
                for (int i = 0; i < playersList.Count; i++)
                {
                    PlayerRole role = i == 0
                        ? PlayerRole.DCA
                        : i == 1
                            ? PlayerRole.Infected
                            : PlayerRole.Survivor;
                    PlayerRef player = playersList[i];
                    PlayerRoleRegistry.SetRole(player, role);
                    Debug.Log($"[RoleAssigner] Đã gán Role cho Player [{player}] → {role}");
                }
            }

            // Sync with any LobbyPlayer3D in the scene for UI if present
            var lobbyPlayers = Object.FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            foreach (var lp in lobbyPlayers)
            {
                if (lp.Object != null)
                {
                    PlayerRef pRef = lp.Object.InputAuthority != PlayerRef.None ? lp.Object.InputAuthority : lp.Object.StateAuthority;
                    lp.Role = PlayerRoleRegistry.GetRole(pRef);
                }
            }

            return true;
        }


        private static void Shuffle<T>(IList<T> list)
        {
            int n = list.Count;
            while (n > 1)
            {
                n--;
                int k = Random.Range(0, n + 1);
                T value = list[k];
                list[k] = list[n];
                list[n] = value;
            }
        }
    }
}
