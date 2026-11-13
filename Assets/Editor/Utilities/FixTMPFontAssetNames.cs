using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace OUTBREAK.Editor
{
    public static class FixTMPFontAssetNames
    {
        [MenuItem("Outbreak/Utilities/Fonts - Fix TMP Asset Names", false, 200)]
        public static void Fix()
        {
            string[] candidatePaths =
            {
                "Assets/Fonts/SVN-Avo_Bold_SDF.asset",
                "Assets/Resources/Fonts/SVN-Avo_Bold_SDF.asset",
                "Assets/Fonts/SVN-Avo Bold SDF.asset",
                "Assets/Resources/Fonts/SVN-Avo Bold SDF.asset"
            };

            foreach (string path in candidatePaths)
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                    continue;

                TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (font == null)
                    continue;

                string expectedName = Path.GetFileNameWithoutExtension(path);
                if (font.name != expectedName)
                {
                    font.name = expectedName;
                    if (font.material != null)
                        font.material.name = expectedName + " Material";
                    EditorUtility.SetDirty(font);
                    if (font.material != null)
                        EditorUtility.SetDirty(font.material);
                }
            }

            foreach (string path in candidatePaths)
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                    continue;

                string legacy = "Assets/Fonts/SVN-Avo Bold SDF.asset";
                if (path.Contains("SVN-Avo Bold SDF.asset") && File.Exists(legacy))
                {
                    AssetDatabase.DeleteAsset(legacy);
                }

                string legacyRes = "Assets/Resources/Fonts/SVN-Avo Bold SDF.asset";
                if (path.Contains("SVN-Avo Bold SDF.asset") && File.Exists(legacyRes))
                {
                    AssetDatabase.DeleteAsset(legacyRes);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[OUTBREAK] Fixed TMP font asset names and purged legacy SVN-Avo Bold SDF assets.");
        }
    }
}
