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
public partial class PlayerStatusHUD : MonoBehaviour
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
    private bool _lastIncapacitatedVisible;
    private float _activeIncapacitationDuration;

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
        SetIncapacitationVisible(false);
    }

    private void OnDestroy()
    {
        if (_source != null)
        {
            _source.OnStatusUpdated -= HandleStatusUpdated;
            _source.OnIncapacitatedChanged -= HandleIncapacitatedChanged;
            _source.OnTierChanged -= HandleTierChanged;
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (UnityEditor.BuildPipeline.isBuildingPlayer || Application.isPlaying) return;
        if (UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this)) return;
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

        UpdateIncapacitationUI();
    }

    private void UpdateIncapacitationUI()
    {
        bool valid = _source != null && _source.Object != null && _source.Object.IsValid;
        bool showIncap = valid && !_source.IsInfected && _source.IsIncapacitated;

        if (showIncap != _lastIncapacitatedVisible)
        {
            SetIncapacitationVisible(showIncap);
            if (!showIncap)
                _activeIncapacitationDuration = 0f;
        }

        if (!showIncap)
            return;

        float remaining = Mathf.Max(0f, _source.IncapacitationTimer);
        if (remaining > _activeIncapacitationDuration)
            _activeIncapacitationDuration = remaining;

        if (incapacitationTimerText != null)
            incapacitationTimerText.text = $"{remaining:F1}s";

        if (incapacitationTimerFill != null)
        {
            float denom = Mathf.Max(0.01f, _activeIncapacitationDuration > 0f ? _activeIncapacitationDuration : maxIncapacitationTime);
            incapacitationTimerFill.fillAmount = Mathf.Clamp01(remaining / denom);
        }
    }

    private void SetIncapacitationVisible(bool visible)
    {
        _lastIncapacitatedVisible = visible;

        if (incapacitationPanel != null)
            incapacitationPanel.SetActive(visible);

        if (incapacitatedBanner != null)
            incapacitatedBanner.SetActive(visible);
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

    private void HandleIncapacitatedChanged(bool isIncapacitated)
    {
        bool showIncap = isIncapacitated && _source != null && !_source.IsInfected;
        SetIncapacitationVisible(showIncap);
        if (!showIncap)
            _activeIncapacitationDuration = 0f;

        if (_source != null)
            UpdateCenterIcon(_source.CurrentDisease);
    }
}