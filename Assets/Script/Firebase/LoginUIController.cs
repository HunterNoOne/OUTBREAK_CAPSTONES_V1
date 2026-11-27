using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Controller for the Login and OTP Registration UI.
/// Manages Tab switching, Email OTP countdown, Google Sign-In, and feedback messages.
/// </summary>
public class LoginUIController : MonoBehaviour
{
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
    private bool _isSubmitting;

    // ── Lifecycle ──────────────────────────────────────────────────────────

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
        _otpCooldownCoroutine = null;
        _isSubmitting = false;
    }

    private void HandleSessionKicked(string reason)
    {
        _isSubmitting = false;
        SetStatus(reason, Color.red);
        SetButtonsInteractable(true);
    }

    private void Awake()
    {
        EnsureReferences();
        UpdateLoginEmailPlaceholder();
    }

    public void UpdateLoginEmailPlaceholder()
    {
        EnsureReferences();
        if (loginEmailField != null)
        {
            if (loginEmailField.placeholder is TextMeshProUGUI emailPlaceholder)
            {
                emailPlaceholder.text = "Username or Email";
                emailPlaceholder.textWrappingMode = TextWrappingModes.NoWrap;
            }
            else
            {
                var ph = loginEmailField.GetComponentInChildren<TextMeshProUGUI>(true);
                if (ph != null && (ph.name.Contains("Placeholder") || ph.text.Contains("Email")))
                {
                    ph.text = "Username hoặc Email";
                    ph.textWrappingMode = TextWrappingModes.NoWrap;
                }
            }
        }
    }

    private void Start()
    {
        EnsureReferences();
        BindButtonListeners();
        Debug.Log($"[LoginUIController] LoginUIController STARTED on '{gameObject.name}'! GoogleBtn={googleLoginBtn != null}, SubmitBtn={loginSubmitBtn != null}");

        UpdateLoginEmailPlaceholder();

        // Password visibility toggle for Login
        if (togglePasswordBtn != null && loginPasswordField != null)
        {
            var toggle = togglePasswordBtn.GetComponent<OUTBREAK.UI.PasswordVisibilityToggle>();
            if (toggle == null)
            {
                toggle = togglePasswordBtn.gameObject.AddComponent<OUTBREAK.UI.PasswordVisibilityToggle>();
            }
            toggle.SetTarget(loginPasswordField, togglePasswordBtn.GetComponent<Image>());
        }

        // Password visibility toggle for Register
        if (regPasswordField != null)
        {
            var regToggleBtn = regPasswordField.transform.Find("Btn_EyeToggle")?.GetComponent<Button>()
                ?? regPasswordField.transform.Find("Icon_Right_Toggle")?.GetComponent<Button>();
            if (regToggleBtn != null)
            {
                var toggle = regToggleBtn.GetComponent<OUTBREAK.UI.PasswordVisibilityToggle>();
                if (toggle == null)
                {
                    toggle = regToggleBtn.gameObject.AddComponent<OUTBREAK.UI.PasswordVisibilityToggle>();
                }
                toggle.SetTarget(regPasswordField, regToggleBtn.GetComponent<Image>());
            }
        }

        // Default to Login Tab
        AlignRegisterForm();
        ShowLoginTab();
        SetStatus("", Color.white);

        StartCoroutine(AutoWarmUpBackendRoutine());
    }

    public void BindButtonListeners()
    {
        if (tabLoginBtn != null)
        {
            tabLoginBtn.onClick.RemoveListener(ShowLoginTab);
            tabLoginBtn.onClick.AddListener(ShowLoginTab);
        }
        if (tabRegisterBtn != null)
        {
            tabRegisterBtn.onClick.RemoveListener(ShowRegisterTab);
            tabRegisterBtn.onClick.AddListener(ShowRegisterTab);
        }
        if (loginSubmitBtn != null)
        {
            loginSubmitBtn.onClick.RemoveListener(OnLoginSubmitClicked);
            loginSubmitBtn.onClick.AddListener(OnLoginSubmitClicked);
        }
        if (googleLoginBtn != null)
        {
            googleLoginBtn.interactable = true;
            googleLoginBtn.onClick.RemoveListener(OnGoogleLoginClicked);
            googleLoginBtn.onClick.AddListener(OnGoogleLoginClicked);

            // Ensure child text and icons do not block raycast
            foreach (var g in googleLoginBtn.GetComponentsInChildren<Graphic>(true))
            {
                if (g.gameObject != googleLoginBtn.gameObject)
                    g.raycastTarget = false;
            }
        }
        if (sendOtpBtn != null)
        {
            sendOtpBtn.onClick.RemoveListener(OnSendOtpClicked);
            sendOtpBtn.onClick.AddListener(OnSendOtpClicked);
        }
        if (regSubmitBtn != null)
        {
            regSubmitBtn.onClick.RemoveListener(OnRegisterSubmitClicked);
            regSubmitBtn.onClick.AddListener(OnRegisterSubmitClicked);
        }

        // Enter key navigation on PC Desktop
        if (loginEmailField != null && loginPasswordField != null)
        {
            loginEmailField.onSubmit.RemoveAllListeners();
            loginEmailField.onSubmit.AddListener((val) => loginPasswordField.Select());
        }
        if (loginPasswordField != null && loginSubmitBtn != null)
        {
            loginPasswordField.onSubmit.RemoveAllListeners();
            loginPasswordField.onSubmit.AddListener((val) =>
            {
                if (loginSubmitBtn.interactable) loginSubmitBtn.onClick.Invoke();
            });
        }
        if (regUsernameField != null && regPasswordField != null)
        {
            regUsernameField.onSubmit.RemoveAllListeners();
            regUsernameField.onSubmit.AddListener((val) => regPasswordField.Select());
        }
        if (regPasswordField != null && regSubmitBtn != null)
        {
            regPasswordField.onSubmit.RemoveAllListeners();
            regPasswordField.onSubmit.AddListener((val) =>
            {
                if (regSubmitBtn.interactable) regSubmitBtn.onClick.Invoke();
            });
        }
    }

    // ── Tab Navigation ─────────────────────────────────────────────────────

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
        if (regEmailField != null)
        {
            regEmailField.gameObject.SetActive(false);
        }

        if (regUsernameField != null)
        {
            var rt = regUsernameField.GetComponent<RectTransform>();
            if (rt != null && rt.sizeDelta.x > 450f)
            {
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -18f);
                rt.sizeDelta = new Vector2(420f, 52f);
            }
        }

        if (regPasswordField != null)
        {
            var rt = regPasswordField.GetComponent<RectTransform>();
            if (rt != null && rt.sizeDelta.x > 450f)
            {
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -85f);
                rt.sizeDelta = new Vector2(420f, 52f);
            }
        }

        if (regSubmitBtn != null)
        {
            var rt = regSubmitBtn.GetComponent<RectTransform>();
            if (rt != null && rt.sizeDelta.x > 450f)
            {
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -160f);
                rt.sizeDelta = new Vector2(420f, 56f);
            }
        }

        if (regStatusText != null)
        {
            var rt = regStatusText.GetComponent<RectTransform>();
            if (rt != null && rt.sizeDelta.x > 450f)
            {
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -230f);
                rt.sizeDelta = new Vector2(420f, 28f);
            }
        }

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

    // ── Action Handlers ────────────────────────────────────────────────────

    private void OnLoginSubmitClicked()
    {
        if (_isSubmitting) return;

        string identifier = loginEmailField ? loginEmailField.text.Trim() : "";
        string pass       = loginPasswordField ? loginPasswordField.text : "";

        if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrWhiteSpace(pass))
        {
            SetStatus("Please enter your account/email and password.", new Color(1f, 0.35f, 0.35f, 1f));
            return;
        }

        if (FirebaseAuthManager.Instance == null)
        {
            SetStatus("Authentication service is not ready. Please try again.", new Color(1f, 0.35f, 0.35f, 1f));
            return;
        }

        _isSubmitting = true;
        SetStatus("Authenticating account...", new Color(0f, 0.96f, 1f, 1f));
        SetButtonsInteractable(false);
        if (loginSubmitBtnText != null) loginSubmitBtnText.text = "AUTHENTICATING...";
        FirebaseAuthManager.Instance.LoginWithEmail(identifier, pass);
    }

    private void OnGoogleLoginClicked()
    {
        if (_isSubmitting) return;

        if (FirebaseAuthManager.Instance == null)
        {
            SetStatus("Authentication service is not ready. Please try again.", new Color(1f, 0.35f, 0.35f, 1f));
            return;
        }

        _isSubmitting = true;
        Debug.Log("[LoginUIController] Google Login button clicked! Opening browser...");
        SetStatus("Opening browser for Google login...", new Color(0f, 0.96f, 1f, 1f));
        SetButtonsInteractable(false);
        FirebaseAuthManager.Instance.LoginWithGoogle();
    }

    private void OnSendOtpClicked()
    {
        string email    = regEmailField ? regEmailField.text.Trim() : "";
        string username = regUsernameField ? regUsernameField.text.Trim() : "";

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            SetStatus("Please enter a valid email address to receive the OTP code.", new Color(1f, 0.35f, 0.35f, 1f));
            return;
        }

        if (FirebaseAuthManager.Instance == null)
        {
            SetStatus("Authentication service is not ready. Please try again.", new Color(1f, 0.35f, 0.35f, 1f));
            return;
        }

        SetStatus("Checking email and sending OTP code...", new Color(0f, 0.96f, 1f, 1f));
        if (sendOtpBtn) sendOtpBtn.interactable = false;
        FirebaseAuthManager.Instance.SendRegisterOtp(email, username);
    }

    private void OnRegisterSubmitClicked()
    {
        if (_isSubmitting) return;

        string rawUsername = regUsernameField ? regUsernameField.text : "";
        string pass        = regPasswordField ? regPasswordField.text : "";

        if (!FirebaseAuthManager.ValidateRegistrationUsername(rawUsername, out string username, out string usernameError))
        {
            SetStatus(usernameError, new Color(1f, 0.35f, 0.35f, 1f));
            return;
        }

        if (string.IsNullOrWhiteSpace(pass) || pass.Length < 6)
        {
            SetStatus("Password must have at least 6 characters.", new Color(1f, 0.35f, 0.35f, 1f));
            return;
        }

        if (FirebaseAuthManager.Instance == null)
        {
            SetStatus("Authentication service is not ready. Please try again.", new Color(1f, 0.35f, 0.35f, 1f));
            return;
        }

        _isSubmitting = true;
        SetStatus("Creating Account...", new Color(0f, 0.96f, 1f, 1f));
        SetButtonsInteractable(false);
        FirebaseAuthManager.Instance.RegisterWithUsernamePassword(username, pass);
    }

    // ── Event Callbacks ────────────────────────────────────────────────────

    private void HandleLoginSuccess(UserProfileData profile)
    {
        SetStatus($"Access Successful! Welcome {profile.username}.", new Color(0f, 1f, 0.65f, 1f));
        if (loginSubmitBtnText != null) loginSubmitBtnText.text = "SUCCESS // READY";
        StartCoroutine(LoadNextScene(1.0f));
    }

    private void HandleRegisterSuccess(UserProfileData profile)
    {
        SetStatus($"Registration Successful! Welcome {profile.username}.", new Color(0f, 1f, 0.65f, 1f));
        StartCoroutine(LoadNextScene(1.0f));
    }

    private void HandleOtpSent(string message)
    {
        SetStatus(message, new Color(0f, 1f, 0.65f, 1f));
        if (sendOtpBtn) sendOtpBtn.interactable = false;
        if (_otpCooldownCoroutine != null) StopCoroutine(_otpCooldownCoroutine);
        _otpCooldownCoroutine = StartCoroutine(StartOtpCooldown(60));
    }

    private void HandleAuthFailed(string error)
    {
        _isSubmitting = false;
        SetStatus(error, new Color(1f, 0.35f, 0.35f, 1f));
        SetButtonsInteractable(true);
        if (loginSubmitBtnText != null) loginSubmitBtnText.text = "ACCESS STATION // LOGIN";
        if (sendOtpBtn && _otpCooldownCoroutine == null)
            sendOtpBtn.interactable = true;
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private void SetStatus(string message, Color color)
    {
        bool isRegisterActive = registerTab != null && registerTab.activeSelf;
        bool isLoginActive    = loginTab != null && loginTab.activeSelf;

        if (isRegisterActive)
        {
            if (regStatusText != null)
            {
                regStatusText.text  = message;
                regStatusText.color = color;
            }
            return;
        }

        if (isLoginActive)
        {
            if (statusText != null)
            {
                statusText.text  = message;
                statusText.color = color;
            }
            return;
        }

        if (statusText != null)
        {
            statusText.text  = message;
            statusText.color = color;
        }
        if (regStatusText != null)
        {
            regStatusText.text  = message;
            regStatusText.color = color;
        }
    }

    private void SetButtonsInteractable(bool value)
    {
        if (loginSubmitBtn) loginSubmitBtn.interactable = value;
        if (googleLoginBtn) googleLoginBtn.interactable = value;
        if (regSubmitBtn)   regSubmitBtn.interactable   = value;
        if (tabLoginBtn)    tabLoginBtn.interactable    = value;
        if (tabRegisterBtn) tabRegisterBtn.interactable = value;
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
        
        string target = string.IsNullOrEmpty(nextSceneName) 
            || nextSceneName.Equals("LobbyScene", System.StringComparison.OrdinalIgnoreCase) 
            || nextSceneName.Equals("Dat_Lobby", System.StringComparison.OrdinalIgnoreCase)
            || nextSceneName.Equals("Trieu_Lobby_V2", System.StringComparison.OrdinalIgnoreCase)
            ? "Trieu_Lobby_V3"
            : nextSceneName;

        Debug.Log($"[LoginUIController] ➡️ Changing scene '{target}'...");
        SceneManager.LoadScene(target);
    }

    private IEnumerator AutoWarmUpBackendRoutine()
    {
        yield return new WaitForSeconds(0.2f);
        if (ApiManager.Instance != null)
        {
            Debug.Log("[LoginUIController] Pinging backend to warm up Render server container...");
            var task = ApiManager.Instance.WarmUpBackendAsync();
            while (!task.IsCompleted) yield return null;
            Debug.Log($"[LoginUIController] Backend warm-up complete: Ready={task.Result}");
        }
    }

    public void EnsureReferences()
    {
        Transform root = transform;
        var canvas = GetComponentInParent<Canvas>() ?? GetComponent<Canvas>();
        if (canvas != null) root = canvas.transform;
        else
        {
            var foundCanvas = GameObject.Find("[NEW]_Canvas_Login");
            if (foundCanvas != null) root = foundCanvas.transform;
        }

        if (!loginTab) loginTab = root.Find("Panel_LoginCard/Form_Login")?.gameObject;
        if (!registerTab) registerTab = root.Find("Panel_LoginCard/Form_Register")?.gameObject;

        if (!tabLoginBtn) tabLoginBtn = root.Find("Panel_LoginCard/HeaderTabs/Tab_Login")?.GetComponent<Button>();
        if (!tabRegisterBtn) tabRegisterBtn = root.Find("Panel_LoginCard/HeaderTabs/Tab_Register")?.GetComponent<Button>();

        if (!loginEmailField) loginEmailField = root.Find("Panel_LoginCard/Form_Login/Input_Email")?.GetComponent<TMP_InputField>();
        if (!loginPasswordField) loginPasswordField = root.Find("Panel_LoginCard/Form_Login/Input_Password")?.GetComponent<TMP_InputField>();
        if (!loginSubmitBtn) loginSubmitBtn = root.Find("Panel_LoginCard/Form_Login/Btn_SubmitLogin")?.GetComponent<Button>();
        if (!loginSubmitBtnText && loginSubmitBtn != null) loginSubmitBtnText = loginSubmitBtn.GetComponentInChildren<TextMeshProUGUI>();
        if (!googleLoginBtn) googleLoginBtn = root.Find("Panel_LoginCard/Form_Login/Btn_GoogleLogin")?.GetComponent<Button>();
        if (!togglePasswordBtn && loginPasswordField != null) 
            togglePasswordBtn = loginPasswordField.transform.Find("Icon_Right_Toggle")?.GetComponent<Button>();

        if (!regEmailField) regEmailField = root.Find("Panel_LoginCard/Form_Register/Input_RegEmail")?.GetComponent<TMP_InputField>();
        if (!regUsernameField) regUsernameField = root.Find("Panel_LoginCard/Form_Register/Input_RegUsername")?.GetComponent<TMP_InputField>();
        if (!regPasswordField) regPasswordField = root.Find("Panel_LoginCard/Form_Register/Input_RegPassword")?.GetComponent<TMP_InputField>();
        if (!regSubmitBtn) regSubmitBtn = root.Find("Panel_LoginCard/Form_Register/Btn_SubmitRegister")?.GetComponent<Button>();

        if (!statusText) statusText = root.Find("Panel_LoginCard/Form_Login/Txt_StatusMessage")?.GetComponent<TextMeshProUGUI>();
        if (!regStatusText) regStatusText = root.Find("Panel_LoginCard/Form_Register/Txt_StatusMessage")?.GetComponent<TextMeshProUGUI>();

        if (string.IsNullOrEmpty(nextSceneName) 
            || nextSceneName.Equals("LobbyScene", System.StringComparison.OrdinalIgnoreCase) 
            || nextSceneName.Equals("Dat_Lobby", System.StringComparison.OrdinalIgnoreCase)
            || nextSceneName.Equals("Trieu_Lobby_V2", System.StringComparison.OrdinalIgnoreCase))
            nextSceneName = "Trieu_Lobby_V3";
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        UpdateLoginEmailPlaceholder();
    }

    private void Reset()
    {
        AutoWireReferences();
    }

    [ContextMenu("Auto-Wire UI References")]
    public void AutoWireReferences()
    {
        EnsureReferences();
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
