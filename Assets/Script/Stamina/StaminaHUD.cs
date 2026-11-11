using TMPro;
using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.Game;

/// <summary>
/// Panel_StaminaHUD - Thiết kế Card Kính Mờ Độc Lập Cho HUD Thể Lực & Trạng Thái:
/// - Kích thước tổng thể: Width = 380, Height = 95. Anchor: Top - Left (PosX = 30, PosY = -30).
/// - Nền Card: Kính mờ đen xanh bo góc 12px #071520 (Alpha = 0.85), viền mỏng neon #00F5FF (Alpha = 0.35).
/// - Hàng 1 (Header):
///   * Bên trái: TMP_Text "THỂ LỰC" (fontSize = 16, Bold, màu trắng).
///   * Bên phải: TMP_Text giá trị "100 / 100" (fontSize = 14, màu xám nhạt #A0C0D0).
/// - Hàng 2 (Thanh tiến trình Stamina Bar):
///   * Khung thanh: Chiều cao = 12px, bo tròn 6px, nền đen tối #0B202E.
///   * RectMask2D chống tràn viền tuyệt đối, Fill Bar màu Cyan Neon #00F5FF.
/// - Hàng 3 (Sub-info):
///   * Bên trái: TMP_Text trạng thái ("ĐỨNG YÊN" / "ĐANG HỒI PHỤC", fontSize = 12, light cyan #80F0FF).
///   * Bên phải: Badge_Role dạng viên thuốc viền neon chứa text "ROLE: DCA" (fontSize = 11, bold, #00F5FF).
/// </summary>
public sealed partial class StaminaHUD : MonoBehaviour
{
    [Header("Nguồn dữ liệu")]
    [SerializeField] private PlayerStamina source;
    [SerializeField] private InfectedStaminaSkin infectedSkinPrefab;

    [Header("Tham chiếu UI")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform cardRect;
    [SerializeField] private Image cardBackgroundImage;
    [SerializeField] private RectTransform barContainerRect;
    [SerializeField] private Image barBackgroundImage;
    [SerializeField] private Image fillImage;
    [SerializeField] private Image accentImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text valueText;
    [SerializeField] private TMP_Text stateText;
    [SerializeField] private TMP_Text controlHintText;
    [SerializeField] private GameObject healthRoot;
    [SerializeField] private Image healthFillImage;
    [SerializeField] private TMP_Text healthValue;
    [SerializeField] private RectTransform badgeRoleContainer;
    [SerializeField] private TMP_Text badgeRoleText;

    [Header("Màu hiển thị")]
    [SerializeField] private Color normalColor = new Color(0.145f, 0.851f, 0.804f, 1f);          // #25D9CD Accent Active
    [SerializeField] private Color runningColor = new Color(0.145f, 0.851f, 0.804f, 1f);         // #25D9CD Accent Active
    [SerializeField] private Color silentColor = new Color(0.518f, 0.573f, 0.651f, 1f);          // #8492A6 Text Secondary
    [SerializeField] private Color recoveryColor = new Color(0.145f, 0.851f, 0.804f, 1f);        // #25D9CD Accent Active
    [SerializeField] private Color warningColor = new Color(0.855f, 0.714f, 0.310f, 1f);         // #DAB64F Warning Amber
    [SerializeField] private Color exhaustedColor = new Color(0.878f, 0.337f, 0.337f, 1f);       // #E05656 Critical Red
    [SerializeField] private Color sprintBlockedColor = new Color(0.878f, 0.337f, 0.337f, 1f);

    [Header("Cảnh báo theo % sát thương (bị đánh)")]
    [SerializeField, Range(0f, 100f)] private float damageWarningThreshold = 75f;
    [SerializeField, Range(0f, 100f)] private float damageCriticalThreshold = 100f;
    [SerializeField] private Color damageWarningColor = new Color(0.855f, 0.714f, 0.310f, 1f);
    [SerializeField] private Color damageCriticalColor = new Color(0.878f, 0.337f, 0.337f, 1f);

    [Header("Chuyển động UI")]
    [SerializeField, Min(0.1f)] private float fillAnimationSpeed = 3f;
    [SerializeField, Min(0.1f)] private float exhaustedPulseSpeed = 8f;

    [Header("Thanh Kích Động (Frenzy Meter)")]
    [SerializeField] private bool showFrenzyMeter = true;
    [SerializeField] private Image frenzyFillImage;
    [SerializeField] private Image frenzyBackgroundImage;
    [SerializeField] private Color frenzyColor = new Color(0.85f, 0.15f, 0.9f, 1f);
    [SerializeField] private Color frenzyPulseColor = new Color(1f, 0.35f, 1f, 1f);
    [SerializeField] private Color frenzyBackgroundColor = new Color(0.05f, 0.05f, 0.05f, 0.7f);
    [SerializeField] private float frenzyPulseSpeed = 9f;

    private float displayedFill = 1f;
    private PlayerState playerState;
    private float findPlayerTimer = 0f;
    private Vector2 _baseCardPosition;
    private Vector2 _baseCardSize;
    private bool _cardLayoutCaptured;
    private RectTransform _voiceRect;
    private float _voiceSearchTimer;

    // Cache FPS & Zero GC Alloc
    private int _lastStaminaInt = -999;
    private int _lastMaxStaminaInt = -999;
    private OUTBREAK.Core.PlayerRole? _lastRole = null;
    private Outbreak.UI.InventoryUIManager _cachedInventoryUI;
    private bool _lastInventoryVisibility = false;
    private bool _hasSetInventoryVisibility = false;
    private static bool _cachedIsLobby = false;
    private static bool _lobbyCheckInitialized = false;

    private RectTransform VoiceRect()
    {
        if (_voiceRect != null)
            return _voiceRect;
        _voiceSearchTimer -= Time.unscaledDeltaTime;
        if (_voiceSearchTimer > 0f)
            return null;
        _voiceSearchTimer = 1f;
        OUTBREAK.UI.VoiceChatHUD voice = UnityEngine.Object.FindFirstObjectByType<OUTBREAK.UI.VoiceChatHUD>(FindObjectsInactive.Include);
        _voiceRect = voice != null ? voice.transform as RectTransform : null;
        return _voiceRect;
    }

    public PlayerStamina Source => source;

    private InfectedStaminaSkin _infectedSkin;
    private Graphic[] _survivorGraphics;
    private bool[] _survivorGraphicsEnabled;
    public bool UsesInfectedSkin => _infectedSkin != null && _infectedSkin.gameObject.activeSelf;

    private void ApplyRoleSkin(bool infected)
    {
        if (infected && _infectedSkin == null)
        {
            if (infectedSkinPrefab == null) return;
            _survivorGraphics = GetComponentsInChildren<Graphic>(true);
            _survivorGraphicsEnabled = new bool[_survivorGraphics.Length];
            for (int i = 0; i < _survivorGraphics.Length; i++) _survivorGraphicsEnabled[i] = _survivorGraphics[i].enabled;
            _infectedSkin = Instantiate(infectedSkinPrefab, transform, false);
            RectTransform rect = (RectTransform)_infectedSkin.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = new Vector3(0.92f, 0.78f, 1f);
        }
        if (_infectedSkin == null) return;
        _infectedSkin.gameObject.SetActive(infected);
        PlaceCardForRole(infected);
        if (_survivorGraphics != null)
        {
            for (int i = 0; i < _survivorGraphics.Length; i++)
                if (_survivorGraphics[i] != null) _survivorGraphics[i].enabled = !infected && _survivorGraphicsEnabled[i];
        }
    }

    private void PlaceCardForRole(bool infected)
    {
        if (cardRect == null)
            return;
        if (!_cardLayoutCaptured)
        {
            _baseCardPosition = cardRect.anchoredPosition;
            _baseCardSize = cardRect.sizeDelta;
            _cardLayoutCaptured = true;
        }

        if (!infected)
        {
            cardRect.anchoredPosition = _baseCardPosition;
            cardRect.sizeDelta = _baseCardSize;
            return;
        }

        const float width = 432f;
        const float height = 318f;
        const float margin = 12f;
        float y = margin;
        RectTransform parent = cardRect.parent as RectTransform;
        if (parent != null && parent.rect.height > height + margin)
            y = parent.rect.height - height - margin;

        cardRect.sizeDelta = new Vector2(width, height);
        cardRect.anchoredPosition = new Vector2(margin, y);
    }

    private void Awake()
    {
        EnsureCardLayout();

        if (controlHintText != null)
            controlHintText.gameObject.SetActive(false);

        if (stateText != null)
            stateText.gameObject.SetActive(false);

        if (accentImage != null)
            accentImage.gameObject.SetActive(false);

        EnsureFrenzyMeterUI();

        Outbreak.UI.StatusBuffHUD.EnsureInstance();
    }

    private void OnEnable()
    {
        EnsureCardLayout();
        TryBindLocalPlayer();
        displayedFill = source != null ? source.NormalizedStamina : 1f;
        Refresh(true);
        RefreshHealthBar(true);
        RefreshFrenzyBar();
        Outbreak.UI.StatusBuffHUD.EnsureInstance();
    }

    /// <summary>
    /// Khong render bang code: Tu dong tim va ket noi voi cac UI component co san tren Prefab/Hierarchy.
    /// </summary>


    private void Update()
    {
        if (source == null)
        {
            findPlayerTimer -= Time.deltaTime;
            if (findPlayerTimer <= 0f)
            {
                findPlayerTimer = 0.5f;
                TryBindLocalPlayer();
            }
        }

        if (IsInLobbyScene())
        {
            SetVisible(false);
            return;
        }

        SetVisible(true);

        if (playerState != null && playerState.IsNetworkReady)
        {
            ApplyRoleSkin(playerState.IsInfected);
            ApplyInventoryVisibility();
        }

        if (source != null)
            Refresh(false);

        RefreshHealthBar(false);
        UpdateRoleBadge();
        RefreshFrenzyBar();
    }

    private void UpdateRoleBadge()
    {
        if (badgeRoleText == null) return;

        if (playerState != null && playerState.IsNetworkReady)
        {
            var currentRole = playerState.CurrentRole;
            if (!_lastRole.HasValue || currentRole != _lastRole.Value)
            {
                _lastRole = currentRole;
                string role = currentRole.ToString().ToUpper();
                badgeRoleText.text = $"ROLE: {role}";
                if (currentRole == OUTBREAK.Core.PlayerRole.Infected)
                    badgeRoleText.color = new Color(1f, 0.35f, 0.35f, 1f);
                else if (currentRole == OUTBREAK.Core.PlayerRole.Survivor)
                    badgeRoleText.color = new Color(0.2f, 0.9f, 0.4f, 1f);
                else
                    badgeRoleText.color = normalColor;
            }
        }
        else
        {
            if (_lastRole.HasValue)
            {
                _lastRole = null;
                badgeRoleText.text = "ROLE: —";
                badgeRoleText.color = normalColor;
            }
        }
    }

    private static bool IsInLobbyScene()
    {
        if (!_lobbyCheckInitialized)
        {
            _lobbyCheckInitialized = true;
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            _cachedIsLobby = sceneName.Contains("Lobby");
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) =>
            {
                _cachedIsLobby = scene.name.Contains("Lobby");
            };
        }
        return _cachedIsLobby;
    }

    private void TryBindLocalPlayer()
    {
        PlayerController[] players = UnityEngine.Object.FindObjectsByType<PlayerController>(
            FindObjectsInactive.Exclude,
            FindObjectsSortMode.None);

        foreach (PlayerController player in players)
        {
            if (player == null || !player.HasInputAuthority)
                continue;

            PlayerStamina stamina = player.GetComponent<PlayerStamina>();
            if (stamina == null)
                continue;

            Bind(stamina);
            playerState = player.GetComponent<PlayerState>();
            ApplyInventoryVisibility();
            return;
        }

        PlayerState localState = PlayerState.FindLocalPlayer();
        if (localState == null)
            return;

        PlayerStamina infectedStamina = localState.GetComponent<PlayerStamina>();
        if (infectedStamina == null)
            return;

        Bind(infectedStamina);
        playerState = localState;
        ApplyInventoryVisibility();
    }

    private void ApplyInventoryVisibility()
    {
        if (playerState == null)
            return;

        bool targetVisibility = playerState.IsSurvivor || playerState.IsDCA;
        if (_hasSetInventoryVisibility && _lastInventoryVisibility == targetVisibility && _cachedInventoryUI != null)
            return;

        if (_cachedInventoryUI == null)
            _cachedInventoryUI = UnityEngine.Object.FindFirstObjectByType<Outbreak.UI.InventoryUIManager>();

        if (_cachedInventoryUI == null)
            return;

        _cachedInventoryUI.SetRoleVisibility(targetVisibility);
        _lastInventoryVisibility = targetVisibility;
        _hasSetInventoryVisibility = true;
    }

    public void Bind(PlayerStamina stamina)
    {
        if (source == stamina)
        {
            if (playerState == null && source != null)
                playerState = source.GetComponent<PlayerState>();
            return;
        }

        source = stamina;
        playerState = source != null ? source.GetComponent<PlayerState>() : null;

        displayedFill = source != null ? source.NormalizedStamina : 1f;
        Refresh(true);
        RefreshHealthBar(true);
        RefreshFrenzyBar();
        UpdateRoleBadge();
    }

    private void Refresh(bool immediate)
    {
        if (source == null)
            return;

        float targetFill = source.NormalizedStamina;
        displayedFill = immediate
            ? targetFill
            : Mathf.MoveTowards(
                displayedFill,
                targetFill,
                Time.unscaledDeltaTime * fillAnimationSpeed);

        if (fillImage != null)
        {
            fillImage.fillAmount = displayedFill;
            fillImage.color = GetBarColor(targetFill);
        }

        if (UsesInfectedSkin)
        {
            _infectedSkin.Refresh(displayedFill, $"{Mathf.CeilToInt(source.CurrentStamina)} / {Mathf.CeilToInt(source.MaxStamina)}",
                GetStateLabel(), source.IsExhausted, source.IsRunning);
        }

        if (valueText != null)
        {
            int curStam = Mathf.CeilToInt(source.CurrentStamina);
            int maxStam = Mathf.CeilToInt(source.MaxStamina);
            if (curStam != _lastStaminaInt || maxStam != _lastMaxStaminaInt)
            {
                _lastStaminaInt = curStam;
                _lastMaxStaminaInt = maxStam;
                valueText.text = $"{curStam}/{maxStam}";
            }
        }

        if (stateText != null && stateText.gameObject.activeSelf)
        {
            stateText.text = GetStateLabel();
            stateText.color = GetStateColor();
        }
    }



    private bool IsSprintBlockedByStatus()
    {
        if (playerState == null || !playerState.IsNetworkReady
            || playerState.Object == null || !playerState.Object.IsValid)
            return false;

        return playerState.IsIncapacitated
            || playerState.CurrentTierBlocksSprint;
    }

    private void SetVisible(bool visible)
    {
        if (canvasGroup == null)
            return;

        float targetAlpha = !visible ? 0f : InfectedSkillPickHUD.IsChoosingSkill ? 0.16f : 1f;
        if (Mathf.Approximately(canvasGroup.alpha, targetAlpha))
            return;

        canvasGroup.alpha = targetAlpha;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }
}
