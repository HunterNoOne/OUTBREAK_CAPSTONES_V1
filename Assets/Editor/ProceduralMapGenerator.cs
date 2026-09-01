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
    /// Professional Unique Asymmetrical Map Generator for OUTBREAK:
    /// • Map 1: Sacred Quarantine Hospital (Vertical Spine, ICU/Surgery Wings, Courtyard Shack, North/South Gates).
    /// • Map 2: Bio-Research & Reactor Complex (Dual-Wing Campus, Clear Horizontal Crossway, East/West Gates).
    /// </summary>
    public static class ProceduralMapGenerator
    {
        [MenuItem("OUTBREAK/1. Create Dedicated Scene for Map 1 (Map1_MedicalFacility.unity)", false, 1)]
        public static void CreateAndBuildSceneMap1()
        {
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildUniqueHospitalMap1();
            
            string sceneDir = "Assets/Scenes";
            if (!AssetDatabase.IsValidFolder(sceneDir))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }
            
            string scenePath = "Assets/Scenes/Map1_MedicalFacility.unity";
            EditorSceneManager.SaveScene(newScene, scenePath);
            AddSceneToBuildSettings(scenePath);
            Debug.Log($"<color=#50E3C2>[OUTBREAK] Đã tạo Scene Map 1 (Bệnh viện Y Tế Cách Ly chuẩn - Trục dọc nối Cổng Bắc/Nam) tại '{scenePath}'!</color>");
        }

        [MenuItem("OUTBREAK/2. Create Dedicated Scene for Map 2 (Map2_BioResearch.unity)", false, 2)]
        public static void CreateAndBuildSceneMap2()
        {
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildUniqueBioResearchMap2();

            string scenePath = "Assets/Scenes/Map2_BioResearch.unity";
            EditorSceneManager.SaveScene(newScene, scenePath);
            AddSceneToBuildSettings(scenePath);
            Debug.Log($"<color=#50E3C2>[OUTBREAK] Đã tạo Scene Map 2 (Viện Nghiên Cứu 2 Cánh Cân Bằng - Trục ngang nối Cổng Tây/Đông) tại '{scenePath}'!</color>");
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
        // ── MAP 1: BỆNH VIỆN CÁCH LY (QUARANTINE HOSPITAL - TRỤC DỌC BẮC/NAM) ──
        // ══════════════════════════════════════════════════════════════════════════
        [MenuItem("OUTBREAK/Procedural Generator/1. Build Unique Map 1 (Quarantine Hospital)", false, 10)]
        public static void BuildUniqueHospitalMap1()
        {
            GameObject root = new GameObject("[MAP_1] Sacred_Quarantine_Hospital");
            Undo.RegisterCreatedObjectUndo(root, "Build Unique Map 1");

            // 1. Sàn bản đồ (100m x 100m)
            CreatePlane("Ground_Hospital", new Vector3(50f, 0f, 50f), new Vector3(10f, 1f, 10f), ColorHex("#1A202C"), root.transform);

            // 2. TƯỜNG BIÊN (Chừa Cổng Bắc tại X = 47..53m và Cổng Nam tại X = 47..53m)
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

            // 3. CÁC TÒA PHÒNG BỆNH VIỆN BỐ TRÍ HÌNH CHỮ U (Hoàn toàn không chạm vào hành lang)
            GameObject roomsRoot = new GameObject("Hospital_Wings");
            roomsRoot.transform.SetParent(root.transform);

            // Khu Bắc (Phòng Giám Đốc & Viện Di Truyền)
            CreateHollowRoom(roomsRoot.transform, "Room_Office_Director", new Vector3(28f, 0f, 88f), 32f, 18f, 3.8f, DoorwaySide.South, DoorwaySide.None, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_Lab_Genetics", new Vector3(72f, 0f, 88f), 32f, 18f, 3.8f, DoorwaySide.South, DoorwaySide.None, ColorHex("#DD6B20"));

            // Khu Trung Tâm (Khu Hồi Sức ICU & Đại Phẫu Thuật Lớn)
            CreateHollowRoom(roomsRoot.transform, "Room_ICU_Ward", new Vector3(28f, 0f, 50f), 32f, 36f, 4.0f, DoorwaySide.East, DoorwaySide.North, ColorHex("#DD6B20"));
            CreateHollowRoom(roomsRoot.transform, "Room_Surgery_Operation", new Vector3(72f, 0f, 50f), 32f, 36f, 4.0f, DoorwaySide.West, DoorwaySide.South, ColorHex("#ED8936"));

            // Khu Nam (Buồng Áp Lực Âm & Kho Dược Khử Trùng)
            CreateHollowRoom(roomsRoot.transform, "Room_NegativePressure_Iso", new Vector3(28f, 0f, 12f), 32f, 18f, 3.8f, DoorwaySide.North, DoorwaySide.None, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_Decon_Pharmacy", new Vector3(72f, 0f, 12f), 32f, 18f, 3.8f, DoorwaySide.North, DoorwaySide.None, ColorHex("#DD6B20"));

            // 2 Căn Nhà Phụ Ngoài Sân (Kiting Shack Tây & Trạm Biến Áp Đông)
            CreateHollowRoom(roomsRoot.transform, "Room_KitingShack_West", new Vector3(6f, 0f, 50f), 10f, 16f, 3.5f, DoorwaySide.East, DoorwaySide.South, ColorHex("#D69E2E"));
            CreateHollowRoom(roomsRoot.transform, "Room_Substation_East", new Vector3(94f, 0f, 50f), 10f, 16f, 3.5f, DoorwaySide.West, DoorwaySide.North, ColorHex("#A0AEC0"));

            // 4. HỆ THỐNG HÀNH LANG BỆNH VIỆN (Nằm chính xác trong khe hở, nối thẳng Cổng Bắc & Cổng Nam)
            GameObject corridorsRoot = new GameObject("Hospital_Hallways");
            corridorsRoot.transform.SetParent(root.transform);
            // Trục xương sống dọc trung tâm (X = 50m, rộng 6m) chạy thẳng tắp nối Cổng Nam lên Cổng Bắc!
            CreateCorridor(corridorsRoot.transform, "Hallway_CentralSpine", new Vector3(50f, 0.02f, 50f), new Vector3(6f, 0.04f, 100f));
            // Hành lang ngang Bắc (Z = 75m, rộng 6m)
            CreateCorridor(corridorsRoot.transform, "Hallway_NorthCross", new Vector3(50f, 0.02f, 75f), new Vector3(88f, 0.04f, 6f));
            // Hành lang ngang Nam (Z = 25m, rộng 6m)
            CreateCorridor(corridorsRoot.transform, "Hallway_SouthCross", new Vector3(50f, 0.02f, 25f), new Vector3(88f, 0.04f, 6f));

            // 5. VẬT CẢN KITING & CÁNG BỆNH CẤP CỨU
            GameObject propsRoot = new GameObject("Kiting_Props");
            propsRoot.transform.SetParent(root.transform);
            CreateObstacleCrate(propsRoot.transform, "Stretcher_Bed_1", new Vector3(50f, 0.8f, 62f), new Vector3(2.5f, 1.2f, 4.5f));
            CreateObstacleCrate(propsRoot.transform, "Stretcher_Bed_2", new Vector3(50f, 0.8f, 38f), new Vector3(2.5f, 1.2f, 4.5f));
            CreateObstacleCrate(propsRoot.transform, "Medicine_Boxes_West", new Vector3(18f, 1.0f, 75f), new Vector3(4.0f, 1.5f, 2.5f));
            CreateObstacleCrate(propsRoot.transform, "Medicine_Boxes_East", new Vector3(82f, 1.0f, 25f), new Vector3(4.0f, 1.5f, 2.5f));

            // 6. 6 MÁY PHÁT ĐIỆN (Nằm chính xác trong lòng các phòng)
            GameObject genRoot = new GameObject("Generators");
            genRoot.transform.SetParent(root.transform);
            CreateGeneratorNode(genRoot.transform, "GEN_1_ICU_Ward", new Vector3(28f, 0.8f, 50f), 1);
            CreateGeneratorNode(genRoot.transform, "GEN_2_Surgery", new Vector3(72f, 0.8f, 50f), 2);
            CreateGeneratorNode(genRoot.transform, "GEN_3_LabGenetics", new Vector3(72f, 0.8f, 88f), 3);
            CreateGeneratorNode(genRoot.transform, "GEN_4_KitingShack", new Vector3(6f, 0.8f, 50f), 4);
            CreateGeneratorNode(genRoot.transform, "GEN_5_NegativeIso", new Vector3(28f, 0.8f, 12f), 5);
            CreateGeneratorNode(genRoot.transform, "GEN_6_Pharmacy", new Vector3(72f, 0.8f, 12f), 6);

            // 7. 2 CỔNG THOÁT (Bắc & Nam)
            GameObject gatesRoot = new GameObject("Exit_Gates");
            gatesRoot.transform.SetParent(root.transform);
            CreateGateNode(gatesRoot.transform, "Gate_MainGate_North", new Vector3(50f, 2.5f, 100f), "MAIN NORTH GATE");
            CreateGateNode(gatesRoot.transform, "Gate_SideGate_South", new Vector3(50f, 2.5f, 0f), "SIDE SOUTH GATE");

            // 8. HỆ THỐNG SPAWN POINTS
            SetupHospitalSpawnPoints();

            // 9. Auto-Bake NavMesh
            NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
            surface.BuildNavMesh();

            Debug.Log("<color=#50E3C2>[OUTBREAK] Đã tạo xong Map 1 Bệnh Viện Y Tế Cách Ly chuẩn: Trục dọc thông suốt nối Cổng Bắc/Nam, cửa phòng khớp 100% và ĐÃ BAKE NAVMESH!</color>");
            Selection.activeGameObject = root;
        }

        // ══════════════════════════════════════════════════════════════════════════
        // ── MAP 2: VIỆN NGHIÊN CỨU 2 CÁNH (BIO-RESEARCH CAMPUS - TRỤC NGANG TÂY/ĐÔNG) ──
        // ══════════════════════════════════════════════════════════════════════════
        [MenuItem("OUTBREAK/Procedural Generator/2. Build Unique Map 2 (Bio-Research Campus)", false, 20)]
        public static void BuildUniqueBioResearchMap2()
        {
            GameObject root = new GameObject("[MAP_2] Bio_Research_DualWing_Campus");
            Undo.RegisterCreatedObjectUndo(root, "Build Unique Map 2");

            // 1. Sàn bản đồ (100m x 100m)
            CreatePlane("Ground_Campus", new Vector3(50f, 0f, 50f), new Vector3(10f, 1f, 10f), ColorHex("#1A202C"), root.transform);

            // 2. TƯỜNG BIÊN (Chừa Cổng Tây tại Z = 47..53m và Cổng Đông tại Z = 47..53m)
            GameObject boundaryRoot = new GameObject("Boundary_Perimeter_Walls");
            boundaryRoot.transform.SetParent(root.transform);
            CreateWallSegment("Bound_North", new Vector3(50f, 2.5f, 100f), new Vector3(100f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_South", new Vector3(50f, 2.5f, 0f), new Vector3(100f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Tây (Chừa Cổng Tây tại Z = 47..53m)
            CreateWallSegment("Bound_West_Bot", new Vector3(0f, 2.5f, 23.5f), new Vector3(0.8f, 5f, 47f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_West_Top", new Vector3(0f, 2.5f, 76.5f), new Vector3(0.8f, 5f, 47f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Đông (Chừa Cổng Đông tại Z = 47..53m)
            CreateWallSegment("Bound_East_Bot", new Vector3(100f, 2.5f, 23.5f), new Vector3(0.8f, 5f, 47f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_East_Top", new Vector3(100f, 2.5f, 76.5f), new Vector3(0.8f, 5f, 47f), ColorHex("#2D3748"), boundaryRoot.transform);

            // 3. CÁC KHU NGHIÊN CỨU 2 CÁNH ĐỐI XỨNG (Cánh Tây X < 50 & Cánh Đông X > 50, Z trên 57 hoặc Z dưới 43)
            GameObject roomsRoot = new GameObject("Research_Wings");
            roomsRoot.transform.SetParent(root.transform);

            // ── CÁNH TÂY (WEST WING - KHU SINH HỌC & ĐỘT BIẾN) ──
            CreateHollowRoom(roomsRoot.transform, "Room_BioLab_Mutation", new Vector3(12f, 0f, 75f), 20f, 36f, 4.0f, DoorwaySide.East, DoorwaySide.South, ColorHex("#D69E2E"));
            CreateHollowRoom(roomsRoot.transform, "Room_Specimen_Vault", new Vector3(40f, 0f, 75f), 16f, 36f, 4.0f, DoorwaySide.West, DoorwaySide.South, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_Chemical_Synthesis", new Vector3(12f, 0f, 25f), 20f, 36f, 4.0f, DoorwaySide.East, DoorwaySide.North, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_Decon_Airlock", new Vector3(40f, 0f, 25f), 16f, 36f, 4.0f, DoorwaySide.West, DoorwaySide.North, ColorHex("#D69E2E"));

            // ── CÁNH ĐÔNG (EAST WING - KHU LÒ PHẢN ỨNG & NĂNG LƯỢNG) ──
            CreateHollowRoom(roomsRoot.transform, "Room_Reactor_Control", new Vector3(60f, 0f, 75f), 16f, 36f, 4.0f, DoorwaySide.East, DoorwaySide.South, ColorHex("#A0AEC0"));
            CreateHollowRoom(roomsRoot.transform, "Room_Cooling_Tower", new Vector3(88f, 0f, 75f), 20f, 36f, 4.0f, DoorwaySide.West, DoorwaySide.South, ColorHex("#D69E2E"));
            CreateHollowRoom(roomsRoot.transform, "Room_Heavy_Transformer", new Vector3(60f, 0f, 25f), 16f, 36f, 4.0f, DoorwaySide.East, DoorwaySide.North, ColorHex("#A0AEC0"));
            CreateHollowRoom(roomsRoot.transform, "Room_Distribution_Grid", new Vector3(88f, 0f, 25f), 20f, 36f, 4.0f, DoorwaySide.West, DoorwaySide.North, ColorHex("#ED8936"));

            // 4. HỆ THỐNG HÀNH LANG CHỮ H MỞ RỘNG (Trục ngang trung tâm Z = 50m chạy thẳng thông suốt từ Cổng Tây sang Cổng Đông!)
            GameObject corridorsRoot = new GameObject("Campus_Corridors");
            corridorsRoot.transform.SetParent(root.transform);
            // Trục ngang xuyên tâm chính (Z = 50m, rộng 6m) nối thẳng Cổng Tây sang Cổng Đông KHÔNG ĐÈ LÊN PHÒNG NÀO!
            CreateCorridor(corridorsRoot.transform, "Corridor_MainCrossway", new Vector3(50f, 0.02f, 50f), new Vector3(100f, 0.04f, 6f));
            // Hành lang dọc Cánh Tây (X = 27m, rộng 6m)
            CreateCorridor(corridorsRoot.transform, "Corridor_WestSpine", new Vector3(27f, 0.02f, 50f), new Vector3(6f, 0.04f, 88f));
            // Hành lang dọc Cánh Đông (X = 73m, rộng 6m)
            CreateCorridor(corridorsRoot.transform, "Corridor_EastSpine", new Vector3(73f, 0.02f, 50f), new Vector3(6f, 0.04f, 88f));

            // 5. VẬT CẢN KITING & BỒN MẪU VẬT TRỤC CHÍNH
            GameObject propsRoot = new GameObject("Kiting_Props");
            propsRoot.transform.SetParent(root.transform);
            CreateObstacleCrate(propsRoot.transform, "Reactor_Core_Center", new Vector3(50f, 1.5f, 50f), new Vector3(4.5f, 3.0f, 4.5f));
            CreateObstacleCrate(propsRoot.transform, "Bio_Tank_West", new Vector3(27f, 1.2f, 50f), new Vector3(3.0f, 2.4f, 3.0f));
            CreateObstacleCrate(propsRoot.transform, "Bio_Tank_East", new Vector3(73f, 1.2f, 50f), new Vector3(3.0f, 2.4f, 3.0f));

            // 6. 6 MÁY PHÁT ĐIỆN
            GameObject genRoot = new GameObject("Generators");
            genRoot.transform.SetParent(root.transform);
            CreateGeneratorNode(genRoot.transform, "GEN_1_BioMutation", new Vector3(12f, 0.8f, 75f), 1);
            CreateGeneratorNode(genRoot.transform, "GEN_2_SpecimenVault", new Vector3(40f, 0.8f, 75f), 2);
            CreateGeneratorNode(genRoot.transform, "GEN_3_ChemSynthesis", new Vector3(12f, 0.8f, 25f), 3);
            CreateGeneratorNode(genRoot.transform, "GEN_4_CoolingTower", new Vector3(88f, 0.8f, 75f), 4);
            CreateGeneratorNode(genRoot.transform, "GEN_5_HeavyTransformer", new Vector3(60f, 0.8f, 25f), 5);
            CreateGeneratorNode(genRoot.transform, "GEN_6_Distribution", new Vector3(88f, 0.8f, 25f), 6);

            // 7. 2 CỔNG THOÁT (Tây & Đông)
            GameObject gatesRoot = new GameObject("Exit_Gates");
            gatesRoot.transform.SetParent(root.transform);
            CreateGateNode(gatesRoot.transform, "Gate_WestGate", new Vector3(0f, 2.5f, 50f), "WEST EXIT GATE");
            CreateGateNode(gatesRoot.transform, "Gate_EastGate", new Vector3(100f, 2.5f, 50f), "EAST EXIT GATE");

            // 8. HỆ THỐNG SPAWN POINTS
            SetupBioResearchSpawnPoints();

            // 9. Auto-Bake NavMesh
            NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
            surface.BuildNavMesh();

            Debug.Log("<color=#50E3C2>[OUTBREAK] Đã tạo xong Map 2 Viện Nghiên Cứu 2 Cánh chuẩn: Trục ngang thông suốt nối Cổng Tây/Đông, 2 Cánh đối xứng hoàn hảo và ĐÃ BAKE NAVMESH!</color>");
            Selection.activeGameObject = root;
        }

        // ── CORE BUILDERS ──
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

        private static void SetupHospitalSpawnPoints()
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

            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_1", PlayerRole.Survivor, new Vector3(28f, 0.5f, 88f));
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_2", PlayerRole.Survivor, new Vector3(72f, 0.5f, 88f));
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_3", PlayerRole.Survivor, new Vector3(28f, 0.5f, 12f));
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_4", PlayerRole.Survivor, new Vector3(72f, 0.5f, 12f));
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Infected_Main", PlayerRole.Infected, new Vector3(50f, 0.5f, 50f));
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_DCA_Command", PlayerRole.DCA, new Vector3(50f, 0.5f, 25f));

            spawnManager.CollectSpawnPoints();
        }

        private static void SetupBioResearchSpawnPoints()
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

            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_1", PlayerRole.Survivor, new Vector3(12f, 0.5f, 75f));
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_2", PlayerRole.Survivor, new Vector3(88f, 0.5f, 75f));
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_3", PlayerRole.Survivor, new Vector3(12f, 0.5f, 25f));
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Survivor_4", PlayerRole.Survivor, new Vector3(88f, 0.5f, 25f));
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_Infected_Main", PlayerRole.Infected, new Vector3(50f, 0.5f, 50f));
            CreateSpawnPointNode(spawnContainer.transform, "Spawn_DCA_Command", PlayerRole.DCA, new Vector3(50f, 0.5f, 30f));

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
