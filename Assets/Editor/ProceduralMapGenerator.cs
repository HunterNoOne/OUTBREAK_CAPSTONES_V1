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
    /// AAA Organic Asymmetrical Level Design Generator for OUTBREAK:
    /// • Phá vỡ hoàn toàn sự ngay ngắn, khuôn mẫu, chia ô máy móc.
    /// • Bố cục bất đối xứng hữu cơ (Organic Asymmetrical) chuẩn Identity V / Dead by Daylight.
    /// • Các gian phòng thò thụt (Staggered Layouts), góc khuất cắt tầm nhìn (LOS Breaking), cụm phế tích chữ L, và vòng lặp kiting đa dạng.
    /// • Giữ nguyên quy mô $200m \times 200m$ (Native 2x Scale Factor) và tự động Bake NavMesh.
    /// </summary>
    public static class ProceduralMapGenerator
    {
        [MenuItem("OUTBREAK/1. Create Dedicated Scene for Map 1 (Map1_MedicalFacility.unity)", false, 1)]
        public static void CreateAndBuildSceneMap1()
        {
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildOrganicHospitalMap1();
            
            string sceneDir = "Assets/Scenes";
            if (!AssetDatabase.IsValidFolder(sceneDir))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }
            
            string scenePath = "Assets/Scenes/Map1_MedicalFacility.unity";
            EditorSceneManager.SaveScene(newScene, scenePath);
            AddSceneToBuildSettings(scenePath);
            Debug.Log($"<color=#50E3C2>[OUTBREAK] Đã tạo Scene Map 1 (Bệnh Viện Cách Ly Hữu Cơ Bất Đối Xứng - 200m x 200m) tại '{scenePath}'!</color>");
        }

        [MenuItem("OUTBREAK/2. Create Dedicated Scene for Map 2 (Map2_BioResearch.unity)", false, 2)]
        public static void CreateAndBuildSceneMap2()
        {
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildOrganicBioResearchMap2();

            string scenePath = "Assets/Scenes/Map2_BioResearch.unity";
            EditorSceneManager.SaveScene(newScene, scenePath);
            AddSceneToBuildSettings(scenePath);
            Debug.Log($"<color=#50E3C2>[OUTBREAK] Đã tạo Scene Map 2 (Viện Nghiên Cứu Lõi Sinh Học & Năng Lượng - 200m x 200m) tại '{scenePath}'!</color>");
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
        // ── MAP 1: BỆNH VIỆN CÁCH LY HỮU CƠ (SACRED QUARANTINE HOSPITAL) ──
        // ══════════════════════════════════════════════════════════════════════════
        public static void BuildOrganicHospitalMap1()
        {
            GameObject root = new GameObject("[MAP_1] Sacred_Quarantine_Hospital");
            Undo.RegisterCreatedObjectUndo(root, "Build Organic Map 1");

            // 1. Sàn bản đồ tổng
            CreatePlane("Ground_Hospital", new Vector3(50f, 0f, 50f), new Vector3(10f, 1f, 10f), ColorHex("#181E29"), root.transform);

            // 2. TƯỜNG BIÊN BAO QUANH KHUÔN VIÊN (Có 2 cổng so le bất đối xứng)
            GameObject boundaryRoot = new GameObject("Boundary_Perimeter_Walls");
            boundaryRoot.transform.SetParent(root.transform);
            CreateWallSegment("Bound_West", new Vector3(0f, 2.5f, 50f), new Vector3(0.8f, 5f, 100f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_East", new Vector3(100f, 2.5f, 50f), new Vector3(0.8f, 5f, 100f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Cổng Bắc đặt lệch tại X = 35m (không nằm ngay chính giữa nhàm chán)
            CreateWallSegment("Bound_North_L", new Vector3(16f, 2.5f, 100f), new Vector3(32f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_North_R", new Vector3(69f, 2.5f, 100f), new Vector3(62f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Cổng Nam đặt lệch tại X = 65m (đối xứng chéo chiến thuật)
            CreateWallSegment("Bound_South_L", new Vector3(31f, 2.5f, 0f), new Vector3(62f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_South_R", new Vector3(84f, 2.5f, 0f), new Vector3(32f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);

            // 3. TÒA NHÀ TRUNG TÂM PHỨC HỢP HÌNH CHỮ L (MAIN HOSPITAL COMPLEX - BẤT ĐỐI XỨNG)
            GameObject hospitalComplex = new GameObject("Main_Hospital_Complex");
            hospitalComplex.transform.SetParent(root.transform);

            // Khối Sảnh Tiếp Đón & Phân Loại Bệnh Nhân (Central Reception Hall)
            CreateHollowRoom(hospitalComplex.transform, "Room_MainReception_Lobby", new Vector3(45f, 0f, 45f), 26f, 22f, 4.2f, DoorwaySide.South, DoorwaySide.West, ColorHex("#DD6B20"));
            
            // Khối Đại Phẫu Thuật nhô ra phía Bắc (North Surgery Wing - Thò ra tạo hốc tường chữ L)
            CreateHollowRoom(hospitalComplex.transform, "Room_Surgery_Operation", new Vector3(45f, 0f, 68f), 22f, 20f, 4.0f, DoorwaySide.South, DoorwaySide.North, ColorHex("#ED8936"));

            // Khối Hồi Sức Cấp Cứu ICU vươn dài sang phía Tây (West ICU Ward Wing)
            CreateHollowRoom(hospitalComplex.transform, "Room_ICU_Ward", new Vector3(20f, 0f, 45f), 20f, 24f, 3.8f, DoorwaySide.East, DoorwaySide.North, ColorHex("#DD6B20"));

            // 4. CÁC TÒA NHÀ VỆ TINH PHÂN BỔ HỮU CƠ (SẮP ĐẶT SO LE TỰ NHIÊN)
            GameObject outbuildings = new GameObject("Satellite_Facilities");
            outbuildings.transform.SetParent(root.transform);

            // Viện Di Truyền & Kho Mẫu Bệnh (Phía Đông Bắc - Nằm lệch góc)
            CreateHollowRoom(outbuildings.transform, "Room_Lab_Genetics", new Vector3(78f, 0f, 78f), 24f, 22f, 3.8f, DoorwaySide.West, DoorwaySide.South, ColorHex("#ED8936"));

            // Trạm Biến Áp & Cấp Điện Khẩn Cấp (Phía Đông Nam - Thụt lùi)
            CreateHollowRoom(outbuildings.transform, "Room_Power_Substation", new Vector3(82f, 0f, 25f), 20f, 18f, 3.5f, DoorwaySide.West, DoorwaySide.North, ColorHex("#A0AEC0"));

            // Khu Buồng Cách Ly Áp Lực Âm (Phía Tây Nam - Nằm sát góc)
            CreateHollowRoom(outbuildings.transform, "Room_NegativePressure_Iso", new Vector3(18f, 0f, 18f), 22f, 20f, 3.8f, DoorwaySide.East, DoorwaySide.North, ColorHex("#ED8936"));

            // Căn Nhà Nhỏ Kiting Quốc Dân (Classic Kiting Shack ở Tây Bắc - Cách ly trong bãi rào vỡ)
            CreateHollowRoom(outbuildings.transform, "Room_KitingShack_West", new Vector3(12f, 0f, 82f), 14f, 16f, 3.5f, DoorwaySide.East, DoorwaySide.South, ColorHex("#D69E2E"));

            // 5. CỤM PHẾ TÍCH NGOÀI TRỜI & VÒNG LẶP CHỮ L (LOITERING RUINS & JUNGLE GYMS)
            GameObject ruinsRoot = new GameObject("Outdoor_Ruins_And_JungleGyms");
            ruinsRoot.transform.SetParent(root.transform);

            // Cụm phế tích chữ L phía Bắc (giữa Shack và Cổng Bắc)
            CreateLShapedRuin(ruinsRoot.transform, "Ruin_L_NorthYard", new Vector3(25f, 0f, 85f), 12f, 10f);

            // Bãi xe cấp cứu & rào chắn gãy đổ phía Đông (Courtyard Ambulances)
            CreateAmbulanceWreckage(ruinsRoot.transform, "Ambulance_Bay_East", new Vector3(72f, 0f, 50f));

            // Cụm vật cản container & thùng hóa chất phía Nam (South Yard Barricades)
            CreateLShapedRuin(ruinsRoot.transform, "Ruin_L_SouthYard", new Vector3(45f, 0f, 20f), 14f, 8f);

            // 6. MẠNG LƯỚI LỐI ĐI UỐN LƯỢN TỰ NHIÊN (ZIG-ZAG ORGANIC PATHWAYS - KHÔNG THẲNG TUỘT)
            GameObject pathways = new GameObject("Organic_Pathways");
            pathways.transform.SetParent(root.transform);

            // Tuyến đường chính từ Cổng Nam (X=65) uốn lượn lên Sảnh Bệnh Viện (X=45)
            CreateCorridor(pathways.transform, "Path_SouthApproach", new Vector3(65f, 0.02f, 12f), new Vector3(6f, 0.04f, 24f));
            CreateCorridor(pathways.transform, "Path_SouthChicane", new Vector3(55f, 0.02f, 24f), new Vector3(24f, 0.04f, 6f));
            CreateCorridor(pathways.transform, "Path_SouthEntry", new Vector3(45f, 0.02f, 32f), new Vector3(6f, 0.04f, 14f));

            // Tuyến đường sân trong quanh tòa nhà chính (Courtyard Loop)
            CreateCorridor(pathways.transform, "Path_WestCourtyard", new Vector3(20f, 0.02f, 65f), new Vector3(6f, 0.04f, 22f));
            CreateCorridor(pathways.transform, "Path_NorthCorridor", new Vector3(33f, 0.02f, 78f), new Vector3(22f, 0.04f, 6f));
            CreateCorridor(pathways.transform, "Path_NorthExitApproach", new Vector3(35f, 0.02f, 92f), new Vector3(6f, 0.04f, 18f));

            // Tuyến đường nối sang Cánh Đông (Viện Di Truyền & Biến Áp)
            CreateCorridor(pathways.transform, "Path_EastAlley", new Vector3(64f, 0.02f, 45f), new Vector3(16f, 0.04f, 6f));
            CreateCorridor(pathways.transform, "Path_EastSpine", new Vector3(72f, 0.02f, 35f), new Vector3(6f, 0.04f, 26f));
            CreateCorridor(pathways.transform, "Path_NorthEastAlley", new Vector3(78f, 0.02f, 62f), new Vector3(6f, 0.04f, 16f));

            // 7. 6 MÁY PHÁT ĐIỆN BỐ TRÍ THEO ĐỊA HÌNH CHIẾN THUẬT
            GameObject genRoot = new GameObject("Generators");
            genRoot.transform.SetParent(root.transform);
            CreateGeneratorNode(genRoot.transform, "GEN_1_MainLobby", new Vector3(45f, 0.8f, 45f), 1);         // Trong sảnh trung tâm
            CreateGeneratorNode(genRoot.transform, "GEN_2_Surgery", new Vector3(45f, 0.8f, 68f), 2);           // Trong phòng phẫu thuật Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_3_KitingShack", new Vector3(12f, 0.8f, 82f), 3);       // Trong Shack Kiting Tây Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_4_GeneticsLab", new Vector3(78f, 0.8f, 78f), 4);       // Trong Viện Di Truyền Đông Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_5_NegativePressure", new Vector3(18f, 0.8f, 18f), 5);  // Trong buồng áp lực âm Tây Nam
            CreateGeneratorNode(genRoot.transform, "GEN_6_AmbulanceYard", new Vector3(72f, 0.8f, 50f), 6);     // Ngoài bãi xe cấp cứu Đông

            // 8. 2 CỔNG THOÁT SO LE
            GameObject gatesRoot = new GameObject("Exit_Gates");
            gatesRoot.transform.SetParent(root.transform);
            CreateGateNode(gatesRoot.transform, "Gate_NorthGate", new Vector3(35f, 2.5f, 100f), "NORTH EXIT GATE");
            CreateGateNode(gatesRoot.transform, "Gate_SouthGate", new Vector3(65f, 2.5f, 0f), "SOUTH EXIT GATE");

            // 9. Tỷ lệ phóng to 2x (Scale 2x)
            root.transform.localScale = new Vector3(2f, 2f, 2f);

            // 10. SPAWN POINTS BẤT ĐỐI XỨNG
            SetupOrganicHospitalSpawns();

            // 11. Auto-Bake NavMesh
            NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
            surface.BuildNavMesh();

            Debug.Log("<color=#50E3C2>[OUTBREAK] Đã sinh xong Map 1 Bệnh Viện Hữu Cơ (Phức hợp chữ L, phế tích so le, lối đi zíc-zắc, Scale 2x 200m x 200m) và Bake NavMesh thành công!</color>");
            Selection.activeGameObject = root;
        }

        // ══════════════════════════════════════════════════════════════════════════
        // ── MAP 2: VIỆN NGHIÊN CỨU LÕI SINH HỌC & NĂNG LƯỢNG (BIO-RESEARCH COMPLEX) ──
        // ══════════════════════════════════════════════════════════════════════════
        public static void BuildOrganicBioResearchMap2()
        {
            GameObject root = new GameObject("[MAP_2] Bio_Research_Containment_Complex");
            Undo.RegisterCreatedObjectUndo(root, "Build Organic Map 2");

            // 1. Sàn bản đồ tổng
            CreatePlane("Ground_Complex", new Vector3(50f, 0f, 50f), new Vector3(10f, 1f, 10f), ColorHex("#141A22"), root.transform);

            // 2. TƯỜNG BIÊN BAO QUANH (2 Cổng so le: Cổng Tây ở Z = 60m, Cổng Đông ở Z = 35m)
            GameObject boundaryRoot = new GameObject("Boundary_Perimeter_Walls");
            boundaryRoot.transform.SetParent(root.transform);
            CreateWallSegment("Bound_North", new Vector3(50f, 2.5f, 100f), new Vector3(100f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_South", new Vector3(50f, 2.5f, 0f), new Vector3(100f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Tây (Cổng lệch tại Z = 60m)
            CreateWallSegment("Bound_West_Bot", new Vector3(0f, 2.5f, 27f), new Vector3(0.8f, 5f, 54f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_West_Top", new Vector3(0f, 2.5f, 83f), new Vector3(0.8f, 5f, 34f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Đông (Cổng lệch tại Z = 35m)
            CreateWallSegment("Bound_East_Bot", new Vector3(100f, 2.5f, 14f), new Vector3(0.8f, 5f, 28f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_East_Top", new Vector3(100f, 2.5f, 70f), new Vector3(0.8f, 5f, 60f), ColorHex("#2D3748"), boundaryRoot.transform);

            // 3. KHU LÕI SINH HỌC TRUNG TÂM (CENTRAL BIO-CONTAINMENT DOME)
            GameObject centralCore = new GameObject("Central_BioCore");
            centralCore.transform.SetParent(root.transform);
            // Phòng Lồng Kính Mẫu Vật Lõi (Trung tâm hình khối vát góc, có bồn nuôi cấy lớn ở giữa tạo kiting tròn)
            CreateHollowRoom(centralCore.transform, "Room_BioCore_Chamber", new Vector3(50f, 0f, 50f), 24f, 24f, 4.5f, DoorwaySide.West, DoorwaySide.East, ColorHex("#D69E2E"));
            CreateCircularObstacle(centralCore.transform, "Central_Specimen_Cylinder", new Vector3(50f, 2.0f, 50f), 6f, 4f);

            // 4. CÁNH TÂY: MÊ CUNG THÍ NGHIỆM ĐỘT BIẾN & HÓA CHẤT (WEST BIO-WING)
            GameObject westWing = new GameObject("West_Hazard_Wing");
            westWing.transform.SetParent(root.transform);

            // Lab Đột Biến Cấp Cao (Phía Tây Bắc - Lệch ra mép ngoài)
            CreateHollowRoom(westWing.transform, "Room_Mutation_Lab", new Vector3(20f, 0f, 75f), 24f, 20f, 4.0f, DoorwaySide.East, DoorwaySide.South, ColorHex("#ED8936"));

            // Buồng Khử Trùng Áp Suất Kép Airlock (Nối giữa Cổng Tây và Lõi)
            CreateHollowRoom(westWing.transform, "Room_Decon_Airlock", new Vector3(22f, 0f, 40f), 18f, 18f, 3.8f, DoorwaySide.North, DoorwaySide.East, ColorHex("#D69E2E"));

            // Kho Tổng Hợp Hóa Chất (Góc Tây Nam)
            CreateHollowRoom(westWing.transform, "Room_Chemical_Depot", new Vector3(18f, 0f, 15f), 22f, 16f, 3.5f, DoorwaySide.North, DoorwaySide.East, ColorHex("#ED8936"));

            // 5. CÁNH ĐÔNG: KHU LÒ PHẢN ỨNG & THÁP LÀM MÁT (EAST REACTOR SECTOR)
            GameObject eastWing = new GameObject("East_Reactor_Sector");
            eastWing.transform.SetParent(root.transform);

            // Tháp Làm Mát Lò Phản Ứng (Góc Đông Bắc - Khối kiến trúc đồ sộ)
            CreateHollowRoom(eastWing.transform, "Room_Cooling_Tower", new Vector3(82f, 0f, 80f), 22f, 24f, 4.2f, DoorwaySide.West, DoorwaySide.South, ColorHex("#A0AEC0"));

            // Trung Tâm Điều Hành Năng Lượng (Phía Đông - Nằm so le với tháp)
            CreateHollowRoom(eastWing.transform, "Room_Reactor_Command", new Vector3(78f, 0f, 48f), 22f, 18f, 4.0f, DoorwaySide.West, DoorwaySide.North, ColorHex("#D69E2E"));

            // Trạm Biến Áp Cao Thế (Góc Đông Nam - Dãy máy biến áp tạo góc hẹp zíc-zắc)
            CreateHollowRoom(eastWing.transform, "Room_Heavy_Transformers", new Vector3(84f, 0f, 18f), 20f, 20f, 3.8f, DoorwaySide.West, DoorwaySide.North, ColorHex("#A0AEC0"));

            // 6. CỤM VẬT CẢN CÔNG NGHIỆP NGOÀI TRỜI (PIPES, HAZMAT TANKS & PALLETS)
            GameObject industrialProps = new GameObject("Industrial_Kiting_Obstacles");
            industrialProps.transform.SetParent(root.transform);

            // Bãi ống dẫn khí & phế tích công nghiệp phía Bắc
            CreateLShapedRuin(industrialProps.transform, "Pipe_Maze_North", new Vector3(50f, 0f, 82f), 16f, 10f);

            // Bãi thùng phuy hóa chất & container phía Nam (South Chemical Spill)
            CreateAmbulanceWreckage(industrialProps.transform, "Hazmat_Spill_Yard", new Vector3(48f, 0f, 22f));

            // 7. MẠNG LƯỚI HÀNH LANG CÔNG NGHIỆP ZÍC-ZẮC (CHICANE CORRIDORS)
            GameObject corridors = new GameObject("Industrial_Corridors");
            corridors.transform.SetParent(root.transform);

            // Tuyến từ Cổng Tây (Z=60) luồn lách qua Airlock và vào Lõi (Z=50)
            CreateCorridor(corridors.transform, "Path_WestEntry", new Vector3(10f, 0.02f, 60f), new Vector3(20f, 0.04f, 6f));
            CreateCorridor(corridors.transform, "Path_WestChicane", new Vector3(20f, 0.02f, 54f), new Vector3(6f, 0.04f, 18f));
            CreateCorridor(corridors.transform, "Path_WestToCore", new Vector3(31f, 0.02f, 48f), new Vector3(18f, 0.04f, 6f));

            // Tuyến từ Lõi sang Điều Hành Đông và Cổng Đông (Z=35)
            CreateCorridor(corridors.transform, "Path_CoreToEast", new Vector3(68f, 0.02f, 50f), new Vector3(16f, 0.04f, 6f));
            CreateCorridor(corridors.transform, "Path_EastChicane", new Vector3(72f, 0.02f, 40f), new Vector3(6f, 0.04f, 16f));
            CreateCorridor(corridors.transform, "Path_EastToGate", new Vector3(88f, 0.02f, 35f), new Vector3(24f, 0.04f, 6f));

            // Tuyến trục phụ Bắc - Nam uốn quanh bãi ống dẫn
            CreateCorridor(corridors.transform, "Path_NorthSpine", new Vector3(50f, 0.02f, 68f), new Vector3(6f, 0.04f, 16f));
            CreateCorridor(corridors.transform, "Path_SouthSpine", new Vector3(50f, 0.02f, 32f), new Vector3(6f, 0.04f, 16f));

            // 8. 6 MÁY PHÁT ĐIỆN PHÂN BỔ ĐA TẦNG
            GameObject genRoot = new GameObject("Generators");
            genRoot.transform.SetParent(root.transform);
            CreateGeneratorNode(genRoot.transform, "GEN_1_BioCore", new Vector3(50f, 0.8f, 50f), 1);         // Giữa buồng mẫu lõi
            CreateGeneratorNode(genRoot.transform, "GEN_2_MutationLab", new Vector3(20f, 0.8f, 75f), 2);       // Trong Lab Đột Biến Tây Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_3_CoolingTower", new Vector3(82f, 0.8f, 80f), 3);      // Trong Tháp Làm Mát Đông Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_4_PipeMazeYard", new Vector3(50f, 0.8f, 82f), 4);      // Ngoài mê cung ống dẫn Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_5_ChemicalDepot", new Vector3(18f, 0.8f, 15f), 5);     // Trong Kho Hóa Chất Tây Nam
            CreateGeneratorNode(genRoot.transform, "GEN_6_HeavyTransformer", new Vector3(84f, 0.8f, 18f), 6);  // Trong Trạm Biến Áp Đông Nam

            // 9. 2 CỔNG THOÁT SO LE
            GameObject gatesRoot = new GameObject("Exit_Gates");
            gatesRoot.transform.SetParent(root.transform);
            CreateGateNode(gatesRoot.transform, "Gate_WestGate", new Vector3(0f, 2.5f, 60f), "WEST EXIT GATE");
            CreateGateNode(gatesRoot.transform, "Gate_EastGate", new Vector3(100f, 2.5f, 35f), "EAST EXIT GATE");

            // 10. Tỷ lệ phóng to 2x (Scale 2x)
            root.transform.localScale = new Vector3(2f, 2f, 2f);

            // 11. SPAWN POINTS BẤT ĐỐI XỨNG
            SetupOrganicBioSpawns();

            // 12. Auto-Bake NavMesh
            NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
            surface.BuildNavMesh();

            Debug.Log("<color=#50E3C2>[OUTBREAK] Đã sinh xong Map 2 Viện Nghiên Cứu Lõi Sinh Học Hữu Cơ (Buồng lõi tròn, cánh phòng so le, zíc-zắc công nghiệp, Scale 2x 200m x 200m) và Bake NavMesh thành công!</color>");
            Selection.activeGameObject = root;
        }

        // ══════════════════════════════════════════════════════════════════════════
        // ── HELPER BUILDERS (ORGANIC LEVEL DESIGN ELEMENTS) ──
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

            // Tọa độ spawn so le bất đối xứng (nhân tỷ lệ 2x tương ứng)
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_1", PlayerRole.Survivor, new Vector3(24f, 0.5f, 164f)); // Gần Shack Tây Bắc
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_2", PlayerRole.Survivor, new Vector3(156f, 0.5f, 156f)); // Gần Viện Di Truyền Đông Bắc
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_3", PlayerRole.Survivor, new Vector3(36f, 0.5f, 36f));  // Gần Buồng Áp Lực Âm Tây Nam
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_4", PlayerRole.Survivor, new Vector3(164f, 0.5f, 50f)); // Gần Trạm Biến Áp Đông Nam
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Infected_Main", PlayerRole.Infected, new Vector3(90f, 0.5f, 90f)); // Xuất phát trong Sảnh Bệnh Viện
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_DCA_Command", PlayerRole.DCA, new Vector3(130f, 0.5f, 40f));    // Trạm quan sát Nam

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

            // Tọa độ spawn so le bất đối xứng (nhân tỷ lệ 2x tương ứng)
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_1", PlayerRole.Survivor, new Vector3(40f, 0.5f, 150f)); // Tây Bắc Lab Đột Biến
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_2", PlayerRole.Survivor, new Vector3(164f, 0.5f, 160f)); // Đông Bắc Tháp Làm Mát
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_3", PlayerRole.Survivor, new Vector3(36f, 0.5f, 30f));  // Tây Nam Kho Hóa Chất
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_4", PlayerRole.Survivor, new Vector3(168f, 0.5f, 36f)); // Đông Nam Trạm Biến Áp
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Infected_Main", PlayerRole.Infected, new Vector3(100f, 0.5f, 100f)); // Lõi nuôi cấy trung tâm
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_DCA_Command", PlayerRole.DCA, new Vector3(100f, 0.5f, 50f));    // Hành lang quan sát Nam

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
