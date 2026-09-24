using UnityEngine;
using UnityEngine.UI;

public sealed class ConditionIconView : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private Outline border;
    [SerializeField] private Text title;
    [SerializeField] private Text levelText;
    [SerializeField] private Text timeText;
    [SerializeField] private RectTransform timeFill;
    private int _key = -1;
    private int _level;
    private float _flashUntil;
    private static readonly string[] Roman = { "", "I", "II", "III", "IV" };

    public void Refresh(int key, Sprite sprite, string label, int level, Color color, bool active,
        float remaining, float duration, bool hit)
    {
        if (hit || (_key == key && level > _level)) _flashUntil = Time.unscaledTime + 0.4f;
        _key = key;
        _level = level;
        icon.sprite = sprite;
        icon.enabled = sprite != null;
        icon.color = active ? Color.white : new Color(0.45f, 0.45f, 0.45f, 1f);
        title.text = label;
        levelText.text = Roman[Mathf.Clamp(level, 0, 4)];
        levelText.color = color;
        timeText.text = active ? (remaining > 0f ? $"{remaining:0.0}s" : string.Empty) : "TÍCH LŨY";
        timeFill.anchorMax = new Vector2(duration > 0f ? Mathf.Clamp01(remaining / duration) : 0f, 0f);
        float flash = Mathf.Clamp01((_flashUntil - Time.unscaledTime) / 0.4f);
        float pulse = active && level >= 3 ? 0.15f + Mathf.Sin(Time.unscaledTime * 3f) * 0.1f : 0f;
        border.effectColor = Color.Lerp(active ? color * 0.7f : new Color(0.24f, 0.27f, 0.3f), Color.white, flash * 0.8f + pulse);
    }
}
