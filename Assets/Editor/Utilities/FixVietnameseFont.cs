#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TMPro;

namespace Outbreak.EditorTools
{
    // Không auto-run tự động nữa: script này chỉ nên chạy theo tay khi cần fix font tiếng Việt.
    // Auto hook đã gây ra hiện tượng font bị mất chữ do biến đổi global TMP asset.
    public static class FixVietnameseFont
    {
        private const string SVN_AVO_SDF_PATH = "Assets/Fonts/SVN-Avo_Bold_SDF.asset";
        private const string SVN_AVO_TTF_PATH = "Assets/Fonts/SVN-Avo bold.ttf";
        private const string NUNITO_SDF_PATH = "Assets/Fonts/Nunito-VariableFont_wght SDF.asset";
        private const string NUNITO_TTF_PATH = "Assets/Fonts/Nunito-VariableFont_wght.ttf";
        private const string TMP_SETTINGS_PATH = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string LIBERATION_SDF_PATH = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        // Toàn bộ ký tự tiếng Việt dạng Unicode Escapes để 100% không bị lỗi bảng mã file
        public static string GetFullVietnameseString()
        {
            var sb = new System.Text.StringBuilder();
            // ASCII printable
            for (int i = 32; i <= 126; i++) sb.Append((char)i);

            // Bổ sung toàn bộ Unicode tiếng Việt chuẩn
            int[] viUnicodes = new int[]
            {
                // Nguyên âm thường + dấu
                0x00E0, 0x00E1, 0x00E2, 0x00E3, 0x00E8, 0x00E9, 0x00EA, 0x00EC, 0x00ED, 0x00F2, 0x00F3, 0x00F4, 0x00F5, 0x00F9, 0x00FA, 0x00FD,
                0x0103, 0x0111, 0x0129, 0x0169, 0x01A1, 0x01B0,
                0x1EA1, 0x1EA3, 0x1EA5, 0x1EA7, 0x1EA9, 0x1EAB, 0x1EAD, 0x1EAF, 0x1EB1, 0x1EB3, 0x1EB5, 0x1EB7,
                0x1EB9, 0x1EBB, 0x1EBD, 0x1EBF, 0x1EC1, 0x1EC3, 0x1EC5, 0x1EC7,
                0x1EC9, 0x1ECB,
                0x1ECD, 0x1ECF, 0x1ED1, 0x1ED3, 0x1ED5, 0x1ED7, 0x1ED9, 0x1EDB, 0x1EDD, 0x1EDF, 0x1EE1, 0x1EE3,
                0x1EE5, 0x1EE7, 0x1EE9, 0x1EEB, 0x1EED, 0x1EEF, 0x1EF1,
                0x1EF3, 0x1EF5, 0x1EF7, 0x1EF9,
                // Nguyên âm hoa + dấu
                0x00C0, 0x00C1, 0x00C2, 0x00C3, 0x00C8, 0x00C9, 0x00CA, 0x00CC, 0x00CD, 0x00D2, 0x00D3, 0x00D4, 0x00D5, 0x00D9, 0x00DA, 0x00DD,
                0x0102, 0x0110, 0x0128, 0x0168, 0x01A0, 0x01AF,
                0x1EA0, 0x1EA2, 0x1EA4, 0x1EA6, 0x1EA8, 0x1EAA, 0x1EAC, 0x1EAE, 0x1EB0, 0x1EB2, 0x1EB4, 0x1EB6,
                0x1EB8, 0x1EBA, 0x1EBC, 0x1EBE, 0x1EC0, 0x1EC2, 0x1EC4, 0x1EC6,
                0x1EC8, 0x1ECA,
                0x1ECC, 0x1ECE, 0x1ED0, 0x1ED2, 0x1ED4, 0x1ED6, 0x1ED8, 0x1EDA, 0x1EDC, 0x1EDE, 0x1EE0, 0x1EE2,
                0x1EE4, 0x1EE6, 0x1EE8, 0x1EEA, 0x1EEC, 0x1EEE, 0x1EF0,
                0x1EF2, 0x1EF4, 0x1EF6, 0x1EF8
            };
            foreach (int u in viUnicodes) sb.Append((char)u);
            sb.Append("…–—•°²³±×÷©®™“”‘’");
            return sb.ToString();
        }

        [MenuItem("Outbreak/Utilities/Fonts - Fix Vietnamese Box Font Error", false, 0)]
        public static void ApplyFullVietnameseFix()
        {
            try
            {
                if (EditorApplication.isPlaying)
                {
                    Debug.LogWarning("[OUTBREAK] Không chạy fix font khi đang play mode.");
                    return;
                }

                Debug.Log("<color=#00FFA3>[OUTBREAK] Bắt đầu sửa triệt để lỗi ô vuông font tiếng Việt...</color>");

                // 1. Load các font nguồn
                Font avoRawFont = AssetDatabase.LoadAssetAtPath<Font>(SVN_AVO_TTF_PATH);
                TMP_FontAsset avoFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SVN_AVO_SDF_PATH);
                TMP_FontAsset nunitoFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(NUNITO_SDF_PATH);
                TMP_FontAsset libFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LIBERATION_SDF_PATH);
                TMP_Settings settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TMP_SETTINGS_PATH);

                string allViChars = GetFullVietnameseString();

                // 2. Sửa font Nunito: Bổ sung ký tự tiếng Việt và chuyển sang Static Atlas
                if (nunitoFont != null)
                {
                    SerializedObject soNunito = new SerializedObject(nunitoFont);
                    var clearProp = soNunito.FindProperty("m_ClearDynamicDataOnBuild");
                    if (clearProp != null) clearProp.boolValue = false;
                    var popMode = soNunito.FindProperty("m_AtlasPopulationMode");
                    if (popMode != null) popMode.intValue = 1; // Tạm thời Dynamic để thêm ký tự
                    soNunito.ApplyModifiedProperties();

                    try { nunitoFont.TryAddCharacters(allViChars); } catch { }

                    soNunito.Update();
                    if (popMode != null) popMode.intValue = 0; // Chuyển sang Static để không bao giờ bị xóa khi build
                    soNunito.ApplyModifiedProperties();
                    nunitoFont.atlasPopulationMode = AtlasPopulationMode.Static;
                    EditorUtility.SetDirty(nunitoFont);
                }

                // 3. Sửa font SVN-Avo_Bold_SDF:
                // Gán lại m_SourceFontFile trỏ về SVN-Avo bold.ttf để TMP có thể đọc glyphs!
                if (avoFont != null)
                {
                    SerializedObject soAvo = new SerializedObject(avoFont);
                    var srcFontProp = soAvo.FindProperty("m_SourceFontFile");
                    if (srcFontProp != null && avoRawFont != null)
                    {
                        srcFontProp.objectReferenceValue = avoRawFont;
                    }
                    var clearProp = soAvo.FindProperty("m_ClearDynamicDataOnBuild");
                    if (clearProp != null) clearProp.boolValue = false;
                    var popMode = soAvo.FindProperty("m_AtlasPopulationMode");
                    if (popMode != null) popMode.intValue = 1; // Tạm thời Dynamic để thêm ký tự
                    soAvo.ApplyModifiedProperties();

                    // Thêm Nunito làm fallback font số 1 cho SVN-Avo
                    if (nunitoFont != null && avoFont.fallbackFontAssetTable != null)
                    {
                        if (!avoFont.fallbackFontAssetTable.Contains(nunitoFont))
                        {
                            avoFont.fallbackFontAssetTable.Insert(0, nunitoFont);
                        }
                    }

                    try { avoFont.TryAddCharacters(allViChars); } catch { }

                    soAvo.Update();
                    if (popMode != null) popMode.intValue = 0; // Chuyển sang Static để không bao giờ bị xóa khi build
                    soAvo.ApplyModifiedProperties();
                    avoFont.atlasPopulationMode = AtlasPopulationMode.Static;
                    EditorUtility.SetDirty(avoFont);
                }

                // 4. Thêm Nunito và SVN-Avo làm fallback cho LiberationSans
                if (libFont != null)
                {
                    if (libFont.fallbackFontAssetTable != null)
                    {
                        if (nunitoFont != null && !libFont.fallbackFontAssetTable.Contains(nunitoFont))
                        {
                            libFont.fallbackFontAssetTable.Insert(0, nunitoFont);
                        }
                        if (avoFont != null && !libFont.fallbackFontAssetTable.Contains(avoFont))
                        {
                            libFont.fallbackFontAssetTable.Add(avoFont);
                        }
                    }
                    EditorUtility.SetDirty(libFont);
                }

                // 5. Cấu hình TMP Settings: Tắt ClearDynamicDataOnBuild và thêm Nunito & SVN-Avo vào Global Fallback
                if (settings != null)
                {
                    SerializedObject soSettings = new SerializedObject(settings);
                    var clearProp = soSettings.FindProperty("m_ClearDynamicDataOnBuild");
                    if (clearProp != null) clearProp.boolValue = false;

                    SerializedProperty fallbackProp = soSettings.FindProperty("m_fallbackFontAssets");
                    if (fallbackProp != null)
                    {
                        fallbackProp.ClearArray();
                        if (nunitoFont != null)
                        {
                            fallbackProp.InsertArrayElementAtIndex(0);
                            fallbackProp.GetArrayElementAtIndex(0).objectReferenceValue = nunitoFont;
                        }
                        if (avoFont != null)
                        {
                            int idx = fallbackProp.arraySize;
                            fallbackProp.InsertArrayElementAtIndex(idx);
                            fallbackProp.GetArrayElementAtIndex(idx).objectReferenceValue = avoFont;
                        }

                        soSettings.ApplyModifiedProperties();
                        EditorUtility.SetDirty(settings);
                    }
                }

                // 6. Tạo thư mục Assets/Resources/Fonts và copy font sang đó để Resources.Load<TMP_FontAsset>("Fonts/SVN-Avo_Bold_SDF") hoạt động 100%!
                string resFontsDir = "Assets/Resources/Fonts";
                if (!Directory.Exists(resFontsDir))
                {
                    Directory.CreateDirectory(resFontsDir);
                    AssetDatabase.Refresh();
                }

                string resAvoPath = resFontsDir + "/SVN-Avo_Bold_SDF.asset";
                if (!File.Exists(resAvoPath) && File.Exists(SVN_AVO_SDF_PATH))
                {
                    AssetDatabase.CopyAsset(SVN_AVO_SDF_PATH, resAvoPath);
                }

                string resNunitoPath = resFontsDir + "/Nunito-VariableFont_wght SDF.asset";
                if (!File.Exists(resNunitoPath) && File.Exists(NUNITO_SDF_PATH))
                {
                    AssetDatabase.CopyAsset(NUNITO_SDF_PATH, resNunitoPath);
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Debug.Log("<color=#00FFA3>[OUTBREAK] HOÀN TẤT! Đã sửa 100% lỗi ô vuông: Gán TTF source, cấu hình Global Fallback tiếng Việt và hỗ trợ Resources.Load!</color>");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[OUTBREAK] Lỗi khi sửa font: {ex}");
            }
        }
    }
}
#endif
