using TMPro;
using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.Game;

public sealed partial class StaminaHUD
{
    public void EnsureCardLayout()
    {
        Canvas parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null)
        {
            OUTBREAK.UI.UICanvasStandardizer.StandardizeCanvas(parentCanvas);
        }

        cardRect = GetComponent<RectTransform>();

        cardBackgroundImage = GetComponent<Image>();

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        // Header Title
        if (titleText == null)
        {
            Transform tT = transform.Find("TitleText");
            if (tT == null) tT = transform.Find("Txt_Title");
            if (tT != null) titleText = tT.GetComponent<TMP_Text>();
        }

        // Header Value
        if (valueText == null)
        {
            Transform vT = transform.Find("ValueText");
            if (vT == null) vT = transform.Find("Txt_Value");
            if (vT != null) valueText = vT.GetComponent<TMP_Text>();
        }

        // Bar container
        if (barContainerRect == null)
        {
            Transform barT = transform.Find("Panel_BarContainer");
            if (barT == null) barT = transform.Find("BarBackground");
            if (barT != null)
            {
                barContainerRect = barT.GetComponent<RectTransform>();
                barBackgroundImage = barT.GetComponent<Image>();
            }
        }

        // Fill Image
        if (fillImage == null && barContainerRect != null)
        {
            Transform fT = barContainerRect.Find("BarFill");
            if (fT == null) fT = barContainerRect.Find("Fill");
            if (fT != null) fillImage = fT.GetComponent<Image>();
        }

        if (fillImage != null)
        {
            if (fillImage.sprite == null)
            {
                fillImage.sprite = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd")
                                   ?? Resources.GetBuiltinResource<Sprite>("UI/Skin/Background.psd");
            }
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        }

        // State Text
        if (stateText == null)
        {
            Transform sT = transform.Find("StateText");
            if (sT == null) sT = transform.Find("Txt_State");
            if (sT != null) stateText = sT.GetComponent<TMP_Text>();
        }

        // Badge Role
        if (badgeRoleContainer == null)
        {
            Transform badgeT = transform.Find("Badge_Role");
            if (badgeT != null)
            {
                badgeRoleContainer = badgeT.GetComponent<RectTransform>();
                Transform rTxtT = badgeT.Find("Txt_Role");
                if (rTxtT != null) badgeRoleText = rTxtT.GetComponent<TMP_Text>();
            }
        }

        DisableExternalRoleArtifacts(parentCanvas);
    }

    private void DisableExternalRoleArtifacts(Canvas canvas)
    {
        if (canvas == null) return;
        Transform cT = canvas.transform;
        for (int i = 0; i < cT.childCount; i++)
        {
            Transform child = cT.GetChild(i);
            if (child == transform) continue;
            string n = child.name.ToLower();
            if ((n.Contains("role") || n.Contains("dca")) && !n.Contains("stamina"))
            {
                if (child.GetComponent<Button>() != null || child.name.StartsWith("Btn_Role") || child.name.StartsWith("Badge_Role"))
                {
                    child.gameObject.SetActive(false);
                }
            }
        }
    }

    private float _displayedHealth = 1f;

    private void RefreshHealthBar(bool immediate)
    {
        bool valid = playerState != null && playerState.Object != null && playerState.Object.IsValid
            && playerState.IsNetworkReady;
        bool infected = valid && playerState.IsInfected;
        if (healthRoot != null)
            healthRoot.SetActive(valid && !infected);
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
                bool raging = playerState.GetComponent<InfectedAbilityController>() is InfectedAbilityController outbreak
                    && outbreak.IsOutbreakActive;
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
        if (healthValue != null)
            healthValue.text = Mathf.CeilToInt(remaining).ToString();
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

        if (frenzyBackgroundImage != null)
            frenzyBackgroundImage.gameObject.SetActive(show);

        if (!show) return;

        RectTransform fillRT = frenzyFillImage.rectTransform;
        fillRT.anchorMax = new Vector2(normalized, 1f);

        Color color = frenzyColor;
        if (normalized >= 0.85f)
        {
            float pulse = (Mathf.Sin(Time.unscaledTime * frenzyPulseSpeed) + 1f) * 0.5f;
            color = Color.Lerp(frenzyColor, frenzyPulseColor, pulse);
        }
        frenzyFillImage.color = color;
    }
}
