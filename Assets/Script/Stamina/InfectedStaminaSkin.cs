using UnityEngine;
using UnityEngine.UI;

public sealed class InfectedStaminaSkin : MonoBehaviour
{
    [Header("Stamina V2")]
    [SerializeField] private Image staminaFill;
    [SerializeField] private Text staminaValueText;
    [SerializeField] private Text stateText;

    [Header("Health V2")]
    [SerializeField] private Image healthFill;
    [SerializeField] private Image healthFrame;
    [SerializeField] private Image staminaFrame;
    [SerializeField] private Text healthValueText;

    private static readonly Color OutbreakRed = new Color(1f, 0.18f, 0.04f, 1f);

    private static readonly Color StaminaOrange = new Color(1f, 0.48f, 0.08f, 1f);
    private static readonly Color StaminaBright = new Color(1f, 0.64f, 0.12f, 1f);
    private static readonly Color StaminaLow = new Color(1f, 0.2f, 0.04f, 1f);

    private string _lastStaminaValueText;
    private string _lastStateLabel;
    private bool _hasLastExhausted;
    private bool _lastExhausted;
    private int _lastHealthCurInt = -999;
    private int _lastHealthMaxInt = -999;
    private bool _framesResolved;
    private bool _hasAppliedRaging;
    private bool _lastRaging;

    public void Refresh(float normalized, string value, string label, bool exhausted, bool running)
    {
        normalized = Mathf.Clamp01(normalized);
        if (staminaFill != null)
        {
            staminaFill.fillAmount = normalized;
            Color color = running ? StaminaBright : StaminaOrange;
            if (normalized <= 0.25f)
                color = Color.Lerp(StaminaLow, StaminaOrange, normalized / 0.25f);
            if (exhausted)
                color = Color.Lerp(new Color(0.32f, 0.04f, 0.01f), StaminaLow,
                    0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f));
            staminaFill.color = color;
        }
        if (staminaValueText != null && !string.Equals(_lastStaminaValueText, value, System.StringComparison.Ordinal))
        {
            _lastStaminaValueText = value;
            staminaValueText.text = value;
        }
        if (stateText != null)
        {
            if (!string.Equals(_lastStateLabel, label, System.StringComparison.Ordinal))
            {
                _lastStateLabel = label;
                stateText.text = label;
            }
            if (!_hasLastExhausted || _lastExhausted != exhausted)
            {
                _hasLastExhausted = true;
                _lastExhausted = exhausted;
                stateText.color = exhausted ? new Color(1f, 0.35f, 0.12f) : new Color(1f, 0.72f, 0.32f);
            }
        }
    }

    public void RefreshHealth(float normalized, float current, float maximum, bool defeated, bool raging)
    {
        normalized = Mathf.Clamp01(normalized);
        if (healthFill != null)
        {
            healthFill.fillAmount = normalized;
            Color healthy = new Color(0.78f, 0.06f, 0.12f, 1f);
            Color critical = new Color(1f, 0.2f, 0.08f, 1f);
            healthFill.color = normalized <= 0.25f
                ? Color.Lerp(critical, healthy, normalized / 0.25f)
                : healthy;
            if (defeated)
                healthFill.color = new Color(0.18f, 0.02f, 0.03f, 1f);
        }
        if (healthValueText != null)
        {
            int curInt = Mathf.CeilToInt(current);
            int maxInt = Mathf.CeilToInt(maximum);
            if (curInt != _lastHealthCurInt || maxInt != _lastHealthMaxInt)
            {
                _lastHealthCurInt = curInt;
                _lastHealthMaxInt = maxInt;
                healthValueText.text = $"{curInt} / {maxInt}";
            }
        }
        SetOutbreakFrames(raging && !defeated);
    }

    private void SetOutbreakFrames(bool raging)
    {
        if (!_framesResolved)
        {
            _framesResolved = true;
            if (healthFrame == null)
            {
                Transform art = transform.Find("Health/HealthArt");
                if (art != null)
                    healthFrame = art.GetComponent<Image>();
            }
            if (staminaFrame == null)
            {
                Transform art = transform.Find("Stamina/StaminaArt");
                if (art != null)
                    staminaFrame = art.GetComponent<Image>();
            }
        }

        if (_hasAppliedRaging && _lastRaging == raging)
            return;

        _hasAppliedRaging = true;
        _lastRaging = raging;

        Color color = raging ? OutbreakRed : Color.white;
        if (healthFrame != null)
        {
            healthFrame.color = color;
            healthFrame.rectTransform.localScale = Vector3.one;
        }
        if (staminaFrame != null)
        {
            staminaFrame.color = color;
            staminaFrame.rectTransform.localScale = Vector3.one;
        }
    }
}
