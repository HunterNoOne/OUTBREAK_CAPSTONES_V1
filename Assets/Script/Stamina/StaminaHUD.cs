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
public sealed class StaminaHUD : MonoBehaviour
{
    [Header("Nguồn dữ liệu")]
    [SerializeField] private PlayerStamina source;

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
    [SerializeField] private RectTransform badgeRoleContainer;
    [SerializeField] private TMP_Text badgeRoleText;

    [Header("Màu hiển thị")]
    [SerializeField] private Color normalColor = new Color(0f, 0.96f, 1f, 1f);          // #00F5FF Cyan Neon
    [SerializeField] private Color runningColor = new Color(0.22f, 1f, 0.52f, 1f);
    [SerializeField] private Color silentColor = new Color(0.32f, 0.72f, 1f, 1f);
    [SerializeField] private Color recoveryColor = new Color(0.32f, 0.72f, 1f, 1f);
    [SerializeField] private Color warningColor = new Color(1f, 0.73f, 0.18f, 1f);
    [SerializeField] private Color exhaustedColor = new Color(1f, 0.25f, 0.25f, 1f);
    [SerializeField] private Color sprintBlockedColor = new Color(1f, 0.12f, 0.12f, 1f);

    [Header("Cảnh báo theo % sát thương (bị đánh)")]
    [SerializeField, Range(0f, 100f)] private float damageWarningThreshold = 75f;
    [SerializeField, Range(0f, 100f)] private float damageCriticalThreshold = 100f;
    [SerializeField] private Color damageWarningColor = new Color(1f, 0.82f, 0.2f, 1f);
    [SerializeField] private Color damageCriticalColor = new Color(1f, 0.15f, 0.15f, 1f);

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

    public PlayerStamina Source => source;

    private InfectedStaminaSkin _infectedSkin;
    private Graphic[] _survivorGraphics;
    private bool[] _survivorGraphicsEnabled;
    public bool UsesInfectedSkin => _infectedSkin != null && _infectedSkin.gameObject.activeSelf;

    private void ApplyRoleSkin(bool infected)
    {
        if (infected && _infectedSkin == null)
        {
            var prefab = Resources.Load<InfectedStaminaSkin>("UI/InfectedStaminaSkin");
            if (prefab == null) return;
            _survivorGraphics = GetComponentsInChildren<Graphic>(true);
            _survivorGraphicsEnabled = new bool[_survivorGraphics.Length];
            for (int i = 0; i < _survivorGraphics.Length; i++) _survivorGraphicsEnabled[i] = _survivorGraphics[i].enabled;
            _infectedSkin = Instantiate(prefab, transform, false);
            RectTransform rect = (RectTransform)_infectedSkin.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        if (_infectedSkin == null) return;
        _infectedSkin.gameObject.SetActive(infected);
        if (_survivorGraphics != null)
        {
            for (int i = 0; i < _survivorGraphics.Length; i++)
                if (_survivorGraphics[i] != null) _survivorGraphics[i].enabled = !infected && _survivorGraphicsEnabled[i];
        }
    }

    private void Awake()
    {
        EnsureCardLayout();

        if (controlHintText != null)
            controlHintText.gameObject.SetActive(false);

        if (accentImage != null)
            accentImage.gameObject.SetActive(false);

        EnsureFrenzyMeterUI();
    }

    private void OnEnable()
    {
        EnsureCardLayout();
        TryBindLocalPlayer();
        displayedFill = source != null ? source.NormalizedStamina : 1f;
        Refresh(true);
        RefreshFrenzyBar();
    }

    /// <summary>
    /// Khong render bang code: Tu dong tim va ket noi voi cac UI component co san tren Prefab/Hierarchy.
    /// </summary>
    public void EnsureCardLayout()
    {
        Canvas parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null)
        {
            OUTBREAK.UI.UICanvasStandardizer.StandardizeCanvas(parentCanvas);
        }

        cardRect = GetComponent<RectTransform>();

        cardBackgroundImage = GetComponent<Image>();

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        // Header Title
        if (titleText == null)
        {
            Transform tT = transform.Find("TitleText");
            if (tT == null) tT = transform.Find("Txt_Title");
            if (tT != null) titleText = tT.GetComponent<TMP_Text>();
        }

        // Header Value
        if (valueText == null)
        {
            Transform vT = transform.Find("ValueText");
            if (vT == null) vT = transform.Find("Txt_Value");
            if (vT != null) valueText = vT.GetComponent<TMP_Text>();
        }

        // Bar container
        if (barContainerRect == null)
        {
            Transform barT = transform.Find("Panel_BarContainer");
            if (barT == null) barT = transform.Find("BarBackground");
            if (barT != null)
            {
                barContainerRect = barT.GetComponent<RectTransform>();
                barBackgroundImage = barT.GetComponent<Image>();
            }
        }

        // Fill Image
        if (fillImage == null && barContainerRect != null)
        {
            Transform fT = barContainerRect.Find("BarFill");
            if (fT == null) fT = barContainerRect.Find("Fill");
            if (fT != null) fillImage = fT.GetComponent<Image>();
        }

        if (fillImage != null)
        {
            if (fillImage.sprite == null)
            {
                fillImage.sprite = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd")
                                   ?? Resources.GetBuiltinResource<Sprite>("UI/Skin/Background.psd");
            }
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        }

        // State Text
        if (stateText == null)
        {
            Transform sT = transform.Find("StateText");
            if (sT == null) sT = transform.Find("Txt_State");
            if (sT != null) stateText = sT.GetComponent<TMP_Text>();
        }

        // Badge Role
        if (badgeRoleContainer == null)
        {
            Transform badgeT = transform.Find("Badge_Role");
            if (badgeT != null)
            {
                badgeRoleContainer = badgeT.GetComponent<RectTransform>();
                Transform rTxtT = badgeT.Find("Txt_Role");
                if (rTxtT != null) badgeRoleText = rTxtT.GetComponent<TMP_Text>();
            }
        }

        DisableExternalRoleArtifacts(parentCanvas);
    }

    private void DisableExternalRoleArtifacts(Canvas canvas)
    {
        if (canvas == null) return;
        Transform cT = canvas.transform;
        for (int i = 0; i < cT.childCount; i++)
        {
            Transform child = cT.GetChild(i);
            if (child == transform) continue;
            string n = child.name.ToLower();
            if ((n.Contains("role") || n.Contains("dca")) && !n.Contains("stamina"))
            {
                if (child.GetComponent<Button>() != null || child.name.StartsWith("Btn_Role") || child.name.StartsWith("Badge_Role"))
                {
                    child.gameObject.SetActive(false);
                }
            }
        }
    }

    private void EnsureFrenzyMeterUI()
    {
        if (!showFrenzyMeter || frenzyFillImage != null || barContainerRect == null)
            return;

        Transform bgT = barContainerRect.Find("FrenzyMeterBackground");
        if (bgT != null)
        {
            frenzyBackgroundImage = bgT.GetComponent<Image>();
            Transform fillT = bgT.Find("FrenzyMeterFill");
            if (fillT != null)
                frenzyFillImage = fillT.GetComponent<Image>();
        }
    }

    private void RefreshFrenzyBar()
    {
        if (!showFrenzyMeter || frenzyFillImage == null) return;

        float normalized = playerState != null && playerState.IsNetworkReady
            ? Mathf.Clamp01(playerState.FrenzyMeter / 100f)
            : 0f;
        bool show = normalized > 0.001f;

        if (frenzyBackgroundImage != null)
            frenzyBackgroundImage.gameObject.SetActive(show);

        if (!show) return;

        RectTransform fillRT = frenzyFillImage.rectTransform;
        fillRT.anchorMax = new Vector2(normalized, 1f);

        Color color = frenzyColor;
        if (normalized >= 0.85f)
        {
            float pulse = (Mathf.Sin(Time.unscaledTime * frenzyPulseSpeed) + 1f) * 0.5f;
            color = Color.Lerp(frenzyColor, frenzyPulseColor, pulse);
        }
        frenzyFillImage.color = color;
    }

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
        {
            Refresh(false);
        }

        UpdateRoleBadge();
        RefreshFrenzyBar();
    }

    private void UpdateRoleBadge()
    {
        if (badgeRoleText == null) return;

        if (playerState != null && playerState.IsNetworkReady)
        {
            string role = playerState.CurrentRole.ToString().ToUpper();
            badgeRoleText.text = $"ROLE: {role}";
            if (playerState.CurrentRole == OUTBREAK.Core.PlayerRole.Infected)
                badgeRoleText.color = new Color(1f, 0.35f, 0.35f, 1f);
            else if (playerState.CurrentRole == OUTBREAK.Core.PlayerRole.Survivor)
                badgeRoleText.color = new Color(0.2f, 0.9f, 0.4f, 1f);
            else
                badgeRoleText.color = normalColor;
        }
        else
        {
            badgeRoleText.text = "ROLE: —";
            badgeRoleText.color = normalColor;
        }
    }

    private static bool IsInLobbyScene()
    {
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        return sceneName.Contains("Lobby");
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

        Outbreak.UI.InventoryUIManager inventory =
            UnityEngine.Object.FindFirstObjectByType<Outbreak.UI.InventoryUIManager>();
        if (inventory == null)
            return;

        inventory.SetRoleVisibility(playerState.IsSurvivor || playerState.IsDCA);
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

        Color stateColor = GetStateColor();

        if (valueText != null)
        {
            valueText.text = string.Format(
                "{0} / {1}",
                Mathf.CeilToInt(source.CurrentStamina),
                Mathf.CeilToInt(source.MaxStamina));
        }

        if (stateText != null)
        {
            stateText.text = GetStateLabel();
            stateText.color = stateColor;
        }
    }

    private Color GetBarColor(float normalizedStamina)
    {
        if (IsSprintBlockedByStatus())
            return sprintBlockedColor;

        if (TryGetDamageStageColor(out Color damageColor))
            return damageColor;

        if (source.IsExhausted)
        {
            Color pulsingColor = exhaustedColor;
            pulsingColor.a = Mathf.Lerp(
                0.45f,
                1f,
                (Mathf.Sin(Time.unscaledTime * exhaustedPulseSpeed) + 1f) * 0.5f);
            return pulsingColor;
        }

        // Chuyển màu trực quan: Xanh Cyan (>55%) -> Vàng Cam (25%-55%) -> Đỏ (<=25%) khi thể lực giảm dần
        if (normalizedStamina <= 0.25f)
        {
            return exhaustedColor; // Đỏ khi dưới 25%
        }
        else if (normalizedStamina <= 0.55f)
        {
            float t = (normalizedStamina - 0.25f) / 0.30f;
            return Color.Lerp(exhaustedColor, warningColor, t); // Đỏ chuyển sang Vàng
        }
        else
        {
            float t = (normalizedStamina - 0.55f) / 0.45f;
            return Color.Lerp(warningColor, normalColor, t); // Vàng chuyển sang Xanh Cyan
        }
    }

    private Color GetStateColor()
    {
        if (IsSprintBlockedByStatus())
            return sprintBlockedColor;

        if (TryGetDamageStageColor(out Color damageColor))
            return damageColor;

        if (source.IsExhausted)
            return exhaustedColor;

        switch (source.State)
        {
            case MovementState.Running:
                return runningColor;
            case MovementState.SlowWalking:
                return silentColor;
            default:
                return source.CurrentStamina < source.MaxStamina ? recoveryColor : normalColor;
        }
    }

    private bool TryGetDamageStageColor(out Color color)
    {
        color = default;

        if (playerState == null || !playerState.IsNetworkReady)
            return false;

        float damage = playerState.DamagePercentage;

        if (damage >= damageCriticalThreshold)
        {
            color = damageCriticalColor;
            return true;
        }

        if (damage >= damageWarningThreshold)
        {
            color = damageWarningColor;
            return true;
        }

        return false;
    }

    private string GetStateLabel()
    {
        if (IsSprintBlockedByStatus())
            return playerState != null && playerState.IsNetworkReady && playerState.IsIncapacitated
                ? "GỤC NGÃ"
                : "CHỈ ĐI BỘ";

        if (source.IsExhausted)
            return "KIỆT SỨC";

        switch (source.State)
        {
            case MovementState.Running:
                return "ĐANG CHẠY";
            case MovementState.SlowWalking:
                return "ĐI CHẬM  |  IM LẶNG";
            case MovementState.Walking:
                return source.CurrentStamina < source.MaxStamina ? "ĐANG HỒI PHỤC" : "DI CHUYỂN";
            default:
                return source.CurrentStamina < source.MaxStamina ? "ĐANG HỒI PHỤC" : "ĐỨNG YÊN";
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

        canvasGroup.alpha = visible ? 1f : 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }
}
