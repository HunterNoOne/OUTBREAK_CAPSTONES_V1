#if UNITY_EDITOR
using Outbreak.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Outbreak.EditorTools
{
    /// <summary>
    /// NV8: dùng model "Display Textured Blender" làm bàn pha chế thay cho lab table.
    /// Survivor nhắm vào Blender → [E] mở Game 1 (đong lọ A/B/C) → xuất ống → Game 2 ở picpod2 (điều nhiệt).
    /// Thứ tự Game 1 → Game 2 đã được ChemicalMixingStation/VaccineSynthesisPod khoá theo SynthesisStage.
    /// Tool này chỉ đấu nối scene: đưa Blender vào NV8_ChemicalMixing, đặt xuống sàn, gắn collider vừa model
    /// và co giãn BoxCollider của trạm theo Blender để vùng tương tác/khoảng cách khớp với model.
    /// </summary>
    public static class NV8BlenderStationSetup
    {
        private const float TriggerMargin = 0.3f;

        [MenuItem("OUTBREAK/NV8/Setup Display Blender As Lab Table")]
        public static void Setup()
        {
            ChemicalMixingStation station = Object.FindFirstObjectByType<ChemicalMixingStation>(FindObjectsInactive.Include);
            if (station == null)
            {
                EditorUtility.DisplayDialog("NV8", "Không tìm thấy ChemicalMixingStation (NV8_ChemicalMixing) trong scene đang mở.", "OK");
                return;
            }

            Transform blender = FindBlender(station.transform);
            if (blender == null)
            {
                EditorUtility.DisplayDialog("NV8",
                    "Không tìm thấy Blender. Chọn object Display Textured Blender trong Hierarchy rồi chạy lại.", "OK");
                return;
            }

            Undo.SetCurrentGroupName("NV8 Setup Display Blender");
            int undoGroup = Undo.GetCurrentGroup();

            if (blender.parent != station.transform)
                Undo.SetTransformParent(blender, station.transform, "Parent Blender to NV8");

            // Trả lại vật liệu gốc của Display Textured Blender.glb (bỏ override "Display Blender material" phủ lên mọi mảnh).
            int revertedMaterials = 0;
            foreach (Renderer r in blender.GetComponentsInChildren<Renderer>(true))
            {
                if (!PrefabUtility.IsPartOfPrefabInstance(r)) continue;
                SerializedProperty mats = new SerializedObject(r).FindProperty("m_Materials");
                if (mats == null || !mats.prefabOverride) continue;
                PrefabUtility.RevertPropertyOverride(mats, InteractionMode.UserAction);
                revertedMaterials++;
            }
            if (blender.name != "Display Textured Blender")
            {
                Undo.RecordObject(blender.gameObject, "Rename Blender");
                blender.name = "Display Textured Blender";
            }

            AutoSnapToFloor.SnapToFloor(blender, station.transform, recordUndo: true);

            if (!TryGetLocalBounds(blender, blender, out Bounds selfBounds))
            {
                EditorUtility.DisplayDialog("NV8", $"'{blender.name}' không có MeshFilter để tính kích thước.", "OK");
                return;
            }

            // Collider trên chính model: tia nhắm trúng Blender → GetComponentInParent tìm ra trạm NV8.
            BoxCollider blenderBox = blender.GetComponent<BoxCollider>();
            if (blenderBox == null) blenderBox = Undo.AddComponent<BoxCollider>(blender.gameObject);
            Undo.RecordObject(blenderBox, "Fit Blender Collider");
            blenderBox.isTrigger = false;
            blenderBox.center = selfBounds.center;
            blenderBox.size = selfBounds.size;

            // Collider của trạm: GetDistanceToPoint() đo tới các BoxCollider trên root nên phải bọc đúng Blender.
            TryGetLocalBounds(blender, station.transform, out Bounds stationBounds);
            BoxCollider solid = null, trigger = null;
            foreach (BoxCollider box in station.GetComponents<BoxCollider>())
            {
                if (box.isTrigger) { if (trigger == null) trigger = box; }
                else if (solid == null) solid = box;
            }
            if (solid == null) solid = Undo.AddComponent<BoxCollider>(station.gameObject);
            Undo.RecordObject(solid, "Fit NV8 Collider");
            solid.center = stationBounds.center;
            solid.size = stationBounds.size;
            if (trigger != null)
            {
                Undo.RecordObject(trigger, "Fit NV8 Trigger");
                trigger.center = stationBounds.center;
                trigger.size = stationBounds.size + new Vector3(TriggerMargin * 2f, 0f, TriggerMargin * 2f);
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(station.gameObject.scene);
            Selection.activeTransform = blender;
            Debug.Log($"[NV8 Setup] '{blender.name}' đã làm bàn pha chế cho '{station.name}' " +
                      $"(trả vật liệu gốc cho {revertedMaterials} mảnh). " +
                      $"Collider trạm: center {solid.center}, size {solid.size}. Nhớ Ctrl+S.");
        }

        private static Transform FindBlender(Transform stationRoot)
        {
            GameObject selected = Selection.activeGameObject;
            if (selected != null && !EditorUtility.IsPersistent(selected) && selected.scene == stationRoot.gameObject.scene
                && selected.transform != stationRoot && selected.name.Contains("Blender")
                && selected.GetComponentInChildren<MeshFilter>() != null)
                return selected.transform;

            foreach (Transform child in stationRoot)
                if (child.name.Contains("Blender")) return child;

            foreach (GameObject root in stationRoot.gameObject.scene.GetRootGameObjects())
                if (root.name.Contains("Display Textured Blender")) return root.transform;
            return null;
        }

        /// <summary>Bounds của mọi MeshFilter dưới source, quy về không gian local của space.</summary>
        private static bool TryGetLocalBounds(Transform source, Transform space, out Bounds bounds)
        {
            bounds = default;
            bool found = false;
            Matrix4x4 toSpace = space.worldToLocalMatrix;
            foreach (MeshFilter mf in source.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Matrix4x4 m = toSpace * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = mb.center + Vector3.Scale(mb.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = m.MultiplyPoint3x4(corner);
                    if (!found) { bounds = new Bounds(p, Vector3.zero); found = true; }
                    else bounds.Encapsulate(p);
                }
            }
            return found;
        }
    }
}
#endif
