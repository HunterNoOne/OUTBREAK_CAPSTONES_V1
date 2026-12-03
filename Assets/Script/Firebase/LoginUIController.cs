using System;
using System.Collections;
using OUTBREAK.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LoginUIController : MonoBehaviour
{
    private static readonly Color ColorError = new Color(1f, 0.35f, 0.35f, 1f);
    private static readonly Color ColorInfo = new Color(0f, 0.96f, 1f, 1f);
    private static readonly Color ColorSuccess = new Color(0f, 1f, 0.65f, 1f);

    [Header("Tabs")]
    [SerializeField] private GameObject loginTab;
    [SerializeField] private GameObject registerTab;
    [SerializeField] private Button tabLoginBtn;
    [SerializeField] private Button tabRegisterBtn;

    [Header("Login Tab Fields")]
    [SerializeField] private TMP_InputField loginEmailField;
    [SerializeField] private TMP_InputField loginPasswordField;
    [SerializeField] private Button loginSubmitBtn;
    [SerializeField] private TextMeshProUGUI loginSubmitBtnText;
    [SerializeField] private Button googleLoginBtn;
    [SerializeField] private Button togglePasswordBtn;

    [Header("Register Tab Fields")]
    [SerializeField] private TMP_InputField regEmailField;
    [SerializeField] private TMP_InputField regUsernameField;
    [SerializeField] private TMP_InputField regPasswordField;
    [SerializeField] private TMP_InputField regOtpField;
    [SerializeField] private Button sendOtpBtn;
    [SerializeField] private TextMeshProUGUI sendOtpBtnText;
    [SerializeField] private Button regSubmitBtn;

    [Header("Feedback & Status")]
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private TextMeshProUGUI regStatusText;

    [Header("Scene Transition")]
    [SerializeField] private string nextSceneName = "Trieu_Lobby_V3";

    private Coroutine _otpCooldownCoroutine;

    private void Awake()
    {
        EnsureReferences();
        UpdateLoginEmailPlaceholder();
    }

    private void Start()
    {
        EnsureReferences();
        BindButtonListeners();
        UpdateLoginEmailPlaceholder();

        AttachPasswordToggle(togglePasswordBtn, loginPasswordField);
        if (regPasswordField != null)
            AttachPasswordToggle(regPasswordField.GetComponentInChildren<Button>(true), regPasswordField);

        AlignRegisterForm();
        ShowLoginTab();
        SetStatus("", Color.white);

        StartCoroutine(AutoWarmUpBackendRoutine());
    }

    private void OnEnable()
    {
        FirebaseAuthManager.OnLoginSuccess    += HandleLoginSuccess;
        FirebaseAuthManager.OnLoginFailed     += HandleAuthFailed;
        FirebaseAuthManager.OnOtpSent         += HandleOtpSent;
        FirebaseAuthManager.OnOtpSendFailed   += HandleAuthFailed;
        FirebaseAuthManager.OnRegisterSuccess += HandleRegisterSuccess;
        FirebaseAuthManager.OnRegisterFailed  += HandleAuthFailed;
        SessionManager.OnSessionKicked        += HandleSessionKicked;
    }

    private void OnDisable()
    {
        FirebaseAuthManager.OnLoginSuccess    -= HandleLoginSuccess;
        FirebaseAuthManager.OnLoginFailed     -= HandleAuthFailed;
        FirebaseAuthManager.OnOtpSent         -= HandleOtpSent;
        FirebaseAuthManager.OnOtpSendFailed   -= HandleAuthFailed;
        FirebaseAuthManager.OnRegisterSuccess -= HandleRegisterSuccess;
        FirebaseAuthManager.OnRegisterFailed  -= HandleAuthFailed;
        SessionManager.OnSessionKicked        -= HandleSessionKicked;
    }

    public void UpdateLoginEmailPlaceholder()
    {
        if (loginEmailField == null) return;

        if (loginEmailField.placeholder is TextMeshProUGUI emailPlaceholder)
        {
            emailPlaceholder.text = "Username or Email";
            emailPlaceholder.textWrappingMode = TextWrappingModes.NoWrap;
            return;
        }

        var ph = loginEmailField.GetComponentInChildren<TextMeshProUGUI>(true);
        if (ph != null && (ph.name.Contains("Placeholder") || ph.text.Contains("Email")))
        {
            ph.text = "Username or Email";
            ph.textWrappingMode = TextWrappingModes.NoWrap;
        }
    }

    public void BindButtonListeners()
    {
        BindButton(tabLoginBtn, ShowLoginTab);
        BindButton(tabRegisterBtn, ShowRegisterTab);
        BindButton(loginSubmitBtn, OnLoginSubmitClicked);
        BindButton(sendOtpBtn, OnSendOtpClicked);
        BindButton(regSubmitBtn, OnRegisterSubmitClicked);

        if (googleLoginBtn != null)
        {
            googleLoginBtn.interactable = true;
            BindButton(googleLoginBtn, OnGoogleLoginClicked);

            foreach (var g in googleLoginBtn.GetComponentsInChildren<Graphic>(true))
            {
                if (g.gameObject != googleLoginBtn.gameObject)
                    g.raycastTarget = false;
            }
        }

        if (loginEmailField != null && loginPasswordField != null)
        {
            loginEmailField.onSubmit.RemoveAllListeners();
            loginEmailField.onSubmit.AddListener(_ => loginPasswordField.Select());
        }
        if (loginPasswordField != null && loginSubmitBtn != null)
        {
            loginPasswordField.onSubmit.RemoveAllListeners();
            loginPasswordField.onSubmit.AddListener(_ => loginSubmitBtn.onClick.Invoke());
        }
        if (regUsernameField != null && regPasswordField != null)
        {
            regUsernameField.onSubmit.RemoveAllListeners();
            regUsernameField.onSubmit.AddListener(_ => regPasswordField.Select());
        }
        if (regPasswordField != null && regSubmitBtn != null)
        {
            regPasswordField.onSubmit.RemoveAllListeners();
            regPasswordField.onSubmit.AddListener(_ => regSubmitBtn.onClick.Invoke());
        }
    }

    public void ShowLoginTab()
    {
        if (loginTab) loginTab.SetActive(true);
        if (registerTab) registerTab.SetActive(false);
        SetStatus("", Color.white);
    }

    public void ShowRegisterTab()
    {
        if (loginTab) loginTab.SetActive(false);
        if (registerTab) registerTab.SetActive(true);
        AlignRegisterForm();
        SetStatus("", Color.white);
    }

    public void AlignRegisterForm()
    {
        if (regEmailField != null) regEmailField.gameObject.SetActive(false);

        AlignTopCenterRect(regUsernameField, -18f, 52f);
        AlignTopCenterRect(regPasswordField, -85f, 52f);
        AlignTopCenterRect(regSubmitBtn, -160f, 56f);
        AlignTopCenterRect(regStatusText, -230f, 28f);

        if (registerTab != null)
        {
            var rt = registerTab.GetComponent<RectTransform>();
            if (rt != null && rt.sizeDelta.x < -80f)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.anchoredPosition = new Vector2(0f, -25f);
                rt.sizeDelta = new Vector2(-60f, -110f);
            }
        }
    }

    public void EnsureReferences()
    {
        if (!loginSubmitBtnText && loginSubmitBtn != null)
            loginSubmitBtnText = loginSubmitBtn.GetComponentInChildren<TextMeshProUGUI>();

        nextSceneName = ResolveNextSceneName();
    }

    private void HandleSessionKicked(string reason)
    {
        SetStatus(reason, Color.red);
        SetButtonsInteractable(true);
    }

    private void OnLoginSubmitClicked()
    {
        string identifier = loginEmailField ? loginEmailField.text.Trim() : "";
        string pass = loginPasswordField ? loginPasswordField.text : "";

        if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrWhiteSpace(pass))
        {
            SetStatus("Please enter your account/email and password.", ColorError);
            return;
        }

        SetStatus("Authenticating account..", ColorInfo);
        SetButtonsInteractable(false);
        if (loginSubmitBtnText != null) loginSubmitBtnText.text = "AUTHENTICATING...";
        FirebaseAuthManager.Instance.LoginWithEmail(identifier, pass);
    }

    private void OnGoogleLoginClicked()
    {
        SetStatus("Opening browser for Google login...", ColorInfo);
        SetButtonsInteractable(false);
        FirebaseAuthManager.Instance.LoginWithGoogle();
    }

    private void OnSendOtpClicked()
    {
        string email = regEmailField ? regEmailField.text.Trim() : "";
        string username = regUsernameField ? regUsernameField.text.Trim() : "";

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            SetStatus("Please enter a valid email address to receive the OTP code.", ColorError);
            return;
        }

        SetStatus("Checking email and sending OTP code...", ColorInfo);
        if (sendOtpBtn) sendOtpBtn.interactable = false;
        FirebaseAuthManager.Instance.SendRegisterOtp(email, username);
    }

    private void OnRegisterSubmitClicked()
    {
        string username = regUsernameField ? regUsernameField.text.Trim() : "";
        string pass = regPasswordField ? regPasswordField.text : "";

        if (string.IsNullOrWhiteSpace(username))
        {
            SetStatus("Please enter Account Name.", ColorError);
            return;
        }

        if (username.Length < 3)
        {
            SetStatus("Account name must have at least 3 characters.", ColorError);
            return;
        }

        if (string.IsNullOrWhiteSpace(pass) || pass.Length < 6)
        {
            SetStatus("Password must have at least 6 characters.", ColorError);
            return;
        }

        SetStatus("Creating Account.....", ColorInfo);
        SetButtonsInteractable(false);
        FirebaseAuthManager.Instance.RegisterWithUsernamePassword(username, pass);
    }

    private void HandleLoginSuccess(UserProfileData profile)
    {
        SetStatus($"Assess Successful! Welcome {profile.username}.", ColorSuccess);
        if (loginSubmitBtnText != null) loginSubmitBtnText.text = "SUCCESS // READY";
        StartCoroutine(LoadNextScene(1.0f));
    }

    private void HandleRegisterSuccess(UserProfileData profile)
    {
        SetStatus($"Registered Successful! Welcome {profile.username}.", ColorSuccess);
        StartCoroutine(LoadNextScene(1.0f));
    }

    private void HandleOtpSent(string message)
    {
        SetStatus(message, ColorSuccess);
        if (sendOtpBtn) sendOtpBtn.interactable = false;
        if (_otpCooldownCoroutine != null) StopCoroutine(_otpCooldownCoroutine);
        _otpCooldownCoroutine = StartCoroutine(StartOtpCooldown(60));
    }

    private void HandleAuthFailed(string error)
    {
        SetStatus(error, ColorError);
        SetButtonsInteractable(true);
        if (loginSubmitBtnText != null) loginSubmitBtnText.text = "ACCESS STATION // LOGIN";
        if (sendOtpBtn && _otpCooldownCoroutine == null)
            sendOtpBtn.interactable = true;
    }

    private void SetStatus(string message, Color color)
    {
        if (statusText != null)
        {
            statusText.text = message;
            statusText.color = color;
        }
        if (regStatusText != null)
        {
            regStatusText.text = message;
            regStatusText.color = color;
        }
    }

    private void SetButtonsInteractable(bool value)
    {
        if (loginSubmitBtn) loginSubmitBtn.interactable = value;
        if (googleLoginBtn) googleLoginBtn.interactable = value;
        if (regSubmitBtn)   regSubmitBtn.interactable   = value;
    }

    private string ResolveNextSceneName()
    {
        return string.IsNullOrEmpty(nextSceneName)
               || nextSceneName.Equals("LobbyScene", StringComparison.OrdinalIgnoreCase)
               || nextSceneName.Equals("Dat_Lobby", StringComparison.OrdinalIgnoreCase)
            ? "Trieu_Lobby_V3"
            : nextSceneName;
    }

    private IEnumerator StartOtpCooldown(int seconds)
    {
        int remaining = seconds;
        while (remaining > 0)
        {
            if (sendOtpBtnText) sendOtpBtnText.text = $"Send Again in ({remaining}s)";
            yield return new WaitForSeconds(1f);
            remaining--;
        }

        if (sendOtpBtnText) sendOtpBtnText.text = "Send OTP";
        if (sendOtpBtn) sendOtpBtn.interactable = true;
        _otpCooldownCoroutine = null;
    }

    private IEnumerator LoadNextScene(float delay)
    {
        yield return new WaitForSeconds(delay);
        string target = ResolveNextSceneName();
        Debug.Log($"[LoginUIController] Changing scene '{target}'...");
        SceneManager.LoadScene(target);
    }

    private IEnumerator AutoWarmUpBackendRoutine()
    {
        yield return new WaitForSeconds(0.2f);
        if (ApiManager.Instance != null)
        {
            var task = ApiManager.Instance.WarmUpBackendAsync();
            while (!task.IsCompleted) yield return null;
            Debug.Log($"[LoginUIController] Backend warm-up complete: Ready={task.Result}");
        }
    }

    private static void BindButton(Button button, UnityAction action)
    {
        if (button == null) return;
        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
    }

    private static void AttachPasswordToggle(Button toggleBtn, TMP_InputField field)
    {
        if (toggleBtn == null || field == null) return;
        var toggle = toggleBtn.GetComponent<PasswordVisibilityToggle>() ?? toggleBtn.gameObject.AddComponent<PasswordVisibilityToggle>();
        toggle.SetTarget(field, toggleBtn.GetComponent<Image>());
    }

    private static void AlignTopCenterRect(Component comp, float yPos, float height)
    {
        if (comp == null) return;
        var rt = comp.GetComponent<RectTransform>();
        if (rt == null || rt.sizeDelta.x <= 450f) return;

        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, yPos);
        rt.sizeDelta = new Vector2(420f, height);
    }

#if UNITY_EDITOR
    private void OnValidate() => UpdateLoginEmailPlaceholder();
    private void Reset() => AutoWireReferences();

    [ContextMenu("Auto-Wire UI References")]
    public void AutoWireReferences()
    {
        EnsureReferences();
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
