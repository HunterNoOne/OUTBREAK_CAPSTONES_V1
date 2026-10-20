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

            // Tổng số người chơi THẬT (tính trước khi loại Host ra ở bước Test Mode) — dùng để
            // tính cap động ở dưới, đảm bảo phòng nhỏ (test 2-4 người) vẫn luôn còn ít nhất 1
            // Survivor, không bị 2 ngưỡng cố định "1 DCA + 2 Infected" ăn hết toàn bộ slot.
            int totalPlayers = playersList.Count;

            int dcaCount = 0;
            int infectedCount = 0;

            // 1. Kiểm tra Test Mode Override
            PlayerRef hostRef = runner.LocalPlayer; // Server/Host thường là LocalPlayer ở đây
            bool useTestMode = RoleTestOverride.Instance != null && RoleTestOverride.Instance.enableTestMode;

            if (useTestMode && playersList.Contains(hostRef))
            {
                PlayerRole forcedRole = RoleTestOverride.Instance.forceHostRole;
                PlayerRoleRegistry.SetRole(hostRef, forcedRole);
                playersList.Remove(hostRef);
                Debug.Log($"[RoleAssigner] TEST MODE: Đã ép Role cho Host [{hostRef}] → {forcedRole}");
                
                if (forcedRole == PlayerRole.DCA) dcaCount++;
                else if (forcedRole == PlayerRole.Infected) infectedCount++;
            }

            int dcaCap;
            int infectedCap;

            if (useTestMode && RoleTestOverride.Instance != null && RoleTestOverride.Instance.overrideRoleQuota)
            {
                // Test Mode: dùng đúng số lượng DCA/Infected bạn tự chỉnh trong Inspector,
                // không qua công thức động — để chủ động tạo ra tỉ lệ Survivor mong muốn khi test
                // (VD: 4 người, muốn 2 Survivor → set testMaxInfected = 1 trong RoleTestOverride).
                dcaCap = RoleTestOverride.Instance.testMaxDCA;
                infectedCap = RoleTestOverride.Instance.testMaxInfected;
                Debug.Log($"[RoleAssigner] TEST MODE OVERRIDE: Cap DCA={dcaCap}, Infected={infectedCap} (tự chỉnh trong RoleTestOverride).");
            }
            else
            {
                // Gameplay thật: cap ĐỘNG theo tổng số người chơi — mục tiêu chuẩn vẫn là "1 DCA +
                // tối đa 2 Infected" khi phòng đủ đông (>=5 người), nhưng với phòng nhỏ (2-4 người)
                // sẽ tự giảm cap Infected để luôn chừa ít nhất 1 Survivor — tránh tình trạng cả
                // phòng toàn DCA/Infected mà không ai cứu được ai.
                dcaCap = totalPlayers >= 2 ? 1 : 0;
                int slotsAfterDCA = totalPlayers - dcaCap;
                // infectedCap = Mathf.Clamp(slotsAfterDCA - 1, 0, 2); // -1 để luôn chừa 1 slot Survivor
                infectedCap = 1;
                Debug.Log($"[RoleAssigner] Tổng {totalPlayers} người chơi → Cap: DCA={dcaCap}, Infected={infectedCap}, Survivor phần còn lại.");
            }

            // 3. Gán Role ngẫu nhiên cho các người chơi còn lại
            foreach (PlayerRef player in playersList)
            {
                PlayerRole role;
                if (dcaCount < dcaCap)              { role = PlayerRole.DCA;      dcaCount++; }
                else if (infectedCount < infectedCap) { role = PlayerRole.Infected; infectedCount++; }
                else                                  { role = PlayerRole.Survivor; }

                PlayerRoleRegistry.SetRole(player, role);
                Debug.Log($"[RoleAssigner] Đã gán Role ngẫu nhiên cho Player [{player}] → {role}");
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


