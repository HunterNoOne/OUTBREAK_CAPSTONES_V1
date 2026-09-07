using OUTBREAK.Core;
using OUTBREAK.Game;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OUTBREAK.Editor
{
    public enum DoorwaySide { None, North, South, East, West }

    /// <summary>
    /// Professional Realistic Level Design Generator for OUTBREAK:
    /// • Tuân thủ triệt để "BỘ QUY TẮC BẤT BIẾN CHO LEVEL DESIGN" (Docs/QUY_TAC_THIET_KE_BAN_DO.md).
    /// • Tính chân thực công năng đời thực:
    ///   - Map 1 (Medical Facility): Khối bệnh viện liên hoàn khép kín + sân ngoài bãi xe cứu thương & shack.
    ///   - Map 2 (Bio-Research): Chuẩn an toàn sinh học BSL-4 (Sảnh An Ninh -> Airlock Khử Trùng -> Lõi Virus -> Điều Hành Năng Lượng).
    /// • Khớp nối tọa độ chuẩn xác 100% (Zero-Gap Math Grid Snapping): Mọi ngưỡng cửa tiếp giáp hoàn hảo với mép sàn hành lang.
    /// • Giữ nguyên quy mô thi đấu 200m x 200m (Native Scale 2x) và tự động Bake NavMesh.
    /// </summary>
    public static class ProceduralMapGenerator
    {
        [MenuItem("OUTBREAK/1. Create Dedicated Scene for Map 1 (Map1_MedicalFacility.unity)", false, 1)]
        public static void CreateAndBuildSceneMap1()
        {
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildRealisticHospitalMap1();
            
            string sceneDir = "Assets/Scenes";
            if (!AssetDatabase.IsValidFolder(sceneDir))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }
            
            string scenePath = "Assets/Scenes/Map1_MedicalFacility.unity";
            EditorSceneManager.SaveScene(newScene, scenePath);
            AddSceneToBuildSettings(scenePath);
            Debug.Log($"<color=#50E3C2>[OUTBREAK] Đã tạo Scene Map 1 (Bệnh Viện Cách Ly Chuẩn Thực Tế - Scale 2x 200m x 200m) tại '{scenePath}'!</color>");
        }

        [MenuItem("OUTBREAK/2. Create Dedicated Scene for Map 2 (Map2_BioResearch.unity)", false, 2)]
        public static void CreateAndBuildSceneMap2()
        {
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildRealisticBioResearchMap2();

            string scenePath = "Assets/Scenes/Map2_BioResearch.unity";
            EditorSceneManager.SaveScene(newScene, scenePath);
            AddSceneToBuildSettings(scenePath);
            Debug.Log($"<color=#50E3C2>[OUTBREAK] Đã tạo Scene Map 2 (Viện Nghiên Cứu Lõi Sinh Học BSL-4 Chuẩn Thực Tế - Scale 2x 200m x 200m) tại '{scenePath}'!</color>");
        }

        [MenuItem("OUTBREAK/3. Auto-Bake NavMesh cho Scene Hiện Tại", false, 3)]
        public static void BakeCurrentSceneNavMesh()
        {
            GameObject root = GameObject.FindWithTag("Respawn");
            if (root == null)
            {
                var objs = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
                foreach (var t in objs)
                {
                    if (t.name.StartsWith("[MAP_"))
                    {
                        root = t.gameObject;
                        break;
                    }
                }
            }

            if (root != null)
            {
                NavMeshSurface surface = root.GetComponent<NavMeshSurface>();
                if (surface == null) surface = root.AddComponent<NavMeshSurface>();
                surface.BuildNavMesh();
                Debug.Log($"<color=#50E3C2>[OUTBREAK] Đã tự động Bake NavMesh thành công cho '{root.name}'!</color>");
            }
            else
            {
                GameObject navManager = new GameObject("[NavMeshSurface_Manager]");
                NavMeshSurface surface = navManager.AddComponent<NavMeshSurface>();
                surface.BuildNavMesh();
                Debug.Log("<color=#50E3C2>[OUTBREAK] Đã tạo NavMeshSurface và Bake thành công cho toàn bộ Scene!</color>");
            }
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes)
            {
                if (s.path == scenePath) return;
            }
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ══════════════════════════════════════════════════════════════════════════
        // ── MAP 1: BỆNH VIỆN CÁCH LY THỰC TẾ (SACRED QUARANTINE HOSPITAL) ──
        // ══════════════════════════════════════════════════════════════════════════
        public static void BuildRealisticHospitalMap1()
        {
            GameObject root = new GameObject("[MAP_1] Sacred_Quarantine_Hospital");
            Undo.RegisterCreatedObjectUndo(root, "Build Realistic Hospital Map 1");

            // 1. Sàn bản đồ tổng khuôn viên viện
            CreatePlane("Ground_Hospital", new Vector3(50f, 0f, 50f), new Vector3(10f, 1f, 10f), ColorHex("#181E29"), root.transform);

            // 2. TƯỜNG BIÊN BAO QUANH KHUÔN VIÊN VIỆN
            GameObject boundaryRoot = new GameObject("Boundary_Perimeter_Walls");
            boundaryRoot.transform.SetParent(root.transform);
            CreateWallSegment("Bound_West", new Vector3(0f, 2.5f, 50f), new Vector3(0.8f, 5f, 100f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_East", new Vector3(100f, 2.5f, 50f), new Vector3(0.8f, 5f, 100f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Cổng Bắc tại X = 75m (nối thẳng đại lộ sân Đông)
            CreateWallSegment("Bound_North_L", new Vector3(36f, 2.5f, 100f), new Vector3(72f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_North_R", new Vector3(89f, 2.5f, 100f), new Vector3(22f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Cổng Nam tại X = 36m (nối thẳng đường dẫn vào Sảnh Khám Bệnh)
            CreateWallSegment("Bound_South_L", new Vector3(16.5f, 2.5f, 0f), new Vector3(33f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_South_R", new Vector3(69.5f, 2.5f, 0f), new Vector3(61f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);

            // 3. KHỐI TÒA NHÀ BỆNH VIỆN LIÊN HOÀN KHÉP KÍN (UNIFIED HOSPITAL COMPLEX)
            GameObject hospitalComplex = new GameObject("Unified_Hospital_Building");
            hospitalComplex.transform.SetParent(root.transform);

            // A. Sảnh Tiếp Đón & Phân Loại Bệnh Nhân (Reception & Triage Hall): X[24..48], Z[20..40]
            CreateHollowRoom(hospitalComplex.transform, "Room_MainReception_Lobby", new Vector3(36f, 0f, 30f), 24f, 20f, 4.2f, DoorwaySide.North, DoorwaySide.South, ColorHex("#DD6B20"));

            // B. Khu Hồi Sức Tích Cực ICU (ICU Intensive Care Ward): X[10..34], Z[46..70]
            CreateHollowRoom(hospitalComplex.transform, "Room_ICU_Ward", new Vector3(22f, 0f, 58f), 24f, 24f, 3.8f, DoorwaySide.South, DoorwaySide.North, ColorHex("#DD6B20"));

            // C. Phòng Đại Phẫu Thuật (Surgery Operating Theater): X[36..60], Z[46..70]
            CreateHollowRoom(hospitalComplex.transform, "Room_Surgery_Operation", new Vector3(48f, 0f, 58f), 24f, 24f, 4.0f, DoorwaySide.South, DoorwaySide.East, ColorHex("#ED8936"));

            // D. Buồng Cách Ly Áp Lực Âm (Negative Pressure Ward): X[10..24], Z[20..40]
            CreateHollowRoom(hospitalComplex.transform, "Room_NegativePressure_Iso", new Vector3(17f, 0f, 30f), 14f, 20f, 3.8f, DoorwaySide.North, DoorwaySide.East, ColorHex("#ED8936"));

            // E. TRỤC HÀNH LANG NỘI BỘ Y TẾ (Nối liền toàn bộ 4 gian phòng trên với sai số 0.0m!): X[10..60], Z[40..46]
            GameObject interiorHallways = new GameObject("Hospital_Interior_Hallways");
            interiorHallways.transform.SetParent(hospitalComplex.transform);
            CreateCorridor(interiorHallways.transform, "Hallway_CentralSpine", new Vector3(35f, 0.02f, 43f), new Vector3(50f, 0.04f, 6f));

            // 4. KHUÔN VIÊN NGOÀI TRỜI & CÔNG TRÌNH VỆ TINH
            GameObject outbuildings = new GameObject("Hospital_Grounds_And_Outbuildings");
            outbuildings.transform.SetParent(root.transform);

            // Căn Nhà Nhỏ Kiting Shack (Góc Tây Bắc - Có 1 cửa chính và 1 cửa sổ trèo bệ thấp): X[6..20], Z[80..94]
            CreateHollowRoom(outbuildings.transform, "Room_KitingShack_West", new Vector3(13f, 0f, 87f), 14f, 14f, 3.5f, DoorwaySide.East, DoorwaySide.South, ColorHex("#D69E2E"));

            // Viện Di Truyền & Kho Mẫu Bệnh (Góc Đông Bắc): X[76..96], Z[70..92]
            CreateHollowRoom(outbuildings.transform, "Room_Lab_Genetics", new Vector3(86f, 0f, 81f), 20f, 22f, 3.8f, DoorwaySide.West, DoorwaySide.South, ColorHex("#ED8936"));

            // Trạm Biến Áp Dự Phòng (Góc Đông Nam): X[76..96], Z[12..28]
            CreateHollowRoom(outbuildings.transform, "Room_Power_Substation", new Vector3(86f, 0f, 20f), 20f, 16f, 3.5f, DoorwaySide.West, DoorwaySide.North, ColorHex("#A0AEC0"));

            // Bãi Xe Cấp Cứu & Trạm Khử Trùng (Tiếp giáp trực tiếp vách ngoài Phòng Phẫu Thuật)
            CreateAmbulanceWreckage(outbuildings.transform, "Ambulance_Bay_East", new Vector3(75f, 0f, 46f));

            // Cụm Phế Tích Chữ L (Sân Tây Bắc giữa ICU và Shack)
            CreateLShapedRuin(outbuildings.transform, "Ruin_L_NorthWestYard", new Vector3(22f, 0f, 78f), 12f, 10f);

            // 5. HỆ THỐNG ĐƯỜNG DẠO TIẾP GIÁP KHÔNG KHE HỞ (ZERO-GAP OUTDOOR ROADS)
            GameObject roadsRoot = new GameObject("Paved_Roadways_ZeroGap");
            roadsRoot.transform.SetParent(root.transform);

            // Đường Cổng Nam: Nối từ Cổng Nam (Z=0) tiếp giáp thẳng Cửa Nam Sảnh Bệnh Viện (Z=20)
            CreateCorridor(roadsRoot.transform, "Road_SouthEntry_Driveway", new Vector3(36f, 0.02f, 10f), new Vector3(6f, 0.04f, 20f));

            // Đường nối từ Hành Lang Viện sang Đại Lộ Sân Đông: X[60..72], Z[40..46]
            CreateCorridor(roadsRoot.transform, "Road_HospitalToEastCourtyard", new Vector3(66f, 0.02f, 43f), new Vector3(12f, 0.04f, 6f));

            // Đại Lộ Sân Đông: Chạy từ Bãi Cấp Cứu lên thẳng Cổng Bắc: X[72..78], Z[20..100]
            CreateCorridor(roadsRoot.transform, "Avenue_EastCourtyard_NorthSpine", new Vector3(75f, 0.02f, 60f), new Vector3(6f, 0.04f, 80f));

            // Lối đi tắt từ Cửa Sổ ICU nối lên Cửa Shack Tây Bắc: X[18..22], Z[70..87]
            CreateCorridor(roadsRoot.transform, "Walkway_ICU_To_Shack", new Vector3(20f, 0.02f, 78.5f), new Vector3(4f, 0.04f, 17f));

            // 6. 6 MÁY PHÁT ĐIỆN THEO CÔNG NĂNG THỰC TẾ
            GameObject genRoot = new GameObject("Generators");
            genRoot.transform.SetParent(root.transform);
            CreateGeneratorNode(genRoot.transform, "GEN_1_ReceptionLobby", new Vector3(36f, 0.8f, 30f), 1);   // Sảnh tiếp đón
            CreateGeneratorNode(genRoot.transform, "GEN_2_ICU_Ward", new Vector3(22f, 0.8f, 58f), 2);         // Khu ICU
            CreateGeneratorNode(genRoot.transform, "GEN_3_KitingShack", new Vector3(13f, 0.8f, 87f), 3);       // Shack Tây Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_4_GeneticsLab", new Vector3(86f, 0.8f, 81f), 4);       // Viện Di Truyền Đông Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_5_NegativePressure", new Vector3(17f, 0.8f, 30f), 5);  // Buồng Áp Lực Âm
            CreateGeneratorNode(genRoot.transform, "GEN_6_AmbulanceYard", new Vector3(75f, 0.8f, 46f), 6);     // Bãi Xe Cấp Cứu

            // 7. 2 CỔNG THOÁT HIỂM
            GameObject gatesRoot = new GameObject("Exit_Gates");
            gatesRoot.transform.SetParent(root.transform);
            CreateGateNode(gatesRoot.transform, "Gate_NorthGate", new Vector3(75f, 2.5f, 100f), "NORTH EXIT GATE");
            CreateGateNode(gatesRoot.transform, "Gate_SouthGate", new Vector3(36f, 2.5f, 0f), "SOUTH EXIT GATE");

            // 8. ÁP DỤNG TỶ LỆ PHÓNG TO 2X (Native 2x Scale: 200m x 200m)
            root.transform.localScale = new Vector3(2f, 2f, 2f);

            // 9. SPAWN POINTS BẤT ĐỐI XỨNG
            SetupOrganicHospitalSpawns();

            // 10. Auto-Bake NavMesh
            NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
            surface.BuildNavMesh();

            Debug.Log("<color=#50E3C2>[OUTBREAK] Đã sinh xong Map 1 Bệnh Viện Cách Ly chuẩn công năng thực tế, tiếp giáp 0.0m khe hở và Bake NavMesh thành công!</color>");
            Selection.activeGameObject = root;
        }

        // ══════════════════════════════════════════════════════════════════════════
        // ── MAP 2: VIỆN NGHIÊN CỨU LÕI SINH HỌC THỰC TẾ (BIO-RESEARCH BSL-4) ──
        // ══════════════════════════════════════════════════════════════════════════
        public static void BuildRealisticBioResearchMap2()
        {
            GameObject root = new GameObject("[MAP_2] Bio_Research_Containment_Complex");
            Undo.RegisterCreatedObjectUndo(root, "Build Realistic Bio-Research Map 2");

            // 1. Sàn bản đồ tổng cơ sở nghiên cứu
            CreatePlane("Ground_Complex", new Vector3(50f, 0f, 50f), new Vector3(10f, 1f, 10f), ColorHex("#141A22"), root.transform);

            // 2. TƯỜNG BIÊN AN NINH CẤP CAO
            GameObject boundaryRoot = new GameObject("Boundary_Perimeter_Walls");
            boundaryRoot.transform.SetParent(root.transform);
            CreateWallSegment("Bound_North", new Vector3(50f, 2.5f, 100f), new Vector3(100f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_South", new Vector3(50f, 2.5f, 0f), new Vector3(100f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Cổng Tây tại Z = 50m
            CreateWallSegment("Bound_West_Bot", new Vector3(0f, 2.5f, 23.5f), new Vector3(0.8f, 5f, 47f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_West_Top", new Vector3(0f, 2.5f, 76.5f), new Vector3(0.8f, 5f, 47f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Cổng Đông tại Z = 50m
            CreateWallSegment("Bound_East_Bot", new Vector3(100f, 2.5f, 23.5f), new Vector3(0.8f, 5f, 47f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_East_Top", new Vector3(100f, 2.5f, 76.5f), new Vector3(0.8f, 5f, 47f), ColorHex("#2D3748"), boundaryRoot.transform);

            // 3. KHU VỰC SẠCH & TIẾP NHẬN TÂY (CLEAN ZONE & SECURITY CHECKPOINT)
            GameObject westCleanZone = new GameObject("West_Clean_Zone");
            westCleanZone.transform.SetParent(root.transform);

            // Sảnh An Ninh & Thủ Tục: X[6..26], Z[38..62]
            CreateHollowRoom(westCleanZone.transform, "Room_Security_Reception", new Vector3(16f, 0f, 50f), 20f, 24f, 4.0f, DoorwaySide.West, DoorwaySide.East, ColorHex("#DD6B20"));
            
            // Lối đi đón từ Cổng Tây (X=0) vào Sảnh An Ninh (X=6)
            CreateCorridor(westCleanZone.transform, "Walkway_WestGateEntry", new Vector3(3f, 0.02f, 50f), new Vector3(6f, 0.04f, 8f));

            // 4. VÙNG ĐỆM KHỬ TRÙNG ÁP SUẤT KÉP (AIRLOCK TRANSIT - Tiếp giáp trực tiếp Sảnh và Lõi)
            GameObject airlockZone = new GameObject("Decon_Airlock_Zone");
            airlockZone.transform.SetParent(root.transform);
            // Buồng Airlock Khử Trùng Cấp Cao: X[26..38], Z[42..58]
            CreateHollowRoom(airlockZone.transform, "Room_Decon_Airlock", new Vector3(32f, 0f, 50f), 12f, 16f, 3.8f, DoorwaySide.West, DoorwaySide.East, ColorHex("#D69E2E"));

            // 5. VÙNG LÕI NGUY HIỂM CHỨA MẪU VIRUS BSL-4 (HOT CONTAINMENT CORE SECTOR)
            GameObject coreSector = new GameObject("Hot_Containment_Core_Sector");
            coreSector.transform.SetParent(root.transform);

            // Buồng Mẫu Lõi Sinh Học: X[40..60], Z[40..60] (Có bồn nuôi cấy tròn lớn ở giữa)
            CreateHollowRoom(coreSector.transform, "Room_BioCore_Vault", new Vector3(50f, 0f, 50f), 20f, 20f, 4.5f, DoorwaySide.West, DoorwaySide.East, ColorHex("#D69E2E"));
            CreateCircularObstacle(coreSector.transform, "Central_Specimen_Cylinder", new Vector3(50f, 2.0f, 50f), 6f, 4f);

            // Lab Đột Biến Gen Bắc: X[38..62], Z[66..88]
            CreateHollowRoom(coreSector.transform, "Room_Mutation_Lab", new Vector3(50f, 0f, 77f), 24f, 22f, 4.0f, DoorwaySide.South, DoorwaySide.West, ColorHex("#ED8936"));

            // Kho Tổng Hợp Hóa Chất Nam: X[38..62], Z[12..34]
            CreateHollowRoom(coreSector.transform, "Room_Chemical_Depot", new Vector3(50f, 0f, 23f), 24f, 22f, 3.8f, DoorwaySide.North, DoorwaySide.West, ColorHex("#ED8936"));

            // Hành lang nối tiếp giáp 0.0m trong vùng Lõi:
            CreateCorridor(coreSector.transform, "Corridor_AirlockToCore", new Vector3(39f, 0.02f, 50f), new Vector3(2f, 0.04f, 8f));
            CreateCorridor(coreSector.transform, "Corridor_CoreToMutationLab", new Vector3(50f, 0.02f, 63f), new Vector3(6f, 0.04f, 6f));
            CreateCorridor(coreSector.transform, "Corridor_CoreToChemDepot", new Vector3(50f, 0.02f, 37f), new Vector3(6f, 0.04f, 6f));

            // 6. PHÂN KHU KỸ THUẬT & ĐIỀU HÀNH NĂNG LƯỢNG ĐÔNG (EAST POWER & COMMAND SECTOR)
            GameObject eastSector = new GameObject("East_Power_And_Command_Sector");
            eastSector.transform.SetParent(root.transform);

            // Hành lang nối từ Lõi (X=60) sang Điều Hành (X=74): X[60..74], Z[46..54]
            CreateCorridor(eastSector.transform, "Corridor_CoreToCommand", new Vector3(67f, 0.02f, 50f), new Vector3(14f, 0.04f, 8f));

            // Trung Tâm Điều Hành Năng Lượng & Quiz: X[74..94], Z[38..62]
            CreateHollowRoom(eastSector.transform, "Room_Reactor_Command", new Vector3(84f, 0f, 50f), 20f, 24f, 4.2f, DoorwaySide.West, DoorwaySide.East, ColorHex("#D69E2E"));

            // Lối đi từ Điều Hành (X=94) đâm thẳng Cổng Đông (X=100)
            CreateCorridor(eastSector.transform, "Corridor_CommandToEastGate", new Vector3(97f, 0.02f, 50f), new Vector3(6f, 0.04f, 8f));

            // Tháp Làm Mát Lò Phản Ứng (Đông Bắc): X[73..95], Z[68..90]
            CreateHollowRoom(eastSector.transform, "Room_Cooling_Tower", new Vector3(84f, 0f, 79f), 22f, 22f, 4.2f, DoorwaySide.South, DoorwaySide.West, ColorHex("#A0AEC0"));
            CreateCorridor(eastSector.transform, "Corridor_CommandToCooling", new Vector3(84f, 0.02f, 65f), new Vector3(6f, 0.04f, 6f));

            // Trạm Biến Áp Cao Thế (Đông Nam): X[73..95], Z[10..32]
            CreateHollowRoom(eastSector.transform, "Room_Heavy_Transformers", new Vector3(84f, 0f, 21f), 22f, 22f, 3.8f, DoorwaySide.North, DoorwaySide.West, ColorHex("#A0AEC0"));
            CreateCorridor(eastSector.transform, "Corridor_CommandToTransformer", new Vector3(84f, 0.02f, 35f), new Vector3(6f, 0.04f, 6f));

            // Mê cung ống dẫn công nghiệp ngoài trời (Tây Bắc)
            CreateLShapedRuin(eastSector.transform, "Outdoor_Pipe_Scaffolding", new Vector3(20f, 0f, 78f), 16f, 12f);

            // 7. 6 MÁY PHÁT ĐIỆN BỐ TRÍ CHUẨN AN TOÀN SINH HỌC
            GameObject genRoot = new GameObject("Generators");
            genRoot.transform.SetParent(root.transform);
            CreateGeneratorNode(genRoot.transform, "GEN_1_BioCore", new Vector3(50f, 0.8f, 50f), 1);         // Trong lồng mẫu vật lõi
            CreateGeneratorNode(genRoot.transform, "GEN_2_MutationLab", new Vector3(50f, 0.8f, 77f), 2);       // Trong Lab Đột Biến Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_3_CoolingTower", new Vector3(84f, 0.8f, 79f), 3);      // Trong Tháp Làm Mát Đông Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_4_PipeMazeYard", new Vector3(20f, 0.8f, 78f), 4);      // Ngoài giàn ống dẫn Tây Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_5_ChemicalDepot", new Vector3(50f, 0.8f, 23f), 5);     // Trong Kho Hóa Chất Nam
            CreateGeneratorNode(genRoot.transform, "GEN_6_HeavyTransformer", new Vector3(84f, 0.8f, 21f), 6);  // Trong Trạm Biến Áp Đông Nam

            // 8. 2 CỔNG THOÁT HIỂM TÂY & ĐÔNG
            GameObject gatesRoot = new GameObject("Exit_Gates");
            gatesRoot.transform.SetParent(root.transform);
            CreateGateNode(gatesRoot.transform, "Gate_WestGate", new Vector3(0f, 2.5f, 50f), "WEST EXIT GATE");
            CreateGateNode(gatesRoot.transform, "Gate_EastGate", new Vector3(100f, 2.5f, 50f), "EAST EXIT GATE");

            // 9. ÁP DỤNG TỶ LỆ PHÓNG TO 2X (Native 2x Scale: 200m x 200m)
            root.transform.localScale = new Vector3(2f, 2f, 2f);

            // 10. SPAWN POINTS BẤT ĐỐI XỨNG
            SetupOrganicBioSpawns();

            // 11. Auto-Bake NavMesh
            NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
            surface.BuildNavMesh();

            Debug.Log("<color=#50E3C2>[OUTBREAK] Đã sinh xong Map 2 Viện Nghiên Cứu Lõi Sinh Học BSL-4 chuẩn thực tế, tiếp giáp 0.0m khe hở và Bake NavMesh thành công!</color>");
            Selection.activeGameObject = root;
        }

        // ══════════════════════════════════════════════════════════════════════════
        // ── HELPER BUILDERS (ZERO-GAP GEOMETRY) ──
        // ══════════════════════════════════════════════════════════════════════════

        private static void CreateLShapedRuin(Transform parent, string name, Vector3 pos, float lengthA, float lengthB)
        {
            GameObject ruin = new GameObject(name);
            ruin.transform.SetParent(parent);
            ruin.transform.position = pos;

            // Bức tường nhánh 1
            CreateWallSegment("Wall_Branch_A", pos + new Vector3(0, 1.75f, lengthA / 4f), new Vector3(0.6f, 3.5f, lengthA / 2f), ColorHex("#4A5568"), ruin.transform);
            // Bức tường nhánh 2 vuông góc
            CreateWallSegment("Wall_Branch_B", pos + new Vector3(lengthB / 4f, 1.75f, 0), new Vector3(lengthB / 2f, 3.5f, 0.6f), ColorHex("#4A5568"), ruin.transform);
            
            // Bệ cửa sổ nhảy kiting (Window Vault) gắn trên bức tường
            GameObject vault = CreateWallSegment("Ruin_VaultSill", pos + new Vector3(0, 0.4f, lengthA / 2f + 1f), new Vector3(0.6f, 0.8f, 2.5f), ColorHex("#ECC94B"), ruin.transform);
            vault.tag = "Interactable";
        }

        private static void CreateAmbulanceWreckage(Transform parent, string name, Vector3 pos)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(parent);
            group.transform.position = pos;

            // Thân xe cấp cứu / container chắn tầm nhìn
            GameObject vehicle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            vehicle.name = "Vehicle_Body";
            vehicle.transform.SetParent(group.transform);
            vehicle.transform.position = pos + new Vector3(0, 1.5f, 0);
            vehicle.transform.localScale = new Vector3(3.5f, 2.8f, 6.5f);
            SetColor(vehicle, ColorHex("#CBD5E0"), "Mat_Ambulance_White");

            // Pallet gỗ cạnh xe để kiting loop
            GameObject pallet = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pallet.name = "Pallet_Loop";
            pallet.transform.SetParent(group.transform);
            pallet.transform.position = pos + new Vector3(3f, 0.5f, 0);
            pallet.transform.localScale = new Vector3(2.5f, 1.0f, 0.6f);
            SetColor(pallet, ColorHex("#ECC94B"), "Mat_Pallet_Wood");
            pallet.tag = "Interactable";
        }

        private static void CreateCircularObstacle(Transform parent, string name, Vector3 pos, float diameter, float height)
        {
            GameObject cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = name;
            cyl.transform.SetParent(parent);
            cyl.transform.position = pos;
            cyl.transform.localScale = new Vector3(diameter, height / 2f, diameter);
            SetColor(cyl, ColorHex("#319795"), "Mat_Glass_Core_Teal");
        }

        private static void CreateHollowRoom(Transform parent, string name, Vector3 center, float widthX, float lengthZ, float heightY, DoorwaySide doorSide, DoorwaySide windowSide, Color roomColor)
        {
            GameObject room = new GameObject(name);
            room.transform.SetParent(parent);

            float halfX = widthX / 2f;
            float halfZ = lengthZ / 2f;
            float wallThickness = 0.6f;

            // Sàn phòng riêng biệt
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.SetParent(room.transform);
            floor.transform.position = new Vector3(center.x, 0.01f, center.z);
            floor.transform.localScale = new Vector3(widthX / 10f, 1f, lengthZ / 10f);
            SetColor(floor, roomColor, "RoomFloor_" + name);

            // 4 Tường phòng
            BuildRoomWallSide(room.transform, "Wall_North", new Vector3(center.x, 0f, center.z + halfZ), widthX, heightY, wallThickness, true, doorSide == DoorwaySide.North, windowSide == DoorwaySide.North, roomColor);
            BuildRoomWallSide(room.transform, "Wall_South", new Vector3(center.x, 0f, center.z - halfZ), widthX, heightY, wallThickness, true, doorSide == DoorwaySide.South, windowSide == DoorwaySide.South, roomColor);
            BuildRoomWallSide(room.transform, "Wall_West", new Vector3(center.x - halfX, 0f, center.z), lengthZ, heightY, wallThickness, false, doorSide == DoorwaySide.West, windowSide == DoorwaySide.West, roomColor);
            BuildRoomWallSide(room.transform, "Wall_East", new Vector3(center.x + halfX, 0f, center.z), lengthZ, heightY, wallThickness, false, doorSide == DoorwaySide.East, windowSide == DoorwaySide.East, roomColor);
        }

        private static void BuildRoomWallSide(Transform parent, string wallName, Vector3 midPos, float length, float height, float thickness, bool isHorizontalX, bool hasDoor, bool hasWindow, Color color)
        {
            if (hasDoor)
            {
                float doorWidth = 3.6f;
                float segLen = Mathf.Max(0.5f, (length - doorWidth) / 2f);
                float offset = (doorWidth + segLen) / 2f;

                Vector3 pos1 = isHorizontalX ? new Vector3(midPos.x - offset, height / 2f, midPos.z) : new Vector3(midPos.x, height / 2f, midPos.z - offset);
                Vector3 pos2 = isHorizontalX ? new Vector3(midPos.x + offset, height / 2f, midPos.z) : new Vector3(midPos.x, height / 2f, midPos.z + offset);
                Vector3 scale = isHorizontalX ? new Vector3(segLen, height, thickness) : new Vector3(thickness, height, segLen);

                CreateWallSegment(wallName + "_Left", pos1, scale, color, parent);
                CreateWallSegment(wallName + "_Right", pos2, scale, color, parent);

                Vector3 lintelPos = new Vector3(midPos.x, height - 0.4f, midPos.z);
                Vector3 lintelScale = isHorizontalX ? new Vector3(doorWidth, 0.8f, thickness) : new Vector3(thickness, 0.8f, doorWidth);
                CreateWallSegment(wallName + "_Lintel", lintelPos, lintelScale, color, parent);
            }
            else if (hasWindow)
            {
                float winWidth = 3.0f;
                float segLen = Mathf.Max(0.5f, (length - winWidth) / 2f);
                float offset = (winWidth + segLen) / 2f;

                Vector3 pos1 = isHorizontalX ? new Vector3(midPos.x - offset, height / 2f, midPos.z) : new Vector3(midPos.x, height / 2f, midPos.z - offset);
                Vector3 pos2 = isHorizontalX ? new Vector3(midPos.x + offset, height / 2f, midPos.z) : new Vector3(midPos.x, height / 2f, midPos.z + offset);
                Vector3 scale = isHorizontalX ? new Vector3(segLen, height, thickness) : new Vector3(thickness, height, segLen);

                CreateWallSegment(wallName + "_Left", pos1, scale, color, parent);
                CreateWallSegment(wallName + "_Right", pos2, scale, color, parent);

                Vector3 sillPos = new Vector3(midPos.x, 0.45f, midPos.z);
                Vector3 sillScale = isHorizontalX ? new Vector3(winWidth, 0.9f, thickness) : new Vector3(thickness, 0.9f, winWidth);
                GameObject sill = CreateWallSegment(wallName + "_VaultSill", sillPos, sillScale, ColorHex("#ECC94B"), parent);
                sill.tag = "Interactable";
            }
            else
            {
                Vector3 pos = new Vector3(midPos.x, height / 2f, midPos.z);
                Vector3 scale = isHorizontalX ? new Vector3(length, height, thickness) : new Vector3(thickness, height, length);
                CreateWallSegment(wallName, pos, scale, color, parent);
            }
        }

        private static GameObject CreateWallSegment(string name, Vector3 pos, Vector3 scale, Color color, Transform parent)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent);
            wall.transform.position = pos;
            wall.transform.localScale = scale;
            SetColor(wall, color, "Wall_" + color.GetHashCode());
            return wall;
        }

        private static void CreateCorridor(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            GameObject corridor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            corridor.name = name;
            corridor.transform.SetParent(parent);
            corridor.transform.position = pos;
            corridor.transform.localScale = size;
            SetColor(corridor, ColorHex("#2B6CB0"), "Corridor_Paving");
        }

        private static void CreateGeneratorNode(Transform parent, string name, Vector3 pos, int number)
        {
            GameObject genRoot = new GameObject(name);
            genRoot.transform.SetParent(parent);
            genRoot.transform.position = pos;

            GameObject genBody = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            genBody.name = "Body";
            genBody.transform.SetParent(genRoot.transform);
            genBody.transform.localPosition = Vector3.zero;
            genBody.transform.localScale = new Vector3(2.5f, 1.2f, 2.5f);
            SetColor(genBody, ColorHex("#ECC94B"), "Generator_Yellow");

            GameObject lightTop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lightTop.name = "WarningLight_Red";
            lightTop.transform.SetParent(genRoot.transform);
            lightTop.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            lightTop.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            SetColor(lightTop, ColorHex("#E53E3E"), "Light_Red");
        }

        private static void CreateGateNode(Transform parent, string name, Vector3 pos, string label)
        {
            GameObject gateRoot = new GameObject(name);
            gateRoot.transform.SetParent(parent);
            gateRoot.transform.position = pos;

            GameObject gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gate.name = "GatePillar";
            gate.transform.SetParent(gateRoot.transform);
            gate.transform.localPosition = Vector3.zero;
            gate.transform.localScale = new Vector3(6f, 5f, 6f);
            SetColor(gate, ColorHex("#38A169"), "ExitGate_Green");
        }

        private static GameObject CreatePlane(string name, Vector3 pos, Vector3 scale, Color color, Transform parent)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Plane);
            p.name = name;
            p.transform.SetParent(parent);
            p.transform.position = pos;
            p.transform.localScale = scale;
            SetColor(p, color, "Ground_Dark");
            return p;
        }

        private static void SetupOrganicHospitalSpawns()
        {
            MapSpawnManager spawnManager = Object.FindAnyObjectByType<MapSpawnManager>();
            if (spawnManager == null)
            {
                GameObject managerObj = new GameObject("[MapSpawnManager]");
                spawnManager = managerObj.AddComponent<MapSpawnManager>();
            }

            GameObject spawnContainer = GameObject.Find("RoleSpawnPoints");
            if (spawnContainer == null)
            {
                spawnContainer = new GameObject("RoleSpawnPoints");
            }

            for (int i = spawnContainer.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(spawnContainer.transform.GetChild(i).gameObject);
            }

            // Tọa độ spawn tương ứng khi map scale 2x
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_1", PlayerRole.Survivor, new Vector3(26f, 0.5f, 174f)); // Gần Shack Tây Bắc
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_2", PlayerRole.Survivor, new Vector3(172f, 0.5f, 162f)); // Gần Viện Di Truyền Đông Bắc
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_3", PlayerRole.Survivor, new Vector3(34f, 0.5f, 60f));   // Gần Buồng Áp Lực Âm Tây Nam
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_4", PlayerRole.Survivor, new Vector3(172f, 0.5f, 40f));  // Gần Trạm Biến Áp Đông Nam
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Infected_Main", PlayerRole.Infected, new Vector3(72f, 0.5f, 60f)); // Sảnh Tiếp Đón Trung Tâm
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_DCA_Command", PlayerRole.DCA, new Vector3(150f, 0.5f, 92f));     // Trạm Quan Sát Bãi Xe

            spawnManager.CollectSpawnPoints();
        }

        private static void SetupOrganicBioSpawns()
        {
            MapSpawnManager spawnManager = Object.FindAnyObjectByType<MapSpawnManager>();
            if (spawnManager == null)
            {
                GameObject managerObj = new GameObject("[MapSpawnManager]");
                spawnManager = managerObj.AddComponent<MapSpawnManager>();
            }

            GameObject spawnContainer = GameObject.Find("RoleSpawnPoints");
            if (spawnContainer == null)
            {
                spawnContainer = new GameObject("RoleSpawnPoints");
            }

            for (int i = spawnContainer.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(spawnContainer.transform.GetChild(i).gameObject);
            }

            // Tọa độ spawn tương ứng khi map scale 2x
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_1", PlayerRole.Survivor, new Vector3(32f, 0.5f, 100f)); // Sảnh An Ninh Tây
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_2", PlayerRole.Survivor, new Vector3(168f, 0.5f, 158f)); // Tháp Làm Mát Đông Bắc
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_3", PlayerRole.Survivor, new Vector3(100f, 0.5f, 46f));  // Kho Hóa Chất Nam
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_4", PlayerRole.Survivor, new Vector3(168f, 0.5f, 42f));  // Trạm Biến Áp Đông Nam
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Infected_Main", PlayerRole.Infected, new Vector3(100f, 0.5f, 100f)); // Lõi virus trung tâm
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_DCA_Command", PlayerRole.DCA, new Vector3(168f, 0.5f, 100f));   // Điều Hành Lò Phản Ứng

            spawnManager.CollectSpawnPoints();
        }

        private static void CreateSpawnPointNode(Transform parent, string name, PlayerRole role, Vector3 pos)
        {
            GameObject sp = new GameObject(name);
            sp.transform.SetParent(parent);
            sp.transform.position = pos;
            RoleSpawnPoint point = sp.AddComponent<RoleSpawnPoint>();
            point.TargetRole = role;
        }

        private static void SetColor(GameObject obj, Color color, string matName)
        {
            Renderer r = obj.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = GetOrCreateHDRPMaterial(matName, color);
            }
        }

        private static Material GetOrCreateHDRPMaterial(string name, Color color)
        {
            string folder = "Assets/Materials/MapBlockout";
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            {
                AssetDatabase.CreateFolder("Assets", "Materials");
            }
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder("Assets", "MapBlockout");
            }

            string matPath = $"{folder}/Mat_{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("HDRP/Lit");
                if (shader == null) shader = Shader.Find("HDRP/Unlit");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader == null) shader = Shader.Find("Unlit/Color");

                mat = new Material(shader != null ? shader : Shader.Find("Sprites/Default"));
                mat.name = "Mat_" + name;
                AssetDatabase.CreateAsset(mat, matPath);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_UnlitColor")) mat.SetColor("_UnlitColor", color);
            mat.color = color;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Color ColorHex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color color);
            return color;
        }
    }
}
