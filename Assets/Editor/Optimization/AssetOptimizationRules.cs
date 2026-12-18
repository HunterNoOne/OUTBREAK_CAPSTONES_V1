using System;
using UnityEditor;
using UnityEngine;

namespace OUTBREAK.Editor.Optimization
{
    public readonly struct TextureOptimizationDecision
    {
        public int TargetMaxSize { get; }
        public TextureImporterCompression TargetCompression { get; }
        public bool EnableMipmaps { get; }
        public bool EnableStreamingMipmaps { get; }
        public bool DisableReadWrite { get; }

        public TextureOptimizationDecision(
            int targetMaxSize,
            TextureImporterCompression targetCompression,
            bool enableMipmaps,
            bool enableStreamingMipmaps,
            bool disableReadWrite)
        {
            TargetMaxSize = targetMaxSize;
            TargetCompression = targetCompression;
            EnableMipmaps = enableMipmaps;
            EnableStreamingMipmaps = enableStreamingMipmaps;
            DisableReadWrite = disableReadWrite;
        }
    }

    public readonly struct AudioOptimizationDecision
    {
        public AudioClipLoadType LoadType { get; }
        public AudioCompressionFormat CompressionFormat { get; }
        public float Quality { get; }
        public bool ForceToMono { get; }

        public AudioOptimizationDecision(
            AudioClipLoadType loadType,
            AudioCompressionFormat compressionFormat,
            float quality,
            bool forceToMono)
        {
            LoadType = loadType;
            CompressionFormat = compressionFormat;
            Quality = quality;
            ForceToMono = forceToMono;
        }
    }

    public static class AssetOptimizationRules
    {
        public static bool IsExcludedPath(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath) || !assetPath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                return true;

            return assetPath.StartsWith("Assets/Plugins/", StringComparison.OrdinalIgnoreCase)
                || assetPath.StartsWith("Assets/Firebase/", StringComparison.OrdinalIgnoreCase)
                || assetPath.StartsWith("Assets/Photon/", StringComparison.OrdinalIgnoreCase)
                || assetPath.StartsWith("Assets/TextMesh Pro/", StringComparison.OrdinalIgnoreCase)
                || assetPath.StartsWith("Assets/HDRPDefaultResources/", StringComparison.OrdinalIgnoreCase)
                || assetPath.StartsWith("Assets/Settings/", StringComparison.OrdinalIgnoreCase)
                || assetPath.StartsWith("Assets/Editor/", StringComparison.OrdinalIgnoreCase);
        }

        public static TextureOptimizationDecision EvaluateTexture(string assetPath, TextureImporter importer)
        {
            string lower = assetPath.ToLowerInvariant();
            bool isUiOrSprite = importer.textureType == TextureImporterType.Sprite
                || lower.Contains("/ui/")
                || lower.Contains("/icons/")
                || lower.Contains("icon");

            bool isLightmapOrEnv = importer.textureType == TextureImporterType.Lightmap
                || lower.EndsWith(".exr", StringComparison.Ordinal)
                || lower.EndsWith(".hdr", StringComparison.Ordinal)
                || lower.Contains("sky")
                || lower.Contains("terrain")
                || lower.Contains("environment");

            if (isUiOrSprite)
            {
                int uiMaxSize = lower.Contains("bg") || lower.Contains("background") || lower.Contains("splash") ? 1024 : 512;
                return new TextureOptimizationDecision(
                    Mathf.Min(importer.maxTextureSize, uiMaxSize),
                    TextureImporterCompression.Compressed,
                    enableMipmaps: false,
                    enableStreamingMipmaps: false,
                    disableReadWrite: !importer.isReadable);
            }

            if (isLightmapOrEnv)
            {
                return new TextureOptimizationDecision(
                    Mathf.Min(importer.maxTextureSize, 2048),
                    TextureImporterCompression.CompressedHQ,
                    enableMipmaps: importer.mipmapEnabled,
                    enableStreamingMipmaps: true,
                    disableReadWrite: true);
            }

            int propMaxSize = importer.textureType == TextureImporterType.NormalMap ? 1024 : 1024;
            return new TextureOptimizationDecision(
                Mathf.Min(importer.maxTextureSize, propMaxSize),
                TextureImporterCompression.Compressed,
                enableMipmaps: true,
                enableStreamingMipmaps: true,
                disableReadWrite: true);
        }

        public static AudioOptimizationDecision EvaluateAudio(string assetPath, float lengthSeconds)
        {
            string lower = assetPath.ToLowerInvariant();
            bool isMusic = lengthSeconds >= 10f
                || lower.Contains("music")
                || lower.Contains("bgm")
                || lower.Contains("theme")
                || lower.Contains("soundtrack");

            if (isMusic)
            {
                return new AudioOptimizationDecision(
                    AudioClipLoadType.Streaming,
                    AudioCompressionFormat.Vorbis,
                    0.70f,
                    forceToMono: false);
            }

            if (lengthSeconds >= 2f)
            {
                return new AudioOptimizationDecision(
                    AudioClipLoadType.CompressedInMemory,
                    AudioCompressionFormat.Vorbis,
                    0.70f,
                    forceToMono: false);
            }

            return new AudioOptimizationDecision(
                AudioClipLoadType.DecompressOnLoad,
                AudioCompressionFormat.Vorbis,
                0.75f,
                forceToMono: true);
        }

        public static bool ApplyTextureOptimization(string assetPath, bool dryRun)
        {
            if (IsExcludedPath(assetPath))
                return false;

            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
                return false;

            var decision = EvaluateTexture(assetPath, importer);
            bool changed = false;

            if (importer.maxTextureSize > decision.TargetMaxSize)
            {
                if (!dryRun) importer.maxTextureSize = decision.TargetMaxSize;
                changed = true;
            }

            if (importer.textureCompression != decision.TargetCompression)
            {
                if (!dryRun) importer.textureCompression = decision.TargetCompression;
                changed = true;
            }

            if (importer.mipmapEnabled != decision.EnableMipmaps)
            {
                if (!dryRun) importer.mipmapEnabled = decision.EnableMipmaps;
                changed = true;
            }

            if (decision.EnableMipmaps && importer.streamingMipmaps != decision.EnableStreamingMipmaps)
            {
                if (!dryRun) importer.streamingMipmaps = decision.EnableStreamingMipmaps;
                changed = true;
            }

            if (decision.DisableReadWrite && importer.isReadable)
            {
                if (!dryRun) importer.isReadable = false;
                changed = true;
            }

            if (changed && !dryRun)
                importer.SaveAndReimport();

            return changed;
        }

        public static bool ApplyAudioOptimization(string assetPath, bool dryRun)
        {
            if (IsExcludedPath(assetPath))
                return false;

            var importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            if (importer == null || clip == null)
                return false;

            var decision = EvaluateAudio(assetPath, clip.length);
            var settings = importer.defaultSampleSettings;
            bool changed = false;

            if (settings.loadType != decision.LoadType)
            {
                settings.loadType = decision.LoadType;
                changed = true;
            }

            if (settings.compressionFormat != decision.CompressionFormat)
            {
                settings.compressionFormat = decision.CompressionFormat;
                changed = true;
            }

            if (Mathf.Abs(settings.quality - decision.Quality) > 0.01f)
            {
                settings.quality = decision.Quality;
                changed = true;
            }

            if (importer.forceToMono != decision.ForceToMono)
            {
                if (!dryRun) importer.forceToMono = decision.ForceToMono;
                changed = true;
            }

            if (changed && !dryRun)
            {
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }

            return changed;
        }

        public static bool ApplyModelOptimization(string assetPath, bool dryRun)
        {
            if (IsExcludedPath(assetPath))
                return false;

            var importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (importer == null)
                return false;

            bool changed = false;

            if (importer.meshCompression < ModelImporterMeshCompression.Medium)
            {
                if (!dryRun) importer.meshCompression = ModelImporterMeshCompression.Medium;
                changed = true;
            }

            if (importer.isReadable)
            {
                if (!dryRun) importer.isReadable = false;
                changed = true;
            }

            if (!importer.optimizeMeshPolygons)
            {
                if (!dryRun) importer.optimizeMeshPolygons = true;
                changed = true;
            }

            if (!importer.optimizeMeshVertices)
            {
                if (!dryRun) importer.optimizeMeshVertices = true;
                changed = true;
            }

            if (importer.importCameras)
            {
                if (!dryRun) importer.importCameras = false;
                changed = true;
            }

            if (importer.importLights)
            {
                if (!dryRun) importer.importLights = false;
                changed = true;
            }

            if (changed && !dryRun)
                importer.SaveAndReimport();

            return changed;
        }
    }
}
