#if UNITY_EDITOR
using System.IO;
using Outbreak.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Outbreak.Game.Editor
{
    /// <summary>
    /// Dựng prefab màn kết thúc trận (Win / Lose / Infected thắng) vào Assets/Resources/UI/WinScreen/,
    /// cấu trúc & layout đồng nhất với SurvivorVictoryScreen.prefab, gán sẵn key art + nhạc thắng của Infected.
    /// WinScreenUI.GetOrCreate() tự dùng prefab này khi scene chưa có WinScreenUI.
    /// </summary>
    public static class WinScreenPrefabBuilder
    {
        private const string Folder = "Assets/Resources/UI/WinScreen";
        private const string PrefabPath = Folder + "/WinScreenUI.prefab";
        private const string BackgroundPath = Folder + "/InfectedVictory_BG.png";
        private const string PlaylistPath = Folder + "/InfectedVictoryPlaylist.asset";
        private const string FontPath = "Assets/Fonts/SVN-Avo_Bold_SDF.asset";

        [MenuItem("Outbreak/UI Builders/Build WinScreenUI Prefab", priority = 100)]
        public static void BuildPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null
                && !EditorUtility.DisplayDialog("WinScreenUI",
                    $"Đã có prefab tại\n{PrefabPath}\n\nDựng lại sẽ ghi đè mọi chỉnh sửa trong prefab. Tiếp tục?",
                    "Dựng lại", "Huỷ"))
                return;

            if (!Directory.Exists(Folder)) Directory.CreateDirectory(Folder);

            var background = AssetDatabase.LoadAssetAtPath<Texture2D>(BackgroundPath);
            if (background == null) Debug.LogWarning($"[WinScreenPrefabBuilder] Không tìm thấy ảnh {BackgroundPath}");
            var playlist = AssetDatabase.LoadAssetAtPath<VictoryPlaylist>(PlaylistPath);
            if (playlist == null) Debug.LogWarning($"[WinScreenPrefabBuilder] Không tìm thấy playlist {PlaylistPath}");
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

            var root = new GameObject("WinScreenUI", typeof(RectTransform));
            try
            {
                var audio = root.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                audio.spatialBlend = 0f;

                var ui = root.AddComponent<WinScreenUI>();
                var so = new SerializedObject(ui);
                so.FindProperty("infectedBackgroundTexture").objectReferenceValue = background;
                so.FindProperty("infectedVictoryPlaylist").objectReferenceValue = playlist;
                so.FindProperty("audioSource").objectReferenceValue = audio;
                so.ApplyModifiedPropertiesWithoutUndo();

                ui.BuildMissingPanels(font);

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool success);
                if (!success)
                {
                    Debug.LogError($"[WinScreenPrefabBuilder] Lưu prefab thất bại: {PrefabPath}");
                    return;
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }

            AssetDatabase.SaveAssets();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            EditorGUIUtility.PingObject(prefab);
            Selection.activeObject = prefab;
            Debug.Log($"[WinScreenPrefabBuilder] Đã tạo prefab (đồng nhất layout SurvivorVictoryScreen): {PrefabPath}");
        }

        [MenuItem("Outbreak/UI Builders/Add WinScreenUI To Current Scene", priority = 101)]
        public static void AddToOpenScene()
        {
            var existing = Object.FindFirstObjectByType<WinScreenUI>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Selection.activeGameObject = existing.gameObject;
                EditorGUIUtility.PingObject(existing.gameObject);
                EditorUtility.DisplayDialog("WinScreenUI", $"Scene đã có WinScreenUI: '{existing.name}'.", "OK");
                return;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                BuildPrefab();
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (prefab == null) return;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Add WinScreenUI");
            Selection.activeGameObject = instance;
            EditorSceneManager.MarkSceneDirty(instance.scene);
            Debug.Log($"[WinScreenPrefabBuilder] Đã thêm WinScreenUI vào scene '{instance.scene.name}'. Nhớ Ctrl+S để lưu scene.");
        }
    }
}
#endif
