using System.IO;
using Fusion;
using Outbreak.Interaction;
using Outbreak.Inventory;
using UnityEditor;
using UnityEngine;

namespace OUTBREAK.Editor
{
    [InitializeOnLoad]
    public static class ElectricPistolSetupEditor
    {
        private const string PrefabFolder = "Assets/Prefab/Invertory/ItemModel3D";
        private const string ItemDataFolder = "Assets/Prefab/Invertory/ItemData";
        private const string IconsFolder = "Assets/Prefab/Invertory/Icons";

        static ElectricPistolSetupEditor()
        {
            EditorApplication.delayCall += () =>
            {
                if (!IsBuilt())
                {
                    Debug.Log("<color=#00F5FF><b>[ElectricPistolSetupEditor]</b></color> Phát hiện Prefab Súng Điện chưa có Model 3D -> Đang tự động dựng Model...");
                    BuildElectricPistol();
                }
            };
        }

        public static bool IsBuilt()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/Item_ElectricPistol_Pickup.prefab");
            if (prefab == null) return false;
            var renderers = prefab.GetComponentsInChildren<Renderer>(true);
            return renderers != null && renderers.Length > 0;
        }

        [MenuItem("OUTBREAK/Items/Setup Electric Pistol (3D Model, Data, Database)")]
        public static void BuildElectricPistol()
        {
            // Thoát khỏi Prefab Mode nếu người chơi đang mở xem prefab
            var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null)
            {
                UnityEditor.SceneManagement.StageUtility.GoToMainStage();
            }

            if (!Directory.Exists(PrefabFolder)) Directory.CreateDirectory(PrefabFolder);
            if (!Directory.Exists(ItemDataFolder)) Directory.CreateDirectory(ItemDataFolder);

            // 1. Load Model FBX và Material
            string modelPath = "Assets/Prefabs/item/electric-pistol/source/4.fbx";
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelAsset == null)
            {
                Debug.LogError($"[ElectricPistolSetupEditor] Không tìm thấy model FBX tại: {modelPath}");
                return;
            }

            Material gunMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Prefabs/item/electric-pistol/textures/Gun.mat");
            Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconsFolder}/Icon_ElectricPistol.png");

            // 2. Dựng Prefab World Pickup
            string prefabSavePath = $"{PrefabFolder}/Item_ElectricPistol_Pickup.prefab";
            GameObject root = new GameObject("Item_ElectricPistol_Pickup");
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            try
            {
                // Network Components
                var netObj = root.AddComponent<NetworkObject>();
                var rb = root.AddComponent<Rigidbody>();
                rb.mass = 1.2f;
                rb.linearDamping = 0.8f;
                rb.angularDamping = 0.8f;
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

                root.AddComponent<NetworkTransform>();

                // ItemPickupInteractable
                var pickup = root.AddComponent<ItemPickupInteractable>();
                SerializedObject soPickup = new SerializedObject(pickup);
                soPickup.FindProperty("itemId")?.SetStringValue("item_electric_pistol");
                soPickup.FindProperty("itemName")?.SetStringValue("Súng Điện Tê Liệt");
                soPickup.FindProperty("promptMessage")?.SetStringValue("Nhặt Súng Điện [E]");
                soPickup.FindProperty("amount")?.SetIntValue(1);
                soPickup.FindProperty("holdDuration")?.SetFloatValue(0.4f);
                soPickup.FindProperty("maxInteractionDistance")?.SetFloatValue(3.0f);
                soPickup.FindProperty("simulatePhysicsOnSpawn")?.SetBoolValue(true);
                soPickup.ApplyModifiedPropertiesWithoutUndo();

                // Tạo Model_Visual child
                GameObject visual = null;
                if (modelAsset != null)
                {
                    // Dùng PrefabUtility để giữ nguyên Mesh và Material reference từ FBX
                    if (PrefabUtility.IsPartOfAnyPrefab(modelAsset) || PrefabUtility.IsPartOfModelPrefab(modelAsset))
                    {
                        visual = PrefabUtility.InstantiatePrefab(modelAsset, root.transform) as GameObject;
                        if (visual != null)
                        {
                            PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                        }
                    }
                    
                    if (visual == null)
                    {
                        visual = Object.Instantiate(modelAsset, root.transform);
                    }
                    visual.name = "Model_Visual";

                    // Gán material HDRP Lit nếu có
                    if (gunMat != null)
                    {
                        foreach (var mr in visual.GetComponentsInChildren<MeshRenderer>(true))
                        {
                            mr.sharedMaterial = gunMat;
                        }
                    }

                    // Tính toán Bounds và chuẩn hóa kích thước súng (~0.26m)
                    Renderer[] renderers = visual.GetComponentsInChildren<Renderer>();
                    if (renderers.Length > 0)
                    {
                        Bounds b = renderers[0].bounds;
                        for (int i = 1; i < renderers.Length; i++)
                        {
                            b.Encapsulate(renderers[i].bounds);
                        }

                        float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                        float targetLength = 0.26f;
                        if (maxDim > 0.001f)
                        {
                            float scaleFactor = targetLength / maxDim;
                            visual.transform.localScale = Vector3.one * scaleFactor;
                        }

                        // Căn chỉnh tâm mesh (Pivot Centering)
                        Bounds scaledBounds = renderers[0].bounds;
                        for (int i = 1; i < renderers.Length; i++)
                        {
                            scaledBounds.Encapsulate(renderers[i].bounds);
                        }
                        Vector3 centerOffset = root.transform.InverseTransformPoint(scaledBounds.center);
                        visual.transform.localPosition = -centerOffset;
                    }

                    // Xóa các collider con thừa từ model FBX
                    foreach (var col in visual.GetComponentsInChildren<Collider>(true))
                    {
                        Object.DestroyImmediate(col);
                    }
                }

                // BoxCollider bao quanh thân súng
                var boxCol = root.AddComponent<BoxCollider>();
                boxCol.size = new Vector3(0.12f, 0.20f, 0.30f);
                boxCol.center = Vector3.zero;

                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabSavePath);
                NetworkObject savedNetObj = savedPrefab.GetComponent<NetworkObject>();

                // 3. Tạo/Cập nhật ScriptableObject ItemData
                string dataPath = $"{ItemDataFolder}/Item_ElectricPistol.asset";
                ItemData itemData = AssetDatabase.LoadAssetAtPath<ItemData>(dataPath);
                if (itemData == null)
                {
                    itemData = ScriptableObject.CreateInstance<ItemData>();
                    AssetDatabase.CreateAsset(itemData, dataPath);
                }

                SerializedObject soData = new SerializedObject(itemData);
                soData.FindProperty("itemId")?.SetStringValue("item_electric_pistol");
                soData.FindProperty("itemName")?.SetStringValue("Súng Điện Tê Liệt");
                soData.FindProperty("description")?.SetStringValue("Bắn tia điện thẳng tâm ngắm, gây tê liệt mục tiêu trong 4 giây.");
                soData.FindProperty("icon")?.SetObjectReferenceValue(icon);
                soData.FindProperty("itemType")?.SetEnumValue((int)ItemType.Weapon);
                soData.FindProperty("actionType")?.SetEnumValue((int)ItemActionType.Equippable);
                soData.FindProperty("equipSlot")?.SetEnumValue((int)EquipSlot.Hand);
                soData.FindProperty("maxStack")?.SetIntValue(1);
                soData.FindProperty("dropPrefab")?.SetObjectReferenceValue(savedNetObj);
                soData.FindProperty("equipPrefab")?.SetObjectReferenceValue(savedPrefab);

                // Cấu hình Pose Đèn Pin (animPose = 0) và Offset trên tay
                soData.FindProperty("animPose")?.SetIntValue(0);
                soData.FindProperty("heldPositionOffset")?.SetVector3Value(new Vector3(0.0297f, 0.008f, 0.0023f));
                soData.FindProperty("heldRotationOffset")?.SetVector3Value(new Vector3(-114.625f, 90.179f, -85.339f));
                soData.FindProperty("heldScale")?.SetFloatValue(0.45f);

                soData.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(itemData);

                // 4. Đăng ký vào ItemDatabase
                RegisterToDatabase(itemData);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("<color=#00FFA3><b>[ElectricPistolSetupEditor]</b></color> Thiết lập thành công Súng Điện (Prefab + ItemData + Database)!");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void RegisterToDatabase(ItemData item)
        {
            ItemDatabase db = AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/Prefab/Invertory/ItemDatabase.asset");
            if (db == null || item == null) return;

            SerializedObject so = new SerializedObject(db);
            SerializedProperty itemsProp = so.FindProperty("items");
            if (itemsProp == null) return;

            bool exists = false;
            for (int i = 0; i < itemsProp.arraySize; i++)
            {
                if (itemsProp.GetArrayElementAtIndex(i).objectReferenceValue == item)
                {
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                int idx = itemsProp.arraySize;
                itemsProp.InsertArrayElementAtIndex(idx);
                itemsProp.GetArrayElementAtIndex(idx).objectReferenceValue = item;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(db);
                Debug.Log($"<color=#00FFA3>[ElectricPistolSetupEditor]</color> Đã đăng ký '{item.itemName}' vào ItemDatabase.asset!");
            }
        }

        private static void SetStringValue(this SerializedProperty prop, string value)
        {
            if (prop != null) prop.stringValue = value;
        }

        private static void SetIntValue(this SerializedProperty prop, int value)
        {
            if (prop != null) prop.intValue = value;
        }

        private static void SetFloatValue(this SerializedProperty prop, float value)
        {
            if (prop != null) prop.floatValue = value;
        }

        private static void SetBoolValue(this SerializedProperty prop, bool value)
        {
            if (prop != null) prop.boolValue = value;
        }

        private static void SetVector3Value(this SerializedProperty prop, Vector3 value)
        {
            if (prop != null) prop.vector3Value = value;
        }

        private static void SetEnumValue(this SerializedProperty prop, int value)
        {
            if (prop != null) prop.enumValueIndex = value;
        }

        private static void SetObjectReferenceValue(this SerializedProperty prop, Object value)
        {
            if (prop != null) prop.objectReferenceValue = value;
        }
    }
}
