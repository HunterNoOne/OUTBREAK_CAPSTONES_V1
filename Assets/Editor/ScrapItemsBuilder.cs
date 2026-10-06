using System.IO;
using Fusion;
using Outbreak.Interaction;
using Outbreak.Inventory;
using UnityEditor;
using UnityEngine;

namespace OUTBREAK.Editor
{
    public static class ScrapItemsBuilder
    {
        private const string PrefabFolder = "Assets/Prefab/Invertory";
        private const string ItemDataFolder = "Assets/Prefab/Invertory/ItemData";
        private const string IconsFolder = "Assets/Prefab/Invertory/Icons";

        [MenuItem("OUTBREAK/Setup/Build 3 Scrap Items (Coins, Battery, Wires)")]
        public static void BuildAll()
        {
            if (!Directory.Exists(PrefabFolder)) Directory.CreateDirectory(PrefabFolder);
            if (!Directory.Exists(ItemDataFolder)) Directory.CreateDirectory(ItemDataFolder);

            AssetDatabase.Refresh();

            // 1. Build Gold Coin
            GameObject coinModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/item/gold-coin/source/coin.glb");
            Sprite coinIcon = AssetDatabase.LoadAssetAtPath<Sprite>(IconsFolder + "/Icon_GoldCoin.png");
            NetworkObject coinPrefab = BuildPickup(
                "Item_GoldCoin_Pickup",
                "item_gold_coin",
                "Đồng Xu Cổ",
                coinModel,
                targetMaxDim: 0.10f,
                customRotation: Quaternion.Euler(90f, 0f, 0f),
                mass: 0.8f,
                useSphereCollider: true,
                sphereRadius: 0.055f
            );
            ItemData coinData = CreateOrUpdateItemData(
                "item_gold_coin",
                "item_gold_coin",
                "Đồng Xu Cổ",
                "Đồng xu cổ giá trị cao. Không thể sử dụng trực tiếp, dùng để bán cho Holo-Shop lấy lượng lớn Coin.",
                coinIcon,
                maxStack: 20,
                coinPrefab,
                heldScale: 0.1f
            );

            // 2. Build Scrap Battery
            GameObject batteryModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/item/battery-fallout/source/Battery_2.fbx");
            Sprite batteryIcon = AssetDatabase.LoadAssetAtPath<Sprite>(IconsFolder + "/Icon_ScrapBattery.png");
            NetworkObject batteryPrefab = BuildPickup(
                "Item_ScrapBattery_Pickup",
                "item_scrap_battery",
                "Pin Phế Liệu",
                batteryModel,
                targetMaxDim: 0.22f,
                customRotation: Quaternion.identity,
                mass: 1.2f,
                useSphereCollider: false,
                minThickness: 0.14f
            );
            ItemData batteryData = CreateOrUpdateItemData(
                "item_scrap_battery",
                "item_scrap_battery",
                "Pin Phế Liệu",
                "Lõi pin hỏng còn sót chút dung lượng. Dùng để bán lấy Coin hoặc làm linh kiện sửa chữa.",
                batteryIcon,
                maxStack: 5,
                batteryPrefab,
                heldScale: 0.25f
            );

            // 3. Build Scrap Wires
            GameObject wiresModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/item/bunch-of-electric-wires/source/Electric wires.fbx");
            Sprite wiresIcon = AssetDatabase.LoadAssetAtPath<Sprite>(IconsFolder + "/Icon_ScrapWires.png");
            NetworkObject wiresPrefab = BuildPickup(
                "Item_ScrapWires_Pickup",
                "item_scrap_wires",
                "Cuộn Dây Điện Cũ",
                wiresModel,
                targetMaxDim: 0.32f,
                customRotation: Quaternion.identity,
                mass: 1.0f,
                useSphereCollider: false,
                minThickness: 0.10f
            );
            ItemData wiresData = CreateOrUpdateItemData(
                "item_scrap_wires",
                "item_scrap_wires",
                "Cuộn Dây Điện Cũ",
                "Bó dây điện phế thải nhặt được trong cơ sở. Dùng để quy đổi ra Coin tại trạm tiếp tế.",
                wiresIcon,
                maxStack: 5,
                wiresPrefab,
                heldScale: 0.3f
            );

            // 4. Register to ItemDatabase
            RegisterToDatabase(coinData, batteryData, wiresData);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ScrapItemsBuilder] Đã hoàn thành cấu hình 3 phế phẩm (Gold Coin, Scrap Battery, Scrap Wires) thành công!");
        }

        private static NetworkObject BuildPickup(
            string prefabName,
            string itemId,
            string itemName,
            GameObject modelAsset,
            float targetMaxDim,
            Quaternion customRotation,
            float mass,
            bool useSphereCollider = false,
            float sphereRadius = 0.05f,
            float minThickness = 0.06f)
        {
            string savePath = $"{PrefabFolder}/{prefabName}.prefab";
            GameObject root = new GameObject(prefabName);
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            try
            {
                // NetworkObject
                var netObj = root.AddComponent<NetworkObject>();

                // Rigidbody chuẩn hóa
                var rb = root.AddComponent<Rigidbody>();
                rb.mass = mass;
                rb.linearDamping = 0.8f;
                rb.angularDamping = 0.8f;
                rb.interpolation = RigidbodyInterpolation.None;
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

                // ItemPickupInteractable
                var pickup = root.AddComponent<ItemPickupInteractable>();
                SerializedObject so = new SerializedObject(pickup);
                so.FindProperty("itemId").stringValue = itemId;
                so.FindProperty("itemName").stringValue = itemName;
                so.FindProperty("amount").intValue = 1;
                so.FindProperty("maxInteractionDistance").floatValue = 3.5f;
                so.FindProperty("holdDuration").floatValue = 0.5f;
                so.FindProperty("promptMessage").stringValue = "Nhặt [E]";
                so.ApplyModifiedPropertiesWithoutUndo();

                // NetworkTransform
                var netTransform = root.AddComponent<NetworkTransform>();

                // InteractableOutline
                root.AddComponent<InteractableOutline>();

                // Visual Child
                GameObject visual = null;
                if (modelAsset != null)
                {
                    visual = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root.transform);
                    PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    visual.name = "Model";
                    visual.transform.localPosition = Vector3.zero;
                    visual.transform.localRotation = customRotation;

                    // Tính kích thước bounding box và scale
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

                        // Căn chỉnh tâm mesh (Pivot Centering):
                        // Đo lại bounds sau khi scale, dịch chuyển Model con để tâm hình học nằm chính xác tại (0,0,0) của Root cha
                        Bounds scaledBounds = renderers[0].bounds;
                        for (int i = 1; i < renderers.Length; i++)
                        {
                            scaledBounds.Encapsulate(renderers[i].bounds);
                        }
                        Vector3 centerOffset = root.transform.InverseTransformPoint(scaledBounds.center);
                        visual.transform.localPosition = -centerOffset;
                    }
                    else
                    {
                        visual.transform.localScale = Vector3.one * targetMaxDim;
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

                // Cấu hình Collider chuẩn hóa
                if (useSphereCollider)
                {
                    var sphere = root.AddComponent<SphereCollider>();
                    sphere.radius = sphereRadius;
                    sphere.center = Vector3.zero;
                }
                else
                {
                    var col = root.AddComponent<BoxCollider>();
                    Renderer[] finalRenderers = visual.GetComponentsInChildren<Renderer>();
                    if (finalRenderers.Length > 0)
                    {
                        Bounds finalBounds = finalRenderers[0].bounds;
                        for (int i = 1; i < finalRenderers.Length; i++)
                        {
                            finalBounds.Encapsulate(finalRenderers[i].bounds);
                        }
                        Vector3 localSize = root.transform.InverseTransformVector(finalBounds.size);
                        col.size = new Vector3(
                            Mathf.Max(Mathf.Abs(localSize.x), 0.06f),
                            Mathf.Max(Mathf.Abs(localSize.y), minThickness),
                            Mathf.Max(Mathf.Abs(localSize.z), minThickness)
                        );
                        col.center = root.transform.InverseTransformPoint(finalBounds.center);
                    }
                    else
                    {
                        col.size = Vector3.one * Mathf.Max(targetMaxDim, minThickness);
                        col.center = Vector3.zero;
                    }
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
            data.itemType = ItemType.Resource; // Unusable
            data.dropPrefab = dropPrefab;
            data.throwForce = 7f;
            data.throwAngle = 12f;
            data.heldScale = heldScale;

            EditorUtility.SetDirty(data);
            return data;
        }

        private static void RegisterToDatabase(params ItemData[] newItems)
        {
            string dbPath = "Assets/Prefab/Invertory/ItemDatabase.asset";
            ItemDatabase db = AssetDatabase.LoadAssetAtPath<ItemDatabase>(dbPath);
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
    }
}
