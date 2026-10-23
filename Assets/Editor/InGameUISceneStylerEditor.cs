#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Outbreak.UI;
using OUTBREAK.UI;
using OUTBREAK.Lobby;

namespace Outbreak.Editor
{
    /// <summary>
    /// Công cụ Editor chuyên dụng để nâng cấp trực tiếp các Canvas UI trên Scene hiện tại
    /// theo phong cách Sci-Fi Glassmorphism (ToolbarPanel, BagPanel, PausePanel, TaskList, MiniMapButton).
    /// Tuân thủ quy tắc: Thực thi 100% trong Edit Mode, sửa trực tiếp trên Hierarchy của Scene.
    /// </summary>
    public static class InGameUISceneStylerEditor
    {
        private const string SPR_SLOT_SLATE  = "Assets/Resources/UI/spr_panel_slot_slate.png";
        private const string SPR_SLOT_CYAN   = "Assets/Resources/UI/spr_panel_slot_cyan.png";
        private const string SPR_SLOT_ORANGE = "Assets/Resources/UI/spr_panel_slot_orange.png";
        private const string SPR_GLASS_PANEL = "Assets/Resources/UI/spr_panel_glass_neon.png";
        private const string FONT_PATH       = "Assets/Fonts/SVN-Avo_Bold_SDF.asset";

        // ═════════════════════════════════════════════════════════════════
        // MENU ITEMS
        // ═════════════════════════════════════════════════════════════════

        [MenuItem("OUTBREAK/In-Game UI/⚡ NÂNG CẤP TOÀN BỘ (Túi đồ + Nhiệm vụ + Bản đồ + Hotbar + Pause)", false, 1)]
        public static void UpgradeAllInGameUIOnScene()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.name.Contains("Lobby") || scene.name.Contains("Login"))
            {
                EditorUtility.DisplayDialog("Thông báo", "Công cụ này dành cho Scene trong trận (như Map bio 1). Hãy mở Map chơi rồi thực hiện.", "OK");
                return;
            }

            Undo.SetCurrentGroupName("Nang cap In-Game UI Sci-Fi Hoan Chinh");
            int undoGroup = Undo.GetCurrentGroup();

            ToggleMiniMapVisibility(false);
            UpgradeToolbarPanel();
            UpgradeBagPanel();
            UpgradeTaskListUI();
            UpgradeToggleMiniMapButton();
            UpgradePausePanel();

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            EditorUtility.DisplayDialog("Thành công", 
                "Đã nâng cấp trực tiếp thành công 100% trên Scene:\n\n" +
                "1. Túi đồ lớn BagPanel (Nền kính mờ Sci-Fi Glassmorphism, 12 ô Slate, Header Tab)\n" +
                "2. Bảng Nhiệm Vụ TaskList (Khung kính bo góc Neon, tiêu đề vàng ánh kim, đường kẻ Cyan)\n" +
                "3. Nút Bản Đồ [M] (Bo góc Sci-Fi viên nang Cyan phát sáng, góc trên phải)\n" +
                "4. ToolbarPanel 4 ô Hotbar (Bo viền Slate/Cyan, phím nóng 1-4)\n" +
                "5. PausePanel Menu ESC (Card 3 nút Sci-Fi, nền Dim đen mờ)\n\n" +
                "Scene đã được tự động lưu lại!", "Tuyệt vời!");
        }

        [MenuItem("OUTBREAK/In-Game UI/1. Nâng Cấp Túi Đồ Lớn Mở Rộng (BagPanel)", false, 10)]
        public static void MenuUpgradeBag()
        {
            UpgradeBagPanel();
            SaveActiveScene();
            EditorUtility.DisplayDialog("Thành công", "Đã nâng cấp BagPanel Túi đồ lớn Sci-Fi Glassmorphism!", "OK");
        }

        [MenuItem("OUTBREAK/In-Game UI/2. Nâng Cấp Bảng Nhiệm Vụ (TaskListUI)", false, 11)]
        public static void MenuUpgradeTaskList()
        {
            UpgradeTaskListUI();
            SaveActiveScene();
            EditorUtility.DisplayDialog("Thành công", "Đã nâng cấp Bảng Nhiệm Vụ Sci-Fi Glassmorphism!", "OK");
        }

        [MenuItem("OUTBREAK/In-Game UI/3. Nâng Cấp Nút Hiện Bản Đồ (Bản Đồ [M])", false, 12)]
        public static void MenuUpgradeMiniMapButton()
        {
            UpgradeToggleMiniMapButton();
            SaveActiveScene();
            EditorUtility.DisplayDialog("Thành công", "Đã nâng cấp Nút Bản Đồ Sci-Fi [M]!", "OK");
        }

        [MenuItem("OUTBREAK/In-Game UI/4. Nâng Cấp ToolbarPanel (4 Ô Hotbar)", false, 13)]
        public static void MenuUpgradeToolbar()
        {
            UpgradeToolbarPanel();
            SaveActiveScene();
            EditorUtility.DisplayDialog("Thành công", "Đã nâng cấp ToolbarPanel 4 ô Hotbar!", "OK");
        }

        [MenuItem("OUTBREAK/In-Game UI/5. Nâng Cấp PausePanel (Menu ESC Tạm Dừng)", false, 14)]
        public static void MenuUpgradePause()
        {
            UpgradePausePanel();
            SaveActiveScene();
            EditorUtility.DisplayDialog("Thành công", "Đã nâng cấp PausePanel Menu Tạm Dừng ESC 3 nút!", "OK");
        }

        [MenuItem("OUTBREAK/In-Game UI/6. Bật-Tắt Ẩn MiniMapPanel Trên Scene", false, 15)]
        public static void MenuToggleMiniMap()
        {
            GameObject miniMapPanel = FindInActiveScene("MiniMapPanel");
            if (miniMapPanel != null)
            {
                Undo.RecordObject(miniMapPanel, "Toggle MiniMapPanel");
                bool newState = !miniMapPanel.activeSelf;
                miniMapPanel.SetActive(newState);
                SaveActiveScene();
                Debug.Log($"<color=#00FFA3>[InGameUIEditor] MiniMapPanel hiện đang: {(newState ? "HIỆN" : "ẨN")}</color>");
            }
        }

        // ═════════════════════════════════════════════════════════════════
        // CHI TIẾT CÁC HÀM NÂNG CẤP TRỰC TIẾP TRÊN SCENE
        // ═════════════════════════════════════════════════════════════════

        /// <summary>
        /// 1. NÂNG CẤP TÚI ĐỒ LỚN (BagPanel) - XÓA HẲN HỘP TRẮNG THÔ CŨ
        /// </summary>
        public static void UpgradeBagPanel()
        {
            Sprite sprSlotSlate  = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_SLATE);
            Sprite sprSlotCyan   = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_CYAN);
            Sprite sprSlotOrange = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_ORANGE);
            Sprite sprGlassPanel = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_GLASS_PANEL);
            TMP_FontAsset font   = GetSDFont();

            GameObject bagGO = FindInActiveScene("BagPanel") ?? FindInActiveScene("Panel_InventoryTab");
            if (bagGO == null)
            {
                Debug.LogWarning("[InGameUIEditor] Không tìm thấy BagPanel trong Scene.");
                return;
            }

            Undo.RecordObject(bagGO, "Upgrade BagPanel");

            // Kích hoạt tạm để chỉnh sửa
            bool wasActive = bagGO.activeSelf;
            bagGO.SetActive(true);

            RectTransform bagRT = bagGO.GetComponent<RectTransform>();
            bagRT.anchorMin = new Vector2(1f, 0f);
            bagRT.anchorMax = new Vector2(1f, 0f);
            bagRT.pivot = new Vector2(1f, 0f);
            bagRT.anchoredPosition = new Vector2(-25f, 120f);
            bagRT.sizeDelta = new Vector2(376f, 322f); // 44px header + 266px grid + padding

            // Thay nền trắng thô cũ bằng Kính Mờ Sci-Fi Glassmorphism
            Image bagImg = bagGO.GetComponent<Image>();
            if (bagImg != null)
            {
                bagImg.sprite = sprGlassPanel;
                bagImg.type = Image.Type.Sliced;
                bagImg.color = new Color(8f / 255f, 16f / 255f, 26f / 255f, 0.94f);
                bagImg.raycastTarget = true;
            }

            // Tắt Outline đen thô cũ
            var bOutline = bagGO.GetComponent<Outline>();
            if (bOutline != null) bOutline.enabled = false;

            // Chỉnh GridLayoutGroup để chừa khoảng trống 44px cho Header
            GridLayoutGroup glg = bagGO.GetComponent<GridLayoutGroup>();
            if (glg != null)
            {
                glg.padding.top = 44;
                glg.padding.bottom = 12;
                glg.padding.left = 12;
                glg.padding.right = 12;
                glg.cellSize = new Vector2(82f, 82f);
                glg.spacing = new Vector2(8f, 8f);
                glg.constraintCount = 4;
            }

            // Header KHO TRANG BỊ [TAB]
            Transform hdrT = bagGO.transform.Find("Header_Panel");
            if (hdrT == null)
            {
                GameObject hdrGO = new GameObject("Header_Panel", typeof(RectTransform), typeof(LayoutElement));
                hdrGO.transform.SetParent(bagGO.transform, false);
                hdrT = hdrGO.transform;
            }
            
            // ignoreLayout = true để GridLayoutGroup không tính Header là 1 ô chứa đồ
            LayoutElement hdrLE = hdrT.GetComponent<LayoutElement>() ?? hdrT.gameObject.AddComponent<LayoutElement>();
            hdrLE.ignoreLayout = true;

            RectTransform hr = hdrT.GetComponent<RectTransform>();
            hr.anchorMin = new Vector2(0f, 1f);
            hr.anchorMax = new Vector2(1f, 1f);
            hr.pivot = new Vector2(0.5f, 1f);
            hr.anchoredPosition = new Vector2(0f, -4f);
            hr.sizeDelta = new Vector2(0f, 30f);

            Transform titleT = hdrT.Find("Txt_Title");
            if (titleT == null)
            {
                GameObject titleObj = new GameObject("Txt_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
                titleObj.transform.SetParent(hdrT, false);
                titleT = titleObj.transform;
            }
            RectTransform tr = titleT.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(14f, 0f);
            tr.offsetMax = new Vector2(-14f, 0f);

            TextMeshProUGUI titleTxt = titleT.GetComponent<TextMeshProUGUI>();
            if (font != null) titleTxt.font = font;
            titleTxt.text = "KHO TRANG BỊ  <color=#00F5FF>[TAB]</color>";
            titleTxt.fontSize = 13f;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.characterSpacing = 1.2f;
            titleTxt.color = new Color(0.85f, 0.95f, 1f, 0.95f);
            titleTxt.alignment = TextAlignmentOptions.MidlineLeft;

            // Nâng cấp toàn bộ 12 ô đồ trong Balo với skin Slate bo viền kim loại và chuẩn 82x82 px
            var bagSlots = bagGO.GetComponentsInChildren<InventorySlotUI>(true);
            for (int i = 0; i < bagSlots.Length; i++)
            {
                var s = bagSlots[i];
                Undo.RecordObject(s.gameObject, "Upgrade Bag Slot");
                s.EnsureSlotVisualElements();

                Image img = s.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = sprSlotSlate;
                    img.type = Image.Type.Sliced;
                    img.color = Color.white;
                }

                s.sprNormal = sprSlotSlate;
                s.sprSelected = sprSlotCyan;
                s.sprHover = sprSlotOrange;

                var outline = s.GetComponent<Outline>();
                if (outline != null) outline.enabled = false;

                if (s.slotNameText != null) s.slotNameText.enabled = false;
            }

            // Tắt BagPanel trên Scene (khi vào trận bấm Tab sẽ mở qua InventoryUIManager)
            bagGO.SetActive(false);
            Debug.Log("<color=#00FFA3>[InGameUIEditor] Đã nâng cấp BagPanel thành công (Xóa hộp trắng, thêm Kính Mờ Glassmorphism).</color>");
        }

        /// <summary>
        /// Nâng cấp Prefab của từng dòng Task (TaskEntryUI) - Thêm LayoutElement và thẻ Card Sci-Fi
        /// </summary>
        public static void UpgradeTaskEntryPrefab()
        {
            string[] paths = new string[]
            {
                "Assets/Prefab/Task/TaskEntryUI .prefab",
                "Assets/Prefabs/UI/TaskEntryUI_Auto.prefab"
            };

            Sprite sprSlotSlate = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_SLATE);
            TMP_FontAsset font  = GetSDFont();

            foreach (var path in paths)
            {
                if (!System.IO.File.Exists(path)) continue;

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;

                try
                {
                    // 1. Root RectTransform & LayoutElement (Chiều cao chuẩn 36px cố định, chống đè bẹp)
                    RectTransform rootRT = root.GetComponent<RectTransform>();
                    if (rootRT != null)
                    {
                        rootRT.sizeDelta = new Vector2(280f, 36f);
                    }

                    LayoutElement rootLE = root.GetComponent<LayoutElement>() ?? root.AddComponent<LayoutElement>();
                    rootLE.preferredHeight = 36f;
                    rootLE.minHeight = 36f;
                    rootLE.flexibleWidth = 1f;

                    // 2. Nền kính mờ Sci-Fi cho từng dòng nhiệm vụ
                    Image rootImg = root.GetComponent<Image>();
                    if (rootImg == null) rootImg = root.AddComponent<Image>();
                    if (rootImg != null)
                    {
                        rootImg.enabled = true;
                        if (sprSlotSlate != null) rootImg.sprite = sprSlotSlate;
                        rootImg.type = Image.Type.Sliced;
                        rootImg.color = new Color(13f / 255f, 24f / 255f, 38f / 255f, 0.75f);
                    }

                    // 3. HorizontalLayoutGroup (Căn ngang icon, text, checkmark đều đặn)
                    HorizontalLayoutGroup hlg = root.GetComponent<HorizontalLayoutGroup>() ?? root.AddComponent<HorizontalLayoutGroup>();
                    hlg.padding = new RectOffset(8, 8, 4, 4);
                    hlg.spacing = 8f;
                    hlg.childAlignment = TextAnchor.MiddleLeft;
                    hlg.childControlWidth = true;
                    hlg.childControlHeight = true;
                    hlg.childForceExpandWidth = false;
                    hlg.childForceExpandHeight = false;

                    // 4. Icon nhiệm vụ bên trái
                    Transform iconT = root.transform.Find("icon") ?? root.transform.Find("Icon");
                    if (iconT != null)
                    {
                        iconT.SetSiblingIndex(0);
                        RectTransform ir = iconT.GetComponent<RectTransform>();
                        ir.sizeDelta = new Vector2(22f, 22f);

                        LayoutElement ile = iconT.GetComponent<LayoutElement>() ?? iconT.gameObject.AddComponent<LayoutElement>();
                        ile.preferredWidth = 22f;
                        ile.minWidth = 22f;
                        ile.preferredHeight = 22f;
                        ile.minHeight = 22f;
                        ile.flexibleWidth = 0f;

                        Image iImg = iconT.GetComponent<Image>();
                        if (iImg != null)
                        {
                            iImg.preserveAspect = true;
                            iImg.raycastTarget = false;
                        }
                    }

                    // 5. Tên nhiệm vụ (Task Name Text)
                    Transform nameT = root.transform.Find("Name") ?? root.transform.Find("TaskName");
                    if (nameT != null)
                    {
                        nameT.SetSiblingIndex(1);
                        RectTransform nr = nameT.GetComponent<RectTransform>();
                        nr.sizeDelta = new Vector2(190f, 30f);

                        LayoutElement nle = nameT.GetComponent<LayoutElement>() ?? nameT.gameObject.AddComponent<LayoutElement>();
                        nle.minWidth = 50f;
                        nle.preferredWidth = 190f;
                        nle.flexibleWidth = 1f;
                        nle.preferredHeight = 30f;
                        nle.minHeight = 28f;

                        TextMeshProUGUI nTxt = nameT.GetComponent<TextMeshProUGUI>();
                        if (nTxt != null)
                        {
                            if (font != null) nTxt.font = font;
                            nTxt.enableAutoSizing = false;
                            nTxt.fontSize = 13.5f;
                            nTxt.fontSizeMin = 10f;
                            nTxt.fontSizeMax = 20f;
                            nTxt.fontStyle = FontStyles.Bold;
                            nTxt.color = Color.white;
                            nTxt.alignment = TextAlignmentOptions.MidlineLeft;
                            nTxt.textWrappingMode = TextWrappingModes.NoWrap;
                            nTxt.overflowMode = TextOverflowModes.Overflow;
                            nTxt.margin = Vector4.zero;
                            nTxt.raycastTarget = false;
                            nTxt.maskable = true;
                        }
                    }

                    // 6. Checkmark bên phải
                    Transform checkT = root.transform.Find("Checkmark ") ?? root.transform.Find("Checkmark");
                    if (checkT != null)
                    {
                        checkT.SetSiblingIndex(2);
                        RectTransform cr = checkT.GetComponent<RectTransform>();
                        cr.sizeDelta = new Vector2(18f, 18f);

                        LayoutElement cle = checkT.GetComponent<LayoutElement>() ?? checkT.gameObject.AddComponent<LayoutElement>();
                        cle.preferredWidth = 18f;
                        cle.minWidth = 18f;
                        cle.preferredHeight = 18f;
                        cle.minHeight = 18f;
                        cle.flexibleWidth = 0f;

                        Image cImg = checkT.GetComponent<Image>();
                        if (cImg != null)
                        {
                            cImg.color = new Color(0f, 1f, 0.53f, 1f); // Xanh neon
                            cImg.raycastTarget = false;
                        }
                    }

                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    Debug.Log($"<color=#00FFA3>[InGameUIEditor] Đã nâng cấp chuẩn Layout cho Prefab: {path}</color>");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        /// <summary>
        /// 2. NÂNG CẤP BẢNG NHIỆM VỤ (TaskListUI) - KÍNH MỜ SCI-FI BO GÓC NEON
        /// </summary>
        public static void UpgradeTaskListUI()
        {
            // 1. Nâng cấp Prefab dòng task trước
            UpgradeTaskEntryPrefab();

            Sprite sprGlassPanel = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_GLASS_PANEL);
            TMP_FontAsset font   = GetSDFont();

            GameObject taskGO = FindInActiveScene("TaskListUI_ScrollView") ?? FindInActiveScene("TaskListPanel") ?? FindInActiveScene("Panel_TaskList");
            if (taskGO == null)
            {
                string mapScenePath = "Assets/Scenes/Dat 1/V3/Map_bio_1_V2.unity";
                if (EditorSceneManager.GetActiveScene().path != mapScenePath && System.IO.File.Exists(mapScenePath))
                {
                    bool open = EditorUtility.DisplayDialog("Mở Scene Gameplay?",
                        "Scene hiện tại không chứa Bảng Nhiệm Vụ (TaskListUI_ScrollView).\nBạn có muốn mở Scene 'Map_bio_1_V2' để nâng cấp không?",
                        "Mở Scene & Nâng Cấp", "Hủy");
                    if (open)
                    {
                        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
                        EditorSceneManager.OpenScene(mapScenePath);
                        taskGO = FindInActiveScene("TaskListUI_ScrollView") ?? FindInActiveScene("TaskListPanel");
                    }
                }
            }

            if (taskGO == null)
            {
                Debug.LogWarning("[InGameUIEditor] Đã nâng cấp Prefab TaskEntryUI thành công! (Không tìm thấy TaskListUI_ScrollView trên Scene hiện tại để căn chỉnh vị trí).");
                return;
            }

            Undo.RecordObject(taskGO, "Upgrade TaskListUI");

            RectTransform tr = taskGO.GetComponent<RectTransform>();
            tr.anchorMin = new Vector2(0f, 1f);
            tr.anchorMax = new Vector2(0f, 1f);
            tr.pivot = new Vector2(0f, 1f);
            tr.anchoredPosition = new Vector2(20f, -170f);
            tr.sizeDelta = new Vector2(310f, 260f);

            // Nền Kính mờ Sci-Fi Glassmorphism
            Image taskImg = taskGO.GetComponent<Image>();
            if (taskImg != null)
            {
                taskImg.sprite = sprGlassPanel;
                taskImg.type = Image.Type.Sliced;
                taskImg.color = new Color(8f / 255f, 16f / 255f, 26f / 255f, 0.92f);
            }

            // Header NHIỆM VỤ (Tách riêng Tiêu đề và Counter [0/5])
            Transform hdrT = taskGO.transform.Find("Header");
            TextMeshProUGUI counterTMP = null;

            if (hdrT != null)
            {
                Undo.RecordObject(hdrT.gameObject, "Upgrade Task Header");
                RectTransform hdrRT = hdrT.GetComponent<RectTransform>();
                hdrRT.anchorMin = new Vector2(0f, 1f);
                hdrRT.anchorMax = new Vector2(1f, 1f);
                hdrRT.pivot = new Vector2(0.5f, 1f);
                hdrRT.anchoredPosition = Vector2.zero;
                hdrRT.sizeDelta = new Vector2(0f, 42f);

                // Tách Txt_Title (bên trái)
                Transform titleT = hdrT.Find("Txt_Title");
                if (titleT == null)
                {
                    GameObject titleObj = new GameObject("Txt_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
                    titleObj.transform.SetParent(hdrT, false);
                    titleT = titleObj.transform;
                }
                RectTransform titleRT = titleT.GetComponent<RectTransform>();
                titleRT.anchorMin = new Vector2(0f, 0.5f);
                titleRT.anchorMax = new Vector2(0f, 0.5f);
                titleRT.pivot = new Vector2(0f, 0.5f);
                titleRT.anchoredPosition = new Vector2(14f, 2f);
                titleRT.sizeDelta = new Vector2(160f, 30f);

                TextMeshProUGUI titleTxt = titleT.GetComponent<TextMeshProUGUI>();
                if (font != null) titleTxt.font = font;
                titleTxt.text = "NHIỆM VỤ";
                titleTxt.fontSize = 14f;
                titleTxt.fontStyle = FontStyles.Bold;
                titleTxt.characterSpacing = 1.2f;
                titleTxt.color = new Color(1f, 0.84f, 0.15f, 0.96f); // Vàng neon ánh kim
                titleTxt.alignment = TextAlignmentOptions.MidlineLeft;

                // Tách Txt_Counter (bên phải - gán vào counterText của TaskListUI)
                Transform counterT = hdrT.Find("Txt_Counter");
                if (counterT == null)
                {
                    GameObject counterObj = new GameObject("Txt_Counter", typeof(RectTransform), typeof(TextMeshProUGUI));
                    counterObj.transform.SetParent(hdrT, false);
                    counterT = counterObj.transform;
                }
                RectTransform counterRT = counterT.GetComponent<RectTransform>();
                counterRT.anchorMin = new Vector2(1f, 0.5f);
                counterRT.anchorMax = new Vector2(1f, 0.5f);
                counterRT.pivot = new Vector2(1f, 0.5f);
                counterRT.anchoredPosition = new Vector2(-14f, 2f);
                counterRT.sizeDelta = new Vector2(80f, 30f);

                counterTMP = counterT.GetComponent<TextMeshProUGUI>();
                if (font != null) counterTMP.font = font;
                counterTMP.text = "[ 0/5 ]";
                counterTMP.fontSize = 13.5f;
                counterTMP.fontStyle = FontStyles.Bold;
                counterTMP.color = new Color(0f, 0.96f, 1f, 1f); // Cyan neon
                counterTMP.alignment = TextAlignmentOptions.MidlineRight;

                // Tắt text cũ trên Header gốc nếu có để không bị đè chữ
                TextMeshProUGUI oldHdrTxt = hdrT.GetComponent<TextMeshProUGUI>();
                if (oldHdrTxt != null)
                {
                    oldHdrTxt.enabled = false;
                }

                // Đường kẻ Divider Cyan mỏng dưới Header
                Transform divT = hdrT.Find("Header_Divider");
                if (divT == null)
                {
                    GameObject divGO = new GameObject("Header_Divider", typeof(RectTransform), typeof(Image));
                    divGO.transform.SetParent(hdrT, false);
                    divT = divGO.transform;
                }
                RectTransform divRT = divT.GetComponent<RectTransform>();
                divRT.anchorMin = new Vector2(0.5f, 0f);
                divRT.anchorMax = new Vector2(0.5f, 0f);
                divRT.pivot = new Vector2(0.5f, 0.5f);
                divRT.anchoredPosition = new Vector2(0f, -1f);
                divRT.sizeDelta = new Vector2(280f, 1.2f);
                Image divImg = divT.GetComponent<Image>();
                divImg.color = new Color(0f, 0.95f, 1f, 0.35f);
            }

            // Scroll View & Viewport
            Transform scrollT = taskGO.transform.Find("Scroll View");
            if (scrollT != null)
            {
                RectTransform scrollRT = scrollT.GetComponent<RectTransform>();
                scrollRT.anchorMin = Vector2.zero;
                scrollRT.anchorMax = Vector2.one;
                scrollRT.offsetMin = new Vector2(6f, 8f);
                scrollRT.offsetMax = new Vector2(-6f, -44f); // Chừa 44px cho Header

                // Viewport & Content
                Transform viewportT = scrollT.Find("Viewport");
                if (viewportT != null)
                {
                    Mask oldMask = viewportT.GetComponent<Mask>();
                    if (oldMask != null) Object.DestroyImmediate(oldMask);

                    Image oldMaskImg = viewportT.GetComponent<Image>();
                    if (oldMaskImg != null) oldMaskImg.enabled = false;

                    RectMask2D rectMask = viewportT.GetComponent<RectMask2D>() ?? viewportT.gameObject.AddComponent<RectMask2D>();
                    rectMask.enabled = true;
                }

                Transform contentT = scrollT.Find("Viewport/Content") ?? taskGO.transform.Find("Content");
                if (contentT != null)
                {
                    VerticalLayoutGroup vlg = contentT.GetComponent<VerticalLayoutGroup>() ?? contentT.gameObject.AddComponent<VerticalLayoutGroup>();
                    vlg.padding = new RectOffset(6, 6, 6, 6);
                    vlg.spacing = 6f;
                    vlg.childAlignment = TextAnchor.UpperCenter;
                    vlg.childControlWidth = true;
                    vlg.childControlHeight = true;
                    vlg.childForceExpandWidth = true;
                    vlg.childForceExpandHeight = false;

                    ContentSizeFitter csf = contentT.GetComponent<ContentSizeFitter>() ?? contentT.gameObject.AddComponent<ContentSizeFitter>();
                    csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                }
            }

            // Gán counterText và đảm bảo Prefab vào TaskListUI script
            TaskListUI script = taskGO.GetComponent<TaskListUI>();
            if (script != null)
            {
                SerializedObject so = new SerializedObject(script);
                if (counterTMP != null)
                {
                    so.FindProperty("counterText").objectReferenceValue = counterTMP;
                }
                var prefabProp = so.FindProperty("taskEntryPrefab");
                if (prefabProp != null && prefabProp.objectReferenceValue == null)
                {
                    GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Task/TaskEntryUI .prefab")
                                ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/TaskEntryUI_Auto.prefab");
                    if (p != null) prefabProp.objectReferenceValue = p;
                }
                so.ApplyModifiedProperties();
            }

            Debug.Log("<color=#00FFA3>[InGameUIEditor] Đã nâng cấp Bảng Nhiệm Vụ chuẩn Sci-Fi Card (Tách tiêu đề + [0/5], fix đè chữ 100%).</color>");
        }

        /// <summary>
        /// 3. NÂNG CẤP NÚT BẢN ĐỒ [M] (ToggleMiniMapButton) - VIÊN NANG SCI-FI CYAN
        /// </summary>
        public static void UpgradeToggleMiniMapButton()
        {
            Sprite sprSlotCyan = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_CYAN);
            TMP_FontAsset font = GetSDFont();

            GameObject btnGO = FindInActiveScene("ToggleMiniMapButton");
            if (btnGO == null)
            {
                Debug.LogWarning("[InGameUIEditor] Không tìm thấy ToggleMiniMapButton trong Scene.");
                return;
            }

            Undo.RecordObject(btnGO, "Upgrade ToggleMiniMapButton");

            RectTransform btnRT = btnGO.GetComponent<RectTransform>();
            btnRT.anchorMin = new Vector2(1f, 1f);
            btnRT.anchorMax = new Vector2(1f, 1f);
            btnRT.pivot = new Vector2(1f, 1f);
            btnRT.anchoredPosition = new Vector2(-20f, -20f);
            btnRT.sizeDelta = new Vector2(140f, 36f);

            // Nền nút viên nang bo góc Cyan phát sáng
            Image btnImg = btnGO.GetComponent<Image>();
            if (btnImg != null)
            {
                btnImg.sprite = sprSlotCyan;
                btnImg.type = Image.Type.Sliced;
                btnImg.color = new Color(0.08f, 0.22f, 0.35f, 0.95f);
            }

            Button btn = btnGO.GetComponent<Button>();
            if (btn != null)
            {
                ColorBlock cb = btn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
                cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
                btn.colors = cb;
            }

            // Chữ bên trong nút: BẢN ĐỒ [M]
            TextMeshProUGUI txt = btnGO.GetComponentInChildren<TextMeshProUGUI>(true);
            if (txt != null)
            {
                Undo.RecordObject(txt.gameObject, "Upgrade ToggleMiniMapButton Text");
                if (font != null) txt.font = font;
                txt.text = "BẢN ĐỒ  <color=#00F5FF>[M]</color>";
                txt.fontSize = 12.5f;
                txt.fontStyle = FontStyles.Bold;
                txt.characterSpacing = 1.2f;
                txt.color = Color.white;
                txt.alignment = TextAlignmentOptions.Center;
            }

            Debug.Log("<color=#00FFA3>[InGameUIEditor] Đã nâng cấp Nút Bản Đồ Sci-Fi [M].</color>");
        }

        /// <summary>
        /// 4. NÂNG CẤP THANH CÔNG CỤ 4 Ô (ToolbarPanel)
        /// </summary>
        public static void UpgradeToolbarPanel()
        {
            Sprite sprSlotSlate  = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_SLATE);
            Sprite sprSlotCyan   = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_CYAN);
            Sprite sprSlotOrange = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_ORANGE);
            TMP_FontAsset font   = GetSDFont();

            GameObject toolbarGO = FindInActiveScene("ToolbarPanel") ?? FindInActiveScene("Panel_Toolbar");
            if (toolbarGO == null) return;

            Undo.RecordObject(toolbarGO, "Upgrade ToolbarPanel");
            RectTransform tbRT = toolbarGO.GetComponent<RectTransform>();
            tbRT.anchorMin = new Vector2(1f, 0f);
            tbRT.anchorMax = new Vector2(1f, 0f);
            tbRT.pivot = new Vector2(1f, 0f);
            tbRT.anchoredPosition = new Vector2(-25f, 25f);
            tbRT.sizeDelta = new Vector2(352f, 82f);

            HorizontalLayoutGroup hg = toolbarGO.GetComponent<HorizontalLayoutGroup>();
            if (hg != null)
            {
                hg.childControlWidth = false;
                hg.childControlHeight = false;
                hg.childForceExpandWidth = false;
                hg.childForceExpandHeight = false;
                hg.childAlignment = TextAnchor.MiddleRight;
                hg.spacing = 8f;
            }

            var slotUIs = toolbarGO.GetComponentsInChildren<InventorySlotUI>(true);
            for (int i = 0; i < slotUIs.Length; i++)
            {
                var s = slotUIs[i];
                Undo.RecordObject(s.gameObject, "Upgrade Hotbar Slot");
                s.EnsureSlotVisualElements();

                Image img = s.GetComponent<Image>();
                if (img != null)
                {
                    // Ô đầu tiên active viền Cyan, các ô còn lại viền Slate
                    img.sprite = (i == 0) ? sprSlotCyan : sprSlotSlate;
                    img.type = Image.Type.Sliced;
                    img.color = Color.white;
                }

                s.sprNormal = sprSlotSlate;
                s.sprSelected = sprSlotCyan;
                s.sprHover = sprSlotOrange;

                var outline = s.GetComponent<Outline>();
                if (outline != null) outline.enabled = false;

                if (s.slotNameText != null) s.slotNameText.enabled = false;
            }
            Debug.Log("<color=#00FFA3>[InGameUIEditor] Đã nâng cấp ToolbarPanel 4 ô chuẩn Sci-Fi (82x82px, Icon 52x52px).</color>");
        }

        /// <summary>
        /// 5. NÂNG CẤP MENU TẠM DỪNG (PausePanel)
        /// </summary>
        public static void UpgradePausePanel()
        {
            Sprite sprSlotSlate  = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_SLATE);
            Sprite sprSlotCyan   = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_CYAN);
            Sprite sprSlotOrange = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_ORANGE);
            Sprite sprGlassPanel = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_GLASS_PANEL);
            TMP_FontAsset font   = GetSDFont();

            GameObject pausePanelGO = FindInActiveScene("PausePanel");
            if (pausePanelGO == null) return;

            Undo.RecordObject(pausePanelGO, "Upgrade PausePanel");
            RectTransform ppRT = pausePanelGO.GetComponent<RectTransform>();
            ppRT.anchorMin = Vector2.zero;
            ppRT.anchorMax = Vector2.one;
            ppRT.offsetMin = Vector2.zero;
            ppRT.offsetMax = Vector2.zero;

            // Tắt Image trên gốc để không chặn click chuột khi chưa tạm dừng
            Image ppImg = pausePanelGO.GetComponent<Image>();
            if (ppImg != null)
            {
                ppImg.enabled = false;
            }

            // Tắt nút đơn lẻ cũ của scene nếu có
            foreach (Transform child in pausePanelGO.transform)
            {
                if (child.name.StartsWith("Btn_LeaveMatch") || child.name.StartsWith("Button"))
                {
                    child.gameObject.SetActive(false);
                }
            }

            // A. Dim Background (Đen mờ phủ toàn màn hình)
            Transform dimT = pausePanelGO.transform.Find("Dim_Background");
            if (dimT == null)
            {
                GameObject dimGO = new GameObject("Dim_Background", typeof(RectTransform), typeof(Image));
                dimGO.transform.SetParent(pausePanelGO.transform, false);
                dimT = dimGO.transform;
            }
            RectTransform dimRT = dimT.GetComponent<RectTransform>();
            dimRT.anchorMin = Vector2.zero;
            dimRT.anchorMax = Vector2.one;
            dimRT.offsetMin = Vector2.zero;
            dimRT.offsetMax = Vector2.zero;
            Image dimImg = dimT.GetComponent<Image>();
            dimImg.color = new Color(0f, 0f, 0f, 0.78f);
            dimImg.raycastTarget = true;

            // B. Card Menu Tạm Dừng (Panel_PauseMenu) - 400x440px chính giữa
            Transform cardT = pausePanelGO.transform.Find("Panel_PauseMenu");
            if (cardT == null)
            {
                GameObject cardGO = new GameObject("Panel_PauseMenu", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                cardGO.transform.SetParent(pausePanelGO.transform, false);
                cardT = cardGO.transform;
            }
            RectTransform cardRT = cardT.GetComponent<RectTransform>();
            cardRT.anchorMin = new Vector2(0.5f, 0.5f);
            cardRT.anchorMax = new Vector2(0.5f, 0.5f);
            cardRT.pivot = new Vector2(0.5f, 0.5f);
            cardRT.anchoredPosition = Vector2.zero;
            cardRT.sizeDelta = new Vector2(400f, 440f);

            Image cardImg = cardT.GetComponent<Image>();
            cardImg.sprite = sprGlassPanel;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = new Color(10f / 255f, 20f / 255f, 30f / 255f, 0.94f);

            // Tiêu đề TẠM DỪNG
            Transform titleT = cardT.Find("Txt_Title");
            if (titleT == null)
            {
                GameObject tObj = new GameObject("Txt_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
                tObj.transform.SetParent(cardT, false);
                titleT = tObj.transform;
            }
            RectTransform titleRT = titleT.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0f, 1f);
            titleRT.anchorMax = new Vector2(1f, 1f);
            titleRT.pivot = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0f, -28f);
            titleRT.sizeDelta = new Vector2(0f, 40f);

            TextMeshProUGUI titleTxt = titleT.GetComponent<TextMeshProUGUI>();
            if (font != null) titleTxt.font = font;
            titleTxt.text = "TẠM DỪNG";
            titleTxt.fontSize = 24f;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.characterSpacing = 2f;
            titleTxt.color = Color.white;
            titleTxt.alignment = TextAlignmentOptions.Center;

            // Subtitle
            Transform subT = cardT.Find("Txt_Subtitle");
            if (subT == null)
            {
                GameObject subObj = new GameObject("Txt_Subtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
                subObj.transform.SetParent(cardT, false);
                subT = subObj.transform;
            }
            RectTransform subRT = subT.GetComponent<RectTransform>();
            subRT.anchorMin = new Vector2(0f, 1f);
            subRT.anchorMax = new Vector2(1f, 1f);
            subRT.pivot = new Vector2(0.5f, 1f);
            subRT.anchoredPosition = new Vector2(0f, -66f);
            subRT.sizeDelta = new Vector2(0f, 20f);

            TextMeshProUGUI subTxt = subT.GetComponent<TextMeshProUGUI>();
            if (font != null) subTxt.font = font;
            subTxt.text = "MENU ĐIỀU KHIỂN TRẬN ĐẤU";
            subTxt.fontSize = 10f;
            subTxt.fontStyle = FontStyles.Normal;
            subTxt.color = new Color(0.45f, 0.85f, 1f, 0.7f);
            subTxt.alignment = TextAlignmentOptions.Center;

            // Divider (Đường kẻ phân cách)
            Transform divT = cardT.Find("Img_Divider");
            if (divT == null)
            {
                GameObject divObj = new GameObject("Img_Divider", typeof(RectTransform), typeof(Image));
                divObj.transform.SetParent(cardT, false);
                divT = divObj.transform;
            }
            RectTransform divRT = divT.GetComponent<RectTransform>();
            divRT.anchorMin = new Vector2(0.5f, 1f);
            divRT.anchorMax = new Vector2(0.5f, 1f);
            divRT.pivot = new Vector2(0.5f, 0.5f);
            divRT.anchoredPosition = new Vector2(0f, -95f);
            divRT.sizeDelta = new Vector2(320f, 2f);
            Image divImg = divT.GetComponent<Image>();
            divImg.color = new Color(0f, 242f / 255f, 254f / 255f, 0.35f);

            // Container chứa các nút (Buttons_Container)
            Transform btnContainerT = cardT.Find("Buttons_Container");
            if (btnContainerT == null)
            {
                GameObject bcObj = new GameObject("Buttons_Container", typeof(RectTransform), typeof(VerticalLayoutGroup));
                bcObj.transform.SetParent(cardT, false);
                btnContainerT = bcObj.transform;
            }
            RectTransform bcRT = btnContainerT.GetComponent<RectTransform>();
            bcRT.anchorMin = new Vector2(0.5f, 0f);
            bcRT.anchorMax = new Vector2(0.5f, 1f);
            bcRT.pivot = new Vector2(0.5f, 0.5f);
            bcRT.anchoredPosition = new Vector2(0f, -40f);
            bcRT.sizeDelta = new Vector2(300f, 240f);

            VerticalLayoutGroup vg = btnContainerT.GetComponent<VerticalLayoutGroup>();
            vg.childControlWidth = true;
            vg.childControlHeight = false;
            vg.childForceExpandWidth = true;
            vg.childForceExpandHeight = false;
            vg.spacing = 14f;
            vg.childAlignment = TextAnchor.MiddleCenter;

            // Nút 1: Btn_Resume
            Button btnResume = CreateOrUpdatePauseButton(btnContainerT, "Btn_Resume", "TIẾP TỤC", sprSlotCyan, new Color(0f, 245f / 255f, 255f / 255f), Color.white, font);

            // Nút 2: Btn_Settings
            Button btnSettings = CreateOrUpdatePauseButton(btnContainerT, "Btn_Settings", "CÀI ĐẶT", sprSlotSlate, Color.white, new Color(0.85f, 0.95f, 1f), font);

            // Nút 3: Btn_LeaveMatch
            Button btnLeaveMatch = CreateOrUpdatePauseButton(btnContainerT, "Btn_LeaveMatch", "RỜI TRẬN ĐẤU", sprSlotOrange, new Color(255f / 255f, 85f / 255f, 85f / 255f), new Color(255f / 255f, 120f / 255f, 120f / 255f), font);

            // Gắn GamePauseUI vào PausePanel
            GamePauseUI pauseUI = pausePanelGO.GetComponent<GamePauseUI>() ?? pausePanelGO.AddComponent<GamePauseUI>();

            SerializedObject so = new SerializedObject(pauseUI);
            so.FindProperty("pausePanel").objectReferenceValue = cardT.gameObject;
            so.FindProperty("dimBackground").objectReferenceValue = dimT.gameObject;
            so.FindProperty("pauseCard").objectReferenceValue = cardRT;
            so.FindProperty("pauseCanvasGroup").objectReferenceValue = cardT.GetComponent<CanvasGroup>();
            so.FindProperty("btnResume").objectReferenceValue = btnResume;
            so.FindProperty("btnSettings").objectReferenceValue = btnSettings;
            so.FindProperty("btnLeaveMatch").objectReferenceValue = btnLeaveMatch;
            so.ApplyModifiedProperties();

            // Khởi tạo trạng thái
            pausePanelGO.SetActive(true);
            dimT.gameObject.SetActive(false);
            cardT.gameObject.SetActive(false);

            Debug.Log("<color=#00FFA3>[InGameUIEditor] Đã nâng cấp PausePanel (Menu Tạm Dừng 3 nút) chuẩn Sci-Fi.</color>");
        }

        public static void ToggleMiniMapVisibility(bool active)
        {
            GameObject miniMapPanel = FindInActiveScene("MiniMapPanel");
            if (miniMapPanel != null)
            {
                Undo.RecordObject(miniMapPanel, "Toggle MiniMapPanel on Scene");
                miniMapPanel.SetActive(active);
                Debug.Log($"<color=#00FFA3>[InGameUIEditor] Đã chuyển MiniMapPanel thành: {(active ? "HIỆN" : "ẨN (gọn Scene)")}</color>");
            }
        }

        // ═════════════════════════════════════════════════════════════════
        // TIỆN ÍCH HỖ TRỢ
        // ═════════════════════════════════════════════════════════════════

        private static GameObject FindInActiveScene(string name)
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            var all = Resources.FindObjectsOfTypeAll<Transform>();
            foreach (var t in all)
            {
                if (t.name == name && !EditorUtility.IsPersistent(t.gameObject) && t.gameObject.scene == activeScene)
                {
                    return t.gameObject;
                }
            }
            return null;
        }

        private static Button CreateOrUpdatePauseButton(Transform parent, string name, string text, Sprite spr, Color btnColor, Color textColor, TMP_FontAsset font)
        {
            Transform btnT = parent.Find(name);
            if (btnT == null)
            {
                GameObject bObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
                bObj.transform.SetParent(parent, false);
                btnT = bObj.transform;
            }
            RectTransform bRT = btnT.GetComponent<RectTransform>();
            bRT.sizeDelta = new Vector2(300f, 44f);

            Image img = btnT.GetComponent<Image>();
            img.sprite = spr;
            img.type = Image.Type.Sliced;
            img.color = btnColor;

            Button btn = btnT.GetComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = cb;

            Transform txtT = btnT.Find("Text");
            if (txtT == null)
            {
                GameObject tObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                tObj.transform.SetParent(btnT, false);
                txtT = tObj.transform;
            }
            RectTransform txtRT = txtT.GetComponent<RectTransform>();
            txtRT.anchorMin = Vector2.zero;
            txtRT.anchorMax = Vector2.one;
            txtRT.offsetMin = Vector2.zero;
            txtRT.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = txtT.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 14f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = 1.5f;
            tmp.color = textColor;
            tmp.alignment = TextAlignmentOptions.Center;

            return btn;
        }

        private static TMP_FontAsset GetSDFont()
        {
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PATH)
                   ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Nunito-VariableFont_wght SDF.asset")
                   ?? TMPro.TMP_Settings.defaultFontAsset;
        }

        private static void SaveActiveScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
#endif
