using UnityEditor;
using UnityEngine;
using Outbreak.Inventory;
using Outbreak.Interaction;
using Fusion;

namespace Outbreak.EditorTools
{
    public static class StrongHealSetup
    {
        [MenuItem("Outbreak/Items & Crafting/Build Strong Heal Pickup")]
        public static void BuildStrongHeal()
        {
            string fbxPath = "Assets/Prefabs/item/pills-paracetamol/source/maya2sketchfab.fbx";
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxAsset == null)
            {
                Debug.LogError($"[StrongHealSetup] Không tìm thấy model tại: {fbxPath}");
                return;
            }

            // Tính toán bounds của toàn bộ mesh trong fbx
            Renderer[] renderers = fbxAsset.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                Debug.LogError("[StrongHealSetup] FBX không có Renderer nào!");
                return;
            }

            Bounds combined = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                combined.Encapsulate(renderers[i].bounds);
            }

            Debug.Log($"[StrongHealSetup] Raw FBX Bounds: Center={combined.center}, Size={combined.size}");

            // Muốn lọ thuốc cao khoảng 14cm = 0.14m
            float rawHeight = Mathf.Max(combined.size.y, combined.size.z);
            if (rawHeight < 0.001f) rawHeight = 1f;

            // Kiểm tra tỉ lệ scale (nhiều fbx xuất theo cm hoặc inch)
            float targetHeight = 0.14f; 
            float scaleFactor = targetHeight / combined.size.y;
            if (combined.size.y > 10f) // Nếu xuất đơn vị cm (ví dụ cao 14cm = 14 đơn vị)
            {
                scaleFactor = 0.14f / combined.size.y;
            }
            else if (combined.size.y < 0.5f) // Đã xấp xỉ mét
            {
                scaleFactor = targetHeight / combined.size.y;
            }

            Debug.Log($"[StrongHealSetup] ScaleFactor: {scaleFactor}, ScaledSize: {combined.size * scaleFactor}");

            string prefabPath = "Assets/Prefab/Invertory/ItemModel3D/Item_StrongHeal_Pickup.prefab";

            GameObject root = new GameObject("Item_StrongHeal_Pickup");
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;

            try
            {
                // 1. Network Components
                var netObj = root.AddComponent<NetworkObject>();
                var rb = root.AddComponent<Rigidbody>();
                rb.mass = 0.35f;
                rb.linearDamping = 0.8f;
                rb.angularDamping = 0.8f;
                rb.useGravity = true;
                rb.isKinematic = false;
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

                root.AddComponent<NetworkTransform>();

                var pickup = root.AddComponent<ItemPickupInteractable>();
                SerializedObject soPickup = new SerializedObject(pickup);
                soPickup.FindProperty("itemId")?.SetValue("item_strong_heal");
                soPickup.FindProperty("itemName")?.SetValue("Thuốc Chữa Trị Mạnh");
                soPickup.FindProperty("promptMessage")?.SetValue("Nhặt Thuốc Chữa Trị Mạnh [E]");
                soPickup.FindProperty("amount")?.SetIntValue(1);
                soPickup.FindProperty("holdDuration")?.SetFloatValue(0.5f);
                soPickup.FindProperty("maxInteractionDistance")?.SetFloatValue(3.0f);
                soPickup.FindProperty("simulatePhysicsOnSpawn")?.SetBoolValue(true);
                soPickup.ApplyModifiedPropertiesWithoutUndo();

                // 2. Tạo Visual Node
                GameObject visual = new GameObject("Model_Visual");
                visual.transform.SetParent(root.transform, false);

                GameObject modelInstance = Object.Instantiate(fbxAsset, visual.transform);
                modelInstance.name = "Model_Mesh";

                foreach (var col in modelInstance.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(col);

                // Căn chỉnh tâm model về 0
                modelInstance.transform.localPosition = -combined.center;
                modelInstance.transform.localRotation = Quaternion.identity;
                modelInstance.transform.localScale = Vector3.one;

                visual.transform.localScale = Vector3.one * scaleFactor;
                // Đặt đáy lọ thuốc tiếp xúc sàn nhà tại Y = 0
                float halfH = (combined.size.y * scaleFactor) * 0.5f;
                visual.transform.localPosition = new Vector3(0f, halfH, 0f);

                // 3. BoxCollider bọc gọn lọ thuốc
                var box = root.AddComponent<BoxCollider>();
                Vector3 scaledSize = combined.size * scaleFactor;
                box.size = new Vector3(Mathf.Max(scaledSize.x, 0.08f), Mathf.Max(scaledSize.y, 0.14f), Mathf.Max(scaledSize.z, 0.08f));
                box.center = new Vector3(0f, halfH, 0f);

                // 4. Lưu Prefab
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log($"[StrongHealSetup] Đã tạo thành công Pickup Prefab tại: {prefabPath}");

                // 5. Cập nhật Item_StrongHeal.asset
                string itemDataPath = "Assets/Prefab/Invertory/ItemData/Item_StrongHeal.asset";
                ItemData strongData = AssetDatabase.LoadAssetAtPath<ItemData>(itemDataPath);
                if (strongData != null)
                {
                    SerializedObject soData = new SerializedObject(strongData);
                    soData.FindProperty("itemName")?.SetValue("Thuốc Chữa Trị Mạnh");
                    soData.FindProperty("description")?.SetValue("Dược phẩm cấp cao nhất. Hồi ngay 70 HP (bỏ qua giảm hồi máu), kích hoạt Tái Tạo Sinh Học hồi thêm 2 HP/giây trong 15s (tổng +30 HP), xóa Chảy Máu và giảm 1 cấp Cơn Sốt.");
                    soData.FindProperty("actionType")?.SetIntValue(1); // Consumable
                    soData.FindProperty("itemType")?.SetIntValue(0);   // Consumable
                    soData.FindProperty("maxStack")?.SetIntValue(2);
                    soData.FindProperty("animPose")?.SetIntValue(1);

                    // Gán icon
                    string iconPath = "Assets/Prefab/Invertory/Icons/Icon_StrongHeal.png";
                    Sprite iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
                    if (iconSprite != null)
                    {
                        soData.FindProperty("icon")?.SetObjectReference(iconSprite);
                    }

                    // Gán dropPrefab
                    GameObject savedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                    if (savedPrefab != null)
                    {
                        soData.FindProperty("dropPrefab")?.SetObjectReference(savedPrefab.GetComponent<NetworkObject>());
                    }

                    // Offset cầm tay
                    soData.FindProperty("heldPositionOffset")?.SetVector3Value(new Vector3(0.03f, 0.04f, 0.06f));
                    soData.FindProperty("heldRotationOffset")?.SetVector3Value(new Vector3(10f, 45f, 0f));
                    soData.FindProperty("heldScale")?.SetFloatValue(1.0f);

                    soData.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(strongData);
                    Debug.Log($"[StrongHealSetup] Đã cập nhật ItemData tại: {itemDataPath}");
                }

                AssetDatabase.SaveAssets();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void SetValue(this SerializedProperty prop, string val)
        {
            if (prop != null) prop.stringValue = val;
        }

        private static void SetIntValue(this SerializedProperty prop, int val)
        {
            if (prop != null) prop.intValue = val;
        }

        private static void SetFloatValue(this SerializedProperty prop, float val)
        {
            if (prop != null) prop.floatValue = val;
        }

        private static void SetBoolValue(this SerializedProperty prop, bool val)
        {
            if (prop != null) prop.boolValue = val;
        }

        private static void SetVector3Value(this SerializedProperty prop, Vector3 val)
        {
            if (prop != null) prop.vector3Value = val;
        }

        private static void SetObjectReference(this SerializedProperty prop, Object obj)
        {
            if (prop != null) prop.objectReferenceValue = obj;
        }
    }
}
