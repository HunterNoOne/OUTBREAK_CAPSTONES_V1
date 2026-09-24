using UnityEditor;
using UnityEngine;

namespace OUTBREAK.Editor
{
    public static class CraftingScenePlacement
    {
        [MenuItem("OUTBREAK/Setup/Place Survivor Crafting Test Kit In Open Scene")]
        public static void PlaceTestKit()
        {
            Vector3 anchor = Selection.activeTransform != null
                ? Selection.activeTransform.position
                : SceneView.lastActiveSceneView != null
                    ? SceneView.lastActiveSceneView.pivot
                    : Vector3.zero;
            anchor.y = Mathf.Max(0f, anchor.y);

            GameObject group = new GameObject("[Survivor Crafting Test Kit]");
            Undo.RegisterCreatedObjectUndo(group, "Place Survivor Crafting Test Kit");
            Place("Assets/Prefab/Crafting/MedicalCraftingStation.prefab", group.transform,
                anchor, Quaternion.identity);
            Place("Assets/Prefab/Crafting/Resources/BandageBundle.prefab", group.transform,
                anchor + new Vector3(-1.2f, 0.3f, -1.4f), Quaternion.identity);
            Place("Assets/Prefab/Crafting/Resources/BandageBundle.prefab", group.transform,
                anchor + new Vector3(-0.5f, 0.3f, -1.4f), Quaternion.identity);
            Place("Assets/Prefab/Crafting/Resources/AntisepticBottle.prefab", group.transform,
                anchor + new Vector3(0.35f, 0.3f, -1.4f), Quaternion.identity);
            Place("Assets/Prefab/Crafting/Resources/EmptyMedicalCase.prefab", group.transform,
                anchor + new Vector3(1.2f, 0.3f, -1.4f), Quaternion.identity);
            Selection.activeGameObject = group;
            EditorGUIUtility.PingObject(group);
        }

        [MenuItem("OUTBREAK/Setup/Place Crafting Loot Point At Selection")]
        public static void PlaceLootPoint()
        {
            Vector3 anchor = Selection.activeTransform != null ? Selection.activeTransform.position
                : SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
            Place("Assets/Prefab/Crafting/SpawnPoints/CraftingLootSpawnPoint.prefab", null, anchor, Quaternion.identity);
        }

        private static void Place(
            string prefabPath,
            Transform parent,
            Vector3 position,
            Quaternion rotation)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError("[Crafting] Missing prefab: " + prefabPath);
                return;
            }
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(instance, "Place Crafting Prefab");
            instance.transform.SetPositionAndRotation(position, rotation);
        }
    }
}
