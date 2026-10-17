#if UNITY_EDITOR
using System;
using Fusion;
using Outbreak.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Chỉ chạy khi bấm menu: tự cài lúc mở Editor sẽ ghi vào scene dùng chung trên máy mọi người.
public static class ChemicalTaskSceneInstaller
{
    private const string ScenePath = "Assets/Scenes/Trieu/V3/Map_bio_1_V2.unity";
    private const string RootName = "NV8_ChemicalMixing";

    [MenuItem("Outbreak/NV8/Install chemical task in Map 1")]
    public static void Install()
    {
        AssetDatabase.Refresh();
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedForInstall = !scene.isLoaded;
        if (openedForInstall) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        foreach (GameObject existing in scene.GetRootGameObjects())
        {
            if (existing.name == RootName)
            {
                ChemicalMixingStation installedStation = existing.GetComponent<ChemicalMixingStation>();
                if (installedStation != null) BindVaccineReward(installedStation);
                if (installedStation != null) EnsureInteractions(existing, installedStation, scene);
                RepairMaterials(existing);
                foreach (GameObject candidate in scene.GetRootGameObjects())
                    if (candidate.name == "NV8_MissingFormulaPage_SECRET_LAB") RepairMaterials(candidate);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                Debug.Log("[NV8] Already installed in Map 1. No duplicate was created.");
                if (openedForInstall) EditorSceneManager.CloseScene(scene, true);
                return;
            }
        }

        GameObject root = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(root, scene);
        root.transform.position = new Vector3(-10f, 0.1f, -21.2f);
        root.AddComponent<NetworkObject>();
        GameTaskObject task = root.AddComponent<GameTaskObject>();
        task.displayName = "Pha Chế Mẫu Vaccine";
        task.isMandatory = true;
        ChemicalMixingStation station = root.AddComponent<ChemicalMixingStation>();
        BindVaccineReward(station);

        Bounds tableBounds = PlaceModel("Assets/Laboratory/LabTable/lab table.fbx", "Lab table", root.transform,
            new Vector3(-10f, 0.1f, -21.2f), 2.35f);
        ApplyBaseTexture(root.transform.Find("Lab table"), "Lab table material",
            "Assets/Laboratory/LabTable/Color Pallte (1).png");
        BoxCollider solid = root.AddComponent<BoxCollider>();
        solid.center = root.transform.InverseTransformPoint(tableBounds.center);
        solid.size = tableBounds.size;
        solid.isTrigger = false;
        BoxCollider interaction = root.AddComponent<BoxCollider>();
        interaction.center = new Vector3(0f, tableBounds.max.y - root.transform.position.y + 0.12f, 0f);
        interaction.size = new Vector3(2.4f, 0.35f, 1.5f);
        interaction.isTrigger = true;

        float top = tableBounds.max.y;
        PlaceModel("Assets/Laboratory/LabKit/Lab kit.glb", "Lab kit", root.transform,
            new Vector3(-10f, top + 0.02f, -20.9f), 1.2f);
        PlaceModel("Assets/Laboratory/BasicChemistry/CHEM.fbx", "Chemistry glassware", root.transform,
            new Vector3(-7.46f, 0.93f, -24.43f), 0.85f);
        PlaceModel("Assets/Laboratory/Clipboard/tabletpen.fbx", "Formula clipboard 1", root.transform,
            new Vector3(-10.55f, top + 0.03f, -21.7f), 0.43f);
        PlaceModel("Assets/Laboratory/Clipboard/tabletpen.fbx", "Formula clipboard 2", root.transform,
            new Vector3(-9.45f, top + 0.03f, -21.7f), 0.43f);
        ApplyBaseTexture(root.transform.Find("Formula clipboard 1"), "Formula clipboard 1 material",
            "Assets/Laboratory/Clipboard/FormulaClipboard_01.png");
        ApplyBaseTexture(root.transform.Find("Formula clipboard 2"), "Formula clipboard 2 material",
            "Assets/Laboratory/Clipboard/FormulaClipboard_02.png");

        PlaceModel("Assets/Laboratory/LabShelfCart/Lab_shelf/SM_lab_shelf_01.fbx", "Lab shelf", root.transform,
            new Vector3(-13.4f, 0.1f, -20.7f), 1.05f);
        PlaceModel("Assets/Laboratory/LabShelfCart/Utility_cart/SM_Utility_cart.fbx", "Utility cart", root.transform,
            new Vector3(-6.8f, 0.1f, -20.7f), 1.0f);
        ApplyBaseTexture(root.transform.Find("Lab shelf"), "Lab shelf material",
            "Assets/Laboratory/LabShelfCart/Lab_shelf/T_Lab_shelf_metal_D.jpg");
        ApplyBaseTexture(root.transform.Find("Utility cart"), "Utility cart material",
            "Assets/Laboratory/LabShelfCart/Utility_cart/T_Utility_cart_metal_D.jpg");

        GameObject clue = new GameObject("NV8_MissingFormulaPage_SECRET_LAB");
        SceneManager.MoveGameObjectToScene(clue, scene);
        clue.transform.position = new Vector3(3.6f, 0.92f, -34.2f);
        Bounds paperBounds = PlaceModel("Assets/Laboratory/Papers/Papers.glb", "Missing paper model", clue.transform,
            clue.transform.position, 0.52f);
        CreatePageSurface("Formula 3/3", clue.transform,
            new Vector3(3.6f, paperBounds.max.y + 0.012f, -34.2f), "03");
        BoxCollider clueCollider = clue.AddComponent<BoxCollider>();
        clueCollider.isTrigger = true;
        clueCollider.center = new Vector3(0f, 0.12f, 0f);
        clueCollider.size = new Vector3(0.85f, 0.35f, 0.75f);
        ChemicalFormulaPage page = clue.AddComponent<ChemicalFormulaPage>();
        SetObjectReference(page, "station", station);
        SetObjectReference(page, "pageTexture", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Laboratory/FormulaPages/Formula_03.png"));
        SetObjectReference(station, "missingPage", clue.transform);
        EnsureInteractions(root, station, scene);
        RepairMaterials(root);
        RepairMaterials(clue);

        TaskManager manager = null;
        foreach (GameObject sceneRoot in scene.GetRootGameObjects())
        {
            manager = sceneRoot.GetComponentInChildren<TaskManager>(true);
            if (manager != null) break;
        }
        if (manager != null)
        {
            SerializedObject serialized = new SerializedObject(manager);
            SerializedProperty count = serialized.FindProperty("tasksToActivate");
            if (count != null) count.intValue = Mathf.Max(count.intValue, 4);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(manager);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        if (openedForInstall) EditorSceneManager.CloseScene(scene, true);
        Debug.Log("[NV8] Installed in CHEMICAL (-10, -21.2); page 3 in SECRET_LAB (3.6, -34.2).");
    }

    private static Bounds PlaceModel(string path, string name, Transform parent, Vector3 centerAtBottom, float horizontalSize)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (source == null) throw new InvalidOperationException("NV8 model missing: " + path);
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source, parent.gameObject.scene);
        model.name = name;
        model.transform.SetParent(parent, true);
        model.transform.position = centerAtBottom;
        model.transform.rotation = Quaternion.identity;
        Bounds bounds = RendererBounds(model);
        float size = Mathf.Max(bounds.size.x, bounds.size.z);
        if (size > 0.001f) model.transform.localScale *= horizontalSize / size;
        bounds = RendererBounds(model);
        model.transform.position += centerAtBottom - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        return RendererBounds(model);
    }

    private static Bounds RendererBounds(GameObject model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) throw new InvalidOperationException("NV8 model has no renderer: " + model.name);
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static void CreatePageSurface(string name, Transform parent, Vector3 position, string number)
    {
        string texturePath = $"Assets/Laboratory/FormulaPages/Formula_{number}.png";
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if (texture == null) throw new InvalidOperationException("NV8 formula texture missing: " + texturePath);
        string materialPath = $"Assets/Laboratory/FormulaPages/Formula_{number}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            Shader shader = Shader.Find("HDRP/Unlit") ?? Shader.Find("Unlit/Texture");
            material = new Material(shader) { name = "Formula " + number };
            if (material.HasProperty("_UnlitColorMap")) material.SetTexture("_UnlitColorMap", texture);
            else material.mainTexture = texture;
            AssetDatabase.CreateAsset(material, materialPath);
        }
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = name;
        quad.transform.SetParent(parent, true);
        quad.transform.position = position;
        quad.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        quad.transform.localScale = new Vector3(0.38f, 0.48f, 1f);
        UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static void ApplyBaseTexture(Transform model, string materialName, string texturePath)
    {
        if (model == null) return;
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if (texture == null) return;
        const string folder = "Assets/Laboratory/Materials";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Laboratory", "Materials");
        string materialPath = folder + "/" + materialName + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("HDRP/Lit") ?? Shader.Find("Standard"))
            {
                name = materialName
            };
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.shader = Shader.Find("HDRP/Lit") ?? material.shader;
        if (material.HasProperty("_BaseColorMap")) material.SetTexture("_BaseColorMap", texture);
        else material.mainTexture = texture;
        EditorUtility.SetDirty(material);
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            renderer.sharedMaterials = materials;
        }
    }

    private static void SetObjectReference(UnityEngine.Object owner, string propertyName, UnityEngine.Object target)
    {
        SerializedObject serialized = new SerializedObject(owner);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null) throw new InvalidOperationException("NV8 serialized field missing: " + propertyName);
        property.objectReferenceValue = target;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BindVaccineReward(ChemicalMixingStation station)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Invertory/Vaccine.prefab");
        NetworkObject reward = prefab != null ? prefab.GetComponent<NetworkObject>() : null;
        if (reward != null) SetObjectReference(station, "vaccinePickupPrefab", reward);
    }

    private static void EnsureInteractions(GameObject root, ChemicalMixingStation station, Scene scene)
    {
        Transform table = root.transform.Find("Lab table");
        if (table != null)
        {
            Bounds tableBounds = RendererBounds(table.gameObject);
            BoxCollider[] colliders = root.GetComponents<BoxCollider>();
            foreach (BoxCollider collider in colliders)
            {
                if (collider.isTrigger)
                {
                    collider.center = root.transform.InverseTransformPoint(new Vector3(tableBounds.center.x, tableBounds.max.y + 0.1f, tableBounds.center.z));
                    collider.size = new Vector3(Mathf.Max(1.2f, tableBounds.size.x), 0.4f, Mathf.Max(0.8f, tableBounds.size.z));
                }
                else
                {
                    collider.center = root.transform.InverseTransformPoint(tableBounds.center);
                    collider.size = tableBounds.size;
                }
            }
        }

        for (int number = 1; number <= 2; number++)
        {
            Transform clipboard = root.transform.Find("Formula clipboard " + number);
            Transform surface = FindChildRecursive(root.transform, "Formula " + number + "/3");
            if (clipboard == null) continue;
            // The original clipboard uses a UV atlas. Put the formula directly on its
            // paper texture; a separate Quad can never reliably follow that mesh.
            if (surface != null) UnityEngine.Object.DestroyImmediate(surface.gameObject);
            ApplyBaseTexture(clipboard, "Formula clipboard " + number + " material",
                $"Assets/Laboratory/Clipboard/FormulaClipboard_0{number}.png");
            Bounds bounds = RendererBounds(clipboard.gameObject);

            BoxCollider hitbox = clipboard.GetComponent<BoxCollider>();
            if (hitbox == null) hitbox = clipboard.gameObject.AddComponent<BoxCollider>();
            hitbox.isTrigger = true;
            hitbox.center = clipboard.InverseTransformPoint(bounds.center);
            Vector3 lossy = clipboard.lossyScale;
            hitbox.size = new Vector3(Mathf.Max(0.45f, bounds.size.x) / Mathf.Max(0.01f, lossy.x),
                Mathf.Max(0.15f, bounds.size.y) / Mathf.Max(0.01f, lossy.y),
                Mathf.Max(0.45f, bounds.size.z) / Mathf.Max(0.01f, lossy.z));

            ChemicalFormulaSheet sheet = clipboard.GetComponent<ChemicalFormulaSheet>();
            if (sheet == null) sheet = clipboard.gameObject.AddComponent<ChemicalFormulaSheet>();
            SerializedObject serialized = new SerializedObject(sheet);
            serialized.FindProperty("pageNumber").intValue = number;
            serialized.FindProperty("pageTexture").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(
                $"Assets/Laboratory/FormulaPages/Formula_0{number}.png");
            serialized.FindProperty("station").objectReferenceValue = station;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        foreach (GameObject candidate in scene.GetRootGameObjects())
        {
            if (candidate.name != "NV8_MissingFormulaPage_SECRET_LAB") continue;
            ChemicalFormulaPage missing = candidate.GetComponent<ChemicalFormulaPage>();
            if (missing != null)
                SetObjectReference(missing, "pageTexture", AssetDatabase.LoadAssetAtPath<Texture2D>(
                    "Assets/Laboratory/FormulaPages/Formula_03.png"));
        }
    }

    private static Transform FindChildRecursive(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        foreach (Transform child in parent)
        {
            Transform found = FindChildRecursive(child, name);
            if (found != null) return found;
        }
        return null;
    }


    private static void RepairMaterials(GameObject root)
    {
        Shader lit = Shader.Find("HDRP/Lit");
        Shader unlit = Shader.Find("HDRP/Unlit");
        if (lit == null || unlit == null) throw new InvalidOperationException("HDRP shaders are unavailable in this project.");
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < materials.Length; i++)
            {
                Material original = materials[i];
                if (original != null && original.shader != null && original.shader.name.StartsWith("HDRP/", StringComparison.Ordinal)) continue;
                bool isUnlit = original != null && original.shader != null && original.shader.name.Contains("Unlit");
                Shader shader = isUnlit ? unlit : lit;
                Texture texture = GetBaseTexture(original);
                Color color = GetBaseColor(original);
                string sourcePath = original != null ? AssetDatabase.GetAssetPath(original) : string.Empty;
                bool editable = sourcePath.StartsWith("Assets/Laboratory/", StringComparison.Ordinal)
                    && sourcePath.EndsWith(".mat", StringComparison.OrdinalIgnoreCase);
                Material target = editable ? original : GetOrCreateConvertedMaterial(original, shader);
                target.shader = shader;
                if (target.HasProperty(isUnlit ? "_UnlitColorMap" : "_BaseColorMap"))
                    target.SetTexture(isUnlit ? "_UnlitColorMap" : "_BaseColorMap", texture);
                if (target.HasProperty(isUnlit ? "_UnlitColor" : "_BaseColor"))
                    target.SetColor(isUnlit ? "_UnlitColor" : "_BaseColor", color);
                EditorUtility.SetDirty(target);
                materials[i] = target;
                changed = true;
            }
            if (changed) renderer.sharedMaterials = materials;
        }
    }

    private static Material GetOrCreateConvertedMaterial(Material source, Shader shader)
    {
        const string folder = "Assets/Laboratory/Materials";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Laboratory", "Materials");
        string key = "missing";
        if (source != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string guid, out long localId))
            key = guid + "_" + localId;
        string path = folder + "/NV8_Converted_" + key + ".mat";
        Material converted = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (converted != null) return converted;
        converted = new Material(shader) { name = source != null ? "NV8 " + source.name : "NV8 Default" };
        AssetDatabase.CreateAsset(converted, path);
        return converted;
    }

    private static Texture GetBaseTexture(Material material)
    {
        if (material == null) return null;
        foreach (string name in new[] { "_BaseColorMap", "_UnlitColorMap", "_BaseMap", "_MainTex" })
            if (material.HasProperty(name) && material.GetTexture(name) != null) return material.GetTexture(name);
        return material.mainTexture;
    }

    private static Color GetBaseColor(Material material)
    {
        if (material == null) return Color.white;
        foreach (string name in new[] { "_BaseColor", "_UnlitColor", "_Color" })
            if (material.HasProperty(name)) return material.GetColor(name);
        return Color.white;
    }
}
#endif
