using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
#if UNITY_AI_NAVIGATION
using Unity.AI.Navigation;
#endif

namespace OUTBREAK.Editor
{
    /// <summary>
    /// Công cụ Editor OUTBREAK - Quản lý và Spawn NPC Khối Vuông Tuần Tra & Né Player
    /// Tích hợp trực tiếp vào thanh Menu chính của Unity: OUTBREAK > NPC
    /// </summary>
    public static class NPCEditorMenu
    {
        private const string PREFAB_PATH = "Assets/Prefab/NPC/NPC_CubePatrol.prefab";
        private const string ATTACK_PREFAB_PATH = "Assets/Prefab/NPC/NPC_Attack_Cube.prefab";
        private const string MATERIAL_PATH = "Assets/Materials/NPC/Mat_NPC_Cube.mat";
        private const string ROBOT_PREFAB_PATH = "Assets/Prefab/NPC/NPC_Robot.prefab";
        private const string ROBOT_PATH_PREFAB_PATH = "Assets/Prefab/NPC/NPC_Robot_Path.prefab";
        private const string FINDING_PATH_PREFAB_PATH = "Assets/Prefab/NPC/NPC_Finding_Path.prefab";

        // ══════════════════════════════════════════════════════════════════════
        // ── MENU ROBOT: SPAWN NPC_ROBOT & PATHS ───────────────────────────────
        // ══════════════════════════════════════════════════════════════════════
        [MenuItem("OUTBREAK/NPC/Robot - 1. Spawn NPC_Robot vào Scene", false, 10)]
        public static void SpawnNPCRobot()
        {
            Vector3 pos = GetRecommendedSpawnPosition();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ROBOT_PREFAB_PATH);
            if (prefab != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.transform.position = pos;
                Undo.RegisterCreatedObjectUndo(instance, "Spawn NPC_Robot");
                Selection.activeGameObject = instance;
                Debug.Log("[OUTBREAK] Đã đặt NPC_Robot vào Scene!", instance);
            }
        }

        [MenuItem("OUTBREAK/NPC/Robot - 2. Đặt NPC_Robot_Path vào Scene", false, 11)]
        public static void SpawnNPCRobotPath()
        {
            Vector3 pos = GetRecommendedSpawnPosition();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ROBOT_PATH_PREFAB_PATH);
            if (prefab != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.transform.position = pos;
                Undo.RegisterCreatedObjectUndo(instance, "Spawn NPC_Robot_Path");
                Selection.activeGameObject = instance;
                Debug.Log("[OUTBREAK] Đã đặt NPC_Robot_Path vào Scene!", instance);
            }
        }

        [MenuItem("OUTBREAK/NPC/Robot - 3. Đặt NPC_Finding_Path vào Scene", false, 12)]
        public static void SpawnNPCFindingPath()
        {
            Vector3 pos = GetRecommendedSpawnPosition();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FINDING_PATH_PREFAB_PATH);
            if (prefab != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.transform.position = pos;
                Undo.RegisterCreatedObjectUndo(instance, "Spawn NPC_Finding_Path");
                Selection.activeGameObject = instance;
                Debug.Log("[OUTBREAK] Đã đặt NPC_Finding_Path vào Scene!", instance);
            }
        }

        [MenuItem("OUTBREAK/NPC/Robot - 4. Thêm NPCRobotManager vào Scene nếu chưa có", false, 13)]
        public static void EnsureNPCRobotManager()
        {
            NPCRobotManager mgr = Object.FindAnyObjectByType<NPCRobotManager>();
            if (mgr == null)
            {
                GameObject go = new GameObject("NPC_Robot_Manager");
                mgr = go.AddComponent<NPCRobotManager>();
                Undo.RegisterCreatedObjectUndo(go, "Create NPCRobotManager");
                Selection.activeGameObject = go;
                Debug.Log("[OUTBREAK] Đã tạo NPC_Robot_Manager trong Scene!", go);
            }
            else
            {
                Debug.Log("[OUTBREAK] Scene đã có NPC_Robot_Manager.", mgr);
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // ── MENU ITEM 1: SPAWN NPC KHỐI VUÔNG ──────────────────────────────
        // ══════════════════════════════════════════════════════════════════════
        [MenuItem("OUTBREAK/NPC/1. Spawn NPC Khối Vuông (Tuần Tra & Né Player)", false, 1)]
        [MenuItem("OUTBREAK/NPC - Spawn Khối Vuông Tuần Tra & Né Player", false, 50)]
        public static void SpawnNPCCube()
        {
            Vector3 spawnPos = GetRecommendedSpawnPosition();

            GameObject npcInstance = null;
            GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);

            if (prefabAsset != null)
            {
                npcInstance = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset);
                npcInstance.transform.position = spawnPos;
                npcInstance.transform.rotation = Quaternion.identity;
            }
            else
            {
                // Fallback tạo thủ công nếu chưa có prefab
                npcInstance = CreateNPCCubeGameObject(spawnPos);
            }

            if (npcInstance != null)
            {
                // Đảm bảo có script NPCCubePatrol
                NPCCubePatrol patrolComp = npcInstance.GetComponent<NPCCubePatrol>();
                if (patrolComp == null)
                {
                    patrolComp = npcInstance.AddComponent<NPCCubePatrol>();
                }

                // Gán Material nếu có
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(MATERIAL_PATH);
                if (mat != null)
                {
                    Renderer rend = npcInstance.GetComponentInChildren<Renderer>();
                    if (rend != null) rend.sharedMaterial = mat;
                }

                // Tự động tìm NPCPatrolPath trong scene nếu có sẵn
                NPCPatrolPath existingPath = Object.FindAnyObjectByType<NPCPatrolPath>();
                if (existingPath != null)
                {
                    SerializedObject so = new SerializedObject(patrolComp);
                    SerializedProperty pathProp = so.FindProperty("_patrolPath");
                    if (pathProp != null && pathProp.objectReferenceValue == null)
                    {
                        pathProp.objectReferenceValue = existingPath.transform;
                        so.ApplyModifiedProperties();
                    }
                }

                // Đăng ký Undo và chọn đối tượng trong Hierarchy
                Undo.RegisterCreatedObjectUndo(npcInstance, "Spawn NPC Cube");
                Selection.activeGameObject = npcInstance;
                EditorGUIUtility.PingObject(npcInstance);

                // Focus Camera vào NPC vừa tạo
                if (SceneView.lastActiveSceneView != null)
                {
                    SceneView.lastActiveSceneView.FrameSelected();
                    SceneView.lastActiveSceneView.ShowNotification(new GUIContent("⭐ Đã tạo NPC Khối Vuông thành công!"));
                }

                EditorSceneManager.MarkSceneDirty(npcInstance.scene);

                Debug.Log($"<color=#00FFAA><b>[OUTBREAK]</b> Đã tạo thành công <b>NPC Khối Vuông (NPC_CubePatrol)</b> tại tọa độ {spawnPos}!</color>\n" +
                          $"• Trạng thái: Tự động tuần tra quanh map.\n" +
                          $"• Khi phát hiện người chơi: Giật mình, né chạy và tìm vật cản/góc khuất để lẩn trốn.", npcInstance);

                EditorUtility.DisplayDialog(
                    "OUTBREAK - NPC Khối Vuông",
                    $"Đã tạo thành công NPC Khối Vuông (NPC_CubePatrol) trong Scene tại tọa độ:\n{spawnPos}\n\n" +
                    "Hành vi AI:\n" +
                    "1. Tuần tra tự động vòng quanh bản đồ.\n" +
                    "2. Khi thấy người chơi: Nhảy giật mình, đổi màu và tự né dạt ra xa.\n" +
                    "3. Tìm kiếm góc khuất sau vật chắn (tường/thùng hàng) để lẩn trốn an toàn.\n" +
                    "4. Khi người chơi đi xa: Tự động tiếp tục tuần tra bình thường.",
                    "Đã hiểu"
                );
            }
        }

        [MenuItem("OUTBREAK/NPC/4. Đặt NPC Attack Cube (Bất tử)", false, 4)]
        public static void PlaceNPCAttackCube()
        {
            GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ATTACK_PREFAB_PATH);
            if (prefabAsset == null)
            {
                Debug.LogError($"[OUTBREAK] Không tìm thấy prefab: {ATTACK_PREFAB_PATH}");
                return;
            }

            GameObject npc = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset);
            npc.transform.position = GetRecommendedSpawnPosition();
            npc.transform.rotation = Quaternion.identity;
            npc.name = "NPC_Attack_Cube";

            NPCWatchingPath movement = npc.GetComponent<NPCWatchingPath>();
            if (movement != null) movement.EnableMapPatrol();
            NPCubeAttackInitialize(npc);

            Undo.RegisterCreatedObjectUndo(npc, "Place NPC Attack Cube");
            Selection.activeGameObject = npc;
            EditorGUIUtility.PingObject(npc);
            EditorSceneManager.MarkSceneDirty(npc.scene);
            Debug.Log("[OUTBREAK] Đã đặt NPC_Attack_Cube. Khi Play: NPC sẽ tuần tra, rồi chọn ngẫu nhiên làm choáng hoặc bắt giữ người chơi.", npc);
        }

        [MenuItem("OUTBREAK/NPC/5. Đặt điểm giam NPC", false, 5)]
        public static void PlaceNPCDetentionPoint()
        {
            GameObject existing = GameObject.Find("NPC_Detention_Point");
            if (existing != null)
            {
                Selection.activeGameObject = existing;
                EditorGUIUtility.PingObject(existing);
                return;
            }

            GameObject point = new GameObject("NPC_Detention_Point");
            point.transform.position = GetRecommendedSpawnPosition();
            Undo.RegisterCreatedObjectUndo(point, "Place NPC Detention Point");
            Selection.activeGameObject = point;
            EditorSceneManager.MarkSceneDirty(point.scene);
            Debug.Log("[OUTBREAK] Đã tạo NPC_Detention_Point. Di chuyển object này đến phòng/khu vực muốn nhốt người chơi.", point);
        }

        private static void NPCubeAttackInitialize(GameObject npc)
        {
            NPCCubeAttack attack = npc.GetComponent<NPCCubeAttack>();
            if (attack != null) attack.InitializeAsPlacedAttackNPC();
        }

        [MenuItem("OUTBREAK/NPC/6. Tạo & gán đường đi cho NPC Attack Cube", false, 6)]
        public static void CreateAndAssignAttackCubePath()
        {
            NPCWatchingPath[] attackPaths;
            if (Selection.activeGameObject != null && Selection.activeGameObject.GetComponent<NPCCubeAttack>() != null)
                attackPaths = new[] { Selection.activeGameObject.GetComponent<NPCWatchingPath>() };
            else
                attackPaths = Object.FindObjectsByType<NPCWatchingPath>(FindObjectsSortMode.None);

            var validAttackPaths = new System.Collections.Generic.List<NPCWatchingPath>();
            foreach (NPCWatchingPath path in attackPaths)
                if (path != null && path.GetComponent<NPCCubeAttack>() != null) validAttackPaths.Add(path);

            if (validAttackPaths.Count == 0)
            {
                EditorUtility.DisplayDialog("OUTBREAK", "Hãy chọn NPC_Attack_Cube trong Hierarchy hoặc đặt nó vào Scene trước.", "Đã hiểu");
                return;
            }

            GetMapRouteBounds(out Vector3 center, out Vector2 size);
            GameObject routeRoot = new GameObject(GetNextAttackCubePathName());
            NPCWatchingPath route = routeRoot.AddComponent<NPCWatchingPath>();
            route.GenerateRectangleWatchPoints(center, size.x, size.y);

            foreach (NPCWatchingPath path in validAttackPaths)
            {
                path.GetComponent<NPCCubeAttack>()?.SetPatrolPath(routeRoot.transform);
            }

            Undo.RegisterCreatedObjectUndo(routeRoot, "Create NPC Attack Cube Path");
            Selection.activeGameObject = routeRoot;
            EditorSceneManager.MarkSceneDirty(routeRoot.scene);
            Debug.Log($"[OUTBREAK] Đã tạo {routeRoot.name} (NPCWatchingPath) và gán cho {validAttackPaths.Count} NPC_Attack_Cube.", routeRoot);
        }

        // ══════════════════════════════════════════════════════════════════════
        // ── MENU ITEM 7: TẠO ATTACKCUBE_FINDINGRANDOMPATH ─────────────────────
        // ══════════════════════════════════════════════════════════════════════
        [MenuItem("OUTBREAK/NPC/7. Tạo AttackCube_FindingRandomPath (Đường Lang Thang Sau Tấn Công)", false, 7)]
        public static void CreateFindingRandomPath()
        {
            Vector3 spawnPos = GetRecommendedSpawnPosition();
            spawnPos.y = 0f;

            // Đặt tên không trùng với các path đã có
            string pathName = GetNextFindingRandomPathName();
            GameObject pathRoot = new GameObject(pathName);
            pathRoot.transform.position = spawnPos;

            pathRoot.AddComponent<AttackCube_FindingRandomPath>();

            // Tạo 4 waypoint hình chữ nhật mặc định để user thấy ngay
            CreateDefaultFindingWaypoints(pathRoot, spawnPos, 16f, 16f);

            Undo.RegisterCreatedObjectUndo(pathRoot, "Create AttackCube FindingRandomPath");
            Selection.activeGameObject = pathRoot;
            EditorGUIUtility.PingObject(pathRoot);

            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.FrameSelected();
                SceneView.lastActiveSceneView.ShowNotification(new GUIContent("✅ Đã tạo AttackCube_FindingRandomPath!"));
            }

            EditorSceneManager.MarkSceneDirty(pathRoot.scene);

            Debug.Log(
                $"[OUTBREAK] Đã tạo <b>{pathName}</b> (AttackCube_FindingRandomPath) tại {spawnPos}.\n" +
                "• Kéo thả Waypoint con để điều chỉnh đường đi tùy ý.\n" +
                "• Bật/tắt 'Is Closed Loop' trên component để NPC vòng lại hoặc đảo chiều.\n" +
                "• NPC_Attack_Cube sẽ tự tìm path này gần nhất sau mỗi lần tấn công.",
                pathRoot);

            EditorUtility.DisplayDialog(
                "OUTBREAK – AttackCube_FindingRandomPath",
                $"Đã tạo: {pathName}\n\n" +
                "Hướng dẫn:\n" +
                "1. Kéo các Waypoint con (Waypoint_1 … Waypoint_4) đến vị trí mong muốn.\n" +
                "2. Thêm/xóa Waypoint con tùy ý để tạo đường đi phức tạp hơn.\n" +
                "3. Bật 'Is Closed Loop' = True → NPC đi vòng lại.\n" +
                "   Bật 'Is Closed Loop' = False → NPC đảo chiều khi hết đường.\n\n" +
                "NPC_Attack_Cube sẽ tự vào path này gần nhất sau khi tấn công, " +
                "rồi tìm NPC_AttackCube_Path ngẫu nhiên để tiếp tục tuần tra.",
                "Đã hiểu"
            );
        }

        private static string GetNextFindingRandomPathName()
        {
            const string baseName = "AttackCube_FindingRandomPath";
            if (GameObject.Find(baseName) == null) return baseName;
            for (int i = 1; i < 64; i++)
            {
                string candidate = $"{baseName} ({i})";
                if (GameObject.Find(candidate) == null) return candidate;
            }
            return $"{baseName} ({System.DateTime.Now.Ticks})";
        }

        private static void CreateDefaultFindingWaypoints(GameObject root, Vector3 center, float width, float length)
        {
            float hx = width * 0.5f;
            float hz = length * 0.5f;
            Vector3[] corners =
            {
                center + new Vector3(-hx, 0f, -hz),
                center + new Vector3( hx, 0f, -hz),
                center + new Vector3( hx, 0f,  hz),
                center + new Vector3(-hx, 0f,  hz)
            };

            for (int i = 0; i < corners.Length; i++)
            {
                GameObject wp = new GameObject($"Waypoint_{i + 1}");
                wp.transform.SetParent(root.transform, true);
                wp.transform.position = corners[i];
            }
        }

        private static string GetNextAttackCubePathName()
        {
            const string baseName = "NPC_AttackCube_Path";
            if (GameObject.Find(baseName) == null) return baseName;
            for (int i = 1; i < 64; i++)
            {
                string candidate = $"{baseName} ({i})";
                if (GameObject.Find(candidate) == null) return candidate;
            }
            return $"{baseName} ({System.DateTime.Now.Ticks})";
        }

        private static void GetMapRouteBounds(out Vector3 center, out Vector2 size)
        {
            center = Vector3.zero;
            size = new Vector2(30f, 30f);
            Renderer[] renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            bool found = false;
            Bounds mapBounds = default;
            foreach (Renderer renderer in renderers)
            {
                if (!renderer.gameObject.activeInHierarchy) continue;
                Bounds bounds = renderer.bounds;
                if (bounds.size.x * bounds.size.z < 100f) continue;
                if (!found) { mapBounds = bounds; found = true; }
                else mapBounds.Encapsulate(bounds);
            }
            if (!found) return;

            center = mapBounds.center;
            size = new Vector2(Mathf.Max(8f, mapBounds.size.x * 0.7f), Mathf.Max(8f, mapBounds.size.z * 0.7f));
        }

        // ══════════════════════════════════════════════════════════════════════
        // ── MENU ITEM 2: TẠO TUYẾN ĐƯỜNG TUẦN TRA (PATROL PATH) ──────────────
        // ══════════════════════════════════════════════════════════════════════
        [MenuItem("OUTBREAK/NPC/2. Tạo Tuyến Đường Tuần Tra Mẫu (Patrol Path Waypoints)", false, 2)]
        public static void CreatePatrolPath()
        {
            Vector3 center = GetRecommendedSpawnPosition();
            center.y = 0f;

            GameObject pathRoot = new GameObject("NPC_PatrolPath_Route");
            pathRoot.transform.position = center;

            NPCPatrolPath patrolPath = pathRoot.AddComponent<NPCPatrolPath>();
            patrolPath.GenerateRectanglePath(center, 24f, 24f);

            // Tự động gán vào NPC nếu NPC đang có trong scene
            NPCCubePatrol npc = Object.FindAnyObjectByType<NPCCubePatrol>();
            if (npc != null)
            {
                SerializedObject so = new SerializedObject(npc);
                SerializedProperty pathProp = so.FindProperty("_patrolPath");
                if (pathProp != null)
                {
                    pathProp.objectReferenceValue = pathRoot.transform;
                    so.ApplyModifiedProperties();
                }
                Debug.Log("<color=#50E3C2>[OUTBREAK] Đã tự động liên kết Tuyến đường tuần tra mới vào NPC_CubePatrol trong Scene!</color>");
            }

            Undo.RegisterCreatedObjectUndo(pathRoot, "Create NPC Patrol Path");
            Selection.activeGameObject = pathRoot;
            EditorGUIUtility.PingObject(pathRoot);

            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.FrameSelected();
                SceneView.lastActiveSceneView.ShowNotification(new GUIContent("Đã tạo Tuyến đường tuần tra 4 điểm!"));
            }

            EditorSceneManager.MarkSceneDirty(pathRoot.scene);
            Debug.Log("<color=#00FFAA><b>[OUTBREAK]</b> Đã tạo tuyến đường tuần tra với 4 Waypoints xung quanh tâm bản đồ!</color>", pathRoot);
        }

        // ══════════════════════════════════════════════════════════════════════
        // ── MENU ITEM 3: MỞ BẢNG ĐIỀU KHIỂN & CẤU HÌNH NPC ──────────────────
        // ══════════════════════════════════════════════════════════════════════
        [MenuItem("OUTBREAK/NPC/3. Bảng Quản Lý & Điều Khiển NPC (NPC Control Panel)", false, 3)]
        public static void OpenNPCWindow()
        {
            NPCEditorWindow.ShowWindow();
        }

        // ══════════════════════════════════════════════════════════════════════
        // ── HELPER METHODS ──────────────────────────────────────────────────
        // ══════════════════════════════════════════════════════════════════════
        private static Vector3 GetRecommendedSpawnPosition()
        {
            Vector3 pos = Vector3.zero;

            Camera cam = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.camera : null;
            if (cam != null)
            {
                pos = cam.transform.position + cam.transform.forward * 5.0f;
            }

            // Raycast xuống tìm mặt sàn
            if (Physics.Raycast(pos + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 50f))
            {
                pos.y = hit.point.y + 0.5f;
            }
            else
            {
                pos.y = 0.5f;
            }

            return pos;
        }

        private static GameObject CreateNPCCubeGameObject(Vector3 position)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "NPC_CubePatrol";
            cube.transform.position = position;

            Rigidbody rb = cube.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MATERIAL_PATH);
            if (mat != null)
            {
                cube.GetComponent<Renderer>().sharedMaterial = mat;
            }

            cube.AddComponent<NPCCubePatrol>();
            return cube;
        }
    }

    /// <summary>
    /// Cửa sổ giao diện trực quan quản lý NPC trong Unity Editor
    /// </summary>
    public class NPCEditorWindow : EditorWindow
    {
        private Vector2 _scrollPos;

        public static void ShowWindow()
        {
            NPCEditorWindow window = GetWindow<NPCEditorWindow>("OUTBREAK NPC Panel");
            window.minSize = new Vector2(420, 520);
            window.Show();
        }

        private void OnGUI()
        {
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

            EditorGUILayout.Space(10);
            GUIStyle headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0f, 0.95f, 0.8f) }
            };
            EditorGUILayout.LabelField("OUTBREAK - QUẢN LÝ NPC KHỐI VUÔNG", headerStyle);
            EditorGUILayout.Space(5);

            EditorGUILayout.HelpBox(
                "Tính năng NPC Khối Vuông (Cube NPC AI):\n" +
                "• Đi tuần tra tự động vòng quanh bản đồ (hoặc theo Waypoint tùy chỉnh).\n" +
                "• Phát hiện tầm nhìn người chơi (Line of Sight + FOV + Tiệm cận).\n" +
                "• Tự động giật mình, né dạt và tìm góc khuất/vật chắn để lẩn trốn.",
                MessageType.Info
            );

            EditorGUILayout.Space(10);

            // Kiểm tra trạng thái NPC trong Scene
            NPCCubePatrol currentNPC = Object.FindAnyObjectByType<NPCCubePatrol>();
            NPCPatrolPath currentPath = Object.FindAnyObjectByType<NPCPatrolPath>();

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Trạng thái Scene Hiện Tại:", EditorStyles.boldLabel);
            
            if (currentNPC != null)
            {
                EditorGUILayout.LabelField($"✔ Đã có NPC: '{currentNPC.name}'", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"Vị trí: {currentNPC.transform.position}");
                if (Application.isPlaying)
                {
                    EditorGUILayout.LabelField($"Trạng thái Runtime: {currentNPC.CurrentState}");
                }
            }
            else
            {
                EditorGUILayout.LabelField("⚠ Chưa có NPC nào trong Scene.", EditorStyles.miniBoldLabel);
            }

            if (currentPath != null)
            {
                EditorGUILayout.LabelField($"✔ Tuyến đường tuần tra: {currentPath.WaypointCount} Waypoints");
            }
            else
            {
                EditorGUILayout.LabelField("ℹ Chưa có tuyến đường tuần tra (NPC sẽ tự động đi quanh viền map).");
            }

            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(15);
            EditorGUILayout.LabelField("Thao Tác Nhanh:", EditorStyles.boldLabel);

            // Nút Spawn NPC
            GUI.backgroundColor = new Color(0.1f, 0.8f, 0.5f);
            if (GUILayout.Button("⭐ Spawn NPC Khối Vuông Vào Scene", GUILayout.Height(38)))
            {
                NPCEditorMenu.SpawnNPCCube();
            }

            GUI.backgroundColor = new Color(0.2f, 0.65f, 0.9f);
            if (GUILayout.Button("🗺️ Tạo Tuyến Đường Tuần Tra Mẫu (Patrol Path)", GUILayout.Height(32)))
            {
                NPCEditorMenu.CreatePatrolPath();
            }

            GUI.backgroundColor = Color.white;
            EditorGUILayout.Space(5);

            if (currentNPC != null)
            {
                if (GUILayout.Button("🎯 Chọn & Focus Camera vào NPC", GUILayout.Height(28)))
                {
                    Selection.activeGameObject = currentNPC.gameObject;
                    SceneView.lastActiveSceneView?.FrameSelected();
                }
            }

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Điều Hướng & NavMesh:", EditorStyles.boldLabel);

            if (GUILayout.Button("🧭 Tự động Bake NavMesh cho Scene Hiện Tại", GUILayout.Height(30)))
            {
                ProceduralMapGenerator.BakeCurrentSceneNavMesh();
            }

            EditorGUILayout.Space(15);
            EditorGUILayout.HelpBox(
                "Mẹo kiểm tra:\n" +
                "1. Nhấn Play trong Unity Editor.\n" +
                "2. Khối vuông sẽ tự động di chuyển nhấp nhô tuần tra quanh map.\n" +
                "3. Điều khiển nhân vật Player lại gần: Khối vuông sẽ nhảy giật mình, chuyển sang màu đỏ cam và tháo chạy né tránh ra góc khuất.\n" +
                "4. Khi người chơi đi xa: Khối vuông sẽ đổi màu xanh và tiếp tục tuần tra.",
                MessageType.None
            );

            EditorGUILayout.EndScrollView();
        }
    }
}
