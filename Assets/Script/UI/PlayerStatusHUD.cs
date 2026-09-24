using UnityEngine;
using UnityEngine.UI;
using TMPro;
using OUTBREAK.Game;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// HUD hiển thị trạng thái người chơi:
/// - % Sát thương (DamagePercentage)
/// - Biểu tượng loại Bệnh hiện tại (DiseaseType)
/// - Thanh đếm ngược khi đang Gục ngã (IncapacitationTimer)
/// 
/// Attach lên Canvas trong scene. Gọi Bind() từ PlayerController khi spawn xong.
/// </summary>
public class PlayerStatusHUD : MonoBehaviour
{
    [Header("Damage Ring")]
    public bool showDamagePanel = false;
    public GameObject damagePanel;
    public TextMeshProUGUI damagePercentageText;
    public Image damageBarFill;
    [Tooltip("Ngưỡng gục ngã (khớp với baseResistance trong PlayerState)")]
    public float incapacitationThreshold = 100f;
    [Tooltip("Độ mượt của animation vòng tròn (cao hơn = mượt hơn)")]
    public float fillSmoothSpeed = 8f;

    [Header("Icon trạng thái (giữa Donut)")]
    [Tooltip("Image hiển thị icon trạng thái tổng thể (giữa vòng tròn)")]
    public Image centerStateIcon;
    [Tooltip("Icon khi khỏe mạnh (0% tổn thương)")]
    public Sprite iconStateHealthy;
    [Tooltip("Icon khi mắc bệnh")]
    public Sprite iconStateDiseased;
    [Tooltip("Icon khi gục ngã")]
    public Sprite iconStateIncapacitated;

    // Màu sắc 3 giai đoạn
    private static readonly Color ColorSafe    = new Color(0.2f, 0.85f, 0.2f);
    private static readonly Color ColorWarning = new Color(1.0f, 0.75f, 0.0f);
    private static readonly Color ColorDanger  = new Color(0.9f, 0.1f, 0.1f);

    private float _targetFill;
    private float _currentFill;
    private float _iconFadeTarget;    // Alpha đích của disease icon
    private float _iconFadeCurrent;   // Alpha hiện tại (smooth)
    private DiseaseType _lastDisease = DiseaseType.None;
    private bool _hasRenderedDiseaseStatus;

    // Khi PlayerState có gán DiseaseTierProfile, HUD ưu tiên dữ liệu Tier thật (icon/tên đúng
    // với debuff đang áp dụng) thay vì đoán theo ngưỡng % cũ (useDamageStatusStages).
    private bool _usingTierData;
    private int  _lastTierIndex = int.MinValue;

    [Header("Disease Status")]
    public GameObject diseasePanel;
    public Image diseaseIcon;
    public TextMeshProUGUI diseaseNameText;
    [Tooltip("Bật nếu muốn hiện icon Healthy/None khi người chơi chưa dính trạng thái.")]
    public bool showHealthyStatusIcon = true;
    [Tooltip("Tự canh icon trạng thái ở góc trái dưới màn hình và áp kích thước bên dưới.")]
    public bool autoApplyStatusIconLayout = true;
    [Tooltip("Kích thước icon trạng thái (px). Mặc định 32 = 1/4 kích thước gốc (128).")]
    [Min(16f)] public float statusIconSize = 32f;
    [Tooltip("Khoảng cách (x, y) từ góc trái-dưới màn hình tới icon.")]
    public Vector2 statusIconOffset = new Vector2(24f, 24f);
    [SerializeField] private bool showDiseaseNameText = false;

    [Header("Damage Status Stages")]
    public bool useDamageStatusStages = true;
    [Range(0f, 100f)] public float weaknessStagePercent = 25f;
    [Range(0f, 100f)] public float bleedingStagePercent = 50f;
    [Range(0f, 100f)] public float paralysisStagePercent = 75f;

    [Header("Status Icons - Assign In Prefab")]
    public Sprite healthyStatusIcon;
    public Sprite weaknessStatusIcon;
    public Sprite paralysisStatusIcon;
    public Sprite bleedingStatusIcon;
    public Sprite frenzyStatusIcon;

    [System.Serializable]
    public struct DiseaseUIDefinition
    {
        public DiseaseType disease;
        public string displayName;
        public Sprite icon;
    }

    [Header("Disease Database")]
    public System.Collections.Generic.List<DiseaseUIDefinition> diseaseDatabase;
    
    // Lưu cache dạng Dictionary để truy xuất cực nhanh thay vì dùng switch/case
    private System.Collections.Generic.Dictionary<DiseaseType, DiseaseUIDefinition> _diseaseDict;

    [Header("Incapacitation Timer")]
    public GameObject incapacitationPanel;
    public TextMeshProUGUI incapacitationTimerText;
    public Image incapacitationTimerFill;
    public float maxIncapacitationTime = 30f;

    [Header("Incapacitation Banner")]
    public GameObject incapacitatedBanner;

    private PlayerState _source;

    public PlayerState Source => _source;

    private void Awake()
    {
        AutoWireMissingReferences();
        EnsureDiseaseDatabase();
        ApplyStatusIconLayout();
        ResetDiseaseDisplay();
        if (damagePanel != null)
        {
            damagePanel.SetActive(showDamagePanel);
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        AutoWireMissingReferences();
        EnsureDiseaseDatabase();
        ApplyStatusIconLayout();
    }
#endif

    public void Bind(PlayerState state)
    {
        BuildDiseaseDictionary();

        if (_source != null)
        {
            _source.OnStatusUpdated     -= HandleStatusUpdated;
            _source.OnIncapacitatedChanged -= HandleIncapacitatedChanged;
            _source.OnTierChanged       -= HandleTierChanged;
        }

        _source = state;
        // Quyết định 1 LẦN duy nhất khi Bind: nếu PlayerState đã gán DiseaseTierProfile thì HUD
        // dùng dữ liệu Tier thật cho MỌI trạng thái (kể cả "khỏe mạnh" / hết bệnh), không bao giờ
        // rơi về logic đoán theo ngưỡng % cũ nữa — tránh bug hiện icon bệnh giả (VD: hiện "Bleeding"
        // dù CurrentDisease đã về None, chỉ vì DamagePercentage còn lại sau khi cứu vẫn > 50%).
        _usingTierData = _source != null && _source.HasTierProfile;
        _lastTierIndex = int.MinValue;

        if (_source != null)
        {
            _source.OnStatusUpdated      += HandleStatusUpdated;
            _source.OnIncapacitatedChanged += HandleIncapacitatedChanged;
            _source.OnTierChanged        += HandleTierChanged;

            // Cập nhật ngay trạng thái hiện tại khi Bind
            HandleStatusUpdated(_source.DamagePercentage, _source.CurrentDisease);
            HandleIncapacitatedChanged(_source.IsIncapacitated);

            StatusTier currentTier = _source.GetCurrentTierData(out int currentTierIndex);
            HandleTierChanged(_source.CurrentDisease, currentTierIndex, currentTier);
        }
    }

    /// <summary>
    /// Nhận sự kiện đổi Tier từ PlayerState (nguồn sự thật duy nhất cho debuff hiện tại).
    /// Chỉ chạy khi _usingTierData = true (đã gán DiseaseTierProfile — quyết định 1 lần ở Bind()).
    /// tierIndex &lt; 0 nghĩa là KHỎE MẠNH / KHÔNG mắc bệnh (vd: vừa được cứu, hoặc CurrentDisease
    /// = None) — phải hiện icon khỏe mạnh (hoặc ẩn hẳn), TUYỆT ĐỐI không fallback về logic % cũ,
    /// vì logic đó sẽ đoán nhầm ra bệnh khác dựa trên DamagePercentage còn sót lại.
    /// </summary>
    private void HandleTierChanged(DiseaseType disease, int tierIndex, StatusTier tier)
    {
        if (!_usingTierData) return;
        if (tierIndex == _lastTierIndex) return;
        _lastTierIndex = tierIndex;

        bool hasActiveTier = tierIndex >= 0;
        DiseaseType displayDisease = hasActiveTier ? disease : DiseaseType.None;

        UpdateCenterIcon(displayDisease);

        Sprite icon = hasActiveTier && tier.icon != null ? tier.icon : GetAssignedStatusIcon(DiseaseType.None);
        if (hasActiveTier && icon == null)
            icon = GetDiseaseIcon(disease); // fallback nếu tầng chưa gán icon riêng nhưng vẫn có tầng hợp lệ

        bool shouldShowIcon = icon != null && (hasActiveTier || showHealthyStatusIcon);

        if (diseaseIcon != null)
        {
            diseaseIcon.enabled = shouldShowIcon;
            diseaseIcon.sprite = shouldShowIcon ? icon : null;
            Color c = Color.white;
            c.a = shouldShowIcon ? 1f : 0f;
            diseaseIcon.color = c;
            _iconFadeCurrent = c.a;
            _iconFadeTarget = c.a;
        }

        if (diseasePanel != null) diseasePanel.SetActive(shouldShowIcon);

        if (diseaseNameText != null)
        {
            string tierLabel = hasActiveTier
                ? (!string.IsNullOrEmpty(tier.tierName) ? tier.tierName : GetDiseaseName(disease))
                : GetDiseaseName(DiseaseType.None);
            diseaseNameText.gameObject.SetActive(showDiseaseNameText && shouldShowIcon);
            diseaseNameText.text = showDiseaseNameText && shouldShowIcon ? tierLabel : string.Empty;
        }
    }

    private void AutoWireMissingReferences()
    {
        if (damagePanel == null)
        {
            Transform panel = FindChild("DamagePanel");
            if (panel != null)
                damagePanel = panel.gameObject;
            else if (damageBarFill != null && damageBarFill.transform.parent != null && damageBarFill.transform.parent.parent != null)
                damagePanel = damageBarFill.transform.parent.parent.gameObject;
        }

        if (damagePercentageText == null)
            damagePercentageText = FindChildComponent<TextMeshProUGUI>("DamagePercentageText");

        if (damageBarFill == null)
            damageBarFill = FindChildComponent<Image>("DamageBarFill");

        if (centerStateIcon == null)
            centerStateIcon = FindChildComponent<Image>("CenterStateIcon");

        if (diseasePanel == null)
        {
            Transform panel = FindChild("DiseasePanel");
            if (panel != null)
                diseasePanel = panel.gameObject;
        }

        if (diseaseIcon == null)
            diseaseIcon = FindChildComponent<Image>("DiseaseIcon");

        if (diseaseNameText == null)
            diseaseNameText = FindChildComponent<TextMeshProUGUI>("DiseaseNameText");

        if (incapacitationPanel == null)
        {
            Transform panel = FindChild("IncapacitationPanel");
            if (panel != null)
                incapacitationPanel = panel.gameObject;
        }

        if (incapacitatedBanner == null)
        {
            Transform banner = FindChild("IncapacitationPanel");
            if (banner != null)
                incapacitatedBanner = banner.gameObject;
        }

        if (incapacitationTimerText == null)
            incapacitationTimerText = FindChildComponent<TextMeshProUGUI>("IncapTimerText");

        if (incapacitationTimerFill == null)
            incapacitationTimerFill = FindChildComponent<Image>("IncapTimerFill");
    }

    private Transform FindChild(string childName)
    {
        Transform[] children = GetComponentsInChildren<Transform>(true);
        foreach (Transform child in children)
        {
            if (child.name == childName)
                return child;
        }

        return null;
    }

    private T FindChildComponent<T>(string childName) where T : Component
    {
        Transform child = FindChild(childName);
        return child != null ? child.GetComponent<T>() : null;
    }

    private void EnsureDiseaseDatabase()
    {
        if (diseaseDatabase == null)
            diseaseDatabase = new System.Collections.Generic.List<DiseaseUIDefinition>();

        if (healthyStatusIcon == null)
            healthyStatusIcon = LoadDiseaseIcon("None");

        UpsertDiseaseDefinition(DiseaseType.None, "Khỏe mạnh", "None");
        UpsertDiseaseDefinition(DiseaseType.Weakness, "Suy nhược", "Weakness");
        UpsertDiseaseDefinition(DiseaseType.Paralysis, "Tê liệt", "Paralysis");
        UpsertDiseaseDefinition(DiseaseType.Bleeding, "Chảy máu", "Bleeding");
        UpsertDiseaseDefinition(DiseaseType.Frenzy, "Kích động", "Frenzy");

        BuildDiseaseDictionary();
    }

    private void UpsertDiseaseDefinition(DiseaseType disease, string displayName, string iconName)
    {
        for (int i = 0; i < diseaseDatabase.Count; i++)
        {
            DiseaseUIDefinition existing = diseaseDatabase[i];
            if (existing.disease != disease)
                continue;

            if (string.IsNullOrWhiteSpace(existing.displayName))
                existing.displayName = displayName;

            if (existing.icon == null && !string.IsNullOrEmpty(iconName))
                existing.icon = LoadDiseaseIcon(iconName);

            diseaseDatabase[i] = existing;
            return;
        }

        diseaseDatabase.Add(new DiseaseUIDefinition
        {
            disease = disease,
            displayName = displayName,
            icon = !string.IsNullOrEmpty(iconName) ? LoadDiseaseIcon(iconName) : null
        });
    }

    private Sprite LoadDiseaseIcon(string iconName)
    {
        if (string.IsNullOrEmpty(iconName))
            return null;

#if UNITY_EDITOR
        return AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Prefab/CombatProfile/{iconName}.jpeg");
#else
        return null;
#endif
    }

    private void BuildDiseaseDictionary()
    {
        _diseaseDict = new System.Collections.Generic.Dictionary<DiseaseType, DiseaseUIDefinition>();
        if (diseaseDatabase == null)
            return;

        foreach (var def in diseaseDatabase)
        {
            _diseaseDict[def.disease] = def;
        }
    }

    private void ResetDiseaseDisplay()
    {
        _iconFadeCurrent = 0f;
        _iconFadeTarget = 0f;
        _lastDisease = DiseaseType.None;
        _hasRenderedDiseaseStatus = false;

        if (diseaseIcon != null)
        {
            diseaseIcon.enabled = false;
            diseaseIcon.sprite = null;
            Color c = Color.white;
            c.a = 0f;
            diseaseIcon.color = c;
        }

        if (diseasePanel != null)
            diseasePanel.SetActive(false);

        if (diseaseNameText != null)
        {
            diseaseNameText.gameObject.SetActive(false);
            diseaseNameText.text = string.Empty;
        }
    }

    private void ApplyStatusIconLayout()
    {
        if (!autoApplyStatusIconLayout)
            return;

        if (diseasePanel != null && diseasePanel.TryGetComponent(out RectTransform panelRect))
        {
            // Góc trái-dưới màn hình (thay vì trái-trên như trước) — statusIconOffset là khoảng
            // cách (x, y) tính từ góc trái-dưới, dương = đi vào trong màn hình.
            panelRect.anchorMin = new Vector2(0f, 0f);
            panelRect.anchorMax = new Vector2(0f, 0f);
            panelRect.pivot = new Vector2(0f, 0f);
            panelRect.anchoredPosition = statusIconOffset;
            panelRect.sizeDelta = new Vector2(statusIconSize, statusIconSize);
        }

        if (diseaseIcon != null && diseaseIcon.TryGetComponent(out RectTransform iconRect))
        {
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.sizeDelta = new Vector2(statusIconSize, statusIconSize);
            diseaseIcon.preserveAspect = true;
        }

        // Position DamagePanel ring and ensure deactivated
        if (damagePanel != null)
        {
            damagePanel.SetActive(showDamagePanel);
            if (damagePanel.TryGetComponent(out RectTransform dmgRect))
            {
                dmgRect.anchorMin = new Vector2(0.5f, 0.5f);
                dmgRect.anchorMax = new Vector2(0.5f, 0.5f);
                dmgRect.pivot = new Vector2(0.5f, 0.5f);
                dmgRect.anchoredPosition = new Vector2(0f, -220f);
            }
        }

        Canvas canvas = GetComponent<Canvas>();
        if (canvas != null)
            canvas.sortingOrder = Mathf.Max(canvas.sortingOrder, 50);
    }

    private void Update()
    {
        // Smooth animation vòng tròn + pulse khi nguy hiểm
        if (damageBarFill != null && !Mathf.Approximately(_currentFill, _targetFill))
        {
            _currentFill = Mathf.Lerp(_currentFill, _targetFill, Time.deltaTime * fillSmoothSpeed);
            if (Mathf.Abs(_currentFill - _targetFill) < 0.001f)
                _currentFill = _targetFill;

            damageBarFill.fillAmount = _currentFill;
            damageBarFill.color = GetRingColor(_currentFill);
        }

        // Pulse nhẹ khi nguy hiểm (>= 75%)
        if (damageBarFill != null && _currentFill >= 0.75f)
        {
            float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.08f;
            damageBarFill.transform.localScale = Vector3.one * pulse;
        }
        else if (damageBarFill != null)
        {
            damageBarFill.transform.localScale = Vector3.one;
        }

        // Fade smooth cho disease icon
        if (diseaseIcon != null && !Mathf.Approximately(_iconFadeCurrent, _iconFadeTarget))
        {
            _iconFadeCurrent = Mathf.Lerp(_iconFadeCurrent, _iconFadeTarget, Time.deltaTime * 6f);
            Color c = diseaseIcon.color;
            c.a = _iconFadeCurrent;
            diseaseIcon.color = c;
        }

        // Cập nhật đồng hồ gục ngã mỗi frame
        if (_source != null && _source.Object != null && _source.Object.IsValid && _source.IsIncapacitated)
        {
            float remaining = Mathf.Max(0, _source.IncapacitationTimer);

            if (incapacitationTimerText != null)
                incapacitationTimerText.text = $"{remaining:F1}s";

            if (incapacitationTimerFill != null)
                incapacitationTimerFill.fillAmount = remaining / maxIncapacitationTime;
        }
    }

    private void HandleStatusUpdated(float damagePercent, DiseaseType disease)
    {
        // --- Damage Ring (luôn cập nhật, không phụ thuộc nguồn Tier hay % cũ) ---
        if (damagePercentageText != null)
            damagePercentageText.text = $"{damagePercent:F0}%";

        if (damageBarFill != null)
            _targetFill = Mathf.Clamp01(damagePercent / incapacitationThreshold);

        // Nếu đang có dữ liệu Tier hợp lệ (DiseaseTierProfile đã gán) thì HandleTierChanged() lo
        // toàn bộ phần icon/tên bệnh — không để logic ước lượng % cũ ở dưới đè lên.
        if (_usingTierData) return;

        DiseaseType displayedDisease = ResolveDisplayedDisease(damagePercent, disease);

        // --- Center State Icon ---
        UpdateCenterIcon(displayedDisease);

        // --- Disease icon bên ngoài ---
        bool hasDisease = displayedDisease != DiseaseType.None;
        Sprite icon = GetDiseaseIcon(displayedDisease);
        bool shouldShowIcon = icon != null && (hasDisease || showHealthyStatusIcon || displayedDisease == DiseaseType.None);

        bool iconChanged = !_hasRenderedDiseaseStatus || displayedDisease != _lastDisease || (diseaseIcon != null && diseaseIcon.sprite != icon);
        _hasRenderedDiseaseStatus = true;
        _lastDisease = displayedDisease;

        if (diseaseIcon != null)
        {
            diseaseIcon.enabled = shouldShowIcon;

            if (shouldShowIcon)
            {
                if (iconChanged)
                {
                    diseaseIcon.sprite = icon;
                    Color c = Color.white;
                    c.a = 0f;
                    diseaseIcon.color = c;
                    _iconFadeCurrent = 0f;
                }
            }
            else
            {
                diseaseIcon.sprite = null;
                Color c = Color.white;
                c.a = 0f;
                diseaseIcon.color = c;
                _iconFadeCurrent = 0f;
            }
        }

        _iconFadeTarget = shouldShowIcon ? 1f : 0f;

        if (diseasePanel != null) diseasePanel.SetActive(shouldShowIcon);
        if (diseaseNameText != null)
        {
            diseaseNameText.gameObject.SetActive(showDiseaseNameText && hasDisease);
            diseaseNameText.text = showDiseaseNameText && hasDisease ? GetDiseaseName(displayedDisease) : string.Empty;
        }
    }

    private DiseaseType ResolveDisplayedDisease(float damagePercent, DiseaseType disease)
    {
        if (!useDamageStatusStages)
            return disease;

        DiseaseType damageStage = GetDamageStage(damagePercent);

        if (disease == DiseaseType.Frenzy)
            return DiseaseType.Frenzy;

        return GetStatusSeverity(damageStage) > GetStatusSeverity(disease) ? damageStage : disease;
    }

    private DiseaseType GetDamageStage(float damagePercent)
    {
        if (damagePercent >= paralysisStagePercent)
            return DiseaseType.Paralysis;

        if (damagePercent >= bleedingStagePercent)
            return DiseaseType.Bleeding;

        if (damagePercent >= weaknessStagePercent)
            return DiseaseType.Weakness;

        return DiseaseType.None;
    }

    private int GetStatusSeverity(DiseaseType disease)
    {
        switch (disease)
        {
            case DiseaseType.Weakness:
                return 1;
            case DiseaseType.Bleeding:
                return 2;
            case DiseaseType.Paralysis:
                return 3;
            case DiseaseType.Frenzy:
                return 4;
            default:
                return 0;
        }
    }

    private void UpdateCenterIcon(DiseaseType disease)
    {
        if (centerStateIcon == null) return;

        bool isIncap = _source != null && _source.IsIncapacitated;

        if (isIncap && iconStateIncapacitated != null)
        {
            centerStateIcon.sprite = iconStateIncapacitated;
            centerStateIcon.color  = ColorDanger;
        }
        else if (disease != DiseaseType.None && iconStateDiseased != null)
        {
            centerStateIcon.sprite = iconStateDiseased;
            centerStateIcon.color  = ColorWarning;
        }
        else if (iconStateHealthy != null)
        {
            centerStateIcon.sprite = iconStateHealthy;
            centerStateIcon.color  = ColorSafe;
        }
    }

    // --- Màu theo tỷ lệ fill (0 → 1) ---
    // 0.0 - 0.5  : Xanh lá → Vàng
    // 0.5 - 1.0  : Vàng → Đỏ
    private Color GetRingColor(float fill)
    {
        if (fill <= 0.5f)
            return Color.Lerp(ColorSafe, ColorWarning, fill / 0.5f);
        else
            return Color.Lerp(ColorWarning, ColorDanger, (fill - 0.5f) / 0.5f);
    }

    private void HandleIncapacitatedChanged(bool isIncapacitated)
    {
        if (incapacitationPanel != null)
            incapacitationPanel.SetActive(isIncapacitated);

        if (incapacitatedBanner != null)
            incapacitatedBanner.SetActive(isIncapacitated);

        // Cập nhật lại icon trung tâm khi trạng thái thay đổi
        if (_source != null)
            UpdateCenterIcon(_source.CurrentDisease);
    }

    private Sprite GetDiseaseIcon(DiseaseType disease)
    {
        Sprite assignedIcon = GetAssignedStatusIcon(disease);
        if (assignedIcon != null)
            return assignedIcon;

        if (_diseaseDict != null && _diseaseDict.TryGetValue(disease, out var def))
            return def.icon;
            
        return null; // Hoặc trả về icon mặc định
    }

    private Sprite GetAssignedStatusIcon(DiseaseType disease)
    {
        switch (disease)
        {
            case DiseaseType.None:
                return healthyStatusIcon;
            case DiseaseType.Weakness:
                return weaknessStatusIcon;
            case DiseaseType.Paralysis:
                return paralysisStatusIcon;
            case DiseaseType.Bleeding:
                return bleedingStatusIcon;
            case DiseaseType.Frenzy:
                return frenzyStatusIcon;
            default:
                return null;
        }
    }

    private string GetDiseaseName(DiseaseType disease)
    {
        if (_diseaseDict != null && _diseaseDict.TryGetValue(disease, out var def))
            return def.displayName;
            
        return disease.ToString(); // Trả về tên enum nếu chưa được setup trong database
    }
}
