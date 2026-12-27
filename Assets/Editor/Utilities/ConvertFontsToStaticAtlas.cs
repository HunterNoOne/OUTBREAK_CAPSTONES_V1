#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using TMPro;

namespace Outbreak.EditorTools
{
    /// <summary>
    /// Công cụ chuyển đổi TMP_FontAsset sang STATIC ATLAS (AtlasPopulationMode = 0)
    /// Triệt tiêu 100% lỗi font corruption:
    /// "The image data of Texture 'SVN-Avo_Bold_SDF Atlas' has an unexpected size (expected 1048576, got 1)"
    /// và ngăn chặn Unity tự ý ghi đè dữ liệu font thô vào file .asset khi chạy test game.
    /// </summary>
    public static class ConvertFontsToStaticAtlas
    {
        public const string FULL_VIETNAMESE_CHARACTERS =
            " !\"#$%&'()*+,-./0123456789:;<=>?@[\\]^_`{|}~" +
            "ABCDEFGHIJKLMNOPQRSTUVWXYZ" +
            "abcdefghijklmnopqrstuvwxyz" +
            "ÁÀẢÃẠĂẮẰẲẴẶÂẤẦẨẪẬ" +
            "áàảãạăắằẳẵặâấầẩẫậ" +
            "Đđ" +
            "ÉÈẺẼẸÊẾỀỂỄỆ" +
            "éèẻẽẹêếềểễệ" +
            "ÍÌỈĨỊ" +
            "íìỉĩị" +
            "ÓÒỎÕỌÔỐỒỔỖỘƠỚỜỞỠỢ" +
            "óòỏõọôốồổỗộơớờởỡợ" +
            "ÚÙỦŨỤƯỨỪỬỮỰ" +
            "úùủũụưứừửữự" +
            "ÝỲỶỸỴ" +
            "ýỳỷỹỵ" +
            "…–—•°²³±×÷©®™“”‘’";

        private const string SVN_AVO_SDF_PATH = "Assets/Fonts/SVN-Avo_Bold_SDF.asset";
        private const string NUNITO_SDF_PATH = "Assets/Fonts/Nunito-VariableFont_wght SDF.asset";
        private const string LUCKIEST_SDF_PATH = "Assets/Fonts/LuckiestGuy-Regular SDF.asset";
        private const string ROBOTO_SDF_PATH = "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset";
        private const string LIBERATION_SDF_PATH = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset";

        static ConvertFontsToStaticAtlas()
        {
            // Không tự động ép Static khi load để tránh lỗi ô vuông ký tự tiếng Việt
        }

        private static void AutoCheckAndConvert()
        {
            try
            {
                CheckAndConvertSingleFont(SVN_AVO_SDF_PATH);
                CheckAndConvertSingleFont(NUNITO_SDF_PATH);
                CheckAndConvertSingleFont(LUCKIEST_SDF_PATH);
                CheckAndConvertSingleFont(LIBERATION_SDF_PATH);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[OUTBREAK] Lỗi tự động kiểm tra font static: {ex.Message}");
            }
        }

        private static void CheckAndConvertSingleFont(string path)
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font != null && font.atlasPopulationMode != AtlasPopulationMode.Static)
            {
                Debug.Log($"<color=#FFD700>[OUTBREAK] Phát hiện {font.name} đang ở chế độ Dynamic, tự động chuyển sang Static Atlas...</color>");
                ConvertFontAssetToStatic(path);
            }
        }

        [MenuItem("Outbreak/Utilities/Fonts - Convert SVN-Avo Bold to Static Atlas", false, 1)]
        public static void ConvertAvoBoldToStatic()
        {
            ConvertFontAssetToStatic(SVN_AVO_SDF_PATH);
        }

        [MenuItem("Outbreak/Utilities/Fonts - Convert All Fonts to Static Atlas", false, 2)]
        public static void ConvertAllFontsToStatic()
        {
            ConvertFontAssetToStatic(SVN_AVO_SDF_PATH);
            ConvertFontAssetToStatic(NUNITO_SDF_PATH);
            ConvertFontAssetToStatic(LUCKIEST_SDF_PATH);
            ConvertFontAssetToStatic(ROBOTO_SDF_PATH);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=#00FFA3>[OUTBREAK] ĐÃ HOÀN TẤT CHUYỂN TOÀN BỘ FONT SANG STATIC ATLAS!</color>");
        }

        public static bool ConvertFontAssetToStatic(string assetPath)
        {
            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (fontAsset == null)
            {
                Debug.LogWarning($"[OUTBREAK] Không tìm thấy font asset tại: {assetPath}");
                return false;
            }

            Debug.Log($"[OUTBREAK] Đang chuẩn bị chuyển font '{fontAsset.name}' sang Static Atlas...");

            // 1. Tạm thời cho phép dynamic để TryAddCharacters có thể render bổ sung các ký tự tiếng Việt còn thiếu
            SerializedObject so = new SerializedObject(fontAsset);
            SerializedProperty popModeProp = so.FindProperty("m_AtlasPopulationMode");
            if (popModeProp != null)
            {
                popModeProp.intValue = 1; // Dynamic
                so.ApplyModifiedProperties();
            }

            try
            {
                if (!fontAsset.TryAddCharacters(FULL_VIETNAMESE_CHARACTERS, out string missing) && !string.IsNullOrEmpty(missing))
                    Debug.LogWarning($"[OUTBREAK] '{fontAsset.name}' thiếu glyph (cần fallback font): {missing}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[OUTBREAK] Ghi nhận khi thêm ký tự cho {fontAsset.name}: {ex.Message}");
            }

            // 2. Chuyển vĩnh viễn sang Static (AtlasPopulationMode = 0) và tắt ClearDynamicDataOnBuild
            so.Update();
            var clearProp = so.FindProperty("m_ClearDynamicDataOnBuild");
            if (clearProp != null) clearProp.boolValue = false;
            if (popModeProp != null)
            {
                popModeProp.intValue = 0; // 0 = Static
                so.ApplyModifiedProperties();
            }

            fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;

            // Đảm bảo các textures atlas không bị trôi cấu hình
            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    Texture2D tex = fontAsset.atlasTextures[i];
                    if (tex != null)
                    {
                        tex.filterMode = FilterMode.Bilinear;
                        tex.wrapMode = TextureWrapMode.Clamp;
                        EditorUtility.SetDirty(tex);
                    }
                }
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            Debug.Log($"<color=#00FFA3>[OUTBREAK] THÀNH CÔNG: Đã chuyển '{fontAsset.name}' sang STATIC ATLAS vĩnh viễn! File sẽ không bao giờ bị Unity tự ghi đè khi Play mode.</color>");
            return true;
        }
    }
}
#endif
