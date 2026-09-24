using TMPro;
using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.Game;

/// <summary>
/// Hiển thị thể lực bằng các object UI đã được tạo sẵn trong Canvas/Hierarchy.
/// Script này không tự tạo Canvas, Image hoặc Text.
/// </summary>
public sealed class StaminaHUD : MonoBehaviour
{
    [Header("Nguồn dữ liệu")]
    [SerializeField] private PlayerStamina source;

    [Header("Tham chiếu UI trong Hierarchy")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image fillImage;
    [SerializeField] private Image accentImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text valueText;
    [SerializeField] private TMP_Text stateText;
    [SerializeField] private TMP_Text controlHintText;

    [Header("Màu hiển thị")]
    [SerializeField] private Color normalColor = new Color(0.16f, 0.9f, 0.75f, 1f);
    [SerializeField] private Color runningColor = new Color(0.22f, 1f, 0.52f, 1f);
    [SerializeField] private Color silentColor = new Color(0.32f, 0.72f, 1f, 1f);
    [SerializeField] private Color recoveryColor = new Color(0.32f, 0.72f, 1f, 1f);
    [SerializeField] private Color warningColor = new Color(1f, 0.73f, 0.18f, 1f);
    [SerializeField] private Color exhaustedColor = new Color(1f, 0.25f, 0.25f, 1f);
    [SerializeField] private Color sprintBlockedColor = new Color(1f, 0.12f, 0.12f, 1f);

    [Header("Cảnh báo theo % sát thương (bị đánh)")]
    [Tooltip("DamagePercentage >= ngưỡng này → thanh chuyển vàng.")]
    [SerializeField, Range(0f, 100f)] private float damageWarningThreshold = 75f;
    [Tooltip("DamagePercentage >= ngưỡng này → thanh chuyển đỏ.")]
    [SerializeField, Range(0f, 100f)] private float damageCriticalThreshold = 100f;
    [SerializeField] private Color damageWarningColor = new Color(1f, 0.82f, 0.2f, 1f);
    [SerializeField] private Color damageCriticalColor = new Color(1f, 0.15f, 0.15f, 1f);

    [Header("Chuyển động UI")]
    [SerializeField, Min(0.1f)] private float fillAnimationSpeed = 2.5f;
    [SerializeField, Min(0.1f)] private float exhaustedPulseSpeed = 8f;

    [Header("Thanh Kích Động (Frenzy Meter)")]
    [Tooltip("Tự tạo 1 thanh riêng ngay dưới thanh Thể Lực để hiển thị FrenzyMeter (0-100 từ PlayerState). Màu tím/hồng rực để không lẫn với các màu Stamina.")]
    [SerializeField] private bool showFrenzyMeter = true;
    [Tooltip("Gán sẵn Image nếu muốn tự dựng UI trong Inspector. Để trống → StaminaHUD tự tạo lúc Awake.")]
    [SerializeField] private Image frenzyFillImage;
    [SerializeField] private Image frenzyBackgroundImage;
    [SerializeField] private Color frenzyColor = new Color(0.85f, 0.15f, 0.9f, 1f);       // Tím/hồng rực — khác hẳn mọi màu Stamina
    [SerializeField] private Color frenzyPulseColor = new Color(1f, 0.35f, 1f, 1f);       // Màu nhấp nháy khi FrenzyMeter gần 100%
    [SerializeField] private Color frenzyBackgroundColor = new Color(0.05f, 0.05f, 0.05f, 0.7f);
    [SerializeField, Min(2f)] private float frenzyBarHeight = 8f;
    [SerializeField] private float frenzyBarGapBelowStamina = 4f;
    [SerializeField, Min(0.1f)] private float frenzyPulseSpeed = 9f;

    private float displayedFill = 1f;
    private RectTransform fillRect;
    private PlayerState playerState;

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
        for (int i = 0; i < _survivorGraphics.Length; i++)
            if (_survivorGraphics[i] != null) _survivorGraphics[i].enabled = !infected && _survivorGraphicsEnabled[i];
    }

    private void ShowCommonPreview()
    {
        ApplyRoleSkin(false);
        displayedFill = 1f;
        if (fillImage != null) { fillImage.fillAmount = 1f; fillImage.rectTransform.localScale = Vector3.one; fillImage.color = normalColor; }
        if (valueText != null) valueText.text = "— / 100";
        if (stateText != null) { stateText.text = "CHỜ VÀO TRẬN"; stateText.color = normalColor; }
        if (accentImage != null) accentImage.color = normalColor;
        if (frenzyBackgroundImage != null) frenzyBackgroundImage.gameObject.SetActive(false);
    }

    private void Awake()
    {
        if (fillImage != null)
            fillRect = fillImage.rectTransform;

        if (titleText != null)
            titleText.text = "THỂ LỰC";

        if (controlHintText != null)
            controlHintText.gameObject.SetActive(false);

        EnsureFrenzyMeterUI();
    }

    /// <summary>
    /// Tự tạo 1 thanh nhỏ ngay dưới thanh Thể Lực để hiển thị FrenzyMeter — không cần dựng tay
    /// trong Inspector. Nếu bạn đã gán sẵn <see cref="frenzyFillImage"/> thì bỏ qua, dùng UI có sẵn.
    /// </summary>
    private void EnsureFrenzyMeterUI()
    {
        if (!showFrenzyMeter || frenzyFillImage != null)
            return;

        // Bám theo đúng chiều rộng của thanh Thể Lực (parent của fillImage) nếu có, để 2 thanh
        // thẳng hàng — fallback về chính panel StaminaHUD nếu chưa gán fillImage.
        RectTransform referenceRect = fillImage != null && fillImage.rectTransform.parent is RectTransform parentOfFill
            ? parentOfFill
            : transform as RectTransform;

        if (referenceRect == null) return;

        GameObject bgGO = new GameObject("FrenzyMeterBackground", typeof(RectTransform), typeof(Image));
        bgGO.transform.SetParent(referenceRect, false);
        RectTransform bgRect = bgGO.GetComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0f, 0f);
        bgRect.anchorMax = new Vector2(1f, 0f);
        bgRect.pivot = new Vector2(0.5f, 1f);
        bgRect.anchoredPosition = new Vector2(0f, -frenzyBarGapBelowStamina);
        bgRect.sizeDelta = new Vector2(0f, frenzyBarHeight);
        frenzyBackgroundImage = bgGO.GetComponent<Image>();
        frenzyBackgroundImage.color = frenzyBackgroundColor;
        frenzyBackgroundImage.raycastTarget = false;

        GameObject fillGO = new GameObject("FrenzyMeterFill", typeof(RectTransform), typeof(Image));
        fillGO.transform.SetParent(bgRect, false);
        RectTransform fillRectT = fillGO.GetComponent<RectTransform>();
        fillRectT.anchorMin = new Vector2(0f, 0f);
        fillRectT.anchorMax = new Vector2(0f, 1f);
        fillRectT.pivot = new Vector2(0f, 0.5f);
        fillRectT.anchoredPosition = Vector2.zero;
        fillRectT.sizeDelta = Vector2.zero;
        frenzyFillImage = fillGO.GetComponent<Image>();
        frenzyFillImage.color = frenzyColor;
        frenzyFillImage.raycastTarget = false;

        frenzyBackgroundImage.gameObject.SetActive(false); // Ẩn khi FrenzyMeter = 0
    }

    /// <summary>Cập nhật độ dài + màu thanh Kích động theo PlayerState.FrenzyMeter (0-100).</summary>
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

        // Gần 100% → nhấp nháy màu sáng hơn để cảnh báo rõ, khác hẳn màu cảnh báo của Stamina
        Color color = frenzyColor;
        if (normalized >= 0.85f)
        {
            float pulse = (Mathf.Sin(Time.unscaledTime * frenzyPulseSpeed) + 1f) * 0.5f;
            color = Color.Lerp(frenzyColor, frenzyPulseColor, pulse);
        }
        frenzyFillImage.color = color;
    }

    private void OnEnable()
    {
        TryBindLocalPlayer();
        displayedFill = source != null ? source.NormalizedStamina : 1f;
        Refresh(true);
        RefreshFrenzyBar();
    }

    private float findPlayerTimer = 0f;

    private void Update()
    {
        if (source != null && (playerState == null || playerState.Object == null
            || !playerState.Object.IsValid || !playerState.HasInputAuthority))
            Bind(null);

        if (source == null)
        {
            findPlayerTimer -= Time.deltaTime;
            if (findPlayerTimer <= 0f)
            {
                findPlayerTimer = 0.5f; // Tối ưu: Chỉ tìm Player mỗi 0.5s thay vì mỗi frame
                TryBindLocalPlayer();
            }
        }

        bool lobby = IsInLobbyScene();
        bool pendingRole = playerState == null || playerState.CurrentRole == OUTBREAK.Core.PlayerRole.Unassigned;
        SetVisible(true);
        if (lobby || source == null || pendingRole)
        {
            ShowCommonPreview();
            return;
        }
        ApplyRoleSkin(playerState.IsInfected);
        // Chỉ cập nhật thông số khi đã tìm thấy Player
        if (source != null)
        {
            Refresh(false);
        }

        // FrenzyMeter đến từ PlayerState, độc lập với PlayerStamina (source) — cập nhật riêng
        // để vẫn hoạt động ngay cả khi source chưa kịp bind.
        RefreshFrenzyBar();
    }


    private static bool IsInLobbyScene()
    {
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        return sceneName.Contains("Lobby");
    }


    private void TryBindLocalPlayer()
    {
        PlayerState player = PlayerState.FindLocalPlayer();
        if (player != null) Bind(player.GetComponent<PlayerStamina>());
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

            // Image không có Sprite sẽ bỏ qua fillAmount. Co RectTransform giúp
            // thanh luôn tụt từ trái sang phải dù UI dùng Image màu đơn sắc.
            if (fillRect == null)
                fillRect = fillImage.rectTransform;

            Vector3 fillScale = fillRect.localScale;
            fillScale.x = displayedFill;
            fillRect.localScale = fillScale;
        }

        if (UsesInfectedSkin)
            _infectedSkin.Refresh(displayedFill, $"{Mathf.CeilToInt(source.CurrentStamina)} / {Mathf.CeilToInt(source.MaxStamina)}",
                GetStateLabel(), source.IsExhausted, source.IsRunning);
        Color stateColor = GetStateColor();

        if (accentImage != null)
            accentImage.color = stateColor;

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

        return normalizedStamina <= 0.25f ? warningColor
            : playerState != null && playerState.IsInfected ? new Color(1f, 0.48f, 0.18f) : normalColor;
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

    /// <summary>
    /// Bị đánh tới ngưỡng % sát thương nào đó → thanh Thể Lực cũng đổi màu cảnh báo,
    /// độc lập với việc bệnh có thật sự khóa chạy hay chưa (IsSprintBlockedByStatus).
    /// </summary>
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
        if (playerState == null || !playerState.IsNetworkReady)
            return false;

        // Tra theo TẦNG bệnh hiện tại (Status Tier) thay vì bảng flat theo loại bệnh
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
