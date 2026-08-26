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
        public static void AutoAssignRoles(NetworkRunner runner)
        {
            if (!runner.IsServer) return;

            PlayerRoleRegistry.Clear();

            List<PlayerRef> playersList = new List<PlayerRef>(runner.ActivePlayers);
            Shuffle(playersList);

            int dcaCount = 0;
            int infectedCount = 0;

            foreach (PlayerRef player in playersList)
            {
                PlayerRole role;
                if (dcaCount < 1)          { role = PlayerRole.DCA;      dcaCount++; }
                else if (infectedCount < 2) { role = PlayerRole.Infected; infectedCount++; }
                else                       { role = PlayerRole.Survivor; }

                PlayerRoleRegistry.SetRole(player, role);
                Debug.Log($"[RoleAssigner] Đã gán Role cho Player [{player}] → {role}");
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


