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
    /// Advanced Map Blockout Generator for OUTBREAK (Single-Floor Hollow Rooms, Doorways, Vaults, and Perimeter Barriers).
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
            Debug.Log($"<color=#50E3C2>[OUTBREAK] Đã tạo Scene Map 1 (Phòng rỗng có cửa + Tường biên + Tự Bake NavMesh) tại '{scenePath}'!</color>");
        }

        [MenuItem("OUTBREAK/2. Create Dedicated Scene for Map 2 (Map2_BioResearch.unity)", false, 2)]
        public static void CreateAndBuildSceneMap2()
        {
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildSimpleMap2();

            string scenePath = "Assets/Scenes/Map2_BioResearch.unity";
            EditorSceneManager.SaveScene(newScene, scenePath);
            AddSceneToBuildSettings(scenePath);
            Debug.Log($"<color=#50E3C2>[OUTBREAK] Đã tạo Scene Map 2 (Phòng rỗng có cửa + Tường biên + Tự Bake NavMesh) tại '{scenePath}'!</color>");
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
                // Fallback create NavMeshSurface on a new manager object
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

            // 1. Sàn bản đồ (60m x 70m)
            CreatePlane("Ground_Floor", new Vector3(30f, 0f, 35f), new Vector3(6f, 1f, 7f), ColorHex("#1A202C"), root.transform);

            // 2. TƯỜNG BIÊN CHẶN MAP (Perimeter Boundary Walls - Cao 5m để chặn nhân vật không rơi khỏi map)
            GameObject boundaryRoot = new GameObject("Boundary_Perimeter_Walls");
            boundaryRoot.transform.SetParent(root.transform);
            // Tường Tây & Đông
            CreateWallSegment("Bound_West", new Vector3(0f, 2.5f, 35f), new Vector3(0.8f, 5f, 70f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_East", new Vector3(60f, 2.5f, 35f), new Vector3(0.8f, 5f, 70f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Bắc (Chừa Cửa Phụ Side Gate tại X = 12m)
            CreateWallSegment("Bound_North_L", new Vector3(5f, 2.5f, 70f), new Vector3(10f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_North_R", new Vector3(37.5f, 2.5f, 70f), new Vector3(45f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Nam (Chừa Cửa Chính Main Gate tại X = 45m)
            CreateWallSegment("Bound_South_L", new Vector3(21f, 2.5f, 0f), new Vector3(42f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_South_R", new Vector3(54f, 2.5f, 0f), new Vector3(12f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);

            // 3. CÁC PHÒNG RỖNG CÓ CỬA VÀO & CỬA SỔ KITING (Hollow Rooms with Open Doorways)
            GameObject roomsRoot = new GameObject("Hollow_Rooms");
            roomsRoot.transform.SetParent(root.transform);

            CreateHollowRoom(roomsRoot.transform, "Room_MainHall", new Vector3(45f, 0f, 15f), 14f, 16f, 3.5f, DoorwaySide.North, DoorwaySide.West, ColorHex("#DD6B20"));
            CreateHollowRoom(roomsRoot.transform, "Room_Office_1", new Vector3(55f, 0f, 10f), 8f, 8f, 3.5f, DoorwaySide.West, DoorwaySide.None, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_Office_2", new Vector3(55f, 0f, 20f), 8f, 8f, 3.5f, DoorwaySide.West, DoorwaySide.None, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_MechBay", new Vector3(30f, 0f, 10f), 10f, 8f, 3.5f, DoorwaySide.North, DoorwaySide.None, ColorHex("#DD6B20"));
            CreateHollowRoom(roomsRoot.transform, "Room_DataCenter", new Vector3(32f, 0f, 26f), 8f, 12f, 3.5f, DoorwaySide.East, DoorwaySide.West, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_Armory", new Vector3(15f, 0f, 22f), 8f, 12f, 3.5f, DoorwaySide.North, DoorwaySide.East, ColorHex("#DD6B20"));
            CreateHollowRoom(roomsRoot.transform, "Room_LabA", new Vector3(16f, 0f, 40f), 10f, 12f, 3.5f, DoorwaySide.East, DoorwaySide.North, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_Lab1", new Vector3(16f, 0f, 54f), 10f, 10f, 3.5f, DoorwaySide.South, DoorwaySide.East, ColorHex("#DD6B20"));
            CreateHollowRoom(roomsRoot.transform, "Room_ServerRoom", new Vector3(34f, 0f, 45f), 10f, 16f, 3.5f, DoorwaySide.South, DoorwaySide.East, ColorHex("#DD6B20"));
            CreateHollowRoom(roomsRoot.transform, "Room_MainControl", new Vector3(50f, 0f, 50f), 12f, 10f, 3.5f, DoorwaySide.West, DoorwaySide.South, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_Storage_North", new Vector3(18f, 0f, 65f), 12f, 8f, 3.5f, DoorwaySide.South, DoorwaySide.East, ColorHex("#DD6B20"));
            CreateHollowRoom(roomsRoot.transform, "Room_MainCellB", new Vector3(50f, 0f, 65f), 14f, 8f, 3.5f, DoorwaySide.South, DoorwaySide.West, ColorHex("#ED8936"));

            // 4. HÀNH LANG LỐI ĐI
            GameObject corridorsRoot = new GameObject("Corridors");
            corridorsRoot.transform.SetParent(root.transform);
            CreateCorridor(corridorsRoot.transform, "Corridor_Central", new Vector3(25f, 0.02f, 35f), new Vector3(4f, 0.04f, 50f));
            CreateCorridor(corridorsRoot.transform, "Corridor_East", new Vector3(42f, 0.02f, 40f), new Vector3(4f, 0.04f, 30f));
            CreateCorridor(corridorsRoot.transform, "Corridor_NorthCross", new Vector3(30f, 0.02f, 60f), new Vector3(30f, 0.04f, 4f));
            CreateCorridor(corridorsRoot.transform, "Corridor_SouthCross", new Vector3(30f, 0.02f, 18f), new Vector3(30f, 0.04f, 4f));

            // 5. 6 MÁY PHÁT ĐIỆN (Nằm bên trong các phòng có cửa để đi vào tương tác)
            GameObject genRoot = new GameObject("Generators");
            genRoot.transform.SetParent(root.transform);
            CreateGeneratorNode(genRoot.transform, "Generator_1_MainHall", new Vector3(45f, 0.8f, 15f), 1);
            CreateGeneratorNode(genRoot.transform, "Generator_2_LabA", new Vector3(16f, 0.8f, 40f), 2);
            CreateGeneratorNode(genRoot.transform, "Generator_3_ServerRoom", new Vector3(34f, 0.8f, 45f), 3);
            CreateGeneratorNode(genRoot.transform, "Generator_4_MainCellB", new Vector3(50f, 0.8f, 65f), 4);
            CreateGeneratorNode(genRoot.transform, "Generator_5_MainControl", new Vector3(50f, 0.8f, 50f), 5);
            CreateGeneratorNode(genRoot.transform, "Generator_6_StorageN", new Vector3(18f, 0.8f, 65f), 6);

            // 7. Auto-Bake NavMesh (Package com.unity.ai.navigation)
            NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
            surface.BuildNavMesh();

            MapEditorTools.SetupMapSpawnPoints();

            Debug.Log("<color=#50E3C2>[OUTBREAK] Đã sinh xong Map 1: Phòng rỗng, có cửa vào, có cửa sổ kiting, tường biên và ĐÃ BAKE NAVMESH TỰ ĐỘNG!</color>");
            Selection.activeGameObject = root;
        }

        [MenuItem("OUTBREAK/Procedural Generator/2. Build Simple Map 2 (Bio-Research Floorplan)", false, 20)]
        public static void BuildSimpleMap2()
        {
            GameObject root = new GameObject("[MAP_2] Bio_Research_Hollow");
            Undo.RegisterCreatedObjectUndo(root, "Build Simple Map 2");

            // 1. Sàn bản đồ (60m x 70m)
            CreatePlane("Ground_Floor", new Vector3(30f, 0f, 35f), new Vector3(6f, 1f, 7f), ColorHex("#1A202C"), root.transform);

            // 2. TƯỜNG BIÊN CHẶN MAP (Chừa Cửa Tây tại Z = 35m và Cửa Đông tại Z = 35m)
            GameObject boundaryRoot = new GameObject("Boundary_Perimeter_Walls");
            boundaryRoot.transform.SetParent(root.transform);
            CreateWallSegment("Bound_North", new Vector3(30f, 2.5f, 70f), new Vector3(60f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_South", new Vector3(30f, 2.5f, 0f), new Vector3(60f, 5f, 0.8f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Tây
            CreateWallSegment("Bound_West_Bot", new Vector3(0f, 2.5f, 16f), new Vector3(0.8f, 5f, 32f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_West_Top", new Vector3(0f, 2.5f, 54f), new Vector3(0.8f, 5f, 32f), ColorHex("#2D3748"), boundaryRoot.transform);
            // Tường Đông
            CreateWallSegment("Bound_East_Bot", new Vector3(60f, 2.5f, 16f), new Vector3(0.8f, 5f, 32f), ColorHex("#2D3748"), boundaryRoot.transform);
            CreateWallSegment("Bound_East_Top", new Vector3(60f, 2.5f, 54f), new Vector3(0.8f, 5f, 32f), ColorHex("#2D3748"), boundaryRoot.transform);

            // 3. CÁC PHÒNG RỖNG CÁNH TÂY & CÁNH ĐÔNG
            GameObject roomsRoot = new GameObject("Hollow_Rooms");
            roomsRoot.transform.SetParent(root.transform);

            // Cánh Tây
            CreateHollowRoom(roomsRoot.transform, "Room_LabAlpha", new Vector3(18f, 0f, 55f), 12f, 14f, 3.5f, DoorwaySide.East, DoorwaySide.South, ColorHex("#D69E2E"));
            CreateHollowRoom(roomsRoot.transform, "Room_Containment", new Vector3(18f, 0f, 38f), 10f, 10f, 3.5f, DoorwaySide.South, DoorwaySide.East, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_Decon", new Vector3(18f, 0f, 22f), 10f, 10f, 3.5f, DoorwaySide.North, DoorwaySide.East, ColorHex("#D69E2E"));
            CreateHollowRoom(roomsRoot.transform, "Room_RU1", new Vector3(18f, 0f, 10f), 10f, 8f, 3.5f, DoorwaySide.North, DoorwaySide.None, ColorHex("#A0AEC0"));

            // Cánh Đông
            CreateHollowRoom(roomsRoot.transform, "Room_Control", new Vector3(45f, 0f, 52f), 12f, 12f, 3.5f, DoorwaySide.West, DoorwaySide.South, ColorHex("#A0AEC0"));
            CreateHollowRoom(roomsRoot.transform, "Room_Transformer", new Vector3(45f, 0f, 35f), 12f, 12f, 3.5f, DoorwaySide.West, DoorwaySide.North, ColorHex("#ED8936"));
            CreateHollowRoom(roomsRoot.transform, "Room_Cooling", new Vector3(45f, 0f, 20f), 10f, 8f, 3.5f, DoorwaySide.West, DoorwaySide.None, ColorHex("#D69E2E"));
            CreateHollowRoom(roomsRoot.transform, "Room_Distribution", new Vector3(45f, 0f, 10f), 10f, 8f, 3.5f, DoorwaySide.North, DoorwaySide.West, ColorHex("#ED8936"));

            // 4. HÀNH LANG XUYÊN TÂM NỐI 2 CỔNG
            GameObject corridorsRoot = new GameObject("Corridors");
            corridorsRoot.transform.SetParent(root.transform);
            CreateCorridor(corridorsRoot.transform, "Corridor_MainCrossway", new Vector3(30f, 0.02f, 35f), new Vector3(58f, 0.04f, 4f));
            CreateCorridor(corridorsRoot.transform, "Corridor_WestSpine", new Vector3(8f, 0.02f, 35f), new Vector3(4f, 0.04f, 50f));
            CreateCorridor(corridorsRoot.transform, "Corridor_EastSpine", new Vector3(55f, 0.02f, 35f), new Vector3(4f, 0.04f, 50f));

            // 5. 6 MÁY PHÁT ĐIỆN
            GameObject genRoot = new GameObject("Generators");
            genRoot.transform.SetParent(root.transform);
            CreateGeneratorNode(genRoot.transform, "Gen_1_LabAlpha", new Vector3(18f, 0.8f, 55f), 1);
            CreateGeneratorNode(genRoot.transform, "Gen_2_Containment", new Vector3(18f, 0.8f, 38f), 2);
            CreateGeneratorNode(genRoot.transform, "Gen_3_Decon", new Vector3(18f, 0.8f, 22f), 3);
            CreateGeneratorNode(genRoot.transform, "Gen_4_Control", new Vector3(45f, 0.8f, 52f), 4);
            CreateGeneratorNode(genRoot.transform, "Gen_5_Transformer", new Vector3(45f, 0.8f, 35f), 5);
            CreateGeneratorNode(genRoot.transform, "Gen_6_Distrib", new Vector3(45f, 0.8f, 10f), 6);

            // 6. 2 CỬA THOÁT (Tây & Đông)
            GameObject gatesRoot = new GameObject("Exit_Gates");
            gatesRoot.transform.SetParent(root.transform);
            CreateGateNode(gatesRoot.transform, "Gate_WestGate", new Vector3(0f, 2f, 35f), "WEST GATE");
            CreateGateNode(gatesRoot.transform, "Gate_EastGate", new Vector3(60f, 2f, 35f), "EAST GATE");

            // 7. Auto-Bake NavMesh (Package com.unity.ai.navigation)
            NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
            surface.BuildNavMesh();

            MapEditorTools.SetupMapSpawnPoints();

            Debug.Log("<color=#50E3C2>[OUTBREAK] Đã sinh xong Map 2: Phòng rỗng, có cửa vào, có cửa sổ kiting, tường biên và ĐÃ BAKE NAVMESH TỰ ĐỘNG!</color>");
            Selection.activeGameObject = root;
        }

        // ── CORE ROOM BUILDER (Tạo phòng rỗng có 4 tường, có cửa ra vào rộng 2.5m và cửa sổ kiting) ──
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
                // Cắt 1 khoảng cửa ra vào rộng 2.5m ở giữa
                float doorWidth = 2.5f;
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
                float winWidth = 2.0f;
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
            genBody.transform.localScale = new Vector3(1.6f, 0.8f, 1.6f);
            SetColor(genBody, ColorHex("#ECC94B"), "Generator_Yellow");

            GameObject lightTop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lightTop.name = "WarningLight_Red";
            lightTop.transform.SetParent(genRoot.transform);
            lightTop.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            lightTop.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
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
            gate.transform.localScale = new Vector3(3f, 4f, 5f);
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
