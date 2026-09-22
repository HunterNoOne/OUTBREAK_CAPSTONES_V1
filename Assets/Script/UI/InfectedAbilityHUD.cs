using OUTBREAK.Game;
using Outbreak.Game;
using UnityEngine;
using UnityEngine.UI;

public sealed class InfectedAbilityHUD : MonoBehaviour
{
    private static readonly Color PanelColor = new(0.045f, 0.055f, 0.06f, 0.92f);
    private static readonly Color ReadyColor = new(0.16f, 0.2f, 0.22f, 0.98f);
    private static readonly Color DisabledColor = new(0.08f, 0.09f, 0.1f, 0.96f);
    private static readonly Color FeverColor = new(0.86f, 0.22f, 0.12f, 1f);
    private static readonly Color IncubationColor = new(0.31f, 0.67f, 0.2f, 1f);
    private static readonly Color ParalysisColor = new(0.35f, 0.48f, 0.9f, 1f);
    private static readonly Color OutbreakColor = new(0.95f, 0.58f, 0.12f, 1f);

    private InfectedAbilityController _source;
    private CanvasGroup _canvasGroup;
    private Text _scentText;
    private AbilitySlot _feverSlot;
    private AbilitySlot _incubationSlot;
    private AbilitySlot _paralysisSlot;
    private AbilitySlot _outbreakSlot;
    private RectTransform _noiseIndicator;
    private Image _noiseIndicatorBackground;
    private Vector3 _noiseWorldPosition;
    private float _noiseVisibleUntil;
    private RectTransform _targetIndicator;

    private void OnEnable()
    {
        NoiseManager.OnNoiseReceived += HandleNoiseReceived;
    }

    private void OnDisable()
    {
        NoiseManager.OnNoiseReceived -= HandleNoiseReceived;
    }

    private void Update()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            if (_noiseIndicator != null) _noiseIndicator.gameObject.SetActive(false);
            if (_targetIndicator != null) _targetIndicator.gameObject.SetActive(false);
            return;
        }

        bool noiseVisible = Time.time < _noiseVisibleUntil;
        UpdateDirectionIndicator(_noiseIndicator, noiseVisible, _noiseWorldPosition, 190f, mainCamera);

        Vector3 targetPosition = default;
        bool targetVisible = _source != null && _source.TryGetTrackedTargetPosition(out targetPosition);
        UpdateDirectionIndicator(_targetIndicator, targetVisible, targetPosition, 245f, mainCamera);
    }

    private static void UpdateDirectionIndicator(
        RectTransform indicator,
        bool visible,
        Vector3 worldPosition,
        float radius,
        Camera mainCamera)
    {
        if (indicator == null) return;
        indicator.gameObject.SetActive(visible);
        if (!visible) return;

        Vector3 cameraForward = mainCamera.transform.forward;
        cameraForward.y = 0f;
        cameraForward.Normalize();

        Vector3 direction = worldPosition - mainCamera.transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) return;
        direction.Normalize();

        float angle = Vector3.SignedAngle(cameraForward, direction, Vector3.up);
        float radians = (90f - angle) * Mathf.Deg2Rad;
        indicator.anchoredPosition = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius;
        indicator.localEulerAngles = new Vector3(0f, 0f, -angle);
    }

    public static InfectedAbilityHUD Create(InfectedAbilityController source)
    {
        GameObject root = new GameObject("[Infected Ability HUD]", typeof(RectTransform));
        root.layer = 5;
        InfectedAbilityHUD hud = root.AddComponent<InfectedAbilityHUD>();
        hud.Build(source);
        return hud;
    }

    public void SetVisible(bool visible)
    {
        if (_canvasGroup == null) return;
        _canvasGroup.alpha = visible ? 1f : 0f;
        _canvasGroup.interactable = false;
        _canvasGroup.blocksRaycasts = false;
    }

    public void Refresh(InfectedAbilityController source)
    {
        if (source == null) return;

        string scentState;
        if (source.TrackRemaining > 0f)
            scentState = $"MỤC TIÊU: {source.GetTrackedTargetLabel()}  •  DẤU VẾT {source.TrackRemaining:0.0}s";
        else if (source.ScentRevealRemaining > 0f)
            scentState = $"QUÉT MÙI  •  KHÔNG PHÁT HIỆN  •  {source.ScentRevealRemaining:0.0}s";
        else
            scentState = $"KHỨU GIÁC  •  QUÉT SAU {source.ScentCooldownRemaining:0.0}s";
        _scentText.text = scentState;

        bool feverArmed = source.SelectedAbility == InfectedAbilitySelection.FeverShot;
        _feverSlot.Refresh(
            source.FeverCooldownRemaining,
            source.FeverCooldown,
            feverArmed,
            feverArmed ? "ĐÃ CHỌN" : null);

        _incubationSlot.Refresh(
            source.IncubationRemaining,
            source.IncubationInterval,
            false,
            source.IncubationRemaining > 0f ? $"VÙNG SAU {source.IncubationRemaining:0.0}s" : "ĐANG TẠO VÙNG");

        bool paralysisArmed = source.SelectedAbility == InfectedAbilitySelection.ParalysisStrike;
        _paralysisSlot.Refresh(
            source.ParalysisCooldownRemaining,
            source.ParalysisCooldown,
            paralysisArmed,
            paralysisArmed ? "ĐÒN KẾ TIẾP" : null);

        bool outbreakActive = source.OutbreakActiveRemaining > 0f;
        _outbreakSlot.Refresh(
            source.OutbreakCooldownRemaining,
            source.OutbreakCooldown,
            outbreakActive,
            outbreakActive ? $"BÙNG PHÁT {source.OutbreakActiveRemaining:0.0}s" : null);
    }

    private void Build(InfectedAbilityController source)
    {
        _source = source;

        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 82;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();
        _canvasGroup = gameObject.AddComponent<CanvasGroup>();

        GameObject panel = CreateUIObject("AbilityPanel", transform);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(1f, 0f);
        panelRect.anchorMax = new Vector2(1f, 0f);
        panelRect.pivot = new Vector2(1f, 0f);
        panelRect.anchoredPosition = new Vector2(-24f, 170f);
        panelRect.sizeDelta = new Vector2(482f, 148f);
        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = PanelColor;

        _scentText = CreateText("ScentStatus", panel.transform, 16, FontStyle.Bold, TextAnchor.MiddleLeft);
        RectTransform scentRect = _scentText.rectTransform;
        scentRect.anchorMin = new Vector2(0f, 1f);
        scentRect.anchorMax = new Vector2(1f, 1f);
        scentRect.pivot = new Vector2(0f, 1f);
        scentRect.anchoredPosition = new Vector2(14f, -8f);
        scentRect.sizeDelta = new Vector2(-28f, 28f);
        _scentText.color = new Color(0.54f, 0.96f, 0.78f, 1f);

        _feverSlot = CreateSlot(panel.transform, 12f, "1", "CƠN SỐT", FeverColor, source.FeverIcon);
        _incubationSlot = CreateSlot(panel.transform, 127f, "2", "Ủ BỆNH", IncubationColor, source.IncubationIcon);
        _paralysisSlot = CreateSlot(panel.transform, 242f, "3", "TÊ LIỆT", ParalysisColor, source.ParalysisIcon);
        _outbreakSlot = CreateSlot(panel.transform, 357f, "4", "BÙNG PHÁT", OutbreakColor, source.OutbreakIcon);

        BuildNoiseIndicator();
        BuildTargetIndicator();
        SetVisible(false);
    }

    private void BuildNoiseIndicator()
    {
        GameObject indicator = CreateUIObject("NoiseDirection", transform);
        _noiseIndicator = indicator.GetComponent<RectTransform>();
        ConfigureCenteredIndicator(_noiseIndicator, 46f);

        _noiseIndicatorBackground = indicator.AddComponent<Image>();
        _noiseIndicatorBackground.color = Color.yellow;
        _noiseIndicatorBackground.raycastTarget = false;

        AddArrow(indicator.transform, 28, new Color(0.05f, 0.06f, 0.07f, 1f));
        indicator.SetActive(false);
    }

    private void BuildTargetIndicator()
    {
        GameObject indicator = CreateUIObject("TrackedTargetDirection", transform);
        _targetIndicator = indicator.GetComponent<RectTransform>();
        ConfigureCenteredIndicator(_targetIndicator, 54f);

        Image background = indicator.AddComponent<Image>();
        background.color = new Color(0.25f, 0.9f, 0.72f, 0.96f);
        background.raycastTarget = false;

        AddArrow(indicator.transform, 34, new Color(0.025f, 0.08f, 0.065f, 1f));
        indicator.SetActive(false);
    }

    private void HandleNoiseReceived(NoiseEvent noiseEvent)
    {
        if (_source == null || _noiseIndicatorBackground == null) return;

        _noiseWorldPosition = noiseEvent.Position;
        _noiseVisibleUntil = Time.time + 3f;
        _noiseIndicatorBackground.color = noiseEvent.Type switch
        {
            NoiseType.GeneratorRepairing => new Color(0.96f, 0.82f, 0.2f, 0.95f),
            NoiseType.DoorInteract => new Color(1f, 0.5f, 0.08f, 0.95f),
            _ => new Color(0.92f, 0.18f, 0.14f, 0.95f)
        };
    }

    private AbilitySlot CreateSlot(Transform parent, float x, string key, string title, Color accent, Sprite icon)
    {
        GameObject slotObject = CreateUIObject($"Slot_{title}", parent);
        RectTransform rect = slotObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(x, 10f);
        rect.sizeDelta = new Vector2(108f, 96f);

        Image background = slotObject.AddComponent<Image>();
        background.color = ReadyColor;

        GameObject accentObject = CreateUIObject("Accent", slotObject.transform);
        RectTransform accentRect = accentObject.GetComponent<RectTransform>();
        accentRect.anchorMin = new Vector2(0f, 1f);
        accentRect.anchorMax = Vector2.one;
        accentRect.pivot = new Vector2(0.5f, 1f);
        accentRect.anchoredPosition = Vector2.zero;
        accentRect.sizeDelta = new Vector2(0f, 5f);
        Image accentImage = accentObject.AddComponent<Image>();
        accentImage.color = accent;

        Text keyText = CreateText("Key", slotObject.transform, 22, FontStyle.Bold, TextAnchor.UpperLeft);
        SetRect(keyText.rectTransform, new Vector2(8f, -8f), new Vector2(30f, 28f), new Vector2(0f, 1f));
        keyText.text = key;
        keyText.color = accent;

        Text titleText = CreateText("Title", slotObject.transform, 14, FontStyle.Bold, TextAnchor.UpperRight);
        SetRect(titleText.rectTransform, new Vector2(-7f, -10f), new Vector2(76f, 24f), new Vector2(1f, 1f));
        titleText.text = title;
        titleText.color = Color.white;

        if (icon != null)
        {
            GameObject iconObject = CreateUIObject("Icon", slotObject.transform);
            RectTransform iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(0f, 2f);
            iconRect.sizeDelta = new Vector2(38f, 38f);
            Image iconImage = iconObject.AddComponent<Image>();
            iconImage.sprite = icon;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
        }

        Text stateText = CreateText("State", slotObject.transform, 13, FontStyle.Normal, TextAnchor.LowerCenter);
        RectTransform stateRect = stateText.rectTransform;
        stateRect.anchorMin = new Vector2(0f, 0f);
        stateRect.anchorMax = new Vector2(1f, 0f);
        stateRect.pivot = new Vector2(0.5f, 0f);
        stateRect.anchoredPosition = new Vector2(0f, 9f);
        stateRect.sizeDelta = new Vector2(-10f, 45f);
        stateText.color = new Color(0.87f, 0.9f, 0.92f, 1f);

        GameObject cooldownObject = CreateUIObject("Cooldown", slotObject.transform);
        RectTransform cooldownRect = cooldownObject.GetComponent<RectTransform>();
        Stretch(cooldownRect);
        Image cooldownImage = cooldownObject.AddComponent<Image>();
        cooldownImage.color = new Color(0f, 0f, 0f, 0.58f);
        cooldownImage.type = Image.Type.Filled;
        cooldownImage.fillMethod = Image.FillMethod.Vertical;
        cooldownImage.fillOrigin = (int)Image.OriginVertical.Top;
        cooldownImage.raycastTarget = false;
        cooldownObject.transform.SetAsFirstSibling();

        return new AbilitySlot(background, cooldownImage, stateText, accent);
    }

    private static void ConfigureCenteredIndicator(RectTransform rect, float size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(size, size);
    }

    private static void AddArrow(Transform parent, int fontSize, Color color)
    {
        Text arrow = CreateText("Arrow", parent, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter);
        Stretch(arrow.rectTransform);
        arrow.text = "^";
        arrow.color = color;
    }

    private static GameObject CreateUIObject(string objectName, Transform parent)
    {
        GameObject result = new GameObject(objectName, typeof(RectTransform));
        result.layer = 5;
        result.transform.SetParent(parent, false);
        return result;
    }

    private static Text CreateText(string objectName, Transform parent, int fontSize, FontStyle style, TextAnchor alignment)
    {
        GameObject textObject = CreateUIObject(objectName, parent);
        Text text = textObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        return text;
    }

    private static void SetRect(RectTransform rect, Vector2 position, Vector2 size, Vector2 pivot)
    {
        rect.anchorMin = pivot;
        rect.anchorMax = pivot;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private sealed class AbilitySlot
    {
        private readonly Image _background;
        private readonly Image _cooldown;
        private readonly Text _state;
        private readonly Color _accent;

        public AbilitySlot(Image background, Image cooldown, Text state, Color accent)
        {
            _background = background;
            _cooldown = cooldown;
            _state = state;
            _accent = accent;
        }

        public void Refresh(float remaining, float duration, bool highlighted, string overrideText)
        {
            bool coolingDown = remaining > 0.05f;
            _cooldown.fillAmount = coolingDown && duration > 0f ? Mathf.Clamp01(remaining / duration) : 0f;
            _background.color = highlighted ? Color.Lerp(ReadyColor, _accent, 0.42f) : coolingDown ? DisabledColor : ReadyColor;

            if (!string.IsNullOrEmpty(overrideText))
                _state.text = overrideText;
            else if (coolingDown)
                _state.text = $"{remaining:0.0}s";
            else
                _state.text = "SẴN SÀNG";

            _state.color = highlighted ? Color.white : new Color(0.87f, 0.9f, 0.92f, 1f);
        }
    }
}
