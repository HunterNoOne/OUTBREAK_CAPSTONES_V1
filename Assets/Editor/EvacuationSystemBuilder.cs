#if UNITY_EDITOR
using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Outbreak.Game;
using Outbreak.UI;
using OUTBREAK.DCA;

namespace Outbreak.EditorTools
{
    [InitializeOnLoad]
    public static class EvacuationSystemBuilder
    {
        private const string EvacHUDPrefabPath = "Assets/Resources/UI/EvacuationHUD.prefab";
        private const string DCADashboardPrefabPath = "Assets/UI/DCA_Dashboard_Canvas.prefab";
        private const string FontPath = "Assets/Fonts/SVN-Avo_Bold_SDF.asset";

        static EvacuationSystemBuilder()
        {
            EditorApplication.delayCall += () =>
            {
                // Tự động kiểm tra và build prefab nếu chưa tồn tại
                if (!File.Exists(EvacHUDPrefabPath))
                {
                    BuildEvacuationHUDPrefab();
                }
            };
        }

        [MenuItem("Outbreak/Evacuation/1. Xay dung Prefab UI So Tan (EvacuationHUD & DCA Panel)", false, 1)]
        public static void BuildAllEvacUI()
        {
            BuildEvacuationHUDPrefab();
            SetupDCATabletEvacPanel();
            Debug.Log("<color=#00FFA3>[EvacuationSystemBuilder] Đã xây dựng hoàn tất Prefab UI Sơ Tán (100% Prefab, 0% runtime code gen)!</color>");
        }

        [MenuItem("Outbreak/Evacuation/2. Cai dat 2 Bai Dap Helipad vao Scene hien tai", false, 2)]
        public static void SetupHelipadsInCurrentScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.isLoaded) return;

            SetupHelipadsInScene(scene);
            InstallEvacHUDIntoScene(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"<color=#00FFA3>[EvacuationSystemBuilder] Đã cài đặt Helipad Alpha, Beta và EvacuationHUD vào scene: {scene.name}!</color>");
        }

        [MenuItem("Outbreak/Evacuation/3. Dong bo Helipad & HUD vao tat ca Scene Map_bio_1_V2", false, 3)]
        public static void SyncToAllV2Scenes()
        {
            string[] targetScenes = new string[]
            {
                "Assets/Scenes/Dat/Dat01/Map_bio_1_V2.unity",
                "Assets/Scenes/Dat 1/V3/Map_bio_1_V2.unity",
                "Assets/Scenes/Trieu/V3/Map_bio_1_V2.unity"
            };

            foreach (var path in targetScenes)
            {
                if (!File.Exists(path)) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                SetupHelipadsInScene(scene);
                InstallEvacHUDIntoScene(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[EvacuationSystemBuilder] Đã cấu hình và lưu thành công: {path}");
            }
        }

        // ====================================================================
        // A. BUILD EVACUATION HUD PREFAB (PLAYER IN-GAME HUD)
        // ====================================================================
        public static void BuildEvacuationHUDPrefab()
        {
            EnsureFolderExists("Assets/Resources");
            EnsureFolderExists("Assets/Resources/UI");

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

            GameObject root = new GameObject("EvacuationHUD", typeof(RectTransform), typeof(CanvasGroup), typeof(EvacuationHUD));
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 1f);
            rootRect.anchorMax = new Vector2(0.5f, 1f);
            rootRect.pivot = new Vector2(0.5f, 1f);
            rootRect.anchoredPosition = new Vector2(0f, -25f);
            rootRect.sizeDelta = new Vector2(580f, 110f);

            CanvasGroup group = root.GetComponent<CanvasGroup>();
            group.alpha = 1f;

            // 1. Background Panel
            GameObject bgGo = new GameObject("Panel_Background", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(root.transform, false);
            RectTransform bgRect = bgGo.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;
            Image bgImg = bgGo.GetComponent<Image>();
            bgImg.color = new Color(0.035f, 0.07f, 0.11f, 0.92f); // Dark Slate Cyber

            // 2. Viền Neon Top
            GameObject borderGo = new GameObject("Border_Accent", typeof(RectTransform), typeof(Image));
            borderGo.transform.SetParent(root.transform, false);
            RectTransform borderRect = borderGo.GetComponent<RectTransform>();
            borderRect.anchorMin = new Vector2(0f, 1f);
            borderRect.anchorMax = new Vector2(1f, 1f);
            borderRect.pivot = new Vector2(0.5f, 1f);
            borderRect.anchoredPosition = Vector2.zero;
            borderRect.sizeDelta = new Vector2(0f, 3f);
            Image borderImg = borderGo.GetComponent<Image>();
            borderImg.color = new Color(0f, 0.95f, 1f, 1f); // Neon Cyan

            // 3. Tiêu đề Hồi (textPhaseTitle)
            GameObject titleGo = new GameObject("Text_PhaseTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(root.transform, false);
            RectTransform titleRect = titleGo.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -8f);
            titleRect.sizeDelta = new Vector2(-30f, 24f);
            TextMeshProUGUI titleTmp = titleGo.GetComponent<TextMeshProUGUI>();
            if (font != null) titleTmp.font = font;
            titleTmp.text = "GIAI ĐOẠN SƠ TÁN · BÃI ĐÁP TRỰC THĂNG";
            titleTmp.fontSize = 15f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = new Color(0f, 0.95f, 1f, 1f);

            // 4. Nhãn trạng thái (textStatusBadge)
            GameObject badgeGo = new GameObject("Text_StatusBadge", typeof(RectTransform), typeof(TextMeshProUGUI));
            badgeGo.transform.SetParent(root.transform, false);
            RectTransform badgeRect = badgeGo.GetComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0f, 1f);
            badgeRect.anchorMax = new Vector2(1f, 1f);
            badgeRect.pivot = new Vector2(0.5f, 1f);
            badgeRect.anchoredPosition = new Vector2(0f, -34f);
            badgeRect.sizeDelta = new Vector2(-30f, 22f);
            TextMeshProUGUI badgeTmp = badgeGo.GetComponent<TextMeshProUGUI>();
            if (font != null) badgeTmp.font = font;
            badgeTmp.text = "ĐANG BẢO VỆ VÙNG ĐÁP";
            badgeTmp.fontSize = 13.5f;
            badgeTmp.fontStyle = FontStyles.Bold;
            badgeTmp.alignment = TextAlignmentOptions.Center;
            badgeTmp.color = new Color(0f, 1f, 0.65f, 1f);

            // 5. Đồng hồ đếm ngược (textTimerCountdown)
            GameObject timerGo = new GameObject("Text_TimerCountdown", typeof(RectTransform), typeof(TextMeshProUGUI));
            timerGo.transform.SetParent(root.transform, false);
            RectTransform timerRect = timerGo.GetComponent<RectTransform>();
            timerRect.anchorMin = new Vector2(1f, 0.5f);
            timerRect.anchorMax = new Vector2(1f, 0.5f);
            timerRect.pivot = new Vector2(1f, 0.5f);
            timerRect.anchoredPosition = new Vector2(-20f, -5f);
            timerRect.sizeDelta = new Vector2(110f, 36f);
            TextMeshProUGUI timerTmp = timerGo.GetComponent<TextMeshProUGUI>();
            if (font != null) timerTmp.font = font;
            timerTmp.text = "02:00";
            timerTmp.fontSize = 24f;
            timerTmp.fontStyle = FontStyles.Bold;
            timerTmp.alignment = TextAlignmentOptions.Right;
            timerTmp.color = new Color(0f, 1f, 0.65f, 1f);

            // 6. Slider thanh tiến độ phòng thủ (sliderDefenseProgress)
            GameObject sliderGo = new GameObject("Slider_DefenseProgress", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(root.transform, false);
            RectTransform sliderRect = sliderGo.GetComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0f, 0f);
            sliderRect.anchorMax = new Vector2(1f, 0f);
            sliderRect.pivot = new Vector2(0.5f, 0f);
            sliderRect.anchoredPosition = new Vector2(0f, 14f);
            sliderRect.sizeDelta = new Vector2(-30f, 12f);
            Slider sliderComp = sliderGo.GetComponent<Slider>();
            sliderComp.minValue = 0f;
            sliderComp.maxValue = 1f;
            sliderComp.value = 0f;
            sliderComp.interactable = false;

            // Slider Background
            GameObject sBgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
            sBgGo.transform.SetParent(sliderGo.transform, false);
            RectTransform sBgRect = sBgGo.GetComponent<RectTransform>();
            sBgRect.anchorMin = Vector2.zero;
            sBgRect.anchorMax = Vector2.one;
            sBgRect.sizeDelta = Vector2.zero;
            Image sBgImg = sBgGo.GetComponent<Image>();
            sBgImg.color = new Color(0.1f, 0.15f, 0.2f, 0.8f);

            // Fill Area & Fill Image
            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = Vector2.zero;
            fillAreaRect.anchorMax = Vector2.one;
            fillAreaRect.sizeDelta = Vector2.zero;

            GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(fillArea.transform, false);
            RectTransform fillRect = fillGo.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.sizeDelta = Vector2.zero;
            Image fillImg = fillGo.GetComponent<Image>();
            fillImg.color = new Color(0f, 1f, 0.65f, 1f);

            sliderComp.fillRect = fillRect;

            // Gán Serialized Fields cho EvacuationHUD script
            SerializedObject serialized = new SerializedObject(root.GetComponent<EvacuationHUD>());
            serialized.FindProperty("canvasGroup").objectReferenceValue = group;
            serialized.FindProperty("textPhaseTitle").objectReferenceValue = titleTmp;
            serialized.FindProperty("textStatusBadge").objectReferenceValue = badgeTmp;
            serialized.FindProperty("textTimerCountdown").objectReferenceValue = timerTmp;
            serialized.FindProperty("sliderDefenseProgress").objectReferenceValue = sliderComp;
            serialized.FindProperty("fillProgressImage").objectReferenceValue = fillImg;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, EvacHUDPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"[EvacuationSystemBuilder] Đã tạo thành công {EvacHUDPrefabPath}!");
        }

        // ====================================================================
        // B. SETUP DCA TABLET EVAC CHOICE PANEL
        // ====================================================================
        public static void SetupDCATabletEvacPanel()
        {
            if (!File.Exists(DCADashboardPrefabPath)) return;

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(DCADashboardPrefabPath);
            if (prefabRoot == null) return;

            try
            {
                TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

                // Tìm hoặc tạo Panel_EvacChoice
                Transform existing = prefabRoot.transform.Find("Panel_EvacChoice");
                GameObject panelGo;
                if (existing != null)
                {
                    panelGo = existing.gameObject;
                }
                else
                {
                    panelGo = new GameObject("Panel_EvacChoice", typeof(RectTransform), typeof(Image));
                    panelGo.transform.SetParent(prefabRoot.transform, false);
                }

                RectTransform pRect = panelGo.GetComponent<RectTransform>();
                pRect.anchorMin = new Vector2(0.5f, 0.5f);
                pRect.anchorMax = new Vector2(0.5f, 0.5f);
                pRect.pivot = new Vector2(0.5f, 0.5f);
                pRect.anchoredPosition = Vector2.zero;
                pRect.sizeDelta = new Vector2(480f, 280f);

                Image pImg = panelGo.GetComponent<Image>();
                pImg.color = new Color(0.04f, 0.08f, 0.12f, 0.96f);

                // 1. Tiêu đề Modal
                Transform titleT = panelGo.transform.Find("Text_Title");
                GameObject titleGo = titleT != null ? titleT.gameObject : new GameObject("Text_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
                titleGo.transform.SetParent(panelGo.transform, false);
                RectTransform tRect = titleGo.GetComponent<RectTransform>();
                tRect.anchorMin = new Vector2(0f, 1f);
                tRect.anchorMax = new Vector2(1f, 1f);
                tRect.pivot = new Vector2(0.5f, 1f);
                tRect.anchoredPosition = new Vector2(0f, -15f);
                tRect.sizeDelta = new Vector2(-20f, 32f);
                TextMeshProUGUI titleTmp = titleGo.GetComponent<TextMeshProUGUI>();
                if (font != null) titleTmp.font = font;
                titleTmp.text = "CHỈ ĐỊNH ĐIỂM ĐÁP TRỰC THĂNG SƠ TÁN";
                titleTmp.fontSize = 17f;
                titleTmp.fontStyle = FontStyles.Bold;
                titleTmp.alignment = TextAlignmentOptions.Center;
                titleTmp.color = new Color(0f, 0.95f, 1f, 1f);

                // 2. Timer & Hướng dẫn
                Transform timerT = panelGo.transform.Find("Text_EvacChoiceTimer");
                GameObject timerGo = timerT != null ? timerT.gameObject : new GameObject("Text_EvacChoiceTimer", typeof(RectTransform), typeof(TextMeshProUGUI));
                timerGo.transform.SetParent(panelGo.transform, false);
                RectTransform tmRect = timerGo.GetComponent<RectTransform>();
                tmRect.anchorMin = new Vector2(0f, 1f);
                tmRect.anchorMax = new Vector2(1f, 1f);
                tmRect.pivot = new Vector2(0.5f, 1f);
                tmRect.anchoredPosition = new Vector2(0f, -50f);
                tmRect.sizeDelta = new Vector2(-20f, 40f);
                TextMeshProUGUI timerTmp = timerGo.GetComponent<TextMeshProUGUI>();
                if (font != null) timerTmp.font = font;
                timerTmp.text = "DCA CHỌN BÃI ĐÁP TRỰC THĂNG: 30s\n<size=75%>Phím [1]: Bãi Alpha | Phím [2]: Bãi Beta</size>";
                timerTmp.fontSize = 13.5f;
                timerTmp.alignment = TextAlignmentOptions.Center;
                timerTmp.color = new Color(1f, 0.78f, 0.15f, 1f);

                // 3. Nút Helipad Alpha
                Button btnAlpha = CreateOrGetButton(panelGo.transform, "Btn_Helipad_Alpha", new Vector2(0f, -130f), new Vector2(420f, 55f),
                    "BÃI ĐÁP ALPHA (CỔNG TÂY) [1]", new Color(0f, 0.85f, 1f, 1f), font);

                // 4. Nút Helipad Beta
                Button btnBeta = CreateOrGetButton(panelGo.transform, "Btn_Helipad_Beta", new Vector2(0f, -200f), new Vector2(420f, 55f),
                    "BÃI ĐÁP BETA (CỔNG ĐÔNG) [2]", new Color(1f, 0.72f, 0.15f, 1f), font);

                // Ẩn panel mặc định khi vào game
                panelGo.SetActive(false);

                // Liên kết vào DCATabletScreenController
                var dcaCtrl = prefabRoot.GetComponentInChildren<DCATabletScreenController>(true);
                if (dcaCtrl != null)
                {
                    SerializedObject sDca = new SerializedObject(dcaCtrl);
                    var pChoice = sDca.FindProperty("panelEvacChoice");
                    if (pChoice != null) pChoice.objectReferenceValue = panelGo;
                    var bA = sDca.FindProperty("btnHelipadAlpha");
                    if (bA != null) bA.objectReferenceValue = btnAlpha;
                    var bB = sDca.FindProperty("btnHelipadBeta");
                    if (bB != null) bB.objectReferenceValue = btnBeta;
                    var tTimer = sDca.FindProperty("textEvacTimer");
                    if (tTimer != null) tTimer.objectReferenceValue = timerTmp;
                    sDca.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, DCADashboardPrefabPath);
                Debug.Log($"[EvacuationSystemBuilder] Đã tích hợp Panel_EvacChoice vào {DCADashboardPrefabPath}!");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static Button CreateOrGetButton(Transform parent, string name, Vector2 anchoredPos, Vector2 size, string label, Color accentColor, TMP_FontAsset font)
        {
            Transform existing = parent.Find(name);
            GameObject btnGo = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(parent, false);

            RectTransform r = btnGo.GetComponent<RectTransform>();
            r.anchorMin = new Vector2(0.5f, 1f);
            r.anchorMax = new Vector2(0.5f, 1f);
            r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = anchoredPos;
            r.sizeDelta = size;

            Image img = btnGo.GetComponent<Image>();
            img.color = new Color(accentColor.r * 0.2f, accentColor.g * 0.2f, accentColor.b * 0.2f, 0.95f);

            Button btn = btnGo.GetComponent<Button>();

            Transform labelT = btnGo.transform.Find("Text");
            GameObject lGo = labelT != null ? labelT.gameObject : new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            lGo.transform.SetParent(btnGo.transform, false);
            RectTransform lr = lGo.GetComponent<RectTransform>();
            lr.anchorMin = Vector2.zero;
            lr.anchorMax = Vector2.one;
            lr.sizeDelta = Vector2.zero;

            TextMeshProUGUI tmp = lGo.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = label;
            tmp.fontSize = 15f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = accentColor;

            return btn;
        }

        // ====================================================================
        // C. SETUP HELIPADS IN SCENE (TẬN DỤNG CÁC ĐIỂM SẴN CÓ TRONG MAP)
        // ====================================================================
        public static void SetupHelipadsInScene(Scene scene)
        {
            // 1. Helipad Alpha: Tận dụng vị trí Exit / LAB3_Exit_Extraction.001 (Cổng Tây)
            SetupSingleHelipad(scene, 0, "Helipad Alpha (Cổng Tây)", new Vector3(-73.98859f, 0.1f, -48.147827f), new Vector3(14f, 5f, 14f), new Color(0f, 0.9f, 1f, 1f));

            // 2. Helipad Beta: Tận dụng vị trí POI Beta (Cổng Đông)
            SetupSingleHelipad(scene, 1, "Helipad Beta (Cổng Đông)", new Vector3(2.3f, 2.78f, 10.9f), new Vector3(14f, 5f, 14f), new Color(1f, 0.72f, 0.15f, 1f));
        }

        private static void SetupSingleHelipad(Scene scene, int index, string displayName, Vector3 worldPos, Vector3 zoneSize, Color beaconColor)
        {
            string goName = index == 0 ? "Helipad Alpha" : "Helipad Beta";
            GameObject existing = GameObject.Find(goName);
            GameObject padGo;

            if (existing != null)
            {
                padGo = existing;
            }
            else
            {
                padGo = new GameObject(goName, typeof(BoxCollider), typeof(EvacuationHelipad));
                padGo.transform.position = worldPos;
            }

            BoxCollider col = padGo.GetComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = zoneSize;
            col.center = new Vector3(0f, zoneSize.y * 0.5f, 0f);

            // Cột sáng Beacon
            Transform bVisualT = padGo.transform.Find("BeaconVisual");
            GameObject bVisual;
            if (bVisualT != null)
            {
                bVisual = bVisualT.gameObject;
            }
            else
            {
                bVisual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                bVisual.name = "BeaconVisual";
                bVisual.transform.SetParent(padGo.transform, false);
                bVisual.transform.localPosition = new Vector3(0f, 15f, 0f);
                bVisual.transform.localScale = new Vector3(0.5f, 15f, 0.5f);
                UnityEngine.Object.DestroyImmediate(bVisual.GetComponent<Collider>());
            }

            // Spotlight chiếu thẳng lên bầu trời
            Transform bLightT = padGo.transform.Find("BeaconLight");
            GameObject bLightGo;
            if (bLightT != null)
            {
                bLightGo = bLightT.gameObject;
            }
            else
            {
                bLightGo = new GameObject("BeaconLight", typeof(Light));
                bLightGo.transform.SetParent(padGo.transform, false);
                bLightGo.transform.localPosition = new Vector3(0f, 0.2f, 0f);
                bLightGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // Chiếu từ dưới lên trời
            }
            Light bLight = bLightGo.GetComponent<Light>();
            bLight.type = LightType.Spot;
            bLight.color = beaconColor;
            bLight.intensity = 150f;
            bLight.range = 60f;
            bLight.spotAngle = 45f;

            // Đèn Strobe cảnh báo màu đỏ khi bị Tranh chấp (Infected đột nhập)
            Transform sLightT = padGo.transform.Find("WarningStrobeLight");
            GameObject sLightGo;
            if (sLightT != null)
            {
                sLightGo = sLightT.gameObject;
            }
            else
            {
                sLightGo = new GameObject("WarningStrobeLight", typeof(Light));
                sLightGo.transform.SetParent(padGo.transform, false);
                sLightGo.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            }
            Light sLight = sLightGo.GetComponent<Light>();
            sLight.type = LightType.Point;
            sLight.color = Color.red;
            sLight.intensity = 20f;
            sLight.range = 15f;
            sLight.enabled = false;

            // AudioSource
            AudioSource audio = padGo.GetComponent<AudioSource>();
            if (audio == null) audio = padGo.AddComponent<AudioSource>();
            audio.spatialBlend = 1.0f; // 3D sound
            audio.minDistance = 5f;
            audio.maxDistance = 50f;
            audio.playOnAwake = false;

            // Gán Serialized Fields cho EvacuationHelipad
            EvacuationHelipad helipadComp = padGo.GetComponent<EvacuationHelipad>();
            SerializedObject sHelipad = new SerializedObject(helipadComp);
            sHelipad.FindProperty("helipadIndex").intValue = index;
            sHelipad.FindProperty("helipadDisplayName").stringValue = displayName;
            sHelipad.FindProperty("zoneCollider").objectReferenceValue = col;
            sHelipad.FindProperty("beaconVisual").objectReferenceValue = bVisual;
            sHelipad.FindProperty("beaconLight").objectReferenceValue = bLight;
            sHelipad.FindProperty("warningStrobeLight").objectReferenceValue = sLight;
            sHelipad.FindProperty("audioSource").objectReferenceValue = audio;
            sHelipad.ApplyModifiedPropertiesWithoutUndo();
        }

        // ====================================================================
        // D. INSTALL EVACUATION HUD INTO IN-GAME CANVAS
        // ====================================================================
        public static void InstallEvacHUDIntoScene(Scene scene)
        {
            // Tìm Canvas chính của người chơi
            Canvas[] allCanvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            Canvas targetCanvas = null;

            foreach (var c in allCanvases)
            {
                if (c.name.Contains("PlayerHUD") || c.name.Contains("HUD") || c.name == "Canvas")
                {
                    targetCanvas = c;
                    break;
                }
            }

            if (targetCanvas == null && allCanvases.Length > 0)
                targetCanvas = allCanvases[0];

            if (targetCanvas == null) return;

            // Kiểm tra xem đã có EvacuationHUD chưa
            var existingHUD = targetCanvas.GetComponentInChildren<EvacuationHUD>(true);
            if (existingHUD != null) return;

            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EvacHUDPrefabPath);
            if (hudPrefab != null)
            {
                GameObject instantiated = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, targetCanvas.transform);
                instantiated.name = "EvacuationHUD";
                RectTransform r = instantiated.GetComponent<RectTransform>();
                r.anchorMin = new Vector2(0.5f, 1f);
                r.anchorMax = new Vector2(0.5f, 1f);
                r.pivot = new Vector2(0.5f, 1f);
                r.anchoredPosition = new Vector2(0f, -25f);
                Debug.Log($"[EvacuationSystemBuilder] Đã đính kèm EvacuationHUD Prefab vào Canvas {targetCanvas.name}!");
            }
        }

        private static void EnsureFolderExists(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int separator = path.LastIndexOf('/');
            string parent = path.Substring(0, separator);
            string name = path.Substring(separator + 1);
            EnsureFolderExists(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
