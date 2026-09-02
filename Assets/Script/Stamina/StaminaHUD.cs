using TMPro;
using UnityEngine;
using UnityEngine.UI;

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

    [Header("Chuyển động UI")]
    [SerializeField, Min(0.1f)] private float fillAnimationSpeed = 2.5f;
    [SerializeField, Min(0.1f)] private float exhaustedPulseSpeed = 8f;

    private float displayedFill = 1f;
    private RectTransform fillRect;

    public PlayerStamina Source => source;

    private void Awake()
    {
        if (fillImage != null)
            fillRect = fillImage.rectTransform;

        if (titleText != null)
            titleText.text = "THỂ LỰC";

        if (controlHintText != null)
            controlHintText.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        TryBindLocalPlayer();
        Subscribe();
        displayedFill = source != null ? source.NormalizedStamina : 1f;
        Refresh(true);
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void Update()
    {
        if (source == null)
            TryBindLocalPlayer();

        if (source == null)
        {
            SetVisible(false);
            return;
        }

        SetVisible(true);
        Refresh(false);
    }

    /// <summary>
    /// Scene gameplay và Network Player có thể hoàn tất khởi tạo ở các frame
    /// khác nhau. HUD tự thử bind lại cho đến khi tìm thấy đúng local Player.
    /// </summary>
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
            return;
        }
    }

    /// <summary>
    /// Gắn HUD với PlayerStamina cần hiển thị.
    /// Có thể gọi sau khi player được spawn.
    /// </summary>
    public void Bind(PlayerStamina stamina)
    {
        if (source == stamina)
            return;

        Unsubscribe();
        source = stamina;
        Subscribe();

        displayedFill = source != null ? source.NormalizedStamina : 1f;
        Refresh(true);
    }

    private void Subscribe()
    {
        if (source != null)
            source.Changed += HandleStaminaChanged;
    }

    private void Unsubscribe()
    {
        if (source != null)
            source.Changed -= HandleStaminaChanged;
    }

    private void HandleStaminaChanged(PlayerStamina stamina)
    {
        if (stamina == source)
            Refresh(false);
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
        if (source.IsExhausted)
            return exhaustedColor;

        if (source.IsRunning)
            return runningColor;

        if (source.IsMoving && source.IsSilent)
            return silentColor;

        return source.CurrentStamina < source.MaxStamina ? recoveryColor : normalColor;
    }

    private string GetStateLabel()
    {
        if (source.IsExhausted)
            return "KIỆT SỨC";

        if (source.IsRunning)
            return "ĐANG CHẠY";

        if (source.IsMoving && source.IsSilent)
            return "ĐI CHẬM  |  IM LẶNG";

        if (source.CurrentStamina < source.MaxStamina)
            return "ĐANG HỒI PHỤC";

        return source.IsMoving ? "DI CHUYỂN" : "ĐỨNG YÊN";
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
