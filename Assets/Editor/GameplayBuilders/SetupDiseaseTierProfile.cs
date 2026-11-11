using UnityEditor;
using UnityEngine;
using OUTBREAK.Game;
using System.IO;

namespace OUTBREAK.Editor
{
    /// <summary>
    /// Tạo sẵn 1 asset DiseaseTierProfile mẫu với số liệu khởi điểm cho cả 4 loại bệnh —
    /// dùng làm điểm bắt đầu, chỉnh lại số liệu trực tiếp trong Inspector sau khi tạo.
    /// </summary>
    public static class SetupDiseaseTierProfile
    {
        private const string DefaultPath = "Assets/Prefab/CombatProfile/DefaultDiseaseTierProfile.asset";

        [MenuItem("Outbreak/Items & Crafting/Create Default Disease Profile")]
        public static void CreateDefaultProfile()
        {
            var profile = ScriptableObject.CreateInstance<DiseaseTierProfile>();

            profile.diseaseSets = new[]
            {
                BuildSet(DiseaseType.Weakness, new[]
                {
                    MakeTier(0f,  "Suy nhược nhẹ",  speed: 0.90f, knockback: 1.2f),
                    MakeTier(25f, "Suy nhược vừa",  speed: 0.85f, knockback: 1.5f, blocksSprint: true),
                    MakeTier(50f, "Suy nhược nặng", speed: 0.75f, knockback: 1.8f, blocksSprint: true),
                    MakeTier(75f, "Suy nhược nguy kịch", speed: 0.60f, knockback: 2.2f, blocksSprint: true, incapMult: 1.15f),
                }),

                BuildSet(DiseaseType.Paralysis, new[]
                {
                    MakeTier(0f,  "Tê liệt nhẹ",   speed: 0.75f, knockback: 1.0f, blocksSprint: true),
                    MakeTier(25f, "Tê liệt vừa",   speed: 0.60f, knockback: 1.1f, blocksSprint: true, blocksJump: true),
                    MakeTier(50f, "Tê liệt nặng",  speed: 0.45f, knockback: 1.2f, blocksSprint: true, blocksJump: true),
                    MakeTier(75f, "Tê liệt nguy kịch", speed: 0.30f, knockback: 1.3f, blocksSprint: true, blocksJump: true,
                        blocksCrawl: true, incapMult: 0.7f),
                }),

                BuildSet(DiseaseType.Bleeding, new[]
                {
                    MakeTier(0f,  "Chảy máu nhẹ",  speed: 0.95f, knockback: 1.0f, dot: 1f),
                    MakeTier(25f, "Chảy máu vừa",  speed: 0.90f, knockback: 1.1f, dot: 2f),
                    MakeTier(50f, "Chảy máu nặng", speed: 0.80f, knockback: 1.25f, dot: 3f, blocksSprint: true),
                    MakeTier(75f, "Chảy máu nguy kịch", speed: 0.65f, knockback: 1.4f, dot: 5f, blocksSprint: true,
                        incapMult: 0.85f),
                }),

                BuildSet(DiseaseType.Frenzy, new[]
                {
                    MakeTier(0f,  "Kích động nhẹ",  speed: 1.15f, knockback: 0.85f),
                    MakeTier(25f, "Kích động vừa",  speed: 1.25f, knockback: 0.75f),
                    MakeTier(50f, "Kích động nặng", speed: 1.30f, knockback: 0.65f),
                    MakeTier(75f, "Kích động cực độ", speed: 1.40f, knockback: 0.55f),
                }),
            };

            string dir = Path.GetDirectoryName(DefaultPath);
            if (!AssetDatabase.IsValidFolder(dir))
                Directory.CreateDirectory(dir);

            string path = AssetDatabase.GenerateUniqueAssetPath(DefaultPath);
            AssetDatabase.CreateAsset(profile, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = profile;
            EditorUtility.FocusProjectWindow();
            Debug.Log($"<color=green>Đã tạo DiseaseTierProfile mẫu tại {path}</color>. " +
                      "Gán icon cho từng tầng + kéo asset này vào field 'Tier Profile' trên PlayerState của Player prefab.");
        }

        private static DiseaseTierSet BuildSet(DiseaseType disease, StatusTier[] tiers)
        {
            return new DiseaseTierSet { disease = disease, tiers = tiers };
        }

        private static StatusTier MakeTier(
            float threshold, string name,
            float speed = 1f, float knockback = 1f, float dot = 0f,
            bool blocksSprint = false, bool blocksJump = false, bool blocksCrawl = false,
            float incapMult = 1f)
        {
            return new StatusTier
            {
                thresholdPercent = threshold,
                tierName = name,
                icon = null,
                speedMultiplier = speed,
                blocksSprint = blocksSprint,
                blocksJump = blocksJump,
                blocksCrawlWhenIncapacitated = blocksCrawl,
                knockbackReceivedMultiplier = knockback,
                damageOverTimePerSecond = dot,
                incapacitationTimeMultiplier = incapMult,
                vfxPrefab = null
            };
        }
    }
}
