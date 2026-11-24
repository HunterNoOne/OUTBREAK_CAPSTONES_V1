using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Core
{
    /// <summary>
    /// Component quản lý UI của Graphics & FPS panel:
    /// - Quản lý danh sách tùy chọn Dropdown (FPS Cap, Presets, Shadow, Texture, Anisotropic, LOD, Anti-Aliasing).
    /// - Quản lý thẻ thông tin Card_GraphicsInfo text.
    /// - Đồng bộ trực tiếp với GraphicsQualityManager và FrameRateManager.
    /// - Null-safe đối với UI components.
    /// </summary>
    public class GraphicsSettingsUIBinder : MonoBehaviour
    {
        public static readonly int[] FpsCapValues = new int[] { 30, 60, 90, 120, -1 };
        public static readonly string[] FpsCapLabels = new string[] { "30 FPS", "60 FPS", "90 FPS", "120 FPS", "Unlimited" };
        public static readonly string[] PresetLabels = new string[] { "Very Low", "Low", "Medium", "High", "Very High", "Custom" };
        public static readonly string[] ShadowQualityLabels = new string[] { "Low (1 Cascade, 20m)", "Medium (2 Cascades, 35m)", "High (4 Cascades, 60m)" };
        public static readonly string[] TextureQualityLabels = new string[] { "Original (Full Res)", "Half Res", "Quarter Res" };
        public static readonly string[] AnisoLabels = new string[] { "Disabled", "Enabled", "Force Enable" };
        public static readonly string[] LodDetailLabels = new string[] { "Low (LOD Bias 0.6x)", "Medium (LOD Bias 1.0x)", "High (LOD Bias 1.5x)" };
        public static readonly string[] AaLabels = new string[] { "None", "FXAA", "TAA", "SMAA" };

        public void PopulateDropdownOptions(DisplaySettingsController displayController,
                                            TMP_Dropdown dropdownDisplayMode,
                                            TMP_Dropdown dropdownResolution,
                                            TMP_Dropdown dropdownFPSCap,
                                            TMP_Dropdown dropdownGraphicsPreset,
                                            TMP_Dropdown dropdownShadowQuality,
                                            TMP_Dropdown dropdownTextureQuality,
                                            TMP_Dropdown dropdownAnisotropic,
                                            TMP_Dropdown dropdownLODDetail,
                                            TMP_Dropdown dropdownAntiAliasing)
        {
            if (displayController != null)
            {
                displayController.PopulateDisplayModeDropdown(dropdownDisplayMode);
                displayController.PopulateResolutionDropdown(dropdownResolution);
            }

            if (dropdownFPSCap != null)
            {
                dropdownFPSCap.ClearOptions();
                dropdownFPSCap.AddOptions(new List<string>(FpsCapLabels));
                int currentTarget = (int)FrameRateManager.CurrentCap;
                int selectedIndex = Array.IndexOf(FpsCapValues, currentTarget);
                if (selectedIndex < 0) selectedIndex = 0;
                dropdownFPSCap.SetValueWithoutNotify(selectedIndex);
            }

            if (dropdownGraphicsPreset != null)
            {
                dropdownGraphicsPreset.ClearOptions();
                dropdownGraphicsPreset.AddOptions(new List<string>(PresetLabels));
                dropdownGraphicsPreset.SetValueWithoutNotify((int)GraphicsQualityManager.CurrentPreset);
            }

            if (dropdownShadowQuality != null)
            {
                dropdownShadowQuality.ClearOptions();
                dropdownShadowQuality.AddOptions(new List<string>(ShadowQualityLabels));
                dropdownShadowQuality.SetValueWithoutNotify((int)GraphicsQualityManager.CurrentShadowQuality);
            }

            if (dropdownTextureQuality != null)
            {
                dropdownTextureQuality.ClearOptions();
                dropdownTextureQuality.AddOptions(new List<string>(TextureQualityLabels));
                dropdownTextureQuality.SetValueWithoutNotify(GraphicsQualityManager.CurrentTextureQuality);
            }

            if (dropdownAnisotropic != null)
            {
                dropdownAnisotropic.ClearOptions();
                dropdownAnisotropic.AddOptions(new List<string>(AnisoLabels));
                dropdownAnisotropic.SetValueWithoutNotify((int)GraphicsQualityManager.CurrentAniso);
            }

            if (dropdownLODDetail != null)
            {
                dropdownLODDetail.ClearOptions();
                dropdownLODDetail.AddOptions(new List<string>(LodDetailLabels));
                dropdownLODDetail.SetValueWithoutNotify((int)GraphicsQualityManager.CurrentLODDetail);
            }

            if (dropdownAntiAliasing != null)
            {
                dropdownAntiAliasing.ClearOptions();
                dropdownAntiAliasing.AddOptions(new List<string>(AaLabels));
                dropdownAntiAliasing.SetValueWithoutNotify((int)GraphicsQualityManager.CurrentAntiAliasing);
            }
        }

        public void SyncQualityDropdownsWithCurrent(TMP_Dropdown dropdownShadowQuality,
                                                   TMP_Dropdown dropdownTextureQuality,
                                                   TMP_Dropdown dropdownAnisotropic,
                                                   TMP_Dropdown dropdownLODDetail,
                                                   TMP_Dropdown dropdownAntiAliasing)
        {
            if (dropdownShadowQuality != null)
                dropdownShadowQuality.SetValueWithoutNotify((int)GraphicsQualityManager.CurrentShadowQuality);

            if (dropdownTextureQuality != null)
                dropdownTextureQuality.SetValueWithoutNotify(GraphicsQualityManager.CurrentTextureQuality);

            if (dropdownAnisotropic != null)
                dropdownAnisotropic.SetValueWithoutNotify((int)GraphicsQualityManager.CurrentAniso);

            if (dropdownLODDetail != null)
                dropdownLODDetail.SetValueWithoutNotify((int)GraphicsQualityManager.CurrentLODDetail);

            if (dropdownAntiAliasing != null)
                dropdownAntiAliasing.SetValueWithoutNotify((int)GraphicsQualityManager.CurrentAntiAliasing);
        }

        public void SyncPresetDropdownToCustom(TMP_Dropdown dropdownGraphicsPreset)
        {
            if (dropdownGraphicsPreset != null)
            {
                dropdownGraphicsPreset.SetValueWithoutNotify((int)GraphicsPreset.Custom);
            }
        }

        public void UpdateGraphicsInfoCard(TextMeshProUGUI txtGraphicsInfo)
        {
            if (txtGraphicsInfo == null) return;

            int targetFPS = (int)FrameRateManager.CurrentCap;
            string fpsStr = targetFPS == -1 ? "Unlimited" : $"{targetFPS} FPS";
            bool vsyncOn = QualitySettings.vSyncCount > 0;
            string presetStr = GraphicsQualityManager.CurrentPreset.ToString();
            string displayModeStr = Screen.fullScreenMode == FullScreenMode.Windowed ? "Windowed" : (Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen ? "Full Screen" : "Full Screen (No Frame)");
            string texStr = GraphicsQualityManager.CurrentTextureQuality == 0 ? "Full" : (GraphicsQualityManager.CurrentTextureQuality == 1 ? "Half" : "Quarter");

            txtGraphicsInfo.text = "<b>GRAPHIC PROFILES & CURRENT DISPLAY:</b>\n" +
                                   $"• <b>FPS:</b> <color=#00FFCC>{fpsStr}</color> | <b>V-Sync:</b> <color={(vsyncOn ? "#00FFCC>ON" : "#FFCC00>OFF")}</color> | <b>Preset:</b> <color=#00FFCC>{presetStr}</color>\n" +
                                   $"• <b>Display:</b> {Screen.width}x{Screen.height} @ {Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value)}Hz ({displayModeStr})\n" +
                                   $"• <b>Details:</b> Shadow: {QualitySettings.shadowDistance}m ({QualitySettings.shadowCascades} cascades) | ANISO: {texStr} | LOD: {QualitySettings.lodBias:F1}x | AA: {GraphicsQualityManager.CurrentAntiAliasing}";
        }
    }
}

