using UnityEditor;
using UnityEngine;
using Outbreak.Interaction;

namespace Outbreak.Editor
{
    [CustomEditor(typeof(SingleDrawerInteractable))]
    [CanEditMultipleObjects]
    public class SingleDrawerInteractableEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            SingleDrawerInteractable script = (SingleDrawerInteractable)target;

            EditorGUILayout.Space(5);
            EditorGUILayout.HelpBox($"Khay Đồ: {script.DrawerName}\nNhấn [E] khi nhìn vào khay này để mở/đóng riêng biệt.\nĐồ vật đặt bên trong khay sẽ trượt ra/vào theo khay 100%.", MessageType.Info);
            EditorGUILayout.Space(5);

            // 1. Quản lý trạng thái khay trong Scene View để xếp đồ
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("📦 Công Cụ Xếp Đồ Vào Khay (Scene View)", EditorStyles.boldLabel);

            if (!script.IsEditorPulledOut)
            {
                GUI.backgroundColor = new Color(0.3f, 0.85f, 1f);
                if (GUILayout.Button("📤 Kéo Khay Này Ra Ngoài (Để Nhìn Rõ Lòng Khay Xếp Đồ)", GUILayout.Height(32)))
                {
                    Undo.RecordObject(script.transform, "Pull Drawer Out In Editor");
                    script.EditorPullOut(0.36f);
                    EditorUtility.SetDirty(script);
                    SceneView.RepaintAll();
                }
            }
            else
            {
                GUI.backgroundColor = new Color(1f, 0.75f, 0.2f);
                if (GUILayout.Button("📥 Đẩy Khay Này Trở Lại Vào Trong (Sau Khi Xếp Xong)", GUILayout.Height(32)))
                {
                    Undo.RecordObject(script.transform, "Push Drawer In In Editor");
                    script.EditorPushIn();
                    EditorUtility.SetDirty(script);
                    SceneView.RepaintAll();
                }
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.Space(6);

            // 2. Nút nhanh thêm vật phẩm mẫu vào khay
            EditorGUILayout.LabelField("➕ Thêm Nhanh Vật Phẩm Vào Lòng Khay Này:", EditorStyles.miniBoldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("🩹 Medkit", GUILayout.Height(26)))
            {
                SpawnItemIntoDrawer(script, "Assets/Prefab/Invertory/Items/Medkit.prefab");
            }
            if (GUILayout.Button("🔑 Key", GUILayout.Height(26)))
            {
                SpawnItemIntoDrawer(script, "Assets/Prefab/Invertory/Items/Key.prefab");
            }
            if (GUILayout.Button("🪛 Tua Vít", GUILayout.Height(26)))
            {
                SpawnItemIntoDrawer(script, "Assets/Prefab/Invertory/Tua vít.prefab");
            }
            if (GUILayout.Button("🔋 Pin", GUILayout.Height(26)))
            {
                SpawnItemIntoDrawer(script, "Assets/Prefab/Invertory/ItemModel3D/battery.prefab");
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(4);

            // Đếm số item hiện tại trong khay
            var itemsInside = script.GetComponentsInChildren<ItemPickupInteractable>(true);
            int count = 0;
            foreach (var item in itemsInside)
            {
                if (item.gameObject != script.gameObject) count++;
            }

            EditorGUILayout.HelpBox($"✅ Đang có {count} vật phẩm đặt trong khay này.\n• Cách đặt thủ công: Kéo thả bất kỳ Prefab vật phẩm nào trong Project vào làm con của '{script.gameObject.name}' trong Hierarchy.\n• Khi khay đóng, vật phẩm sẽ tự ẩn collider để người chơi không nhặt xuyên tủ.", MessageType.None);

            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(6);

            // Collider check
            Collider col = script.GetComponent<Collider>();
            if (col == null)
            {
                EditorGUILayout.HelpBox("⚠️ Khay này chưa có Collider! Người chơi sẽ không thể nhắm tâm ngắm [E] vào khay.", MessageType.Warning);
                if (GUILayout.Button("➕ Thêm BoxCollider Cho Khay", GUILayout.Height(24)))
                {
                    Undo.RecordObject(script.gameObject, "Add Drawer Collider");
                    script.EnsureDrawerCollider();
                    EditorUtility.SetDirty(script.gameObject);
                }
            }

            EditorGUILayout.Space(8);
            DrawDefaultInspector();
        }

        private void SpawnItemIntoDrawer(SingleDrawerInteractable drawer, string prefabPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[SingleDrawer] Không tìm thấy prefab tại đường dẫn: {prefabPath}");
                return;
            }

            // Kéo khay ra nếu đang đóng để dễ nhìn
            if (!drawer.IsEditorPulledOut)
            {
                drawer.EditorPullOut(0.36f);
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, drawer.transform);
            Undo.RegisterCreatedObjectUndo(instance, "Spawn Item In Drawer");

            // Căn chỉnh vị trí nằm gọn trong lòng khay
            instance.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            instance.transform.localRotation = Quaternion.identity;

            Selection.activeGameObject = instance;
            EditorUtility.SetDirty(drawer.gameObject);
            SceneView.RepaintAll();

            Debug.Log($"<color=#00FFA3>[SingleDrawer] Đã thêm vật phẩm '{instance.name}' vào bên trong '{drawer.DrawerName}'!</color>");
        }
    }
}
