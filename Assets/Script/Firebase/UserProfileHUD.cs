using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using OUTBREAK;

/// <summary>
/// Displays the player's profile in the top-right corner of the screen (Lobby, Menu, etc.).
/// Automatically pulls data from GameSession.CurrentUser and loads the avatar from URL.
/// </summary>
public class UserProfileHUD : MonoBehaviour
{
    [Header("UI Elements")]
    [Tooltip("Text displaying the player's username/nickname")]
    [SerializeField] private TextMeshProUGUI usernameText;

    [Tooltip("Text displaying the player's current ELO rating")]
    [SerializeField] private TextMeshProUGUI eloRatingText;

    [Tooltip("RawImage component to display player avatar picture")]
    [SerializeField] private RawImage avatarImage;

    [Tooltip("Fallback text (e.g. first letter of name) if avatar image fails to load")]
    [SerializeField] private TextMeshProUGUI avatarFallbackText;

    [Header("Actions")]
    [Tooltip("Button to log out and return to LoginScene")]
    [SerializeField] private Button logoutBtn;

    [Header("Scene Transition")]
    [SerializeField] private string loginSceneName = "Phuc_Login";

    private void Start()
    {
        logoutBtn?.onClick.AddListener(OnLogoutClicked);
        RefreshProfile();
    }

    private void OnEnable()
    {
        FirebaseAuthManager.OnLoginSuccess += OnProfileUpdated;
        FirebaseAuthManager.OnLogout       += OnLoggedOut;
        PlayerProfileManager.OnNicknameChanged += OnNicknameChanged;
        RefreshProfile();
    }

    private void OnDisable()
    {
        FirebaseAuthManager.OnLoginSuccess -= OnProfileUpdated;
        FirebaseAuthManager.OnLogout       -= OnLoggedOut;
        PlayerProfileManager.OnNicknameChanged -= OnNicknameChanged;
    }

    private void OnProfileUpdated(UserProfileData profile)
    {
        RefreshProfile();
    }

    private void OnNicknameChanged(string newName)
    {
        RefreshProfile();
    }

    private void OnLoggedOut()
    {
        string target = string.IsNullOrEmpty(loginSceneName) || loginSceneName.Equals("Login", StringComparison.OrdinalIgnoreCase)
            ? "Phuc_Login"
            : loginSceneName;
        SceneManager.LoadScene(target);
    }

    /// <summary>
    /// Updates the UI with data from GameSession.CurrentUser and PlayerProfileManager.
    /// </summary>
    public void RefreshProfile()
    {
        var user = GameSession.CurrentUser;
        string nickname = PlayerProfileManager.GetNickname();

        if (usernameText != null)
            usernameText.text = string.IsNullOrEmpty(nickname) ? "Chiến Binh" : nickname;

        if (avatarFallbackText != null)
        {
            string firstChar = string.IsNullOrEmpty(nickname) ? "U" : nickname.Substring(0, 1).ToUpperInvariant();
            avatarFallbackText.text = firstChar;
        }

        if (user != null)
        {
            if (eloRatingText != null)
                eloRatingText.text = $"Coins: {user.coins:N0}";

            // Load Avatar from URL if available
            if (!string.IsNullOrEmpty(user.avatarUrl) && avatarImage != null)
            {
                StartCoroutine(LoadAvatarCoroutine(user.avatarUrl));
            }
        }
        else
        {
            if (eloRatingText != null)
                eloRatingText.text = "Coins: 1,000";
        }
    }

    private void OnLogoutClicked()
    {
        Debug.Log("[UserProfileHUD] Logout clicked.");
        if (FirebaseAuthManager.Instance != null)
        {
            FirebaseAuthManager.Instance.Logout();
        }
        else
        {
            GameSession.Clear();
            string target = string.IsNullOrEmpty(loginSceneName) || loginSceneName.Equals("Login", StringComparison.OrdinalIgnoreCase)
                ? "Phuc_Login"
                : loginSceneName;
            SceneManager.LoadScene(target);
        }
    }

    private IEnumerator LoadAvatarCoroutine(string url)
    {
        using UnityWebRequest req = UnityWebRequestTexture.GetTexture(url);
        req.certificateHandler = new AcceptAllCertificates();

        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            Texture2D texture = DownloadHandlerTexture.GetContent(req);
            if (texture != null && avatarImage != null)
            {
                avatarImage.texture = texture;
                avatarImage.color = Color.white;

                // Hide fallback initial text if texture loaded successfully
                if (avatarFallbackText != null)
                    avatarFallbackText.gameObject.SetActive(false);
            }
        }
        else
        {
            Debug.LogWarning($"[UserProfileHUD] Could not load avatar image from {url}: {req.error}");
        }
    }
}
