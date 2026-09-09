using UnityEngine;
using UnityEngine.UI;
using TMPro;
using OUTBREAK.Game;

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

    [Header("Disease Status")]
    public GameObject diseasePanel;
    public Image diseaseIcon;
    public TextMeshProUGUI diseaseNameText;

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

    public void Bind(PlayerState state)
    {
        // Khởi tạo từ điển bệnh tật một lần duy nhất
        if (_diseaseDict == null)
        {
            _diseaseDict = new System.Collections.Generic.Dictionary<DiseaseType, DiseaseUIDefinition>();
            if (diseaseDatabase != null)
            {
                foreach (var def in diseaseDatabase)
                {
                    _diseaseDict[def.disease] = def;
                }
            }
        }

        if (_source != null)
        {
            _source.OnStatusUpdated     -= HandleStatusUpdated;
            _source.OnIncapacitatedChanged -= HandleIncapacitatedChanged;
        }

        _source = state;

        if (_source != null)
        {
            _source.OnStatusUpdated      += HandleStatusUpdated;
            _source.OnIncapacitatedChanged += HandleIncapacitatedChanged;

            // Cập nhật ngay trạng thái hiện tại khi Bind
            HandleStatusUpdated(_source.DamagePercentage, _source.CurrentDisease);
            HandleIncapacitatedChanged(_source.IsIncapacitated);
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

        // Cập nhật đồng hồ gục ngã mỗi frame
        if (_source != null && _source.IsIncapacitated)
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
        // --- Damage Ring ---
        if (damagePercentageText != null)
            damagePercentageText.text = $"{damagePercent:F0}%";

        if (damageBarFill != null)
            _targetFill = Mathf.Clamp01(damagePercent / incapacitationThreshold);

        // --- Center State Icon ---
        UpdateCenterIcon(disease);

        // --- Disease panel bên ngoài ---
        bool hasDisease = disease != DiseaseType.None;

        // Fade in/out disease icon mượt mà
        if (disease != _lastDisease)
        {
            _lastDisease = disease;
            if (hasDisease)
            {
                // Ghi sprite trước khi fade in
                if (diseaseIcon != null)
                {
                    diseaseIcon.sprite = GetDiseaseIcon(disease);
                    Color c = diseaseIcon.color; c.a = 0f;
                    diseaseIcon.color = c;
                }
            }
            _iconFadeTarget = hasDisease ? 1f : 0f;
        }

        if (diseasePanel != null) diseasePanel.SetActive(hasDisease);
        if (diseaseNameText != null) diseaseNameText.text = GetDiseaseName(disease);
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
        if (_diseaseDict != null && _diseaseDict.TryGetValue(disease, out var def))
            return def.icon;
            
        return null; // Hoặc trả về icon mặc định
    }

    private string GetDiseaseName(DiseaseType disease)
    {
        if (_diseaseDict != null && _diseaseDict.TryGetValue(disease, out var def))
            return def.displayName;
            
        return disease.ToString(); // Trả về tên enum nếu chưa được setup trong database
    }
}
