using TMPro;
using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.Game;

public sealed partial class StaminaHUD
{
    private Color GetBarColor(float normalizedStamina)
    {
        if (IsSprintBlockedByStatus())
            return sprintBlockedColor;

        if (TryGetDamageStageColor(out Color damageColor))
            return damageColor;

        if (source.IsExhausted)
        {
            Color pulsingColor = exhaustedColor;
            pulsingColor.a = Mathf.Lerp(
                0.45f,
                1f,
                (Mathf.Sin(Time.unscaledTime * exhaustedPulseSpeed) + 1f) * 0.5f);
            return pulsingColor;
        }

        // Chuyển màu trực quan: Xanh Cyan (>55%) -> Vàng Cam (25%-55%) -> Đỏ (<=25%) khi thể lực giảm dần
        if (normalizedStamina <= 0.25f)
        {
            return exhaustedColor; // Đỏ khi dưới 25%
        }
        else if (normalizedStamina <= 0.55f)
        {
            float t = (normalizedStamina - 0.25f) / 0.30f;
            return Color.Lerp(exhaustedColor, warningColor, t); // Đỏ chuyển sang Vàng
        }
        else
        {
            float t = (normalizedStamina - 0.55f) / 0.45f;
            return Color.Lerp(warningColor, normalColor, t); // Vàng chuyển sang Xanh Cyan
        }
    }

    private Color GetStateColor()
    {
        if (IsSprintBlockedByStatus())
            return sprintBlockedColor;

        if (TryGetDamageStageColor(out Color damageColor))
            return damageColor;

        if (source.IsExhausted)
            return exhaustedColor;

        switch (source.State)
        {
            case MovementState.Running:
                return runningColor;
            case MovementState.SlowWalking:
                return silentColor;
            default:
                return source.CurrentStamina < source.MaxStamina ? recoveryColor : normalColor;
        }
    }

    private bool TryGetDamageStageColor(out Color color)
    {
        color = default;

        if (playerState == null || playerState.Object == null || !playerState.Object.IsValid || !playerState.IsNetworkReady)
            return false;

        float damage = playerState.DamagePercentage;

        if (damage >= damageCriticalThreshold)
        {
            color = damageCriticalColor;
            return true;
        }

        if (damage >= damageWarningThreshold)
        {
            color = damageWarningColor;
            return true;
        }

        return false;
    }

    private string GetStateLabel()
    {
        if (IsSprintBlockedByStatus())
            return playerState != null && playerState.IsIncapacitated ? "GỤC NGÃ" : "CHỈ ĐI BỘ";

        if (source.IsExhausted)
            return "KIỆT SỨC";

        switch (source.State)
        {
            case MovementState.Running:
                return "ĐANG CHẠY";
            case MovementState.SlowWalking:
                return "ĐI CHẬM  |  IM LẶNG";
            case MovementState.Walking:
                return source.CurrentStamina < source.MaxStamina ? "ĐANG HỒI PHỤC" : "DI CHUYỂN";
            default:
                return source.CurrentStamina < source.MaxStamina ? "ĐANG HỒI PHỤC" : "ĐỨNG YÊN";
        }
    }

}
