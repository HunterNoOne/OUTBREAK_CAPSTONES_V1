using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.Game;

public partial class PlayerStatusHUD
{
    private DiseaseType ResolveDisplayedDisease(float damagePercent, DiseaseType disease)
    {
        if (!useDamageStatusStages)
            return disease;

        DiseaseType damageStage = GetDamageStage(damagePercent);

        if (disease == DiseaseType.Frenzy)
            return DiseaseType.Frenzy;

        return GetStatusSeverity(damageStage) > GetStatusSeverity(disease) ? damageStage : disease;
    }

    private DiseaseType GetDamageStage(float damagePercent)
    {
        if (damagePercent >= paralysisStagePercent)
            return DiseaseType.Paralysis;

        if (damagePercent >= bleedingStagePercent)
            return DiseaseType.Bleeding;

        if (damagePercent >= weaknessStagePercent)
            return DiseaseType.Weakness;

        return DiseaseType.None;
    }

    private int GetStatusSeverity(DiseaseType disease)
    {
        switch (disease)
        {
            case DiseaseType.Weakness:
                return 1;
            case DiseaseType.Bleeding:
                return 2;
            case DiseaseType.Paralysis:
                return 3;
            case DiseaseType.Frenzy:
                return 4;
            default:
                return 0;
        }
    }

    private void UpdateCenterIcon(DiseaseType disease)
    {
        if (centerStateIcon == null) return;

        bool isIncap = _source != null && _source.IsIncapacitated;

        if (isIncap && iconStateIncapacitated != null)
        {
            centerStateIcon.sprite = iconStateIncapacitated;
            centerStateIcon.color  = ColorDanger;
        }
        else if (disease != DiseaseType.None && iconStateDiseased != null)
        {
            centerStateIcon.sprite = iconStateDiseased;
            centerStateIcon.color  = ColorWarning;
        }
        else if (iconStateHealthy != null)
        {
            centerStateIcon.sprite = iconStateHealthy;
            centerStateIcon.color  = ColorSafe;
        }
    }

    // --- Màu theo tỷ lệ fill (0 → 1) ---
    // 0.0 - 0.5  : Xanh lá → Vàng
    // 0.5 - 1.0  : Vàng → Đỏ
    private Color GetRingColor(float fill)
    {
        if (fill <= 0.5f)
            return Color.Lerp(ColorSafe, ColorWarning, fill / 0.5f);
        else
            return Color.Lerp(ColorWarning, ColorDanger, (fill - 0.5f) / 0.5f);
    }

    private Sprite GetDiseaseIcon(DiseaseType disease)
    {
        Sprite assignedIcon = GetAssignedStatusIcon(disease);
        if (assignedIcon != null)
            return assignedIcon;

        if (_diseaseDict != null && _diseaseDict.TryGetValue(disease, out var def))
            return def.icon;
            
        return null; // Hoặc trả về icon mặc định
    }

    private Sprite GetAssignedStatusIcon(DiseaseType disease)
    {
        switch (disease)
        {
            case DiseaseType.None:
                return healthyStatusIcon;
            case DiseaseType.Weakness:
                return weaknessStatusIcon;
            case DiseaseType.Paralysis:
                return paralysisStatusIcon;
            case DiseaseType.Bleeding:
                return bleedingStatusIcon;
            case DiseaseType.Frenzy:
                return frenzyStatusIcon;
            default:
                return null;
        }
    }

    private string GetDiseaseName(DiseaseType disease)
    {
        if (_diseaseDict != null && _diseaseDict.TryGetValue(disease, out var def))
            return def.displayName;
            
        return disease.ToString(); // Trả về tên enum nếu chưa được setup trong database
    }
}
