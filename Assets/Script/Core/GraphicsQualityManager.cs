using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

namespace OUTBREAK.Core
{
    public enum GraphicsPreset
    {
        VeryLow = 0,
        Low = 1,
        Medium = 2,
        High = 3,
        VeryHigh = 4,
        Custom = 5
    }

    public enum ShadowQualityLevel
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    public enum LODDetailLevel
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    public enum AntiAliasingMode
    {
        None = 0,
        FXAA = 1,
        TAA = 2,
        SMAA = 3
    }

    public static class GraphicsQualityManager
    {
        public const string PREF_GRAPHICS_PRESET = "Settings_GraphicsPreset";
        public const string PREF_SHADOW_QUALITY  = "Settings_ShadowQuality";
        public const string PREF_SHADOW_DISTANCE = "Settings_ShadowDistance";
        public const string PREF_TEXTURE_QUALITY = "Settings_TextureQuality";
        public const string PREF_LOD_BIAS        = "Settings_LODBias";
        public const string PREF_ANISO_FILTERING = "Settings_AnisoFiltering";
        public const string PREF_ANTI_ALIASING   = "Settings_AntiAliasing";

        public const GraphicsPreset DEFAULT_PRESET = GraphicsPreset.Medium;

        public static GraphicsPreset CurrentPreset { get; private set; } = DEFAULT_PRESET;
        public static ShadowQualityLevel CurrentShadowQuality { get; private set; } = ShadowQualityLevel.Medium;
        public static int CurrentTextureQuality { get; private set; } = 0;
        public static AnisotropicFiltering CurrentAniso { get; private set; } = AnisotropicFiltering.Enable;
        public static LODDetailLevel CurrentLODDetail { get; private set; } = LODDetailLevel.Medium;
        public static AntiAliasingMode CurrentAntiAliasing { get; private set; } = AntiAliasingMode.FXAA;
        public static float CurrentRenderScalePercent { get; private set; } = 100f;

        private static bool _sceneHookRegistered;
        private static bool _dynamicResScalerRegistered;
        private static readonly Dictionary<int, float> _originalFarClipPlanes = new Dictionary<int, float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeGraphicsQuality()
        {
            if (!_sceneHookRegistered)
            {
                SceneManager.sceneLoaded += OnSceneLoaded;
                _sceneHookRegistered = true;
            }
            EnsureDynamicResScalerRegistered();
            ApplySettingsFromPrefs();
        }

        private static void EnsureDynamicResScalerRegistered()
        {
            if (_dynamicResScalerRegistered) return;
            DynamicResolutionHandler.SetDynamicResScaler(
                () => CurrentRenderScalePercent,
                DynamicResScalePolicyType.ReturnsPercentage);
            _dynamicResScalerRegistered = true;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ApplyHDRPVisualsToScene();
        }

        public static void ApplySettingsFromPrefs()
        {
            if (!PlayerPrefs.HasKey(PREF_GRAPHICS_PRESET))
            {
                ApplyPreset(DEFAULT_PRESET, savePrefs: false);
                return;
            }

            int rawPreset = PlayerPrefs.GetInt(PREF_GRAPHICS_PRESET, (int)DEFAULT_PRESET);
            GraphicsPreset preset = NormalizePreset(rawPreset);
            CurrentPreset = preset;

            if (preset == GraphicsPreset.Custom)
            {
                float shadowDist = PlayerPrefs.GetFloat(PREF_SHADOW_DISTANCE, 25f);
                int shadowQual = PlayerPrefs.GetInt(PREF_SHADOW_QUALITY, (int)ShadowQualityLevel.Low);
                int texQuality = PlayerPrefs.GetInt(PREF_TEXTURE_QUALITY, 1);
                float lodBias = PlayerPrefs.GetFloat(PREF_LOD_BIAS, 0.75f);
                int aniso = PlayerPrefs.GetInt(PREF_ANISO_FILTERING, (int)AnisotropicFiltering.Disable);
                int aa = PlayerPrefs.GetInt(PREF_ANTI_ALIASING, (int)AntiAliasingMode.None);

                ApplyCustomSettings(shadowDist, (ShadowQualityLevel)shadowQual, texQuality, lodBias, (AnisotropicFiltering)aniso, (AntiAliasingMode)aa, savePrefs: false);
            }
            else
            {
                ApplyPreset(preset, savePrefs: false);
            }
        }

        private static GraphicsPreset NormalizePreset(int rawVal)
        {
            return rawVal >= 0 && rawVal <= 5 ? (GraphicsPreset)rawVal : DEFAULT_PRESET;
        }

        public static void ApplyPreset(GraphicsPreset preset, bool savePrefs = true)
        {
            EnsureDynamicResScalerRegistered();
            CurrentPreset = preset;
            ApplyQualityLevelForPreset(preset);

            switch (preset)
            {
                case GraphicsPreset.VeryLow:
                    CurrentShadowQuality = ShadowQualityLevel.Low;
                    QualitySettings.shadowDistance = 15f;
                    QualitySettings.shadowCascades = 1;
                    CurrentTextureQuality = 2;
                    QualitySettings.globalTextureMipmapLimit = 2;
                    CurrentLODDetail = LODDetailLevel.Low;
                    QualitySettings.lodBias = 0.6f;
                    CurrentAniso = AnisotropicFiltering.Disable;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                    CurrentAntiAliasing = AntiAliasingMode.None;
                    CurrentRenderScalePercent = 65f;
                    break;

                case GraphicsPreset.Low:
                    CurrentShadowQuality = ShadowQualityLevel.Low;
                    QualitySettings.shadowDistance = 25f;
                    QualitySettings.shadowCascades = 1;
                    CurrentTextureQuality = 1;
                    QualitySettings.globalTextureMipmapLimit = 1;
                    CurrentLODDetail = LODDetailLevel.Low;
                    QualitySettings.lodBias = 0.75f;
                    CurrentAniso = AnisotropicFiltering.Disable;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                    CurrentAntiAliasing = AntiAliasingMode.None;
                    CurrentRenderScalePercent = 80f;
                    break;

                case GraphicsPreset.Medium:
                    CurrentShadowQuality = ShadowQualityLevel.Medium;
                    QualitySettings.shadowDistance = 40f;
                    QualitySettings.shadowCascades = 2;
                    CurrentTextureQuality = 0;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    CurrentLODDetail = LODDetailLevel.Medium;
                    QualitySettings.lodBias = 1.0f;
                    CurrentAniso = AnisotropicFiltering.Enable;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
                    CurrentAntiAliasing = AntiAliasingMode.FXAA;
                    CurrentRenderScalePercent = 100f;
                    break;

                case GraphicsPreset.High:
                    CurrentShadowQuality = ShadowQualityLevel.High;
                    QualitySettings.shadowDistance = 65f;
                    QualitySettings.shadowCascades = 4;
                    CurrentTextureQuality = 0;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    CurrentLODDetail = LODDetailLevel.High;
                    QualitySettings.lodBias = 1.5f;
                    CurrentAniso = AnisotropicFiltering.ForceEnable;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                    CurrentAntiAliasing = AntiAliasingMode.TAA;
                    CurrentRenderScalePercent = 100f;
                    break;

                case GraphicsPreset.VeryHigh:
                    CurrentShadowQuality = ShadowQualityLevel.High;
                    QualitySettings.shadowDistance = 90f;
                    QualitySettings.shadowCascades = 4;
                    CurrentTextureQuality = 0;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    CurrentLODDetail = LODDetailLevel.High;
                    QualitySettings.lodBias = 1.8f;
                    CurrentAniso = AnisotropicFiltering.ForceEnable;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                    CurrentAntiAliasing = AntiAliasingMode.SMAA;
                    CurrentRenderScalePercent = 100f;
                    break;

                case GraphicsPreset.Custom:
                    break;
            }

            ApplyHDRPVisualsToScene();

            if (savePrefs && preset != GraphicsPreset.Custom)
            {
                SaveCurrentPrefs(preset);
            }
        }

        public static void ApplyCustomSettings(float shadowDistance, ShadowQualityLevel shadowQuality, int textureQuality, float lodBias, AnisotropicFiltering aniso, AntiAliasingMode aa, bool savePrefs = true)
        {
            EnsureDynamicResScalerRegistered();
            CurrentPreset = GraphicsPreset.Custom;
            CurrentShadowQuality = shadowQuality;
            CurrentTextureQuality = Mathf.Clamp(textureQuality, 0, 2);
            CurrentAniso = aniso;
            CurrentAntiAliasing = aa;

            ApplyQualityLevelForShadowQuality(shadowQuality);

            QualitySettings.shadowDistance = Mathf.Clamp(shadowDistance, 10f, 120f);
            QualitySettings.shadowCascades = shadowQuality switch
            {
                ShadowQualityLevel.Low    => 1,
                ShadowQualityLevel.Medium => 2,
                _                         => 4
            };

            QualitySettings.globalTextureMipmapLimit = CurrentTextureQuality;
            QualitySettings.lodBias = Mathf.Clamp(lodBias, 0.5f, 2.0f);
            if (QualitySettings.lodBias < 0.8f) CurrentLODDetail = LODDetailLevel.Low;
            else if (QualitySettings.lodBias < 1.3f) CurrentLODDetail = LODDetailLevel.Medium;
            else CurrentLODDetail = LODDetailLevel.High;

            QualitySettings.anisotropicFiltering = aniso;

            if (shadowQuality == ShadowQualityLevel.Low && CurrentTextureQuality >= 2)
                CurrentRenderScalePercent = 75f;
            else if (shadowQuality == ShadowQualityLevel.Low && CurrentTextureQuality >= 1)
                CurrentRenderScalePercent = 85f;
            else
                CurrentRenderScalePercent = 100f;

            ApplyHDRPVisualsToScene();

            if (savePrefs)
            {
                SaveCurrentPrefs(GraphicsPreset.Custom);
            }
        }

        private static void ApplyQualityLevelForShadowQuality(ShadowQualityLevel shadowQuality)
        {
            if (QualitySettings.names == null || QualitySettings.names.Length == 0)
                return;

            int targetLevel = shadowQuality switch
            {
                ShadowQualityLevel.Low => 0,
                ShadowQualityLevel.Medium => 1,
                _ => 2
            };

            targetLevel = Mathf.Clamp(targetLevel, 0, QualitySettings.names.Length - 1);
            if (QualitySettings.GetQualityLevel() != targetLevel)
                QualitySettings.SetQualityLevel(targetLevel, applyExpensiveChanges: true);
        }

        private static void ApplyQualityLevelForPreset(GraphicsPreset preset)
        {
            if (preset == GraphicsPreset.Custom || QualitySettings.names == null || QualitySettings.names.Length == 0)
                return;

            int targetLevel = preset switch
            {
                GraphicsPreset.VeryLow or GraphicsPreset.Low => 0,
                GraphicsPreset.Medium => 1,
                _ => 2
            };

            targetLevel = Mathf.Clamp(targetLevel, 0, QualitySettings.names.Length - 1);
            if (QualitySettings.GetQualityLevel() != targetLevel)
                QualitySettings.SetQualityLevel(targetLevel, applyExpensiveChanges: true);
        }

        private static void SaveCurrentPrefs(GraphicsPreset preset)
        {
            PlayerPrefs.SetInt(PREF_GRAPHICS_PRESET, (int)preset);
            PlayerPrefs.SetInt(PREF_SHADOW_QUALITY, (int)CurrentShadowQuality);
            PlayerPrefs.SetFloat(PREF_SHADOW_DISTANCE, QualitySettings.shadowDistance);
            PlayerPrefs.SetInt(PREF_TEXTURE_QUALITY, QualitySettings.globalTextureMipmapLimit);
            PlayerPrefs.SetFloat(PREF_LOD_BIAS, QualitySettings.lodBias);
            PlayerPrefs.SetInt(PREF_ANISO_FILTERING, (int)QualitySettings.anisotropicFiltering);
            PlayerPrefs.SetInt(PREF_ANTI_ALIASING, (int)CurrentAntiAliasing);
        }

        public static void ApplyHDRPVisualsToScene()
        {
            ApplyAntiAliasingToCameras(CurrentAntiAliasing);
            ApplyCameraFrameSettings();
            ApplyVolumeShadowSettings();
        }

        private static void ApplyCameraFrameSettings()
        {
            bool isCustom = CurrentPreset == GraphicsPreset.Custom;
            bool enableSSAO = isCustom
                ? CurrentShadowQuality >= ShadowQualityLevel.Medium
                : CurrentPreset >= GraphicsPreset.Medium;
            bool enableSSR = isCustom
                ? (CurrentShadowQuality >= ShadowQualityLevel.Medium && CurrentLODDetail >= LODDetailLevel.Medium)
                : CurrentPreset >= GraphicsPreset.Medium;
            bool enableContactShadows = isCustom
                ? CurrentShadowQuality >= ShadowQualityLevel.High
                : CurrentPreset >= GraphicsPreset.High;
            bool enableBloom = isCustom
                ? (CurrentShadowQuality >= ShadowQualityLevel.Medium || CurrentLODDetail >= LODDetailLevel.Medium)
                : CurrentPreset >= GraphicsPreset.Low;

            bool allowDynamicRes = CurrentRenderScalePercent < 99.5f;
            float maxFarClip = GetMaxFarClipForCurrentSettings();
            int uiLayerMask = LayerMask.GetMask("UI");

            var cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var cam in cameras)
            {
                if (cam == null) continue;
                var hdData = cam.GetComponent<HDAdditionalCameraData>();
                if (hdData == null) continue;

                hdData.customRenderingSettings = true;

                hdData.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.SSAO] = true;
                hdData.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.SSAO, enableSSAO);

                hdData.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.SSR] = true;
                hdData.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.SSR, enableSSR);

                hdData.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.ContactShadows] = true;
                hdData.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.ContactShadows, enableContactShadows);

                hdData.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.Bloom] = true;
                hdData.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.Bloom, enableBloom);

                bool isUiOnlyCamera = uiLayerMask != 0 && (cam.cullingMask & ~uiLayerMask) == 0;
                if (isUiOnlyCamera || cam.targetTexture != null)
                    continue;

                hdData.allowDynamicResolution = allowDynamicRes;

                int camId = cam.GetInstanceID();
                if (!_originalFarClipPlanes.TryGetValue(camId, out float originalFarClip))
                {
                    originalFarClip = cam.farClipPlane;
                    _originalFarClipPlanes[camId] = originalFarClip;
                }

                float targetFarClip = float.IsPositiveInfinity(maxFarClip)
                    ? originalFarClip
                    : Mathf.Min(originalFarClip, maxFarClip);

                if (!Mathf.Approximately(cam.farClipPlane, targetFarClip))
                    cam.farClipPlane = targetFarClip;
            }
        }

        private static float GetMaxFarClipForCurrentSettings()
        {
            return CurrentPreset switch
            {
                GraphicsPreset.VeryLow => 180f,
                GraphicsPreset.Low => 250f,
                GraphicsPreset.Medium => 400f,
                GraphicsPreset.Custom => CurrentLODDetail switch
                {
                    LODDetailLevel.Low => 250f,
                    LODDetailLevel.Medium => 400f,
                    _ => float.PositiveInfinity
                },
                _ => float.PositiveInfinity
            };
        }

        private static void ApplyVolumeShadowSettings()
        {
            var volumes = Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var volume in volumes)
            {
                if (volume == null || volume.profile == null) continue;
                if (volume.profile.TryGet<HDShadowSettings>(out var shadowSettings))
                {
                    shadowSettings.maxShadowDistance.overrideState = true;
                    shadowSettings.maxShadowDistance.value = QualitySettings.shadowDistance;
                    shadowSettings.cascadeShadowSplitCount.overrideState = true;
                    shadowSettings.cascadeShadowSplitCount.value = Mathf.Clamp(QualitySettings.shadowCascades, 1, 4);
                }
            }
        }

        public static void ApplyAntiAliasingToCameras(AntiAliasingMode aa)
        {
            CurrentAntiAliasing = aa;
            var cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var cam in cameras)
            {
                if (cam == null) continue;
                var hdData = cam.GetComponent<HDAdditionalCameraData>();
                if (hdData != null)
                {
                    hdData.antialiasing = aa switch
                    {
                        AntiAliasingMode.FXAA => HDAdditionalCameraData.AntialiasingMode.FastApproximateAntialiasing,
                        AntiAliasingMode.TAA  => HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing,
                        AntiAliasingMode.SMAA => HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing,
                        _                     => HDAdditionalCameraData.AntialiasingMode.None
                    };
                }
            }
        }
    }
}
