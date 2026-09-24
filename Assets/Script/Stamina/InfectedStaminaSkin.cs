using UnityEngine;
using UnityEngine.UI;

public sealed class InfectedStaminaSkin : MonoBehaviour
{
    [SerializeField] private RectTransform fill;
    [SerializeField] private Graphic fillGraphic;
    [SerializeField] private Graphic accent;
    [SerializeField] private Text valueText;
    [SerializeField] private Text stateText;
    public void Refresh(float normalized, string value, string label, bool exhausted, bool running)
    {
        fill.localScale = new Vector3(Mathf.Clamp01(normalized), 1f, 1f);
        Color color = running ? new Color(1f, 0.4f, 0.13f) : new Color(0.86f, 0.2f, 0.08f);
        if (normalized <= 0.25f) color = new Color(1f, 0.15f, 0.08f);
        if (exhausted) color = Color.Lerp(new Color(0.35f, 0.025f, 0.02f), color, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f));
        fillGraphic.color = color;
        accent.color = Color.Lerp(new Color(0.32f, 0.13f, 0.09f), color, 0.5f);
        valueText.text = value;
        stateText.text = label;
        stateText.color = exhausted ? new Color(1f, 0.45f, 0.25f) : new Color(0.87f, 0.82f, 0.77f);
    }
}
