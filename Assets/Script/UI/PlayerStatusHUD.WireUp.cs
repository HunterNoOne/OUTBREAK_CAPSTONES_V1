#if UNITY_EDITOR
using UnityEditor;
#endif
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.Game;

public partial class PlayerStatusHUD
{

    private void AutoWireMissingReferences()
    {
        if (damagePanel == null)
        {
            Transform panel = FindChild("DamagePanel");
            if (panel != null)
                damagePanel = panel.gameObject;
            else if (damageBarFill != null && damageBarFill.transform.parent != null && damageBarFill.transform.parent.parent != null)
                damagePanel = damageBarFill.transform.parent.parent.gameObject;
        }

        if (damagePercentageText == null)
            damagePercentageText = FindChildComponent<TextMeshProUGUI>("DamagePercentageText");

        if (damageBarFill == null)
            damageBarFill = FindChildComponent<Image>("DamageBarFill");

        if (centerStateIcon == null)
            centerStateIcon = FindChildComponent<Image>("CenterStateIcon");

        if (diseasePanel == null)
        {
            Transform panel = FindChild("DiseasePanel");
            if (panel != null)
                diseasePanel = panel.gameObject;
        }

        if (diseaseIcon == null)
            diseaseIcon = FindChildComponent<Image>("DiseaseIcon");

        if (diseaseNameText == null)
            diseaseNameText = FindChildComponent<TextMeshProUGUI>("DiseaseNameText");

        if (incapacitationPanel == null)
        {
            Transform panel = FindChild("IncapacitationPanel");
            if (panel != null)
                incapacitationPanel = panel.gameObject;
        }

        if (incapacitatedBanner == null)
        {
            Transform banner = FindChild("IncapacitationPanel");
            if (banner != null)
                incapacitatedBanner = banner.gameObject;
        }

        if (incapacitationTimerText == null)
            incapacitationTimerText = FindChildComponent<TextMeshProUGUI>("IncapTimerText");

        if (incapacitationTimerFill == null)
            incapacitationTimerFill = FindChildComponent<Image>("IncapTimerFill");
    }

    private Transform FindChild(string childName)
    {
        Transform[] children = GetComponentsInChildren<Transform>(true);
        foreach (Transform child in children)
        {
            if (child.name == childName)
                return child;
        }

        return null;
    }

    private T FindChildComponent<T>(string childName) where T : Component
    {
        Transform child = FindChild(childName);
        return child != null ? child.GetComponent<T>() : null;
    }

    private void EnsureDiseaseDatabase()
    {
        if (diseaseDatabase == null)
            diseaseDatabase = new System.Collections.Generic.List<DiseaseUIDefinition>();

        if (healthyStatusIcon == null)
            healthyStatusIcon = LoadDiseaseIcon("None");

        UpsertDiseaseDefinition(DiseaseType.None, "Khỏe mạnh", "None");
        UpsertDiseaseDefinition(DiseaseType.Weakness, "Suy nhược", "Weakness");
        UpsertDiseaseDefinition(DiseaseType.Paralysis, "Tê liệt", "Paralysis");
        UpsertDiseaseDefinition(DiseaseType.Bleeding, "Chảy máu", "Bleeding");
        UpsertDiseaseDefinition(DiseaseType.Frenzy, "Kích động", "Frenzy");

        BuildDiseaseDictionary();
    }

    private void UpsertDiseaseDefinition(DiseaseType disease, string displayName, string iconName)
    {
        for (int i = 0; i < diseaseDatabase.Count; i++)
        {
            DiseaseUIDefinition existing = diseaseDatabase[i];
            if (existing.disease != disease)
                continue;

            if (string.IsNullOrWhiteSpace(existing.displayName))
                existing.displayName = displayName;

            if (existing.icon == null && !string.IsNullOrEmpty(iconName))
                existing.icon = LoadDiseaseIcon(iconName);

            diseaseDatabase[i] = existing;
            return;
        }

        diseaseDatabase.Add(new DiseaseUIDefinition
        {
            disease = disease,
            displayName = displayName,
            icon = !string.IsNullOrEmpty(iconName) ? LoadDiseaseIcon(iconName) : null
        });
    }

    private Sprite LoadDiseaseIcon(string iconName)
    {
        if (string.IsNullOrEmpty(iconName))
            return null;

#if UNITY_EDITOR
        return AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Prefab/CombatProfile/{iconName}.jpeg");
#else
        return null;
#endif
    }

    private void BuildDiseaseDictionary()
    {
        _diseaseDict = new System.Collections.Generic.Dictionary<DiseaseType, DiseaseUIDefinition>();
        if (diseaseDatabase == null)
            return;

        foreach (var def in diseaseDatabase)
        {
            _diseaseDict[def.disease] = def;
        }
    }

    private void ResetDiseaseDisplay()
    {
        _iconFadeCurrent = 0f;
        _iconFadeTarget = 0f;
        _lastDisease = DiseaseType.None;
        _hasRenderedDiseaseStatus = false;

        if (diseaseIcon != null)
        {
            diseaseIcon.enabled = false;
            diseaseIcon.sprite = null;
            Color c = Color.white;
            c.a = 0f;
            diseaseIcon.color = c;
        }

        if (diseasePanel != null)
            diseasePanel.SetActive(false);

        if (diseaseNameText != null)
        {
            diseaseNameText.gameObject.SetActive(false);
            diseaseNameText.text = string.Empty;
        }
    }

    private void ApplyStatusIconLayout()
    {
        if (!autoApplyStatusIconLayout)
            return;

        if (diseasePanel != null && diseasePanel.TryGetComponent(out RectTransform panelRect))
        {
            // Góc trái-dưới màn hình (thay vì trái-trên như trước) — statusIconOffset là khoảng
            // cách (x, y) tính từ góc trái-dưới, dương = đi vào trong màn hình.
            panelRect.anchorMin = new Vector2(0f, 0f);
            panelRect.anchorMax = new Vector2(0f, 0f);
            panelRect.pivot = new Vector2(0f, 0f);
            panelRect.anchoredPosition = statusIconOffset;
            panelRect.sizeDelta = new Vector2(statusIconSize, statusIconSize);
        }

        if (diseaseIcon != null && diseaseIcon.TryGetComponent(out RectTransform iconRect))
        {
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.sizeDelta = new Vector2(statusIconSize, statusIconSize);
            diseaseIcon.preserveAspect = true;
        }

        // Position DamagePanel ring and ensure deactivated
        if (damagePanel != null)
        {
            damagePanel.SetActive(showDamagePanel);
            if (damagePanel.TryGetComponent(out RectTransform dmgRect))
            {
                dmgRect.anchorMin = new Vector2(0.5f, 0.5f);
                dmgRect.anchorMax = new Vector2(0.5f, 0.5f);
                dmgRect.pivot = new Vector2(0.5f, 0.5f);
                dmgRect.anchoredPosition = new Vector2(0f, -220f);
            }
        }

        Canvas canvas = GetComponent<Canvas>();
        if (canvas != null)
            canvas.sortingOrder = Mathf.Max(canvas.sortingOrder, 50);
    }

}
