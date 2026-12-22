using UnityEngine;
using UnityEngine.UI;

public sealed class InfectedAbilitySlotUI : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private Image background;
    [SerializeField] private Outline border;
    [SerializeField] private Image flash;
    [SerializeField] private RectTransform cooldownShade;
    [SerializeField] private Text cooldownText;
    [SerializeField] private RectTransform activeBar;
    [SerializeField] private Color accent = Color.white;
    private bool _initialized;
    private bool _highlighted;
    private float _previousRemaining;
    private float _flashUntil;
    private float _remaining;
    private float _shownRemaining;
    private float _duration;
    private float _activeFraction;
    private bool _innate;
    private static readonly Color Ready = new Color(0.1f, 0.13f, 0.15f, 0.97f);

    public void SetIcon(Sprite sprite)
    {
        ApplyIcon(sprite, true);
    }

    public void UseAsInnate(Sprite sprite)
    {
        _innate = true;
        ApplyIcon(sprite, true);
        HideChild("Key");
        SetOutsideCaption("Hunt");
        if (cooldownText != null)
            cooldownText.color = Color.white;
        if (cooldownShade != null)
            cooldownShade.gameObject.SetActive(false);
    }

    private void SetOutsideCaption(string value)
    {
        Transform title = FindNamed(transform, "Title");
        Text text = title != null ? title.GetComponent<Text>() : null;
        if (text == null)
            return;
        text.gameObject.SetActive(true);
        text.text = value;
        text.alignment = TextAnchor.UpperCenter;
        text.fontSize = 26;
        text.color = new Color(0.96f, 0.9f, 0.84f, 1f);
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -4f);
        rect.sizeDelta = new Vector2(20f, 34f);
    }

    private void ApplyIcon(Sprite sprite, bool replace)
    {
        if (icon == null)
            return;
        if (replace || icon.sprite == null)
            icon.sprite = sprite;
        icon.enabled = icon.sprite != null;
    }

    private void HideChild(string childName)
    {
        Transform child = transform.Find(childName);
        if (child == null)
            child = FindNamed(transform, childName);
        if (child != null)
            child.gameObject.SetActive(false);
    }

    private static Transform FindNamed(Transform root, string childName)
    {
        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child.name == childName)
                return child;
            Transform nested = FindNamed(child, childName);
            if (nested != null)
                return nested;
        }
        return null;
    }

    private string _readout;
    private int _lastDisplayedTenths = -1;
    private string _lastCooldownText;
    private bool _upgradeHint;
    private GameObject _upgradeRoot;
    private Button _upgradeButton;
    private UnityEngine.Events.UnityAction _upgradeAction;
    private static readonly Color UpgradeGlow = new Color(1f, 0.42f, 0.08f, 1f);

    public void SetCaption(string value) => SetOutsideCaption(value);

    public void SetUpgradeHint(bool visible, UnityEngine.Events.UnityAction onClick = null)
    {
        _upgradeHint = visible;
        if (visible)
            EnsureUpgradeHint();
        if (_upgradeRoot != null)
            _upgradeRoot.SetActive(visible);
        if (_upgradeButton == null)
            return;
        if (_upgradeAction == onClick)
            return;
        if (_upgradeAction != null)
            _upgradeButton.onClick.RemoveListener(_upgradeAction);
        _upgradeAction = onClick;
        if (_upgradeAction != null)
            _upgradeButton.onClick.AddListener(_upgradeAction);
    }

    private void EnsureUpgradeHint()
    {
        if (_upgradeRoot != null)
            return;
        _upgradeRoot = new GameObject("UpgradeHint", typeof(RectTransform));
        _upgradeRoot.transform.SetParent(transform, false);
        RectTransform root = _upgradeRoot.GetComponent<RectTransform>();
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
        root.pivot = new Vector2(0.5f, 0f);
        root.anchoredPosition = new Vector2(0f, 10f);
        root.sizeDelta = new Vector2(220f, 58f);
        root.localScale = new Vector3(2f, 2f, 1f);

        Font font = cooldownText != null ? cooldownText.font : null;
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Image hit = new GameObject("Hit", typeof(RectTransform)).AddComponent<Image>();
        hit.transform.SetParent(root, false);
        hit.color = new Color(1f, 0.42f, 0.08f, 0.01f);
        hit.raycastTarget = true;
        RectTransform hitRect = hit.rectTransform;
        hitRect.anchorMin = hitRect.anchorMax = new Vector2(0.5f, 0f);
        hitRect.pivot = new Vector2(0.5f, 0f);
        hitRect.anchoredPosition = new Vector2(0f, -4f);
        hitRect.sizeDelta = new Vector2(48f, 40f);
        _upgradeButton = hit.gameObject.AddComponent<Button>();
        _upgradeButton.navigation = new Navigation { mode = Navigation.Mode.None };

        Text plus = CreateHintText(root, "Plus", "+", 32, FontStyle.Bold, new Vector2(0f, 0f), new Vector2(48f, 32f));
        plus.font = font;
        _upgradeButton.targetGraphic = plus;
        Outline plusOutline = plus.gameObject.AddComponent<Outline>();
        plusOutline.effectColor = new Color(0.35f, 0.08f, 0f, 0.9f);
        plusOutline.effectDistance = new Vector2(1.5f, -1.5f);

        Text note = CreateHintText(root, "Note", "Alt: show cursor, click + / Ctrl+1", 13, FontStyle.Bold, new Vector2(0f, 36f), new Vector2(220f, 22f));
        note.font = font;
    }

    private static Text CreateHintText(RectTransform parent, string name, string value, int size, FontStyle style, Vector2 position, Vector2 box)
    {
        GameObject item = new GameObject(name, typeof(RectTransform));
        item.transform.SetParent(parent, false);
        RectTransform rect = item.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = position;
        rect.sizeDelta = box;
        Text text = item.AddComponent<Text>();
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = UpgradeGlow;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    public void Refresh(float remaining, float duration, bool highlighted, float activeFraction = 0f, string readout = null)
    {
        remaining = Mathf.Max(0f, remaining);
        if (!_initialized || remaining > _shownRemaining + 0.35f)
            _shownRemaining = remaining;
        else if (remaining + 0.02f < _shownRemaining)
            _shownRemaining = remaining;
        if (_initialized && ((!_highlighted && highlighted) || remaining > _previousRemaining + 0.5f))
            _flashUntil = Time.unscaledTime + 0.4f;
        _initialized = true;
        _highlighted = highlighted;
        _previousRemaining = remaining;
        _remaining = remaining;
        _duration = duration;
        _activeFraction = activeFraction;
        _readout = readout;
        ApplyCooldownVisual();
        ApplyPulse();
    }

    private void ApplyCooldownVisual()
    {
        if (cooldownShade != null)
        {
            cooldownShade.anchorMax = Vector2.one;
            cooldownShade.gameObject.SetActive(_shownRemaining > 0.05f);
        }
        if (cooldownText != null)
        {
            if (!string.IsNullOrEmpty(_readout))
            {
                if (_lastCooldownText != _readout)
                {
                    _lastCooldownText = _readout;
                    _lastDisplayedTenths = -1;
                    cooldownText.text = _readout;
                }
            }
            else if (_shownRemaining > 0.05f)
            {
                int tenths = Mathf.RoundToInt(_shownRemaining * 10f);
                if (tenths != _lastDisplayedTenths)
                {
                    _lastDisplayedTenths = tenths;
                    _lastCooldownText = $"{tenths * 0.1f:0.0}s";
                    cooldownText.text = _lastCooldownText;
                }
            }
            else if (_lastCooldownText != string.Empty)
            {
                _lastDisplayedTenths = -1;
                _lastCooldownText = string.Empty;
                cooldownText.text = string.Empty;
            }
        }
        if (activeBar == null)
            return;
        activeBar.anchorMax = new Vector2(Mathf.Clamp01(_activeFraction), 0f);
        activeBar.gameObject.SetActive(_activeFraction > 0f);
    }

    private void Update()
    {
        if (_shownRemaining > 0f)
        {
            _shownRemaining = Mathf.Max(0f, _shownRemaining - Time.unscaledDeltaTime);
            ApplyCooldownVisual();
        }
        ApplyPulse();
    }

    private void ApplyPulse()
    {
        if (background == null) return;
        bool glow = _highlighted || _upgradeHint;
        float pulse = glow ? 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f) : 0f;
        float burst = Mathf.Clamp01((_flashUntil - Time.unscaledTime) / 0.4f);
        Color glowColor = _upgradeHint ? UpgradeGlow : accent;
        if (border != null)
        {
            border.effectColor = Color.Lerp(new Color(0.52f, 0.56f, 0.6f), glowColor, Mathf.Max(pulse, burst));
            border.effectDistance = Vector2.one * (glow ? 3.5f : 1.5f);
        }
        background.color = Color.Lerp(Ready, accent, _highlighted ? 0.2f : 0f);
        bool cooling = _innate && _remaining > 0.05f;
        icon.color = cooling ? new Color(1f, 1f, 1f, 0.32f) : Color.white;
        if (_innate && cooldownText != null)
            cooldownText.color = Color.white;
        flash.color = new Color(accent.r, accent.g, accent.b, burst * 0.22f);
    }
}
