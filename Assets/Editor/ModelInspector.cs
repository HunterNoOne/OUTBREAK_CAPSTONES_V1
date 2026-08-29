using UnityEditor;
using UnityEngine;

namespace Outbreak.EditorTools
{
    public static class ModelInspector
    {
        [MenuItem("Tools/Outbreak/Inspect Door FBX Bounds", false, 99)]
        public static void InspectBounds()
        {
            InspectAsset("Assets/Prefab/Door/Parts/DoorFrame.fbx");
            InspectAsset("Assets/Prefab/Door/Parts/DoorPanel.fbx");
            InspectAsset("Assets/Prefab/Door/Parts/DoorHandle.fbx");
        }

        private static void InspectAsset(string path)
        {
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null)
            {
                Debug.LogError($"Cannot load {path}");
                return;
            }

            var renderers = go.GetComponentsInChildren<MeshRenderer>(true);
            var filters = go.GetComponentsInChildren<MeshFilter>(true);

            Debug.Log($"=== Inspecting {go.name} ===");
            foreach (var f in filters)
            {
                if (f.sharedMesh != null)
                {
                    Debug.Log($"Filter: {f.name}, Mesh bounds: center={f.sharedMesh.bounds.center}, size={f.sharedMesh.bounds.size}, min={f.sharedMesh.bounds.min}, max={f.sharedMesh.bounds.max}");
                }
            }
        }
    }
}
