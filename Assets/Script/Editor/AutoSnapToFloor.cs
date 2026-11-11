#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Outbreak.EditorTools
{
    /// <summary>
    /// Tự đặt asset xuống sàn khi kéo-thả vào Scene/Hierarchy (đáy bounds chạm mặt collider bên dưới).
    /// - Bật/tắt: OUTBREAK/Editor/Auto Snap To Floor
    /// - Đặt thủ công vật đang chọn: OUTBREAK/Editor/Snap Selected To Floor (phím End)
    /// Chỉ áp dụng cho vật vừa được THẢ từ Project, không đụng vào Ctrl+D / Paste (vật treo tường giữ nguyên).
    /// </summary>
    [InitializeOnLoad]
    public static class AutoSnapToFloor
    {
        private const string PrefKey = "Outbreak.AutoSnapToFloor.Enabled";
        private const string ToggleMenu = "OUTBREAK/Editor/Auto Snap To Floor";
        private const double DropWindowSeconds = 1.0;

        private static double _lastDropTime = -10;

        public static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        static AutoSnapToFloor()
        {
            SceneView.beforeSceneGui += OnBeforeSceneGui;
            EditorApplication.hierarchyWindowItemOnGUI += OnHierarchyItemGui;
            ObjectChangeEvents.changesPublished += OnChangesPublished;
        }

        [MenuItem(ToggleMenu, priority = 0)]
        private static void Toggle() => Enabled = !Enabled;

        [MenuItem(ToggleMenu, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(ToggleMenu, Enabled);
            return true;
        }

        [MenuItem("OUTBREAK/Editor/Snap Selected To Floor _END", priority = 1)]
        private static void SnapSelected()
        {
            foreach (Transform t in Selection.GetTransforms(SelectionMode.TopLevel | SelectionMode.Editable))
                SnapToFloor(t, null, recordUndo: true);
        }

        [MenuItem("OUTBREAK/Editor/Snap Selected To Floor _END", true)]
        private static bool SnapSelectedValidate() => !Application.isPlaying && Selection.transforms.Length > 0;

        private static void OnBeforeSceneGui(SceneView view) => TrackDrop();
        private static void OnHierarchyItemGui(int instanceId, Rect rect) => TrackDrop();

        private static void TrackDrop()
        {
            Event e = Event.current;
            if (e != null && e.type == EventType.DragPerform)
                _lastDropTime = EditorApplication.timeSinceStartup;
        }

        private static void OnChangesPublished(ref ObjectChangeEventStream stream)
        {
            if (!Enabled || Application.isPlaying) return;
            if (EditorApplication.timeSinceStartup - _lastDropTime > DropWindowSeconds) return;
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) return;

            var created = new List<GameObject>();
            for (int i = 0; i < stream.length; i++)
            {
                if (stream.GetEventType(i) != ObjectChangeKind.CreateGameObjectHierarchy) continue;
                stream.GetCreateGameObjectHierarchyEvent(i, out CreateGameObjectHierarchyEventArgs args);
#pragma warning disable CS0618 // InstanceIDToObject vẫn chạy trên Unity 6.3; giữ để tương thích bản cũ.
                if (EditorUtility.InstanceIDToObject(args.instanceId) is GameObject go) created.Add(go);
#pragma warning restore CS0618
            }
            if (created.Count == 0) return;
            _lastDropTime = -10;

            // Đợi Unity đặt xong vị trí thả rồi mới hạ xuống sàn.
            EditorApplication.delayCall += () =>
            {
                foreach (GameObject go in created)
                    if (go != null && !(go.transform is RectTransform))
                        SnapToFloor(go.transform, null, recordUndo: true);
            };
        }

        /// <summary>Hạ vật sao cho đáy bounds chạm collider gần nhất bên dưới. Bỏ qua collider của chính nó và của ignoreRoot.</summary>
        public static bool SnapToFloor(Transform target, Transform ignoreRoot, bool recordUndo)
        {
            if (target == null || !TryGetWorldBounds(target, out Bounds bounds)) return false;

            Physics.SyncTransforms();
            Vector3 origin = new Vector3(bounds.center.x, bounds.max.y + 0.05f, bounds.center.z);
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 1000f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            float bestDistance = float.MaxValue;
            float floorY = 0f;
            foreach (RaycastHit hit in hits)
            {
                Transform hitT = hit.collider.transform;
                if (hitT.IsChildOf(target) || (ignoreRoot != null && hitT.IsChildOf(ignoreRoot))) continue;
                if (hit.distance < bestDistance)
                {
                    bestDistance = hit.distance;
                    floorY = hit.point.y;
                }
            }
            if (bestDistance == float.MaxValue) return false;

            float delta = floorY - bounds.min.y;
            if (Mathf.Abs(delta) < 0.0005f) return true;
            if (recordUndo) Undo.RecordObject(target, "Snap To Floor");
            target.position += Vector3.up * delta;
            return true;
        }

        public static bool TryGetWorldBounds(Transform target, out Bounds bounds)
        {
            bounds = default;
            bool found = false;
            foreach (Renderer r in target.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (!found) { bounds = r.bounds; found = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (found) return true;
            foreach (Collider c in target.GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger) continue;
                if (!found) { bounds = c.bounds; found = true; }
                else bounds.Encapsulate(c.bounds);
            }
            return found;
        }
    }
}
#endif
