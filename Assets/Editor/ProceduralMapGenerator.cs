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
    /// Professional Asymmetrical Map Generator for OUTBREAK (Expanded 80m x 80m Grid, Aligned Corridors, Hollow Rooms & NavMesh Auto-Bake).
    /// </summary>
    public static class ProceduralMapGenerator
    {
        [MenuItem("OUTBREAK/1. Create Dedicated Scene for Map 1 (Map1_MedicalFacility.unity)", false, 1)]
        public static void CreateAndBuildSceneMap1()
        {
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildSimpleMap1();
            
            string sceneDir = "Assets/Scenes";
            if (!AssetDatabase.IsValidFolder(sceneDir))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }
            
            string scenePath = "Assets/Scenes/Map1_MedicalFacility.unity";
            EditorSceneManager.SaveScene(newScene, scenePath);
            AddSceneToBuildSettings(scenePath);
            Debug.Log($"<color=#50E3C2>[OUTBREAK] Đã tạo Scene Map 1 (Quy mô 80m x 80m, Hành lang rộng 5m + Auto-Bake) tại '{scenePath}'!</color>");
        }

        [MenuItem("OUTBREAK/2. Create Dedicated Scene for Map 2 (Map2_BioResearch.unity)", false, 2)]
        public static void CreateAndBuildSceneMap2()
        {
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildSimpleMap2();

            string scenePath = "Assets/Scenes/Map2_BioResearch.unity";
            EditorSceneManager.SaveScene(newScene, scenePath);
            AddSceneToBuildSettings(scenePath);
            Debug.Log($"<color=#50E3C2>[OUTBREAK] Đã tạo Scene Map 2 (Quy mô 80m x 80m, Hành lang chữ H 5m + Auto-Bake) tại '{scenePath}'!</color>");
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

        [MenuItem("OUTBREAK/Procedural Generator/1. Build Simple Map 1 (Medical Facility Floorplan)", false, 10)]
        public static void BuildSimpleMap1()
        {
            GameObject root = new GameObject("[MAP_1] Medical_Facility_Hollow");
            Undo.RegisterCreatedObjectUndo(root, "Build Simple Map 1");

            // 1. Sàn bản đồ mở rộng (80m x 80m)
            CreatePlane("Ground_Floor", new Vector3(40f, 0f, 40f), new Vector3(8f, 1f, 8f), ColorHex("#1A202C"), root.transform);

            // 2. TƯỜNG BIÊN CHẶN MAP (Cao 5m bao quanh 80m x 80m)
            GameObject boundaryRoot = new GameObject("Boundary_Perimeter_Walls");
            boundaryRoot.transform.SetParent(root.transform);
            CreateWallSegment("Bound_West", new Vector3(0f, 2.5f, 40f), new Vector3(0.8f, 5f, 80f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_East", new Vector3(80f, 2.5f, 40f), new Vector3(0.8f, 5f, 80f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Bắc (Chừa Cổng Phụ Side Gate tại X = 23.5..28.5m)
            CreateWallSegment("Bound_North_L", new Vector3(11.75f, 2.5f, 80f), new Vector3(23.5f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_North_R", new Vector3(54.25f, 2.5f, 80f), new Vector3(51.5f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Nam (Chừa Cổng Chính Main Gate tại X = 51.5..56.5m)
            CreateWallSegment("Bound_South_L", new Vector3(25.75f, 2.5f, 0f), new Vector3(51.5f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_South_R", new Vector3(68.25f, 2.5f, 0f), new Vector3(23.5f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);

            // 3. CÁC PHÒNG RỖNG RỘNG RÃI (Hollow Rooms with Open Doorways & Kiting Vaults)
            GameObject roomsRoot = new GameObject("Hollow_Rooms");
            roomsRoot.transform.SetParent(root.transform);

            // Cột Tây (X = 4..24 -> Tâm X = 14, Rộng 20m)
            CreateHollowRoom(roomsRoot.transform, "Room_Office_1", new Vector3(14f, 0f, 74f), 20f, 10f, 3.5f, DoorwaySide.East, DoorwaySide.None, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_LabA", new Vector3(14f, 0f, 56f), 20f, 14f, 3.5f, DoorwaySide.East, DoorwaySide.North, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_Lab1", new Vector3(14f, 0f, 31f), 20f, 16f, 3.5f, DoorwaySide.East, DoorwaySide.None, ColorHex("#DD6B20"));
            CreateHollowRoom(roomsRoot.transform, "Room_Armory", new Vector3(14f, 0f, 9f), 20f, 10f, 3.5f, DoorwaySide.North, DoorwaySide.None, ColorHex("#DD6B20"));

            // Cột Giữa (X = 28..52 -> Tâm X = 40, Rộng 24m)
            CreateHollowRoom(roomsRoot.transform, "Room_Storage_North", new Vector3(40f, 0f, 74f), 24f, 10f, 3.5f, DoorwaySide.South, DoorwaySide.East, ColorHex("#DD6B20"));
            CreateHollowRoom(roomsRoot.transform, "Room_ServerRoom", new Vector3(40f, 0f, 56f), 24f, 14f, 3.5f, DoorwaySide.South, DoorwaySide.East, ColorHex("#DD6B20"));
            CreateHollowRoom(roomsRoot.transform, "Room_MainCellB", new Vector3(40f, 0f, 31f), 24f, 16f, 3.5f, DoorwaySide.North, DoorwaySide.West, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_MechBay", new Vector3(40f, 0f, 9f), 24f, 10f, 3.5f, DoorwaySide.North, DoorwaySide.None, ColorHex("#DD6B20"));

            // Cột Đông (X = 56..76 -> Tâm X = 66, Rộng 20m)
            CreateHollowRoom(roomsRoot.transform, "Room_MainControl", new Vector3(66f, 0f, 74f), 20f, 10f, 3.5f, DoorwaySide.South, DoorwaySide.West, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_DataCenter", new Vector3(66f, 0f, 56f), 20f, 14f, 3.5f, DoorwaySide.West, DoorwaySide.None, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_MainHall", new Vector3(66f, 0f, 31f), 20f, 16f, 3.5f, DoorwaySide.West, DoorwaySide.South, ColorHex("#DD6B20"));
            CreateHollowRoom(roomsRoot.transform, "Room_Office_2", new Vector3(66f, 0f, 9f), 20f, 10f, 3.5f, DoorwaySide.West, DoorwaySide.None, ColorHex("#ED8936"));

            // 4. HÀNH LANG RỘNG RÃI (Rộng 5m - Chạy mượt mà, nối thẳng 2 Cổng Thoát)
            GameObject corridorsRoot = new GameObject("Corridors");
            corridorsRoot.transform.SetParent(root.transform);
            CreateCorridor(corridorsRoot.transform, "Corridor_West", new Vector3(26f, 0.02f, 47f), new Vector3(5f, 0.04f, 66f)); // Nối thẳng Cổng Phụ Bắc
            CreateCorridor(corridorsRoot.transform, "Corridor_East", new Vector3(54f, 0.02f, 33f), new Vector3(5f, 0.04f, 66f)); // Nối thẳng Cổng Chính Nam
            CreateCorridor(corridorsRoot.transform, "Corridor_NorthCross", new Vector3(51f, 0.02f, 66.5f), new Vector3(50f, 0.04f, 5f));
            CreateCorridor(corridorsRoot.transform, "Corridor_MiddleCross", new Vector3(40f, 0.02f, 44f), new Vector3(33f, 0.04f, 5f));
            CreateCorridor(corridorsRoot.transform, "Corridor_SouthCross", new Vector3(29f, 0.02f, 16.5f), new Vector3(50f, 0.04f, 5f));

            // 5. 6 MÁY PHÁT ĐIỆN (Nằm chính giữa lòng các phòng)
            GameObject genRoot = new GameObject("Generators");
            genRoot.transform.SetParent(root.transform);
            CreateGeneratorNode(genRoot.transform, "Generator_1_MainHall", new Vector3(66f, 0.8f, 31f), 1);
            CreateGeneratorNode(genRoot.transform, "Generator_2_LabA", new Vector3(14f, 0.8f, 56f), 2);
            CreateGeneratorNode(genRoot.transform, "Generator_3_ServerRoom", new Vector3(40f, 0.8f, 56f), 3);
            CreateGeneratorNode(genRoot.transform, "Generator_4_MainCellB", new Vector3(40f, 0.8f, 31f), 4);
            CreateGeneratorNode(genRoot.transform, "Generator_5_MainControl", new Vector3(66f, 0.8f, 74f), 5);
            CreateGeneratorNode(genRoot.transform, "Generator_6_StorageN", new Vector3(40f, 0.8f, 74f), 6);

            // 6. 2 CỬA THOÁT
            GameObject gatesRoot = new GameObject("Exit_Gates");
            gatesRoot.transform.SetParent(root.transform);
            CreateGateNode(gatesRoot.transform, "Gate_MainGate_South", new Vector3(54f, 2f, 0f), "MAIN GATE");
            CreateGateNode(gatesRoot.transform, "Gate_SideGate_North", new Vector3(26f, 2f, 80f), "SIDE GATE");

            // 7. Auto-Bake NavMesh
            NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
            surface.BuildNavMesh();

            MapEditorTools.SetupMapSpawnPoints();

            Debug.Log("<color=#50E3C2>[OUTBREAK] Đã sinh xong Map 1 mở rộng (80m x 80m): Hành lang rộng 5m thông suốt và ĐÃ BAKE NAVMESH TỰ ĐỘNG!</color>");
            Selection.activeGameObject = root;
        }

        [MenuItem("OUTBREAK/Procedural Generator/2. Build Simple Map 2 (Bio-Research Floorplan)", false, 20)]
        public static void BuildSimpleMap2()
        {
            GameObject root = new GameObject("[MAP_2] Bio_Research_Hollow");
            Undo.RegisterCreatedObjectUndo(root, "Build Simple Map 2");

            // 1. Sàn bản đồ mở rộng (80m x 80m)
            CreatePlane("Ground_Floor", new Vector3(40f, 0f, 40f), new Vector3(8f, 1f, 8f), ColorHex("#1A202C"), root.transform);

            // 2. TƯỜNG BIÊN CHẶN MAP (Chừa Cửa Tây tại Z = 37.5..42.5m và Cửa Đông tại Z = 37.5..42.5m)
            GameObject boundaryRoot = new GameObject("Boundary_Perimeter_Walls");
            boundaryRoot.transform.SetParent(root.transform);
            CreateWallSegment("Bound_North", new Vector3(40f, 2.5f, 80f), new Vector3(80f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_South", new Vector3(40f, 2.5f, 0f), new Vector3(80f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Tây
            CreateWallSegment("Bound_West_Bot", new Vector3(0f, 2.5f, 18.75f), new Vector3(0.8f, 5f, 37.5f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_West_Top", new Vector3(0f, 2.5f, 61.25f), new Vector3(0.8f, 5f, 37.5f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Đông
            CreateWallSegment("Bound_East_Bot", new Vector3(80f, 2.5f, 18.75f), new Vector3(0.8f, 5f, 37.5f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_East_Top", new Vector3(80f, 2.5f, 61.25f), new Vector3(0.8f, 5f, 37.5f), ColorHex("#2D3748"), boundaryRoot.transform);

            // 3. CÁC PHÒNG RỖNG CÁNH TÂY & CÁNH ĐÔNG (Rộng rãi 22m)
            GameObject roomsRoot = new GameObject("Hollow_Rooms");
            roomsRoot.transform.SetParent(root.transform);

            // Cánh Tây (X = 4..26 -> Tâm X = 15, Rộng 22m)
            CreateHollowRoom(roomsRoot.transform, "Room_LabAlpha", new Vector3(15f, 0f, 61f), 22f, 18f, 3.5f, DoorwaySide.East, DoorwaySide.South, ColorHex("#D69E2E"));
            CreateHollowRoom(roomsRoot.transform, "Room_Containment", new Vector3(15f, 0f, 47f), 22f, 8f, 3.5f, DoorwaySide.East, DoorwaySide.None, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_Decon", new Vector3(15f, 0f, 33f), 22f, 8f, 3.5f, DoorwaySide.East, DoorwaySide.None, ColorHex("#D69E2E"));
            CreateHollowRoom(roomsRoot.transform, "Room_RU1", new Vector3(15f, 0f, 19f), 22f, 18f, 3.5f, DoorwaySide.East, DoorwaySide.None, ColorHex("#A0AEC0"));

            // Cánh Đông (X = 54..76 -> Tâm X = 65, Rộng 22m)
            CreateHollowRoom(roomsRoot.transform, "Room_Control", new Vector3(65f, 0f, 61f), 22f, 18f, 3.5f, DoorwaySide.West, DoorwaySide.South, ColorHex("#A0AEC0"));
            CreateHollowRoom(roomsRoot.transform, "Room_Transformer", new Vector3(65f, 0f, 47f), 22f, 8f, 3.5f, DoorwaySide.West, DoorwaySide.None, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_Cooling", new Vector3(65f, 0f, 33f), 22f, 8f, 3.5f, DoorwaySide.West, DoorwaySide.None, ColorHex("#D69E2E"));
            CreateHollowRoom(roomsRoot.transform, "Room_Distribution", new Vector3(65f, 0f, 19f), 22f, 18f, 3.5f, DoorwaySide.West, DoorwaySide.None, ColorHex("#ED8936"));

            // 4. HÀNH LANG XUYÊN TÂM NỐI 2 CỔNG (Rộng 5m - Chuẩn Chữ H Hoàn Hảo)
            GameObject corridorsRoot = new GameObject("Corridors");
            corridorsRoot.transform.SetParent(root.transform);
            CreateCorridor(corridorsRoot.transform, "Corridor_MainCrossway", new Vector3(40f, 0.02f, 40f), new Vector3(80f, 0.04f, 5f)); // Nối thẳng Cổng Tây sang Cổng Đông
            CreateCorridor(corridorsRoot.transform, "Corridor_WestSpine", new Vector3(29f, 0.02f, 40f), new Vector3(5f, 0.04f, 68f));    // Cột hành lang Tây
            CreateCorridor(corridorsRoot.transform, "Corridor_EastSpine", new Vector3(51f, 0.02f, 40f), new Vector3(5f, 0.04f, 68f));    // Cột hành lang Đông

            // 5. 6 MÁY PHÁT ĐIỆN (Nằm chính giữa lòng các phòng)
            GameObject genRoot = new GameObject("Generators");
            genRoot.transform.SetParent(root.transform);
            CreateGeneratorNode(genRoot.transform, "Gen_1_LabAlpha", new Vector3(15f, 0.8f, 61f), 1);
            CreateGeneratorNode(genRoot.transform, "Gen_2_Containment", new Vector3(15f, 0.8f, 47f), 2);
            CreateGeneratorNode(genRoot.transform, "Gen_3_Decon", new Vector3(15f, 0.8f, 33f), 3);
            CreateGeneratorNode(genRoot.transform, "Gen_4_Control", new Vector3(65f, 0.8f, 61f), 4);
            CreateGeneratorNode(genRoot.transform, "Gen_5_Transformer", new Vector3(65f, 0.8f, 47f), 5);
            CreateGeneratorNode(genRoot.transform, "Gen_6_Distrib", new Vector3(65f, 0.8f, 19f), 6);

            // 6. 2 CỬA THOÁT (Tây & Đông)
            GameObject gatesRoot = new GameObject("Exit_Gates");
            gatesRoot.transform.SetParent(root.transform);
            CreateGateNode(gatesRoot.transform, "Gate_WestGate", new Vector3(0f, 2f, 40f), "WEST GATE");
            CreateGateNode(gatesRoot.transform, "Gate_EastGate", new Vector3(80f, 2f, 40f), "EAST GATE");

            // 7. Auto-Bake NavMesh
            NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
            surface.BuildNavMesh();

            MapEditorTools.SetupMapSpawnPoints();

            Debug.Log("<color=#50E3C2>[OUTBREAK] Đã sinh xong Map 2 mở rộng (80m x 80m): Hành lang chữ H rộng 5m và ĐÃ BAKE NAVMESH TỰ ĐỘNG!</color>");
            Selection.activeGameObject = root;
        }

        // ── CORE ROOM BUILDER (Tạo phòng rỗng có 4 tường, có cửa ra vào rộng 3.0m và cửa sổ kiting) ──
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

            // Tường Bắc (Z = center.z + halfZ)
            BuildRoomWallSide(room.transform, "Wall_North", new Vector3(center.x, 0f, center.z + halfZ), widthX, heightY, wallThickness, true, doorSide == DoorwaySide.North, windowSide == DoorwaySide.North, roomColor);
            // Tường Nam (Z = center.z - halfZ)
            BuildRoomWallSide(room.transform, "Wall_South", new Vector3(center.x, 0f, center.z - halfZ), widthX, heightY, wallThickness, true, doorSide == DoorwaySide.South, windowSide == DoorwaySide.South, roomColor);
            // Tường Tây (X = center.x - halfX)
            BuildRoomWallSide(room.transform, "Wall_West", new Vector3(center.x - halfX, 0f, center.z), lengthZ, heightY, wallThickness, false, doorSide == DoorwaySide.West, windowSide == DoorwaySide.West, roomColor);
            // Tường Đông (X = center.x + halfX)
            BuildRoomWallSide(room.transform, "Wall_East", new Vector3(center.x + halfX, 0f, center.z), lengthZ, heightY, wallThickness, false, doorSide == DoorwaySide.East, windowSide == DoorwaySide.East, roomColor);
        }

        private static void BuildRoomWallSide(Transform parent, string wallName, Vector3 midPos, float length, float height, float thickness, bool isHorizontalX, bool hasDoor, bool hasWindow, Color color)
        {
            if (hasDoor)
            {
                // Cắt 1 khoảng cửa ra vào rộng 3.0m ở giữa
                float doorWidth = 3.0f;
                float segLen = Mathf.Max(0.5f, (length - doorWidth) / 2f);
                float offset = (doorWidth + segLen) / 2f;

                Vector3 pos1 = isHorizontalX ? new Vector3(midPos.x - offset, height / 2f, midPos.z) : new Vector3(midPos.x, height / 2f, midPos.z - offset);
                Vector3 pos2 = isHorizontalX ? new Vector3(midPos.x + offset, height / 2f, midPos.z) : new Vector3(midPos.x, height / 2f, midPos.z + offset);
                Vector3 scale = isHorizontalX ? new Vector3(segLen, height, thickness) : new Vector3(thickness, height, segLen);

                CreateWallSegment(wallName + "_Left", pos1, scale, color, parent);
                CreateWallSegment(wallName + "_Right", pos2, scale, color, parent);

                // Lanh-tô trên đầu cửa
                Vector3 lintelPos = new Vector3(midPos.x, height - 0.4f, midPos.z);
                Vector3 lintelScale = isHorizontalX ? new Vector3(doorWidth, 0.8f, thickness) : new Vector3(thickness, 0.8f, doorWidth);
                CreateWallSegment(wallName + "_DoorLintel", lintelPos, lintelScale, color, parent);
            }
            else if (hasWindow)
            {
                // Cắt 1 khoảng cửa sổ kiting (cao 0.8m từ sàn để nhân vật nhảy qua)
                float winWidth = 2.5f;
                float segLen = Mathf.Max(0.5f, (length - winWidth) / 2f);
                float offset = (winWidth + segLen) / 2f;

                Vector3 pos1 = isHorizontalX ? new Vector3(midPos.x - offset, height / 2f, midPos.z) : new Vector3(midPos.x, height / 2f, midPos.z - offset);
                Vector3 pos2 = isHorizontalX ? new Vector3(midPos.x + offset, height / 2f, midPos.z) : new Vector3(midPos.x, height / 2f, midPos.z + offset);
                Vector3 scale = isHorizontalX ? new Vector3(segLen, height, thickness) : new Vector3(thickness, height, segLen);

                CreateWallSegment(wallName + "_Left", pos1, scale, color, parent);
                CreateWallSegment(wallName + "_Right", pos2, scale, color, parent);

                // Bệ cửa sổ thấp 0.8m để nhảy kiting (Window Vault)
                Vector3 sillPos = new Vector3(midPos.x, 0.4f, midPos.z);
                Vector3 sillScale = isHorizontalX ? new Vector3(winWidth, 0.8f, thickness) : new Vector3(thickness, 0.8f, winWidth);
                GameObject sill = CreateWallSegment(wallName + "_VaultSill", sillPos, sillScale, ColorHex("#ECC94B"), parent);
                sill.tag = "Interactable";
            }
            else
            {
                // Bức tường liền kín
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
            genBody.transform.localScale = new Vector3(2.0f, 1.0f, 2.0f);
            SetColor(genBody, ColorHex("#ECC94B"), "Generator_Yellow");

            GameObject lightTop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lightTop.name = "WarningLight_Red";
            lightTop.transform.SetParent(genRoot.transform);
            lightTop.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            lightTop.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);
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
            gate.transform.localScale = new Vector3(4f, 4.5f, 6f);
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
                AssetDatabase.CreateFolder("Assets/Materials", "MapBlockout");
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
