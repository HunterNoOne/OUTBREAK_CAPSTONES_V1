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
    /// Professional Identity V-style Asymmetrical Level Generator for OUTBREAK (100m x 100m Organic Layout, Main Facility Complex, Kiting Shacks, Pallet Ruins & NavMesh Auto-Bake).
    /// </summary>
    public static class ProceduralMapGenerator
    {
        [MenuItem("OUTBREAK/1. Create Dedicated Scene for Map 1 (Map1_MedicalFacility.unity)", false, 1)]
        public static void CreateAndBuildSceneMap1()
        {
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildIdentityVMap1();
            
            string sceneDir = "Assets/Scenes";
            if (!AssetDatabase.IsValidFolder(sceneDir))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }
            
            string scenePath = "Assets/Scenes/Map1_MedicalFacility.unity";
            EditorSceneManager.SaveScene(newScene, scenePath);
            AddSceneToBuildSettings(scenePath);
            Debug.Log($"<color=#50E3C2>[OUTBREAK] Đã tạo Scene Map 1 (Chuẩn Identity V 100m x 100m, Tòa nhà chính đa gian, Nhà nhỏ Shack, Cụm phế tích Kiting) tại '{scenePath}'!</color>");
        }

        [MenuItem("OUTBREAK/2. Create Dedicated Scene for Map 2 (Map2_BioResearch.unity)", false, 2)]
        public static void CreateAndBuildSceneMap2()
        {
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildIdentityVMap2();

            string scenePath = "Assets/Scenes/Map2_BioResearch.unity";
            EditorSceneManager.SaveScene(newScene, scenePath);
            AddSceneToBuildSettings(scenePath);
            Debug.Log($"<color=#50E3C2>[OUTBREAK] Đã tạo Scene Map 2 (Chuẩn Identity V 100m x 100m, Viện nghiên cứu lõi sinh học, Mê cung ống dẫn hóa chất, Tháp làm mát) tại '{scenePath}'!</color>");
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
        // ── MAP 1: BỆNH VIỆN CÁCH LY TRUNG TÂM (SACRED QUARANTINE HOSPITAL - 100x100m) ──
        // ══════════════════════════════════════════════════════════════════════════
        [MenuItem("OUTBREAK/Procedural Generator/1. Build Identity V Map 1 (Quarantine Hospital)", false, 10)]
        public static void BuildIdentityVMap1()
        {
            GameObject root = new GameObject("[MAP_1] Sacred_Quarantine_Hospital");
            Undo.RegisterCreatedObjectUndo(root, "Build Identity V Map 1");

            // 1. Sàn bản đồ chuẩn Identity V (100m x 100m = 10,000 m²)
            CreatePlane("Ground_Courtyard", new Vector3(50f, 0f, 50f), new Vector3(10f, 1f, 10f), ColorHex("#1A202C"), root.transform);

            // 2. TƯỜNG BIÊN BAO QUANH KHUÔN VIÊN (Cao 5m)
            GameObject boundaryRoot = new GameObject("Boundary_Perimeter_Walls");
            boundaryRoot.transform.SetParent(root.transform);
            CreateWallSegment("Bound_West", new Vector3(0f, 2.5f, 50f), new Vector3(0.8f, 5f, 100f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_East", new Vector3(100f, 2.5f, 50f), new Vector3(0.8f, 5f, 100f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Bắc (Chừa Cổng Đông Bắc tại X = 80..88m)
            CreateWallSegment("Bound_North_L", new Vector3(40f, 2.5f, 100f), new Vector3(80f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_North_R", new Vector3(94f, 2.5f, 100f), new Vector3(12f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Nam (Chừa Cổng Tây Nam tại X = 12..20m)
            CreateWallSegment("Bound_South_L", new Vector3(6f, 2.5f, 0f), new Vector3(12f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_South_R", new Vector3(60f, 2.5f, 0f), new Vector3(80f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);

            // 3. ZONE A: TÒA NHÀ BỆNH VIỆN TRUNG TÂM (Main Hospital Complex 36m x 28m)
            GameObject hospitalComplex = new GameObject("Zone_A_MainHospitalComplex");
            hospitalComplex.transform.SetParent(root.transform);
            // Sảnh Chính
            CreateHollowRoom(hospitalComplex.transform, "Room_MainLobby", new Vector3(40f, 0f, 40f), 18f, 16f, 4f, DoorwaySide.South, DoorwaySide.East, ColorHex("#DD6B20"));
            // Khu Buồng Cách Ly ICU
            CreateHollowRoom(hospitalComplex.transform, "Room_ICU_Isolation", new Vector3(40f, 0f, 58f), 18f, 16f, 4f, DoorwaySide.North, DoorwaySide.West, ColorHex("#ED8936"));
            // Phòng Phẫu Thuật & Xét Nghiệm
            CreateHollowRoom(hospitalComplex.transform, "Room_Surgery_Lab", new Vector3(60f, 0f, 40f), 18f, 16f, 4f, DoorwaySide.West, DoorwaySide.South, ColorHex("#DD6B20"));
            // Phòng Máy Chủ & Hồ Sơ Y Tế
            CreateHollowRoom(hospitalComplex.transform, "Room_Server_Records", new Vector3(60f, 0f, 58f), 18f, 16f, 4f, DoorwaySide.North, DoorwaySide.East, ColorHex("#ED8936"));

            // 4. ZONE B: CĂN NHÀ NHỎ KITING QUỐC DÂN (Classic Kiting Shack ở góc Tây Bắc)
            GameObject kitingShack = new GameObject("Zone_B_KitingShack");
            kitingShack.transform.SetParent(root.transform);
            CreateHollowRoom(kitingShack.transform, "Room_KitingShack", new Vector3(18f, 0f, 82f), 14f, 12f, 3.5f, DoorwaySide.East, DoorwaySide.South, ColorHex("#D69E2E"));

            // 5. ZONE C: TRẠM BIẾN ÁP & KHO ĐIỆN (Power Substation ở góc Đông Bắc)
            GameObject substationZone = new GameObject("Zone_C_PowerSubstation");
            substationZone.transform.SetParent(root.transform);
            CreateHollowRoom(substationZone.transform, "Room_PowerSubstation", new Vector3(82f, 0f, 82f), 16f, 14f, 3.5f, DoorwaySide.West, DoorwaySide.South, ColorHex("#A0AEC0"));

            // 6. ZONE D: BỐT GÁC DCA & TRẠM KHỬ TRÙNG (Decontamination Post ở góc Đông Nam)
            GameObject dcaPost = new GameObject("Zone_D_DeconGuardPost");
            dcaPost.transform.SetParent(root.transform);
            CreateHollowRoom(dcaPost.transform, "Room_DeconPost", new Vector3(82f, 0f, 20f), 16f, 14f, 3.5f, DoorwaySide.North, DoorwaySide.West, ColorHex("#DD6B20"));

            // 7. ZONE E: KHU PHẾ TÍCH & BÃI XE CẤP CỨU (Outdoor Ruins & Ambulance Looping Yard)
            GameObject ruinsYard = new GameObject("Zone_E_AmbulanceRuinsYard");
            ruinsYard.transform.SetParent(root.transform);
            // Các cụm tường phế tích chữ L kiting ngoài trời
            CreateLRuin(ruinsYard.transform, "Ruin_L_West", new Vector3(18f, 0f, 48f), 12f, 8f, ColorHex("#4A5568"));
            CreateLRuin(ruinsYard.transform, "Ruin_L_South", new Vector3(22f, 0f, 22f), 14f, 10f, ColorHex("#4A5568"));
            CreateLRuin(ruinsYard.transform, "Ruin_L_East", new Vector3(80f, 0f, 50f), 10f, 10f, ColorHex("#4A5568"));
            // Các chướng ngại vật thùng pallet kiting
            CreateObstacleCrate(ruinsYard.transform, "Ambulance_Debris_1", new Vector3(16f, 1f, 55f), new Vector3(3f, 2f, 6f));
            CreateObstacleCrate(ruinsYard.transform, "Ambulance_Debris_2", new Vector3(26f, 1f, 28f), new Vector3(6f, 2f, 3f));
            CreateObstacleCrate(ruinsYard.transform, "Container_Block_East", new Vector3(75f, 1.5f, 50f), new Vector3(3f, 3f, 7f));

            // 8. ĐƯỜNG MÒN NỐI CÁC KHU VỰC (Main Courtyard Pathways)
            GameObject pathsRoot = new GameObject("Courtyard_Pathways");
            pathsRoot.transform.SetParent(root.transform);
            CreateCorridor(pathsRoot.transform, "Path_NorthGate", new Vector3(84f, 0.02f, 92f), new Vector3(6f, 0.04f, 16f)); // Dẫn ra Cổng Bắc
            CreateCorridor(pathsRoot.transform, "Path_SouthGate", new Vector3(16f, 0.02f, 8f), new Vector3(6f, 0.04f, 16f));  // Dẫn ra Cổng Nam
            CreateCorridor(pathsRoot.transform, "Path_MainSpine", new Vector3(50f, 0.02f, 50f), new Vector3(6f, 0.04f, 80f));
            CreateCorridor(pathsRoot.transform, "Path_Crossway", new Vector3(50f, 0.02f, 50f), new Vector3(80f, 0.04f, 6f));

            // 9. 6 MÁY PHÁT ĐIỆN PHÂN BỔ TỰ NHIÊN (Natural Generator Distribution)
            GameObject genRoot = new GameObject("Generators");
            genRoot.transform.SetParent(root.transform);
            CreateGeneratorNode(genRoot.transform, "GEN_1_MainLobby", new Vector3(40f, 0.8f, 40f), 1);       // Tòa nhà chính (Nam)
            CreateGeneratorNode(genRoot.transform, "GEN_2_SurgeryLab", new Vector3(60f, 0.8f, 40f), 2);      // Tòa nhà chính (Đông)
            CreateGeneratorNode(genRoot.transform, "GEN_3_KitingShack", new Vector3(18f, 0.8f, 82f), 3);     // Căn nhà nhỏ Kiting Shack
            CreateGeneratorNode(genRoot.transform, "GEN_4_PowerSubstation", new Vector3(82f, 0.8f, 82f), 4); // Trạm biến áp Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_5_WestRuins", new Vector3(18f, 0.8f, 48f), 5);       // Bãi phế tích Tây
            CreateGeneratorNode(genRoot.transform, "GEN_6_DeconPost", new Vector3(82f, 0.8f, 20f), 6);       // Trạm khử trùng Đông Nam

            // 10. 2 CỔNG THOÁT HIỂM ĐỐI XỨNG GÓC (North-East & South-West Exit Gates)
            GameObject gatesRoot = new GameObject("Exit_Gates");
            gatesRoot.transform.SetParent(root.transform);
            CreateGateNode(gatesRoot.transform, "Gate_NorthEastGate", new Vector3(84f, 2.5f, 100f), "NORTH-EAST GATE");
            CreateGateNode(gatesRoot.transform, "Gate_SouthWestGate", new Vector3(16f, 2.5f, 0f), "SOUTH-WEST GATE");

            // 11. HỆ THỐNG SPAWN POINTS TỰ NHIÊN
            SetupOrganicSpawnPoints();

            // 12. Auto-Bake NavMesh cho toàn bộ khuôn viên 100m x 100m
            NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
            surface.BuildNavMesh();

            Debug.Log("<color=#50E3C2>[OUTBREAK] Đã tạo xong Map 1 chuẩn Identity V (100m x 100m): Tòa nhà trung tâm, Shack Kiting, Phế tích ngoài trời và ĐÃ BAKE NAVMESH!</color>");
            Selection.activeGameObject = root;
        }

        // ══════════════════════════════════════════════════════════════════════════
        // ── MAP 2: VIỆN NGHIÊN CỨU & MÊ CUNG SINH HỌC (BIO-RESEARCH DOME - 100x100m) ──
        // ══════════════════════════════════════════════════════════════════════════
        [MenuItem("OUTBREAK/Procedural Generator/2. Build Identity V Map 2 (Bio-Research Dome)", false, 20)]
        public static void BuildIdentityVMap2()
        {
            GameObject root = new GameObject("[MAP_2] Bio_Research_Containment_Dome");
            Undo.RegisterCreatedObjectUndo(root, "Build Identity V Map 2");

            // 1. Sàn bản đồ mở rộng (100m x 100m)
            CreatePlane("Ground_Complex", new Vector3(50f, 0f, 50f), new Vector3(10f, 1f, 10f), ColorHex("#1A202C"), root.transform);

            // 2. TƯỜNG BIÊN CHẶN MAP (Chừa Cổng Tây tại Z = 46..54m và Cổng Đông tại Z = 46..54m)
            GameObject boundaryRoot = new GameObject("Boundary_Perimeter_Walls");
            boundaryRoot.transform.SetParent(root.transform);
            CreateWallSegment("Bound_North", new Vector3(50f, 2.5f, 100f), new Vector3(100f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_South", new Vector3(50f, 2.5f, 0f), new Vector3(100f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Tây
            CreateWallSegment("Bound_West_Bot", new Vector3(0f, 2.5f, 23f), new Vector3(0.8f, 5f, 46f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_West_Top", new Vector3(0f, 2.5f, 77f), new Vector3(0.8f, 5f, 46f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Đông
            CreateWallSegment("Bound_East_Bot", new Vector3(100f, 2.5f, 23f), new Vector3(0.8f, 5f, 46f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_East_Top", new Vector3(100f, 2.5f, 77f), new Vector3(0.8f, 5f, 46f), ColorHex("#2D3748"), boundaryRoot.transform);

            // 3. ZONE A: VIỆN NGHIÊN CỨU LÕI TRUNG TÂM (Central Containment Complex 36m x 30m)
            GameObject bioComplex = new GameObject("Zone_A_CentralContainmentComplex");
            bioComplex.transform.SetParent(root.transform);
            // Buồng Chứa Mẫu Vật Lõi (Specimen Core)
            CreateHollowRoom(bioComplex.transform, "Room_Specimen_Core", new Vector3(40f, 0f, 40f), 18f, 18f, 4.5f, DoorwaySide.West, DoorwaySide.North, ColorHex("#D69E2E"));
            // Phòng Thí Nghiệm Đột Biến Alpha
            CreateHollowRoom(bioComplex.transform, "Room_BioLab_Alpha", new Vector3(40f, 0f, 60f), 18f, 18f, 4.5f, DoorwaySide.East, DoorwaySide.South, ColorHex("#ED8936"));
            // Phòng Điều Khiển Phản Ứng (Reactor Control)
            CreateHollowRoom(bioComplex.transform, "Room_Reactor_Control", new Vector3(60f, 0f, 40f), 18f, 18f, 4.5f, DoorwaySide.North, DoorwaySide.South, ColorHex("#A0AEC0"));
            // Buồng Tắm Khử Trùng Áp Suất (Decon Airlock)
            CreateHollowRoom(bioComplex.transform, "Room_Decon_Airlock", new Vector3(60f, 0f, 60f), 18f, 18f, 4.5f, DoorwaySide.West, DoorwaySide.East, ColorHex("#D69E2E"));

            // 4. ZONE B: NHÀ BIẾN ÁP KITING (Transformer Shack ở Tây Nam)
            GameObject transShack = new GameObject("Zone_B_TransformerShack");
            transShack.transform.SetParent(root.transform);
            CreateHollowRoom(transShack.transform, "Room_TransformerShack", new Vector3(18f, 0f, 18f), 14f, 12f, 3.5f, DoorwaySide.North, DoorwaySide.East, ColorHex("#ED8936"));

            // 5. ZONE C: THÁP LÀM MÁT KHẨN CẤP (Coolant Tower ở Đông Bắc)
            GameObject coolantZone = new GameObject("Zone_C_CoolantTower");
            coolantZone.transform.SetParent(root.transform);
            CreateHollowRoom(coolantZone.transform, "Room_CoolantTower", new Vector3(82f, 0f, 82f), 18f, 16f, 4f, DoorwaySide.South, DoorwaySide.West, ColorHex("#D69E2E"));

            // 6. ZONE D: HẦM MẪU VẬT & TRẠM GÁC (Specimen Vault ở Đông Nam)
            GameObject vaultZone = new GameObject("Zone_D_SpecimenVault");
            vaultZone.transform.SetParent(root.transform);
            CreateHollowRoom(vaultZone.transform, "Room_SpecimenVault", new Vector3(82f, 0f, 18f), 16f, 14f, 3.5f, DoorwaySide.North, DoorwaySide.West, ColorHex("#ED8936"));

            // 7. ZONE E: MÊ CUNG ỐNG DẪN & BÃI HÓA CHẤT (Pipe Maze & Chemical Ruins ở Tây Bắc)
            GameObject pipeMaze = new GameObject("Zone_E_ChemicalPipeMaze");
            pipeMaze.transform.SetParent(root.transform);
            CreateLRuin(pipeMaze.transform, "Chemical_Wall_L1", new Vector3(20f, 0f, 75f), 14f, 10f, ColorHex("#4A5568"));
            CreateLRuin(pipeMaze.transform, "Chemical_Wall_L2", new Vector3(24f, 0f, 52f), 12f, 8f, ColorHex("#4A5568"));
            CreateObstacleCrate(pipeMaze.transform, "Chemical_Tank_1", new Vector3(18f, 1.5f, 65f), new Vector3(4f, 3f, 4f));
            CreateObstacleCrate(pipeMaze.transform, "Chemical_Tank_2", new Vector3(75f, 1.5f, 50f), new Vector3(4f, 3f, 4f));

            // 8. ĐƯỜNG NỐI XUYÊN TÂM 2 CỔNG (Central Crossway)
            GameObject corridorsRoot = new GameObject("Corridors");
            corridorsRoot.transform.SetParent(root.transform);
            CreateCorridor(corridorsRoot.transform, "Corridor_MainCrossway", new Vector3(50f, 0.02f, 50f), new Vector3(100f, 0.04f, 6f)); // Nối thẳng Cổng Tây sang Cổng Đông
            CreateCorridor(corridorsRoot.transform, "Corridor_WestSpine", new Vector3(28f, 0.02f, 50f), new Vector3(6f, 0.04f, 80f));
            CreateCorridor(corridorsRoot.transform, "Corridor_EastSpine", new Vector3(72f, 0.02f, 50f), new Vector3(6f, 0.04f, 80f));

            // 9. 6 MÁY PHÁT ĐIỆN PHÂN BỔ HỢP LÝ
            GameObject genRoot = new GameObject("Generators");
            genRoot.transform.SetParent(root.transform);
            CreateGeneratorNode(genRoot.transform, "GEN_1_SpecimenCore", new Vector3(40f, 0.8f, 40f), 1);     // Viện trung tâm
            CreateGeneratorNode(genRoot.transform, "GEN_2_BioLabAlpha", new Vector3(40f, 0.8f, 60f), 2);      // Viện trung tâm (Đột biến)
            CreateGeneratorNode(genRoot.transform, "GEN_3_TransformerShack", new Vector3(18f, 0.8f, 18f), 3); // Nhà biến áp Shack
            CreateGeneratorNode(genRoot.transform, "GEN_4_CoolantTower", new Vector3(82f, 0.8f, 82f), 4);     // Tháp làm mát
            CreateGeneratorNode(genRoot.transform, "GEN_5_ChemicalMaze", new Vector3(20f, 0.8f, 75f), 5);     // Mê cung hóa chất
            CreateGeneratorNode(genRoot.transform, "GEN_6_SpecimenVault", new Vector3(82f, 0.8f, 18f), 6);    // Hầm mẫu vật

            // 10. 2 CỬA THOÁT (Tây & Đông)
            GameObject gatesRoot = new GameObject("Exit_Gates");
            gatesRoot.transform.SetParent(root.transform);
            CreateGateNode(gatesRoot.transform, "Gate_WestGate", new Vector3(0f, 2.5f, 50f), "WEST GATE");
            CreateGateNode(gatesRoot.transform, "Gate_EastGate", new Vector3(100f, 2.5f, 50f), "EAST GATE");

            // 11. HỆ THỐNG SPAWN POINTS TỰ NHIÊN
            SetupOrganicSpawnPoints();

            // 12. Auto-Bake NavMesh
            NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
            surface.BuildNavMesh();

            Debug.Log("<color=#50E3C2>[OUTBREAK] Đã tạo xong Map 2 chuẩn Identity V (100m x 100m): Lõi sinh học, Tháp làm mát, Mê cung hóa chất và ĐÃ BAKE NAVMESH!</color>");
            Selection.activeGameObject = root;
        }

        // ── CORE ROOM & RUIN BUILDERS ──
        private static void CreateHollowRoom(Transform parent, string name, Vector3 center, float widthX, float lengthZ, float heightY, DoorwaySide doorSide, DoorwaySide windowSide, Color roomColor)
        {
            GameObject room = new GameObject(name);
            room.transform.SetParent(parent);

            float halfX = widthX / 2f;
            float halfZ = lengthZ / 2f;
            float wallThickness = 0.4f;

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

        private static void CreateLRuin(Transform parent, string name, Vector3 cornerPos, float lenX, float lenZ, Color color)
        {
            GameObject ruin = new GameObject(name);
            ruin.transform.SetParent(parent);
            ruin.transform.position = cornerPos;

            // Nhánh 1 theo trục X
            CreateWallSegment("Wall_Arm_X", new Vector3(cornerPos.x + lenX / 2f, 1.75f, cornerPos.z), new Vector3(lenX, 3.5f, 0.4f), color, ruin.transform);
            // Nhánh 2 theo trục Z
            CreateWallSegment("Wall_Arm_Z", new Vector3(cornerPos.x, 1.75f, cornerPos.z + lenZ / 2f), new Vector3(0.4f, 3.5f, lenZ), color, ruin.transform);

            // Bệ cửa sổ kiting trên nhánh Z (Window Vault)
            Vector3 sillPos = new Vector3(cornerPos.x, 0.4f, cornerPos.z + lenZ / 2f);
            GameObject sill = CreateWallSegment("VaultSill_L", sillPos, new Vector3(0.6f, 0.8f, 2.5f), ColorHex("#ECC94B"), ruin.transform);
            sill.tag = "Interactable";
        }

        private static void CreateObstacleCrate(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            GameObject crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = name;
            crate.transform.SetParent(parent);
            crate.transform.position = pos;
            crate.transform.localScale = size;
            SetColor(crate, ColorHex("#4A5568"), "Obstacle_Crate");
        }

        private static void BuildRoomWallSide(Transform parent, string wallName, Vector3 midPos, float length, float height, float thickness, bool isHorizontalX, bool hasDoor, bool hasWindow, Color color)
        {
            if (hasDoor)
            {
                float doorWidth = 3.2f;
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
                float winWidth = 2.8f;
                float segLen = Mathf.Max(0.5f, (length - winWidth) / 2f);
                float offset = (winWidth + segLen) / 2f;

                Vector3 pos1 = isHorizontalX ? new Vector3(midPos.x - offset, height / 2f, midPos.z) : new Vector3(midPos.x, height / 2f, midPos.z - offset);
                Vector3 pos2 = isHorizontalX ? new Vector3(midPos.x + offset, height / 2f, midPos.z) : new Vector3(midPos.x, height / 2f, midPos.z + offset);
                Vector3 scale = isHorizontalX ? new Vector3(segLen, height, thickness) : new Vector3(thickness, height, segLen);

                CreateWallSegment(wallName + "_Left", pos1, scale, color, parent);
                CreateWallSegment(wallName + "_Right", pos2, scale, color, parent);

                Vector3 sillPos = new Vector3(midPos.x, 0.4f, midPos.z);
                Vector3 sillScale = isHorizontalX ? new Vector3(winWidth, 0.8f, thickness) : new Vector3(thickness, 0.8f, winWidth);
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
            SetColor(corridor, ColorHex("#3182CE"), "Corridor_Blue");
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
            genBody.transform.localScale = new Vector3(2.2f, 1.2f, 2.2f);
            SetColor(genBody, ColorHex("#ECC94B"), "Generator_Yellow");

            GameObject lightTop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lightTop.name = "WarningLight_Red";
            lightTop.transform.SetParent(genRoot.transform);
            lightTop.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            lightTop.transform.localScale = new Vector3(0.7f, 0.7f, 0.7f);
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
            gate.transform.localScale = new Vector3(5f, 5f, 6f);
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

        private static void SetupOrganicSpawnPoints()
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

            // Xóa spawn points cũ nếu có
            for (int i = spawnContainer.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(spawnContainer.transform.GetChild(i).gameObject);
            }

            // 4 Điểm xuất phát Survivor tại 4 góc rìa bản đồ
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_1", PlayerRole.Survivor, new Vector3(12f, 0.5f, 15f));
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_2", PlayerRole.Survivor, new Vector3(88f, 0.5f, 15f));
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_3", PlayerRole.Survivor, new Vector3(15f, 0.5f, 85f));
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_4", PlayerRole.Survivor, new Vector3(85f, 0.5f, 85f));

            // Điểm xuất phát Infected tại khu trung tâm săn đuổi
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Infected_Main", PlayerRole.Infected, new Vector3(50f, 0.5f, 50f));

            // Điểm quan sát chỉ huy DCA
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_DCA_Command", PlayerRole.DCA, new Vector3(50f, 0.5f, 20f));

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
