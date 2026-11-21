using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Outbreak.EditorTools
{
    public static class MapBioLightingSetup
    {
        private const int DefaultMaxShadowRequests = 32;
        private const float DefaultShadowFadeDistance = 20f;

        [MenuItem("Tools/OUTBREAK/Lighting/1. Revert All RoomLights to Baked (Safe Restore)")]
        public static void RevertRoomLightsToBaked()
        {
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int reverted = 0;

            foreach (Light light in lights)
            {
                if (!light.gameObject.name.StartsWith("LAB3_RoomLight_"))
                    continue;

                Undo.RecordObject(light, "Revert RoomLight to Baked");
                light.lightmapBakeType = LightmapBakeType.Baked;
                light.shadows = LightShadows.None;
                SetHdrpShadow(light, false, null);
                EditorUtility.SetDirty(light);
                reverted++;
            }

            if (reverted > 0)
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Debug.Log($"[MapBioLightingSetup] Reverted {reverted} LAB3_RoomLight_* lights to Baked (Shadows=None). Intensities/colors/ranges untouched.");
            PrintShadowBudgetReport();
        }

        [MenuItem("Tools/OUTBREAK/Lighting/2. Optimize Shadow Budget (Safe Mixed Setup)")]
        public static void OptimizeShadowBudget()
        {
            // 1. Enforce Distance Shadowmask + Shadowmask bake mode
            QualitySettings.shadowmaskMode = ShadowmaskMode.DistanceShadowmask;

            if (Lightmapping.lightingSettings != null)
            {
                Undo.RecordObject(Lightmapping.lightingSettings, "Set Shadowmask Mixed Bake Mode");
                Lightmapping.lightingSettings.bakedGI = true;
                Lightmapping.lightingSettings.mixedBakeMode = MixedLightingMode.Shadowmask;
                EditorUtility.SetDirty(Lightmapping.lightingSettings);
            }
            else
            {
                Debug.LogWarning("[MapBioLightingSetup] No LightingSettings assigned. Assign Assets/Shaders/Light/Hub.lighting in Window > Rendering > Lighting.");
            }

            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int roomLightsBaked = 0;
            int keyLightsOptimized = 0;

            foreach (Light light in lights)
            {
                // Keep all LAB3_RoomLight_* as Baked + No Shadows to preserve baked look & 0 runtime shadow cost
                if (light.gameObject.name.StartsWith("LAB3_RoomLight_"))
                {
                    if (light.lightmapBakeType != LightmapBakeType.Baked || light.shadows != LightShadows.None)
                    {
                        Undo.RecordObject(light, "Keep RoomLight Baked");
                        light.lightmapBakeType = LightmapBakeType.Baked;
                        light.shadows = LightShadows.None;
                        SetHdrpShadow(light, false, null);
                        EditorUtility.SetDirty(light);
                    }
                    roomLightsBaked++;
                    continue;
                }

                // For existing shadow-casting key lights (e.g., the 5 'Area Light' Point lights):
                // Convert Realtime -> Mixed (so static shadows bake into Shadowmask) and tighten shadow fade distance.
                // Never modify intensity, color, or range so map brightness is preserved.
                if (light.enabled && light.gameObject.activeInHierarchy && light.shadows != LightShadows.None)
                {
                    if (light.type == LightType.Point || light.type == LightType.Spot || light.type == LightType.Directional)
                    {
                        Undo.RecordObject(light, "Optimize Key Light to Mixed");
                        if (light.lightmapBakeType == LightmapBakeType.Realtime)
                            light.lightmapBakeType = LightmapBakeType.Mixed;

                        SetHdrpShadow(light, true, DefaultShadowFadeDistance);
                        EditorUtility.SetDirty(light);
                        keyLightsOptimized++;
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Debug.Log(
                $"[MapBioLightingSetup] Optimized lighting safely:\n" +
                $"- Kept {roomLightsBaked} LAB3_RoomLight_* lights as Baked (0 runtime shadow requests, baked brightness preserved).\n" +
                $"- Optimized {keyLightsOptimized} existing shadow-casting key lights to Mixed with shadowFadeDistance={DefaultShadowFadeDistance}m.\n" +
                "Next: Save scene (Ctrl+S) and click 'Generate Lighting' in Window > Rendering > Lighting."
            );

            PrintShadowBudgetReport();
        }

        [MenuItem("Tools/OUTBREAK/Lighting/3. Promote Selected Light(s) to Mixed Shadow Caster")]
        public static void PromoteSelectedLightsToMixed()
        {
            int promoted = 0;
            foreach (GameObject go in Selection.gameObjects)
            {
                foreach (Light light in go.GetComponentsInChildren<Light>(true))
                {
                    if (light.type == LightType.Rectangle || light.type == LightType.Disc)
                    {
                        Debug.LogWarning($"[MapBioLightingSetup] Skipped Area light '{light.name}' (keep Area lights Baked).");
                        continue;
                    }

                    Undo.RecordObject(light, "Promote Light to Mixed Shadow Caster");
                    light.lightmapBakeType = LightmapBakeType.Mixed;
                    light.shadows = LightShadows.Soft;
                    SetHdrpShadow(light, true, DefaultShadowFadeDistance);
                    EditorUtility.SetDirty(light);
                    promoted++;
                }
            }

            if (promoted > 0)
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Debug.Log($"[MapBioLightingSetup] Promoted {promoted} selected light(s) to Mixed + Shadows (fade={DefaultShadowFadeDistance}m).");
            PrintShadowBudgetReport();
        }

        [MenuItem("Tools/OUTBREAK/Lighting/4. Print Shadow Budget & Light Report")]
        public static void PrintShadowBudgetReport()
        {
            int maxRequests = GetHdrpMaxShadowRequests();
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            int totalRequests = 0;
            int bakedCount = 0;
            int mixedCount = 0;
            int realtimeCount = 0;
            StringBuilder casters = new StringBuilder();

            foreach (Light light in lights)
            {
                if (light.lightmapBakeType == LightmapBakeType.Baked) bakedCount++;
                else if (light.lightmapBakeType == LightmapBakeType.Mixed) mixedCount++;
                else realtimeCount++;

                if (!light.enabled || !light.gameObject.activeInHierarchy)
                    continue;

                if (light.lightmapBakeType == LightmapBakeType.Baked)
                    continue;

                if (light.shadows == LightShadows.None)
                    continue;

                int cost = GetShadowRequestCost(light.type);
                totalRequests += cost;
                casters.AppendLine($"  - {light.gameObject.name} | Type={light.type} | Mode={light.lightmapBakeType} | Range={light.range:F1} | Cost={cost} req");
            }

            string status = totalRequests <= maxRequests
                ? $"OK ({totalRequests} / {maxRequests} max shadow requests)"
                : $"OVER BUDGET ({totalRequests} / {maxRequests} max shadow requests — reduce Point shadow casters or convert to Spot!)";

            string msg =
                $"[Shadow Budget Report] {status}\n" +
                $"Scene Lights: {lights.Length} total (Baked={bakedCount}, Mixed={mixedCount}, Realtime={realtimeCount})\n" +
                $"Active Shadow Casters:\n{casters}";

            if (totalRequests > maxRequests)
                Debug.LogWarning(msg);
            else
                Debug.Log(msg);
        }

        [MenuItem("Tools/OUTBREAK/Lighting/5. Verify Non-Static Item Shadows")]
        public static void VerifyDynamicShadows()
        {
            MeshRenderer[] renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int staticCount = 0;
            int dynamicCount = 0;
            List<string> noCastList = new List<string>();
            List<string> noRecvList = new List<string>();

            foreach (MeshRenderer mr in renderers)
            {
                StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(mr.gameObject);
                bool isContributeGI = (flags & StaticEditorFlags.ContributeGI) != 0;

                if (isContributeGI)
                {
                    staticCount++;
                }
                else
                {
                    dynamicCount++;
                    if (mr.shadowCastingMode == ShadowCastingMode.Off)
                        noCastList.Add(mr.gameObject.name);
                    if (!mr.receiveShadows)
                        noRecvList.Add(mr.gameObject.name);
                }
            }

            Debug.Log(
                $"[MapBioLightingSetup] MeshRenderers: {staticCount} Static (ContributeGI), {dynamicCount} Non-Static.\n" +
                $"Non-Static with CastShadows=Off ({noCastList.Count}): {string.Join(", ", noCastList.GetRange(0, Mathf.Min(15, noCastList.Count)))}\n" +
                $"Non-Static with ReceiveShadows=Off ({noRecvList.Count}): {string.Join(", ", noRecvList.GetRange(0, Mathf.Min(15, noRecvList.Count)))}"
            );
        }

        [MenuItem("Tools/OUTBREAK/Lighting/6. Enable Shadows on Selected Non-Static Renderers")]
        public static void EnableShadowsOnSelected()
        {
            int updated = 0;
            foreach (GameObject go in Selection.gameObjects)
            {
                foreach (MeshRenderer mr in go.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Undo.RecordObject(mr, "Enable Shadows on Renderer");
                    mr.shadowCastingMode = ShadowCastingMode.On;
                    mr.receiveShadows = true;
                    EditorUtility.SetDirty(mr);
                    updated++;
                }
            }

            if (updated > 0)
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Debug.Log($"[MapBioLightingSetup] Enabled CastShadows & ReceiveShadows on {updated} MeshRenderer(s).");
        }

        [MenuItem("Tools/OUTBREAK/Lighting/7. Audit Lightmap UVs & Bake Settings")]
        public static void AuditLightmapUVsAndSettings()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("[Lightmap Seam & Bleed Audit]");

            if (Lightmapping.lightingSettings != null)
            {
                LightingSettings ls = Lightmapping.lightingSettings;
                sb.AppendLine($"LightingSettings ({ls.name}): MaxSize={ls.lightmapMaxSize}, Resolution={ls.lightmapResolution}, Padding={ls.lightmapPadding}, Compression={ls.lightmapCompression}");
            }
            else
            {
                sb.AppendLine("LightingSettings: NONE assigned!");
            }

            MeshRenderer[] renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            HashSet<string> modelPaths = new HashSet<string>();
            int staticCount = 0;
            int noStitchCount = 0;

            foreach (MeshRenderer mr in renderers)
            {
                if ((GameObjectUtility.GetStaticEditorFlags(mr.gameObject) & StaticEditorFlags.ContributeGI) == 0)
                    continue;

                staticCount++;
                if (!mr.stitchLightmapSeams)
                    noStitchCount++;

                MeshFilter mf = mr.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    string assetPath = AssetDatabase.GetAssetPath(mf.sharedMesh);
                    if (!string.IsNullOrEmpty(assetPath))
                        modelPaths.Add(assetPath);
                }
            }

            sb.AppendLine($"Static MeshRenderers: {staticCount} total, {noStitchCount} with StitchSeams=OFF");
            sb.AppendLine($"Static Model Assets ({modelPaths.Count}):");

            foreach (string path in modelPaths)
            {
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer != null)
                {
                    sb.AppendLine($"  - {path} | GenerateLightmapUVs={importer.generateSecondaryUV} | PackMargin={importer.secondaryUVPackMargin:F1}");
                }
            }

            Debug.Log(sb.ToString());
        }

        [MenuItem("Tools/OUTBREAK/Lighting/8. Fix Lightmap Seams & Bleed (UV Pack Margin + Padding + Stitch Seams)")]
        public static void FixLightmapSeamsAndBleed()
        {
            // 1. Optimize LightingSettings (Hub.lighting) for clean seams & no color bleed
            if (Lightmapping.lightingSettings != null)
            {
                LightingSettings ls = Lightmapping.lightingSettings;
                Undo.RecordObject(ls, "Optimize Lightmap Padding & Size");
                ls.lightmapPadding = Mathf.Max(ls.lightmapPadding, 4);
                ls.lightmapMaxSize = Mathf.Max(ls.lightmapMaxSize, 2048);
                ls.lightmapResolution = Mathf.Max(ls.lightmapResolution, 20f);
                ls.lightmapCompression = LightmapCompression.NormalQuality;
                EditorUtility.SetDirty(ls);
            }

            // 2. Enable Stitch Seams on all static MeshRenderers & collect ModelImporters
            MeshRenderer[] renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            HashSet<string> modelPaths = new HashSet<string>();
            int stitchEnabled = 0;

            foreach (MeshRenderer mr in renderers)
            {
                if ((GameObjectUtility.GetStaticEditorFlags(mr.gameObject) & StaticEditorFlags.ContributeGI) == 0)
                    continue;

                if (!mr.stitchLightmapSeams)
                {
                    Undo.RecordObject(mr, "Enable Stitch Lightmap Seams");
                    mr.stitchLightmapSeams = true;
                    EditorUtility.SetDirty(mr);
                    stitchEnabled++;
                }

                MeshFilter mf = mr.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    string assetPath = AssetDatabase.GetAssetPath(mf.sharedMesh);
                    if (!string.IsNullOrEmpty(assetPath))
                        modelPaths.Add(assetPath);
                }
            }

            // 3. Fix ModelImporter Generate Lightmap UVs & Pack Margin (safe sweet spot = 8)
            int reimportedModels = 0;
            foreach (string path in modelPaths)
            {
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                    continue;

                bool needsReimport = false;
                if (!importer.generateSecondaryUV)
                {
                    importer.generateSecondaryUV = true;
                    needsReimport = true;
                }
                if (Mathf.Abs(importer.secondaryUVPackMargin - 8f) > 0.01f)
                {
                    importer.secondaryUVPackMargin = 8f;
                    importer.secondaryUVHardAngle = 88f;
                    importer.secondaryUVAngleDistortion = 8f;
                    importer.secondaryUVAreaDistortion = 15f;
                    needsReimport = true;
                }

                if (needsReimport)
                {
                    Debug.Log($"[MapBioLightingSetup] Reimporting Lightmap UVs (PackMargin=8): {path}");
                    importer.SaveAndReimport();
                    reimportedModels++;
                }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Debug.Log(
                $"[MapBioLightingSetup] Fixed Lightmap Seams & Bleed:\n" +
                $"- Updated LightingSettings: Padding>=4, MaxSize>=2048, Resolution>=20, Compression=NormalQuality.\n" +
                $"- Enabled Stitch Lightmap Seams on {stitchEnabled} static MeshRenderer(s).\n" +
                $"- Enabled Generate Lightmap UVs & set Pack Margin=8 on {reimportedModels} static model asset(s).\n" +
                "Next: Save scene (Ctrl+S), clear baked data (Lighting > Clear Baked Data), and click 'Generate Lighting'."
            );
        }

        private static int GetShadowRequestCost(LightType type)
        {
            switch (type)
            {
                case LightType.Point: return 6;       // 6 cubemap faces in HDRP
                case LightType.Directional: return 4; // up to 4 cascades
                case LightType.Spot: return 1;
                default: return 1;
            }
        }

        private static int GetHdrpMaxShadowRequests()
        {
            RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;
            if (rp == null)
                return DefaultMaxShadowRequests;

            SerializedObject so = new SerializedObject(rp);
            SerializedProperty prop = so.FindProperty("m_RenderPipelineSettings.hdShadowInitParams.maxShadowRequests");
            return prop != null ? prop.intValue : DefaultMaxShadowRequests;
        }

        private static void SetHdrpShadow(Light light, bool enableShadow, float? fadeDistance)
        {
            Component hdLight = light.GetComponent("HDAdditionalLightData");
            if (hdLight == null)
                return;

            SerializedObject so = new SerializedObject(hdLight);
            bool changed = false;

            SerializedProperty shadowProp = so.FindProperty("m_UseShadow");
            if (shadowProp != null && shadowProp.boolValue != enableShadow)
            {
                shadowProp.boolValue = enableShadow;
                changed = true;
            }

            if (fadeDistance.HasValue)
            {
                SerializedProperty fadeProp = so.FindProperty("m_ShadowFadeDistance");
                if (fadeProp != null)
                {
                    fadeProp.floatValue = fadeDistance.Value;
                    changed = true;
                }
            }

            if (changed)
                so.ApplyModifiedProperties();
        }
    }
}
