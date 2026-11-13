using System;
using UnityEngine;

namespace OUTBREAK
{
    /// <summary>
    /// Quản lý hồ sơ định danh người chơi (Biệt danh / Nickname) cục bộ và đa nền tảng.
    /// Lưu trữ bền vững qua PlayerPrefs và đồng bộ hai chiều với GameSession.CurrentUser.
    /// Cung cấp Event OnNicknameChanged để các module UI và Network tự động cập nhật.
    /// </summary>
    public static class PlayerProfileManager
    {
        public const string PREF_PLAYER_NICKNAME = "OUTBREAK_PlayerNickname";
        public const int MIN_NICKNAME_LENGTH = 2;
        public const int MAX_NICKNAME_LENGTH = 16;

        /// <summary>
        /// Kích hoạt khi biệt danh được thay đổi thành công.
        /// </summary>
        public static event Action<string> OnNicknameChanged;

        /// <summary>
        /// Lấy biệt danh hiện tại của người chơi.
        /// Thứ tự ưu tiên:
        /// 1. GameSession.CurrentUser.username (nếu đã đăng nhập).
        /// 2. PlayerPrefs đã lưu trên máy.
        /// 3. Khởi tạo một biệt danh ngẫu nhiên mặc định và LƯU LẠI ngay để không bị đổi mỗi frame.
        /// </summary>
        public static string GetNickname()
        {
            // 1. Kiểm tra tài khoản đã đăng nhập
            if (GameSession.CurrentUser != null && !string.IsNullOrWhiteSpace(GameSession.CurrentUser.username))
            {
                string accountName = GameSession.CurrentUser.username.Trim();
                // Lưu đồng bộ vào PlayerPrefs nếu chưa có
                if (!PlayerPrefs.HasKey(PREF_PLAYER_NICKNAME))
                {
                    PlayerPrefs.SetString(PREF_PLAYER_NICKNAME, accountName);
                    PlayerPrefs.Save();
                }
                return accountName;
            }

            // 2. Kiểm tra PlayerPrefs
            string saved = PlayerPrefs.GetString(PREF_PLAYER_NICKNAME, string.Empty);
            if (!string.IsNullOrWhiteSpace(saved))
            {
                string trimmed = saved.Trim();
                EnsureGameSessionUsername(trimmed);
                return trimmed;
            }

            // 3. Khởi tạo tên mặc định ngẫu nhiên 1 lần duy nhất và LƯU BỀN VỮNG
            string defaultName = $"Agent_{UnityEngine.Random.Range(100, 999)}";
            SetNickname(defaultName, notify: false);
            return defaultName;
        }

        /// <summary>
        /// Đặt biệt danh mới cho người chơi, lưu vào PlayerPrefs, GameSession và thông báo sự kiện.
        /// </summary>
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

        /// <summary>
        /// Kiểm tra tính hợp lệ của biệt danh (độ dài, ký tự hợp lệ).
        /// </summary>
        public static bool ValidateNickname(string name, out string errorMessage)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                errorMessage = "Biệt danh không được để trống!";
                return false;
            }

            string trimmed = name.Trim();
            if (trimmed.Length < MIN_NICKNAME_LENGTH)
            {
                errorMessage = $"Biệt danh phải có tối thiểu {MIN_NICKNAME_LENGTH} ký tự!";
                return false;
            }

            if (trimmed.Length > MAX_NICKNAME_LENGTH)
            {
                errorMessage = $"Biệt danh không được vượt quá {MAX_NICKNAME_LENGTH} ký tự!";
                return false;
            }

            foreach (char c in trimmed)
            {
                if (!char.IsLetterOrDigit(c) && c != '_' && c != '-' && c != ' ')
                {
                    errorMessage = "Chỉ được dùng chữ cái, chữ số, khoảng trắng, '_' hoặc '-'!";
                    return false;
                }
            }

            errorMessage = string.Empty;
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
