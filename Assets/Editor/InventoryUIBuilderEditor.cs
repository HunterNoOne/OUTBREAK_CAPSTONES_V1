#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Outbreak.UI;

namespace Outbreak.Editor
{
    /// <summary>
    /// Editor Tool chuyên dụng để dựng và xuất Prefab giao diện Inventory Sci-Fi Glassmorphism.
    /// - 100% thực thi trong Edit Mode trong Unity Editor.
    /// - TUYỆT ĐỐI KHÔNG CHẠY TRONG RUNTIME (Zero code-generation in Play Mode).
    /// - Tạo ra Prefab hoàn chỉnh với đầy đủ GameObject, Image, Text, RectTransform được nối sẵn trong Inspector.
    /// </summary>
    [InitializeOnLoad]
    public static class InventoryUIBuilderEditor
    {
        private const string PREFAB_PATH = "Assets/Prefab/UI/Canvas_Inventory_HUD.prefab";
        private const string SPR_SLOT_SLATE = "Assets/Resources/UI/spr_panel_slot_slate.png";
        private const string SPR_SLOT_CYAN  = "Assets/Resources/UI/spr_panel_slot_cyan.png";
        private const string SPR_SLOT_ORANGE = "Assets/Resources/UI/spr_panel_slot_orange.png";
        private const string SPR_GLASS_PANEL = "Assets/Resources/UI/spr_panel_glass_neon.png";
        private const string FONT_PATH       = "Assets/Fonts/SVN-Avo Bold SDF.asset";

        static InventoryUIBuilderEditor()
        {
            EditorApplication.delayCall += AutoGenerateIfMissing;
        }

        private static void AutoGenerateIfMissing()
        {
            if (!System.IO.File.Exists(PREFAB_PATH))
            {
                CreateInventoryPrefab();
            }
        }

        [MenuItem("OUTBREAK/Inventory/1. Tạo Prefab Inventory Sci-Fi (Edit Mode)")]
        public static GameObject CreateInventoryPrefab()
        {
            Sprite sprSlotSlate = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_SLATE);
            Sprite sprSlotCyan  = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_CYAN);
            Sprite sprSlotOrange = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_ORANGE);
            Sprite sprGlassPanel = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_GLASS_PANEL);
            TMP_FontAsset font  = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PATH);

            if (font == null)
            {
                font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Nunito-VariableFont_wght SDF.asset")
                       ?? TMPro.TMP_Settings.defaultFontAsset;
            }

            // 1. Tạo Canvas gốc
            GameObject canvasGO = new GameObject("Canvas_Inventory_HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30; // Nằm trên gameplay, dưới Pause Menu

            CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // 2. Tạo InventoryUIManager gốc
            GameObject managerGO = new GameObject("InventoryUIManager", typeof(RectTransform), typeof(InventoryUIManager));
            managerGO.transform.SetParent(canvasGO.transform, false);
            RectTransform managerRect = managerGO.GetComponent<RectTransform>();
            managerRect.anchorMin = Vector2.zero;
            managerRect.anchorMax = Vector2.one;
            managerRect.offsetMin = Vector2.zero;
            managerRect.offsetMax = Vector2.zero;

            InventoryUIManager manager = managerGO.GetComponent<InventoryUIManager>();
            manager.rootCanvas = canvas;

            InventorySlotUI[] allSlots = new InventorySlotUI[InventoryUIManager.TOTAL_SLOTS]; // 16 ô

            // 3. Xây dựng Thanh Hotbar (4 ô góc dưới bên phải)
            float hotbarSlotSize = 64f;
            float hotbarSpacing = 8f;
            float hotbarWidth = 4 * hotbarSlotSize + 3 * hotbarSpacing;

            GameObject toolbarGO = new GameObject("Panel_Toolbar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            toolbarGO.transform.SetParent(managerGO.transform, false);
            RectTransform tbRect = toolbarGO.GetComponent<RectTransform>();
            tbRect.anchorMin = new Vector2(1f, 0f);
            tbRect.anchorMax = new Vector2(1f, 0f);
            tbRect.pivot = new Vector2(1f, 0f);
            tbRect.sizeDelta = new Vector2(hotbarWidth, hotbarSlotSize);
            tbRect.anchoredPosition = new Vector2(-30f, 30f);

            HorizontalLayoutGroup hg = toolbarGO.GetComponent<HorizontalLayoutGroup>();
            hg.childControlWidth = false;
            hg.childControlHeight = false;
            hg.childForceExpandWidth = false;
            hg.childForceExpandHeight = false;
            hg.childAlignment = TextAnchor.MiddleRight;
            hg.spacing = hotbarSpacing;

            manager.toolbarPanel = toolbarGO;

            for (int i = 0; i < InventoryUIManager.TOOLBAR_SLOT_COUNT; i++)
            {
                InventorySlotUI slotUI = BuildSlotObject(toolbarGO.transform, $"Slot_Toolbar_{i}", hotbarSlotSize,
                    isToolbar: true, slotIndex: i, sprSlotSlate, sprSlotCyan, sprSlotOrange, font);
                allSlots[i] = slotUI;
            }

            // 4. Xây dựng Bảng Kho Đồ 12 Ô (TAB Bag Panel)
            float bagWidth = 240f;
            float bagHeight = 210f;
            float bagSlotSize = 46f;
            float bagSpacing = 6f;

            GameObject bagGO = new GameObject("Panel_InventoryGrid", typeof(RectTransform), typeof(Image));
            bagGO.transform.SetParent(managerGO.transform, false);
            RectTransform bagRect = bagGO.GetComponent<RectTransform>();
            bagRect.anchorMin = new Vector2(1f, 0f);
            bagRect.anchorMax = new Vector2(1f, 0f);
            bagRect.pivot = new Vector2(1f, 0f);
            bagRect.sizeDelta = new Vector2(bagWidth, bagHeight);
            bagRect.anchoredPosition = new Vector2(-30f, 105f); // Nằm ngay trên Toolbar

            Image bagBg = bagGO.GetComponent<Image>();
            bagBg.sprite = sprGlassPanel;
            bagBg.type = Image.Type.Sliced;
            bagBg.color = new Color(0.9f, 0.95f, 1f, 0.95f);

            // Tiêu đề "KHO VẬT PHẨM (TAB)"
            GameObject headerGO = new GameObject("Txt_Header", typeof(RectTransform), typeof(TextMeshProUGUI));
            headerGO.transform.SetParent(bagGO.transform, false);
            RectTransform hr = headerGO.GetComponent<RectTransform>();
            hr.anchorMin = new Vector2(0f, 1f);
            hr.anchorMax = new Vector2(1f, 1f);
            hr.pivot = new Vector2(0.5f, 1f);
            hr.anchoredPosition = new Vector2(0f, -8f);
            hr.sizeDelta = new Vector2(0f, 22f);

            TextMeshProUGUI hTxt = headerGO.GetComponent<TextMeshProUGUI>();
            if (font != null) hTxt.font = font;
            hTxt.text = "KHO VẬT PHẨM (TAB)";
            hTxt.fontSize = 12f;
            hTxt.fontStyle = FontStyles.Bold;
            hTxt.alignment = TextAlignmentOptions.Center;
            hTxt.color = new Color(0f, 0.96f, 1f, 1f);

            // Line gạch phân cách
            GameObject lineGO = new GameObject("Line_Divider", typeof(RectTransform), typeof(Image));
            lineGO.transform.SetParent(bagGO.transform, false);
            RectTransform lr = lineGO.GetComponent<RectTransform>();
            lr.anchorMin = new Vector2(0.5f, 1f);
            lr.anchorMax = new Vector2(0.5f, 1f);
            lr.pivot = new Vector2(0.5f, 1f);
            lr.anchoredPosition = new Vector2(0f, -30f);
            lr.sizeDelta = new Vector2(215f, 1.2f);
            Image lImg = lineGO.GetComponent<Image>();
            lImg.color = new Color(0f, 0.9f, 1f, 0.35f);

            // Container_Grid 4 cột x 3 hàng
            GameObject gridGO = new GameObject("Container_Grid", typeof(RectTransform), typeof(GridLayoutGroup));
            gridGO.transform.SetParent(bagGO.transform, false);
            RectTransform gr = gridGO.GetComponent<RectTransform>();
            gr.anchorMin = Vector2.zero;
            gr.anchorMax = Vector2.one;
            gr.offsetMin = new Vector2(14f, 10f);
            gr.offsetMax = new Vector2(-14f, -36f);

            GridLayoutGroup glg = gridGO.GetComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(bagSlotSize, bagSlotSize);
            glg.spacing = new Vector2(bagSpacing, bagSpacing);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 4;
            glg.childAlignment = TextAnchor.MiddleCenter;

            manager.inventoryBagPanel = bagGO;

            for (int i = 0; i < InventoryUIManager.BAG_SLOT_COUNT; i++)
            {
                int globalIndex = InventoryUIManager.TOOLBAR_SLOT_COUNT + i;
                InventorySlotUI slotUI = BuildSlotObject(gridGO.transform, $"Slot_Bag_{i}", bagSlotSize,
                    isToolbar: false, slotIndex: globalIndex, sprSlotSlate, sprSlotCyan, sprSlotOrange, font);
                allSlots[globalIndex] = slotUI;
            }

            // Mặc định ẩn bảng túi lúc vào game
            bagGO.SetActive(false);

            // 5. Xây dựng Panel Tooltip
            GameObject ttGO = new GameObject("Panel_ItemTooltip", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            ttGO.transform.SetParent(managerGO.transform, false);
            RectTransform ttr = ttGO.GetComponent<RectTransform>();
            ttr.sizeDelta = new Vector2(200f, 80f);
            ttr.pivot = new Vector2(1f, 0.5f);

            Image ttBg = ttGO.GetComponent<Image>();
            ttBg.sprite = sprGlassPanel;
            ttBg.type = Image.Type.Sliced;
            ttBg.color = new Color(0.02f, 0.06f, 0.1f, 0.95f);

            CanvasGroup ttCg = ttGO.GetComponent<CanvasGroup>();
            ttCg.blocksRaycasts = false;

            // Txt_Title
            GameObject ttTitle = new GameObject("Txt_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            ttTitle.transform.SetParent(ttGO.transform, false);
            RectTransform tr1 = ttTitle.GetComponent<RectTransform>();
            tr1.anchorMin = new Vector2(0f, 1f);
            tr1.anchorMax = new Vector2(1f, 1f);
            tr1.pivot = new Vector2(0f, 1f);
            tr1.anchoredPosition = new Vector2(10f, -8f);
            tr1.sizeDelta = new Vector2(-20f, 18f);
            TextMeshProUGUI ttTitleText = ttTitle.GetComponent<TextMeshProUGUI>();
            if (font != null) ttTitleText.font = font;
            ttTitleText.fontSize = 12f;
            ttTitleText.fontStyle = FontStyles.Bold;
            ttTitleText.color = new Color(0f, 0.96f, 1f, 1f);

            // Txt_Type
            GameObject ttType = new GameObject("Txt_Type", typeof(RectTransform), typeof(TextMeshProUGUI));
            ttType.transform.SetParent(ttGO.transform, false);
            RectTransform tr2 = ttType.GetComponent<RectTransform>();
            tr2.anchorMin = new Vector2(0f, 1f);
            tr2.anchorMax = new Vector2(1f, 1f);
            tr2.pivot = new Vector2(0f, 1f);
            tr2.anchoredPosition = new Vector2(10f, -26f);
            tr2.sizeDelta = new Vector2(-20f, 14f);
            TextMeshProUGUI ttTypeText = ttType.GetComponent<TextMeshProUGUI>();
            if (font != null) ttTypeText.font = font;
            ttTypeText.fontSize = 9f;
            ttTypeText.fontStyle = FontStyles.Bold;
            ttTypeText.color = new Color(1f, 0.72f, 0.05f, 0.9f);

            // Txt_Desc
            GameObject ttDesc = new GameObject("Txt_Desc", typeof(RectTransform), typeof(TextMeshProUGUI));
            ttDesc.transform.SetParent(ttGO.transform, false);
            RectTransform tr3 = ttDesc.GetComponent<RectTransform>();
            tr3.anchorMin = Vector2.zero;
            tr3.anchorMax = new Vector2(1f, 1f);
            tr3.offsetMin = new Vector2(10f, 6f);
            tr3.offsetMax = new Vector2(-10f, -42f);
            TextMeshProUGUI ttDescText = ttDesc.GetComponent<TextMeshProUGUI>();
            if (font != null) ttDescText.font = font;
            ttDescText.fontSize = 9.5f;
            ttDescText.color = new Color(0.8f, 0.85f, 0.9f, 0.9f);
            ttDescText.textWrappingMode = TextWrappingModes.Normal;

            manager.tooltipPanel = ttGO;
            manager.tooltipTitleText = ttTitleText;
            manager.tooltipTypeText = ttTypeText;
            manager.tooltipDescText = ttDescText;
            ttGO.SetActive(false);

            // 6. Tạo Drag Ghost
            GameObject ghostGO = new GameObject("Inventory_DragGhost", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            ghostGO.transform.SetParent(canvasGO.transform, false);
            RectTransform ghostRect = ghostGO.GetComponent<RectTransform>();
            ghostRect.sizeDelta = new Vector2(48f, 48f);
            Image ghostImg = ghostGO.GetComponent<Image>();
            ghostImg.raycastTarget = false;
            ghostImg.preserveAspect = true;
            CanvasGroup ghostCg = ghostGO.GetComponent<CanvasGroup>();
            ghostCg.blocksRaycasts = false;
            ghostCg.alpha = 0.8f;
            ghostGO.SetActive(false);
            manager.dragGhostImage = ghostImg;

            // 7. Gán toàn bộ mảng Slots
            manager.slots = allSlots;

            // Lưu thành Prefab Asset
            System.IO.Directory.CreateDirectory("Assets/Prefab/UI");
            GameObject prefabAsset = PrefabUtility.SaveAsPrefabAsset(canvasGO, PREFAB_PATH);
            Object.DestroyImmediate(canvasGO);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"<color=#00F5FF>[InventoryUIBuilder] ĐÃ XUẤT PREFAB THÀNH CÔNG TẠI: {PREFAB_PATH}</color>");
            return prefabAsset;
        }

        private static InventorySlotUI BuildSlotObject(Transform parent, string slotName, float size,
            bool isToolbar, int slotIndex, Sprite normal, Sprite selected, Sprite hover, TMP_FontAsset font)
        {
            GameObject slotGO = new GameObject(slotName, typeof(RectTransform), typeof(Image), typeof(InventorySlotUI), typeof(LayoutElement));
            slotGO.transform.SetParent(parent, false);

            LayoutElement le = slotGO.GetComponent<LayoutElement>();
            le.preferredWidth = size;
            le.preferredHeight = size;

            RectTransform r = slotGO.GetComponent<RectTransform>();
            r.sizeDelta = new Vector2(size, size);

            InventorySlotUI slotUI = slotGO.GetComponent<InventorySlotUI>();
            slotUI.slotIndex = slotIndex;
            slotUI.sprNormal = normal;
            slotUI.sprSelected = selected;
            slotUI.sprHover = hover;

            Image bg = slotGO.GetComponent<Image>();
            bg.sprite = normal;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            slotUI.slotBgImage = bg;

            // SelectionHighlight
            GameObject hlGO = new GameObject("SelectionHighlight", typeof(RectTransform), typeof(Image));
            hlGO.transform.SetParent(slotGO.transform, false);
            RectTransform hlr = hlGO.GetComponent<RectTransform>();
            hlr.anchorMin = Vector2.zero;
            hlr.anchorMax = Vector2.one;
            hlr.offsetMin = Vector2.zero;
            hlr.offsetMax = Vector2.zero;
            Image hlImg = hlGO.GetComponent<Image>();
            hlImg.sprite = selected;
            hlImg.type = Image.Type.Sliced;
            hlImg.color = Color.white;
            hlImg.raycastTarget = false;
            slotUI.selectionHighlight = hlImg;
            hlGO.SetActive(false);

            // Icon
            GameObject iconGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGO.transform.SetParent(slotGO.transform, false);
            RectTransform ir = iconGO.GetComponent<RectTransform>();
            ir.anchorMin = new Vector2(0.5f, 0.5f);
            ir.anchorMax = new Vector2(0.5f, 0.5f);
            ir.pivot = new Vector2(0.5f, 0.5f);
            ir.anchoredPosition = Vector2.zero;
            ir.sizeDelta = new Vector2(size - 14f, size - 14f);

            Image iconImg = iconGO.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.enabled = false;
            iconImg.raycastTarget = false;
            slotUI.slotIcon = iconImg;

            // AmountText (Góc dưới phải)
            GameObject amtGO = new GameObject("AmountText", typeof(RectTransform), typeof(TextMeshProUGUI));
            amtGO.transform.SetParent(slotGO.transform, false);
            RectTransform ar = amtGO.GetComponent<RectTransform>();
            ar.anchorMin = new Vector2(0f, 0f);
            ar.anchorMax = new Vector2(1f, 0.4f);
            ar.offsetMin = new Vector2(2f, 2f);
            ar.offsetMax = new Vector2(-4f, 0f);

            TextMeshProUGUI amtTxt = amtGO.GetComponent<TextMeshProUGUI>();
            if (font != null) amtTxt.font = font;
            amtTxt.alignment = TextAlignmentOptions.BottomRight;
            amtTxt.fontSize = 11f;
            amtTxt.fontStyle = FontStyles.Bold;
            amtTxt.color = Color.white;
            amtTxt.text = "";
            amtTxt.raycastTarget = false;
            slotUI.slotAmountText = amtTxt;

            // HotkeyText cho 4 ô Toolbar (Góc trên trái: 1, 2, 3, 4)
            if (isToolbar)
            {
                GameObject hkGO = new GameObject("HotkeyText", typeof(RectTransform), typeof(TextMeshProUGUI));
                hkGO.transform.SetParent(slotGO.transform, false);
                RectTransform hkr = hkGO.GetComponent<RectTransform>();
                hkr.anchorMin = new Vector2(0f, 1f);
                hkr.anchorMax = new Vector2(0f, 1f);
                hkr.pivot = new Vector2(0f, 1f);
                hkr.anchoredPosition = new Vector2(5f, -3f);
                hkr.sizeDelta = new Vector2(20f, 20f);

                TextMeshProUGUI hkTxt = hkGO.GetComponent<TextMeshProUGUI>();
                if (font != null) hkTxt.font = font;
                hkTxt.alignment = TextAlignmentOptions.TopLeft;
                hkTxt.fontSize = 12f;
                hkTxt.fontStyle = FontStyles.Bold;
                hkTxt.color = new Color(0f, 0.96f, 1f, 0.95f);
                hkTxt.text = (slotIndex + 1).ToString();
                hkTxt.raycastTarget = false;
                slotUI.slotHotkeyText = hkTxt;
            }

            hlGO.transform.SetAsFirstSibling();
            iconGO.transform.SetSiblingIndex(1);
            amtGO.transform.SetAsLastSibling();

            return slotUI;
        }

        [MenuItem("OUTBREAK/Inventory/2. Nâng cấp Scene hiện tại sang Canvas Sci-Fi Prefab")]
        public static void ApplyToCurrentScene()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (sceneName.IndexOf("Lobby", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                sceneName.IndexOf("Login", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                EditorUtility.DisplayDialog("Cảnh báo", $"Không được nâng cấp Inventory vào scene '{sceneName}'! Hãy mở Map chơi (như Map1_MedicalFacility) rồi thực hiện.", "OK");
                return;
            }

            // Đảm bảo Prefab đã được tạo
            GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PATH);
            if (prefabAsset == null)
            {
                prefabAsset = CreateInventoryPrefab();
            }

            // Tắt hoặc thay thế UI cũ trong Scene
            var oldManagers = Object.FindObjectsByType<InventoryUIManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var m in oldManagers)
            {
                if (m != null && m.gameObject != null)
                {
                    Undo.DestroyObjectImmediate(m.gameObject);
                }
            }

            // Instantiate Prefab vào Scene
            GameObject newInstance = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset);
            newInstance.name = "Canvas_Inventory_HUD";
            Undo.RegisterCreatedObjectUndo(newInstance, "Apply Sci-Fi Inventory Prefab");

            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log($"<color=#22C55E>[InventoryUIBuilder] ĐÃ NÂNG CẤP GIAO DIỆN SCENE THÀNH CÔNG VỚI PREFAB CHUẨN CỦA UNITY!</color>");
        }
    }
}
#endif
