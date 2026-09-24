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
    private static readonly Color Ready = new Color(0.1f, 0.13f, 0.15f, 0.97f);

    public void SetIcon(Sprite sprite)
    {
        if (icon.sprite == null) icon.sprite = sprite;
        icon.enabled = icon.sprite != null;
    }

    public void Refresh(float remaining, float duration, bool highlighted, float activeFraction = 0f)
    {
        remaining = Mathf.Max(0f, remaining);
        if (_initialized && ((!_highlighted && highlighted) || remaining > _previousRemaining + 0.5f))
            _flashUntil = Time.unscaledTime + 0.4f;
        _initialized = true;
        _highlighted = highlighted;
        _previousRemaining = remaining;
        _remaining = remaining;
        float fraction = duration > 0f ? Mathf.Clamp01(remaining / duration) : 0f;
        cooldownShade.anchorMax = Vector2.one;
        cooldownShade.gameObject.SetActive(remaining > 0.05f);
        cooldownText.text = remaining > 0.05f ? $"{remaining:0.0}s" : string.Empty;
        activeBar.anchorMax = new Vector2(Mathf.Clamp01(activeFraction), 0f);
        activeBar.gameObject.SetActive(activeFraction > 0f);
        Update();
    }

    private void Update()
    {
        if (background == null) return;
        float pulse = _highlighted ? 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f) : 0f;
        float burst = Mathf.Clamp01((_flashUntil - Time.unscaledTime) / 0.4f);
        border.effectColor = Color.Lerp(new Color(0.52f, 0.56f, 0.6f), accent, Mathf.Max(pulse, burst));
        border.effectDistance = Vector2.one * (_highlighted ? 3f : 1.5f);
        background.color = Color.Lerp(Ready, accent, _highlighted ? 0.2f : 0f);
        icon.color = Color.white; // The shade is the only cooldown dimming layer.
        flash.color = new Color(accent.r, accent.g, accent.b, burst * 0.22f);
    }
}
