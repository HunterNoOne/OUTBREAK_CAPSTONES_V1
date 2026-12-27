using OUTBREAK.Core;
using UnityEngine;

namespace OUTBREAK.Lobby.Shop
{
    /// <summary>
    /// PlayerPrefs + GameSession implementation of IShopStorage.
    /// </summary>
    public sealed class PlayerPrefsShopStorage : IShopStorage
    {
        private readonly int _defaultStartingCoins;

        public PlayerPrefsShopStorage(int defaultStartingCoins = 0)
        {
            _defaultStartingCoins = defaultStartingCoins;
        }

        public string GetAccountKey()
        {
            if (GameSession.CurrentUser != null && !string.IsNullOrEmpty(GameSession.CurrentUser.uid))
                return GameSession.CurrentUser.uid;

            if (FirebaseAuthManager.Instance != null && FirebaseAuthManager.Instance.CurrentUser != null)
                return FirebaseAuthManager.Instance.CurrentUser.UserId;

            string nick = PlayerProfileManager.GetNickname();
            if (!string.IsNullOrEmpty(nick))
                return "USER_" + nick;

            return "DEFAULT_AGENT";
        }

        public int GetCoins()
        {
            if (GameSession.CurrentUser != null && GameSession.CurrentUser.coins >= 0)
                return GameSession.CurrentUser.coins;

            string key = GetCoinsKey();
            return PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : _defaultStartingCoins;
        }

        public void SetCoins(int amount)
        {
            int safeAmount = Mathf.Max(0, amount);
            if (GameSession.CurrentUser != null)
                GameSession.CurrentUser.coins = safeAmount;

            PlayerPrefs.SetInt(GetCoinsKey(), safeAmount);
            PlayerPrefs.Save();
        }

        public bool IsMapOwned(int mapIndex)
        {
            if (mapIndex == 0) return true;

            if (GameSession.CurrentUser != null && GameSession.CurrentUser.unlockedMaps != null)
                return GameSession.CurrentUser.unlockedMaps.Contains(mapIndex);

            return PlayerPrefs.GetInt(GetMapKey(mapIndex), 0) == 1;
        }

        public void SetMapOwned(int mapIndex)
        {
            if (GameSession.CurrentUser != null)
            {
                if (GameSession.CurrentUser.unlockedMaps == null)
                    GameSession.CurrentUser.unlockedMaps = new System.Collections.Generic.List<int> { 0 };
                if (!GameSession.CurrentUser.unlockedMaps.Contains(mapIndex))
                    GameSession.CurrentUser.unlockedMaps.Add(mapIndex);
            }

            PlayerPrefs.SetInt(GetMapKey(mapIndex), 1);
            PlayerPrefs.Save();
        }

        public bool IsCharacterOwned(string characterId)
        {
            if (string.IsNullOrWhiteSpace(characterId)) return false;
            string normalized = characterId.Trim().ToLowerInvariant();
            if (normalized == PlayerProfileManager.DEFAULT_CHARACTER_ID) return true;

            if (GameSession.CurrentUser != null && GameSession.CurrentUser.unlockedCharacters != null)
            {
                for (int i = 0; i < GameSession.CurrentUser.unlockedCharacters.Count; i++)
                {
                    string ownedId = GameSession.CurrentUser.unlockedCharacters[i];
                    if (!string.IsNullOrWhiteSpace(ownedId) &&
                        string.Equals(ownedId.Trim(), normalized, System.StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
                return false;
            }

            return PlayerPrefs.GetInt(GetCharacterKey(normalized), 0) == 1;
        }

        public void SetCharacterOwned(string characterId)
        {
            if (string.IsNullOrWhiteSpace(characterId)) return;
            string normalized = characterId.Trim().ToLowerInvariant();

            if (GameSession.CurrentUser != null)
            {
                if (GameSession.CurrentUser.unlockedCharacters == null)
                    GameSession.CurrentUser.unlockedCharacters = new System.Collections.Generic.List<string> { PlayerProfileManager.DEFAULT_CHARACTER_ID };

                bool exists = false;
                for (int i = 0; i < GameSession.CurrentUser.unlockedCharacters.Count; i++)
                {
                    string ownedId = GameSession.CurrentUser.unlockedCharacters[i];
                    if (!string.IsNullOrWhiteSpace(ownedId) &&
                        string.Equals(ownedId.Trim(), normalized, System.StringComparison.OrdinalIgnoreCase))
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                    GameSession.CurrentUser.unlockedCharacters.Add(normalized);
            }

            PlayerPrefs.SetInt(GetCharacterKey(normalized), 1);
            PlayerPrefs.Save();
        }

        private string GetCoinsKey() => "OUTBREAK_COINS_" + GetAccountKey();
        private string GetMapKey(int mapIndex) => $"OUTBREAK_MAP_PURCHASED_{mapIndex}_" + GetAccountKey();
        private string GetCharacterKey(string normalizedId) => $"OUTBREAK_CHAR_PURCHASED_{normalizedId}_" + GetAccountKey();
    }
}
