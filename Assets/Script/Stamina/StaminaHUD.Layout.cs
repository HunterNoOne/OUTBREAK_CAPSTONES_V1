using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.Game;

public sealed partial class StaminaHUD
{
    private float _displayedHealth = 1f;
    private int _lastHealthInt = -999;
    private PlayerState _cachedAbilityOwner;
    private InfectedAbilityController _cachedInfectedAbility;
    private float _lastFrenzyNormalized = -1f;

    private void RefreshHealthBar(bool immediate)
    {
        bool valid = playerState != null && playerState.Object != null && playerState.Object.IsValid
            && playerState.IsNetworkReady;
        bool infected = valid && playerState.IsInfected;
        bool showHealthRoot = valid && !infected;
        if (healthRoot != null && healthRoot.activeSelf != showHealthRoot)
            healthRoot.SetActive(showHealthRoot);
        if (!valid)
            return;

        if (infected)
        {
            float maximum = playerState.InfectedMaxHealth;
            float current = Mathf.Clamp(playerState.InfectedHealth, 0f, maximum);
            float infectedTarget = maximum > 0f ? current / maximum : 0f;
            _displayedHealth = immediate
                ? infectedTarget
                : Mathf.MoveTowards(_displayedHealth, infectedTarget, Time.unscaledDeltaTime * fillAnimationSpeed);
            if (UsesInfectedSkin)
            {
                if (_cachedAbilityOwner != playerState)
                {
                    _cachedAbilityOwner = playerState;
                    _cachedInfectedAbility = playerState.GetComponent<InfectedAbilityController>();
                }
                bool raging = _cachedInfectedAbility != null && _cachedInfectedAbility.IsOutbreakActive;
                _infectedSkin.RefreshHealth(_displayedHealth, current, maximum, playerState.IsIncapacitated, raging);
            }
            return;
        }

        if (healthFillImage == null)
            return;

        float maxHealth = 100f;
        float remaining = Mathf.Clamp(maxHealth - playerState.DamagePercentage, 0f, maxHealth);
        if (playerState.IsIncapacitated)
            remaining = 0f;
        float target = remaining / maxHealth;
        _displayedHealth = immediate
            ? target
            : Mathf.MoveTowards(_displayedHealth, target, Time.unscaledDeltaTime * fillAnimationSpeed);
        healthFillImage.fillAmount = _displayedHealth;

        Color baseHpColor;
        if (remaining <= 20f)
        {
            float pulse = Mathf.PingPong(Time.unscaledTime * 4f, 1f);
            baseHpColor = Color.Lerp(new Color(0.937f, 0.267f, 0.267f, 1f), new Color(1f, 0.45f, 0.45f, 1f), pulse);
        }
        else if (remaining <= 40f)
        {
            baseHpColor = new Color(0.961f, 0.620f, 0.125f, 1f);
        }
        else
        {
            baseHpColor = new Color(0.063f, 0.725f, 0.506f, 1f);
        }
        healthFillImage.color = baseHpColor;

        int healthInt = Mathf.CeilToInt(remaining);
        if (healthValue != null)
        {
            if (healthInt != _lastHealthInt)
            {
                _lastHealthInt = healthInt;
                healthValue.text = $"{healthInt}/100";
            }
            healthValue.color = remaining <= 20f ? baseHpColor : new Color(0.796f, 0.835f, 0.882f, 1f);
        }
    }

    private void EnsureFrenzyMeterUI()
    {
        if (!showFrenzyMeter || frenzyFillImage != null || barContainerRect == null)
            return;

        Transform bgT = barContainerRect.Find("FrenzyMeterBackground");
        if (bgT != null)
        {
            frenzyBackgroundImage = bgT.GetComponent<Image>();
            Transform fillT = bgT.Find("FrenzyMeterFill");
            if (fillT != null)
                frenzyFillImage = fillT.GetComponent<Image>();
        }
    }

    private void RefreshFrenzyBar()
    {
        if (!showFrenzyMeter || frenzyFillImage == null) return;

        float normalized = playerState != null ? Mathf.Clamp01(playerState.FrenzyMeter / 100f) : 0f;
        bool show = normalized > 0.001f;

        if (frenzyBackgroundImage != null && frenzyBackgroundImage.gameObject.activeSelf != show)
            frenzyBackgroundImage.gameObject.SetActive(show);

        if (!show)
        {
            _lastFrenzyNormalized = 0f;
            return;
        }

        if (Mathf.Abs(normalized - _lastFrenzyNormalized) > 0.0005f)
        {
            _lastFrenzyNormalized = normalized;
            RectTransform fillRT = frenzyFillImage.rectTransform;
            fillRT.anchorMax = new Vector2(normalized, 1f);
        }

        Color color = frenzyColor;
        if (normalized >= 0.85f)
        {
            float pulse = (Mathf.Sin(Time.unscaledTime * frenzyPulseSpeed) + 1f) * 0.5f;
            color = Color.Lerp(frenzyColor, frenzyPulseColor, pulse);
        }
        frenzyFillImage.color = color;
    }
}
