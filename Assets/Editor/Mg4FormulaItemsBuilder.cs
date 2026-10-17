#if UNITY_EDITOR
using Fusion;
using Outbreak.Game;
using Outbreak.Interaction;
using Outbreak.Inventory;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Creates MG4 formula fragment + complete ItemData, paper held/drop prefabs, ItemDatabase register.
/// Menu: Outbreak/NV8/Build MG4 formula fragment items
/// </summary>
public static class Mg4FormulaItemsBuilder
{
    private const string ItemFolder = "Assets/Prefab/Invertory/ItemData";
    private const string PrefabFolder = "Assets/Prefab/Invertory/Items";
    private const string DbPath = "Assets/Prefab/Invertory/ItemDatabase.asset";
    private const string PapersGlb = "Assets/Laboratory/Papers/Papers.glb";
    private const string PaperTex = "Assets/Laboratory/Papers/T_Papers_D_0.png";
    private const string FormulaTex1 = "Assets/Laboratory/FormulaPages/Formula_01.png";

    [MenuItem("Outbreak/NV8/Build MG4 formula fragment items", priority = 54)]
    public static void BuildAll()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefab/Invertory/Items"))
            AssetDatabase.CreateFolder("Assets/Prefab/Invertory", "Items");

        NetworkObject fragPrefab = BuildPaperPickupPrefab("Mg4FormulaFragment_Pickup", "item_mg4_formula_frag_1", "Mảnh Phiếu");
        NetworkObject completePrefab = BuildPaperPickupPrefab("Mg4FormulaComplete_Pickup", Mg4FormulaItems.Complete, Mg4FormulaItems.CompleteDisplayName);

        Sprite icon1 = LoadFormulaIcon(1);
        Sprite icon2 = LoadFormulaIcon(2);
        Sprite icon3 = LoadFormulaIcon(3);
        Sprite iconComplete = AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/Prefab/Invertory/Icons/Icon_Mg4FormulaComplete.png");

        CreateOrUpdate(Mg4FormulaItems.Frag1, Mg4FormulaItems.FragmentDisplayName(1),
            "Mảnh 1/3 — công thức đong dung dịch. Nhặt đủ 3 mảnh rồi mở túi (Tab) để KẾT HỢP.",
            icon1, fragPrefab);
        CreateOrUpdate(Mg4FormulaItems.Frag2, Mg4FormulaItems.FragmentDisplayName(2),
            "Mảnh 2/3 — vector điều nhiệt HIGH/MID/LOW. Nhặt đủ 3 mảnh rồi mở túi để KẾT HỢP.",
            icon2, fragPrefab);
        CreateOrUpdate(Mg4FormulaItems.Frag3, Mg4FormulaItems.FragmentDisplayName(3),
            "Mảnh 3/3 — phác đồ cân bằng nhiệt. Nhặt đủ 3 mảnh rồi mở túi để KẾT HỢP.",
            icon3, fragPrefab);
        CreateOrUpdate(Mg4FormulaItems.Complete, Mg4FormulaItems.CompleteDisplayName,
            "Bản công thức hoàn chỉnh. Mở túi rồi click trái vào phiếu hoặc bấm ĐỌC CÔNG THỨC để xem.",
            iconComplete, completePrefab);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[NV8] MG4 formula items + paper held models ready.");
    }

    private const string ForceFlag = "Assets/Editor/NV8_FORCE_FORMULA_PAPER.flag";

    [InitializeOnLoadMethod]
    private static void AutoBuildIfMissing()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            bool force = System.IO.File.Exists(ForceFlag);
            ItemDatabase db = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DbPath);
            if (db == null) return;
            ItemData complete = db.GetById(Mg4FormulaItems.Complete);
            if (!force && complete != null && complete.dropPrefab != null && complete.equipPrefab != null)
                return;
            BuildAll();
            if (force)
            {
                System.IO.File.Delete(ForceFlag);
                AssetDatabase.Refresh();
            }
        };
    }

    private static NetworkObject BuildPaperPickupPrefab(string prefabName, string itemId, string itemName)
    {
        string savePath = $"{PrefabFolder}/{prefabName}.prefab";
        GameObject root = new GameObject(prefabName);
        try
        {
            root.AddComponent<NetworkObject>();
            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.08f;
            rb.linearDamping = 1.2f;
            rb.angularDamping = 1.2f;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            root.AddComponent<NetworkTransform>();

            var pickup = root.AddComponent<ItemPickupInteractable>();
            SerializedObject so = new SerializedObject(pickup);
            SetStr(so, "itemId", itemId);
            SetStr(so, "itemName", itemName);
            SetStr(so, "promptMessage", $"Nhặt {itemName} [E]");
            SetInt(so, "amount", 1);
            SetFloat(so, "holdDuration", 0.35f);
            SetFloat(so, "maxInteractionDistance", 3f);
            SetBool(so, "simulatePhysicsOnSpawn", true);
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject visual = CreatePaperVisual(root.transform, itemId == Mg4FormulaItems.Complete);
            BoxCollider box = root.AddComponent<BoxCollider>();
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                box.center = root.transform.InverseTransformPoint(b.center);
                Vector3 size = root.transform.InverseTransformVector(b.size);
                box.size = new Vector3(Mathf.Abs(size.x), Mathf.Max(0.01f, Mathf.Abs(size.y)), Mathf.Abs(size.z));
            }
            else
            {
                box.size = new Vector3(0.18f, 0.01f, 0.24f);
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, savePath);
            return saved.GetComponent<NetworkObject>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static GameObject CreatePaperVisual(Transform parent, bool complete)
    {
        GameObject papersSrc = AssetDatabase.LoadAssetAtPath<GameObject>(PapersGlb);
        GameObject visual;
        if (papersSrc != null)
        {
            visual = (GameObject)PrefabUtility.InstantiatePrefab(papersSrc);
            visual.name = "Paper_Visual";
            visual.transform.SetParent(parent, false);
            visual.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            foreach (Collider c in visual.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);

            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (maxDim > 0.001f)
                    visual.transform.localScale *= 0.22f / maxDim;

                renderers = visual.GetComponentsInChildren<Renderer>(true);
                b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                visual.transform.localPosition -= parent.InverseTransformPoint(b.center);
            }
        }
        else
        {
            visual = GameObject.CreatePrimitive(PrimitiveType.Quad);
            visual.name = "Paper_Visual";
            visual.transform.SetParent(parent, false);
            visual.transform.localRotation = Quaternion.Euler(75f, 0f, 0f);
            visual.transform.localScale = new Vector3(0.16f, 0.22f, 1f);
            Object.DestroyImmediate(visual.GetComponent<Collider>());
        }

        Texture2D tex = complete
            ? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Laboratory/FormulaPages/Formula_Complete.png")
            : AssetDatabase.LoadAssetAtPath<Texture2D>(FormulaTex1);
        if (tex == null) tex = AssetDatabase.LoadAssetAtPath<Texture2D>(PaperTex);
        Material mat = EnsurePaperMaterial(tex, complete);
        foreach (Renderer r in visual.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            r.sharedMaterials = mats;
        }

        return visual;
    }

    private static Material EnsurePaperMaterial(Texture2D tex, bool complete)
    {
        const string folder = "Assets/Laboratory/Materials";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/Laboratory", "Materials");
        string path = folder + (complete ? "/Mg4 Formula Complete Paper.mat" : "/Mg4 Formula Paper.mat");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader lit = Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");
        if (mat == null)
        {
            mat = new Material(lit) { name = complete ? "Mg4 Formula Complete Paper" : "Mg4 Formula Paper" };
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.shader = lit;
        if (mat.HasProperty("_BaseColorMap") && tex != null) mat.SetTexture("_BaseColorMap", tex);
        else if (tex != null) mat.mainTexture = tex;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Sprite LoadFormulaIcon(int page)
    {
        string[] paths =
        {
            $"Assets/Prefab/Invertory/Icons/Icon_Mg4FormulaFragment{page}.png",
            $"Assets/Laboratory/FormulaPages/Formula_0{page}.png",
            $"Assets/Laboratory/Clipboard/FormulaClipboard_0{page}.png",
            "Assets/Prefab/Invertory/Icons/Vaccine_Icon.png"
        };
        foreach (string path in paths)
        {
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s != null) return s;
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null) continue;
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.SaveAndReimport();
                s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (s != null) return s;
            }
        }
        return null;
    }

    private static void CreateOrUpdate(string itemId, string itemName, string description, Sprite icon, NetworkObject dropPrefab)
    {
        string path = $"{ItemFolder}/{itemId}.asset";
        ItemData data = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(data, path);
        }

        SerializedObject so = new SerializedObject(data);
        so.FindProperty("itemId").stringValue = itemId;
        so.FindProperty("itemName").stringValue = itemName;
        so.FindProperty("description").stringValue = description;
        so.FindProperty("maxStack").intValue = 1;
        so.FindProperty("itemType").enumValueIndex = (int)ItemType.Key;
        so.FindProperty("actionType").enumValueIndex = (int)ItemActionType.Consumable;
        // Pose 1 = vật phẩm tự do (không Hold_Pistol/Rifle — tránh tư thế như cầm súng/kiếm).
        so.FindProperty("animPose").intValue = 1;
        so.FindProperty("icon").objectReferenceValue = icon;
        if (dropPrefab != null)
        {
            so.FindProperty("dropPrefab").objectReferenceValue = dropPrefab;
            so.FindProperty("equipPrefab").objectReferenceValue = dropPrefab.gameObject;
        }
        so.FindProperty("heldScale").floatValue = 0.9f;
        so.FindProperty("heldPositionOffset").vector3Value = new Vector3(0.03f, 0.04f, 0.08f);
        so.FindProperty("heldRotationOffset").vector3Value = new Vector3(70f, -15f, 10f);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);

        ItemDatabase db = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DbPath);
        if (db != null)
        {
            db.AddItem(data);
            EditorUtility.SetDirty(db);
        }
    }

    private static void SetStr(SerializedObject so, string prop, string value)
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
