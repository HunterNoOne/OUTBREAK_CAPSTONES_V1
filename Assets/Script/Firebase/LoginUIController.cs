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

    [Header("Scene Transition")]
    [SerializeField] private string nextSceneName = "LobbyScene";

    private Coroutine _otpCooldownCoroutine;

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
    }

    private void HandleSessionKicked(string reason)
    {
        SetStatus(reason, Color.red);
        SetButtonsInteractable(true);
    }

    private void Start()
    {
        // Tab buttons
        tabLoginBtn?.onClick.AddListener(ShowLoginTab);
        tabRegisterBtn?.onClick.AddListener(ShowRegisterTab);

        // Action buttons
        loginSubmitBtn?.onClick.AddListener(OnLoginSubmitClicked);
        googleLoginBtn?.onClick.AddListener(OnGoogleLoginClicked);
        sendOtpBtn?.onClick.AddListener(OnSendOtpClicked);
        regSubmitBtn?.onClick.AddListener(OnRegisterSubmitClicked);

        // Password visibility toggle
        if (togglePasswordBtn != null && loginPasswordField != null)
        {
            var toggle = togglePasswordBtn.GetComponent<OUTBREAK.UI.PasswordVisibilityToggle>();
            if (toggle == null)
            {
                toggle = togglePasswordBtn.gameObject.AddComponent<OUTBREAK.UI.PasswordVisibilityToggle>();
            }
            toggle.SetTarget(loginPasswordField, togglePasswordBtn.GetComponent<Image>());
        }

        // Default to Login Tab
        ShowLoginTab();
        SetStatus("", Color.white);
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
        SetStatus("", Color.white);
    }

    // ── Action Handlers ────────────────────────────────────────────────────

    private void OnLoginSubmitClicked()
    {
        string email = loginEmailField ? loginEmailField.text.Trim() : "";
        string pass  = loginPasswordField ? loginPasswordField.text : "";

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(pass))
        {
            SetStatus("Vui lòng nhập đầy đủ Email và Mật khẩu.", Color.red);
            return;
        }

        SetStatus("Đang đăng nhập...", Color.yellow);
        SetButtonsInteractable(false);
        FirebaseAuthManager.Instance.LoginWithEmail(email, pass);
    }

    private void OnGoogleLoginClicked()
    {
        SetStatus("Đang mở trình duyệt để đăng nhập Google...", Color.yellow);
        SetButtonsInteractable(false);
        FirebaseAuthManager.Instance.LoginWithGoogle();
    }

    private void OnSendOtpClicked()
    {
        string email    = regEmailField ? regEmailField.text.Trim() : "";
        string username = regUsernameField ? regUsernameField.text.Trim() : "";

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            SetStatus("Vui lòng nhập địa chỉ Email hợp lệ để nhận mã OTP.", Color.red);
            return;
        }

        SetStatus("Đang kiểm tra email và gửi mã OTP...", Color.yellow);
        if (sendOtpBtn) sendOtpBtn.interactable = false;
        FirebaseAuthManager.Instance.SendRegisterOtp(email, username);
    }

    private void OnRegisterSubmitClicked()
    {
        string email    = regEmailField ? regEmailField.text.Trim() : "";
        string username = regUsernameField ? regUsernameField.text.Trim() : "";
        string pass     = regPasswordField ? regPasswordField.text : "";
        string otp      = regOtpField ? regOtpField.text.Trim() : "";

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(pass))
        {
            SetStatus("Vui lòng nhập Email và Mật khẩu.", Color.red);
            return;
        }

        if (pass.Length < 6)
        {
            SetStatus("Mật khẩu phải có ít nhất 6 ký tự.", Color.red);
            return;
        }

        if (string.IsNullOrWhiteSpace(otp) || otp.Length != 6)
        {
            SetStatus("Vui lòng nhập mã OTP gồm 6 chữ số.", Color.red);
            return;
        }

        SetStatus("Đang xác thực OTP và tạo tài khoản...", Color.yellow);
        SetButtonsInteractable(false);
        FirebaseAuthManager.Instance.ConfirmRegisterWithOtp(email, pass, username, otp);
    }

    // ── Event Callbacks ────────────────────────────────────────────────────

    private void HandleLoginSuccess(UserProfileData profile)
    {
        SetStatus($"Đăng nhập thành công! Chào mừng {profile.username}.", Color.green);
        StartCoroutine(LoadNextScene(1.0f));
    }

    private void HandleRegisterSuccess(UserProfileData profile)
    {
        SetStatus($"Đăng ký thành công! Chào mừng {profile.username}.", Color.green);
        StartCoroutine(LoadNextScene(1.0f));
    }

    private void HandleOtpSent(string message)
    {
        SetStatus(message, Color.green);
        if (sendOtpBtn) sendOtpBtn.interactable = false;
        if (_otpCooldownCoroutine != null) StopCoroutine(_otpCooldownCoroutine);
        _otpCooldownCoroutine = StartCoroutine(StartOtpCooldown(60));
    }

    private void HandleAuthFailed(string error)
    {
        SetStatus(error, Color.red);
        SetButtonsInteractable(true);
        if (sendOtpBtn && _otpCooldownCoroutine == null)
            sendOtpBtn.interactable = true;
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private void SetStatus(string message, Color color)
    {
        if (statusText == null) return;
        statusText.text  = message;
        statusText.color = color;
    }

    private void SetButtonsInteractable(bool value)
    {
        if (loginSubmitBtn) loginSubmitBtn.interactable = value;
        if (googleLoginBtn) googleLoginBtn.interactable = value;
        if (regSubmitBtn)   regSubmitBtn.interactable   = value;
    }

    private IEnumerator StartOtpCooldown(int seconds)
    {
        int remaining = seconds;
        while (remaining > 0)
        {
            if (sendOtpBtnText) sendOtpBtnText.text = $"Gửi lại ({remaining}s)";
            yield return new WaitForSeconds(1f);
            remaining--;
        }

        if (sendOtpBtnText) sendOtpBtnText.text = "Gửi Mã OTP";
        if (sendOtpBtn) sendOtpBtn.interactable = true;
        _otpCooldownCoroutine = null;
    }

    private IEnumerator LoadNextScene(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (!string.IsNullOrEmpty(nextSceneName))
            SceneManager.LoadScene(nextSceneName);
    }

#if UNITY_EDITOR
    private void Reset()
    {
        AutoWireReferences();
    }

    [ContextMenu("Auto-Wire UI References")]
    public void AutoWireReferences()
    {
        Transform root = transform;
        var canvas = GetComponentInParent<Canvas>() ?? GetComponent<Canvas>();
        if (canvas != null) root = canvas.transform;

        if (!loginTab) loginTab = root.Find("Panel_LoginCard/Form_Login")?.gameObject;
        if (!registerTab) registerTab = root.Find("Panel_LoginCard/Form_Register")?.gameObject;

        if (!tabLoginBtn) tabLoginBtn = root.Find("Panel_LoginCard/HeaderTabs/Tab_Login")?.GetComponent<Button>();
        if (!tabRegisterBtn) tabRegisterBtn = root.Find("Panel_LoginCard/HeaderTabs/Tab_Register")?.GetComponent<Button>();

        if (!loginEmailField) loginEmailField = root.Find("Panel_LoginCard/Form_Login/Input_Email")?.GetComponent<TMP_InputField>();
        if (!loginPasswordField) loginPasswordField = root.Find("Panel_LoginCard/Form_Login/Input_Password")?.GetComponent<TMP_InputField>();
        if (!loginSubmitBtn) loginSubmitBtn = root.Find("Panel_LoginCard/Form_Login/Btn_SubmitLogin")?.GetComponent<Button>();
        if (!googleLoginBtn) googleLoginBtn = root.Find("Panel_LoginCard/Form_Login/Btn_GoogleLogin")?.GetComponent<Button>();
        if (!togglePasswordBtn && loginPasswordField != null) 
            togglePasswordBtn = loginPasswordField.transform.Find("Icon_Right_Toggle")?.GetComponent<Button>();

        if (!regEmailField) regEmailField = root.Find("Panel_LoginCard/Form_Register/Input_RegEmail")?.GetComponent<TMP_InputField>();
        if (!regUsernameField) regUsernameField = root.Find("Panel_LoginCard/Form_Register/Input_RegUsername")?.GetComponent<TMP_InputField>();
        if (!regPasswordField) regPasswordField = root.Find("Panel_LoginCard/Form_Register/Input_RegPassword")?.GetComponent<TMP_InputField>();
        if (!regSubmitBtn) regSubmitBtn = root.Find("Panel_LoginCard/Form_Register/Btn_SubmitRegister")?.GetComponent<Button>();

        if (!statusText) statusText = root.Find("Panel_LoginCard/Form_Login/Txt_StatusMessage")?.GetComponent<TextMeshProUGUI>();

        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
