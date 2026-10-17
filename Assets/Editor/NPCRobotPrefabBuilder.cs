#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using Fusion;
using OUTBREAK.NPC;

namespace OUTBREAK.Editor
{
    /// <summary>
    /// Công cụ Editor tự động tạo các Prefab:
    /// 1. NPC_Robot.prefab (Mô hình Robot 3D ghép từ nhiều khối hình, Rigidbody, Collider, NetworkObject, NetworkTransform, NPCRobot)
    /// 2. NPC_Robot_Path.prefab (Lộ trình tuần tra có sẵn 4 waypoints mẫu)
    /// 3. NPC_Finding_Path.prefab (Lộ trình trung gian kết nối có sẵn 3 waypoints mẫu)
    /// TUYỆT ĐỐI KHÔNG CHỈNH SỬA SCENE VÀ KHÔNG TẠO CANVAS BẰNG CODE.
    /// </summary>
    public static class NPCRobotPrefabBuilder
    {
        private const string PrefabDir = "Assets/Prefab/NPC";
        private const string RobotPrefabPath = "Assets/Prefab/NPC/NPC_Robot.prefab";
        private const string RobotPathPrefabPath = "Assets/Prefab/NPC/NPC_Robot_Path.prefab";
        private const string FindingPathPrefabPath = "Assets/Prefab/NPC/NPC_Finding_Path.prefab";

        [InitializeOnLoadMethod]
        private static void OnEditorReload()
        {
            EditorApplication.delayCall += () =>
            {
                bool missingRobot = !File.Exists(RobotPrefabPath);
                bool missingPath = !File.Exists(RobotPathPrefabPath);
                bool missingFinding = !File.Exists(FindingPathPrefabPath);

                if (missingRobot || missingPath || missingFinding)
                {
                    BuildAllPrefabs();
                }
            };
        }

        [MenuItem("OUTBREAK/NPC/Tạo Prefab NPC_Robot & Paths", false, 1)]
        public static void MenuBuildAllPrefabs()
        {
            BuildAllPrefabs();
            EditorUtility.DisplayDialog("OUTBREAK NPC Robot", "Đã tạo thành công các Prefab:\n- NPC_Robot.prefab\n- NPC_Robot_Path.prefab\n- NPC_Finding_Path.prefab\ntại thư mục Assets/Prefab/NPC/", "OK");
        }

        public static void BuildAllPrefabs()
        {
            if (!Directory.Exists(PrefabDir))
            {
                Directory.CreateDirectory(PrefabDir);
            }

            BuildRobotPathPrefab();
            BuildFindingPathPrefab();
            BuildRobotPrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=cyan>[NPCRobotPrefabBuilder] Đã hoàn tất khởi tạo các Prefab NPC_Robot, NPC_Robot_Path, NPC_Finding_Path!</color>");
        }

        private static void BuildRobotPrefab()
        {
            // 1. Tạo Root GameObject
            GameObject root = new GameObject("NPC_Robot");
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;

            // Load vật liệu cơ bản nếu có
            Material steelMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Steel_BaseColor.mat");
            Material tealMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Teal_BaseColor.mat");
            if (steelMat == null) steelMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/NPC/Mat_NPC_Cube.mat");

            // 2. Tạo hình thể Robot từ nhiều khối 3D Shape
            // A. Khối đế di chuyển (Bánh lăn/Tracks chassis)
            GameObject chassis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chassis.name = "Chassis_Base";
            chassis.transform.SetParent(root.transform);
            chassis.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            chassis.transform.localScale = new Vector3(0.9f, 0.35f, 0.9f);
            RemovePrimitiveCollider(chassis);
            if (steelMat != null) chassis.GetComponent<Renderer>().sharedMaterial = steelMat;

            // B. Khối thân (Torso)
            GameObject torso = GameObject.CreatePrimitive(PrimitiveType.Cube);
            torso.name = "Torso_Body";
            torso.transform.SetParent(root.transform);
            torso.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            torso.transform.localScale = new Vector3(0.75f, 0.7f, 0.6f);
            RemovePrimitiveCollider(torso);
            if (steelMat != null) torso.GetComponent<Renderer>().sharedMaterial = steelMat;

            // C. Khối đầu (Head Unit)
            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            head.name = "Head_Unit";
            head.transform.SetParent(root.transform);
            head.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            head.transform.localScale = new Vector3(0.5f, 0.4f, 0.45f);
            RemovePrimitiveCollider(head);
            if (steelMat != null) head.GetComponent<Renderer>().sharedMaterial = steelMat;

            // D. Mắt cảm biến quang học (Sensor Visor)
            GameObject visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visor.name = "Sensor_Visor";
            visor.transform.SetParent(root.transform);
            visor.transform.localPosition = new Vector3(0f, 1.32f, 0.23f);
            visor.transform.localScale = new Vector3(0.42f, 0.12f, 0.06f);
            RemovePrimitiveCollider(visor);
            if (tealMat != null) visor.GetComponent<Renderer>().sharedMaterial = tealMat;

            // E. Cột ăng-ten thu nhận sóng DCA
            GameObject antenna = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            antenna.name = "Antenna_Receiver";
            antenna.transform.SetParent(root.transform);
            antenna.transform.localPosition = new Vector3(0.18f, 1.62f, 0f);
            antenna.transform.localScale = new Vector3(0.04f, 0.25f, 0.04f);
            RemovePrimitiveCollider(antenna);
            if (steelMat != null) antenna.GetComponent<Renderer>().sharedMaterial = steelMat;

            // F. Cánh tay cơ khí trái & phải
            GameObject leftArm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leftArm.name = "Arm_Left";
            leftArm.transform.SetParent(root.transform);
            leftArm.transform.localPosition = new Vector3(-0.46f, 0.72f, 0.05f);
            leftArm.transform.localScale = new Vector3(0.16f, 0.55f, 0.16f);
            RemovePrimitiveCollider(leftArm);
            if (steelMat != null) leftArm.GetComponent<Renderer>().sharedMaterial = steelMat;

            GameObject rightArm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rightArm.name = "Arm_Right";
            rightArm.transform.SetParent(root.transform);
            rightArm.transform.localPosition = new Vector3(0.46f, 0.72f, 0.05f);
            rightArm.transform.localScale = new Vector3(0.16f, 0.55f, 0.16f);
            RemovePrimitiveCollider(rightArm);
            if (steelMat != null) rightArm.GetComponent<Renderer>().sharedMaterial = steelMat;

            // 3. Gắn Collider chính trên Root
            BoxCollider boxCol = root.AddComponent<BoxCollider>();
            boxCol.center = new Vector3(0f, 0.85f, 0f);
            boxCol.size = new Vector3(1.0f, 1.7f, 1.0f);

            // 4. Gắn Rigidbody (Kinematic)
            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            // 5. Gắn Fusion NetworkObject & NetworkTransform
            root.AddComponent<NetworkObject>();
            root.AddComponent<NetworkTransform>();

            // 6. Gắn script NPCRobot
            root.AddComponent<NPCRobot>();

            // 7. Lưu thành Prefab
            PrefabUtility.SaveAsPrefabAsset(root, RobotPrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[NPCRobotPrefabBuilder] Đã tạo thành công Prefab: {RobotPrefabPath}");
        }

        private static void BuildRobotPathPrefab()
        {
            GameObject root = new GameObject("NPC_Robot_Path");
            root.transform.position = Vector3.zero;

            var pathComp = root.AddComponent<NPCRobotPath>();

            // Tạo sẵn 4 waypoints mẫu hình vuông 6m x 6m
            Vector3[] sampleOffsets = new Vector3[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(6f, 0f, 0f),
                new Vector3(6f, 0f, 6f),
                new Vector3(0f, 0f, 6f)
            };

            for (int i = 0; i < sampleOffsets.Length; i++)
            {
                GameObject wp = new GameObject($"Waypoint_{i + 1}");
                wp.transform.SetParent(root.transform);
                wp.transform.localPosition = sampleOffsets[i];
            }

            pathComp.CollectWaypointsIfEmpty();

            PrefabUtility.SaveAsPrefabAsset(root, RobotPathPrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[NPCRobotPrefabBuilder] Đã tạo thành công Prefab: {RobotPathPrefabPath}");
        }

        private static void BuildFindingPathPrefab()
        {
            GameObject root = new GameObject("NPC_Finding_Path");
            root.transform.position = Vector3.zero;

            var findingComp = root.AddComponent<NPCFindingPath>();

            // Tạo sẵn 3 waypoints mẫu trung chuyển
            Vector3[] sampleOffsets = new Vector3[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(0f, 0f, 6f),
                new Vector3(0f, 0f, 12f)
            };

            for (int i = 0; i < sampleOffsets.Length; i++)
            {
                GameObject wp = new GameObject($"Waypoint_{i + 1}");
                wp.transform.SetParent(root.transform);
                wp.transform.localPosition = sampleOffsets[i];
            }

            findingComp.CollectWaypointsIfEmpty();

            PrefabUtility.SaveAsPrefabAsset(root, FindingPathPrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[NPCRobotPrefabBuilder] Đã tạo thành công Prefab: {FindingPathPrefabPath}");
        }

        private static void RemovePrimitiveCollider(GameObject go)
        {
            if (go == null) return;
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }
        }
    }
}
#endif
