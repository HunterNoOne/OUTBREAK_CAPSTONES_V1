#if UNITY_EDITOR
using System.IO;
using Fusion;
using Outbreak.Game;
using Outbreak.Inventory;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds HDRP phial materials and empty, near-stable, and final vaccine prefabs.
/// </summary>
public static class PhialMg4AssetsBuilder
{
    public const string PhialsFbx = "Assets/Laboratory/Phials/Phials_Collection.fbx";
    public const string PhialTexFolder = "Assets/Laboratory/Phials/Textures";
    public const string MatFolder = "Assets/Laboratory/Materials";
    public const string PrefabPath = "Assets/Prefab/Invertory/Items/PreparedSampleVial.prefab";
    public const string FinalPrefabPath = "Assets/Prefab/Invertory/Items/Mg4SyringeVaccine.prefab";
    public const string EmptyPrefabPath = "Assets/Prefab/Invertory/Items/EmptyPhialPickup.prefab";
    public const string ItemDataPath = "Assets/Prefab/Invertory/ItemData/item_mg4_prepared_vial.asset";
    public const string FinalItemDataPath = "Assets/Prefab/Invertory/ItemData/item_vaccine_fever.asset";
    public const string EmptyItemDataPath = "Assets/Prefab/Invertory/ItemData/item_mg4_empty_phial.asset";
    public const string PreparedItemId = "item_mg4_prepared_vial";
    public const string SyringeGltf = "Assets/Laboratory/syringe_prop/scene.gltf";
    public const string SyringeBaseColor = "Assets/Laboratory/syringe_prop/textures/blinn1SG_baseColor.png";

    public static void BuildAll()
    {
        AssetDatabase.Refresh();
        EnsureFolders();
        Material phialMat = EnsurePhialMaterial();
        Material nearStableMat = EnsureTintedPhialMaterial(phialMat,
            "Phial Near Stable Teal.mat",
            new Color(0.3f, 0.95f, 0.87f, 1f),
            new Color(0.1f, 0.8f, 0.75f, 1f));
        NetworkObject nearStable = BuildPhialVialPrefab(nearStableMat,
            PrefabPath, "PreparedSampleVial", PreparedItemId,
            Mg4EmptyPhialItems.NearStableDisplayName);
        UpdatePreparedItemData(nearStable);
        NetworkObject finalVial = BuildSyringeVaccinePrefab();
        UpdateFinalVaccineItemData(finalVial);
        NetworkObject emptyPickup = BuildEmptyPhialPickupPrefab(phialMat);
        UpdateEmptyPhialItemData(emptyPickup);
        AssetDatabase.SaveAssets();
        Debug.Log("[NV8] Phial assets ready: empty + near-stable + syringe vaccine gốc.");
    }

    public static Material EnsurePhialMaterial()
    {
        EnsureFolders();
        string path = MatFolder + "/Phial Glass.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader lit = Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");
        if (mat == null)
        {
            mat = new Material(lit) { name = "Phial Glass" };
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.shader = lit;
        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(PhialTexFolder + "/Phial_BaseColor.png");
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(PhialTexFolder + "/Phial_Normal.png");
        Texture2D mask = AssetDatabase.LoadAssetAtPath<Texture2D>(PhialTexFolder + "/Phial_Metallic.png");
        Texture2D rough = AssetDatabase.LoadAssetAtPath<Texture2D>(PhialTexFolder + "/Phial_Roughness.png");
        Texture2D emit = AssetDatabase.LoadAssetAtPath<Texture2D>(PhialTexFolder + "/Phial__Emissive.png");

        if (mat.HasProperty("_BaseColorMap") && albedo != null) mat.SetTexture("_BaseColorMap", albedo);
        else if (albedo != null) mat.mainTexture = albedo;
        if (mat.HasProperty("_NormalMap") && normal != null) mat.SetTexture("_NormalMap", normal);
        if (mat.HasProperty("_MaskMap") && mask != null) mat.SetTexture("_MaskMap", mask);
        if (mat.HasProperty("_Metallic") && mask == null) mat.SetFloat("_Metallic", 0.15f);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.65f);
        if (mat.HasProperty("_EmissiveColorMap") && emit != null)
        {
            mat.SetTexture("_EmissiveColorMap", emit);
            mat.SetColor("_EmissiveColor", Color.white);
            mat.EnableKeyword("_EMISSIVE_COLOR_MAP");
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material EnsureTintedPhialMaterial(
        Material glass, string fileName, Color tint, Color emission)
    {
        string path = MatFolder + "/" + fileName;
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(glass) { name = Path.GetFileNameWithoutExtension(fileName) };
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.CopyPropertiesFromMaterial(glass);
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
        if (mat.HasProperty("_EmissiveColor")) mat.SetColor("_EmissiveColor", emission);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    public static Material EnsurePlateMaterial()
    {
        EnsureFolders();
        string path = MatFolder + "/Pcr Plate Plastic.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader lit = Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");
        if (mat == null)
        {
            mat = new Material(lit) { name = "Pcr Plate Plastic" };
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.shader = lit;
        Color plate = new Color(0.82f, 0.86f, 0.88f, 1f);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", plate);
        else mat.color = plate;
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.05f);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.4f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>Finds a single usable phial mesh child inside Phials_Collection (prefers Blank_1).</summary>
    public static Transform FindPreferredPhialSource(GameObject collectionRoot)
    {
        if (collectionRoot == null) return null;
        string[] preferred =
        {
            "Phial_Blank_1", "Phial_Blank_2", "Phial_Blank_3",
            "Phial_Telepathy", "Phial_Marsupial", "Phial_Telekinesis",
            "Phial_Cap"
        };

        foreach (string name in preferred)
        {
            Transform t = FindDeep(collectionRoot.transform, name);
            if (t != null && t.GetComponentInChildren<Renderer>(true) != null)
                return t;
        }

        foreach (Transform child in collectionRoot.GetComponentsInChildren<Transform>(true))
        {
            if (child == collectionRoot.transform) continue;
            string n = child.name;
            if (n.IndexOf("Rack", System.StringComparison.OrdinalIgnoreCase) >= 0) continue;
            if (child.GetComponent<Renderer>() != null && n.IndexOf("Phial", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return child;
        }

        return null;
    }

    public static void DisableRackMeshes(GameObject collectionRoot)
    {
        if (collectionRoot == null) return;
        foreach (Transform t in collectionRoot.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.IndexOf("Rack", System.StringComparison.OrdinalIgnoreCase) >= 0)
                t.gameObject.SetActive(false);
        }
    }

    public static void ApplyMaterialToRenderers(GameObject root, Material material)
    {
        if (root == null || material == null) return;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = material;
            r.sharedMaterials = mats;
        }
    }

    private static NetworkObject BuildPhialVialPrefab(
        Material phialMat, string savePath, string rootName, string itemId, string itemName)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(PhialsFbx);
        if (source == null)
            throw new FileNotFoundException("Missing Phials_Collection.fbx at " + PhialsFbx);

        string folder = "Assets/Prefab/Invertory/Items";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/Prefab/Invertory", "Items");

        GameObject root = new GameObject(rootName);
        try
        {
            root.AddComponent<NetworkObject>();
            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.15f;
            rb.linearDamping = 0.8f;
            rb.angularDamping = 0.8f;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            root.AddComponent<NetworkTransform>();

            var pickup = root.AddComponent<Outbreak.Interaction.ItemPickupInteractable>();
            SerializedObject so = new SerializedObject(pickup);
            SetString(so, "itemId", itemId);
            SetString(so, "itemName", itemName);
            SetString(so, "promptMessage", $"Nhặt {itemName} [E]");
            SetInt(so, "amount", 1);
            SetFloat(so, "holdDuration", 0.4f);
            SetFloat(so, "maxInteractionDistance", 3f);
            SetBool(so, "simulatePhysicsOnSpawn", true);
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject collection = (GameObject)PrefabUtility.InstantiatePrefab(source);
            collection.name = "Phials_Source_Temp";
            DisableRackMeshes(collection);
            Transform phialSrc = FindPreferredPhialSource(collection);
            if (phialSrc == null)
                throw new System.InvalidOperationException("No phial mesh found inside Phials_Collection.fbx");

            GameObject visual = Object.Instantiate(phialSrc.gameObject, root.transform);
            visual.name = "Phial_Visual";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.SetActive(true);
            ApplyMaterialToRenderers(visual, phialMat);
            foreach (Collider c in visual.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);

            // Scale to handheld size (~18cm)
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (maxDim > 0.001f)
                visual.transform.localScale *= 0.18f / maxDim;

            renderers = visual.GetComponentsInChildren<Renderer>(true);
            b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            visual.transform.localPosition -= root.transform.InverseTransformPoint(b.center);

            BoxCollider box = root.AddComponent<BoxCollider>();
            renderers = visual.GetComponentsInChildren<Renderer>(true);
            b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            box.center = root.transform.InverseTransformPoint(b.center);
            Vector3 size = root.transform.InverseTransformVector(b.size);
            box.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));

            Object.DestroyImmediate(collection);
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, savePath);
            return saved.GetComponent<NetworkObject>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void UpdatePreparedItemData(NetworkObject dropPrefab)
    {
        ItemData data = AssetDatabase.LoadAssetAtPath<ItemData>(ItemDataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(data, ItemDataPath);
        }

        SerializedObject so = new SerializedObject(data);
        so.FindProperty("itemId").stringValue = PreparedItemId;
        so.FindProperty("itemName").stringValue = Mg4EmptyPhialItems.NearStableDisplayName;
        so.FindProperty("description").stringValue =
            "Ống nghiệm số 1 sau khi đong đúng tại bàn pha chế. Mang sang picpod2, gắn vào máy rồi cân nhiệt về 50 để đúc Ống Vaccine Gốc.";
        so.FindProperty("maxStack").intValue = 1;
        so.FindProperty("itemType").enumValueIndex = (int)ItemType.Key;
        so.FindProperty("actionType").enumValueIndex = (int)ItemActionType.None;
        so.FindProperty("animPose").intValue = 1;
        const string nearIconPath = "Assets/Prefab/Invertory/Icons/Icon_Mg4NearStable.png";
        EnsureSpriteSingle(nearIconPath);
        so.FindProperty("icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(nearIconPath);
        if (dropPrefab != null)
            so.FindProperty("dropPrefab").objectReferenceValue = dropPrefab;
        GameObject prefabGo = dropPrefab != null ? dropPrefab.gameObject : null;
        if (prefabGo != null)
            so.FindProperty("equipPrefab").objectReferenceValue = prefabGo;
        so.FindProperty("heldScale").floatValue = 0.85f;
        so.FindProperty("heldPositionOffset").vector3Value = new Vector3(0.03f, 0.02f, 0.08f);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
        RegisterInDatabase(data);
    }

    private static void UpdateFinalVaccineItemData(NetworkObject dropPrefab)
    {
        ItemData data = AssetDatabase.LoadAssetAtPath<ItemData>(FinalItemDataPath);
        if (data == null)
            throw new FileNotFoundException("Missing final vaccine ItemData at " + FinalItemDataPath);
        SerializedObject so = new SerializedObject(data);
        so.FindProperty("itemName").stringValue = "Ống Vaccine Gốc";
        so.FindProperty("description").stringValue =
            "Ống tiêm vaccine gốc sau khi điều nhiệt đạt 50/50/50. Cầm trên tay — dùng để cứu Survivor.";
        const string finalIcon = "Assets/Prefab/Invertory/Icons/Icon_Mg4FinalVaccine.png";
        EnsureSpriteSingle(finalIcon);
        so.FindProperty("icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(finalIcon);
        so.FindProperty("dropPrefab").objectReferenceValue = dropPrefab;
        so.FindProperty("equipPrefab").objectReferenceValue =
            dropPrefab != null ? dropPrefab.gameObject : null;
        so.FindProperty("heldPositionOffset").vector3Value = new Vector3(0.04f, 0.03f, 0.1f);
        so.FindProperty("heldRotationOffset").vector3Value = new Vector3(10f, -20f, -80f);
        so.FindProperty("heldScale").floatValue = 0.95f;
        so.FindProperty("animPose").intValue = 1;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
        RegisterInDatabase(data);
    }

    /// <summary>Prefab cầm/rớt vaccine gốc từ model syringe_prop (gltf + texture).</summary>
    private static NetworkObject BuildSyringeVaccinePrefab()
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SyringeGltf);
        if (source == null)
            throw new FileNotFoundException("Missing syringe_prop at " + SyringeGltf);

        string folder = "Assets/Prefab/Invertory/Items";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/Prefab/Invertory", "Items");

        Material syringeMat = EnsureSyringeMaterial();
        GameObject root = new GameObject("Mg4SyringeVaccine");
        try
        {
            root.AddComponent<NetworkObject>();
            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.18f;
            rb.linearDamping = 0.9f;
            rb.angularDamping = 0.9f;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            root.AddComponent<NetworkTransform>();

            var pickup = root.AddComponent<Outbreak.Interaction.ItemPickupInteractable>();
            SerializedObject so = new SerializedObject(pickup);
            SetString(so, "itemId", "item_vaccine_fever");
            SetString(so, "itemName", "Ống Vaccine Gốc");
            SetString(so, "promptMessage", "Nhặt Ống Vaccine Gốc [E]");
            SetInt(so, "amount", 1);
            SetFloat(so, "holdDuration", 0.4f);
            SetFloat(so, "maxInteractionDistance", 3f);
            SetBool(so, "simulatePhysicsOnSpawn", true);
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(source);
            visual.name = "Syringe_Visual";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            foreach (Collider c in visual.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);
            ApplyMaterialToRenderers(visual, syringeMat);

            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (maxDim > 0.001f)
                visual.transform.localScale *= 0.22f / maxDim;

            renderers = visual.GetComponentsInChildren<Renderer>(true);
            b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            visual.transform.localPosition -= root.transform.InverseTransformPoint(b.center);

            BoxCollider box = root.AddComponent<BoxCollider>();
            renderers = visual.GetComponentsInChildren<Renderer>(true);
            b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            box.center = root.transform.InverseTransformPoint(b.center);
            Vector3 size = root.transform.InverseTransformVector(b.size);
            box.size = new Vector3(
                Mathf.Max(0.02f, Mathf.Abs(size.x)),
                Mathf.Max(0.02f, Mathf.Abs(size.y)),
                Mathf.Max(0.02f, Mathf.Abs(size.z)));

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, FinalPrefabPath);
            return saved.GetComponent<NetworkObject>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static Material EnsureSyringeMaterial()
    {
        EnsureFolders();
        string path = MatFolder + "/Syringe Vaccine Prop.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader lit = Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");
        if (mat == null)
        {
            mat = new Material(lit) { name = "Syringe Vaccine Prop" };
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.shader = lit;
        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(SyringeBaseColor);
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(
            "Assets/Laboratory/syringe_prop/textures/blinn1SG_normal.png");
        Texture2D mask = AssetDatabase.LoadAssetAtPath<Texture2D>(
            "Assets/Laboratory/syringe_prop/textures/blinn1SG_metallicRoughness.png");
        if (mat.HasProperty("_BaseColorMap") && albedo != null) mat.SetTexture("_BaseColorMap", albedo);
        else if (albedo != null) mat.mainTexture = albedo;
        if (mat.HasProperty("_NormalMap") && normal != null) mat.SetTexture("_NormalMap", normal);
        if (mat.HasProperty("_MaskMap") && mask != null) mat.SetTexture("_MaskMap", mask);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.55f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static NetworkObject BuildEmptyPhialPickupPrefab(Material phialMat)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(PhialsFbx);
        if (source == null)
            throw new FileNotFoundException("Missing Phials_Collection.fbx at " + PhialsFbx);

        string folder = "Assets/Prefab/Invertory/Items";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/Prefab/Invertory", "Items");

        GameObject root = new GameObject("EmptyPhialPickup");
        try
        {
            root.AddComponent<NetworkObject>();
            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.12f;
            rb.linearDamping = 0.8f;
            rb.angularDamping = 0.8f;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            root.AddComponent<NetworkTransform>();

            var pickup = root.AddComponent<Outbreak.Interaction.ItemPickupInteractable>();
            SerializedObject so = new SerializedObject(pickup);
            SetString(so, "itemId", Mg4EmptyPhialItems.EmptyPhial);
            SetString(so, "itemName", Mg4EmptyPhialItems.EmptyPhialDisplayName);
            SetString(so, "promptMessage", $"Nhặt {Mg4EmptyPhialItems.EmptyPhialDisplayName} [E]");
            SetInt(so, "amount", 1);
            SetFloat(so, "holdDuration", 0.35f);
            SetFloat(so, "maxInteractionDistance", 3f);
            SetBool(so, "simulatePhysicsOnSpawn", true);
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject collection = (GameObject)PrefabUtility.InstantiatePrefab(source);
            DisableRackMeshes(collection);
            Transform phialSrc = FindPreferredPhialSource(collection);
            if (phialSrc == null)
                throw new System.InvalidOperationException("No phial mesh found inside Phials_Collection.fbx");

            GameObject visual = Object.Instantiate(phialSrc.gameObject, root.transform);
            visual.name = "EmptyPhial_Visual";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.SetActive(true);
            ApplyMaterialToRenderers(visual, phialMat);
            foreach (Collider c in visual.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);

            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (maxDim > 0.001f)
                visual.transform.localScale *= 0.17f / maxDim;

            renderers = visual.GetComponentsInChildren<Renderer>(true);
            b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            visual.transform.localPosition -= root.transform.InverseTransformPoint(b.center);

            BoxCollider box = root.AddComponent<BoxCollider>();
            renderers = visual.GetComponentsInChildren<Renderer>(true);
            b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            box.center = root.transform.InverseTransformPoint(b.center);
            Vector3 size = root.transform.InverseTransformVector(b.size);
            box.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));

            Object.DestroyImmediate(collection);
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, EmptyPrefabPath);
            return saved.GetComponent<NetworkObject>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void UpdateEmptyPhialItemData(NetworkObject dropPrefab)
    {
        ItemData data = AssetDatabase.LoadAssetAtPath<ItemData>(EmptyItemDataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(data, EmptyItemDataPath);
        }

        SerializedObject so = new SerializedObject(data);
        so.FindProperty("itemId").stringValue = Mg4EmptyPhialItems.EmptyPhial;
        so.FindProperty("itemName").stringValue = Mg4EmptyPhialItems.EmptyPhialDisplayName;
        so.FindProperty("description").stringValue =
            "Lọ thủy tinh rỗng. Nhặt đủ 3 lọ rồi mang tới bàn pha chế để bắt đầu bước đong dung dịch.";
        so.FindProperty("maxStack").intValue = Mg4EmptyPhialItems.RequiredCount;
        so.FindProperty("itemType").enumValueIndex = (int)ItemType.Key;
        so.FindProperty("actionType").enumValueIndex = (int)ItemActionType.None;
        so.FindProperty("animPose").intValue = 1;
        const string emptyIconPath = "Assets/Prefab/Invertory/Icons/Icon_Mg4EmptyPhial.png";
        EnsureSpriteSingle(emptyIconPath);
        Sprite emptyIcon = AssetDatabase.LoadAssetAtPath<Sprite>(emptyIconPath);
        so.FindProperty("icon").objectReferenceValue = emptyIcon;
        if (dropPrefab != null)
        {
            so.FindProperty("dropPrefab").objectReferenceValue = dropPrefab;
            so.FindProperty("equipPrefab").objectReferenceValue = dropPrefab.gameObject;
        }
        so.FindProperty("heldScale").floatValue = 0.85f;
        so.FindProperty("heldPositionOffset").vector3Value = new Vector3(0.02f, 0.05f, 0.08f);
        so.FindProperty("heldRotationOffset").vector3Value = new Vector3(15f, -10f, -25f);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
        RegisterInDatabase(data);
    }

    private static void RegisterInDatabase(ItemData data)
    {
        ItemDatabase db = AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/Prefab/Invertory/ItemDatabase.asset");
        if (db == null || data == null) return;
        db.AddItem(data);
        EditorUtility.SetDirty(db);
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(MatFolder))
            AssetDatabase.CreateFolder("Assets/Laboratory", "Materials");
    }

    private static Transform FindDeep(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        foreach (Transform child in parent)
        {
            Transform found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }

    private static void EnsureSpriteSingle(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        bool dirty = false;
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            dirty = true;
        }
        if (importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            dirty = true;
        }
        if (dirty) importer.SaveAndReimport();
    }

    private static void SetString(SerializedObject so, string prop, string value)
    {
        SerializedProperty p = so.FindProperty(prop);
        if (p != null) p.stringValue = value;
    }

    private static void SetInt(SerializedObject so, string prop, int value)
    {
        SerializedProperty p = so.FindProperty(prop);
        if (p != null) p.intValue = value;
    }

    private static void SetFloat(SerializedObject so, string prop, float value)
    {
        SerializedProperty p = so.FindProperty(prop);
        if (p != null) p.floatValue = value;
    }

    private static void SetBool(SerializedObject so, string prop, bool value)
    {
        SerializedProperty p = so.FindProperty(prop);
        if (p != null) p.boolValue = value;
    }
}
#endif

