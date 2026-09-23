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
    [SerializeField, Min(2f)] private float frenzyBarHeight = 4f;
    [SerializeField] private float frenzyPulseSpeed = 9f;

    private float displayedFill = 1f;
    private PlayerState playerState;
    private float findPlayerTimer = 0f;

    private static Sprite _cachedCardBg;
    private static Sprite _cachedBarBg;
    private static Sprite _cachedPillBg;
    private static Sprite _cachedSolidWhite;

    public PlayerStamina Source => source;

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
    /// Tạo Sprite bo tròn góc mượt mà kèm đường viền (Border) công nghệ cao.
    /// </summary>
    private static Sprite CreateRoundedSprite(int size, int radius, Color fillColor, Color borderColor, float borderThickness = 1.5f)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[size * size];
        float r = radius;
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x < half ? (r - x) : (x - (size - 1 - r));
                float py = y < half ? (r - y) : (y - (size - 1 - r));

                float dist = 0f;
                if (px > 0 && py > 0)
                {
                    dist = Mathf.Sqrt(px * px + py * py) - r;
                }

                float alpha = Mathf.Clamp01(1f - dist);
                if (alpha <= 0.001f)
                {
                    pixels[y * size + x] = Color.clear;
                }
                else
                {
                    float innerDist = dist + borderThickness;
                    float borderAlpha = Mathf.Clamp01(1f - Mathf.Abs(innerDist));
                    Color pixelCol = innerDist > 0
                        ? Color.Lerp(fillColor, borderColor, borderAlpha)
                        : fillColor;
                    pixelCol.a *= alpha;
                    pixels[y * size + x] = pixelCol;
                }
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }

    private static Sprite GetSolidWhiteSprite()
    {
        if (_cachedSolidWhite != null) return _cachedSolidWhite;
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] cols = new Color[16];
        for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
        tex.SetPixels(cols);
        tex.Apply();
        _cachedSolidWhite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        return _cachedSolidWhite;
    }

    /// <summary>
    /// Xây dựng và chuẩn hóa toàn bộ bố cục Card Kính Mờ Panel_StaminaHUD (380x95 px).
    /// </summary>
    public void EnsureCardLayout()
    {
        Canvas parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null)
        {
            OUTBREAK.UI.UICanvasStandardizer.StandardizeCanvas(parentCanvas);
        }

        // 1. Root Card RectTransform: Width = 380, Height = 95, Top - Left (30, -30)
        cardRect = GetComponent<RectTransform>();
        if (cardRect != null)
        {
            cardRect.anchorMin = new Vector2(0f, 1f);
            cardRect.anchorMax = new Vector2(0f, 1f);
            cardRect.pivot = new Vector2(0f, 1f);
            cardRect.localScale = Vector3.one;
            cardRect.sizeDelta = new Vector2(380f, 95f);
            cardRect.anchoredPosition = new Vector2(30f, -30f);
        }

        // Nền Card Kính Mờ: #071520 (Alpha = 0.85), viền neon #00F5FF (Alpha = 0.35, 12px bo góc)
        cardBackgroundImage = GetComponent<Image>();
        if (cardBackgroundImage == null)
            cardBackgroundImage = gameObject.AddComponent<Image>();

        if (_cachedCardBg == null)
        {
            _cachedCardBg = CreateRoundedSprite(48, 12,
                new Color(0.027f, 0.082f, 0.125f, 0.85f),
                new Color(0f, 0.96f, 1f, 0.35f),
                1.5f);
        }
        cardBackgroundImage.sprite = _cachedCardBg;
        cardBackgroundImage.type = Image.Type.Sliced;
        cardBackgroundImage.color = Color.white;
        cardBackgroundImage.raycastTarget = false;

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        TMP_FontAsset font = titleText != null ? titleText.font : null;

        // 2. Hàng 1 (Header):
        // Title: "THỂ LỰC" (fontSize = 16, Bold, màu trắng)
        if (titleText == null)
        {
            Transform tT = transform.Find("TitleText");
            if (tT == null) tT = transform.Find("Txt_Title");
            if (tT != null) titleText = tT.GetComponent<TMP_Text>();
        }
        if (titleText != null)
        {
            RectTransform trt = titleText.rectTransform;
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(0f, 1f);
            trt.pivot = new Vector2(0f, 1f);
            trt.anchoredPosition = new Vector2(18f, -14f);
            trt.sizeDelta = new Vector2(150f, 22f);

            titleText.text = "THỂ LỰC";
            titleText.fontSize = 16f;
            titleText.fontStyle = FontStyles.Bold;
            titleText.color = Color.white;
            titleText.alignment = TextAlignmentOptions.Left;
            titleText.raycastTarget = false;
        }

        // Value: "100 / 100" (fontSize = 14, màu xám nhạt #A0C0D0)
        if (valueText == null)
        {
            Transform vT = transform.Find("ValueText");
            if (vT == null) vT = transform.Find("Txt_Value");
            if (vT != null) valueText = vT.GetComponent<TMP_Text>();
        }
        if (valueText != null)
        {
            RectTransform vrt = valueText.rectTransform;
            vrt.anchorMin = new Vector2(1f, 1f);
            vrt.anchorMax = new Vector2(1f, 1f);
            vrt.pivot = new Vector2(1f, 1f);
            vrt.anchoredPosition = new Vector2(-18f, -14f);
            vrt.sizeDelta = new Vector2(140f, 22f);

            valueText.fontSize = 14f;
            valueText.fontStyle = FontStyles.Normal;
            valueText.color = new Color(0.627f, 0.753f, 0.816f, 1f); // #A0C0D0
            valueText.alignment = TextAlignmentOptions.Right;
            valueText.raycastTarget = false;
        }

        // 3. Hàng 2 (Thanh tiến trình Stamina Bar):
        // Container khung thanh: Chiều cao = 12px, bo tròn 6px, nền đen tối #0B202E, RectMask2D
        Transform barT = transform.Find("Panel_BarContainer");
        if (barT == null)
        {
            // Kiểm tra Bar cũ
            barT = transform.Find("BarBackground");
            if (barT != null)
            {
                barT.name = "Panel_BarContainer";
            }
            else
            {
                GameObject barGO = new GameObject("Panel_BarContainer", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
                barGO.transform.SetParent(transform, false);
                barT = barGO.transform;
            }
        }

        barContainerRect = barT.GetComponent<RectTransform>();
        barContainerRect.anchorMin = new Vector2(0f, 1f);
        barContainerRect.anchorMax = new Vector2(1f, 1f);
        barContainerRect.pivot = new Vector2(0.5f, 1f);
        barContainerRect.anchoredPosition = new Vector2(0f, -42f);
        barContainerRect.sizeDelta = new Vector2(-36f, 12f); // Lề trái 18px, phải 18px => rộng 344px

        barBackgroundImage = barT.GetComponent<Image>();
        if (barBackgroundImage == null)
            barBackgroundImage = barT.gameObject.AddComponent<Image>();

        if (_cachedBarBg == null)
        {
            _cachedBarBg = CreateRoundedSprite(32, 6,
                new Color(0.043f, 0.125f, 0.180f, 1f), // #0B202E
                new Color(0.08f, 0.22f, 0.32f, 0.5f),
                1f);
        }
        barBackgroundImage.sprite = _cachedBarBg;
        barBackgroundImage.type = Image.Type.Sliced;
        barBackgroundImage.color = Color.white;
        barBackgroundImage.raycastTarget = false;

        RectMask2D mask = barT.GetComponent<RectMask2D>();
        if (mask == null)
            mask = barT.gameObject.AddComponent<RectMask2D>();

        // Fill Bar (Image type = Filled, Horizontal, Cyan Neon #00F5FF)
        if (fillImage == null)
        {
            Transform fT = barT.Find("BarFill");
            if (fT == null) fT = barT.Find("Fill");
            if (fT != null) fillImage = fT.GetComponent<Image>();
        }
        if (fillImage == null)
        {
            GameObject fGO = new GameObject("BarFill", typeof(RectTransform), typeof(Image));
            fGO.transform.SetParent(barT, false);
            fillImage = fGO.GetComponent<Image>();
        }
        else if (fillImage.transform.parent != barT)
        {
            fillImage.transform.SetParent(barT, false);
        }

        fillImage.sprite = GetSolidWhiteSprite();
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImage.color = normalColor;
        fillImage.raycastTarget = false;

        RectTransform fillRT = fillImage.rectTransform;
        fillRT.anchorMin = Vector2.zero;
        fillRT.anchorMax = Vector2.one;
        fillRT.offsetMin = Vector2.zero;
        fillRT.offsetMax = Vector2.zero;
        fillRT.pivot = new Vector2(0f, 0.5f);
        fillRT.localScale = Vector3.one;

        // 4. Hàng 3 (Sub-info):
        // Bên trái: stateText ("ĐỨNG YÊN" / "ĐANG HỒI PHỤC", fontSize = 12, light cyan #80F0FF)
        if (stateText == null)
        {
            Transform sT = transform.Find("StateText");
            if (sT == null) sT = transform.Find("Txt_State");
            if (sT != null) stateText = sT.GetComponent<TMP_Text>();
        }
        if (stateText != null)
        {
            RectTransform srt = stateText.rectTransform;
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(0f, 0f);
            srt.pivot = new Vector2(0f, 0f);
            srt.anchoredPosition = new Vector2(18f, 14f);
            srt.sizeDelta = new Vector2(200f, 20f);

            stateText.fontSize = 12f;
            stateText.fontStyle = FontStyles.Bold;
            stateText.color = new Color(0.502f, 0.941f, 1f, 1f); // #80F0FF
            stateText.alignment = TextAlignmentOptions.Left;
            stateText.raycastTarget = false;
        }

        // Bên phải: Badge_Role dạng viên thuốc viền neon chứa "ROLE: DCA" (fontSize = 11, bold, #00F5FF)
        Transform badgeT = transform.Find("Badge_Role");
        if (badgeT == null)
        {
            GameObject bGO = new GameObject("Badge_Role", typeof(RectTransform), typeof(Image));
            bGO.transform.SetParent(transform, false);
            badgeT = bGO.transform;

            GameObject txtGO = new GameObject("Txt_Role", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGO.transform.SetParent(badgeT, false);
        }

        badgeRoleContainer = badgeT.GetComponent<RectTransform>();
        badgeRoleContainer.anchorMin = new Vector2(1f, 0f);
        badgeRoleContainer.anchorMax = new Vector2(1f, 0f);
        badgeRoleContainer.pivot = new Vector2(1f, 0f);
        badgeRoleContainer.anchoredPosition = new Vector2(-18f, 12f);
        badgeRoleContainer.sizeDelta = new Vector2(92f, 22f);

        Image badgeImg = badgeT.GetComponent<Image>();
        if (_cachedPillBg == null)
        {
            _cachedPillBg = CreateRoundedSprite(48, 11,
                new Color(0.035f, 0.11f, 0.16f, 0.95f),
                new Color(0f, 0.96f, 1f, 0.8f),
                1.2f);
        }
        badgeImg.sprite = _cachedPillBg;
        badgeImg.type = Image.Type.Sliced;
        badgeImg.color = Color.white;
        badgeImg.raycastTarget = false;

        Transform rTxtT = badgeT.Find("Txt_Role");
        if (rTxtT != null)
        {
            badgeRoleText = rTxtT.GetComponent<TMP_Text>();
            if (badgeRoleText == null) badgeRoleText = rTxtT.gameObject.AddComponent<TextMeshProUGUI>();

            RectTransform rtrt = badgeRoleText.rectTransform;
            rtrt.anchorMin = Vector2.zero;
            rtrt.anchorMax = Vector2.one;
            rtrt.offsetMin = Vector2.zero;
            rtrt.offsetMax = Vector2.zero;

            if (font != null) badgeRoleText.font = font;
            badgeRoleText.fontSize = 11f;
            badgeRoleText.fontStyle = FontStyles.Bold;
            badgeRoleText.color = normalColor;
            badgeRoleText.alignment = TextAlignmentOptions.Center;
            badgeRoleText.raycastTarget = false;
            badgeRoleText.text = "ROLE: DCA";
        }

        // Tắt mọi nút hoặc text ROLE lạc trôi ngoài Canvas để UI luôn gọn gàng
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
                // Nếu là một GameObject nhỏ hiển thị role lạc trôi
                if (child.GetComponent<Button>() != null || child.name.StartsWith("Btn_Role") || child.name.StartsWith("Badge_Role"))
                {
                    child.gameObject.SetActive(false);
                }
            }
        }
    }

    private void EnsureFrenzyMeterUI()
    {
        if (!showFrenzyMeter || frenzyFillImage != null)
            return;

        if (barContainerRect == null) return;

        GameObject bgGO = new GameObject("FrenzyMeterBackground", typeof(RectTransform), typeof(Image));
        bgGO.transform.SetParent(barContainerRect, false);
        RectTransform bgRect = bgGO.GetComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0f, 0f);
        bgRect.anchorMax = new Vector2(1f, 0f);
        bgRect.pivot = new Vector2(0.5f, 0f);
        bgRect.anchoredPosition = Vector2.zero;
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

        frenzyBackgroundImage.gameObject.SetActive(false);
    }

    private void RefreshFrenzyBar()
    {
        if (!showFrenzyMeter || frenzyFillImage == null) return;

        float normalized = playerState != null ? Mathf.Clamp01(playerState.FrenzyMeter / 100f) : 0f;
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

        if (playerState != null)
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
            badgeRoleText.text = "ROLE: DCA";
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
            return;
        }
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

        return normalizedStamina <= 0.25f ? warningColor : normalColor;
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

        if (playerState == null)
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
            return playerState != null && playerState.IsIncapacitated ? "GỤC NGÃ" : "CHỈ ĐI BỘ";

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
        if (playerState == null)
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
