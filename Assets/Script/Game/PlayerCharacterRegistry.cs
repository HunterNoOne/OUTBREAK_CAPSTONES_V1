using System.Collections.Generic;
using Fusion;

namespace OUTBREAK.Game
{
    public static class PlayerCharacterRegistry
    {
        private static readonly Dictionary<PlayerRef, string> _selectedCharacters = new Dictionary<PlayerRef, string>();

        public static void SetCharacter(PlayerRef player, string characterId)
        {
            if (string.IsNullOrWhiteSpace(characterId))
            {
                _selectedCharacters.Remove(player);
                return;
            }

            _selectedCharacters[player] = characterId.Trim();
        }

        public static string GetCharacterId(PlayerRef player, string fallbackId = "kane")
        {
            return _selectedCharacters.TryGetValue(player, out string characterId) && !string.IsNullOrWhiteSpace(characterId)
                ? characterId
                : fallbackId;
        }

        public static void Clear() => _selectedCharacters.Clear();
    }
}
