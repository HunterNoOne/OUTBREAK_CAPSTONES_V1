using System.IO;
using UnityEditor;
using UnityEngine;
using Outbreak.Visual;
using Outbreak.Inventory;

namespace Outbreak.EditorTools
{
    [InitializeOnLoad]
    public static class DoctorCharacterBuilder
    {
        private const string MAT_DIR = "Assets/Materials/Character";
        private const string PREFAB_DIR = "Assets/Prefab/Character";
        private const string PLAYER_PREFAB_PATH = "Assets/Prefab/Player.prefab";

        // GUID shader HDRP/Lit chuẩn từ dự án
        private const string HDRP_LIT_SHADER_GUID = "6e4ae4064600d784cac1e41a9e6f2e59";

        static DoctorCharacterBuilder()
        {
            EditorApplication.delayCall += () =>
            {
                string prefabPath = Path.Combine(Application.dataPath, "Prefab/Character/DoctorCharacter.prefab");
                if (!File.Exists(prefabPath))
                {
                    BuildAndSetup();
                }
            };
        }

        [MenuItem("Tools/Outbreak/Build Doctor Character Model and Setup Player")]
        public static void BuildAndSetup()
        {
            EnsureDirectories();
            var mats = CreateMaterials();
            GameObject characterGO = BuildDoctorHierarchy(mats);

            // Lưu thành Prefab độc lập DoctorCharacter.prefab
            string charPrefabPath = $"{PREFAB_DIR}/DoctorCharacter.prefab";
            GameObject savedCharPrefab = PrefabUtility.SaveAsPrefabAsset(characterGO, charPrefabPath);
            Object.DestroyImmediate(characterGO);
            Debug.Log($"[DoctorCharacterBuilder] Đã tạo thành công Prefab nhân vật tại: {charPrefabPath}");

            // Cập nhật Player.prefab
            SetupPlayerPrefab(savedCharPrefab);
        }

        private static void EnsureDirectories()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder(MAT_DIR))
                AssetDatabase.CreateFolder("Assets/Materials", "Character");

            if (!AssetDatabase.IsValidFolder("Assets/Prefab/Character"))
                AssetDatabase.CreateFolder("Assets/Prefab", "Character");
        }

        public struct DoctorMaterials
        {
            public Material scrub;
            public Material skin;
            public Material eyebrow;
            public Material eyeWhite;
            public Material eyeBlue;
            public Material eyePupil;
            public Material capTrim;
            public Material shoes;
            public Material mouth;
        }

        private static DoctorMaterials CreateMaterials()
        {
            DoctorMaterials mats = new DoctorMaterials();

            Shader litShader = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(HDRP_LIT_SHADER_GUID));
            if (litShader == null) litShader = Shader.Find("HDRP/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");

            mats.scrub    = GetOrCreateMat($"{MAT_DIR}/Mat_Doctor_Scrub.mat", litShader, new Color(0.14f, 0.70f, 0.51f, 1f), 0.4f);
            mats.skin     = GetOrCreateMat($"{MAT_DIR}/Mat_Doctor_Skin.mat", litShader, new Color(1.0f, 0.68f, 0.49f, 1f), 0.35f);
            mats.eyebrow  = GetOrCreateMat($"{MAT_DIR}/Mat_Doctor_Eyebrow.mat", litShader, new Color(1.0f, 0.76f, 0.03f, 1f), 0.3f);
            mats.eyeWhite = GetOrCreateMat($"{MAT_DIR}/Mat_Doctor_EyeWhite.mat", litShader, new Color(0.97f, 0.97f, 0.97f, 1f), 0.7f);
            mats.eyeBlue  = GetOrCreateMat($"{MAT_DIR}/Mat_Doctor_EyeBlue.mat", litShader, new Color(0.16f, 0.65f, 1.0f, 1f), 0.6f);
            mats.eyePupil = GetOrCreateMat($"{MAT_DIR}/Mat_Doctor_EyePupil.mat", litShader, new Color(0.04f, 0.04f, 0.07f, 1f), 0.8f);
            mats.capTrim  = GetOrCreateMat($"{MAT_DIR}/Mat_Doctor_CapTrim.mat", litShader, new Color(0.09f, 0.52f, 0.37f, 1f), 0.4f);
            mats.shoes    = GetOrCreateMat($"{MAT_DIR}/Mat_Doctor_Shoes.mat", litShader, new Color(0.10f, 0.45f, 0.33f, 1f), 0.3f);
            mats.mouth    = GetOrCreateMat($"{MAT_DIR}/Mat_Doctor_Mouth.mat", litShader, new Color(0.65f, 0.35f, 0.28f, 1f), 0.2f);

            AssetDatabase.SaveAssets();
            return mats;
        }

        private static Material GetOrCreateMat(string path, Shader shader, Color color, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static GameObject BuildDoctorHierarchy(DoctorMaterials mats)
        {
            GameObject root = new GameObject("DoctorModel");

            // ── 1. Thân người (Torso & V-neck Scrub) ──────────────────────────
            GameObject torso = CreatePrimitive(PrimitiveType.Cube, "Torso", root.transform,
                new Vector3(0f, -0.22f, 0f),
                Quaternion.identity,
                new Vector3(0.76f, 0.65f, 0.60f),
                mats.scrub);

            // Vát cổ áo chữ V để lộ phần da ngực bên trong
            CreatePrimitive(PrimitiveType.Quad, "VNeck_Cutout", torso.transform,
                new Vector3(0f, 0.20f, 0.51f),
                Quaternion.Euler(0f, 0f, 45f),
                new Vector3(0.18f, 0.18f, 1f),
                mats.skin);

            // ── 2. Đầu & Mũ Phẫu Thuật (Head & Scrub Cap) ─────────────────────
            GameObject headRoot = new GameObject("HeadRoot");
            headRoot.transform.SetParent(root.transform, false);
            headRoot.transform.localPosition = new Vector3(0f, 0.35f, 0f);

            // Khuôn mặt mũm mĩm tròn xoe
            CreatePrimitive(PrimitiveType.Sphere, "Face_HeadBase", headRoot.transform,
                new Vector3(0f, 0.16f, 0f),
                Quaternion.identity,
                new Vector3(0.85f, 0.78f, 0.82f),
                mats.skin);

            // Mũ phẫu thuật (Scrub Cap) bao phủ nửa trên của đầu
            CreatePrimitive(PrimitiveType.Sphere, "ScrubCap_Dome", headRoot.transform,
                new Vector3(0f, 0.30f, -0.01f),
                Quaternion.identity,
                new Vector3(0.88f, 0.60f, 0.86f),
                mats.scrub);

            // Viền gập của mũ phẫu thuật
            CreatePrimitive(PrimitiveType.Cylinder, "ScrubCap_Brim", headRoot.transform,
                new Vector3(0f, 0.23f, 0f),
                Quaternion.identity,
                new Vector3(0.89f, 0.05f, 0.87f),
                mats.capTrim);

            // Đường may dọc chính giữa mũ
            CreatePrimitive(PrimitiveType.Cube, "ScrubCap_Seam", headRoot.transform,
                new Vector3(0f, 0.36f, 0f),
                Quaternion.identity,
                new Vector3(0.035f, 0.44f, 0.86f),
                mats.capTrim);

            // Mũi to tròn đặc trưng của bác sĩ
            CreatePrimitive(PrimitiveType.Sphere, "Nose", headRoot.transform,
                new Vector3(0f, 0.12f, 0.41f),
                Quaternion.identity,
                new Vector3(0.24f, 0.19f, 0.22f),
                mats.skin);

            // 2 Tai mũm mĩm 2 bên
            CreatePrimitive(PrimitiveType.Sphere, "Ear_Left", headRoot.transform,
                new Vector3(-0.43f, 0.16f, -0.02f),
                Quaternion.Euler(0f, -15f, -10f),
                new Vector3(0.12f, 0.20f, 0.16f),
                mats.skin);
            CreatePrimitive(PrimitiveType.Sphere, "Ear_Right", headRoot.transform,
                new Vector3(0.43f, 0.16f, -0.02f),
                Quaternion.Euler(0f, 15f, 10f),
                new Vector3(0.12f, 0.20f, 0.16f),
                mats.skin);

            // 2 Lông mày vàng dày đậm
            CreatePrimitive(PrimitiveType.Cube, "Eyebrow_Left", headRoot.transform,
                new Vector3(-0.16f, 0.27f, 0.38f),
                Quaternion.Euler(-5f, 12f, 10f),
                new Vector3(0.18f, 0.07f, 0.08f),
                mats.eyebrow);
            CreatePrimitive(PrimitiveType.Cube, "Eyebrow_Right", headRoot.transform,
                new Vector3(0.16f, 0.27f, 0.38f),
                Quaternion.Euler(-5f, -12f, -10f),
                new Vector3(0.18f, 0.07f, 0.08f),
                mats.eyebrow);

            // Mắt trái (Tròng trắng + Tròng xanh + Con ngươi đen)
            CreatePrimitive(PrimitiveType.Sphere, "Eye_Left_White", headRoot.transform,
                new Vector3(-0.15f, 0.18f, 0.38f),
                Quaternion.identity,
                new Vector3(0.14f, 0.12f, 0.08f),
                mats.eyeWhite);
            CreatePrimitive(PrimitiveType.Sphere, "Eye_Left_Iris", headRoot.transform,
                new Vector3(-0.15f, 0.18f, 0.415f),
                Quaternion.identity,
                new Vector3(0.09f, 0.09f, 0.04f),
                mats.eyeBlue);
            CreatePrimitive(PrimitiveType.Sphere, "Eye_Left_Pupil", headRoot.transform,
                new Vector3(-0.15f, 0.18f, 0.43f),
                Quaternion.identity,
                new Vector3(0.045f, 0.045f, 0.02f),
                mats.eyePupil);

            // Mắt phải (Tròng trắng + Tròng xanh + Con ngươi đen)
            CreatePrimitive(PrimitiveType.Sphere, "Eye_Right_White", headRoot.transform,
                new Vector3(0.15f, 0.18f, 0.38f),
                Quaternion.identity,
                new Vector3(0.14f, 0.12f, 0.08f),
                mats.eyeWhite);
            CreatePrimitive(PrimitiveType.Sphere, "Eye_Right_Iris", headRoot.transform,
                new Vector3(0.15f, 0.18f, 0.415f),
                Quaternion.identity,
                new Vector3(0.09f, 0.09f, 0.04f),
                mats.eyeBlue);
            CreatePrimitive(PrimitiveType.Sphere, "Eye_Right_Pupil", headRoot.transform,
                new Vector3(0.15f, 0.18f, 0.43f),
                Quaternion.identity,
                new Vector3(0.045f, 0.045f, 0.02f),
                mats.eyePupil);

            // Miệng nghiêm túc & Nọng cằm tròn
            CreatePrimitive(PrimitiveType.Cube, "Mouth", headRoot.transform,
                new Vector3(0f, 0.015f, 0.40f),
                Quaternion.identity,
                new Vector3(0.17f, 0.02f, 0.05f),
                mats.mouth);
            CreatePrimitive(PrimitiveType.Sphere, "Chin", headRoot.transform,
                new Vector3(0f, -0.06f, 0.36f),
                Quaternion.identity,
                new Vector3(0.28f, 0.10f, 0.16f),
                mats.skin);

            // ── 3. Cánh tay trái (Left Arm & Fist) ────────────────────────────
            GameObject leftArm = new GameObject("LeftArm");
            leftArm.transform.SetParent(root.transform, false);
            leftArm.transform.localPosition = new Vector3(-0.46f, 0.05f, 0f);

            // Ống tay áo xanh
            CreatePrimitive(PrimitiveType.Cylinder, "LeftSleeve", leftArm.transform,
                new Vector3(-0.06f, -0.08f, 0f),
                Quaternion.Euler(0f, 0f, 25f),
                new Vector3(0.26f, 0.14f, 0.26f),
                mats.scrub);
            // Cánh tay da mũm mĩm
            CreatePrimitive(PrimitiveType.Cylinder, "LeftForearm", leftArm.transform,
                new Vector3(-0.12f, -0.24f, 0.04f),
                Quaternion.Euler(15f, 0f, 18f),
                new Vector3(0.20f, 0.16f, 0.20f),
                mats.skin);
            // Bàn tay nắm đấm
            CreatePrimitive(PrimitiveType.Sphere, "LeftHand", leftArm.transform,
                new Vector3(-0.16f, -0.40f, 0.08f),
                Quaternion.Euler(10f, 15f, 20f),
                new Vector3(0.20f, 0.18f, 0.22f),
                mats.skin);

            // ── 4. Cánh tay phải (Right Arm, Fist & ItemHoldPoint) ─────────────
            GameObject rightArm = new GameObject("RightArm");
            rightArm.transform.SetParent(root.transform, false);
            rightArm.transform.localPosition = new Vector3(0.46f, 0.05f, 0f);

            // Ống tay áo xanh
            CreatePrimitive(PrimitiveType.Cylinder, "RightSleeve", rightArm.transform,
                new Vector3(0.06f, -0.08f, 0f),
                Quaternion.Euler(0f, 0f, -25f),
                new Vector3(0.26f, 0.14f, 0.26f),
                mats.scrub);
            // Cánh tay da mũm mĩm
            CreatePrimitive(PrimitiveType.Cylinder, "RightForearm", rightArm.transform,
                new Vector3(0.12f, -0.24f, 0.04f),
                Quaternion.Euler(15f, 0f, -18f),
                new Vector3(0.20f, 0.16f, 0.20f),
                mats.skin);
            // Bàn tay nắm đấm
            CreatePrimitive(PrimitiveType.Sphere, "RightHand", rightArm.transform,
                new Vector3(0.16f, -0.40f, 0.08f),
                Quaternion.Euler(10f, -15f, -20f),
                new Vector3(0.20f, 0.18f, 0.22f),
                mats.skin);

            // ItemHoldPoint: Vị trí tay cầm item
            GameObject holdPoint = new GameObject("ItemHoldPoint");
            holdPoint.transform.SetParent(rightArm.transform, false);
            holdPoint.transform.localPosition = new Vector3(0.17f, -0.40f, 0.16f);
            holdPoint.transform.localRotation = Quaternion.Euler(15f, -10f, 0f);

            // ── 5. Phần dưới & Chân (Pants & Shoes) ───────────────────────────
            CreatePrimitive(PrimitiveType.Cube, "Pants_Waist", root.transform,
                new Vector3(0f, -0.52f, 0f),
                Quaternion.identity,
                new Vector3(0.68f, 0.20f, 0.52f),
                mats.scrub);

            // Chân trái & Giày
            CreatePrimitive(PrimitiveType.Cylinder, "Leg_Left", root.transform,
                new Vector3(-0.18f, -0.72f, 0f),
                Quaternion.Euler(0f, 0f, 6f),
                new Vector3(0.25f, 0.16f, 0.25f),
                mats.scrub);
            CreatePrimitive(PrimitiveType.Sphere, "Shoe_Left", root.transform,
                new Vector3(-0.20f, -0.90f, 0.06f),
                Quaternion.identity,
                new Vector3(0.22f, 0.13f, 0.32f),
                mats.shoes);

            // Chân phải & Giày
            CreatePrimitive(PrimitiveType.Cylinder, "Leg_Right", root.transform,
                new Vector3(0.18f, -0.72f, 0f),
                Quaternion.Euler(0f, 0f, -6f),
                new Vector3(0.25f, 0.16f, 0.25f),
                mats.scrub);
            CreatePrimitive(PrimitiveType.Sphere, "Shoe_Right", root.transform,
                new Vector3(0.20f, -0.90f, 0.06f),
                Quaternion.identity,
                new Vector3(0.22f, 0.13f, 0.32f),
                mats.shoes);

            return root;
        }

        private static GameObject CreatePrimitive(PrimitiveType type, string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            // Xóa collider khỏi các phần con của model (chỉ Player root giữ CharacterController)
            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null)
            {
                mr.sharedMaterial = mat;
            }

            return go;
        }

        private static void SetupPlayerPrefab(GameObject doctorPrefab)
        {
            GameObject playerPrefabRoot = PrefabUtility.LoadPrefabContents(PLAYER_PREFAB_PATH);
            if (playerPrefabRoot == null)
            {
                Debug.LogError($"[DoctorCharacterBuilder] Không thể mở {PLAYER_PREFAB_PATH}");
                return;
            }

            try
            {
                // 1. Tắt MeshRenderer của Capsule cũ trên Player root để không bị đè hình
                var rootRenderer = playerPrefabRoot.GetComponent<MeshRenderer>();
                if (rootRenderer != null)
                {
                    rootRenderer.enabled = false;
                }

                // 2. Kiểm tra xem đã có DoctorModel cũ chưa, nếu có thì xóa đi để cập nhật mới
                Transform oldModel = playerPrefabRoot.transform.Find("DoctorModel");
                if (oldModel != null)
                {
                    Object.DestroyImmediate(oldModel.gameObject);
                }

                // 3. Tạo instance DoctorModel dưới Player root
                GameObject modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(doctorPrefab, playerPrefabRoot.transform);
                modelInstance.name = "DoctorModel";
                modelInstance.transform.localPosition = Vector3.zero;
                modelInstance.transform.localRotation = Quaternion.identity;
                modelInstance.transform.localScale = Vector3.one;

                // 4. Tìm các Transform để gán vào PlayerHeldItemVisual
                Transform headRoot = modelInstance.transform.Find("HeadRoot");
                Transform bodyRoot = modelInstance.transform.Find("Torso");
                Transform leftArm  = modelInstance.transform.Find("LeftArm");
                Transform rightArm = modelInstance.transform.Find("RightArm");
                Transform holdPoint = rightArm != null ? rightArm.Find("ItemHoldPoint") : null;

                // 5. Cấu hình PlayerHeldItemVisual trên Player
                var heldVisual = playerPrefabRoot.GetComponent<PlayerHeldItemVisual>();
                if (heldVisual == null)
                {
                    heldVisual = playerPrefabRoot.AddComponent<PlayerHeldItemVisual>();
                }

                heldVisual.rootModelTransform = modelInstance.transform;
                heldVisual.bodyTransform = bodyRoot;
                heldVisual.headTransform = headRoot;
                heldVisual.leftArmTransform = leftArm;
                heldVisual.rightArmTransform = rightArm;
                heldVisual.itemHoldPoint = holdPoint;

                // Lưu lại Player.prefab
                PrefabUtility.SaveAsPrefabAsset(playerPrefabRoot, PLAYER_PREFAB_PATH);
                Debug.Log($"[DoctorCharacterBuilder] Đã tích hợp thành công Doctor Model và PlayerHeldItemVisual vào {PLAYER_PREFAB_PATH}!");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(playerPrefabRoot);
            }
        }
    }
}
