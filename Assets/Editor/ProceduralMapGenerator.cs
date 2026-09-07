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
    /// Professional Expanded Realistic Level Design Generator for OUTBREAK:
    /// • Quy mô bản đồ mở rộng lớn $160m \times 160m$ ($25,600m²$) thỏa sức rượt đuổi, chạy trốn và điều phối chiến thuật.
    /// • Mê cung tường chữ L, chữ T, giàn ống dẫn, bãi xe cấp cứu và các vách ngăn lắt léo (Jungle Gyms & Looping Maze).
    /// • Cắt tầm nhìn (Line-of-Sight Breaking) triệt để nhưng giao thông thông suốt 100% theo đúng logic kiến trúc thực tế.
    /// • Mọi phòng đều có tối thiểu 2 lối thoát (1 cửa đi chính + 1 cửa sổ nhảy vault 0.8m).
    /// • Tự động cấu hình Spawn Points chiến thuật và tự động Bake NavMesh.
    /// </summary>
    public static class ProceduralMapGenerator
    {
        [MenuItem("OUTBREAK/1. Create Dedicated Scene for Map 1 (Map1_MedicalFacility.unity)", false, 1)]
        public static void CreateAndBuildSceneMap1()
        {
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildExpandedHospitalMap1();
            
            string sceneDir = "Assets/Scenes";
            if (!AssetDatabase.IsValidFolder(sceneDir))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }
            
            string scenePath = "Assets/Scenes/Map1_MedicalFacility.unity";
            EditorSceneManager.SaveScene(newScene, scenePath);
            AddSceneToBuildSettings(scenePath);
            Debug.Log($"<color=#50E3C2>[OUTBREAK] Đã tạo Scene Map 1 (Bệnh Viện Cách Ly Mở Rộng 160m x 160m, Mê Cung Tường & Chicanes Lắt Léo) tại '{scenePath}'!</color>");
        }

        [MenuItem("OUTBREAK/2. Create Dedicated Scene for Map 2 (Map2_BioResearch.unity)", false, 2)]
        public static void CreateAndBuildSceneMap2()
        {
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildExpandedBioResearchMap2();

            string scenePath = "Assets/Scenes/Map2_BioResearch.unity";
            EditorSceneManager.SaveScene(newScene, scenePath);
            AddSceneToBuildSettings(scenePath);
            Debug.Log($"<color=#50E3C2>[OUTBREAK] Đã tạo Scene Map 2 (Viện Nghiên Cứu Lõi BSL-4 Mở Rộng 160m x 160m, Mê Cung Ống Dẫn & Biến Áp Lắt Léo) tại '{scenePath}'!</color>");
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
        // ── MAP 1: BỆNH VIỆN CÁCH LY MỞ RỘNG & MÊ CUNG RƯỢT ĐUỔI (160m x 160m) ──
        // ══════════════════════════════════════════════════════════════════════════
        public static void BuildExpandedHospitalMap1()
        {
            GameObject root = new GameObject("[MAP_1] Sacred_Quarantine_Hospital");
            Undo.RegisterCreatedObjectUndo(root, "Build Expanded Hospital Map 1");

            // 1. SÀN TOÀN KHUÔN VIÊN MỞ RỘNG (160m x 160m)
            CreatePlane("Ground_Hospital", new Vector3(80f, 0f, 80f), new Vector3(16f, 1f, 16f), ColorHex("#161B24"), root.transform);

            // 2. TƯỜNG BIÊN BAO QUANH (Cao 5.5m)
            GameObject boundaryRoot = new GameObject("Boundary_Perimeter_Walls");
            boundaryRoot.transform.SetParent(root.transform);
            CreateWallSegment("Bound_West", new Vector3(0f, 2.75f, 80f), new Vector3(1f, 5.5f, 160f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_East", new Vector3(160f, 2.75f, 80f), new Vector3(1f, 5.5f, 160f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Cổng Nam tại X = 60m (rộng 8m)
            CreateWallSegment("Bound_South_L", new Vector3(28f, 2.75f, 0f), new Vector3(56f, 5.5f, 1f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_South_R", new Vector3(112f, 2.75f, 0f), new Vector3(96f, 5.5f, 1f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Cổng Bắc tại X = 110m (rộng 8m)
            CreateWallSegment("Bound_North_L", new Vector3(53f, 2.75f, 160f), new Vector3(106f, 5.5f, 1f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_North_R", new Vector3(137f, 2.75f, 160f), new Vector3(46f, 5.5f, 1f), ColorHex("#2D3748"), boundaryRoot.transform);

            // 3. KHỐI TÒA BỆNH VIỆN TRUNG TÂM ĐA CÁNH (GRAND HOSPITAL COMPLEX)
            GameObject hospitalComplex = new GameObject("Grand_Hospital_Building");
            hospitalComplex.transform.SetParent(root.transform);

            // Sảnh Đón Tiếp & Phân Loại Bệnh Nhân (Main Reception Hall): X[45..80], Z[30..60] (35m x 30m)
            CreateHollowRoom(hospitalComplex.transform, "Room_MainReception_Lobby", new Vector3(62.5f, 0f, 45f), 35f, 30f, 4.5f, DoorwaySide.North, DoorwaySide.South, ColorHex("#DD6B20"));

            // Trục Hành Lang Nội Bộ Xương Sống: X[30..95], Z[60..68] (65m x 8m)
            GameObject interiorHallways = new GameObject("Hospital_Interior_Hallways");
            interiorHallways.transform.SetParent(hospitalComplex.transform);
            CreateCorridor(interiorHallways.transform, "Hallway_CentralSpine", new Vector3(62.5f, 0.02f, 64f), new Vector3(65f, 0.04f, 8f));
            // Các vách ngăn lửng cắt tầm nhìn trong hành lang
            CreateWallSegment("Hallway_Divider_1", new Vector3(52f, 1.75f, 64f), new Vector3(1f, 3.5f, 4f), ColorHex("#4A5568"), interiorHallways.transform);
            CreateWallSegment("Hallway_Divider_2", new Vector3(73f, 1.75f, 64f), new Vector3(1f, 3.5f, 4f), ColorHex("#4A5568"), interiorHallways.transform);

            // Khu Hồi Sức Tích Cực ICU (ICU Intensive Care Ward): X[30..60], Z[68..100] (30m x 32m)
            CreateHollowRoom(hospitalComplex.transform, "Room_ICU_Ward", new Vector3(45f, 0f, 84f), 30f, 32f, 4.2f, DoorwaySide.South, DoorwaySide.North, ColorHex("#DD6B20"));

            // Phòng Đại Phẫu Thuật (Surgery Operating Theater): X[65..95], Z[68..100] (30m x 32m)
            CreateHollowRoom(hospitalComplex.transform, "Room_Surgery_Operation", new Vector3(80f, 0f, 84f), 30f, 32f, 4.2f, DoorwaySide.South, DoorwaySide.East, ColorHex("#ED8936"));

            // Buồng Cách Ly Áp Lực Âm (Negative Pressure Isolation): X[30..45], Z[30..60] (15m x 30m)
            CreateHollowRoom(hospitalComplex.transform, "Room_NegativePressure_Iso", new Vector3(37.5f, 0f, 45f), 15f, 30f, 4.0f, DoorwaySide.North, DoorwaySide.East, ColorHex("#ED8936"));

            // 4. MÊ CUNG PHẾ TÍCH TƯỜNG CHỮ L & VÒNG LẶP RƯỢT ĐUỔI (OUTDOOR JUNGLE GYMS)
            GameObject mazeRoot = new GameObject("Tactical_Ruins_And_JungleGyms");
            mazeRoot.transform.SetParent(root.transform);

            // Mê cung chữ T và chữ L Tây Bắc (Khu vực kiting chính giữa ICU và Shack)
            CreateLShapedRuin(mazeRoot.transform, "JungleGym_NW_1", new Vector3(20f, 0f, 95f), 16f, 14f);
            CreateLShapedRuin(mazeRoot.transform, "JungleGym_NW_2", new Vector3(32f, 0f, 115f), 18f, 12f);
            CreateLShapedRuin(mazeRoot.transform, "JungleGym_NW_3", new Vector3(15f, 0f, 125f), 14f, 16f);

            // Bãi Xe Cấp Cứu & Trạm Khử Trùng Đâm Va Phía Đông: X[105..145], Z[50..95]
            CreateAmbulanceWreckage(mazeRoot.transform, "Ambulance_Wreck_1", new Vector3(115f, 0f, 65f));
            CreateAmbulanceWreckage(mazeRoot.transform, "Ambulance_Wreck_2", new Vector3(128f, 0f, 85f));
            CreateLShapedRuin(mazeRoot.transform, "Ruin_Ambulance_Barricade", new Vector3(110f, 0f, 90f), 14f, 14f);

            // Mê cung rào chắn Tây Nam (South-West Quarantine Yard)
            CreateLShapedRuin(mazeRoot.transform, "Ruin_SW_Yard", new Vector3(18f, 0f, 45f), 16f, 14f);

            // 5. CÁC CÔNG TRÌNH VỆ TINH
            GameObject outbuildings = new GameObject("Hospital_Outbuildings");
            outbuildings.transform.SetParent(root.transform);

            // Căn Nhà Nhỏ Kiting Shack (Góc Tây Bắc): X[10..26], Z[130..146] (16m x 16m)
            CreateHollowRoom(outbuildings.transform, "Room_KitingShack_West", new Vector3(18f, 0f, 138f), 16f, 16f, 3.8f, DoorwaySide.East, DoorwaySide.South, ColorHex("#D69E2E"));

            // Viện Di Truyền & Kho Mẫu Bệnh (Góc Đông Bắc): X[115..150], Z[110..145] (35m x 35m)
            CreateHollowRoom(outbuildings.transform, "Room_Lab_Genetics", new Vector3(132.5f, 0f, 127.5f), 35f, 35f, 4.2f, DoorwaySide.West, DoorwaySide.South, ColorHex("#ED8936"));

            // Trạm Biến Áp Dự Phòng (Góc Đông Nam): X[115..145], Z[15..45] (30m x 30m)
            CreateHollowRoom(outbuildings.transform, "Room_Power_Substation", new Vector3(130f, 0f, 30f), 30f, 30f, 3.8f, DoorwaySide.West, DoorwaySide.North, ColorHex("#A0AEC0"));

            // 6. HỆ THỐNG ĐẠI LỘ & LỐI ĐI LẮT LÉO (ZIG-ZAG CHICANE ROADWAYS)
            GameObject roadways = new GameObject("Connecting_Roadways_ZeroGap");
            roadways.transform.SetParent(root.transform);

            // Tuyến vào Cổng Nam: Nối từ Cổng Nam (X=60, Z=0) vào Cửa Nam Sảnh (X=62.5, Z=30)
            CreateCorridor(roadways.transform, "Road_SouthGateDriveway", new Vector3(60f, 0.02f, 15f), new Vector3(8f, 0.04f, 30f));

            // Đại lộ nối từ Hành Lang Bệnh Viện sang Cánh Đông: X[95..115], Z[60..68]
            CreateCorridor(roadways.transform, "Avenue_HospitalToEastYard", new Vector3(105f, 0.02f, 64f), new Vector3(20f, 0.04f, 8f));

            // Trục đại lộ Đông chạy dọc lên Cổng Bắc: X[106..114], Z[68..160] (rộng 8m)
            CreateCorridor(roadways.transform, "Avenue_EastCourtyard_NorthSpine", new Vector3(110f, 0.02f, 114f), new Vector3(8f, 0.04f, 92f));

            // Đường nối Tây Bắc: Dẫn từ Cửa Sổ ICU (Z=100) qua Mê cung sang Shack (Z=138)
            CreateCorridor(roadways.transform, "Walkway_ICU_To_Ruins", new Vector3(45f, 0.02f, 108f), new Vector3(6f, 0.04f, 16f));
            CreateCorridor(roadways.transform, "Walkway_Ruins_To_Shack", new Vector3(28f, 0.02f, 138f), new Vector3(20f, 0.04f, 6f));

            // 7. 6 MÁY PHÁT ĐIỆN PHÂN BỔ ĐỀU THEO CHIẾN THUẬT
            GameObject genRoot = new GameObject("Generators");
            genRoot.transform.SetParent(root.transform);
            CreateGeneratorNode(genRoot.transform, "GEN_1_ReceptionLobby", new Vector3(62.5f, 0.8f, 45f), 1);   // Sảnh tiếp đón
            CreateGeneratorNode(genRoot.transform, "GEN_2_ICU_Ward", new Vector3(45f, 0.8f, 84f), 2);           // Khu Hồi sức ICU
            CreateGeneratorNode(genRoot.transform, "GEN_3_KitingShack", new Vector3(18f, 0.8f, 138f), 3);       // Shack Tây Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_4_GeneticsLab", new Vector3(132.5f, 0.8f, 127.5f), 4); // Viện Di Truyền Đông Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_5_NegativePressure", new Vector3(37.5f, 0.8f, 45f), 5);  // Buồng Áp Lực Âm
            CreateGeneratorNode(genRoot.transform, "GEN_6_AmbulanceYard", new Vector3(128f, 0.8f, 85f), 6);     // Bãi Xe Cấp Cứu

            // 8. 2 CỔNG THOÁT HIỂM LỚN
            GameObject gatesRoot = new GameObject("Exit_Gates");
            gatesRoot.transform.SetParent(root.transform);
            CreateGateNode(gatesRoot.transform, "Gate_NorthGate", new Vector3(110f, 2.75f, 160f), "NORTH EXIT GATE");
            CreateGateNode(gatesRoot.transform, "Gate_SouthGate", new Vector3(60f, 2.75f, 0f), "SOUTH EXIT GATE");

            // 9. SPAWN POINTS BẤT ĐỐI XỨNG
            SetupExpandedHospitalSpawns();

            // 10. Auto-Bake NavMesh cho toàn bộ 160m x 160m
            NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
            surface.BuildNavMesh();

            Debug.Log("<color=#50E3C2>[OUTBREAK] Đã sinh xong Map 1 Bệnh Viện Cách Ly Mở Rộng 160m x 160m: Mê cung phế tích chữ L, chicanes lắt léo và Bake NavMesh thành công!</color>");
            Selection.activeGameObject = root;
        }

        // ══════════════════════════════════════════════════════════════════════════
        // ── MAP 2: VIỆN NGHIÊN CỨU LÕI SINH HỌC & NĂNG LƯỢNG MỞ RỘNG (160m x 160m) ──
        // ══════════════════════════════════════════════════════════════════════════
        public static void BuildExpandedBioResearchMap2()
        {
            GameObject root = new GameObject("[MAP_2] Bio_Research_Containment_Complex");
            Undo.RegisterCreatedObjectUndo(root, "Build Expanded Bio-Research Map 2");

            // 1. SÀN TOÀN KHU CƠ SỞ NGHIÊN CỨU (160m x 160m)
            CreatePlane("Ground_Complex", new Vector3(80f, 0f, 80f), new Vector3(16f, 1f, 16f), ColorHex("#12171F"), root.transform);

            // 2. TƯỜNG BIÊN AN NINH CÔNG NGHỆ CAO
            GameObject boundaryRoot = new GameObject("Boundary_Perimeter_Walls");
            boundaryRoot.transform.SetParent(root.transform);
            CreateWallSegment("Bound_North", new Vector3(80f, 2.75f, 160f), new Vector3(160f, 5.5f, 1f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_South", new Vector3(80f, 2.75f, 0f), new Vector3(160f, 5.5f, 1f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Cổng Tây tại Z = 80m (rộng 8m)
            CreateWallSegment("Bound_West_Bot", new Vector3(0f, 2.75f, 38f), new Vector3(1f, 5.5f, 76f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_West_Top", new Vector3(0f, 2.75f, 122f), new Vector3(1f, 5.5f, 76f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Cổng Đông tại Z = 80m (rộng 8m)
            CreateWallSegment("Bound_East_Bot", new Vector3(160f, 2.75f, 38f), new Vector3(1f, 5.5f, 76f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_East_Top", new Vector3(160f, 2.75f, 122f), new Vector3(1f, 5.5f, 76f), ColorHex("#2D3748"), boundaryRoot.transform);

            // 3. VÙNG SẠCH & SẢNH AN NINH TÂY (WEST CLEAN ZONE): X[10..40], Z[65..95] (30m x 30m)
            GameObject westCleanZone = new GameObject("West_Clean_Zone");
            westCleanZone.transform.SetParent(root.transform);
            CreateHollowRoom(westCleanZone.transform, "Room_Security_Reception", new Vector3(25f, 0f, 80f), 30f, 30f, 4.5f, DoorwaySide.West, DoorwaySide.East, ColorHex("#DD6B20"));
            CreateCorridor(westCleanZone.transform, "Walkway_WestGateEntry", new Vector3(5f, 0.02f, 80f), new Vector3(10f, 0.04f, 8f));

            // 4. VÙNG ĐỆM AIRLOCK KHỬ TRÙNG ÁP SUẤT KÉP: X[40..56], Z[72..88] (16m x 16m)
            GameObject airlockZone = new GameObject("Decon_Airlock_Transit");
            airlockZone.transform.SetParent(root.transform);
            CreateHollowRoom(airlockZone.transform, "Room_Decon_Airlock", new Vector3(48f, 0f, 80f), 16f, 16f, 4.0f, DoorwaySide.West, DoorwaySide.East, ColorHex("#D69E2E"));

            // 5. VÙNG LÕI NGUY HIỂM BSL-4 (HOT CONTAINMENT CORE SECTOR): X[60..100], Z[60..100] (40m x 40m)
            GameObject coreSector = new GameObject("Hot_Containment_Core_Sector");
            coreSector.transform.SetParent(root.transform);
            // Phòng Lõi Mẫu Vật Sinh Học
            CreateHollowRoom(coreSector.transform, "Room_BioCore_Vault", new Vector3(80f, 0f, 80f), 40f, 40f, 5.2f, DoorwaySide.West, DoorwaySide.East, ColorHex("#D69E2E"));
            // Bồn mẫu vật tròn khổng lồ ở giữa tạo góc chạy kiting vòng tròn
            CreateCircularObstacle(coreSector.transform, "Central_Specimen_Cylinder", new Vector3(80f, 2.5f, 80f), 8f, 5f);
            // 4 Cột trụ chịu lực tạo góc khuất mindgame quanh bồn
            CreateWallSegment("Core_Pillar_NW", new Vector3(72f, 2.5f, 88f), new Vector3(3f, 5f, 3f), ColorHex("#2D3748"), coreSector.transform);
            CreateWallSegment("Core_Pillar_NE", new Vector3(88f, 2.5f, 88f), new Vector3(3f, 5f, 3f), ColorHex("#2D3748"), coreSector.transform);
            CreateWallSegment("Core_Pillar_SW", new Vector3(72f, 2.5f, 72f), new Vector3(3f, 5f, 3f), ColorHex("#2D3748"), coreSector.transform);
            CreateWallSegment("Core_Pillar_SE", new Vector3(88f, 2.5f, 72f), new Vector3(3f, 5f, 3f), ColorHex("#2D3748"), coreSector.transform);

            // Lab Đột Biến Gen Bắc: X[60..95], Z[110..145] (35m x 35m)
            CreateHollowRoom(coreSector.transform, "Room_Mutation_Lab", new Vector3(77.5f, 0f, 127.5f), 35f, 35f, 4.2f, DoorwaySide.South, DoorwaySide.West, ColorHex("#ED8936"));
            // Kho Tổng Hợp Hóa Chất Nam: X[60..95], Z[15..50] (35m x 35m)
            CreateHollowRoom(coreSector.transform, "Room_Chemical_Depot", new Vector3(77.5f, 0f, 32.5f), 35f, 35f, 4.0f, DoorwaySide.North, DoorwaySide.West, ColorHex("#ED8936"));

            // Hành lang nối tiếp giáp vùng Lõi:
            CreateCorridor(coreSector.transform, "Corridor_AirlockToCore", new Vector3(58f, 0.02f, 80f), new Vector3(4f, 0.04f, 8f));
            CreateCorridor(coreSector.transform, "Corridor_CoreToMutation", new Vector3(77.5f, 0.02f, 105f), new Vector3(8f, 0.04f, 10f));
            CreateCorridor(coreSector.transform, "Corridor_CoreToChem", new Vector3(77.5f, 0.02f, 55f), new Vector3(8f, 0.04f, 10f));

            // 6. MÊ CUNG GIÀN ỐNG DẪN & CHƯỚNG NGẠI VẬT CÔNG NGHIỆP TÂY BẮC: X[15..50], Z[105..145]
            GameObject industrialMaze = new GameObject("Industrial_Pipe_Maze_NW");
            industrialMaze.transform.SetParent(root.transform);
            CreateLShapedRuin(industrialMaze.transform, "Pipe_Maze_L1", new Vector3(25f, 0f, 115f), 18f, 14f);
            CreateLShapedRuin(industrialMaze.transform, "Pipe_Maze_L2", new Vector3(40f, 0f, 130f), 16f, 16f);
            CreateAmbulanceWreckage(industrialMaze.transform, "Hazmat_Spill_Containers", new Vector3(25f, 0f, 135f));

            // 7. PHÂN KHU ĐIỀU HÀNH & NĂNG LƯỢNG ĐÔNG (EAST COMMAND & POWER SECTOR)
            GameObject eastSector = new GameObject("East_Power_And_Command_Sector");
            eastSector.transform.SetParent(root.transform);

            // Hành lang nối từ Lõi (X=100) sang Điều Hành (X=115): X[100..115], Z[76..84]
            CreateCorridor(eastSector.transform, "Corridor_CoreToCommand", new Vector3(107.5f, 0.02f, 80f), new Vector3(15f, 0.04f, 8f));

            // Trung Tâm Điều Hành Năng Lượng & Quiz: X[115..145], Z[65..95] (30m x 30m)
            CreateHollowRoom(eastSector.transform, "Room_Reactor_Command", new Vector3(130f, 0f, 80f), 30f, 30f, 4.5f, DoorwaySide.West, DoorwaySide.East, ColorHex("#D69E2E"));

            // Đường từ Điều Hành (X=145) đâm thẳng Cổng Đông (X=160)
            CreateCorridor(eastSector.transform, "Corridor_CommandToEastGate", new Vector3(152.5f, 0.02f, 80f), new Vector3(15f, 0.04f, 8f));

            // Tháp Làm Mát Lò Phản Ứng (Đông Bắc): X[115..150], Z[105..145] (35m x 40m)
            CreateHollowRoom(eastSector.transform, "Room_Cooling_Tower", new Vector3(132.5f, 0f, 125f), 35f, 40f, 4.8f, DoorwaySide.South, DoorwaySide.West, ColorHex("#A0AEC0"));
            CreateCorridor(eastSector.transform, "Corridor_CommandToCooling", new Vector3(130f, 0.02f, 100f), new Vector3(8f, 0.04f, 10f));

            // Mê Cung Trạm Biến Áp Cao Thế (Đông Nam): X[115..150], Z[15..55] (35m x 40m)
            CreateHollowRoom(eastSector.transform, "Room_Heavy_Transformers", new Vector3(132.5f, 0f, 35f), 35f, 40f, 4.0f, DoorwaySide.North, DoorwaySide.West, ColorHex("#A0AEC0"));
            CreateCorridor(eastSector.transform, "Corridor_CommandToTransformer", new Vector3(130f, 0.02f, 60f), new Vector3(8f, 0.04f, 10f));
            // Các khối biến thế so le tạo mê cung điện
            CreateWallSegment("Transformer_Block_1", new Vector3(125f, 1.75f, 35f), new Vector3(4f, 3.5f, 12f), ColorHex("#4A5568"), eastSector.transform);
            CreateWallSegment("Transformer_Block_2", new Vector3(140f, 1.75f, 35f), new Vector3(4f, 3.5f, 12f), ColorHex("#4A5568"), eastSector.transform);

            // 8. 6 MÁY PHÁT ĐIỆN PHÂN BỔ TRỌNG ĐIỂM
            GameObject genRoot = new GameObject("Generators");
            genRoot.transform.SetParent(root.transform);
            CreateGeneratorNode(genRoot.transform, "GEN_1_BioCore", new Vector3(80f, 0.8f, 80f), 1);         // Lõi mẫu vật
            CreateGeneratorNode(genRoot.transform, "GEN_2_MutationLab", new Vector3(77.5f, 0.8f, 127.5f), 2); // Lab Đột Biến Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_3_CoolingTower", new Vector3(132.5f, 0.8f, 125f), 3);  // Tháp Làm Mát Đông Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_4_PipeMazeYard", new Vector3(25f, 0.8f, 135f), 4);    // Giàn Ống Dẫn Tây Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_5_ChemicalDepot", new Vector3(77.5f, 0.8f, 32.5f), 5); // Kho Hóa Chất Nam
            CreateGeneratorNode(genRoot.transform, "GEN_6_HeavyTransformer", new Vector3(132.5f, 0.8f, 35f), 6);// Trạm Biến Áp Đông Nam

            // 9. 2 CỔNG THOÁT HIỂM TÂY & ĐÔNG
            GameObject gatesRoot = new GameObject("Exit_Gates");
            gatesRoot.transform.SetParent(root.transform);
            CreateGateNode(gatesRoot.transform, "Gate_WestGate", new Vector3(0f, 2.75f, 80f), "WEST EXIT GATE");
            CreateGateNode(gatesRoot.transform, "Gate_EastGate", new Vector3(160f, 2.75f, 80f), "EAST EXIT GATE");

            // 10. SPAWN POINTS BẤT ĐỐI XỨNG
            SetupExpandedBioSpawns();

            // 11. Auto-Bake NavMesh cho toàn bộ 160m x 160m
            NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
            surface.BuildNavMesh();

            Debug.Log("<color=#50E3C2>[OUTBREAK] Đã sinh xong Map 2 Viện Nghiên Cứu Lõi BSL-4 Mở Rộng 160m x 160m: Mê cung ống dẫn, biến áp lắt léo và Bake NavMesh thành công!</color>");
            Selection.activeGameObject = root;
        }

        // ══════════════════════════════════════════════════════════════════════════
        // ── HELPER BUILDERS (HIGH-PRECISION LOGICAL ARCHITECTURE) ──
        // ══════════════════════════════════════════════════════════════════════════

        private static void CreateLShapedRuin(Transform parent, string name, Vector3 pos, float lengthA, float lengthB)
        {
            GameObject ruin = new GameObject(name);
            ruin.transform.SetParent(parent);
            ruin.transform.position = pos;

            // Bức tường nhánh 1
            CreateWallSegment("Wall_Branch_A", pos + new Vector3(0, 1.75f, lengthA / 4f), new Vector3(0.8f, 3.5f, lengthA / 2f), ColorHex("#4A5568"), ruin.transform);
            // Bức tường nhánh 2 vuông góc
            CreateWallSegment("Wall_Branch_B", pos + new Vector3(lengthB / 4f, 1.75f, 0), new Vector3(lengthB / 2f, 3.5f, 0.8f), ColorHex("#4A5568"), ruin.transform);
            
            // Bệ cửa sổ nhảy kiting (Window Vault) gắn trên bức tường
            GameObject vault = CreateWallSegment("Ruin_VaultSill", pos + new Vector3(0, 0.45f, lengthA / 2f + 1f), new Vector3(0.8f, 0.9f, 2.8f), ColorHex("#ECC94B"), ruin.transform);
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
            vehicle.transform.position = pos + new Vector3(0, 1.75f, 0);
            vehicle.transform.localScale = new Vector3(4.2f, 3.5f, 8.5f);
            SetColor(vehicle, ColorHex("#CBD5E0"), "Mat_Ambulance_White");

            // Pallet gỗ cạnh xe để kiting loop
            GameObject pallet = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pallet.name = "Pallet_Loop";
            pallet.transform.SetParent(group.transform);
            pallet.transform.position = pos + new Vector3(3.5f, 0.6f, 0);
            pallet.transform.localScale = new Vector3(3.0f, 1.2f, 0.7f);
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
            float wallThickness = 0.8f;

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
                float doorWidth = 4.0f;
                float segLen = Mathf.Max(0.5f, (length - doorWidth) / 2f);
                float offset = (doorWidth + segLen) / 2f;

                Vector3 pos1 = isHorizontalX ? new Vector3(midPos.x - offset, height / 2f, midPos.z) : new Vector3(midPos.x, height / 2f, midPos.z - offset);
                Vector3 pos2 = isHorizontalX ? new Vector3(midPos.x + offset, height / 2f, midPos.z) : new Vector3(midPos.x, height / 2f, midPos.z + offset);
                Vector3 scale = isHorizontalX ? new Vector3(segLen, height, thickness) : new Vector3(thickness, height, segLen);

                CreateWallSegment(wallName + "_Left", pos1, scale, color, parent);
                CreateWallSegment(wallName + "_Right", pos2, scale, color, parent);

                Vector3 lintelPos = new Vector3(midPos.x, height - 0.5f, midPos.z);
                Vector3 lintelScale = isHorizontalX ? new Vector3(doorWidth, 1.0f, thickness) : new Vector3(thickness, 1.0f, doorWidth);
                CreateWallSegment(wallName + "_Lintel", lintelPos, lintelScale, color, parent);
            }
            else if (hasWindow)
            {
                float winWidth = 3.6f;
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
            genBody.transform.localScale = new Vector3(3.0f, 1.4f, 3.0f);
            SetColor(genBody, ColorHex("#ECC94B"), "Generator_Yellow");

            GameObject lightTop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lightTop.name = "WarningLight_Red";
            lightTop.transform.SetParent(genRoot.transform);
            lightTop.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            lightTop.transform.localScale = new Vector3(1.0f, 1.0f, 1.0f);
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
            gate.transform.localScale = new Vector3(8f, 6f, 8f);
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

        private static void SetupExpandedHospitalSpawns()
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

            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_1", PlayerRole.Survivor, new Vector3(25f, 0.5f, 140f)); // Shack Tây Bắc
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_2", PlayerRole.Survivor, new Vector3(140f, 0.5f, 135f)); // Viện Di Truyền Đông Bắc
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_3", PlayerRole.Survivor, new Vector3(25f, 0.5f, 40f));   // Buồng Áp Lực Âm Tây Nam
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_4", PlayerRole.Survivor, new Vector3(140f, 0.5f, 30f));  // Trạm Biến Áp Đông Nam
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Infected_Main", PlayerRole.Infected, new Vector3(62.5f, 0.5f, 45f)); // Sảnh Tiếp Đón
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_DCA_Command", PlayerRole.DCA, new Vector3(110f, 0.5f, 65f));     // Bãi Xe Cấp Cứu Đông

            spawnManager.CollectSpawnPoints();
        }

        private static void SetupExpandedBioSpawns()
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

            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_1", PlayerRole.Survivor, new Vector3(25f, 0.5f, 80f));   // Sảnh An Ninh Tây
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_2", PlayerRole.Survivor, new Vector3(135f, 0.5f, 135f)); // Tháp Làm Mát Đông Bắc
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_3", PlayerRole.Survivor, new Vector3(77.5f, 0.5f, 32.5f));// Kho Hóa Chất Nam
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_4", PlayerRole.Survivor, new Vector3(135f, 0.5f, 35f));  // Trạm Biến Áp Đông Nam
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Infected_Main", PlayerRole.Infected, new Vector3(80f, 0.5f, 80f)); // Lõi virus trung tâm
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_DCA_Command", PlayerRole.DCA, new Vector3(130f, 0.5f, 80f));      // Điều Hành Lò Phản Ứng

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
