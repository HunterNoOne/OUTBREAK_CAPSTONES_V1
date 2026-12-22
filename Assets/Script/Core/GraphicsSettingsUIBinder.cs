using System;
using System.Collections.Generic;
using OUTBREAK.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Core
{
    public class GraphicsSettingsUIBinder : MonoBehaviour
    {
        public const string PREF_SHOW_FPS = "Settings_ShowFPS";

        public static readonly int[] FpsCapValues = { 30, 60, 90, 120, -1 };
        public static readonly string[] FpsCapLabels = { "30 FPS", "60 FPS", "90 FPS", "120 FPS", "Unlimited" };
        public static readonly string[] PresetLabels = { "Very Low", "Low", "Medium", "High", "Very High", "Custom" };
        public static readonly string[] ShadowQualityLabels = { "Low (25m)", "Medium (35m)", "High (60m)" };
        public static readonly string[] TextureQualityLabels = { "Original (Full Res)", "Half Res", "Quarter Res" };
        public static readonly string[] AnisoLabels = { "Disabled", "Enabled", "Force Enable" };
        public static readonly string[] LodDetailLabels = { "Low (LOD Bias 0.6x)", "Medium (LOD Bias 1.0x)", "High (LOD Bias 1.5x)" };
        public static readonly string[] AaLabels = { "None", "FXAA", "TAA", "SMAA" };

        [Header("Graphics UI")]
        [SerializeField] private Toggle toggleVSync;
        [SerializeField] private Toggle toggleShowFPS;
        [SerializeField] private TMP_Dropdown dropdownFPSCap;
        [SerializeField] private TMP_Dropdown dropdownGraphicsPreset;
        [SerializeField] private TMP_Dropdown dropdownShadowQuality;
        [SerializeField] private TMP_Dropdown dropdownTextureQuality;
        [SerializeField] private TMP_Dropdown dropdownAnisotropic;
        [SerializeField] private TMP_Dropdown dropdownLODDetail;
        [SerializeField] private TMP_Dropdown dropdownAntiAliasing;
        [SerializeField] private TextMeshProUGUI txtGraphicsInfo;

        private Action<Toggle, bool> _updateToggleVisual;

        public void InitializeFromPrefs()
        {
            bool isVSync = PlayerPrefs.GetInt(FrameRateManager.PREF_VSYNC, FrameRateManager.DEFAULT_VSYNC ? 1 : 0) == 1;
            int savedFPS = PlayerPrefs.GetInt(FrameRateManager.PREF_FPS_CAP, (int)FrameRateManager.DEFAULT_FPS_CAP);
            FrameRateManager.ApplySettings(FrameRateManager.ParseCap(savedFPS), isVSync, savePrefs: false);
            GraphicsQualityManager.ApplySettingsFromPrefs();
        }

        public void BindUI(Action<Toggle, bool> updateToggleVisual)
        {
            UnbindUI();
            _updateToggleVisual = updateToggleVisual;

            if (toggleVSync != null)            toggleVSync.onValueChanged.AddListener(HandleVSyncChanged);
            if (toggleShowFPS != null)          toggleShowFPS.onValueChanged.AddListener(HandleShowFPSChanged);
            if (dropdownFPSCap != null)         dropdownFPSCap.onValueChanged.AddListener(HandleFPSCapChanged);
            if (dropdownGraphicsPreset != null) dropdownGraphicsPreset.onValueChanged.AddListener(HandleGraphicsPresetChanged);
            if (dropdownShadowQuality != null)  dropdownShadowQuality.onValueChanged.AddListener(HandleShadowQualityChanged);
            if (dropdownTextureQuality != null) dropdownTextureQuality.onValueChanged.AddListener(HandleTextureQualityChanged);
            if (dropdownAnisotropic != null)    dropdownAnisotropic.onValueChanged.AddListener(HandleAnisoChanged);
            if (dropdownLODDetail != null)      dropdownLODDetail.onValueChanged.AddListener(HandleLODDetailChanged);
            if (dropdownAntiAliasing != null)   dropdownAntiAliasing.onValueChanged.AddListener(HandleAntiAliasingChanged);
        }

        public void UnbindUI()
        {
            if (toggleVSync != null)            toggleVSync.onValueChanged.RemoveListener(HandleVSyncChanged);
            if (toggleShowFPS != null)          toggleShowFPS.onValueChanged.RemoveListener(HandleShowFPSChanged);
            if (dropdownFPSCap != null)         dropdownFPSCap.onValueChanged.RemoveListener(HandleFPSCapChanged);
            if (dropdownGraphicsPreset != null) dropdownGraphicsPreset.onValueChanged.RemoveListener(HandleGraphicsPresetChanged);
            if (dropdownShadowQuality != null)  dropdownShadowQuality.onValueChanged.RemoveListener(HandleShadowQualityChanged);
            if (dropdownTextureQuality != null) dropdownTextureQuality.onValueChanged.RemoveListener(HandleTextureQualityChanged);
            if (dropdownAnisotropic != null)    dropdownAnisotropic.onValueChanged.RemoveListener(HandleAnisoChanged);
            if (dropdownLODDetail != null)      dropdownLODDetail.onValueChanged.RemoveListener(HandleLODDetailChanged);
            if (dropdownAntiAliasing != null)   dropdownAntiAliasing.onValueChanged.RemoveListener(HandleAntiAliasingChanged);
            _updateToggleVisual = null;
        }

        public void SyncWithUI(DisplaySettingsController displayController, Action<Toggle, bool> updateToggleVisual)
        {
            displayController?.SyncWithUI(updateToggleVisual);

            bool isVSync = PlayerPrefs.GetInt(FrameRateManager.PREF_VSYNC, FrameRateManager.DEFAULT_VSYNC ? 1 : 0) == 1;
            if (toggleVSync != null)
            {
                toggleVSync.SetIsOnWithoutNotify(isVSync);
                updateToggleVisual?.Invoke(toggleVSync, isVSync);
            }

            bool isShowFPS = PlayerPrefs.GetInt(PREF_SHOW_FPS, 0) == 1;
            if (toggleShowFPS != null)
            {
                toggleShowFPS.SetIsOnWithoutNotify(isShowFPS);
                updateToggleVisual?.Invoke(toggleShowFPS, isShowFPS);
            }

            PopulateGraphicsDropdowns(dropdownFPSCap, dropdownGraphicsPreset, dropdownShadowQuality,
                                      dropdownTextureQuality, dropdownAnisotropic, dropdownLODDetail, dropdownAntiAliasing);
            UpdateGraphicsInfoCard();
        }

        public void UpdateGraphicsInfoCard() => UpdateGraphicsInfoCard(txtGraphicsInfo);

        public void ResetDefaults()
        {
            PlayerPrefs.DeleteKey(PREF_SHOW_FPS);
            PlayerPrefs.DeleteKey(FrameRateManager.PREF_FPS_CAP);
            PlayerPrefs.DeleteKey(GraphicsQualityManager.PREF_GRAPHICS_PRESET);
            PlayerPrefs.DeleteKey(GraphicsQualityManager.PREF_SHADOW_QUALITY);
            PlayerPrefs.DeleteKey(GraphicsQualityManager.PREF_SHADOW_DISTANCE);
            PlayerPrefs.DeleteKey(GraphicsQualityManager.PREF_TEXTURE_QUALITY);
            PlayerPrefs.DeleteKey(GraphicsQualityManager.PREF_LOD_BIAS);
            PlayerPrefs.DeleteKey(GraphicsQualityManager.PREF_ANISO_FILTERING);
            PlayerPrefs.DeleteKey(GraphicsQualityManager.PREF_ANTI_ALIASING);

            FrameRateManager.ApplySettings(FrameRateManager.DEFAULT_FPS_CAP, FrameRateManager.DEFAULT_VSYNC);
            GraphicsQualityManager.ApplyPreset(GraphicsQualityManager.DEFAULT_PRESET);
        }

        public void PopulateDropdownOptions(DisplaySettingsController displayController,
                                            TMP_Dropdown dropdownDisplayMode,
                                            TMP_Dropdown dropdownResolution,
                                            TMP_Dropdown fpsCapDropdown,
                                            TMP_Dropdown graphicsPresetDropdown,
                                            TMP_Dropdown shadowQualityDropdown,
                                            TMP_Dropdown textureQualityDropdown,
                                            TMP_Dropdown anisotropicDropdown,
                                            TMP_Dropdown lodDetailDropdown,
                                            TMP_Dropdown antiAliasingDropdown)
        {
            if (displayController != null)
            {
                displayController.PopulateDisplayModeDropdown(dropdownDisplayMode);
                displayController.PopulateResolutionDropdown(dropdownResolution);
            }

            PopulateGraphicsDropdowns(fpsCapDropdown, graphicsPresetDropdown, shadowQualityDropdown,
                                      textureQualityDropdown, anisotropicDropdown, lodDetailDropdown, antiAliasingDropdown);
        }

        public void SyncQualityDropdownsWithCurrent(TMP_Dropdown shadowQualityDropdown,
                                                    TMP_Dropdown textureQualityDropdown,
                                                    TMP_Dropdown anisotropicDropdown,
                                                    TMP_Dropdown lodDetailDropdown,
                                                    TMP_Dropdown antiAliasingDropdown)
        {
            if (shadowQualityDropdown != null)  shadowQualityDropdown.SetValueWithoutNotify((int)GraphicsQualityManager.CurrentShadowQuality);
            if (textureQualityDropdown != null) textureQualityDropdown.SetValueWithoutNotify(GraphicsQualityManager.CurrentTextureQuality);
            if (anisotropicDropdown != null)    anisotropicDropdown.SetValueWithoutNotify((int)GraphicsQualityManager.CurrentAniso);
            if (lodDetailDropdown != null)      lodDetailDropdown.SetValueWithoutNotify((int)GraphicsQualityManager.CurrentLODDetail);
            if (antiAliasingDropdown != null)   antiAliasingDropdown.SetValueWithoutNotify((int)GraphicsQualityManager.CurrentAntiAliasing);
        }

        public void SyncPresetDropdownToCustom(TMP_Dropdown graphicsPresetDropdown)
        {
            if (graphicsPresetDropdown != null)
                graphicsPresetDropdown.SetValueWithoutNotify((int)GraphicsPreset.Custom);
        }

        public void UpdateGraphicsInfoCard(TextMeshProUGUI infoText)
        {
            if (infoText == null) return;

            int targetFPS = (int)FrameRateManager.CurrentCap;
            string fpsStr = targetFPS == -1 ? "Unlimited" : $"{targetFPS} FPS";
            bool vsyncOn = QualitySettings.vSyncCount > 0;
            string presetStr = GraphicsQualityManager.CurrentPreset.ToString();
            string displayModeStr = Screen.fullScreenMode == FullScreenMode.Windowed
                ? "Windowed"
                : (Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen ? "Full Screen" : "Full Screen (No Frame)");
            string texStr = GraphicsQualityManager.CurrentTextureQuality == 0 ? "Full" : (GraphicsQualityManager.CurrentTextureQuality == 1 ? "Half" : "Quarter");

            infoText.text = "<b>GRAPHIC PROFILES & CURRENT DISPLAY:</b>\n" +
                            $"• <b>FPS:</b> <color=#00FFCC>{fpsStr}</color> | <b>V-Sync:</b> <color={(vsyncOn ? "#00FFCC>ON" : "#FFCC00>OFF")}</color> | <b>Preset:</b> <color=#00FFCC>{presetStr}</color>\n" +
                            $"• <b>Display:</b> {Screen.width}x{Screen.height} @ {Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value)}Hz ({displayModeStr})\n" +
                            $"• <b>Details:</b> Scale: {GraphicsQualityManager.CurrentRenderScalePercent:F0}% | Shadow: {QualitySettings.shadowDistance}m ({QualitySettings.shadowCascades} cascades) | Tex: {texStr} | LOD: {QualitySettings.lodBias:F1}x | AA: {GraphicsQualityManager.CurrentAntiAliasing}";
        }

        private void HandleVSyncChanged(bool isOn)
        {
            PlayerPrefs.SetInt(FrameRateManager.PREF_VSYNC, isOn ? 1 : 0);
            FrameRateManager.ApplySettings(FrameRateManager.CurrentCap, isOn);
            _updateToggleVisual?.Invoke(toggleVSync, isOn);
            UpdateGraphicsInfoCard();
        }

        private void HandleShowFPSChanged(bool isOn)
        {
            PlayerPrefs.SetInt(PREF_SHOW_FPS, isOn ? 1 : 0);
            _updateToggleVisual?.Invoke(toggleShowFPS, isOn);
            if (FPSCounter.Instance != null)
                FPSCounter.Instance.SetVisibility(isOn);
        }

        private void HandleFPSCapChanged(int index)
        {
            if (index < 0 || index >= FpsCapValues.Length) return;

            FrameRateCap cap = FrameRateManager.ParseCap(FpsCapValues[index]);
            bool currentVSync = PlayerPrefs.GetInt(FrameRateManager.PREF_VSYNC, 0) == 1;
            FrameRateManager.ApplySettings(cap, currentVSync);
            UpdateGraphicsInfoCard();
        }

        private void HandleGraphicsPresetChanged(int index)
        {
            GraphicsQualityManager.ApplyPreset((GraphicsPreset)Mathf.Clamp(index, 0, 5));
            SyncQualityDropdownsWithCurrent(dropdownShadowQuality, dropdownTextureQuality, dropdownAnisotropic, dropdownLODDetail, dropdownAntiAliasing);
            UpdateGraphicsInfoCard();
        }

        private void HandleShadowQualityChanged(int index)
        {
            ShadowQualityLevel level = (ShadowQualityLevel)Mathf.Clamp(index, 0, 2);
            float dist = level == ShadowQualityLevel.Low ? 20f : (level == ShadowQualityLevel.Medium ? 35f : 60f);
            GraphicsQualityManager.ApplyCustomSettings(dist, level, GraphicsQualityManager.CurrentTextureQuality, QualitySettings.lodBias, QualitySettings.anisotropicFiltering, GraphicsQualityManager.CurrentAntiAliasing);
            SyncPresetDropdownToCustom(dropdownGraphicsPreset);
            UpdateGraphicsInfoCard();
        }

        private void HandleTextureQualityChanged(int index)
        {
            int mip = Mathf.Clamp(index, 0, 2);
            GraphicsQualityManager.ApplyCustomSettings(QualitySettings.shadowDistance, GraphicsQualityManager.CurrentShadowQuality, mip, QualitySettings.lodBias, QualitySettings.anisotropicFiltering, GraphicsQualityManager.CurrentAntiAliasing);
            SyncPresetDropdownToCustom(dropdownGraphicsPreset);
            UpdateGraphicsInfoCard();
        }

        private void HandleAnisoChanged(int index)
        {
            AnisotropicFiltering aniso = (AnisotropicFiltering)Mathf.Clamp(index, 0, 2);
            GraphicsQualityManager.ApplyCustomSettings(QualitySettings.shadowDistance, GraphicsQualityManager.CurrentShadowQuality, GraphicsQualityManager.CurrentTextureQuality, QualitySettings.lodBias, aniso, GraphicsQualityManager.CurrentAntiAliasing);
            SyncPresetDropdownToCustom(dropdownGraphicsPreset);
            UpdateGraphicsInfoCard();
        }

        private void HandleLODDetailChanged(int index)
        {
            float lod = index == 0 ? 0.6f : (index == 1 ? 1.0f : 1.5f);
            GraphicsQualityManager.ApplyCustomSettings(QualitySettings.shadowDistance, GraphicsQualityManager.CurrentShadowQuality, GraphicsQualityManager.CurrentTextureQuality, lod, QualitySettings.anisotropicFiltering, GraphicsQualityManager.CurrentAntiAliasing);
            SyncPresetDropdownToCustom(dropdownGraphicsPreset);
            UpdateGraphicsInfoCard();
        }

        private void HandleAntiAliasingChanged(int index)
        {
            AntiAliasingMode aa = (AntiAliasingMode)Mathf.Clamp(index, 0, 3);
            GraphicsQualityManager.ApplyCustomSettings(QualitySettings.shadowDistance, GraphicsQualityManager.CurrentShadowQuality, GraphicsQualityManager.CurrentTextureQuality, QualitySettings.lodBias, QualitySettings.anisotropicFiltering, aa);
            SyncPresetDropdownToCustom(dropdownGraphicsPreset);
            UpdateGraphicsInfoCard();
        }

        private static void PopulateGraphicsDropdowns(TMP_Dropdown fpsCapDropdown,
                                                      TMP_Dropdown graphicsPresetDropdown,
                                                      TMP_Dropdown shadowQualityDropdown,
                                                      TMP_Dropdown textureQualityDropdown,
                                                      TMP_Dropdown anisotropicDropdown,
                                                      TMP_Dropdown lodDetailDropdown,
                                                      TMP_Dropdown antiAliasingDropdown)
        {
            int fpsIndex = Array.IndexOf(FpsCapValues, (int)FrameRateManager.CurrentCap);
            PopulateDropdown(fpsCapDropdown, FpsCapLabels, fpsIndex < 0 ? 0 : fpsIndex);
            PopulateDropdown(graphicsPresetDropdown, PresetLabels, (int)GraphicsQualityManager.CurrentPreset);
            PopulateDropdown(shadowQualityDropdown, ShadowQualityLabels, (int)GraphicsQualityManager.CurrentShadowQuality);
            PopulateDropdown(textureQualityDropdown, TextureQualityLabels, GraphicsQualityManager.CurrentTextureQuality);
            PopulateDropdown(anisotropicDropdown, AnisoLabels, (int)GraphicsQualityManager.CurrentAniso);
            PopulateDropdown(lodDetailDropdown, LodDetailLabels, (int)GraphicsQualityManager.CurrentLODDetail);
            PopulateDropdown(antiAliasingDropdown, AaLabels, (int)GraphicsQualityManager.CurrentAntiAliasing);
        }

        private static void PopulateDropdown(TMP_Dropdown dropdown, string[] labels, int value)
        {
            if (dropdown == null) return;
            dropdown.ClearOptions();
            dropdown.AddOptions(new List<string>(labels));
            dropdown.SetValueWithoutNotify(value);
        }
    }
}
