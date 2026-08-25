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

            var allPlayers = Object.FindObjectsOfType<LobbyPlayer3D>();
            if (allPlayers.Length == 0)
            {
                // Fallback: assign roles directly from runner.ActivePlayers
                Debug.LogWarning("[RoleAssigner] No LobbyPlayer3D found — assigning roles from runner.ActivePlayers.");
                AssignFromActivePlayerList(runner);
                return;
            }

            List<LobbyPlayer3D> playersList = new List<LobbyPlayer3D>(allPlayers);
            Shuffle(playersList);

            PlayerRoleRegistry.Clear();

            int dcaCount = 0;
            int infectedCount = 0;

            foreach (var p in playersList)
            {
                PlayerRole role;
                if (dcaCount < 1)       { role = PlayerRole.DCA;      dcaCount++; }
                else if (infectedCount < 2) { role = PlayerRole.Infected; infectedCount++; }
                else                    { role = PlayerRole.Survivor; }

                p.Role = role;
                if (p.Object != null)
                    PlayerRoleRegistry.SetRole(p.Object.InputAuthority, role);
                Debug.Log($"[RoleAssigner] {p.PlayerName} → {role}");
            }
        }

        private static void AssignFromActivePlayerList(NetworkRunner runner)
        {
            PlayerRoleRegistry.Clear();
            int dcaCount = 0, infectedCount = 0;

            foreach (PlayerRef player in runner.ActivePlayers)
            {
                PlayerRole role;
                if (dcaCount < 1)          { role = PlayerRole.DCA;      dcaCount++; }
                else if (infectedCount < 2) { role = PlayerRole.Infected; infectedCount++; }
                else                       { role = PlayerRole.Survivor; }

                PlayerRoleRegistry.SetRole(player, role);
                Debug.Log($"[RoleAssigner] Player {player} → {role}");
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


