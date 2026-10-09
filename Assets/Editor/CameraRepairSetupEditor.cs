#if UNITY_EDITOR
using System.IO;
using Fusion;
using Outbreak.Interaction;
using Outbreak.Inventory;
using Outbreak.CameraRepairTask;
using UnityEditor;
using UnityEngine;

namespace OUTBREAK.Editor
{
    /// <summary>
    /// Công cụ Editor tự động thiết lập tất cả Prefab, ItemData và Box cho Nhiệm vụ Sửa Camera:
    /// Menu: OUTBREAK -> Setup -> Setup Camera Repair Items & Prefabs
    /// </summary>
    public static class CameraRepairSetupEditor
    {
        private const string PrefabFolder = "Assets/Prefab/Invertory";
        private const string ItemDataFolder = "Assets/Prefab/Invertory/ItemData";
        private const string ToolModelPath = "Assets/Prefabs/item/tool-repairing/Tool.glb";
        private const string GlassModelPath = "Assets/Prefabs/item/tool-repairing/Security Camera Glass.glb";
        private const string ToolIconPath = "Assets/Prefab/Invertory/Tools.png";
        private const string GlassIconPath = "Assets/Prefab/Invertory/SecurityCameraGlass.png";
        private const string DatabasePath = "Assets/Prefab/Invertory/ItemDatabase.asset";

        [MenuItem("OUTBREAK/Setup/Setup Camera Repair Items & Prefabs")]
        public static void BuildAll()
        {
            if (!Directory.Exists(PrefabFolder)) Directory.CreateDirectory(PrefabFolder);
            if (!Directory.Exists(ItemDataFolder)) Directory.CreateDirectory(ItemDataFolder);

            AssetDatabase.Refresh();

            // 1. Tạo Prefab nhặt ngoài thế giới (World Pickup) từ Tool.glb
            GameObject toolModel = AssetDatabase.LoadAssetAtPath<GameObject>(ToolModelPath);
            Sprite toolIcon = AssetDatabase.LoadAssetAtPath<Sprite>(ToolIconPath);
            NetworkObject toolPickupPrefab = BuildPickup(
                "Item_Tool_Pickup",
                CameraRepairInteraction.ITEM_TOOL_ID,
                "Đồ Nghề Sửa Chữa",
                toolModel,
                targetMaxDim: 0.35f,
                customRotation: Quaternion.identity,
                mass: 1.5f
            );

            // 2. Tạo ItemData cho Đồ Nghề
            ItemData toolData = CreateOrUpdateItemData(
                "Item_Tool",
                CameraRepairInteraction.ITEM_TOOL_ID,
                "Đồ Nghề Sửa Chữa",
                "Hộp đồ nghề chuyên dụng để sửa chữa hệ thống camera an ninh và thiết bị cơ sở.",
                toolIcon,
                maxStack: 1,
                toolPickupPrefab,
                heldScale: 0.35f
            );

            // 3. Tạo Prefab nhặt ngoài thế giới từ Security Camera Glass.glb
            GameObject glassModel = AssetDatabase.LoadAssetAtPath<GameObject>(GlassModelPath);
            Sprite glassIcon = AssetDatabase.LoadAssetAtPath<Sprite>(GlassIconPath);
            NetworkObject glassPickupPrefab = BuildPickup(
                "Item_CameraGlass_Pickup",
                CameraRepairInteraction.ITEM_GLASS_ID,
                "Lớp Kính Camera",
                glassModel,
                targetMaxDim: 0.28f,
                customRotation: Quaternion.Euler(90f, 0f, 0f),
                mass: 0.6f
            );

            // 4. Tạo ItemData cho Kính Camera
            ItemData glassData = CreateOrUpdateItemData(
                "Item_CameraGlass",
                CameraRepairInteraction.ITEM_GLASS_ID,
                "Lớp Kính Camera",
                "Lớp kính quang học bảo vệ mắt camera an ninh. Dùng để thay thế kính camera bị vỡ.",
                glassIcon,
                maxStack: 1,
                glassPickupPrefab,
                heldScale: 0.45f
            );

            // 5. Đăng ký cả 2 ItemData vào ItemDatabase
            RegisterToDatabase(toolData, glassData);

            // 6. Tạo 2 Prefab Hộp 3D Cube (Supply Box) - KHÔNG CẦN CANVAS
            BuildSupplyBoxPrefab("Box_ToolSupply", SupplyItemType.Tool, "Hộp Đồ Nghề", toolIcon, new Color(0.9f, 0.45f, 0.2f));
            BuildSupplyBoxPrefab("Box_GlassSupply", SupplyItemType.CameraGlass, "Hộp Kính Camera", glassIcon, new Color(0.2f, 0.65f, 0.95f));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[CameraRepairSetupEditor] ĐÃ THIẾT LẬP THÀNH CÔNG 100% TẤT CẢ PREFAB, ITEM DATA VÀ SUPPLY BOX CHO NHIỆM VỤ SỬA CAMERA!");
            EditorUtility.DisplayDialog("Thành Công", "Đã khởi tạo hoàn tất:\n- 2 World Pickup Prefabs (Tool & Camera Glass)\n- 2 ItemData Assets (đã vào ItemDatabase)\n- 2 Hộp Supply Box 3D Cube (Không Canvas)", "OK");
        }

        private static NetworkObject BuildPickup(
            string prefabName,
            string itemId,
            string itemName,
            GameObject modelAsset,
            float targetMaxDim,
            Quaternion customRotation,
            float mass)
        {
            string savePath = $"{PrefabFolder}/{prefabName}.prefab";
            GameObject root = new GameObject(prefabName);
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            try
            {
                var netObj = root.AddComponent<NetworkObject>();

                var rb = root.AddComponent<Rigidbody>();
                rb.mass = mass;
                rb.linearDamping = 0.8f;
                rb.angularDamping = 0.8f;
                rb.interpolation = RigidbodyInterpolation.None;
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

                var pickup = root.AddComponent<ItemPickupInteractable>();
                SerializedObject so = new SerializedObject(pickup);
                so.FindProperty("itemId").stringValue = itemId;
                so.FindProperty("itemName").stringValue = itemName;
                so.FindProperty("amount").intValue = 1;
                so.FindProperty("maxInteractionDistance").floatValue = 3.5f;
                so.FindProperty("holdDuration").floatValue = 0f;
                so.FindProperty("promptMessage").stringValue = $"Nhặt {itemName} [E]";
                so.ApplyModifiedPropertiesWithoutUndo();

                root.AddComponent<NetworkTransform>();
                root.AddComponent<InteractableOutline>();

                GameObject visual = null;
                if (modelAsset != null)
                {
                    visual = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root.transform);
                    PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    visual.name = "Model";
                    visual.transform.localPosition = Vector3.zero;
                    visual.transform.localRotation = customRotation;

                    Renderer[] renderers = visual.GetComponentsInChildren<Renderer>();
                    if (renderers.Length > 0)
                    {
                        Bounds bounds = renderers[0].bounds;
                        for (int i = 1; i < renderers.Length; i++)
                        {
                            bounds.Encapsulate(renderers[i].bounds);
                        }

                        float currentMax = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
                        if (currentMax > 0.0001f)
                        {
                            float scaleFactor = targetMaxDim / currentMax;
                            visual.transform.localScale = Vector3.one * scaleFactor;
                        }

                        Bounds scaledBounds = renderers[0].bounds;
                        for (int i = 1; i < renderers.Length; i++)
                        {
                            scaledBounds.Encapsulate(renderers[i].bounds);
                        }
                        Vector3 centerOffset = root.transform.InverseTransformPoint(scaledBounds.center);
                        visual.transform.localPosition = -centerOffset;
                    }
                }
                else
                {
                    visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    visual.name = "Model";
                    visual.transform.SetParent(root.transform);
                    visual.transform.localPosition = Vector3.zero;
                    visual.transform.localScale = Vector3.one * targetMaxDim;
                }

                // BoxCollider
                var col = root.AddComponent<BoxCollider>();
                Renderer[] finalRenderers = visual != null ? visual.GetComponentsInChildren<Renderer>() : null;
                if (finalRenderers != null && finalRenderers.Length > 0)
                {
                    Bounds finalBounds = finalRenderers[0].bounds;
                    for (int i = 1; i < finalRenderers.Length; i++)
                    {
                        finalBounds.Encapsulate(finalRenderers[i].bounds);
                    }
                    Vector3 localSize = root.transform.InverseTransformVector(finalBounds.size);
                    col.size = new Vector3(
                        Mathf.Max(Mathf.Abs(localSize.x), 0.12f),
                        Mathf.Max(Mathf.Abs(localSize.y), 0.10f),
                        Mathf.Max(Mathf.Abs(localSize.z), 0.12f)
                    );
                    col.center = root.transform.InverseTransformPoint(finalBounds.center);
                }
                else
                {
                    col.size = Vector3.one * targetMaxDim;
                    col.center = Vector3.zero;
                }

                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);
                return savedPrefab.GetComponent<NetworkObject>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static ItemData CreateOrUpdateItemData(
            string assetFileName,
            string itemId,
            string displayName,
            string description,
            Sprite icon,
            int maxStack,
            NetworkObject dropPrefab,
            float heldScale)
        {
            string path = $"{ItemDataFolder}/{assetFileName}.asset";
            ItemData data = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<ItemData>();
                AssetDatabase.CreateAsset(data, path);
            }

            data.itemId = itemId;
            data.itemName = displayName;
            data.description = description;
            data.icon = icon;
            data.maxStack = maxStack;
            data.itemType = ItemType.Resource;
            data.actionType = ItemActionType.None;
            data.dropPrefab = dropPrefab;
            data.throwForce = 6f;
            data.throwAngle = 10f;
            data.heldScale = heldScale;

            EditorUtility.SetDirty(data);
            return data;
        }

        private static void RegisterToDatabase(params ItemData[] newItems)
        {
            ItemDatabase db = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DatabasePath);
            if (db == null) return;

            foreach (var item in newItems)
            {
                if (item != null)
                {
                    db.AddItem(item);
                }
            }

            EditorUtility.SetDirty(db);
        }

        private static void BuildSupplyBoxPrefab(
            string prefabName,
            SupplyItemType supplyType,
            string boxName,
            Sprite iconSprite,
            Color boxColor)
        {
            string savePath = $"{PrefabFolder}/{prefabName}.prefab";

            // Tạo Cube 3D
            GameObject root = GameObject.CreatePrimitive(PrimitiveType.Cube);
            root.name = prefabName;
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = new Vector3(0.6f, 0.5f, 0.6f);

            try
            {
                // Thêm script tương tác CameraSupplyBoxInteractable
                var boxScript = root.AddComponent<CameraSupplyBoxInteractable>();
                SerializedObject so = new SerializedObject(boxScript);
                so.FindProperty("supplyType").enumValueIndex = (int)supplyType;
                so.FindProperty("interactionDistance").floatValue = 3.5f;
                so.FindProperty("amountPerTake").intValue = 1;
                so.ApplyModifiedPropertiesWithoutUndo();

                // Thêm viền Outline tương tác
                root.AddComponent<InteractableOutline>();

                // Thêm Sprite hiển thị trên hộp (Sprite 3D) - KHÔNG DÙNG CANVAS
                if (iconSprite != null)
                {
                    GameObject spriteChild = new GameObject("Icon_Sprite");
                    spriteChild.transform.SetParent(root.transform, false);
                    spriteChild.transform.localPosition = new Vector3(0f, 0.52f, 0f);
                    spriteChild.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    spriteChild.transform.localScale = Vector3.one * 0.45f;

                    SpriteRenderer sr = spriteChild.AddComponent<SpriteRenderer>();
                    sr.sprite = iconSprite;
                    sr.color = Color.white;
                }

                PrefabUtility.SaveAsPrefabAsset(root, savePath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
#endif
