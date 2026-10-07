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
        SetOutsideCaption("Săn Lùng");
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

    public void SetCaption(string value) => SetOutsideCaption(value);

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
            cooldownText.text = !string.IsNullOrEmpty(_readout)
                ? _readout
                : (_shownRemaining > 0.05f ? $"{_shownRemaining:0.0}s" : string.Empty);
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
        float pulse = _highlighted ? 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f) : 0f;
        float burst = Mathf.Clamp01((_flashUntil - Time.unscaledTime) / 0.4f);
        border.effectColor = Color.Lerp(new Color(0.52f, 0.56f, 0.6f), accent, Mathf.Max(pulse, burst));
        border.effectDistance = Vector2.one * (_highlighted ? 3f : 1.5f);
        background.color = Color.Lerp(Ready, accent, _highlighted ? 0.2f : 0f);
        bool cooling = _innate && _remaining > 0.05f;
        icon.color = cooling ? new Color(1f, 1f, 1f, 0.32f) : Color.white;
        if (_innate && cooldownText != null)
            cooldownText.color = Color.white;
        flash.color = new Color(accent.r, accent.g, accent.b, burst * 0.22f);
    }
}
