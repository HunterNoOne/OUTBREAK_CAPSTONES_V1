using UnityEditor;
using UnityEngine;
using Outbreak.Inventory;
using Outbreak.Interaction;
using Fusion;

namespace Outbreak.EditorTools
{
    public static class WalkingStickFixer
    {
        [MenuItem("Outbreak/Items & Crafting/Fix Walking Stick")]
        public static void FixWalkingStick()
        {
            string modelPath = "Assets/Prefabs/item/william-henry-harrison-inaugural-walking-stick/source/whHarrison_inaugurationCane_merged_.25mmRes.obj";
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelAsset == null)
            {
                Debug.LogError($"[WalkingStickFixer] Không tìm thấy model tại: {modelPath}");
                return;
            }

            MeshFilter mf = modelAsset.GetComponentInChildren<MeshFilter>();
            if (mf == null || mf.sharedMesh == null)
            {
                Debug.LogError("[WalkingStickFixer] Model không có MeshFilter/sharedMesh!");
                return;
            }

            Mesh mesh = mf.sharedMesh;
            Bounds rawBounds = mesh.bounds;
            Debug.Log($"[WalkingStickFixer] Raw Mesh Bounds: Center={rawBounds.center}, Size={rawBounds.size}");

            // Chiều dài lớn nhất của gậy trong file gốc
            float rawMaxDim = Mathf.Max(rawBounds.size.x, Mathf.Max(rawBounds.size.y, rawBounds.size.z));
            float targetLength = 0.95f; // Gậy dài ~0.95m chuẩn người cầm
            float scaleFactor = targetLength / rawMaxDim;

            Debug.Log($"[WalkingStickFixer] rawMaxDim={rawMaxDim}, scaleFactor={scaleFactor}");

            string prefabPath = "Assets/Prefab/Invertory/ItemModel3D/Item_WalkingStick_Pickup.prefab";

            // Tạo GameObject gốc đại diện cho Pickup
            GameObject root = new GameObject("Item_WalkingStick_Pickup");
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            try
            {
                // 1. Network Components
                var netObj = root.AddComponent<NetworkObject>();
                var rb = root.AddComponent<Rigidbody>();
                rb.mass = 1.0f;
                rb.linearDamping = 0.8f;
                rb.angularDamping = 0.8f;
                rb.useGravity = true;
                rb.isKinematic = false;
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

                root.AddComponent<NetworkTransform>();

                var pickup = root.AddComponent<ItemPickupInteractable>();
                SerializedObject soPickup = new SerializedObject(pickup);
                soPickup.FindProperty("itemId")?.SetValue("item_walking_stick");
                soPickup.FindProperty("itemName")?.SetValue("Defensive Wooden Bat");
                soPickup.FindProperty("promptMessage")?.SetValue("[E] Pick up Defensive Wooden Bat");
                soPickup.FindProperty("amount")?.SetIntValue(1);
                soPickup.FindProperty("holdDuration")?.SetFloatValue(0.5f);
                soPickup.FindProperty("maxInteractionDistance")?.SetFloatValue(3.0f);
                soPickup.FindProperty("simulatePhysicsOnSpawn")?.SetBoolValue(true);
                soPickup.ApplyModifiedPropertiesWithoutUndo();

                // 2. Tạo Visual Node
                // Cây gậy trong scan gốc dài 977mm, nằm chéo 3D giữa Min(-481.16, 28.22, 372.00) và Max(2.63, 689.24, 904.72).
                // Tâm đối xứng: Center = (-239.267, 358.733, 638.360) mm
                // Vector trục gậy từ Chân gậy -> Chuôi gậy: (0.49511, 0.67649, 0.54519)
                // Ta xoay trục này khớp tuyệt đối với Vector3.forward (0, 0, 1) để gậy nằm ngang trên sàn:
                // Quaternion: x=0.3848192, y=-0.2816415, z=0, w=0.8789722
                GameObject visualContainer = new GameObject("Model_Visual");
                visualContainer.transform.SetParent(root.transform, false);

                // Instantiate model gốc bên trong container
                GameObject modelInstance = Object.Instantiate(modelAsset, visualContainer.transform);
                modelInstance.name = "Model_Mesh";

                // Xóa bỏ mọi collider thừa trong model con
                foreach (var c in modelInstance.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);

                // Đưa tâm mesh về Vector3.zero
                Vector3 meshCenterMm = new Vector3(-239.267f, 358.733f, 638.360f);
                modelInstance.transform.localPosition = -meshCenterMm;
                modelInstance.transform.localRotation = Quaternion.identity;
                modelInstance.transform.localScale = Vector3.one;

                // Scale chuẩn từ mm sang mét (0.001) và xoay gậy nằm ngang theo trục Z
                visualContainer.transform.localScale = Vector3.one * 0.001f;
                visualContainer.transform.localRotation = new Quaternion(0.3848192f, -0.2816415f, 0f, 0.8789722f);

                // Nâng gậy lên 2.5cm để đáy gậy tiếp xúc sàn nhà tại Y = 0
                visualContainer.transform.localPosition = new Vector3(0f, 0.025f, 0f);

                // 3. BoxCollider bọc chính xác thân gậy (dài 0.98m, đường kính ~3cm)
                var box = root.AddComponent<BoxCollider>();
                box.size = new Vector3(0.06f, 0.06f, 0.98f);
                box.center = new Vector3(0f, 0.025f, 0f);

                // 4. Lưu lại Prefab
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log($"[WalkingStickFixer] Đã cập nhật thành công Pickup Prefab tại: {prefabPath}");

                // 5. Đồng thời tạo một Prop Prefab tĩnh không có script mạng để nếu kéo vào map làm trang trí cũng chuẩn
                string propPath = "Assets/Prefabs/item/william-henry-harrison-inaugural-walking-stick/WalkingStick_Prop.prefab";
                GameObject propRoot = new GameObject("WalkingStick_Prop");
                propRoot.transform.position = Vector3.zero;
                propRoot.transform.rotation = Quaternion.identity;
                var propVisual = Object.Instantiate(visualContainer, propRoot.transform);
                propVisual.name = "Model_Visual";
                var propCol = propRoot.AddComponent<BoxCollider>();
                propCol.size = box.size;
                propCol.center = box.center;
                PrefabUtility.SaveAsPrefabAsset(propRoot, propPath);
                Object.DestroyImmediate(propRoot);
                Debug.Log($"[WalkingStickFixer] Đã tạo thành công Prop Prefab tại: {propPath}");

                // 6. Cập nhật ItemData: Chuôi gậy nằm ở +Z (khoảng +0.48m từ tâm)
                // Cầm tay thì lùi Z về -0.40m để bàn tay nắm đúng chuôi gậy
                string itemDataPath = "Assets/Prefab/Invertory/ItemData/item_walking_stick.asset";
                ItemData stickData = AssetDatabase.LoadAssetAtPath<ItemData>(itemDataPath);
                if (stickData != null)
                {
                    SerializedObject soData = new SerializedObject(stickData);
                    soData.FindProperty("heldPositionOffset")?.SetVector3Value(new Vector3(0.04f, 0.02f, -0.40f));
                    soData.FindProperty("heldRotationOffset")?.SetVector3Value(new Vector3(15f, 0f, -10f));
                    soData.FindProperty("heldScale")?.SetFloatValue(1.0f);
                    soData.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(stickData);
                    Debug.Log($"[WalkingStickFixer] Đã cập nhật ItemData tại: {itemDataPath}");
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
    }
}
