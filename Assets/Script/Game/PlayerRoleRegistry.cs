using System.Collections.Generic;
using Fusion;
using OUTBREAK.Core;

namespace OUTBREAK.Game
{
    /// <summary>
    /// Stores role assignments per player before and after scene transitions.
    /// Populated by RoleAssigner in Lobby, read by NetworkManager in GameScene.
    /// </summary>
    public static class PlayerRoleRegistry
    {
        private static readonly Dictionary<PlayerRef, PlayerRole> _roles = new();

        public static void SetRole(PlayerRef player, PlayerRole role)
        {
            _roles[player] = role;
        }

        public static PlayerRole GetRole(PlayerRef player)
        {
            return _roles.TryGetValue(player, out PlayerRole role) ? role : PlayerRole.Survivor;
        }

        public static void Clear() => _roles.Clear();
    }
}
