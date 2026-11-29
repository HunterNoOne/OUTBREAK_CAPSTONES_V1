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
    // Primary scene in Dat01 (unified workspace).
    private const string ScenePath = "Assets/Scenes/Phuc/Phuc03/Map_bio_1_V3.unity";
    private const string RootName = "NV8_ChemicalMixing";
    private const string MissingPageName = "Formula clipboard3_MissingFormulaPage";
    private const string LegacyMissingPageName = "NV8_MissingFormulaPage_SECRET_LAB";
    private const string PodChildName = "Vaccine thermal pod (picpod2)";
    private const string SecretRoomName = "LAB3_Room_SECRET_LAB.001";
    private const string DisplayModelPath =
        "Assets/Laboratory/Survivor_DieuChe/display-terminal/source/Display Textured Blender.glb";
    private const string DisplayChildName = "Display Blender Station";

    /// <summary>
    /// Core: Display terminal = game số 1 (đưa 3 lọ + đong). PCR/lọ trước màn hình + picpod cạnh.
    /// </summary>
    private static readonly Vector3 LockedStationWorldPos = new Vector3(-45.5f, 0.02f, -27.0f);
    private static readonly Vector3 LockedPodLocalOffset = new Vector3(1.85f, 0f, 0f);
    private static readonly Vector3 FallbackMissingPageWorldPos = new Vector3(-39.4f, 0.12f, -33.4f);
    /// <summary>Yaw bàn lab (độ) — chỉnh nếu bàn vẫn quay sai tường CHEMICAL.</summary>
    private const float TableYawDegrees = 180f;

    private struct FormulaPlacement
    {
        public int Page;
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 LocalScale;
        public Transform Parent;
        public GameObject Source;
    }

    [MenuItem("Outbreak/Power & Acts/Install Chemical Station to Scene", priority = 0)]
    public static void MenuAddVaccineLabToMap()
    {
        Install();
    }

    [MenuItem("Outbreak/Power & Acts/Rebuild Chemical Station In-Place")]
    public static void RebuildMatchingPlaySetup()
    {
        Install();
    }

    public static void ForceRebuild()
    {
        InstallInternal();
    }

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
                "NV8 rebuild chỉ chạy ở Edit Mode. Thoát Play Mode rồi thử lại.");

        AssetDatabase.Refresh();
        // Ensure phial materials + PreparedSampleVial pickup exist before scene props reference them.
        PhialMg4AssetsBuilder.BuildAll();
        Mg4FormulaItemsBuilder.BuildAll();

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.isLoaded)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        else
            EditorSceneManager.SetActiveScene(scene);

        System.Collections.Generic.List<FormulaPlacement> capturedPapers = CaptureFormulaPlacements(scene);

        // Giữ vị trí user đã kéo: NV8 root hoặc DisplayTextured Blender đặt tay trong scene.
        Vector3 preservedStation = LockedStationWorldPos;
        Quaternion preservedRotation = Quaternion.Euler(0f, TableYawDegrees, 0f);
        Vector3? preservedPage = null;
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (go == null) continue;
            if (go.name == RootName)
            {
                preservedStation = go.transform.position;
                preservedRotation = go.transform.rotation;
                Debug.Log($"[NV8] Preserving station pos/rot: {preservedStation} / {preservedRotation.eulerAngles}");
            }
            else if (IsUserPlacedDisplay(go))
            {
                // Đáy máy gần sàn — tránh Y=1 như pivot mesh.
                Bounds db = RendererBounds(go);
                preservedStation = new Vector3(go.transform.position.x, db.min.y, go.transform.position.z);
                preservedRotation = Quaternion.Euler(0f, go.transform.eulerAngles.y, 0f);
                Debug.Log($"[NV8] Preserving hand-placed Display → {preservedStation} yaw {preservedRotation.eulerAngles.y}");
            }
            else if (IsMissingPageObjectName(go.name))
            {
                preservedPage = go.transform.position;
            }
        }

        foreach (FormulaPlacement paper in capturedPapers)
        {
            if (paper.Page == 3)
                preservedPage = paper.Position;
        }

        DestroyCapturedFormulaPapers(capturedPapers);
        RemoveExistingNv8(scene);

        ResolveLabAnchors(preservedStation, preservedPage, out Vector3 stationWorldPos, out Vector3 podWorldPos, out Vector3 missingPageWorldPos);
        Debug.Log($"[NV8] Core anchors → station {stationWorldPos} | pod {podWorldPos} | page3 {missingPageWorldPos}");

        GameObject root = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(root, scene);
        root.transform.SetPositionAndRotation(stationWorldPos, preservedRotation);
        root.AddComponent<NetworkObject>();

        GameTaskObject task = root.AddComponent<GameTaskObject>();
        task.displayName = "Pha Chế Ống Vaccine Gốc";
        task.isMandatory = true;

        ChemicalMixingStation station = root.AddComponent<ChemicalMixingStation>();
        BindVaccineReward(station);

        // 1) Display terminal = thân máy game số 1 (thay lab table). Survivor [E] màn hình → đưa 3 lọ → đong.
        Bounds displayBounds = PlaceModel(
            DisplayModelPath,
            DisplayChildName,
            root.transform,
            stationWorldPos,
            horizontalSize: 1.25f,
            worldRotation: preservedRotation);
        ApplyBaseTexture(
            root.transform.Find(DisplayChildName),
            "Display Blender material",
            "Assets/Laboratory/Survivor_DieuChe/display-terminal/textures/Display tesxtured from 3d coat_diffuse_1.png");

        // Solid = thân máy; Trigger = vùng đứng trước màn hình để tương tác.
        BoxCollider solid = root.AddComponent<BoxCollider>();
        solid.isTrigger = false;
        solid.center = root.transform.InverseTransformPoint(displayBounds.center);
        solid.size = displayBounds.size;

        BoxCollider interaction = root.AddComponent<BoxCollider>();
        interaction.isTrigger = true;
        Vector3 interactCenter = displayBounds.center
                                 + preservedRotation * new Vector3(0f, 0.15f, -0.35f);
        interactCenter.y = displayBounds.center.y + 0.2f;
        interaction.center = root.transform.InverseTransformPoint(interactCenter);
        interaction.size = new Vector3(
            Mathf.Max(1.4f, displayBounds.size.x * 1.05f),
            Mathf.Max(1.2f, displayBounds.size.y * 0.85f),
            Mathf.Max(1.1f, displayBounds.size.z * 0.75f));

        // 2) PCR + 3 lọ rỗng ngay trước màn hình (cùng máy — nhặt rồi [E] đưa vào game đong)
        PlacePcrPlateAndMeasuringVials(root.transform, displayBounds, station, preservedRotation);

        // 3) Formula papers — nếu scene đang chơi đã đặt sẵn thì giữ nguyên chỗ và cha.
        PlaceFormulaPaperOnTable(root.transform, displayBounds, station, 1, new Vector3(-0.55f, 0.02f, -0.15f), preservedRotation);
        PlaceFormulaPaperOnTable(root.transform, displayBounds, station, 2, new Vector3(0.55f, 0.02f, -0.15f), preservedRotation);
        ApplyCapturedFormulaPose(scene, root.transform, 1, capturedPapers);
        ApplyCapturedFormulaPose(scene, root.transform, 2, capturedPapers);

        // 4) picpod2 — bên cạnh bàn (local offset), không chồng bàn
        Vector3 podPos = stationWorldPos + preservedRotation * LockedPodLocalOffset;
        podPos.y = stationWorldPos.y;
        Bounds podBounds = PlaceModel(
            "Assets/Laboratory/Extras/picpod2.fbx",
            PodChildName,
            root.transform,
            podPos,
            horizontalSize: 1.05f,
            worldRotation: preservedRotation);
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

        // 5) Mảnh 3 — cùng script ItemPickupInteractable, tên khớp object trong game.
        GameObject clue = PlaceSecretLabFormulaPage(scene, station, missingPageWorldPos);
        ApplyCapturedFormulaPose(scene, root.transform, 3, capturedPapers);

        RepairMaterials(root);
        if (clue != null) RepairMaterials(clue);
        // RepairMaterials có thể bỏ texture Unlit — gắn lại giấy cho chắc nhìn thấy.
        RefreshAllFormulaPaperMaterials(root);
        if (clue != null) RefreshAllFormulaPaperMaterials(clue);
        BumpTaskActivationCount(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log(
            "[NV8] Core setup at " + stationWorldPos +
            "; picpod at " + podWorldPos +
            "; page3 at " + missingPageWorldPos +
            ". Flow: nhặt giấy/lọ → lắp bàn → đong → Vaccine gần ổn định → picpod → Vaccine Gốc.");
        return root;
    }

    /// <summary>
    /// Station: preserved / Locked. Page 3: preserved → LAB3_Room_SECRET_LAB → fallback Phuc01.
    /// </summary>
    private static void ResolveLabAnchors(
        Vector3 preservedStation,
        Vector3? preservedPage,
        out Vector3 stationPos,
        out Vector3 podPos,
        out Vector3 pagePos)
    {
        stationPos = preservedStation.sqrMagnitude > 0.01f ? preservedStation : LockedStationWorldPos;
        Vector3 floorProbe = stationPos + Vector3.up * 3f;
        if (Physics.Raycast(floorProbe, Vector3.down, out RaycastHit hit, 20f))
            stationPos = new Vector3(stationPos.x, hit.point.y + 0.02f, stationPos.z);

        podPos = stationPos + Quaternion.Euler(0f, TableYawDegrees, 0f) * LockedPodLocalOffset;
        podPos.y = stationPos.y;

        if (preservedPage.HasValue)
        {
            pagePos = preservedPage.Value;
            return;
        }

        if (TryGetNamedRoomAnchor(SecretRoomName, out Vector3 secretFloor))
        {
            pagePos = secretFloor + new Vector3(0.6f, 0.12f, -0.4f);
            Debug.Log($"[NV8] SECRET room anchor {SecretRoomName} → {pagePos}");
            return;
        }

        pagePos = FallbackMissingPageWorldPos;
        Debug.LogWarning("[NV8] SECRET room not found — using Phuc01 fallback page pos " + pagePos);
    }

    private static bool TryGetNamedRoomAnchor(string exactOrContainsName, out Vector3 floorCenter)
    {
        floorCenter = Vector3.zero;
        GameObject room = GameObject.Find(exactOrContainsName);
        if (room == null)
        {
            foreach (Renderer renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (renderer == null) continue;
                if (!string.Equals(renderer.gameObject.name, exactOrContainsName, StringComparison.OrdinalIgnoreCase)
                    && renderer.gameObject.name.IndexOf("Room_SECRET_LAB", StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                room = renderer.gameObject;
                break;
            }
        }

        if (room == null) return false;
        Renderer[] renderers = room.GetComponentsInChildren<Renderer>(true);
        if (renderers == null || renderers.Length == 0) return false;
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        floorCenter = new Vector3(b.center.x, b.min.y + 0.04f, b.center.z);
        return true;
    }

    private static void PlacePcrPlateAndMeasuringVials(
        Transform root,
        Bounds tableBounds,
        ChemicalMixingStation station,
        Quaternion tableRotation)
    {
        const string platePath = "Assets/Laboratory/PcrPlate/cgt_pcr_plate_nakedsingularity.obj";
        // Khay + 3 ống ngay trước mặt màn hình Display.
        Bounds plateBounds = PlaceOnTable(
            platePath,
            "PCR plate",
            root,
            tableBounds,
            localOffsetFromSurfaceCenter: new Vector3(0f, 0.01f, -0.55f),
            horizontalSize: 0.55f,
            tableRotation: tableRotation);

        Transform plateTf = root.Find("PCR plate");
        if (plateTf == null)
            throw new InvalidOperationException("NV8 PCR plate missing after PlaceOnTable.");

        Material plateMat = PhialMg4AssetsBuilder.EnsurePlateMaterial();
        PhialMg4AssetsBuilder.ApplyMaterialToRenderers(plateTf.gameObject, plateMat);

        // Collider khay — giữ phial đứng trong plate.
        BoxCollider plateHit = plateTf.GetComponent<BoxCollider>();
        if (plateHit == null) plateHit = plateTf.gameObject.AddComponent<BoxCollider>();
        plateHit.isTrigger = false;
        Vector3 plateLossy = plateTf.lossyScale;
        plateHit.center = plateTf.InverseTransformPoint(plateBounds.center);
        plateHit.size = new Vector3(
            Mathf.Max(0.2f, plateBounds.size.x) / Mathf.Max(0.01f, plateLossy.x),
            Mathf.Max(0.02f, plateBounds.size.y) / Mathf.Max(0.01f, plateLossy.y),
            Mathf.Max(0.2f, plateBounds.size.z) / Mathf.Max(0.01f, plateLossy.z));

        Material phialMat = PhialMg4AssetsBuilder.EnsurePhialMaterial();
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(PhialMg4AssetsBuilder.PhialsFbx);
        if (source == null)
            throw new InvalidOperationException("NV8 missing Phials_Collection.fbx");

        GameObject collection = (GameObject)PrefabUtility.InstantiatePrefab(source);
        collection.name = "Phials_Collection_Temp";
        PhialMg4AssetsBuilder.DisableRackMeshes(collection);

        var sources = CollectPhialSources(collection, 3);
        if (sources.Count < 3)
        {
            UnityEngine.Object.DestroyImmediate(collection);
            throw new InvalidOperationException("NV8 needs at least 3 phial meshes in Phials_Collection.fbx");
        }

        // 3 giếng giữa khay PCR — empty + measuring dùng chung chỗ cắm ống nghiệm.
        float wellSpacing = Mathf.Clamp(plateBounds.size.x * 0.18f, 0.045f, 0.07f);
        Vector3[] wellLocals =
        {
            new Vector3(-wellSpacing, 0.012f, 0f),
            new Vector3(0f, 0.012f, 0f),
            new Vector3(wellSpacing, 0.012f, 0f)
        };

        string[] vialNames = { "Measuring Phial A", "Measuring Phial B", "Measuring Phial C" };
        string[] emptyNames = { "Empty Phial Pickup A", "Empty Phial Pickup B", "Empty Phial Pickup C" };
        Transform[] vialTfs = new Transform[3];
        Transform[] emptyTfs = new Transform[3];

        for (int i = 0; i < 3; i++)
        {
            GameObject vial = UnityEngine.Object.Instantiate(sources[i].gameObject);
            vial.name = vialNames[i];
            vial.SetActive(false);
            SeatPhialUprightInPlate(vial, plateTf, wellLocals[i], targetHeight: 0.15f, phialMat);
            vialTfs[i] = vial.transform;

            GameObject empty = UnityEngine.Object.Instantiate(sources[i].gameObject);
            empty.name = emptyNames[i];
            empty.SetActive(true);
            SeatPhialUprightInPlate(empty, plateTf, wellLocals[i], targetHeight: 0.16f, phialMat);
            FitUprightPhialCollider(empty);
            // Kinematic — đứng yên trong khay; rớt vật lý chỉ khi drop từ túi (dropPrefab).
            Rigidbody rb = empty.GetComponent<Rigidbody>();
            if (rb == null) rb = empty.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezeAll;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.mass = 0.12f;

            if (empty.GetComponent<NetworkObject>() == null) empty.AddComponent<NetworkObject>();
            Outbreak.Interaction.ItemPickupInteractable pickup = empty.GetComponent<Outbreak.Interaction.ItemPickupInteractable>();
            if (pickup == null) pickup = empty.AddComponent<Outbreak.Interaction.ItemPickupInteractable>();
            SerializedObject pickupSo = new SerializedObject(pickup);
            SerializedProperty itemIdProp = pickupSo.FindProperty("itemId");
            if (itemIdProp != null) itemIdProp.stringValue = ChemicalMixingStation.DefaultEmptyPhialItemId;
            SerializedProperty itemNameProp = pickupSo.FindProperty("itemName");
            if (itemNameProp != null) itemNameProp.stringValue = ChemicalMixingStation.EmptyPhialDisplayName;
            SerializedProperty amountProp = pickupSo.FindProperty("amount");
            if (amountProp != null) amountProp.intValue = 1;
            SerializedProperty promptProp = pickupSo.FindProperty("promptMessage");
            if (promptProp != null) promptProp.stringValue = $"Nhặt {ChemicalMixingStation.EmptyPhialDisplayName} [E]";
            SerializedProperty simPhysProp = pickupSo.FindProperty("simulatePhysicsOnSpawn");
            if (simPhysProp != null) simPhysProp.boolValue = false;
            pickupSo.ApplyModifiedPropertiesWithoutUndo();

            emptyTfs[i] = empty.transform;
        }

        UnityEngine.Object.DestroyImmediate(collection);

        station.SetMeasuringVialVisuals(vialTfs[0], vialTfs[1], vialTfs[2]);
        SerializedObject so = new SerializedObject(station);
        SetObjectRef(so, "measuringVialA", vialTfs[0]);
        SetObjectRef(so, "measuringVialB", vialTfs[1]);
        SetObjectRef(so, "measuringVialC", vialTfs[2]);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(station);
    }

    private static System.Collections.Generic.List<Transform> CollectPhialSources(GameObject collection, int count)
    {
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
            if (sources.Count >= count) return sources;
        }

        foreach (Transform t in collection.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.IndexOf("Rack", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            if (t.GetComponent<Renderer>() == null) continue;
            if (t.name.IndexOf("Phial", StringComparison.OrdinalIgnoreCase) < 0) continue;
            if (sources.Contains(t)) continue;
            sources.Add(t);
            if (sources.Count >= count) break;
        }

        return sources;
    }

    /// <summary>Gắn phial vào PCR plate, xoay đứng (trục dài = up), đáy ngồi trong giếng.</summary>
    private static void SeatPhialUprightInPlate(
        GameObject phial,
        Transform plate,
        Vector3 localWell,
        float targetHeight,
        Material phialMat)
    {
        foreach (Collider c in phial.GetComponentsInChildren<Collider>(true))
            UnityEngine.Object.DestroyImmediate(c);

        PhialMg4AssetsBuilder.ApplyMaterialToRenderers(phial, phialMat);
        phial.transform.SetParent(plate, false);
        phial.transform.localScale = Vector3.one;
        phial.transform.localRotation = Quaternion.identity;
        phial.transform.localPosition = localWell;

        // Mesh nằm ngang → xoay để chiều cao theo trục Y thế giới.
        Bounds vb = RendererBounds(phial);
        if (vb.size.y + 0.001f < vb.size.x || vb.size.y + 0.001f < vb.size.z)
        {
            phial.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            vb = RendererBounds(phial);
            if (vb.size.y + 0.001f < vb.size.x || vb.size.y + 0.001f < vb.size.z)
                phial.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
        }

        vb = RendererBounds(phial);
        float height = Mathf.Max(0.001f, vb.size.y);
        phial.transform.localScale *= targetHeight / height;

        Vector3 wellWorld = plate.TransformPoint(localWell);
        vb = RendererBounds(phial);
        phial.transform.position += wellWorld - new Vector3(vb.center.x, vb.min.y, vb.center.z);
    }

    private static void FitUprightPhialCollider(GameObject phial)
    {
        foreach (Collider c in phial.GetComponentsInChildren<Collider>(true))
        {
            if (c.gameObject == phial)
                UnityEngine.Object.DestroyImmediate(c);
        }

        // Đổi world-bounds → local (có scale plate cha) — tránh radius 0.001 như chia lossyScale sai.
        Bounds world = RendererBounds(phial);
        Bounds local = default;
        bool hasLocal = false;
        for (int ix = 0; ix < 2; ix++)
        for (int iy = 0; iy < 2; iy++)
        for (int iz = 0; iz < 2; iz++)
        {
            Vector3 corner = new Vector3(
                ix == 0 ? world.min.x : world.max.x,
                iy == 0 ? world.min.y : world.max.y,
                iz == 0 ? world.min.z : world.max.z);
            Vector3 lp = phial.transform.InverseTransformPoint(corner);
            if (!hasLocal) { local = new Bounds(lp, Vector3.zero); hasLocal = true; }
            else local.Encapsulate(lp);
        }

        float radius = Mathf.Max(0.02f, Mathf.Max(local.size.x, local.size.z) * 0.55f);
        float height = Mathf.Max(radius * 2.4f, local.size.y * 1.05f);

        CapsuleCollider capsule = phial.GetComponent<CapsuleCollider>();
        if (capsule == null) capsule = phial.AddComponent<CapsuleCollider>();
        capsule.isTrigger = false;
        capsule.direction = 1; // Y
        capsule.center = local.center;
        capsule.radius = radius;
        capsule.height = height;

        // Trigger rộng hơn một chút để raycast nhặt [E] dễ trúng.
        SphereCollider grab = phial.GetComponent<SphereCollider>();
        if (grab == null) grab = phial.AddComponent<SphereCollider>();
        grab.isTrigger = true;
        grab.center = local.center;
        grab.radius = Mathf.Max(radius * 1.8f, 0.06f);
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

    private static bool IsMissingPageObjectName(string name)
    {
        return name == MissingPageName || name == LegacyMissingPageName;
    }

    private static int TryGetFormulaPageFromPickup(Outbreak.Interaction.ItemPickupInteractable pickup)
    {
        if (pickup == null) return 0;
        SerializedObject so = new SerializedObject(pickup);
        string itemId = so.FindProperty("itemId")?.stringValue;
        for (int p = 1; p <= 3; p++)
        {
            if (itemId == Mg4FormulaItems.FragmentId(p))
                return p;
        }
        return 0;
    }

    private static void ConfigureFormulaPickup(GameObject go, int pageNumber)
    {
        if (go.GetComponent<NetworkObject>() == null)
            go.AddComponent<NetworkObject>();
        Outbreak.Interaction.ItemPickupInteractable pickup = go.GetComponent<Outbreak.Interaction.ItemPickupInteractable>();
        if (pickup == null)
            pickup = go.AddComponent<Outbreak.Interaction.ItemPickupInteractable>();

        string displayName = Mg4FormulaItems.FragmentDisplayName(pageNumber);
        SerializedObject pickupSo = new SerializedObject(pickup);
        SerializedProperty itemIdProp = pickupSo.FindProperty("itemId");
        if (itemIdProp != null) itemIdProp.stringValue = Mg4FormulaItems.FragmentId(pageNumber);
        SerializedProperty itemNameProp = pickupSo.FindProperty("itemName");
        if (itemNameProp != null) itemNameProp.stringValue = displayName;
        SerializedProperty amountProp = pickupSo.FindProperty("amount");
        if (amountProp != null) amountProp.intValue = 1;
        SerializedProperty promptProp = pickupSo.FindProperty("promptMessage");
        if (promptProp != null) promptProp.stringValue = $"Nhặt {displayName} [E]";
        SerializedProperty simPhysProp = pickupSo.FindProperty("simulatePhysicsOnSpawn");
        if (simPhysProp != null) simPhysProp.boolValue = false;
        pickupSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static System.Collections.Generic.List<FormulaPlacement> CaptureFormulaPlacements(Scene scene)
    {
        var list = new System.Collections.Generic.List<FormulaPlacement>();
        foreach (Outbreak.Interaction.ItemPickupInteractable pickup in UnityEngine.Object.FindObjectsByType<Outbreak.Interaction.ItemPickupInteractable>(FindObjectsSortMode.None))
        {
            if (pickup == null || pickup.gameObject.scene != scene) continue;
            int page = TryGetFormulaPageFromPickup(pickup);
            if (page < 1 || page > 3) continue;
            list.Add(new FormulaPlacement
            {
                Page = page,
                Position = pickup.transform.position,
                Rotation = pickup.transform.rotation,
                LocalScale = pickup.transform.localScale,
                Parent = pickup.transform.parent,
                Source = pickup.gameObject
            });
        }

        return list;
    }

    private static void DestroyCapturedFormulaPapers(System.Collections.Generic.List<FormulaPlacement> captured)
    {
        foreach (FormulaPlacement paper in captured)
        {
            if (paper.Source == null) continue;
            UnityEngine.Object.DestroyImmediate(paper.Source);
        }
    }

    private static void ApplyCapturedFormulaPose(
        Scene scene,
        Transform fallbackParent,
        int page,
        System.Collections.Generic.List<FormulaPlacement> captured)
    {
        FormulaPlacement pose = default;
        bool found = false;
        for (int i = captured.Count - 1; i >= 0; i--)
        {
            if (captured[i].Page != page) continue;
            pose = captured[i];
            found = true;
            break;
        }
        if (!found) return;

        Outbreak.Interaction.ItemPickupInteractable pickup = null;
        foreach (Outbreak.Interaction.ItemPickupInteractable candidate in UnityEngine.Object.FindObjectsByType<Outbreak.Interaction.ItemPickupInteractable>(FindObjectsSortMode.None))
        {
            if (candidate == null || candidate.gameObject.scene != scene || TryGetFormulaPageFromPickup(candidate) != page) continue;
            pickup = candidate;
            break;
        }
        if (pickup == null) return;

        Transform target = pickup.transform;
        Transform parent = pose.Parent != null ? pose.Parent : fallbackParent;
        if (parent != null)
            target.SetParent(parent, true);
        target.SetPositionAndRotation(pose.Position, pose.Rotation);
        target.localScale = pose.LocalScale;
    }

    private static void AddFormulaDocumentTask(GameObject paper, int page)
    {
        GameTaskObject task = paper.GetComponent<GameTaskObject>();
        if (task == null) task = paper.AddComponent<GameTaskObject>();
        task.displayName = "USB_Document " + page;
        task.isMandatory = true;
        task.category = TaskCategory.MainObjective;
        task.assignedAct = MatchAct.Act2_Labs;
        string guid = page == 1
            ? "a10f78c1c0e64256b6d983fc93a21302"
            : page == 2
                ? "a10f78c1c0e64256b6d983fc93a21303"
                : "a10f78c1c0e64256b6d983fc93a21304";
        string iconPath = AssetDatabase.GUIDToAssetPath(guid);
        if (!string.IsNullOrEmpty(iconPath))
            task.taskIcon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
    }

    private static bool IsUserPlacedDisplay(GameObject go)
    {
        if (go == null) return false;
        string n = go.name;
        return string.Equals(n, "Display Textured Blender", StringComparison.OrdinalIgnoreCase)
               || string.Equals(n, DisplayChildName, StringComparison.OrdinalIgnoreCase)
               || n.IndexOf("Display Textured", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static void RemoveExistingNv8(Scene scene)
    {
        // Collect first — DestroyImmediate while iterating root list is unsafe.
        var toDestroy = new System.Collections.Generic.List<GameObject>();
        foreach (GameObject existing in scene.GetRootGameObjects())
        {
            if (existing == null) continue;
            if (existing.name == RootName || IsMissingPageObjectName(existing.name) || IsUserPlacedDisplay(existing))
                toDestroy.Add(existing);
        }

        foreach (GameObject go in toDestroy)
        {
            Debug.Log("[NV8] Removing old setup: " + go.name);
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    /// <summary>Places a model so its bottom rests on the table top, offset in table-local space.</summary>
    private static Bounds PlaceOnTable(
        string path,
        string name,
        Transform parent,
        Bounds tableBounds,
        Vector3 localOffsetFromSurfaceCenter,
        float horizontalSize,
        Quaternion tableRotation)
    {
        Vector3 surfaceCenter = new Vector3(tableBounds.center.x, tableBounds.max.y, tableBounds.center.z);
        Vector3 worldBottomCenter = surfaceCenter + tableRotation * localOffsetFromSurfaceCenter;
        return PlaceModel(path, name, parent, worldBottomCenter, horizontalSize, tableRotation);
    }

    private static Bounds PlaceModel(
        string path,
        string name,
        Transform parent,
        Vector3 centerAtBottom,
        float horizontalSize,
        Quaternion worldRotation)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (source == null)
            throw new InvalidOperationException("NV8 model missing: " + path);

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source, parent.gameObject.scene);
        model.name = name;
        model.transform.SetParent(parent, true);
        model.transform.SetPositionAndRotation(centerAtBottom, worldRotation);

        Bounds bounds = RendererBounds(model);
        float size = Mathf.Max(bounds.size.x, bounds.size.z);
        if (size > 0.001f)
            model.transform.localScale *= horizontalSize / size;

        bounds = RendererBounds(model);
        Vector3 delta = centerAtBottom - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        model.transform.position += delta;
        return RendererBounds(model);
    }

    /// <summary>Tờ giấy công thức trên bàn — visual Formula_0x, Rigidbody rơi, collider sát giấy.</summary>
    private static void PlaceFormulaPaperOnTable(
        Transform root,
        Bounds tableBounds,
        ChemicalMixingStation station,
        int pageNumber,
        Vector3 localOffset,
        Quaternion tableRotation)
    {
        Vector3 surface = new Vector3(tableBounds.center.x, tableBounds.max.y, tableBounds.center.z);
        Vector3 spawn = surface + tableRotation * localOffset;

        GameObject paper = CreateFormulaPaperObject(
            root,
            $"Formula clipboard {pageNumber}",
            pageNumber,
            spawn,
            tableRotation);

        ConfigureFormulaPickup(paper, pageNumber);
        AddFormulaDocumentTask(paper, pageNumber);
    }

    private static GameObject PlaceSecretLabFormulaPage(Scene scene, ChemicalMixingStation station, Vector3 worldPos)
    {
        GameObject clue = new GameObject(MissingPageName);
        SceneManager.MoveGameObjectToScene(clue, scene);
        clue.transform.SetPositionAndRotation(
            worldPos + Vector3.up * 0.04f,
            Quaternion.Euler(0f, TableYawDegrees, 0f));

        GameObject paper = CreateFormulaPaperVisual(
            clue.transform,
            "Formula 3/3",
            3,
            Vector3.zero,
            Quaternion.Euler(-90f, 0f, 0f));

        BoxCollider box = clue.AddComponent<BoxCollider>();
        box.isTrigger = false;
        Bounds pb = RendererBounds(paper);
        box.center = clue.transform.InverseTransformPoint(pb.center);
        Vector3 size = clue.transform.InverseTransformVector(pb.size);
        box.size = new Vector3(
            Mathf.Clamp(Mathf.Abs(size.x) * 1.08f, 0.2f, 0.45f),
            Mathf.Clamp(Mathf.Abs(size.y) * 1.08f, 0.01f, 0.04f),
            Mathf.Clamp(Mathf.Abs(size.z) * 1.08f, 0.26f, 0.55f));

        Rigidbody rb = clue.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.mass = 0.05f;

        ConfigureFormulaPickup(clue, 3);
        AddFormulaDocumentTask(clue, 3);

        return clue;
    }

    private static GameObject CreateFormulaPaperObject(
        Transform parent,
        string name,
        int pageNumber,
        Vector3 worldSpawn,
        Quaternion tableRotation)
    {
        GameObject paper = new GameObject(name);
        paper.transform.SetParent(parent, true);
        // Chỉ yaw bàn — giấy nằm phẳng, mặt chữ hướng lên.
        float yaw = tableRotation.eulerAngles.y;
        paper.transform.SetPositionAndRotation(worldSpawn, Quaternion.Euler(0f, yaw, 0f));

        // Quad mặc định nhìn +Z; -90°X → mặt chữ hướng lên (+Y).
        CreateFormulaPaperVisual(paper.transform, "PaperVisual", pageNumber, Vector3.zero, Quaternion.Euler(-90f, 0f, 0f));

        BoxCollider box = paper.AddComponent<BoxCollider>();
        box.isTrigger = false;
        Bounds pb = RendererBounds(paper);
        box.center = paper.transform.InverseTransformPoint(pb.center);
        Vector3 size = paper.transform.InverseTransformVector(pb.size);
        box.size = new Vector3(
            Mathf.Clamp(Mathf.Abs(size.x) * 1.08f, 0.2f, 0.45f),
            Mathf.Clamp(Mathf.Abs(size.y) * 1.08f, 0.01f, 0.04f),
            Mathf.Clamp(Mathf.Abs(size.z) * 1.08f, 0.26f, 0.55f));

        // Kinematic trên bàn — tránh rơi xuyên / lật úp làm mất mặt chữ.
        Rigidbody rb = paper.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.mass = 0.05f;

        return paper;
    }

    private static GameObject CreateFormulaPaperVisual(
        Transform parent,
        string name,
        int pageNumber,
        Vector3 localPos,
        Quaternion localRot)
    {
        Material material = EnsureOpaqueFormulaMaterial(pageNumber);

        GameObject paper = new GameObject(name);
        paper.transform.SetParent(parent, false);
        paper.transform.localPosition = localPos;
        paper.transform.localRotation = localRot;
        paper.transform.localScale = new Vector3(0.30f, 0.40f, 1f);

        MeshFilter mf = paper.AddComponent<MeshFilter>();
        MeshRenderer mr = paper.AddComponent<MeshRenderer>();
        GameObject tempQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        mf.sharedMesh = tempQuad.GetComponent<MeshFilter>().sharedMesh;
        UnityEngine.Object.DestroyImmediate(tempQuad);
        mr.sharedMaterial = material;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return paper;
    }

    private static Material EnsureOpaqueFormulaMaterial(int pageNumber)
    {
        string texturePath = pageNumber >= 1 && pageNumber <= 3
            ? $"Assets/Laboratory/FormulaPages/Formula_0{pageNumber}.png"
            : "Assets/Laboratory/FormulaPages/Formula_Complete.png";
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if (texture == null)
            throw new InvalidOperationException("Missing formula texture: " + texturePath);

        string materialPath = $"Assets/Laboratory/FormulaPages/Formula_0{pageNumber}.mat";
        if (pageNumber < 1 || pageNumber > 3)
            materialPath = "Assets/Laboratory/FormulaPages/Formula_Complete.mat";

        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        Shader lit = Shader.Find("HDRP/Lit") ?? Shader.Find("HDRP/Unlit") ?? Shader.Find("Unlit/Texture");
        if (material == null)
        {
            material = new Material(lit) { name = "Formula " + pageNumber };
            AssetDatabase.CreateAsset(material, materialPath);
        }

        material.shader = lit;
        // Opaque + double-sided — trước đây Unlit/cull khiến giấy trong suốt đến khi mở UI.
        if (material.HasProperty("_SurfaceType")) material.SetFloat("_SurfaceType", 0f);
        if (material.HasProperty("_AlphaCutoffEnable")) material.SetFloat("_AlphaCutoffEnable", 0f);
        if (material.HasProperty("_TransparentZWrite")) material.SetFloat("_TransparentZWrite", 1f);
        if (material.HasProperty("_DoubleSidedEnable")) material.SetFloat("_DoubleSidedEnable", 1f);
        if (material.HasProperty("_CullMode")) material.SetFloat("_CullMode", 0f);
        if (material.HasProperty("_CullModeForward")) material.SetFloat("_CullModeForward", 0f);
        if (material.HasProperty("_BaseColorMap")) material.SetTexture("_BaseColorMap", texture);
        if (material.HasProperty("_UnlitColorMap")) material.SetTexture("_UnlitColorMap", texture);
        material.mainTexture = texture;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_UnlitColor")) material.SetColor("_UnlitColor", Color.white);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.12f);
        material.renderQueue = 2000;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void RefreshAllFormulaPaperMaterials(GameObject root)
    {
        if (root == null) return;
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == null) continue;
            string n = renderer.gameObject.name;
            int page = 0;
            if (n.IndexOf("PaperVisual", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Formula", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Transform p = renderer.transform;
                while (p != null)
                {
                    int pickupPage = TryGetFormulaPageFromPickup(p.GetComponent<Outbreak.Interaction.ItemPickupInteractable>());
                    if (pickupPage >= 1 && pickupPage <= 3) { page = pickupPage; break; }
                    if (p.name.IndexOf("clipboard 1", StringComparison.OrdinalIgnoreCase) >= 0) { page = 1; break; }
                    if (p.name.IndexOf("clipboard 2", StringComparison.OrdinalIgnoreCase) >= 0) { page = 2; break; }
                    if (p.name.IndexOf("3/3", StringComparison.OrdinalIgnoreCase) >= 0) { page = 3; break; }
                    p = p.parent;
                }
            }

            if (page < 1 || page > 3) continue;
            Material mat = EnsureOpaqueFormulaMaterial(page);
            renderer.sharedMaterial = mat;
        }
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
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PhialMg4AssetsBuilder.FinalPrefabPath);
        if (prefab == null)
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Invertory/Vaccine.prefab");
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
