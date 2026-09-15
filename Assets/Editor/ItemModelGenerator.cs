using System.IO;
using UnityEditor;
using UnityEngine;

namespace OUTBREAK.Editor
{
    public class ItemModelEditorWindow : EditorWindow
    {
        [MenuItem("OUTBREAK/Items/Item 3D Models Builder Window", false, 1)]
        public static void ShowWindow()
        {
            var window = GetWindow<ItemModelEditorWindow>("Item 3D Builder");
            window.minSize = new Vector2(420, 480);
            window.Show();
        }

        private void OnGUI()
        {
            GUILayout.Space(10);
            GUIStyle headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 15,
                normal = { textColor = new Color(0.2f, 0.9f, 0.6f) }
            };

            EditorGUILayout.LabelField("OUTBREAK - ITEM 3D MODEL BUILDER", headerStyle);
            EditorGUILayout.HelpBox(
                "Công cụ tự động chuyển đổi các khối vuông (Cube) tạm thời thành hình khối 3D chi tiết hoàn chỉnh:\n" +
                "• 🔴 Medkit: Vali cứu thương, quai xách, chữ thập trắng, nẹp góc & khóa kim loại.\n" +
                "• 🟡 Key: Chìa khóa cổ điển, đầu khuyên tròn rỗng, trục dài & răng cưa cơ khí.\n" +
                "• 🟢 Vaccine: Ống tiêm thủy tinh, dịch phát quang, pít-tông trắng & kim tiêm thép.\n" +
                "• ⚪ Adrenaline: Bút tiêm tự động (EpiPen), đai cao su, nắp an toàn cam & chốt giật.\n" +
                "• 🔵 Core: Lõi Bio-Energy phát quang, nắp công nghiệp 2 đầu & 4 cột giàn bảo vệ.",
                MessageType.Info);

            GUILayout.Space(12);

            GUI.backgroundColor = new Color(0.2f, 0.85f, 0.5f);
            if (GUILayout.Button("⚡ TẠO / NÂNG CẤP TOÀN BỘ 5 ITEM 3D PREFABS", GUILayout.Height(40)))
            {
                ItemModelGenerator.BuildAllItemModels();
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Space(15);
            EditorGUILayout.LabelField("Tạo riêng từng Item:", EditorStyles.boldLabel);

            DrawItemRow("🔴 Hộp Cứu Thương (Medkit)", "Assets/Prefab/Invertory/Medkit.prefab", ItemModelGenerator.BuildMedkit);
            DrawItemRow("🟡 Chìa Khóa (Key)", "Assets/Prefab/Invertory/Key.prefab", ItemModelGenerator.BuildKey);
            DrawItemRow("🟢 Ống Tiêm Vaccine (Vaccine)", "Assets/Prefab/Invertory/Vaccine.prefab", ItemModelGenerator.BuildVaccine);
            DrawItemRow("⚪ Ống Tiêm Adrenaline (Adrenaline)", "Assets/Prefab/Invertory/Adrenaline.prefab", ItemModelGenerator.BuildAdrenaline);
            DrawItemRow("🔵 Lõi Năng Lượng (Core)", "Assets/Prefab/Invertory/Core.prefab", ItemModelGenerator.BuildCore);
        }

        private void DrawItemRow(string label, string prefabPath, System.Action buildAction)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(label, GUILayout.Width(220));
            if (GUILayout.Button("Rebuild", GUILayout.Width(70)))
            {
                buildAction?.Invoke();
            }
            if (GUILayout.Button("Ping", GUILayout.Width(50)))
            {
                var obj = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (obj != null) EditorGUIUtility.PingObject(obj);
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    [InitializeOnLoad]
    public static class ItemModelGenerator
    {
        private const string SESSION_KEY = "OUTBREAK_ITEM_MODELS_BUILT_V1";

        static ItemModelGenerator()
        {
            EditorApplication.delayCall += () =>
            {
                if (!SessionState.GetBool(SESSION_KEY, false))
                {
                    SessionState.SetBool(SESSION_KEY, true);
                    BuildAllItemModels();
                }
            };
        }

        [MenuItem("OUTBREAK/Items/Rebuild All 5 Item 3D Models", false, 10)]
        public static void BuildAllItemModels()
        {
            Debug.Log("<color=#00FF88>[ItemModelGenerator] Bắt đầu khởi tạo/nâng cấp mô hình 3D cho 5 Items...</color>");

            // 1. Tạo hoặc tải các vật liệu cần thiết
            var matMedkitRed   = GetOrCreateMaterial("Assets/Materials/MapBlockout/Mat_Item_Medkit_Red.mat", new Color(0.9f, 0.15f, 0.15f), 0.1f, 0.6f);
            var matWhite       = GetOrCreateMaterial("Assets/Materials/MapBlockout/Mat_Mat_Ambulance_White.mat", new Color(0.95f, 0.95f, 0.95f), 0.05f, 0.8f);
            var matVaccineTeal = GetOrCreateMaterial("Assets/Materials/MapBlockout/Mat_Item_Vaccine_Teal.mat", new Color(0.1f, 0.8f, 0.7f), 0.1f, 0.9f);
            var matDark        = GetOrCreateMaterial("Assets/Materials/MapBlockout/Mat_Ground_Dark.mat", new Color(0.15f, 0.15f, 0.17f), 0.5f, 0.4f);
            
            var matGold        = GetOrCreateMaterial("Assets/Materials/Items/Mat_Item_Key_Gold.mat", new Color(1.0f, 0.82f, 0.22f), 0.92f, 0.85f);
            var matSilver      = GetOrCreateMaterial("Assets/Materials/Items/Mat_Item_Metal_Silver.mat", new Color(0.85f, 0.87f, 0.90f), 0.95f, 0.85f);
            var matOrange      = GetOrCreateMaterial("Assets/Materials/Items/Mat_Item_Orange.mat", new Color(1.0f, 0.45f, 0.05f), 0.1f, 0.65f);
            var matCoreGlow    = GetOrCreateMaterial("Assets/Materials/Items/Mat_Item_Core_Glow.mat", new Color(0.1f, 0.85f, 1.0f), 0.2f, 0.9f, new Color(0.2f, 1.0f, 1.0f) * 3.5f);

            // 2. Lấy built-in meshes
            Mesh cubeMesh = GetPrimitiveMesh(PrimitiveType.Cube);
            Mesh cylinderMesh = GetPrimitiveMesh(PrimitiveType.Cylinder);
            Mesh sphereMesh = GetPrimitiveMesh(PrimitiveType.Sphere);

            // 3. Xây dựng từng Prefab
            SetupMedkitPrefab(matMedkitRed, matWhite, matDark, matSilver, cubeMesh);
            SetupKeyPrefab(matGold, matDark, matSilver, cubeMesh, cylinderMesh, sphereMesh);
            SetupVaccinePrefab(matVaccineTeal, matWhite, matSilver, matCoreGlow, cubeMesh, cylinderMesh);
            SetupAdrenalinePrefab(matWhite, matDark, matOrange, matMedkitRed, cubeMesh, cylinderMesh);
            SetupCorePrefab(matCoreGlow, matVaccineTeal, matDark, matSilver, cylinderMesh);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("<color=#00FF88>[ItemModelGenerator] Hoàn thành 100%! Cả 5 Prefab Items đã được nâng cấp lên hình khối 3D chi tiết.</color>");
        }

        // ────────────────────────────── 1. MEDKIT ──────────────────────────────
        private static void SetupMedkitPrefab(Material redMat, Material whiteMat, Material darkMat, Material silverMat, Mesh cubeMesh)
        {
            string path = "Assets/Prefab/Invertory/Medkit.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) return;

            PrepareRoot(root, new Vector3(0.36f, 0.18f, 0.26f), new Vector3(0f, 0.06f, 0f));
            GameObject model = CreateModelRoot(root);

            // Cặp thân vali cứu thương
            CreatePart(model, "Case", cubeMesh, redMat, new Vector3(0f, 0.06f, 0f), Quaternion.identity, new Vector3(0.32f, 0.12f, 0.22f));

            // Chữ thập y tế trắng nổi trên mặt trên
            CreatePart(model, "Cross_Horizontal", cubeMesh, whiteMat, new Vector3(0f, 0.122f, 0f), Quaternion.identity, new Vector3(0.14f, 0.006f, 0.045f));
            CreatePart(model, "Cross_Vertical", cubeMesh, whiteMat, new Vector3(0f, 0.122f, 0f), Quaternion.identity, new Vector3(0.045f, 0.006f, 0.14f));

            // Quai xách màu đen trên đỉnh
            CreatePart(model, "Handle_Bar", cubeMesh, darkMat, new Vector3(0f, 0.155f, 0.11f), Quaternion.identity, new Vector3(0.12f, 0.015f, 0.015f));
            CreatePart(model, "Handle_Post_L", cubeMesh, darkMat, new Vector3(-0.05f, 0.135f, 0.11f), Quaternion.identity, new Vector3(0.015f, 0.03f, 0.015f));
            CreatePart(model, "Handle_Post_R", cubeMesh, darkMat, new Vector3(0.05f, 0.135f, 0.11f), Quaternion.identity, new Vector3(0.015f, 0.03f, 0.015f));

            // Khóa chốt kim loại 2 bên
            CreatePart(model, "Latch_L", cubeMesh, silverMat, new Vector3(-0.09f, 0.06f, 0.112f), Quaternion.identity, new Vector3(0.025f, 0.04f, 0.01f));
            CreatePart(model, "Latch_R", cubeMesh, silverMat, new Vector3(0.09f, 0.06f, 0.112f), Quaternion.identity, new Vector3(0.025f, 0.04f, 0.01f));

            // Nẹp góc bảo vệ
            CreatePart(model, "Corner_FL", cubeMesh, darkMat, new Vector3(-0.155f, 0.06f, 0.105f), Quaternion.identity, new Vector3(0.015f, 0.122f, 0.015f));
            CreatePart(model, "Corner_FR", cubeMesh, darkMat, new Vector3(0.155f, 0.06f, 0.105f), Quaternion.identity, new Vector3(0.015f, 0.122f, 0.015f));
            CreatePart(model, "Corner_BL", cubeMesh, darkMat, new Vector3(-0.155f, 0.06f, -0.105f), Quaternion.identity, new Vector3(0.015f, 0.122f, 0.015f));
            CreatePart(model, "Corner_BR", cubeMesh, darkMat, new Vector3(0.155f, 0.06f, -0.105f), Quaternion.identity, new Vector3(0.015f, 0.122f, 0.015f));

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ────────────────────────────── 2. KEY ─────────────────────────────────
        private static void SetupKeyPrefab(Material goldMat, Material darkMat, Material silverMat, Mesh cubeMesh, Mesh cylMesh, Mesh sphereMesh)
        {
            string path = "Assets/Prefab/Invertory/Key.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) return;

            PrepareRoot(root, new Vector3(0.14f, 0.12f, 0.28f), new Vector3(0f, 0f, 0.02f));
            GameObject model = CreateModelRoot(root);

            Quaternion rotX90 = Quaternion.Euler(90f, 0f, 0f);

            // Đầu chìa khóa (Bow) vòng tròn
            CreatePart(model, "Bow_Outer", cylMesh, goldMat, new Vector3(0f, 0f, -0.07f), Quaternion.identity, new Vector3(0.08f, 0.012f, 0.08f));
            CreatePart(model, "Bow_InnerHole", cylMesh, darkMat, new Vector3(0f, 0f, -0.07f), Quaternion.identity, new Vector3(0.04f, 0.014f, 0.04f));
            CreatePart(model, "Collar", cylMesh, goldMat, new Vector3(0f, 0f, -0.02f), Quaternion.identity, new Vector3(0.028f, 0.016f, 0.028f));

            // Thân chìa khóa dài
            CreatePart(model, "Shaft", cylMesh, goldMat, new Vector3(0f, 0f, 0.05f), rotX90, new Vector3(0.016f, 0.07f, 0.016f));
            CreatePart(model, "Tip", sphereMesh, goldMat, new Vector3(0f, 0f, 0.12f), Quaternion.identity, new Vector3(0.018f, 0.018f, 0.018f));

            // Răng chìa (Bit & cutouts)
            CreatePart(model, "Bit_Main", cubeMesh, goldMat, new Vector3(0f, -0.025f, 0.085f), Quaternion.identity, new Vector3(0.008f, 0.035f, 0.035f));
            CreatePart(model, "Bit_Tooth1", cubeMesh, goldMat, new Vector3(0f, -0.042f, 0.075f), Quaternion.identity, new Vector3(0.008f, 0.015f, 0.012f));
            CreatePart(model, "Bit_Tooth2", cubeMesh, goldMat, new Vector3(0f, -0.038f, 0.098f), Quaternion.identity, new Vector3(0.008f, 0.012f, 0.012f));

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ────────────────────────────── 3. VACCINE ─────────────────────────────
        private static void SetupVaccinePrefab(Material tealMat, Material whiteMat, Material silverMat, Material glowMat, Mesh cubeMesh, Mesh cylMesh)
        {
            string path = "Assets/Prefab/Invertory/Vaccine.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) return;

            PrepareRoot(root, new Vector3(0.12f, 0.12f, 0.32f), new Vector3(0f, 0f, 0.01f));
            GameObject model = CreateModelRoot(root);

            Quaternion rotX90 = Quaternion.Euler(90f, 0f, 0f);

            // Ống tiêm thủy tinh
            CreatePart(model, "Glass_Barrel", cylMesh, tealMat, new Vector3(0f, 0f, 0f), rotX90, new Vector3(0.044f, 0.07f, 0.044f));
            // Thuốc phát quang bên trong ống
            CreatePart(model, "Vaccine_Fluid", cylMesh, glowMat, new Vector3(0f, 0f, 0.01f), rotX90, new Vector3(0.038f, 0.05f, 0.038f));

            // Vành tì tay ở đuôi ống
            CreatePart(model, "Finger_Flange", cubeMesh, whiteMat, new Vector3(0f, 0f, -0.07f), Quaternion.identity, new Vector3(0.085f, 0.045f, 0.006f));

            // Piston đẩy thuốc
            CreatePart(model, "Plunger_Rod", cylMesh, whiteMat, new Vector3(0f, 0f, -0.11f), rotX90, new Vector3(0.016f, 0.04f, 0.016f));
            CreatePart(model, "Thumb_Press", cylMesh, whiteMat, new Vector3(0f, 0f, -0.15f), rotX90, new Vector3(0.048f, 0.004f, 0.048f));

            // Chuôi kim & Mũi kim tiêm nhọn
            CreatePart(model, "Needle_Hub", cylMesh, silverMat, new Vector3(0f, 0f, 0.075f), rotX90, new Vector3(0.022f, 0.01f, 0.022f));
            CreatePart(model, "Needle", cylMesh, silverMat, new Vector3(0f, 0f, 0.125f), rotX90, new Vector3(0.004f, 0.04f, 0.004f));

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ────────────────────────────── 4. ADRENALINE ──────────────────────────
        private static void SetupAdrenalinePrefab(Material whiteMat, Material darkMat, Material orangeMat, Material redMat, Mesh cubeMesh, Mesh cylMesh)
        {
            string path = "Assets/Prefab/Invertory/Adrenaline.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) return;

            PrepareRoot(root, new Vector3(0.12f, 0.12f, 0.28f), Vector3.zero);
            GameObject model = CreateModelRoot(root);

            Quaternion rotX90 = Quaternion.Euler(90f, 0f, 0f);

            // Thân bút tiêm tự động
            CreatePart(model, "Pen_Body", cylMesh, whiteMat, new Vector3(0f, 0f, 0f), rotX90, new Vector3(0.046f, 0.09f, 0.046f));

            // Đai cao su chống trượt màu tối
            CreatePart(model, "Rubber_Grip", cylMesh, darkMat, new Vector3(0f, 0f, 0f), rotX90, new Vector3(0.050f, 0.035f, 0.050f));

            // Vạch cảnh báo đỏ
            CreatePart(model, "Accent_Stripe", cylMesh, redMat, new Vector3(0f, 0f, 0.05f), rotX90, new Vector3(0.048f, 0.008f, 0.048f));

            // Nắp an toàn rút chốt màu cam ở đuôi
            CreatePart(model, "Safety_Cap", cylMesh, orangeMat, new Vector3(0f, 0f, -0.105f), rotX90, new Vector3(0.052f, 0.02f, 0.052f));
            CreatePart(model, "Safety_Ring", cubeMesh, orangeMat, new Vector3(0f, 0.03f, -0.105f), Quaternion.identity, new Vector3(0.012f, 0.025f, 0.012f));

            // Đầu tiêm áp lực có gờ bảo vệ
            CreatePart(model, "Injector_Cone", cylMesh, redMat, new Vector3(0f, 0f, 0.105f), rotX90, new Vector3(0.036f, 0.02f, 0.036f));
            CreatePart(model, "Needle_Aperture", cylMesh, darkMat, new Vector3(0f, 0f, 0.126f), rotX90, new Vector3(0.016f, 0.005f, 0.016f));

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ────────────────────────────── 5. CORE ────────────────────────────────
        private static void SetupCorePrefab(Material glowMat, Material tealMat, Material darkMat, Material silverMat, Mesh cylMesh)
        {
            string path = "Assets/Prefab/Invertory/Core.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) return;

            PrepareRoot(root, new Vector3(0.15f, 0.30f, 0.15f), Vector3.zero);
            GameObject model = CreateModelRoot(root);

            // Trục năng lượng plasma phát quang rực rỡ
            CreatePart(model, "Plasma_Cylinder", cylMesh, glowMat, Vector3.zero, Quaternion.identity, new Vector3(0.085f, 0.10f, 0.085f));
            CreatePart(model, "Inner_Core", cylMesh, tealMat, Vector3.zero, Quaternion.identity, new Vector3(0.04f, 0.105f, 0.04f));

            // Nắp công nghiệp dày nặng ở 2 đầu
            CreatePart(model, "Top_Cap", cylMesh, darkMat, new Vector3(0f, 0.11f, 0f), Quaternion.identity, new Vector3(0.12f, 0.02f, 0.12f));
            CreatePart(model, "Bottom_Cap", cylMesh, darkMat, new Vector3(0f, -0.11f, 0f), Quaternion.identity, new Vector3(0.12f, 0.02f, 0.12f));

            // Cực tiếp xúc điện cực trên & dưới
            CreatePart(model, "Top_Terminal", cylMesh, silverMat, new Vector3(0f, 0.132f, 0f), Quaternion.identity, new Vector3(0.06f, 0.01f, 0.06f));
            CreatePart(model, "Bottom_Terminal", cylMesh, silverMat, new Vector3(0f, -0.132f, 0f), Quaternion.identity, new Vector3(0.06f, 0.01f, 0.06f));

            // Vòng đai bảo hộ xung quanh lõi
            CreatePart(model, "Outer_Ring_Top", cylMesh, darkMat, new Vector3(0f, 0.04f, 0f), Quaternion.identity, new Vector3(0.092f, 0.006f, 0.092f));
            CreatePart(model, "Outer_Ring_Bottom", cylMesh, darkMat, new Vector3(0f, -0.04f, 0f), Quaternion.identity, new Vector3(0.092f, 0.006f, 0.092f));

            // 4 cột giàn kim loại gia cố xung quanh
            float offset = 0.052f;
            CreatePart(model, "Strut_NE", cylMesh, silverMat, new Vector3(offset, 0f, offset), Quaternion.identity, new Vector3(0.014f, 0.12f, 0.014f));
            CreatePart(model, "Strut_NW", cylMesh, silverMat, new Vector3(-offset, 0f, offset), Quaternion.identity, new Vector3(0.014f, 0.12f, 0.014f));
            CreatePart(model, "Strut_SE", cylMesh, silverMat, new Vector3(offset, 0f, -offset), Quaternion.identity, new Vector3(0.014f, 0.12f, 0.014f));
            CreatePart(model, "Strut_SW", cylMesh, silverMat, new Vector3(-offset, 0f, -offset), Quaternion.identity, new Vector3(0.014f, 0.12f, 0.014f));

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        public static void BuildMedkit()
        {
            var matMedkitRed = GetOrCreateMaterial("Assets/Materials/MapBlockout/Mat_Item_Medkit_Red.mat", new Color(0.9f, 0.15f, 0.15f), 0.1f, 0.6f);
            var matWhite     = GetOrCreateMaterial("Assets/Materials/MapBlockout/Mat_Mat_Ambulance_White.mat", new Color(0.95f, 0.95f, 0.95f), 0.05f, 0.8f);
            var matDark      = GetOrCreateMaterial("Assets/Materials/MapBlockout/Mat_Ground_Dark.mat", new Color(0.15f, 0.15f, 0.17f), 0.5f, 0.4f);
            var matSilver    = GetOrCreateMaterial("Assets/Materials/Items/Mat_Item_Metal_Silver.mat", new Color(0.85f, 0.87f, 0.90f), 0.95f, 0.85f);
            Mesh cubeMesh    = GetPrimitiveMesh(PrimitiveType.Cube);
            SetupMedkitPrefab(matMedkitRed, matWhite, matDark, matSilver, cubeMesh);
            AssetDatabase.SaveAssets();
            Debug.Log("<color=#00FF88>[ItemModelGenerator] Đã cập nhật 3D Model: Medkit (Hộp Cứu Thương)</color>");
        }

        public static void BuildKey()
        {
            var matGold       = GetOrCreateMaterial("Assets/Materials/Items/Mat_Item_Key_Gold.mat", new Color(1.0f, 0.82f, 0.22f), 0.92f, 0.85f);
            var matDark       = GetOrCreateMaterial("Assets/Materials/MapBlockout/Mat_Ground_Dark.mat", new Color(0.15f, 0.15f, 0.17f), 0.5f, 0.4f);
            var matSilver     = GetOrCreateMaterial("Assets/Materials/Items/Mat_Item_Metal_Silver.mat", new Color(0.85f, 0.87f, 0.90f), 0.95f, 0.85f);
            Mesh cubeMesh     = GetPrimitiveMesh(PrimitiveType.Cube);
            Mesh cylinderMesh = GetPrimitiveMesh(PrimitiveType.Cylinder);
            Mesh sphereMesh   = GetPrimitiveMesh(PrimitiveType.Sphere);
            SetupKeyPrefab(matGold, matDark, matSilver, cubeMesh, cylinderMesh, sphereMesh);
            AssetDatabase.SaveAssets();
            Debug.Log("<color=#00FF88>[ItemModelGenerator] Đã cập nhật 3D Model: Key (Chìa Khóa)</color>");
        }

        public static void BuildVaccine()
        {
            var matVaccineTeal = GetOrCreateMaterial("Assets/Materials/MapBlockout/Mat_Item_Vaccine_Teal.mat", new Color(0.1f, 0.8f, 0.7f), 0.1f, 0.9f);
            var matWhite       = GetOrCreateMaterial("Assets/Materials/MapBlockout/Mat_Mat_Ambulance_White.mat", new Color(0.95f, 0.95f, 0.95f), 0.05f, 0.8f);
            var matSilver      = GetOrCreateMaterial("Assets/Materials/Items/Mat_Item_Metal_Silver.mat", new Color(0.85f, 0.87f, 0.90f), 0.95f, 0.85f);
            var matCoreGlow    = GetOrCreateMaterial("Assets/Materials/Items/Mat_Item_Core_Glow.mat", new Color(0.1f, 0.85f, 1.0f), 0.2f, 0.9f, new Color(0.2f, 1.0f, 1.0f) * 3.5f);
            Mesh cubeMesh      = GetPrimitiveMesh(PrimitiveType.Cube);
            Mesh cylinderMesh  = GetPrimitiveMesh(PrimitiveType.Cylinder);
            SetupVaccinePrefab(matVaccineTeal, matWhite, matSilver, matCoreGlow, cubeMesh, cylinderMesh);
            AssetDatabase.SaveAssets();
            Debug.Log("<color=#00FF88>[ItemModelGenerator] Đã cập nhật 3D Model: Vaccine (Ống Tiêm Vaccine)</color>");
        }

        public static void BuildAdrenaline()
        {
            var matWhite      = GetOrCreateMaterial("Assets/Materials/MapBlockout/Mat_Mat_Ambulance_White.mat", new Color(0.95f, 0.95f, 0.95f), 0.05f, 0.8f);
            var matDark       = GetOrCreateMaterial("Assets/Materials/MapBlockout/Mat_Ground_Dark.mat", new Color(0.15f, 0.15f, 0.17f), 0.5f, 0.4f);
            var matOrange     = GetOrCreateMaterial("Assets/Materials/Items/Mat_Item_Orange.mat", new Color(1.0f, 0.45f, 0.05f), 0.1f, 0.65f);
            var matMedkitRed  = GetOrCreateMaterial("Assets/Materials/MapBlockout/Mat_Item_Medkit_Red.mat", new Color(0.9f, 0.15f, 0.15f), 0.1f, 0.6f);
            Mesh cubeMesh     = GetPrimitiveMesh(PrimitiveType.Cube);
            Mesh cylinderMesh = GetPrimitiveMesh(PrimitiveType.Cylinder);
            SetupAdrenalinePrefab(matWhite, matDark, matOrange, matMedkitRed, cubeMesh, cylinderMesh);
            AssetDatabase.SaveAssets();
            Debug.Log("<color=#00FF88>[ItemModelGenerator] Đã cập nhật 3D Model: Adrenaline (Ống Tiêm Adrenaline)</color>");
        }

        public static void BuildCore()
        {
            var matCoreGlow    = GetOrCreateMaterial("Assets/Materials/Items/Mat_Item_Core_Glow.mat", new Color(0.1f, 0.85f, 1.0f), 0.2f, 0.9f, new Color(0.2f, 1.0f, 1.0f) * 3.5f);
            var matVaccineTeal = GetOrCreateMaterial("Assets/Materials/MapBlockout/Mat_Item_Vaccine_Teal.mat", new Color(0.1f, 0.8f, 0.7f), 0.1f, 0.9f);
            var matDark        = GetOrCreateMaterial("Assets/Materials/MapBlockout/Mat_Ground_Dark.mat", new Color(0.15f, 0.15f, 0.17f), 0.5f, 0.4f);
            var matSilver      = GetOrCreateMaterial("Assets/Materials/Items/Mat_Item_Metal_Silver.mat", new Color(0.85f, 0.87f, 0.90f), 0.95f, 0.85f);
            Mesh cylinderMesh  = GetPrimitiveMesh(PrimitiveType.Cylinder);
            SetupCorePrefab(matCoreGlow, matVaccineTeal, matDark, matSilver, cylinderMesh);
            AssetDatabase.SaveAssets();
            Debug.Log("<color=#00FF88>[ItemModelGenerator] Đã cập nhật 3D Model: Core (Lõi Năng Lượng)</color>");
        }

        // ────────────────────────────── HELPERS ────────────────────────────────
        private static void PrepareRoot(GameObject root, Vector3 colliderSize, Vector3 colliderCenter)
        {
            root.transform.localScale = Vector3.one;

            // Xóa mesh và tắt renderer của khối cube test cũ trên root
            MeshFilter mf = root.GetComponent<MeshFilter>();
            if (mf != null)
            {
                mf.sharedMesh = null;
            }

            MeshRenderer mr = root.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.enabled = false;
            }

            // Cập nhật BoxCollider ôm sát hình khối mới
            BoxCollider col = root.GetComponent<BoxCollider>();
            if (col != null)
            {
                col.size = colliderSize;
                col.center = colliderCenter;
            }

            // Cấu hình Rigidbody an toàn chống rơi xuyên sàn
            Rigidbody rb = root.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
                rb.linearDamping = 1f;
                rb.angularDamping = 1f;
            }

            // Dọn dẹp Model cũ nếu đã có
            Transform oldModel = root.transform.Find("Model");
            if (oldModel != null)
            {
                Object.DestroyImmediate(oldModel.gameObject);
            }
        }

        private static GameObject CreateModelRoot(GameObject root)
        {
            GameObject model = new GameObject("Model");
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            return model;
        }

        private static GameObject CreatePart(GameObject parent, string name, Mesh mesh, Material mat, Vector3 localPos, Quaternion localRot, Vector3 localScale)
        {
            GameObject part = new GameObject(name);
            part.transform.SetParent(parent.transform, false);
            part.transform.localPosition = localPos;
            part.transform.localRotation = localRot;
            part.transform.localScale = localScale;

            MeshFilter mf = part.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            MeshRenderer mr = part.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;

            return part;
        }

        private static Mesh GetPrimitiveMesh(PrimitiveType type)
        {
            GameObject temp = GameObject.CreatePrimitive(type);
            Mesh mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temp);
            return mesh;
        }

        private static Material GetOrCreateMaterial(string path, Color baseColor, float metallic = 0f, float smoothness = 0.5f, Color? emissiveColor = null)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            Shader shader = Shader.Find("HDRP/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            mat = new Material(shader);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_Color", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);

            if (emissiveColor.HasValue)
            {
                mat.EnableKeyword("_EMISSIVE_COLOR_MAP");
                mat.SetColor("_EmissiveColor", emissiveColor.Value);
                mat.SetColor("_EmissiveColorLDR", emissiveColor.Value);
                mat.SetFloat("_EmissiveIntensity", 3.5f);
                mat.SetFloat("_UseEmissiveIntensity", 1f);
            }

            string dir = Path.GetDirectoryName(path).Replace('\\', '/');
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
