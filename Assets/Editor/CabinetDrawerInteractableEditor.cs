using UnityEditor;
using UnityEngine;
using Outbreak.Interaction;

namespace Outbreak.Editor
{
    [CustomEditor(typeof(CabinetDrawerInteractable))]
    [CanEditMultipleObjects]
    public class CabinetDrawerInteractableEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            CabinetDrawerInteractable script = (CabinetDrawerInteractable)target;

            // Header Banner
            EditorGUILayout.Space(5);
            EditorGUILayout.HelpBox("Cơ Chế Đóng / Mở Ngăn Kéo & Tủ Đồ (Cabinet / Drawer / Tool Cart)\nĐiều khiển hoàn toàn qua ANIMATOR / ANIMATION chuẩn Unity (giống DoorInteractable).\nNhấn [E] trong game để tương tác Mở / Đóng. Hỗ trợ cả Offline và Mạng Fusion.", MessageType.Info);
            EditorGUILayout.Space(5);

            // Control Box
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("🛠️ Bảng Điều Khiển Nhanh", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(0.3f, 0.8f, 1f);
            if (GUILayout.Button("🔍 Tự Động Tìm Animator", GUILayout.Height(32)))
            {
                Undo.RecordObject(script, "Auto Find Animator");
                script.AutoFindAnimator();
                EditorUtility.SetDirty(script);
            }

            GUI.backgroundColor = script.IsOpen ? new Color(1f, 0.7f, 0.3f) : new Color(0.4f, 1f, 0.5f);
            string toggleText = script.IsOpen ? "📥 Thử Đóng (Animation Close)" : "📤 Thử Mở (Animation Open)";
            if (GUILayout.Button(toggleText, GUILayout.Height(32)))
            {
                Undo.RecordObject(script, "Toggle Drawer Animation");
                script.ToggleTestInEditor();
                EditorUtility.SetDirty(script);
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(4);

            // Animator status
            if (script.CurrentAnimator == null)
            {
                EditorGUILayout.HelpBox("⚠️ Chưa có Animator nào được gán! Hãy nhấn '🔍 Tự Động Tìm Animator' hoặc kéo Animator vào ô bên dưới.", MessageType.Warning);
                if (GUILayout.Button("➕ Thêm Component Animator Cho Object Này", GUILayout.Height(26)))
                {
                    Undo.AddComponent<Animator>(script.gameObject);
                    script.AutoFindAnimator();
                    EditorUtility.SetDirty(script);
                }
            }
            else
            {
                if (script.CurrentAnimator.runtimeAnimatorController == null)
                {
                    EditorGUILayout.HelpBox("⚠️ Animator đã có nhưng chưa gán 'Controller' (Runtime Animator Controller). Bạn có thể bấm nút bên dưới để tạo tự động.", MessageType.Warning);
                }
                else
                {
                    EditorGUILayout.HelpBox($"✅ Đã kết nối Animator: '{script.CurrentAnimator.gameObject.name}' với Controller: '{script.CurrentAnimator.runtimeAnimatorController.name}'.\nPhương thức điều khiển: {script.ControlMode} (Tham số: {script.BoolParamName}).", MessageType.None);
                }
            }

            GUI.backgroundColor = new Color(0.2f, 0.9f, 0.5f);
            if (GUILayout.Button("🎬 1-Click: Tạo Hoạt Ảnh (Animation) & Controller Tự Động", GUILayout.Height(30)))
            {
                Outbreak.EditorTools.ArmorySliderAnimatorBuilder.BuildAnimator(script.gameObject);
                script.AutoFindAnimator();
                EditorUtility.SetDirty(script);
            }
            GUI.backgroundColor = Color.white;

            // Collider check
            Collider col = script.GetComponent<Collider>() ?? script.GetComponentInChildren<Collider>();
            if (col == null)
            {
                EditorGUILayout.HelpBox("⚠️ Cảnh báo: Chiếc tủ này chưa có Collider! Người chơi sẽ không thể nhắm tâm ngắm [E] vào tủ.", MessageType.Error);
                if (GUILayout.Button("➕ Thêm BoxCollider Tự Động Cho Tủ", GUILayout.Height(26)))
                {
                    Undo.RecordObject(script.gameObject, "Add Box Collider");
                    script.EnsureInteractionCollider();
                    EditorUtility.SetDirty(script.gameObject);
                }
            }

            // 3. Xếp đồ vào khay tủ
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("📦 Xếp Vật Phẩm Vào Tủ (Khay Trên & Dưới)", EditorStyles.boldLabel);
            
            Transform topDrawer = script.transform.Find("Top-Drawer_3");
            Transform btmDrawer = script.transform.Find("Bottom-Drawer_0");

            if (topDrawer != null || btmDrawer != null)
            {
                if (topDrawer != null)
                {
                    EditorGUILayout.LabelField("⬆️ Khay Trên (Top Drawer):", EditorStyles.miniBoldLabel);
                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("🩹 Medkit", GUILayout.Height(24))) SpawnItem(topDrawer, "Assets/Prefab/Invertory/Items/Medkit.prefab");
                    if (GUILayout.Button("🔑 Key", GUILayout.Height(24))) SpawnItem(topDrawer, "Assets/Prefab/Invertory/Items/Key.prefab");
                    if (GUILayout.Button("🪛 Tua Vít", GUILayout.Height(24))) SpawnItem(topDrawer, "Assets/Prefab/Invertory/Tua vít.prefab");
                    if (GUILayout.Button("🔋 Pin", GUILayout.Height(24))) SpawnItem(topDrawer, "Assets/Prefab/Invertory/ItemModel3D/battery.prefab");
                    EditorGUILayout.EndHorizontal();
                }

                if (btmDrawer != null)
                {
                    EditorGUILayout.Space(2);
                    EditorGUILayout.LabelField("⬇️ Khay Dưới (Bottom Drawer):", EditorStyles.miniBoldLabel);
                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("🩹 Medkit", GUILayout.Height(24))) SpawnItem(btmDrawer, "Assets/Prefab/Invertory/Items/Medkit.prefab");
                    if (GUILayout.Button("🔑 Key", GUILayout.Height(24))) SpawnItem(btmDrawer, "Assets/Prefab/Invertory/Items/Key.prefab");
                    if (GUILayout.Button("🪛 Tua Vít", GUILayout.Height(24))) SpawnItem(btmDrawer, "Assets/Prefab/Invertory/Tua vít.prefab");
                    if (GUILayout.Button("🔋 Pin", GUILayout.Height(24))) SpawnItem(btmDrawer, "Assets/Prefab/Invertory/ItemModel3D/battery.prefab");
                    EditorGUILayout.EndHorizontal();
                }
            }
            else
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("🩹 Thêm Medkit", GUILayout.Height(24))) SpawnItem(script.transform, "Assets/Prefab/Invertory/Items/Medkit.prefab");
                if (GUILayout.Button("🔑 Thêm Key", GUILayout.Height(24))) SpawnItem(script.transform, "Assets/Prefab/Invertory/Items/Key.prefab");
                if (GUILayout.Button("🪛 Thêm Tua Vít", GUILayout.Height(24))) SpawnItem(script.transform, "Assets/Prefab/Invertory/Tua vít.prefab");
                if (GUILayout.Button("🔋 Thêm Pin", GUILayout.Height(24))) SpawnItem(script.transform, "Assets/Prefab/Invertory/ItemModel3D/battery.prefab");
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(8);

            // Draw default serialized properties
            DrawDefaultInspector();
        }

        private void SpawnItem(Transform parent, string prefabPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[CabinetDrawer] Không tìm thấy prefab: {prefabPath}");
                return;
            }

            GameObject item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(item, "Spawn Item In Cabinet");
            item.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            item.transform.localRotation = Quaternion.identity;

            var rb = item.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
            }

            Selection.activeGameObject = item;
            SceneView.RepaintAll();
            Debug.Log($"<color=#00FFA3>[CabinetDrawer] Đã thêm vật phẩm '{item.name}' vào '{parent.name}'!</color>");
        }
    }
}
