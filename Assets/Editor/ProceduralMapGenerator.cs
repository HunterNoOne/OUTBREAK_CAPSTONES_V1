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
    /// AAA Full-Density Asymmetrical Map Generator for OUTBREAK (100m x 100m Fully Paved Complex, 9-10 Interconnected Facility Wings, Full Corridor Grid, Rich Kiting Vaults & NavMesh Auto-Bake).
    /// </summary>
    public static class ProceduralMapGenerator
    {
        [MenuItem("OUTBREAK/1. Create Dedicated Scene for Map 1 (Map1_MedicalFacility.unity)", false, 1)]
        public static void CreateAndBuildSceneMap1()
        {
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildDenseMap1();
            
            string sceneDir = "Assets/Scenes";
            if (!AssetDatabase.IsValidFolder(sceneDir))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }
            
            string scenePath = "Assets/Scenes/Map1_MedicalFacility.unity";
            EditorSceneManager.SaveScene(newScene, scenePath);
            AddSceneToBuildSettings(scenePath);
            Debug.Log($"<color=#50E3C2>[OUTBREAK] Đã tạo Scene Map 1 (Quy mô 100m x 100m dày đặc 9 phòng lớn, mạng lưới hành lang hoàn chỉnh + Auto-Bake) tại '{scenePath}'!</color>");
        }

        [MenuItem("OUTBREAK/2. Create Dedicated Scene for Map 2 (Map2_BioResearch.unity)", false, 2)]
        public static void CreateAndBuildSceneMap2()
        {
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildDenseMap2();

            string scenePath = "Assets/Scenes/Map2_BioResearch.unity";
            EditorSceneManager.SaveScene(newScene, scenePath);
            AddSceneToBuildSettings(scenePath);
            Debug.Log($"<color=#50E3C2>[OUTBREAK] Đã tạo Scene Map 2 (Quy mô 100m x 100m dày đặc 9 khu nghiên cứu, mạng lưới hành lang chữ H phủ kín + Auto-Bake) tại '{scenePath}'!</color>");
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
        // ── MAP 1: BỆNH VIỆN CÁCH LY TOÀN DIỆN (FULL-SCALE QUARANTINE HOSPITAL - 100x100m) ──
        // ══════════════════════════════════════════════════════════════════════════
        [MenuItem("OUTBREAK/Procedural Generator/1. Build Full-Density Map 1 (Quarantine Hospital)", false, 10)]
        public static void BuildDenseMap1()
        {
            GameObject root = new GameObject("[MAP_1] Sacred_Quarantine_Hospital");
            Undo.RegisterCreatedObjectUndo(root, "Build Dense Map 1");

            // 1. Sàn bản đồ tổng (100m x 100m)
            CreatePlane("Ground_Hospital", new Vector3(50f, 0f, 50f), new Vector3(10f, 1f, 10f), ColorHex("#1A202C"), root.transform);

            // 2. TƯỜNG BIÊN BAO QUANH KHUÔN VIÊN (Cao 5m)
            GameObject boundaryRoot = new GameObject("Boundary_Perimeter_Walls");
            boundaryRoot.transform.SetParent(root.transform);
            CreateWallSegment("Bound_West", new Vector3(0f, 2.5f, 50f), new Vector3(0.8f, 5f, 100f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_East", new Vector3(100f, 2.5f, 50f), new Vector3(0.8f, 5f, 100f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Bắc (Chừa Cổng Chính Bắc tại X = 47..53m)
            CreateWallSegment("Bound_North_L", new Vector3(23.5f, 2.5f, 100f), new Vector3(47f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_North_R", new Vector3(76.5f, 2.5f, 100f), new Vector3(47f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Nam (Chừa Cổng Phụ Nam tại X = 47..53m)
            CreateWallSegment("Bound_South_L", new Vector3(23.5f, 2.5f, 0f), new Vector3(47f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_South_R", new Vector3(76.5f, 2.5f, 0f), new Vector3(47f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);

            // 3. CÁC KHU PHÒNG CHỨC NĂNG DÀY ĐẶC (9 TÒA PHÒNG LỚN PHỦ KÍN MAP)
            GameObject roomsRoot = new GameObject("Hospital_Wings");
            roomsRoot.transform.SetParent(root.transform);

            // ── KHU BẮC (Z = 75..95) ──
            CreateHollowRoom(roomsRoot.transform, "Room_Office_Director", new Vector3(18f, 0f, 85f), 24f, 20f, 3.8f, DoorwaySide.East, DoorwaySide.South, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_Lab_Genetics", new Vector3(50f, 0f, 85f), 24f, 20f, 3.8f, DoorwaySide.South, DoorwaySide.East, ColorHex("#DD6B20"));
            CreateHollowRoom(roomsRoot.transform, "Room_Power_Substation", new Vector3(82f, 0f, 85f), 24f, 20f, 3.8f, DoorwaySide.West, DoorwaySide.South, ColorHex("#A0AEC0"));

            // ── KHU TRUNG TÂM (Z = 42..68) ──
            CreateHollowRoom(roomsRoot.transform, "Room_ICU_Ward_A", new Vector3(18f, 0f, 55f), 24f, 24f, 4.0f, DoorwaySide.East, DoorwaySide.North, ColorHex("#DD6B20"));
            CreateHollowRoom(roomsRoot.transform, "Room_Surgery_Operation", new Vector3(50f, 0f, 55f), 24f, 24f, 4.0f, DoorwaySide.North, DoorwaySide.South, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_Emergency_Trauma", new Vector3(82f, 0f, 55f), 24f, 24f, 4.0f, DoorwaySide.West, DoorwaySide.South, ColorHex("#DD6B20"));

            // ── KHU NAM (Z = 12..32) ──
            CreateHollowRoom(roomsRoot.transform, "Room_NegativePressure_Isolation", new Vector3(18f, 0f, 22f), 24f, 20f, 3.8f, DoorwaySide.East, DoorwaySide.North, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_Main_Lobby_Reception", new Vector3(50f, 0f, 22f), 24f, 20f, 3.8f, DoorwaySide.North, DoorwaySide.South, ColorHex("#DD6B20"));
            CreateHollowRoom(roomsRoot.transform, "Room_Decon_Supply_Depot", new Vector3(82f, 0f, 22f), 24f, 20f, 3.8f, DoorwaySide.West, DoorwaySide.North, ColorHex("#ED8936"));

            // 4. HỆ THỐNG HÀNH LANG LƯỚI NỐI LIỀN THÔNG SUỐT (Full Hallway Grid Network)
            GameObject corridorsRoot = new GameObject("Hallways_Grid");
            corridorsRoot.transform.SetParent(root.transform);
            // 2 Trục dọc chính (X = 33m & X = 67m)
            CreateCorridor(corridorsRoot.transform, "Hallway_WestSpine", new Vector3(33f, 0.02f, 50f), new Vector3(5f, 0.04f, 92f));
            CreateCorridor(corridorsRoot.transform, "Hallway_EastSpine", new Vector3(67f, 0.02f, 50f), new Vector3(5f, 0.04f, 92f));
            // 2 Trục ngang chính (Z = 37m & Z = 71m)
            CreateCorridor(corridorsRoot.transform, "Hallway_SouthCross", new Vector3(50f, 0.02f, 37f), new Vector3(92f, 0.04f, 5f));
            CreateCorridor(corridorsRoot.transform, "Hallway_NorthCross", new Vector3(50f, 0.02f, 71f), new Vector3(92f, 0.04f, 5f));
            // 2 Lối thoát nối thẳng ra 2 Cổng Bắc & Nam
            CreateCorridor(corridorsRoot.transform, "Hallway_Exit_North", new Vector3(50f, 0.02f, 96.5f), new Vector3(5f, 0.04f, 7f));
            CreateCorridor(corridorsRoot.transform, "Hallway_Exit_South", new Vector3(50f, 0.02f, 3.5f), new Vector3(5f, 0.04f, 7f));

            // 5. CÁC VẬT CẢN KITING & NỘI THẤT NẰM TRÊN LỐI ĐI VÀ PHÒNG (Lopping Props & Pallets)
            GameObject propsRoot = new GameObject("Kiting_Props_And_Debris");
            propsRoot.transform.SetParent(root.transform);
            CreateObstacleCrate(propsRoot.transform, "Stretcher_Bed_1", new Vector3(33f, 0.8f, 55f), new Vector3(2.5f, 1.2f, 4.5f));
            CreateObstacleCrate(propsRoot.transform, "Stretcher_Bed_2", new Vector3(67f, 0.8f, 55f), new Vector3(2.5f, 1.2f, 4.5f));
            CreateObstacleCrate(propsRoot.transform, "Medicine_Crate_1", new Vector3(50f, 1.0f, 37f), new Vector3(3.5f, 1.5f, 2.5f));
            CreateObstacleCrate(propsRoot.transform, "Medicine_Crate_2", new Vector3(50f, 1.0f, 71f), new Vector3(3.5f, 1.5f, 2.5f));

            // 6. 6 MÁY PHÁT ĐIỆN PHÂN BỔ ĐỀU KHẮP CÁC PHÒNG
            GameObject genRoot = new GameObject("Generators");
            genRoot.transform.SetParent(root.transform);
            CreateGeneratorNode(genRoot.transform, "GEN_1_ICU_Ward", new Vector3(18f, 0.8f, 55f), 1);         // Phòng ICU Tây
            CreateGeneratorNode(genRoot.transform, "GEN_2_Emergency", new Vector3(82f, 0.8f, 55f), 2);        // Phòng Cấp Cứu Đông
            CreateGeneratorNode(genRoot.transform, "GEN_3_LabGenetics", new Vector3(50f, 0.8f, 85f), 3);      // Phòng Lab Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_4_Substation", new Vector3(82f, 0.8f, 85f), 4);       // Trạm Điện Đông Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_5_NegPressure", new Vector3(18f, 0.8f, 22f), 5);      // Buồng Áp Lực Âm Tây Nam
            CreateGeneratorNode(genRoot.transform, "GEN_6_SupplyDepot", new Vector3(82f, 0.8f, 22f), 6);      // Kho Dược Đông Nam

            // 7. 2 CỔNG THOÁT HIỂM (Bắc & Nam)
            GameObject gatesRoot = new GameObject("Exit_Gates");
            gatesRoot.transform.SetParent(root.transform);
            CreateGateNode(gatesRoot.transform, "Gate_MainGate_North", new Vector3(50f, 2.5f, 100f), "MAIN NORTH GATE");
            CreateGateNode(gatesRoot.transform, "Gate_SideGate_South", new Vector3(50f, 2.5f, 0f), "SIDE SOUTH GATE");

            // 8. HỆ THỐNG SPAWN POINTS
            SetupOrganicSpawnPoints();

            // 9. Auto-Bake NavMesh
            NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
            surface.BuildNavMesh();

            Debug.Log("<color=#50E3C2>[OUTBREAK] Đã sinh xong Map 1 dày đặc hoàn chỉnh (100m x 100m): 9 Tòa phòng lớn, lưới hành lang phủ kín, vật cản kiting và ĐÃ BAKE NAVMESH!</color>");
            Selection.activeGameObject = root;
        }

        // ══════════════════════════════════════════════════════════════════════════
        // ── MAP 2: VIỆN NGHIÊN CỨU & MÊ CUNG SINH HỌC DÀY ĐẶC (BIO-RESEARCH COMPLEX - 100x100m) ──
        // ══════════════════════════════════════════════════════════════════════════
        [MenuItem("OUTBREAK/Procedural Generator/2. Build Full-Density Map 2 (Bio-Research Complex)", false, 20)]
        public static void BuildDenseMap2()
        {
            GameObject root = new GameObject("[MAP_2] Bio_Research_Containment_Complex");
            Undo.RegisterCreatedObjectUndo(root, "Build Dense Map 2");

            // 1. Sàn bản đồ tổng (100m x 100m)
            CreatePlane("Ground_Complex", new Vector3(50f, 0f, 50f), new Vector3(10f, 1f, 10f), ColorHex("#1A202C"), root.transform);

            // 2. TƯỜNG BIÊN BAO QUANH (Chừa Cửa Tây tại Z = 47..53m và Cửa Đông tại Z = 47..53m)
            GameObject boundaryRoot = new GameObject("Boundary_Perimeter_Walls");
            boundaryRoot.transform.SetParent(root.transform);
            CreateWallSegment("Bound_North", new Vector3(50f, 2.5f, 100f), new Vector3(100f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_South", new Vector3(50f, 2.5f, 0f), new Vector3(100f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Tây
            CreateWallSegment("Bound_West_Bot", new Vector3(0f, 2.5f, 23.5f), new Vector3(0.8f, 5f, 47f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_West_Top", new Vector3(0f, 2.5f, 76.5f), new Vector3(0.8f, 5f, 47f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Đông
            CreateWallSegment("Bound_East_Bot", new Vector3(100f, 2.5f, 23.5f), new Vector3(0.8f, 5f, 47f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_East_Top", new Vector3(100f, 2.5f, 76.5f), new Vector3(0.8f, 5f, 47f), ColorHex("#2D3748"), boundaryRoot.transform);

            // 3. CÁC KHU PHÒNG NGHIÊN CỨU DÀY ĐẶC (9 KHU CHỨC NĂNG PHỦ KÍN)
            GameObject roomsRoot = new GameObject("Research_Wings");
            roomsRoot.transform.SetParent(root.transform);

            // ── KHU BẮC (Z = 75..95) ──
            CreateHollowRoom(roomsRoot.transform, "Room_BioLab_Mutation", new Vector3(18f, 0f, 85f), 24f, 20f, 3.8f, DoorwaySide.East, DoorwaySide.South, ColorHex("#D69E2E"));
            CreateHollowRoom(roomsRoot.transform, "Room_Cryo_Storage", new Vector3(50f, 0f, 85f), 24f, 20f, 3.8f, DoorwaySide.South, DoorwaySide.West, ColorHex("#A0AEC0"));
            CreateHollowRoom(roomsRoot.transform, "Room_Cooling_Reactor_Tower", new Vector3(82f, 0f, 85f), 24f, 20f, 3.8f, DoorwaySide.West, DoorwaySide.South, ColorHex("#D69E2E"));

            // ── KHU TRUNG TÂM (Z = 42..68) ──
            CreateHollowRoom(roomsRoot.transform, "Room_Specimen_Containment_Vault", new Vector3(18f, 0f, 55f), 24f, 24f, 4.0f, DoorwaySide.East, DoorwaySide.North, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_Central_Command_Core", new Vector3(50f, 0f, 55f), 24f, 24f, 4.0f, DoorwaySide.South, DoorwaySide.North, ColorHex("#A0AEC0"));
            CreateHollowRoom(roomsRoot.transform, "Room_Decon_Chamber_HighHazard", new Vector3(82f, 0f, 55f), 24f, 24f, 4.0f, DoorwaySide.West, DoorwaySide.South, ColorHex("#D69E2E"));

            // ── KHU NAM (Z = 12..32) ──
            CreateHollowRoom(roomsRoot.transform, "Room_Chemical_Synthesis", new Vector3(18f, 0f, 22f), 24f, 20f, 3.8f, DoorwaySide.East, DoorwaySide.North, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_Specimen_Archive_Repository", new Vector3(50f, 0f, 22f), 24f, 20f, 3.8f, DoorwaySide.North, DoorwaySide.East, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_Heavy_Transformer_Grid", new Vector3(82f, 0f, 22f), 24f, 20f, 3.8f, DoorwaySide.West, DoorwaySide.North, ColorHex("#A0AEC0"));

            // 4. HỆ THỐNG HÀNH LANG CHỮ H MỞ RỘNG NỐI THÔNG 2 CỔNG
            GameObject corridorsRoot = new GameObject("Hallways_Grid");
            corridorsRoot.transform.SetParent(root.transform);
            // Trục ngang xuyên tâm nối Cổng Tây - Cổng Đông (Z = 50m)
            CreateCorridor(corridorsRoot.transform, "Corridor_MainCrossway", new Vector3(50f, 0.02f, 50f), new Vector3(100f, 0.04f, 5f));
            // 2 Trục ngang phụ (Z = 37m & Z = 71m)
            CreateCorridor(corridorsRoot.transform, "Corridor_SouthCross", new Vector3(50f, 0.02f, 37f), new Vector3(92f, 0.04f, 5f));
            CreateCorridor(corridorsRoot.transform, "Corridor_NorthCross", new Vector3(50f, 0.02f, 71f), new Vector3(92f, 0.04f, 5f));
            // 2 Trục dọc chính (X = 33m & X = 67m)
            CreateCorridor(corridorsRoot.transform, "Corridor_WestSpine", new Vector3(33f, 0.02f, 50f), new Vector3(5f, 0.04f, 92f));
            CreateCorridor(corridorsRoot.transform, "Corridor_EastSpine", new Vector3(67f, 0.02f, 50f), new Vector3(5f, 0.04f, 92f));

            // 5. VẬT CẢN KITING & THÙNG HÓA CHẤT
            GameObject propsRoot = new GameObject("Kiting_Props_And_Canisters");
            propsRoot.transform.SetParent(root.transform);
            CreateObstacleCrate(propsRoot.transform, "Bio_Canister_1", new Vector3(33f, 1.2f, 50f), new Vector3(3.5f, 2.4f, 3.5f));
            CreateObstacleCrate(propsRoot.transform, "Bio_Canister_2", new Vector3(67f, 1.2f, 50f), new Vector3(3.5f, 2.4f, 3.5f));
            CreateObstacleCrate(propsRoot.transform, "Transformer_Block_1", new Vector3(50f, 1.2f, 37f), new Vector3(4.0f, 2.4f, 3.0f));
            CreateObstacleCrate(propsRoot.transform, "Transformer_Block_2", new Vector3(50f, 1.2f, 71f), new Vector3(4.0f, 2.4f, 3.0f));

            // 6. 6 MÁY PHÁT ĐIỆN
            GameObject genRoot = new GameObject("Generators");
            genRoot.transform.SetParent(root.transform);
            CreateGeneratorNode(genRoot.transform, "GEN_1_BioMutation", new Vector3(18f, 0.8f, 85f), 1);       // Lab Đột Biến Tây Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_2_ContainmentVault", new Vector3(18f, 0.8f, 55f), 2);   // Lồng Nuôi Cấy Tây
            CreateGeneratorNode(genRoot.transform, "GEN_3_HighHazardDecon", new Vector3(82f, 0.8f, 55f), 3);    // Buồng Khử Khuẩn Đông
            CreateGeneratorNode(genRoot.transform, "GEN_4_ReactorTower", new Vector3(82f, 0.8f, 85f), 4);       // Tháp Phản Ứng Đông Bắc
            CreateGeneratorNode(genRoot.transform, "GEN_5_ChemSynthesis", new Vector3(18f, 0.8f, 22f), 5);      // Tổng Hợp Hóa Chất Tây Nam
            CreateGeneratorNode(genRoot.transform, "GEN_6_HeavyTransformer", new Vector3(82f, 0.8f, 22f), 6);   // Trạm Biến Áp Đông Nam

            // 7. 2 CỬA THOÁT (Tây & Đông)
            GameObject gatesRoot = new GameObject("Exit_Gates");
            gatesRoot.transform.SetParent(root.transform);
            CreateGateNode(gatesRoot.transform, "Gate_WestGate", new Vector3(0f, 2.5f, 50f), "WEST EXIT GATE");
            CreateGateNode(gatesRoot.transform, "Gate_EastGate", new Vector3(100f, 2.5f, 50f), "EAST EXIT GATE");

            // 8. HỆ THỐNG SPAWN POINTS
            SetupOrganicSpawnPoints();

            // 9. Auto-Bake NavMesh
            NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
            surface.BuildNavMesh();

            Debug.Log("<color=#50E3C2>[OUTBREAK] Đã sinh xong Map 2 dày đặc hoàn chỉnh (100m x 100m): 9 Khu nghiên cứu, lưới hành lang chữ H xuyên tâm và ĐÃ BAKE NAVMESH!</color>");
            Selection.activeGameObject = root;
        }

        // ── CORE ROOM & WALL BUILDERS ──
        private static void CreateHollowRoom(Transform parent, string name, Vector3 center, float widthX, float lengthZ, float heightY, DoorwaySide doorSide, DoorwaySide windowSide, Color roomColor)
        {
            GameObject room = new GameObject(name);
            room.transform.SetParent(parent);

            float halfX = widthX / 2f;
            float halfZ = lengthZ / 2f;
            float wallThickness = 0.5f;

            // Sàn phòng riêng biệt
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.SetParent(room.transform);
            floor.transform.position = new Vector3(center.x, 0.01f, center.z);
            floor.transform.localScale = new Vector3(widthX / 10f, 1f, lengthZ / 10f);
            SetColor(floor, roomColor, "RoomFloor_" + name);

            // 4 Tường phòng (có cửa vào rộng 3.5m & cửa sổ kiting cao 0.8m)
            BuildRoomWallSide(room.transform, "Wall_North", new Vector3(center.x, 0f, center.z + halfZ), widthX, heightY, wallThickness, true, doorSide == DoorwaySide.North, windowSide == DoorwaySide.North, roomColor);
            BuildRoomWallSide(room.transform, "Wall_South", new Vector3(center.x, 0f, center.z - halfZ), widthX, heightY, wallThickness, true, doorSide == DoorwaySide.South, windowSide == DoorwaySide.South, roomColor);
            BuildRoomWallSide(room.transform, "Wall_West", new Vector3(center.x - halfX, 0f, center.z), lengthZ, heightY, wallThickness, false, doorSide == DoorwaySide.West, windowSide == DoorwaySide.West, roomColor);
            BuildRoomWallSide(room.transform, "Wall_East", new Vector3(center.x + halfX, 0f, center.z), lengthZ, heightY, wallThickness, false, doorSide == DoorwaySide.East, windowSide == DoorwaySide.East, roomColor);
        }

        private static void BuildRoomWallSide(Transform parent, string wallName, Vector3 midPos, float length, float height, float thickness, bool isHorizontalX, bool hasDoor, bool hasWindow, Color color)
        {
            if (hasDoor)
            {
                float doorWidth = 3.5f;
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

        private static void CreateObstacleCrate(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            GameObject crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = name;
            crate.transform.SetParent(parent);
            crate.transform.position = pos;
            crate.transform.localScale = size;
            SetColor(crate, ColorHex("#4A5568"), "Obstacle_Crate");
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

            for (int i = spawnContainer.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(spawnContainer.transform.GetChild(i).gameObject);
            }

            // 4 Điểm xuất phát Survivor tại 4 góc chiến lược
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_1", PlayerRole.Survivor, new Vector3(18f, 0.5f, 15f));
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_2", PlayerRole.Survivor, new Vector3(82f, 0.5f, 15f));
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_3", PlayerRole.Survivor, new Vector3(18f, 0.5f, 85f));
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_4", PlayerRole.Survivor, new Vector3(82f, 0.5f, 85f));

            // Điểm xuất phát Infected tại khu trung tâm
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Infected_Main", PlayerRole.Infected, new Vector3(50f, 0.5f, 50f));

            // Điểm quan sát chỉ huy DCA
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_DCA_Command", PlayerRole.DCA, new Vector3(50f, 0.5f, 22f));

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
