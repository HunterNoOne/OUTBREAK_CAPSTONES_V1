#if UNITY_EDITOR
using System;
using Fusion;
using Outbreak.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// NV8 / MG4 vaccine synthesizer prop layout for Map_bio_1_V2.
/// Always destroys any previous NV8 roots then places a clean Laboratory set:
/// table + chemistry glassware + clipboards + shelf/cart + missing page in SECRET_LAB.
/// </summary>
public static class ChemicalTaskSceneInstaller
{
    private const string ScenePath = "Assets/Scenes/Trieu/V3/Map_bio_1_V2.unity";
    private const string RootName = "NV8_ChemicalMixing";
    private const string MissingPageName = "NV8_MissingFormulaPage_SECRET_LAB";
    private const string PodChildName = "Vaccine thermal pod (picpod2)";

    /// <summary>
    /// Vị trí bàn pha user đã chỉnh tay trong map (giữ nguyên — KHÔNG theo Survivor SPAWN).
    /// </summary>
    private static readonly Vector3 LockedStationWorldPos = new Vector3(-42.9f, 0.02f, -40.6f);
    private static readonly Vector3 LockedPodOffset = new Vector3(2.0f, 0f, 0.75f);
    private static readonly Vector3 FallbackMissingPageWorldPos = new Vector3(1.5f, 0.12f, -32.6f);

    // Top of Outbreak menu — one click adds / replaces the vaccine bench on Map 1.
    [MenuItem("Outbreak/Thêm Bàn Pha Vaccine vào Map 1", priority = 0)]
    public static void MenuAddVaccineLabToMap()
    {
        if (!EditorUtility.DisplayDialog(
                "OUTBREAK — Bàn Pha Vaccine",
                "Thêm (hoặc làm lại) bàn pha vaccine MG4 vào Map_bio_1_V2?\n\n" +
                "• Giữ nguyên vị trí bàn bạn đã chỉnh (không theo Survivor SPAWN)\n" +
                "• picpod2 cạnh bàn + phiếu 3/3 ở SECRET_LAB\n\n" +
                "Scene sẽ được Save sau khi xong.",
                "Thêm vào Map",
                "Hủy"))
            return;

        try
        {
            GameObject root = InstallInternal();
            if (root == null) return;

            Selection.activeGameObject = root;
            EditorGUIUtility.PingObject(root);
            if (SceneView.lastActiveSceneView != null)
                SceneView.lastActiveSceneView.FrameSelected();

            EditorUtility.DisplayDialog(
                "OUTBREAK — Xong",
                "Đã thêm bàn pha vaccine vào Map 1.\n\n" +
                "Hierarchy: NV8_ChemicalMixing\n" +
                "Bàn lab (đong) + picpod2 (gắn/nhiệt) trong CHEMICAL\n" +
                "Phiếu 3: NV8_MissingFormulaPage_SECRET_LAB",
                "OK");
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            EditorUtility.DisplayDialog("OUTBREAK — Lỗi", ex.Message, "OK");
        }
    }

    [MenuItem("Outbreak/NV8/Rebuild vaccine lab task (force)", priority = 50)]
    public static void ForceRebuild()
    {
        InstallInternal();
    }

    [MenuItem("Outbreak/NV8/Install chemical task in Map 1", priority = 51)]
    public static void Install()
    {
        InstallInternal();
    }

    /// <summary>Rebuild the gameplay map without replacing the scene currently open in the Editor.</summary>
    public static void InstallGameplayMapInBackground()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Thoát Play Mode trước khi cập nhật map vaccine.");

        Scene previous = SceneManager.GetActiveScene();
        Scene target = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !target.isLoaded;
        if (openedHere)
            target = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        try
        {
            InstallInternal();
        }
        finally
        {
            if (previous.IsValid() && previous.isLoaded)
                EditorSceneManager.SetActiveScene(previous);
            if (openedHere && target.IsValid() && target.isLoaded)
                EditorSceneManager.CloseScene(target, true);
        }
    }

    /// <summary>Destroys any previous NV8 roots and places a fresh Laboratory layout. Returns the station root.</summary>
    public static GameObject InstallInternal()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException(
                "NV8 rebuild chỉ chạy ở Edit Mode. Thoát Play Mode rồi dùng menu Outbreak/NV8/Rebuild.");

        AssetDatabase.Refresh();
        // Ensure phial materials + PreparedSampleVial pickup exist before scene props reference them.
        PhialMg4AssetsBuilder.BuildAll();
        Mg4FormulaItemsBuilder.BuildAll();

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.isLoaded)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        else
            EditorSceneManager.SetActiveScene(scene);

        // Giữ vị trí bàn user đã kéo tay (nếu NV8 đang có trong scene).
        Vector3 preservedStation = LockedStationWorldPos;
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (go != null && go.name == RootName)
            {
                preservedStation = go.transform.position;
                Debug.Log($"[NV8] Preserving user-adjusted station position: {preservedStation}");
                break;
            }
        }

        RemoveExistingNv8(scene);

        ResolveLabAnchors(preservedStation, out Vector3 stationWorldPos, out Vector3 podWorldPos, out Vector3 missingPageWorldPos);
        Debug.Log($"[NV8] Anchors → station {stationWorldPos} | pod {podWorldPos} | page3 {missingPageWorldPos}");

        GameObject root = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(root, scene);
        root.transform.position = stationWorldPos;
        root.AddComponent<NetworkObject>();

        GameTaskObject task = root.AddComponent<GameTaskObject>();
        task.displayName = "Pha Chế " + Mg4EmptyPhialItems.FinalDisplayName;
        task.isMandatory = true;

        ChemicalMixingStation station = root.AddComponent<ChemicalMixingStation>();
        BindVaccineReward(station);

        // 1) Workbench
        Bounds tableBounds = PlaceModel(
            "Assets/Laboratory/LabTable/lab table.fbx",
            "Lab table",
            root.transform,
            stationWorldPos,
            horizontalSize: 2.35f);
        ApplyBaseTexture(
            root.transform.Find("Lab table"),
            "Lab table material",
            "Assets/Laboratory/LabTable/Color Pallte (1).png");

        BoxCollider solid = root.AddComponent<BoxCollider>();
        solid.isTrigger = false;
        solid.center = root.transform.InverseTransformPoint(tableBounds.center);
        solid.size = tableBounds.size;

        BoxCollider interaction = root.AddComponent<BoxCollider>();
        interaction.isTrigger = true;
        interaction.center = root.transform.InverseTransformPoint(
            new Vector3(tableBounds.center.x, tableBounds.max.y + 0.12f, tableBounds.center.z));
        interaction.size = new Vector3(
            Mathf.Max(2.2f, tableBounds.size.x * 0.95f),
            0.4f,
            Mathf.Max(1.2f, tableBounds.size.z * 0.95f));

        // 2) Chemistry set ON the table (back) — keep as dressing, not the measuring vials
        PlaceOnTable(
            "Assets/Laboratory/BasicChemistry/CHEM.fbx",
            "Chemistry glassware",
            root.transform,
            tableBounds,
            localOffsetFromSurfaceCenter: new Vector3(-0.55f, 0f, 0.22f),
            horizontalSize: 0.62f);

        // 3) Compact lab kit rear-right
        PlaceOnTable(
            "Assets/Laboratory/LabKit/Lab kit.glb",
            "Lab kit",
            root.transform,
            tableBounds,
            localOffsetFromSurfaceCenter: new Vector3(0.62f, 0f, 0.12f),
            horizontalSize: 0.48f);

        // 3b) PCR plate + measuring phials (ẩn đến khi lắp 3 lọ rỗng) + 3 lọ rỗng nhặt được
        PlacePcrPlateAndMeasuringVials(root.transform, tableBounds, station);

        // 4) Hint clipboards — Stage1 vials (left) / Stage2 thermal (right)
        PlaceOnTable(
            "Assets/Laboratory/Clipboard/tabletpen.fbx",
            "Formula clipboard 1",
            root.transform,
            tableBounds,
            localOffsetFromSurfaceCenter: new Vector3(-0.72f, 0f, -0.42f),
            horizontalSize: 0.38f);
        PlaceOnTable(
            "Assets/Laboratory/Clipboard/tabletpen.fbx",
            "Formula clipboard 2",
            root.transform,
            tableBounds,
            localOffsetFromSurfaceCenter: new Vector3(0.72f, 0f, -0.42f),
            horizontalSize: 0.38f);
        ApplyBaseTexture(
            root.transform.Find("Formula clipboard 1"),
            "Formula clipboard 1 material",
            "Assets/Laboratory/Clipboard/FormulaClipboard_01.png");
        ApplyBaseTexture(
            root.transform.Find("Formula clipboard 2"),
            "Formula clipboard 2 material",
            "Assets/Laboratory/Clipboard/FormulaClipboard_02.png");

        // 5) Room dressing — shelf left, cart right (not stacked on the bench)
        PlaceModel(
            "Assets/Laboratory/LabShelfCart/Lab_shelf/SM_lab_shelf_01.fbx",
            "Lab shelf",
            root.transform,
            new Vector3(stationWorldPos.x - 2.55f, stationWorldPos.y, stationWorldPos.z + 0.35f),
            horizontalSize: 1.0f);
        PlaceModel(
            "Assets/Laboratory/LabShelfCart/Utility_cart/SM_Utility_cart.fbx",
            "Utility cart",
            root.transform,
            new Vector3(stationWorldPos.x + 2.45f, stationWorldPos.y, stationWorldPos.z + 0.2f),
            horizontalSize: 0.95f);
        ApplyBaseTexture(
            root.transform.Find("Lab shelf"),
            "Lab shelf material",
            "Assets/Laboratory/LabShelfCart/Lab_shelf/T_Lab_shelf_metal_D.jpg");
        ApplyBaseTexture(
            root.transform.Find("Utility cart"),
            "Utility cart material",
            "Assets/Laboratory/LabShelfCart/Utility_cart/T_Utility_cart_metal_D.jpg");

        // 6) picpod2 — thermal insert station (Bước 2 + 3)
        Bounds podBounds = PlaceModel(
            "Assets/Laboratory/Extras/picpod2.fbx",
            PodChildName,
            root.transform,
            podWorldPos,
            horizontalSize: 1.15f);
        Transform podTransform = root.transform.Find(PodChildName);
        if (podTransform != null)
        {
            BoxCollider podHit = podTransform.gameObject.GetComponent<BoxCollider>();
            if (podHit == null) podHit = podTransform.gameObject.AddComponent<BoxCollider>();
            podHit.isTrigger = true;
            Vector3 lossy = podTransform.lossyScale;
            podHit.center = podTransform.InverseTransformPoint(podBounds.center);
            podHit.size = new Vector3(
                Mathf.Max(1.0f, podBounds.size.x) / Mathf.Max(0.01f, lossy.x),
                Mathf.Max(1.2f, podBounds.size.y) / Mathf.Max(0.01f, lossy.y),
                Mathf.Max(1.0f, podBounds.size.z) / Mathf.Max(0.01f, lossy.z));

            VaccineSynthesisPod pod = podTransform.GetComponent<VaccineSynthesisPod>();
            if (pod == null) pod = podTransform.gameObject.AddComponent<VaccineSynthesisPod>();
            pod.SetStation(station);
            SerializedObject podSo = new SerializedObject(pod);
            SerializedProperty stationProp = podSo.FindProperty("station");
            if (stationProp != null)
            {
                stationProp.objectReferenceValue = station;
                podSo.ApplyModifiedPropertiesWithoutUndo();
            }
            station.SetThermalPod(podTransform);
            SerializedObject stationSo = new SerializedObject(station);
            SerializedProperty thermalProp = stationSo.FindProperty("thermalPod");
            if (thermalProp != null)
            {
                thermalProp.objectReferenceValue = podTransform;
                stationSo.ApplyModifiedPropertiesWithoutUndo();
            }
            PlaceInsertedVialOnPod(podTransform, station);
            EditorUtility.SetDirty(pod);
            EditorUtility.SetDirty(station);
            // picpod2 FBX has TexTools vertex-color IDs but no albedo textures → paint HDRP solids.
            ApplyPicpodColors(podTransform);
        }

        // 7) Missing formula page 3/3 in SECRET_LAB
        GameObject clue = new GameObject(MissingPageName);
        SceneManager.MoveGameObjectToScene(clue, scene);
        clue.transform.position = missingPageWorldPos;
        Bounds paperBounds = PlaceModel(
            "Assets/Laboratory/Papers/Papers.glb",
            "Missing paper model",
            clue.transform,
            missingPageWorldPos,
            horizontalSize: 0.48f);
        CreatePageSurface(
            "Formula 3/3",
            clue.transform,
            new Vector3(missingPageWorldPos.x, paperBounds.max.y + 0.01f, missingPageWorldPos.z),
            "03");
        BoxCollider clueCollider = clue.AddComponent<BoxCollider>();
        clueCollider.isTrigger = true;
        // Tall/wide trigger so OverlapSphere + camera ray can hit it on the SECRET_LAB floor.
        clueCollider.center = new Vector3(0f, 0.45f, 0f);
        clueCollider.size = new Vector3(1.4f, 1.0f, 1.4f);
        ChemicalFormulaPage page = clue.AddComponent<ChemicalFormulaPage>();
        SetObjectReference(page, "station", station);
        SetObjectReference(
            page,
            "pageTexture",
            AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Laboratory/FormulaPages/Formula_03.png"));
        SetObjectReference(station, "missingPage", clue.transform);

        EnsureClipboardInteractions(root, station);
        RepairMaterials(root);
        RepairMaterials(clue);
        BumpTaskActivationCount(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log(
            "[NV8] Rebuilt MG4 vaccine lab at CHEMICAL " + stationWorldPos +
            "; picpod2 at " + podWorldPos +
            "; missing page at SECRET_LAB " + missingPageWorldPos +
            ". Flow: nhặt 3 lọ rỗng → lắp bàn → đong → " + Mg4EmptyPhialItems.NearStableDisplayName + " → gắn picpod2 → " + Mg4EmptyPhialItems.FinalDisplayName + ".");
        return root;
    }

    /// <summary>
    /// Station/pod: giữ vị trí user đã chỉnh (preserved / LockedStationWorldPos).
    /// Không dùng Survivor SPAWN. Page 3: neo SECRET_LAB.
    /// </summary>
    private static void ResolveLabAnchors(
        Vector3 preservedStation,
        out Vector3 stationPos,
        out Vector3 podPos,
        out Vector3 pagePos)
    {
        // Ưu tiên vị trí NV8 đang có (user kéo tay) → không thì khóa cố định.
        stationPos = preservedStation.sqrMagnitude > 0.01f ? preservedStation : LockedStationWorldPos;
        // Chuẩn hóa Y sát sàn nếu raycast được, nhưng giữ nguyên XZ user chỉnh.
        Vector3 floorProbe = stationPos + Vector3.up * 3f;
        if (Physics.Raycast(floorProbe, Vector3.down, out RaycastHit hit, 20f))
            stationPos = new Vector3(stationPos.x, hit.point.y + 0.02f, stationPos.z);

        podPos = stationPos + LockedPodOffset;
        pagePos = FallbackMissingPageWorldPos;

        if (TryGetRoomFloorAnchor("SECRET_LAB", out Vector3 secretFloor, out Vector3 secretSize))
        {
            pagePos = secretFloor + new Vector3(
                Mathf.Clamp(secretSize.x * 0.15f, 0.5f, 1.8f),
                0.04f,
                -Mathf.Min(1.0f, secretSize.z * 0.1f));
            Debug.Log($"[NV8] SECRET_LAB floor center {secretFloor} size {secretSize}");
        }
    }

    private static bool TryGetRoomFloorAnchor(string roomKeyword, out Vector3 floorCenter, out Vector3 size)
    {
        floorCenter = Vector3.zero;
        size = Vector3.zero;

        Renderer[] renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        bool any = false;
        Bounds combined = default;

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null) continue;
            string n = renderer.gameObject.name;
            if (n.IndexOf(roomKeyword, StringComparison.OrdinalIgnoreCase) < 0) continue;
            // Skip tiny gizmos / UI; prefer floor-ish / furniture meshes.
            Bounds b = renderer.bounds;
            if (b.size.sqrMagnitude < 0.01f) continue;
            if (!any)
            {
                combined = b;
                any = true;
            }
            else
            {
                combined.Encapsulate(b);
            }
        }

        if (!any) return false;

        // Floor point: XZ center, Y = bottom of combined bounds.
        floorCenter = new Vector3(combined.center.x, combined.min.y, combined.center.z);
        size = combined.size;
        return size.x > 1f && size.z > 1f;
    }

    private static void PlacePcrPlateAndMeasuringVials(
        Transform root,
        Bounds tableBounds,
        ChemicalMixingStation station)
    {
        const string platePath = "Assets/Laboratory/PcrPlate/cgt_pcr_plate_nakedsingularity.obj";
        Bounds plateBounds = PlaceOnTable(
            platePath,
            "PCR plate",
            root,
            tableBounds,
            localOffsetFromSurfaceCenter: new Vector3(0.05f, 0f, -0.18f),
            horizontalSize: 0.55f);

        Transform plateTf = root.Find("PCR plate");
        Material plateMat = PhialMg4AssetsBuilder.EnsurePlateMaterial();
        if (plateTf != null)
            PhialMg4AssetsBuilder.ApplyMaterialToRenderers(plateTf.gameObject, plateMat);

        Material phialMat = PhialMg4AssetsBuilder.EnsurePhialMaterial();
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(PhialMg4AssetsBuilder.PhialsFbx);
        if (source == null)
            throw new InvalidOperationException("NV8 missing Phials_Collection.fbx");

        GameObject collection = (GameObject)PrefabUtility.InstantiatePrefab(source);
        collection.name = "Phials_Collection_Temp";
        PhialMg4AssetsBuilder.DisableRackMeshes(collection);

        string[] preferred =
        {
            "Phial_Blank_1", "Phial_Blank_2", "Phial_Blank_3",
            "Phial_Telepathy", "Phial_Marsupial", "Phial_Telekinesis"
        };
        var sources = new System.Collections.Generic.List<Transform>();
        foreach (string name in preferred)
        {
            Transform t = FindChildRecursive(collection.transform, name);
            if (t != null && t.GetComponentInChildren<Renderer>(true) != null)
                sources.Add(t);
            if (sources.Count >= 3) break;
        }

        if (sources.Count < 3)
        {
            foreach (Transform t in collection.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.IndexOf("Rack", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (t.GetComponent<Renderer>() == null) continue;
                if (t.name.IndexOf("Phial", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (sources.Contains(t)) continue;
                sources.Add(t);
                if (sources.Count >= 3) break;
            }
        }

        if (sources.Count < 3)
        {
            UnityEngine.Object.DestroyImmediate(collection);
            throw new InvalidOperationException("NV8 needs at least 3 phial meshes in Phials_Collection.fbx");
        }

        Vector3 plateTop = new Vector3(plateBounds.center.x, plateBounds.max.y, plateBounds.center.z);
        float[] xOffsets = { -0.09f, 0f, 0.09f };
        string[] vialNames = { "Measuring Phial A", "Measuring Phial B", "Measuring Phial C" };
        Transform[] vialTfs = new Transform[3];

        for (int i = 0; i < 3; i++)
        {
            GameObject vial = UnityEngine.Object.Instantiate(sources[i].gameObject, root);
            vial.name = vialNames[i];
            // Ẩn đến khi người chơi lắp đủ 3 lọ rỗng.
            vial.SetActive(false);
            foreach (Collider c in vial.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(c);
            PhialMg4AssetsBuilder.ApplyMaterialToRenderers(vial, phialMat);

            Bounds vb = RendererBounds(vial);
            float maxDim = Mathf.Max(vb.size.x, Mathf.Max(vb.size.y, vb.size.z));
            if (maxDim > 0.001f)
                vial.transform.localScale *= 0.16f / maxDim;

            vb = RendererBounds(vial);
            Vector3 targetBottom = plateTop + new Vector3(xOffsets[i], 0.002f, 0f);
            vial.transform.position = targetBottom;
            vb = RendererBounds(vial);
            vial.transform.position += targetBottom - new Vector3(vb.center.x, vb.min.y, vb.center.z);
            vialTfs[i] = vial.transform;
        }

        // 3 lọ rỗng đặt phía trước bàn — nhặt vào túi trước khi đong.
        string[] emptyNames = { "Empty Phial Pickup A", "Empty Phial Pickup B", "Empty Phial Pickup C" };
        float[] emptyX = { -0.22f, 0f, 0.22f };
        Transform[] emptyTfs = new Transform[3];
        Vector3 frontTop = new Vector3(tableBounds.center.x, tableBounds.max.y, tableBounds.center.z - tableBounds.size.z * 0.38f);

        for (int i = 0; i < 3; i++)
        {
            GameObject empty = UnityEngine.Object.Instantiate(sources[i].gameObject, root);
            empty.name = emptyNames[i];
            empty.SetActive(true);
            foreach (Collider c in empty.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(c);
            PhialMg4AssetsBuilder.ApplyMaterialToRenderers(empty, phialMat);

            Bounds vb = RendererBounds(empty);
            float maxDim = Mathf.Max(vb.size.x, Mathf.Max(vb.size.y, vb.size.z));
            if (maxDim > 0.001f)
                empty.transform.localScale *= 0.17f / maxDim;

            vb = RendererBounds(empty);
            Vector3 targetBottom = frontTop + new Vector3(emptyX[i], 0.002f, 0f);
            empty.transform.position = targetBottom;
            vb = RendererBounds(empty);
            empty.transform.position += targetBottom - new Vector3(vb.center.x, vb.min.y, vb.center.z);

            BoxCollider hit = empty.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            vb = RendererBounds(empty);
            hit.center = empty.transform.InverseTransformPoint(vb.center);
            Vector3 size = empty.transform.InverseTransformVector(vb.size);
            hit.size = new Vector3(Mathf.Abs(size.x) * 1.2f, Mathf.Abs(size.y) * 1.2f, Mathf.Abs(size.z) * 1.2f);

            Mg4EmptyPhialWorldPickup pickup = empty.AddComponent<Mg4EmptyPhialWorldPickup>();
            pickup.Bind(station, i);
            SerializedObject pickupSo = new SerializedObject(pickup);
            SetObjectRef(pickupSo, "station", station);
            SerializedProperty idxProp = pickupSo.FindProperty("phialIndex");
            if (idxProp != null) idxProp.intValue = i;
            pickupSo.ApplyModifiedPropertiesWithoutUndo();

            emptyTfs[i] = empty.transform;
        }

        UnityEngine.Object.DestroyImmediate(collection);

        station.SetMeasuringVialVisuals(vialTfs[0], vialTfs[1], vialTfs[2]);
        station.SetWorldEmptyPhialVisuals(emptyTfs[0], emptyTfs[1], emptyTfs[2]);
        SerializedObject so = new SerializedObject(station);
        SetObjectRef(so, "measuringVialA", vialTfs[0]);
        SetObjectRef(so, "measuringVialB", vialTfs[1]);
        SetObjectRef(so, "measuringVialC", vialTfs[2]);
        SetObjectRef(so, "worldEmptyPhialA", emptyTfs[0]);
        SetObjectRef(so, "worldEmptyPhialB", emptyTfs[1]);
        SetObjectRef(so, "worldEmptyPhialC", emptyTfs[2]);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(station);
    }

    private static void PlaceInsertedVialOnPod(Transform podTransform, ChemicalMixingStation station)
    {
        if (podTransform == null || station == null) return;

        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(PhialMg4AssetsBuilder.PhialsFbx);
        if (source == null) return;

        GameObject collection = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PhialMg4AssetsBuilder.DisableRackMeshes(collection);
        Transform phialSrc = PhialMg4AssetsBuilder.FindPreferredPhialSource(collection);
        if (phialSrc == null)
        {
            UnityEngine.Object.DestroyImmediate(collection);
            return;
        }

        GameObject inserted = UnityEngine.Object.Instantiate(phialSrc.gameObject, podTransform);
        inserted.name = "Inserted Prepared Vial";
        foreach (Collider c in inserted.GetComponentsInChildren<Collider>(true))
            UnityEngine.Object.DestroyImmediate(c);
        PhialMg4AssetsBuilder.ApplyMaterialToRenderers(inserted, PhialMg4AssetsBuilder.EnsurePhialMaterial());

        Bounds pb = RendererBounds(podTransform.gameObject);
        Bounds vb = RendererBounds(inserted);
        float maxDim = Mathf.Max(vb.size.x, Mathf.Max(vb.size.y, vb.size.z));
        if (maxDim > 0.001f)
            inserted.transform.localScale *= 0.14f / maxDim;

        // Seat near top-front of picpod bay
        Vector3 seat = new Vector3(pb.center.x, pb.max.y - 0.08f, pb.center.z - pb.size.z * 0.15f);
        inserted.transform.position = seat;
        vb = RendererBounds(inserted);
        inserted.transform.position += seat - new Vector3(vb.center.x, vb.min.y, vb.center.z);
        inserted.SetActive(false);

        UnityEngine.Object.DestroyImmediate(collection);

        station.SetInsertedVialVisual(inserted.transform);
        SerializedObject so = new SerializedObject(station);
        SetObjectRef(so, "insertedVialVisual", inserted.transform);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(station);
    }

    private static void SetObjectRef(SerializedObject so, string prop, UnityEngine.Object value)
    {
        SerializedProperty p = so.FindProperty(prop);
        if (p != null) p.objectReferenceValue = value;
    }

    private static void RemoveExistingNv8(Scene scene)
    {
        // Collect first — DestroyImmediate while iterating root list is unsafe.
        var toDestroy = new System.Collections.Generic.List<GameObject>();
        foreach (GameObject existing in scene.GetRootGameObjects())
        {
            if (existing == null) continue;
            if (existing.name == RootName || existing.name == MissingPageName)
                toDestroy.Add(existing);
        }

        foreach (GameObject go in toDestroy)
        {
            Debug.Log("[NV8] Removing old setup: " + go.name);
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    /// <summary>Places a model so its bottom rests on the table top, offset from table center.</summary>
    private static Bounds PlaceOnTable(
        string path,
        string name,
        Transform parent,
        Bounds tableBounds,
        Vector3 localOffsetFromSurfaceCenter,
        float horizontalSize)
    {
        Vector3 surfaceCenter = new Vector3(tableBounds.center.x, tableBounds.max.y, tableBounds.center.z);
        Vector3 worldBottomCenter = surfaceCenter + localOffsetFromSurfaceCenter;
        return PlaceModel(path, name, parent, worldBottomCenter, horizontalSize);
    }

    private static Bounds PlaceModel(
        string path,
        string name,
        Transform parent,
        Vector3 centerAtBottom,
        float horizontalSize)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (source == null)
            throw new InvalidOperationException("NV8 model missing: " + path);

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source, parent.gameObject.scene);
        model.name = name;
        model.transform.SetParent(parent, true);
        model.transform.SetPositionAndRotation(centerAtBottom, Quaternion.identity);

        Bounds bounds = RendererBounds(model);
        float size = Mathf.Max(bounds.size.x, bounds.size.z);
        if (size > 0.001f)
            model.transform.localScale *= horizontalSize / size;

        bounds = RendererBounds(model);
        Vector3 delta = centerAtBottom - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        model.transform.position += delta;
        return RendererBounds(model);
    }

    private static Bounds RendererBounds(GameObject model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            throw new InvalidOperationException("NV8 model has no renderer: " + model.name);

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static void CreatePageSurface(string name, Transform parent, Vector3 position, string number)
    {
        string texturePath = $"Assets/Laboratory/FormulaPages/Formula_{number}.png";
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if (texture == null)
            throw new InvalidOperationException("NV8 formula texture missing: " + texturePath);

        string materialPath = $"Assets/Laboratory/FormulaPages/Formula_{number}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            Shader shader = Shader.Find("HDRP/Unlit") ?? Shader.Find("Unlit/Texture");
            material = new Material(shader) { name = "Formula " + number };
            if (material.HasProperty("_UnlitColorMap"))
                material.SetTexture("_UnlitColorMap", texture);
            else
                material.mainTexture = texture;
            AssetDatabase.CreateAsset(material, materialPath);
        }

        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = name;
        quad.transform.SetParent(parent, true);
        quad.transform.SetPositionAndRotation(position, Quaternion.Euler(-90f, 0f, 0f));
        quad.transform.localScale = new Vector3(0.36f, 0.46f, 1f);
        UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    /// <summary>
    /// picpod2 has no albedo maps (only Blender TexTools vertex IDs). Assign solid HDRP lab colors
    /// so the machine is readable in-game: dark metal body, teal accents, dim screen planes.
    /// </summary>
    private static void ApplyPicpodColors(Transform podRoot)
    {
        if (podRoot == null) return;
        Shader lit = Shader.Find("HDRP/Lit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (lit == null) return;

        Material body = GetOrCreateSolidMaterial("Picpod2 Body Metal", lit, new Color(0.18f, 0.20f, 0.22f, 1f), metallic: 0.85f, smoothness: 0.45f);
        Material accent = GetOrCreateSolidMaterial("Picpod2 Accent Teal", lit, new Color(0.08f, 0.55f, 0.52f, 1f), metallic: 0.35f, smoothness: 0.55f);
        Material screen = GetOrCreateSolidMaterial("Picpod2 Screen Glow", lit, new Color(0.12f, 0.75f, 0.68f, 1f), metallic: 0.05f, smoothness: 0.8f);
        Material detail = GetOrCreateSolidMaterial("Picpod2 Detail Dark", lit, new Color(0.08f, 0.09f, 0.10f, 1f), metallic: 0.7f, smoothness: 0.35f);

        foreach (Renderer renderer in podRoot.GetComponentsInChildren<Renderer>(true))
        {
            string n = renderer.gameObject.name.ToLowerInvariant();
            Material pick = body;
            if (n.Contains("plane")) pick = screen;
            else if (n.Contains("cylinder") && (n.Contains("001") || n.Contains("002") || n.Contains("003")))
                pick = accent;
            else if (n.Contains("curve") || n.Contains("bevel"))
                pick = detail;
            else if (n.Contains("cylinder"))
                pick = accent;

            Material[] mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = pick;
            renderer.sharedMaterials = mats;
        }
    }

    private static Material GetOrCreateSolidMaterial(string materialName, Shader shader, Color color, float metallic, float smoothness)
    {
        const string folder = "Assets/Laboratory/Materials";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/Laboratory", "Materials");

        string path = folder + "/" + materialName + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader) { name = materialName };
            AssetDatabase.CreateAsset(material, path);
        }

        material.shader = shader;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        else if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void ApplyBaseTexture(Transform model, string materialName, string texturePath)
    {
        if (model == null) return;
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if (texture == null) return;

        const string folder = "Assets/Laboratory/Materials";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/Laboratory", "Materials");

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
        if (material.HasProperty("_BaseColorMap"))
            material.SetTexture("_BaseColorMap", texture);
        else
            material.mainTexture = texture;
        EditorUtility.SetDirty(material);

        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
                materials[i] = material;
            renderer.sharedMaterials = materials;
        }
    }

    private static void EnsureClipboardInteractions(GameObject root, ChemicalMixingStation station)
    {
        for (int number = 1; number <= 2; number++)
        {
            Transform clipboard = root.transform.Find("Formula clipboard " + number);
            if (clipboard == null) continue;

            // Remove leftover formula quads from older installs if any under this root.
            Transform surface = FindChildRecursive(root.transform, "Formula " + number + "/3");
            if (surface != null)
                UnityEngine.Object.DestroyImmediate(surface.gameObject);

            ApplyBaseTexture(
                clipboard,
                "Formula clipboard " + number + " material",
                $"Assets/Laboratory/Clipboard/FormulaClipboard_0{number}.png");

            Bounds bounds = RendererBounds(clipboard.gameObject);
            BoxCollider hitbox = clipboard.GetComponent<BoxCollider>();
            if (hitbox == null)
                hitbox = clipboard.gameObject.AddComponent<BoxCollider>();
            hitbox.isTrigger = true;
            hitbox.center = clipboard.InverseTransformPoint(bounds.center);
            Vector3 lossy = clipboard.lossyScale;
            hitbox.size = new Vector3(
                Mathf.Max(0.4f, bounds.size.x) / Mathf.Max(0.01f, lossy.x),
                Mathf.Max(0.12f, bounds.size.y) / Mathf.Max(0.01f, lossy.y),
                Mathf.Max(0.4f, bounds.size.z) / Mathf.Max(0.01f, lossy.z));

            ChemicalFormulaSheet sheet = clipboard.GetComponent<ChemicalFormulaSheet>();
            if (sheet == null)
                sheet = clipboard.gameObject.AddComponent<ChemicalFormulaSheet>();

            SerializedObject serialized = new SerializedObject(sheet);
            serialized.FindProperty("pageNumber").intValue = number;
            serialized.FindProperty("pageTexture").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Laboratory/FormulaPages/Formula_0{number}.png");
            serialized.FindProperty("station").objectReferenceValue = station;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void BumpTaskActivationCount(Scene scene)
    {
        TaskManager manager = null;
        foreach (GameObject sceneRoot in scene.GetRootGameObjects())
        {
            manager = sceneRoot.GetComponentInChildren<TaskManager>(true);
            if (manager != null) break;
        }

        if (manager == null) return;
        SerializedObject serialized = new SerializedObject(manager);
        SerializedProperty count = serialized.FindProperty("tasksToActivate");
        if (count != null)
            count.intValue = Mathf.Max(count.intValue, 4);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(manager);
    }

    private static void BindVaccineReward(ChemicalMixingStation station)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Invertory/Vaccine.prefab");
        NetworkObject reward = prefab != null ? prefab.GetComponent<NetworkObject>() : null;
        if (reward != null)
            SetObjectReference(station, "vaccinePickupPrefab", reward);
    }

    private static void SetObjectReference(UnityEngine.Object owner, string propertyName, UnityEngine.Object target)
    {
        SerializedObject serialized = new SerializedObject(owner);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException("NV8 serialized field missing: " + propertyName);
        property.objectReferenceValue = target;
        serialized.ApplyModifiedPropertiesWithoutUndo();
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
        if (lit == null || unlit == null)
            throw new InvalidOperationException("HDRP shaders are unavailable in this project.");

        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < materials.Length; i++)
            {
                Material original = materials[i];
                if (original != null && original.shader != null &&
                    original.shader.name.StartsWith("HDRP/", StringComparison.Ordinal))
                    continue;

                bool isUnlit = original != null && original.shader != null &&
                               original.shader.name.Contains("Unlit");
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

            if (changed)
                renderer.sharedMaterials = materials;
        }
    }

    private static Material GetOrCreateConvertedMaterial(Material source, Shader shader)
    {
        const string folder = "Assets/Laboratory/Materials";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/Laboratory", "Materials");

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
            if (material.HasProperty(name) && material.GetTexture(name) != null)
                return material.GetTexture(name);
        return material.mainTexture;
    }

    private static Color GetBaseColor(Material material)
    {
        if (material == null) return Color.white;
        foreach (string name in new[] { "_BaseColor", "_UnlitColor", "_Color" })
            if (material.HasProperty(name))
                return material.GetColor(name);
        return Color.white;
    }
}
#endif
