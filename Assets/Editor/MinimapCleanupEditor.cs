#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Outbreak.Minimap.Editor
{
    /// <summary>
    /// Công cụ dọn dẹp hệ thống minimap cũ an toàn thông qua Unity Editor API.
    /// Không sửa tay file scene .unity dạng text/YAML để đảm bảo an toàn tuyệt đối.
    /// </summary>
    [InitializeOnLoad]
    public static class MinimapCleanupEditor
    {
        static MinimapCleanupEditor()
        {
            EditorApplication.delayCall += AutoCleanOnceIfFound;
        }

        private static void AutoCleanOnceIfFound()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.isLoaded) return;

            int count = CleanMinimapObjectsInScene(scene);
            if (count > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"<color=#00FFA3>[MinimapCleanup] Tự động gỡ bỏ thành công {count} GameObject minimap cũ trong scene: {scene.name}</color>");
            }
        }

        [MenuItem("Tools/Minimap/1. Clean Old Minimap In Current Scene", false, 1)]
        public static void CleanOldMinimapInCurrentScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            int count = CleanMinimapObjectsInScene(scene);

            if (count > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"<color=#00FFA3>[MinimapCleanup] Đã gỡ bỏ an toàn {count} GameObject minimap cũ trong scene: {scene.name}</color>");
                EditorUtility.DisplayDialog("Dọn dẹp Minimap Cũ", $"Đã xóa thành công {count} GameObject minimap cũ (MinimapCamera, MiniMapCanvas) trong Scene hiện tại.\nScene đã được tự động lưu!", "OK");
            }
            else
            {
                Debug.Log($"<color=#FFCC00>[MinimapCleanup] Không còn GameObject minimap cũ nào trong scene: {scene.name}</color>");
                EditorUtility.DisplayDialog("Dọn dẹp Minimap Cũ", "Không tìm thấy GameObject minimap cũ nào trong Scene hiện tại.", "OK");
            }
        }

        [MenuItem("Tools/Minimap/2. Clean Old Minimap In All Map Scenes", false, 2)]
        public static void CleanOldMinimapInAllScenes()
        {
            string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });
            int totalCleaned = 0;
            string currentScenePath = SceneManager.GetActiveScene().path;

            foreach (string guid in sceneGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path) || !path.Contains("Map")) continue;

                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int removed = CleanMinimapObjectsInScene(scene);
                if (removed > 0)
                {
                    totalCleaned += removed;
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    Debug.Log($"[MinimapCleanup] Đã dọn dẹp {removed} object tại: {path}");
                }
            }

            if (!string.IsNullOrEmpty(currentScenePath))
            {
                EditorSceneManager.OpenScene(currentScenePath, OpenSceneMode.Single);
            }

            EditorUtility.DisplayDialog("Hoàn tất", $"Đã quét và dọn dẹp tổng cộng {totalCleaned} GameObject minimap cũ trên toàn bộ Map scenes!", "Tuyệt vời");
        }

        public static int CleanMinimapObjectsInScene(Scene scene)
        {
            int removedCount = 0;
            GameObject[] rootObjects = scene.GetRootGameObjects();

            // 1. Tìm các root objects hoặc child objects có tên MinimapCamera, MiniMapCanvas, LocalMiniMapCanvas
            foreach (GameObject root in rootObjects)
            {
                if (root == null) continue;

                if (IsOldMinimapObject(root))
                {
                    Undo.DestroyObjectImmediate(root);
                    removedCount++;
                    continue;
                }

                // Quét đệ quy các con
                var allChildren = root.GetComponentsInChildren<Transform>(true);
                // Duyệt ngược từ dưới lên để xóa an toàn
                for (int i = allChildren.Length - 1; i >= 0; i--)
                {
                    Transform child = allChildren[i];
                    if (child == null || child.gameObject == root) continue;

                    if (IsOldMinimapObject(child.gameObject))
                    {
                        Undo.DestroyObjectImmediate(child.gameObject);
                        removedCount++;
                    }
                }
            }

            return removedCount;
        }

        private static bool IsOldMinimapObject(GameObject go)
        {
            if (go == null) return false;

            string name = go.name.Trim();

            // Chỉ xóa camera minimap và canvas minimap cũ
            if (name == "MinimapCamera" || name == "MiniMapCanvas" || name == "LocalMiniMapCanvas" || name == "LocalMiniMapCanvas (1)")
            {
                return true;
            }

            // Kiểm tra các script minimap cũ nếu có
            var monoBehaviours = go.GetComponents<MonoBehaviour>();
            foreach (var mb in monoBehaviours)
            {
                if (mb == null) continue;
                string typeName = mb.GetType().Name;
                if (typeName == "MiniMapFollowing" || typeName == "LocalPlayerMiniMap")
                {
                    return true;
                }
            }

            return false;
        }
    }
}
#endif
