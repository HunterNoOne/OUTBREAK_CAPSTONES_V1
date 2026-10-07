#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Fusion;
using Outbreak.Interaction;
using Outbreak.Inventory;

namespace Outbreak.EditorTools
{
    public static class CreateGlovePickupPrefab
    {
        private const string ModelPath = "Assets/Prefabs/item/nitrile-glove-box-v2/source/Nitrile_Glove_Box V2/Nitrile Glove Box V2.obj";
        private const string PrefabDir = "Assets/Prefab/Invertory";
        private const string PrefabPath = "Assets/Prefab/Invertory/Item_Gloves_Pickup.prefab";
        private const string ItemDataPath = "Assets/Prefab/Invertory/ItemData/Item_Gloves.asset";
        private const string ItemDatabasePath = "Assets/Prefab/Invertory/ItemDatabase.asset";

        [MenuItem("Outbreak/Items/Create Gloves Pickup Prefab")]
        public static void GeneratePrefab()
        {
            // 1. Tạo Root GameObject
            GameObject root = new GameObject("Item_Gloves_Pickup");
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;
            root.layer = LayerMask.NameToLayer("Default");

            // 2. Tải và tạo Model con
            GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (modelPrefab != null)
            {
                GameObject childModel = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, root.transform);
                childModel.name = "Nitrile_Glove_Box_V2";
                // Chỉnh Scale sao cho kích thước hộp thực tế dài khoảng 0.24m (0.16 * 1.5m = 0.24m)
                childModel.transform.localPosition = new Vector3(0f, 0f, 0f);
                childModel.transform.localRotation = Quaternion.identity;
                childModel.transform.localScale = new Vector3(0.16f, 0.16f, 0.16f);
            }
            else
            {
                Debug.LogWarning($"[CreateGlovePickupPrefab] Không tìm thấy model tại {ModelPath}");
            }

            // 3. Gắn BoxCollider lên Root
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.035f, 0f);
            col.size = new Vector3(0.25f, 0.1f, 0.15f);

            // 4. Gắn Rigidbody lên Root
            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.5f;
            rb.linearDamping = 1f;
            rb.angularDamping = 1f;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.useGravity = true;

            // 5. Gắn Fusion NetworkObject & NetworkTransform
            NetworkObject netObj = root.AddComponent<NetworkObject>();
            NetworkTransform netTransform = root.AddComponent<NetworkTransform>();

            // 6. Gắn ItemPickupInteractable
            ItemPickupInteractable pickup = root.AddComponent<ItemPickupInteractable>();
            SerializedObject serializedPickup = new SerializedObject(pickup);
            serializedPickup.FindProperty("itemId").stringValue = "item_gloves";
            serializedPickup.FindProperty("itemName").stringValue = "Găng Tay Tiệt Trùng";
            serializedPickup.FindProperty("promptMessage").stringValue = "Nhặt Găng Tay [E]";
            serializedPickup.FindProperty("maxInteractionDistance").floatValue = 3.5f;
            serializedPickup.FindProperty("amount").intValue = 1;
            serializedPickup.FindProperty("simulatePhysicsOnSpawn").boolValue = false;
            serializedPickup.ApplyModifiedProperties();

            // 7. Gắn InteractableOutline
            InteractableOutline outline = root.AddComponent<InteractableOutline>();

            // 8. Lưu thành Prefab
            if (!AssetDatabase.IsValidFolder(PrefabDir))
            {
                AssetDatabase.CreateFolder("Assets/Prefab", "Invertory");
            }

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[CreateGlovePickupPrefab] Đã tạo thành công Prefab tại {PrefabPath}!");

            // 9. Cập nhật Item_Gloves.asset trỏ dropPrefab về prefab mới
            ItemData itemData = AssetDatabase.LoadAssetAtPath<ItemData>(ItemDataPath);
            if (itemData != null && savedPrefab != null)
            {
                SerializedObject so = new SerializedObject(itemData);
                so.FindProperty("dropPrefab").objectReferenceValue = savedPrefab.GetComponent<NetworkObject>();
                so.FindProperty("itemType").enumValueIndex = (int)ItemType.Equipment;
                so.FindProperty("actionType").enumValueIndex = (int)ItemActionType.Consumable;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(itemData);
                Debug.Log($"[CreateGlovePickupPrefab] Đã cập nhật dropPrefab cho {ItemDataPath}");
            }

            // 10. Đăng ký vào ItemDatabase nếu chưa có
            ItemDatabase db = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath);
            if (db != null && itemData != null)
            {
                db.AddItem(itemData);
                EditorUtility.SetDirty(db);
                Debug.Log($"[CreateGlovePickupPrefab] Đã đảm bảo Item_Gloves có trong {ItemDatabasePath}");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }
}
#endif
