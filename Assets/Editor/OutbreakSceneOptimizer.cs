using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace OUTBREAK.Editor
{
    public static class OutbreakSceneOptimizer
    {
        private const StaticEditorFlags TargetStaticFlags = 
            StaticEditorFlags.OccluderStatic | 
            StaticEditorFlags.OccludeeStatic | 
            StaticEditorFlags.BatchingStatic | 
            StaticEditorFlags.ReflectionProbeStatic;

        [MenuItem("OUTBREAK/Performance/1. Áp Dụng Static Flags Toàn Bộ Môi Trường")]
        public static void OptimizeStaticFlags()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError("[OutbreakSceneOptimizer] Active Scene không hợp lệ!");
                return;
            }

            int staticCount = 0;
            int skippedCount = 0;

            GameObject[] roots = scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                // Bỏ qua các đối tượng động / hệ thống
                if (IsDynamicSystemObject(root))
                {
                    skippedCount++;
                    continue;
                }

                Transform[] allChildren = root.GetComponentsInChildren<Transform>(true);
                foreach (var child in allChildren)
                {
                    GameObject go = child.gameObject;

                    // Nếu có component động (Rigidbody, Fusion Network, Animator) thì không set static
                    if (HasDynamicComponents(go))
                    {
                        continue;
                    }

                    MeshRenderer mr = go.GetComponent<MeshRenderer>();
                    if (mr != null)
                    {
                        GameObjectUtility.SetStaticEditorFlags(go, TargetStaticFlags);
                        staticCount++;
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"<color=#50E3C2>[OutbreakSceneOptimizer] Hoàn tất! Đã gắn Static Flags (Occluder/Occludee/Batching) cho {staticCount} MeshRenderers trong scene (Bỏ qua {skippedCount} hệ thống động).</color>");
        }

        [MenuItem("OUTBREAK/Performance/2. Bật GPU Instancing Mọi Material Trong Scene")]
        public static void EnableGpuInstancingOnSceneMaterials()
        {
            var renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            HashSet<Material> sceneMaterials = new HashSet<Material>();

            foreach (var r in renderers)
            {
                if (r == null || r.sharedMaterials == null) continue;
                foreach (var mat in r.sharedMaterials)
                {
                    if (mat != null) sceneMaterials.Add(mat);
                }
            }

            int enabledCount = 0;
            foreach (var mat in sceneMaterials)
            {
                if (!mat.enableInstancing)
                {
                    mat.enableInstancing = true;
                    EditorUtility.SetDirty(mat);
                    enabledCount++;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"<color=#50E3C2>[OutbreakSceneOptimizer] Đã bật GPU Instancing cho {enabledCount}/{sceneMaterials.Count} Materials trong scene!</color>");
        }

        [MenuItem("OUTBREAK/Performance/3. Bake Occlusion Culling Tự Động")]
        public static void BakeOcclusionCulling()
        {
            StaticOcclusionCulling.smallestOccluder = 2.0f;
            StaticOcclusionCulling.smallestHole = 0.25f;
            StaticOcclusionCulling.backfaceThreshold = 100f;

            Debug.Log("<color=#F5A623>[OutbreakSceneOptimizer] Đang bắt đầu Bake Occlusion Culling (Smallest Occluder: 2m, Hole: 0.25m)...</color>");
            StaticOcclusionCulling.Compute();
        }

        [MenuItem("OUTBREAK/Performance/4. Thống Kê Chi Tiết Mesh & Triangles Trong Scene")]
        public static void AuditSceneGeometry()
        {
            var filters = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
            int totalTriangles = 0;
            int totalVertices = 0;

            Dictionary<Mesh, int> meshInstances = new Dictionary<Mesh, int>();

            foreach (var mf in filters)
            {
                if (mf == null || mf.sharedMesh == null) continue;
                Mesh m = mf.sharedMesh;

                if (!meshInstances.ContainsKey(m))
                    meshInstances[m] = 0;
                meshInstances[m]++;

                totalTriangles += m.triangles.Length / 3;
                totalVertices += m.vertexCount;
            }

            var heaviest = meshInstances
                .Select(kv => new { 
                    Mesh = kv.Key, 
                    Count = kv.Value, 
                    TrianglesPerMesh = kv.Key.triangles.Length / 3, 
                    TotalTriangles = (kv.Key.triangles.Length / 3) * kv.Value 
                })
                .OrderByDescending(x => x.TotalTriangles)
                .Take(15);

            Debug.Log($"<color=#50E3C2>=== AUDIT RENDER SCENE ===\nTổng số MeshFilter: {filters.Length}\nTổng Triangles: {totalTriangles:N0}\nTổng Vertices: {totalVertices:N0}</color>");

            int rank = 1;
            foreach (var item in heaviest)
            {
                Debug.Log($"[Top {rank++}] {item.Mesh.name} | Số lượng: {item.Count}x | Tris/Mesh: {item.TrianglesPerMesh:N0} | Tổng Tris: {item.TotalTriangles:N0}");
            }
        }

        [MenuItem("OUTBREAK/Performance/5. Tối Ưu Custom Frame Settings Cho CCTV (Cách 3)")]
        public static void OptimizeCctvFrameSettings()
        {
            var cctvPoints = Object.FindObjectsByType<SecurityCameraPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int optimizedCount = 0;

            foreach (var point in cctvPoints)
            {
                if (point == null) continue;
                Camera cam = point.CamComponent;
                if (cam == null) continue;

                cam.farClipPlane = 40f;

                HDAdditionalCameraData hd = cam.GetComponent<HDAdditionalCameraData>();
                if (hd != null)
                {
                    SerializedObject so = new SerializedObject(hd);
                    SerializedProperty customSettings = so.FindProperty("customRenderingSettings");
                    if (customSettings != null)
                    {
                        customSettings.boolValue = true;
                    }
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(hd);
                    optimizedCount++;
                }
            }

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"<color=#50E3C2>[OutbreakSceneOptimizer] Đã áp dụng FarClip = 40m và Custom Frame Settings cho {optimizedCount} camera CCTV!</color>");
        }

        private static bool IsDynamicSystemObject(GameObject go)
        {
            string name = go.name;
            return name.Contains("DontDestroyOnLoad") ||
                   name.Contains("NetworkManager") ||
                   name.Contains("Player") ||
                   name.Contains("Infected") ||
                   name.Contains("NPC") ||
                   name.Contains("Canvas") ||
                   name.Contains("UI") ||
                   name.Contains("EventSystem");
        }

        private static bool HasDynamicComponents(GameObject go)
        {
            return go.GetComponent<Rigidbody>() != null ||
                   go.GetComponent<Collider>() != null && go.GetComponent<Collider>().isTrigger && go.name.Contains("Trigger") ||
                   go.GetComponent<Animator>() != null ||
                   go.GetComponent<Fusion.NetworkObject>() != null;
        }
    }
}
