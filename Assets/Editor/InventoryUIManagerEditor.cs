#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Outbreak.UI;

namespace Outbreak.Editor
{
    [CustomEditor(typeof(InventoryUIManager))]
    public class InventoryUIManagerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            InventoryUIManager manager = (InventoryUIManager)target;

            GUILayout.Space(10);
            if (GUILayout.Button("Auto Generate & Bind Sci-Fi UI Slots", GUILayout.Height(32)))
            {
                GenerateUI(manager);
            }
        }

        [MenuItem("Outbreak/Inventory/Find and Bind Inventory UI in Current Scene")]
        public static void CreateInventoryUIInScene()
        {
            InventoryUIManager manager = InventoryUIManager.EnsureInstanceInScene();
            if (manager != null)
            {
                manager.EnsureUIStructure();
                EditorUtility.SetDirty(manager);
                Debug.Log("<color=#00F5FF>[Inventory] Đã liên kết giao diện Inventory UI trong Scene!</color>");
            }
        }

        private void GenerateUI(InventoryUIManager manager)
        {
            Undo.RegisterCompleteObjectUndo(manager, "Auto Setup Sci-Fi Inventory UI");
            manager.EnsureUIStructure();
            EditorUtility.SetDirty(manager);
            Debug.Log("<color=#00F5FF>[Inventory] Đã cấu hình giao diện Inventory Sci-Fi Glassmorphism hoàn tất!</color>");
        }
    }
}
#endif