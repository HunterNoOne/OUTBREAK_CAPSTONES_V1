using System.IO;
using Fusion;
using Outbreak.Interaction;
using Outbreak.Inventory;
using UnityEditor;
using UnityEngine;

namespace OUTBREAK.Editor
{
    /// <summary>
    /// Builder tự động hóa dựng 4 Prefab Pickup chuẩn Root-Wrapper, tạo Icon và cấu hình ItemData:
    /// 1. Vắc-xin Hạ Sốt (item_vaccine_fever)
    /// 2. Vắc-xin Đặc Hiệu (item_vaccine_ultra)
    /// 3. Gậy Gỗ Cận Chiến (item_walking_stick)
    /// 4. Vỉ Thuốc Paracetamol (item_paracetamol)
    /// </summary>
    [InitializeOnLoad]
    public static class FourNewItemsBuilder
    {
        private const string PrefabFolder = "Assets/Prefab/Invertory/ItemModel3D";
        private const string ItemDataFolder = "Assets/Prefab/Invertory/ItemData";
        private const string IconsFolder = "Assets/Prefab/Invertory/Icons";

        static FourNewItemsBuilder()
        {
            EditorApplication.delayCall += () =>
            {
                // Tự động kiểm tra và build nếu 4 item chưa có đầy đủ trong ItemDatabase
                if (!IsAlreadyBuilt())
                {
                    Debug.Log("<color=#00FFA3><b>[FourNewItemsBuilder]</b></color> Phát hiện chưa khởi tạo đủ 4 item mới -> Đang tự động build...");
                    BuildAll();
                }
            };
        }

        public static bool IsAlreadyBuilt()
        {
            ItemDatabase db = AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/Prefab/Invertory/ItemDatabase.asset");
            if (db == null) return false;
            return db.GetById("item_vaccine_fever") != null &&
                   db.GetById("item_vaccine_ultra") != null &&
                   db.GetById("item_walking_stick") != null &&
                   db.GetById("item_paracetamol") != null;
        }

        [MenuItem("OUTBREAK/Setup/Build 4 New Items (Vaccine Fever, Ultra, Stick, Paracetamol)")]
        public static void BuildAll()
        {
            if (!Directory.Exists(PrefabFolder)) Directory.CreateDirectory(PrefabFolder);
            if (!Directory.Exists(ItemDataFolder)) Directory.CreateDirectory(ItemDataFolder);
            if (!Directory.Exists(IconsFolder)) Directory.CreateDirectory(IconsFolder);

            // 1. Tạo các Icon chuyên biệt nếu chưa có
            EnsureIcons();
            AssetDatabase.Refresh();

            // 2. Build 1: Vắc-xin Hạ Sốt
            GameObject feverModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/item/syringe/source/syringe_v2.fbx");
            Sprite feverIcon = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconsFolder}/Icon_VaccineFever.png") 
                               ?? AssetDatabase.LoadAssetAtPath<Sprite>($"{IconsFolder}/Vaccine_Icon.png");
            NetworkObject feverPrefab = BuildPickup(
                "Item_VaccineFever_Pickup",
                "item_vaccine_fever",
                "Ống Tiêm Hạ Sốt",
                feverModel,
                targetMaxDim: 0.18f,
                customRotation: Quaternion.Euler(0f, 0f, 45f),
                mass: 0.4f
            );
            ItemData feverData = CreateOrUpdateItemData(
                "item_vaccine_fever",
                "item_vaccine_fever",
                "Ống Tiêm Hạ Sốt",
                "Vắc-xin hạ thân nhiệt và ức chế virus cúm. Tiêm vào xóa bỏ ngay lập tức mọi cấp độ của Cơn Sốt (Fever) và hồi 20 Thể lực.",
                feverIcon,
                ItemType.Consumable,
                ItemActionType.Consumable,
                EquipSlot.None,
                maxStack: 2,
                feverPrefab,
                heldScale: 0.2f,
                animPose: 1
            );

            // 3. Build 2: Vắc-xin Đặc Hiệu Cứu Viện (Win Game)
            GameObject ultraModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/item/syringe ultra/source/Syringe.obj/Syringe.obj");
            Sprite ultraIcon = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconsFolder}/Icon_VaccineUltra.png")
                               ?? AssetDatabase.LoadAssetAtPath<Sprite>($"{IconsFolder}/Vaccine_Icon.png");
            NetworkObject ultraPrefab = BuildPickup(
                "Item_VaccineUltra_Pickup",
                "item_vaccine_ultra",
                "Vắc-xin Đặc Hiệu",
                ultraModel,
                targetMaxDim: 0.22f,
                customRotation: Quaternion.Euler(0f, 0f, 30f),
                mass: 0.5f
            );
            ItemData ultraData = CreateOrUpdateItemData(
                "item_vaccine_ultra",
                "item_vaccine_ultra",
                "Vắc-xin Đặc Hiệu",
                "Huyết thanh kháng nguyên đặc hiệu tối thượng. Tiêm cự ly gần (1.8m) vào Infected để thanh lọc mầm bệnh. Khi giải cứu hết toàn bộ quái vật sẽ kích hoạt CHIẾN THẮNG TRẬN ĐẤU!",
                ultraIcon,
                ItemType.Consumable,
                ItemActionType.Consumable,
                EquipSlot.None,
                maxStack: 1,
                ultraPrefab,
                heldScale: 0.22f,
                animPose: 1
            );

            // 4. Build 3: Gậy Gỗ Phòng Vệ Cận Chiến
            GameObject stickModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/item/william-henry-harrison-inaugural-walking-stick/source/whHarrison_inaugurationCane_merged_.25mmRes.obj");
            Sprite stickIcon = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconsFolder}/Icon_WalkingStick.png");
            NetworkObject stickPrefab = BuildPickup(
                "Item_WalkingStick_Pickup",
                "item_walking_stick",
                "Gậy Gỗ Phòng Vệ",
                stickModel,
                targetMaxDim: 0.95f,
                customRotation: Quaternion.Euler(0f, 0f, 0f),
                mass: 1.1f,
                minThickness: 0.08f
            );
            ItemData stickData = CreateOrUpdateItemData(
                "item_walking_stick",
                "item_walking_stick",
                "Gậy Gỗ Phòng Vệ",
                "Gậy đi bộ bằng gỗ sồi chắc chắn. Cầm trên tay bấm chuột trái để vung đập: Gây choáng (Stun) Infected 0.5s, giãn cách 1.0s giữa các đòn đánh, tiêu hao 35 Thể lực.",
                stickIcon,
                ItemType.Weapon,
                ItemActionType.Equippable,
                EquipSlot.Hand,
                maxStack: 1,
                stickPrefab,
                heldScale: 0.75f,
                animPose: 2,
                heldPositionOffset: new Vector3(0.04f, 0.48f, 0.06f),
                heldRotationOffset: new Vector3(75f, 0f, -15f)
            );

            // 5. Build 4: Vỉ Thuốc Paracetamol
            GameObject paraModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/item/generic-paracetamol-pill-pack/source/paracetamol.fbx");
            Sprite paraIcon = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconsFolder}/Icon_Paracetamol.png");
            NetworkObject paraPrefab = BuildPickup(
                "Item_Paracetamol_Pickup",
                "item_paracetamol",
                "Vỉ Thuốc Paracetamol",
                paraModel,
                targetMaxDim: 0.14f,
                customRotation: Quaternion.Euler(0f, 0f, 0f),
                mass: 0.3f,
                minThickness: 0.04f
            );
            ItemData paraData = CreateOrUpdateItemData(
                "item_paracetamol",
                "item_paracetamol",
                "Vỉ Thuốc Paracetamol",
                "Vỉ thuốc hạ nhiệt giảm đau nhanh. Uống 1 viên làm hạ ngay lập tức 2 bậc Cơn Sốt (Fever), giúp ổn định lại thể lực và nhịp thở.",
                paraIcon,
                ItemType.Consumable,
                ItemActionType.Consumable,
                EquipSlot.None,
                maxStack: 5,
                paraPrefab,
                heldScale: 0.15f,
                animPose: 1
            );

            // 6. Đăng ký toàn bộ vào ItemDatabase
            RegisterToDatabase(feverData, ultraData, stickData, paraData);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=#00FFA3><b>[FourNewItemsBuilder]</b></color> Đã hoàn tất khởi tạo và chuẩn hóa 4 vật phẩm thành công!");
        }

        private static void EnsureIcons()
        {
            CreateIconIfMissing($"{IconsFolder}/Icon_VaccineFever.png", new Color(0.1f, 0.75f, 0.95f), "FEVER");
            CreateIconIfMissing($"{IconsFolder}/Icon_VaccineUltra.png", new Color(1.0f, 0.85f, 0.2f), "ULTRA");
            CreateIconIfMissing($"{IconsFolder}/Icon_WalkingStick.png", new Color(0.65f, 0.42f, 0.22f), "CANE");
            CreateIconIfMissing($"{IconsFolder}/Icon_Paracetamol.png", new Color(0.95f, 0.25f, 0.3f), "PARA");
        }

        private static void CreateIconIfMissing(string path, Color primaryColor, string tag)
        {
            if (File.Exists(path)) return;

            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color transparent = new Color(0, 0, 0, 0);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - size / 2f) / (size / 2f);
                    float dy = (y - size / 2f) / (size / 2f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist < 0.88f)
                    {
                        float borderAlpha = Mathf.SmoothStep(0.88f, 0.82f, dist);
                        Color c = primaryColor * 0.9f;
                        c.a = borderAlpha * 0.95f;

                        // Hiệu ứng gradient tinh tế
                        c += new Color(0.15f, 0.15f, 0.15f, 0f) * (1f - dist);
                        tex.SetPixel(x, y, c);
                    }
                    else
                    {
                        tex.SetPixel(x, y, transparent);
                    }
                }
            }
            tex.Apply();

            byte[] bytes = tex.EncodeToPNG();
            File.WriteAllBytes(path, bytes);
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }

        private static NetworkObject BuildPickup(
            string prefabName,
            string itemId,
            string itemName,
            GameObject modelAsset,
            float targetMaxDim,
            Quaternion customRotation,
            float mass,
            float minThickness = 0.05f)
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

                // Rigidbody
                var rb = root.AddComponent<Rigidbody>();
                rb.mass = mass;
                rb.linearDamping = 0.8f;
                rb.angularDamping = 0.8f;
                rb.interpolation = RigidbodyInterpolation.None;
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

                // NetworkTransform
                root.AddComponent<NetworkTransform>();

                // ItemPickupInteractable
                var pickup = root.AddComponent<ItemPickupInteractable>();
                SerializedObject so = new SerializedObject(pickup);
                so.FindProperty("itemId")?.SetStringValue(itemId);
                so.FindProperty("itemName")?.SetStringValue(itemName);
                so.FindProperty("promptMessage")?.SetStringValue($"Nhặt {itemName} [E]");
                so.FindProperty("amount")?.SetIntValue(1);
                so.FindProperty("holdDuration")?.SetFloatValue(0.5f);
                so.FindProperty("maxInteractionDistance")?.SetFloatValue(3.0f);
                so.FindProperty("simulatePhysicsOnSpawn")?.SetBoolValue(true);
                so.ApplyModifiedPropertiesWithoutUndo();

                // Dựng Visual Child
                GameObject visual = null;
                if (modelAsset != null)
                {
                    visual = Object.Instantiate(modelAsset, root.transform);
                    visual.name = "Model_Visual";
                    visual.transform.localRotation = customRotation;

                    Renderer[] renderers = visual.GetComponentsInChildren<Renderer>();
                    if (renderers.Length > 0)
                    {
                        Bounds b = renderers[0].bounds;
                        for (int i = 1; i < renderers.Length; i++)
                        {
                            b.Encapsulate(renderers[i].bounds);
                        }

                        float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                        if (maxDim > 0.001f)
                        {
                            float factor = targetMaxDim / maxDim;
                            visual.transform.localScale = Vector3.one * factor;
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
                    else
                    {
                        visual.transform.localScale = Vector3.one * targetMaxDim;
                    }

                    // Loại bỏ component va chạm thừa từ model gốc
                    foreach (var col in visual.GetComponentsInChildren<Collider>(true))
                        Object.DestroyImmediate(col);
                }
                else
                {
                    visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    visual.name = "Model_Visual";
                    visual.transform.SetParent(root.transform);
                    visual.transform.localPosition = Vector3.zero;
                    visual.transform.localScale = Vector3.one * targetMaxDim;
                }

                // BoxCollider chuẩn hóa bao quanh Visual
                var boxCol = root.AddComponent<BoxCollider>();
                Renderer[] finalRenderers = visual.GetComponentsInChildren<Renderer>();
                if (finalRenderers.Length > 0)
                {
                    Bounds finalBounds = finalRenderers[0].bounds;
                    for (int i = 1; i < finalRenderers.Length; i++)
                    {
                        finalBounds.Encapsulate(finalRenderers[i].bounds);
                    }
                    Vector3 localSize = root.transform.InverseTransformVector(finalBounds.size);
                    boxCol.size = new Vector3(
                        Mathf.Max(Mathf.Abs(localSize.x), minThickness),
                        Mathf.Max(Mathf.Abs(localSize.y), minThickness),
                        Mathf.Max(Mathf.Abs(localSize.z), minThickness)
                    );
                    boxCol.center = root.transform.InverseTransformPoint(finalBounds.center);
                }
                else
                {
                    boxCol.size = Vector3.one * Mathf.Max(targetMaxDim, minThickness);
                    boxCol.center = Vector3.zero;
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
            string itemName,
            string description,
            Sprite icon,
            ItemType itemType,
            ItemActionType actionType,
            EquipSlot equipSlot,
            int maxStack,
            NetworkObject dropPrefab,
            float heldScale = 0.5f,
            int animPose = 1,
            Vector3 heldPositionOffset = default,
            Vector3 heldRotationOffset = default)
        {
            string path = $"{ItemDataFolder}/{assetFileName}.asset";
            ItemData data = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<ItemData>();
                AssetDatabase.CreateAsset(data, path);
            }

            SerializedObject so = new SerializedObject(data);
            so.FindProperty("itemId")?.SetStringValue(itemId);
            so.FindProperty("itemName")?.SetStringValue(itemName);
            so.FindProperty("description")?.SetStringValue(description);
            so.FindProperty("icon")?.SetObjectReferenceValue(icon);
            so.FindProperty("itemType")?.SetEnumValue((int)itemType);
            so.FindProperty("actionType")?.SetEnumValue((int)actionType);
            so.FindProperty("equipSlot")?.SetEnumValue((int)equipSlot);
            so.FindProperty("maxStack")?.SetIntValue(maxStack);
            so.FindProperty("dropPrefab")?.SetObjectReferenceValue(dropPrefab);
            so.FindProperty("heldScale")?.SetFloatValue(heldScale);
            so.FindProperty("animPose")?.SetIntValue(animPose);
            so.FindProperty("heldPositionOffset")?.SetVector3Value(heldPositionOffset);
            so.FindProperty("heldRotationOffset")?.SetVector3Value(heldRotationOffset);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(data);
            return data;
        }

        private static void RegisterToDatabase(params ItemData[] newItems)
        {
            ItemDatabase db = AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/Prefab/Invertory/ItemDatabase.asset");
            if (db == null) return;

            SerializedObject so = new SerializedObject(db);
            SerializedProperty itemsProp = so.FindProperty("items");
            if (itemsProp == null) return;

            foreach (var item in newItems)
            {
                if (item == null) continue;
                bool alreadyExists = false;
                for (int i = 0; i < itemsProp.arraySize; i++)
                {
                    if (itemsProp.GetArrayElementAtIndex(i).objectReferenceValue == item)
                    {
                        alreadyExists = true;
                        break;
                    }
                }

                if (!alreadyExists)
                {
                    int index = itemsProp.arraySize;
                    itemsProp.InsertArrayElementAtIndex(index);
                    itemsProp.GetArrayElementAtIndex(index).objectReferenceValue = item;
                    Debug.Log($"[FourNewItemsBuilder] Đã thêm {item.itemName} ({item.itemId}) vào ItemDatabase!");
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(db);
        }

        private static void SetStringValue(this SerializedProperty prop, string value)
        {
            if (prop != null) prop.stringValue = value;
        }

        private static void SetBoolValue(this SerializedProperty prop, bool value)
        {
            if (prop != null) prop.boolValue = value;
        }

        private static void SetIntValue(this SerializedProperty prop, int value)
        {
            if (prop != null) prop.intValue = value;
        }

        private static void SetFloatValue(this SerializedProperty prop, float value)
        {
            if (prop != null) prop.floatValue = value;
        }

        private static void SetEnumValue(this SerializedProperty prop, int value)
        {
            if (prop != null) prop.enumValueIndex = value;
        }

        private static void SetObjectReferenceValue(this SerializedProperty prop, Object value)
        {
            if (prop != null) prop.objectReferenceValue = value;
        }

        private static void SetVector3Value(this SerializedProperty prop, Vector3 value)
        {
            if (prop != null) prop.vector3Value = value;
        }
    }
}
