using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace OUTBREAK
{
    public static class PlayerProfileManager
    {
        public const string PREF_PLAYER_NICKNAME = "OUTBREAK_PlayerNickname";
        public const string PREF_SELECTED_CHARACTER = "OUTBREAK_SelectedCharacterId";
        public const string DEFAULT_CHARACTER_ID = "kane";
        public const int MIN_NICKNAME_LENGTH = 3;
        public const int MAX_NICKNAME_LENGTH = 20;

        private static readonly HashSet<string> ReservedUsernames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "admin", "administrator", "system", "mod", "moderator", "gm", "outbreak", "guest", "support", "staff"
        };

        private static readonly Regex AllowedUsernameRegex = new Regex(@"^[a-zA-Z0-9_\- ]+$", RegexOptions.Compiled);
        private static readonly Regex MultiWhitespaceRegex = new Regex(@"\s+", RegexOptions.Compiled);

        public static string NormalizeNickname(string name)
            => MultiWhitespaceRegex.Replace((name ?? string.Empty).Trim(), " ");

        public static event Action<string> OnNicknameChanged;
        public static event Action<string> OnCharacterChanged;

        public static string GetNickname()
        {
            if (GameSession.CurrentUser != null && !string.IsNullOrWhiteSpace(GameSession.CurrentUser.username))
            {
                string accountName = GameSession.CurrentUser.username.Trim();
                if (!PlayerPrefs.HasKey(PREF_PLAYER_NICKNAME))
                {
                    PlayerPrefs.SetString(PREF_PLAYER_NICKNAME, accountName);
                    PlayerPrefs.Save();
                }
                return accountName;
            }

            string saved = PlayerPrefs.GetString(PREF_PLAYER_NICKNAME, string.Empty);
            if (!string.IsNullOrWhiteSpace(saved))
            {
                string trimmed = saved.Trim();
                EnsureGameSessionUsername(trimmed);
                return trimmed;
            }

            string defaultName = $"Agent_{UnityEngine.Random.Range(100, 999)}";
            SetNickname(defaultName, notify: false);
            return defaultName;
        }

        public static bool SetNickname(string newName, bool notify = true)
        {
            if (!ValidateNickname(newName, out string _))
            {
                return false;
            }

            string cleanName = newName.Trim();
            PlayerPrefs.SetString(PREF_PLAYER_NICKNAME, cleanName);
            PlayerPrefs.Save();

            EnsureGameSessionUsername(cleanName);

            if (FirebaseAuthManager.Instance != null)
            {
                FirebaseAuthManager.Instance.UpdateProfileDisplayName(cleanName);
            }

            Debug.Log($"<color=#00F5FF>[PlayerProfileManager] Biệt danh đã cập nhật: {cleanName}</color>");

            if (notify)
            {
                OnNicknameChanged?.Invoke(cleanName);
            }
            return true;
        }

        public static bool ValidateNickname(string name, out string errorMessage)
        {
            string normalized = NormalizeNickname(name);
            if (string.IsNullOrEmpty(normalized))
            {
                errorMessage = "Nickname cannot be empty!";
                return false;
            }

            if (normalized.Length < MIN_NICKNAME_LENGTH)
            {
                errorMessage = $"Nickname must be at least {MIN_NICKNAME_LENGTH} characters!";
                return false;
            }

            if (normalized.Length > MAX_NICKNAME_LENGTH)
            {
                errorMessage = $"Nickname cannot exceed {MAX_NICKNAME_LENGTH} characters!";
                return false;
            }

            if (!AllowedUsernameRegex.IsMatch(normalized))
            {
                errorMessage = "Only ASCII letters (a-z), numbers, spaces, '_' or '-' are allowed!";
                return false;
            }

            if (ReservedUsernames.Contains(normalized))
            {
                errorMessage = "This nickname is reserved. Please choose another!";
                return false;
            }

            errorMessage = string.Empty;
            return true;
        }

        public static string GetSelectedCharacterId(string fallbackId = DEFAULT_CHARACTER_ID)
        {
            string saved = PlayerPrefs.GetString(PREF_SELECTED_CHARACTER, string.Empty);
            if (!string.IsNullOrWhiteSpace(saved))
            {
                return saved.Trim();
            }

            return string.IsNullOrWhiteSpace(fallbackId) ? DEFAULT_CHARACTER_ID : fallbackId.Trim();
        }

        public static bool SetSelectedCharacterId(string characterId, bool notify = true)
        {
            if (string.IsNullOrWhiteSpace(characterId))
            {
                return false;
            }

            string cleanId = characterId.Trim();
            PlayerPrefs.SetString(PREF_SELECTED_CHARACTER, cleanId);
            PlayerPrefs.Save();

            if (notify)
            {
                OnCharacterChanged?.Invoke(cleanId);
            }

            return true;
        }

        private static void EnsureGameSessionUsername(string username)
        {
            if (GameSession.CurrentUser == null)
            {
                GameSession.CurrentUser = new UserProfileData
                {
                    username = username,
                    email = "guest@outbreak.local",
                    role = "Player"
                };
            }
            else
            {
                GameSession.CurrentUser.username = username;
            }
        }
    }
}
