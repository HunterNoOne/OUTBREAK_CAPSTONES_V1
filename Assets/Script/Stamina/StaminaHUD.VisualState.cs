using UnityEngine;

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

        if (normalizedStamina <= 0.25f)
        {
            return exhaustedColor;
        }
        else if (normalizedStamina <= 0.55f)
        {
            float t = (normalizedStamina - 0.25f) / 0.30f;
            return Color.Lerp(exhaustedColor, warningColor, t);
        }
        else
        {
            float t = (normalizedStamina - 0.55f) / 0.45f;
            return Color.Lerp(warningColor, normalColor, t);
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
            return playerState != null && playerState.IsIncapacitated ? "DOWNED" : "WALK ONLY";

        if (source.IsExhausted)
            return "EXHAUSTED";

        switch (source.State)
        {
            case MovementState.Running:
                return "SPRINTING";
            case MovementState.SlowWalking:
                return "CROUCH  |  SILENT";
            case MovementState.Walking:
                return source.CurrentStamina < source.MaxStamina ? "RECOVERING" : "MOVING";
            default:
                return source.CurrentStamina < source.MaxStamina ? "RECOVERING" : "IDLE";
        }
    }

}
