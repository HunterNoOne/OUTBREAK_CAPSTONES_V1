using System.Collections;
using Firebase.Auth;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Connects the Login UI to FirebaseAuthManager.
///
/// INSPECTOR SETUP:
///   1. Attach this script to the "LoginPanel" GameObject in LoginScene.
///   2. Drag the UI elements below into the Inspector fields.
///   3. Wire up Button.onClick events (or leave them empty — this script handles them in code).
///
/// HIERARCHY EXPECTED:
///   Canvas
///   └── LoginPanel  [this script]
///       ├── EmailField      (TMP_InputField)
///       ├── PasswordField   (TMP_InputField, contentType = Password)
///       ├── LoginBtn        (Button)
///       ├── RegisterBtn     (Button)
///       └── StatusText      (TextMeshProUGUI)
/// </summary>
public class LoginUIController : MonoBehaviour
{
    // ── Inspector Fields ───────────────────────────────────────────────────
    [Header("Input Fields")]
    [SerializeField] private TMP_InputField emailField;
    [SerializeField] private TMP_InputField passwordField;

    [Header("Buttons")]
    [SerializeField] private Button loginBtn;
    [SerializeField] private Button registerBtn;

    [Header("Feedback")]
    [SerializeField] private TextMeshProUGUI statusText;

    [Header("Scene Transition")]
    [Tooltip("Name of the scene to load after successful login.")]
    [SerializeField] private string nextSceneName = "LobbyScene";

    // ── Lifecycle ──────────────────────────────────────────────────────────

    private void OnEnable()
    {
        FirebaseAuthManager.OnLoginSuccess += HandleLoginSuccess;
        FirebaseAuthManager.OnLoginFailed  += HandleLoginFailed;
    }

    private void OnDisable()
    {
        FirebaseAuthManager.OnLoginSuccess -= HandleLoginSuccess;
        FirebaseAuthManager.OnLoginFailed  -= HandleLoginFailed;
    }

    private void Start()
    {
        loginBtn?.onClick.AddListener(OnLoginClicked);
        registerBtn?.onClick.AddListener(OnRegisterClicked);
        SetStatus("", Color.white);
    }

    // ── Button Handlers ────────────────────────────────────────────────────

    private void OnLoginClicked()
    {
        if (!Validate()) return;
        SetStatus("Đang đăng nhập...", Color.yellow);
        SetButtonsInteractable(false);
        FirebaseAuthManager.Instance.LoginWithEmail(emailField.text.Trim(), passwordField.text);
    }

    private void OnRegisterClicked()
    {
        if (!Validate()) return;
        SetStatus("Đang đăng ký...", Color.yellow);
        SetButtonsInteractable(false);
        FirebaseAuthManager.Instance.RegisterWithEmail(emailField.text.Trim(), passwordField.text);
    }

    // ── Event Callbacks ────────────────────────────────────────────────────

    private void HandleLoginSuccess(FirebaseUser user)
    {
        SetStatus($"Chào mừng, {GameSession.CurrentUser?.username ?? user.DisplayName}!", Color.green);
        Debug.Log($"[LoginUI] Login success → loading {nextSceneName}");

        // Brief pause so the player sees the success message before scene change
        StartCoroutine(LoadNextScene(1.2f));
    }

    private void HandleLoginFailed(string error)
    {
        SetStatus(error, Color.red);
        SetButtonsInteractable(true);
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private bool Validate()
    {
        if (string.IsNullOrWhiteSpace(emailField.text))
        {
            SetStatus("Vui lòng nhập email.", Color.red);
            return false;
        }
        if (string.IsNullOrWhiteSpace(passwordField.text))
        {
            SetStatus("Vui lòng nhập mật khẩu.", Color.red);
            return false;
        }
        return true;
    }

    private void SetStatus(string message, Color color)
    {
        if (statusText == null) return;
        statusText.text  = message;
        statusText.color = color;
    }

    private void SetButtonsInteractable(bool value)
    {
        if (loginBtn)    loginBtn.interactable    = value;
        if (registerBtn) registerBtn.interactable = value;
    }

    private IEnumerator LoadNextScene(float delay)
    {
        yield return new WaitForSeconds(delay);
        SceneManager.LoadScene(nextSceneName);
    }
}
