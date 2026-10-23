#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Outbreak.UI;

namespace Outbreak.Editor
{
    /// <summary>
    /// Editor Tool chuyên dụng để dựng và cập nhật Prefab giao diện Inventory Sci-Fi Glassmorphism.
    /// - 100% thực thi trong Edit Mode trong Unity Editor (TUYỆT ĐỐI KHÔNG RUNTIME).
    /// - Căn chỉnh kích thước đồng bộ 100% giữa Hotbar và Kho đồ (cùng rộng 258px, cách nhau 12px).
    /// - Khung kính tối sâu #050F17 (Alpha 0.88), viền Cyan #00F5FF (Alpha 0.35).
    /// - Header 28px: "KHO TRANG BỊ [TAB]" font SVN-Avo bold size 12.
    /// - Nền ô trống: #091622 (Alpha 0.65), viền sáng Cyan Neon #00FFFF khi selected.
    /// </summary>
    public static class InventoryUIBuilderEditor
    {
        private const string PREFAB_PATH_1 = "Assets/Prefab/UI/Canvas_Inventory_HUD.prefab";
        private const string PREFAB_PATH_2 = "Assets/Resources/UI/Canvas_Inventory_HUD.prefab";

        private const string SPR_SLOT_SLATE  = "Assets/Resources/UI/spr_panel_slot_slate.png";
        private const string SPR_SLOT_CYAN   = "Assets/Resources/UI/spr_panel_slot_cyan.png";
        private const string SPR_SLOT_ORANGE = "Assets/Resources/UI/spr_panel_slot_orange.png";
        private const string SPR_GLASS_PANEL = "Assets/Resources/UI/spr_panel_glass_neon.png";
        private const string FONT_PATH       = "Assets/Fonts/SVN-Avo_Bold_SDF.asset";

        [MenuItem("OUTBREAK/Inventory/1. Tạo & Cập nhật Prefab Inventory Sci-Fi (Edit Mode)")]
        public static GameObject CreateInventoryPrefab()
        {
            Sprite sprSlotSlate  = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_SLATE);
            Sprite sprSlotCyan   = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_CYAN);
            Sprite sprSlotOrange = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_ORANGE);
            Sprite sprGlassPanel = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_GLASS_PANEL);
            TMP_FontAsset font   = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PATH);

            if (font == null)
            {
                font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Nunito-VariableFont_wght SDF.asset")
                       ?? TMPro.TMP_Settings.defaultFontAsset;
            }

            // 1. Tạo Canvas gốc (Screen Space - Overlay)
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

            // ─────────────────────────────────────────────────────────────────
            // 3. THANH HOTBAR 4 Ô (Panel_Toolbar):
            // - Mỗi ô: 60x60 px, spacing: 6 px.
            // ─────────────────────────────────────────────────────────────────
            // 3. THANH HOTBAR 4 Ô (Panel_Toolbar):
            // - Mỗi ô: 82x82 px, spacing: 8 px.
            // - Tổng chiều rộng Hotbar = 4 * 82 + 3 * 8 = 352 px.
            // - Vị trí: Neo Bottom-Right, PosX = -25, PosY = 25.
            // ─────────────────────────────────────────────────────────────────
            float hotbarSlotSize = 82f;
            float hotbarSpacing  = 8f;
            float totalHotbarWidth = 4 * hotbarSlotSize + 3 * hotbarSpacing; // 352 px

            GameObject toolbarGO = new GameObject("Panel_Toolbar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            toolbarGO.transform.SetParent(managerGO.transform, false);
            RectTransform tbRect = toolbarGO.GetComponent<RectTransform>();
            tbRect.anchorMin = new Vector2(1f, 0f);
            tbRect.anchorMax = new Vector2(1f, 0f);
            tbRect.pivot     = new Vector2(1f, 0f);
            tbRect.sizeDelta = new Vector2(totalHotbarWidth, hotbarSlotSize);
            tbRect.anchoredPosition = new Vector2(-25f, 25f);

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

            // ─────────────────────────────────────────────────────────────────
            // 4. BẢNG KHO ĐỒ 12 Ô (Panel_InventoryTab):
            // - Kích thước: 82px x 82px mỗi ô (chuẩn cố định).
            // - Vị trí: Đặt ngay phía trên Hotbar (PosY = 120px), cùng lề phải (-25px).
            // ─────────────────────────────────────────────────────────────────
            float bagWidth  = totalHotbarWidth + 24f; // 376 px
            float bagHeight = 322f;

            GameObject bagGO = new GameObject("Panel_InventoryTab", typeof(RectTransform), typeof(Image));
            bagGO.transform.SetParent(managerGO.transform, false);
            RectTransform bagRect = bagGO.GetComponent<RectTransform>();
            bagRect.anchorMin = new Vector2(1f, 0f);
            bagRect.anchorMax = new Vector2(1f, 0f);
            bagRect.pivot     = new Vector2(1f, 0f);
            bagRect.sizeDelta = new Vector2(bagWidth, bagHeight);
            bagRect.anchoredPosition = new Vector2(-25f, 120f);

            Image bagBg = bagGO.GetComponent<Image>();
            bagBg.sprite = sprGlassPanel;
            bagBg.type = Image.Type.Sliced;
            // Nền tối sâu #050F17 (Alpha = 0.88)
            bagBg.color = new Color(5f / 255f, 15f / 255f, 23f / 255f, 0.88f);

            // Header cao 28px: Chữ "KHO TRANG BỊ [TAB]"
            GameObject headerGO = new GameObject("Header_Panel", typeof(RectTransform));
            headerGO.transform.SetParent(bagGO.transform, false);
            RectTransform hr = headerGO.GetComponent<RectTransform>();
            hr.anchorMin = new Vector2(0f, 1f);
            hr.anchorMax = new Vector2(1f, 1f);
            hr.pivot     = new Vector2(0.5f, 1f);
            hr.anchoredPosition = new Vector2(0f, -4f);
            hr.sizeDelta = new Vector2(0f, 28f);

            GameObject headerTxtGO = new GameObject("Txt_Header", typeof(RectTransform), typeof(TextMeshProUGUI));
            headerTxtGO.transform.SetParent(headerGO.transform, false);
            RectTransform htr = headerTxtGO.GetComponent<RectTransform>();
            htr.anchorMin = Vector2.zero;
            htr.anchorMax = Vector2.one;
            htr.offsetMin = Vector2.zero;
            htr.offsetMax = Vector2.zero;

            TextMeshProUGUI hTxt = headerTxtGO.GetComponent<TextMeshProUGUI>();
            if (font != null) hTxt.font = font;
            hTxt.text = "KHO TRANG BỊ [TAB]";
            hTxt.fontSize = 12f;
            hTxt.fontStyle = FontStyles.Bold;
            hTxt.characterSpacing = 1.2f;
            hTxt.alignment = TextAlignmentOptions.Center;
            // Màu Cyan nhạt #80FAFF
            hTxt.color = new Color(0.50f, 0.98f, 1f, 1f);

            // Gạch phân cách mỏng bên dưới Header (Cyan #00F5FF, Alpha 0.35)
            GameObject lineGO = new GameObject("Line_Divider", typeof(RectTransform), typeof(Image));
            lineGO.transform.SetParent(bagGO.transform, false);
            RectTransform lr = lineGO.GetComponent<RectTransform>();
            lr.anchorMin = new Vector2(0.5f, 1f);
            lr.anchorMax = new Vector2(0.5f, 1f);
            lr.pivot     = new Vector2(0.5f, 1f);
            lr.anchoredPosition = new Vector2(0f, -32f);
            lr.sizeDelta = new Vector2(236f, 1.2f);
            Image lImg = lineGO.GetComponent<Image>();
            lImg.color = new Color(0f, 0.96f, 1f, 0.35f);

            // Container_Grid 4 cột x 3 hàng (chuẩn cố định 82x82 px, khoảng cách 8px):
            float bagSlotSize = 82f;
            float bagSlotSpacing = 8f;

            GameObject gridGO = new GameObject("Container_Grid", typeof(RectTransform), typeof(GridLayoutGroup));
            gridGO.transform.SetParent(bagGO.transform, false);
            RectTransform gr = gridGO.GetComponent<RectTransform>();
            gr.anchorMin = Vector2.zero;
            gr.anchorMax = Vector2.one;
            gr.offsetMin = new Vector2(12f, 12f);
            gr.offsetMax = new Vector2(-12f, -44f);

            GridLayoutGroup glg = gridGO.GetComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(bagSlotSize, bagSlotSize);
            glg.spacing = new Vector2(bagSlotSpacing, bagSlotSpacing);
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

            // Mặc định ẩn bảng túi đồ lúc vừa vào map
            bagGO.SetActive(false);

            // ─────────────────────────────────────────────────────────────────
            // 5. TOOLTIP MÔ TẢ VẬT PHẨM (Panel_ItemTooltip):
            // ─────────────────────────────────────────────────────────────────
            GameObject ttGO = new GameObject("Panel_ItemTooltip", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            ttGO.transform.SetParent(managerGO.transform, false);
            RectTransform ttr = ttGO.GetComponent<RectTransform>();
            ttr.sizeDelta = new Vector2(210f, 85f);
            ttr.pivot = new Vector2(1f, 0.5f);

            Image ttBg = ttGO.GetComponent<Image>();
            ttBg.sprite = sprGlassPanel;
            ttBg.type = Image.Type.Sliced;
            ttBg.color = new Color(5f / 255f, 15f / 255f, 23f / 255f, 0.95f);

            CanvasGroup ttCg = ttGO.GetComponent<CanvasGroup>();
            ttCg.blocksRaycasts = false;

            // Txt_Title
            GameObject ttTitle = new GameObject("Txt_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            ttTitle.transform.SetParent(ttGO.transform, false);
            RectTransform tr1 = ttTitle.GetComponent<RectTransform>();
            tr1.anchorMin = new Vector2(0f, 1f);
            tr1.anchorMax = new Vector2(1f, 1f);
            tr1.pivot     = new Vector2(0f, 1f);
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
            tr2.pivot     = new Vector2(0f, 1f);
            tr2.anchoredPosition = new Vector2(10f, -26f);
            tr2.sizeDelta = new Vector2(-20f, 14f);
            TextMeshProUGUI ttTypeText = ttType.GetComponent<TextMeshProUGUI>();
            if (font != null) ttTypeText.font = font;
            ttTypeText.fontSize = 9.5f;
            ttTypeText.fontStyle = FontStyles.Bold;
            ttTypeText.color = new Color(1f, 0.72f, 0.05f, 0.9f);

            // Txt_Desc
            GameObject ttDesc = new GameObject("Txt_Desc", typeof(RectTransform), typeof(TextMeshProUGUI));
            ttDesc.transform.SetParent(ttGO.transform, false);
            RectTransform tr3 = ttDesc.GetComponent<RectTransform>();
            tr3.anchorMin = Vector2.zero;
            tr3.anchorMax = new Vector2(1f, 1f);
            tr3.offsetMin = new Vector2(10f, 6f);
            tr3.offsetMax = new Vector2(-10f, -44f);
            TextMeshProUGUI ttDescText = ttDesc.GetComponent<TextMeshProUGUI>();
            if (font != null) ttDescText.font = font;
            ttDescText.fontSize = 9.5f;
            ttDescText.color = new Color(0.85f, 0.9f, 0.95f, 0.9f);
            ttDescText.textWrappingMode = TextWrappingModes.Normal;

            manager.tooltipPanel = ttGO;
            manager.tooltipTitleText = ttTitleText;
            manager.tooltipTypeText = ttTypeText;
            manager.tooltipDescText = ttDescText;
            ttGO.SetActive(false);

            // ─────────────────────────────────────────────────────────────────
            // 6. DRAG GHOST (Ảnh kéo thả theo chuột):
            // ─────────────────────────────────────────────────────────────────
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

            // 7. Gán toàn bộ mảng Slots vào InventoryUIManager
            manager.slots = allSlots;

            // Lưu thành Prefab Asset tại cả 2 thư mục (Prefab/UI và Resources/UI)
            System.IO.Directory.CreateDirectory("Assets/Prefab/UI");
            System.IO.Directory.CreateDirectory("Assets/Resources/UI");

            GameObject prefabAsset = PrefabUtility.SaveAsPrefabAsset(canvasGO, PREFAB_PATH_1);
            PrefabUtility.SaveAsPrefabAsset(canvasGO, PREFAB_PATH_2);

            Object.DestroyImmediate(canvasGO);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"<color=#00F5FF>[InventoryUIBuilder] ĐÃ CẬP NHẬT PREFAB SCI-FI HOÀN TẤT TẠI: {PREFAB_PATH_1}</color>");
            return prefabAsset;
        }

        private static InventorySlotUI BuildSlotObject(Transform parent, string slotName, float size,
            bool isToolbar, int slotIndex, Sprite normal, Sprite selected, Sprite hover, TMP_FontAsset font)
        {
            GameObject slotGO = new GameObject(slotName, typeof(RectTransform), typeof(Image), typeof(InventorySlotUI), typeof(LayoutElement));
            slotGO.transform.SetParent(parent, false);

            LayoutElement le = slotGO.GetComponent<LayoutElement>();
            le.preferredWidth  = size;
            le.preferredHeight = size;

            RectTransform r = slotGO.GetComponent<RectTransform>();
            r.sizeDelta = new Vector2(size, size);

            InventorySlotUI slotUI = slotGO.GetComponent<InventorySlotUI>();
            slotUI.slotIndex   = slotIndex;
            slotUI.sprNormal   = normal;
            slotUI.sprSelected = selected;
            slotUI.sprHover    = hover;

            // Nền ô trống: Màu đen kính #091622 (Alpha = 0.65), viền mỏng xám xanh #1B3B4B
            Image bg = slotGO.GetComponent<Image>();
            bg.sprite = normal;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(9f / 255f, 22f / 255f, 34f / 255f, 0.65f);
            slotUI.slotBgImage = bg;

            // SelectionHighlight (Viền sáng Cyan Neon rực rỡ #00FFFF)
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
            hlImg.color = new Color(0f, 1f, 1f, 1f); // #00FFFF Cyan Neon rực rỡ
            hlImg.raycastTarget = false;
            slotUI.selectionHighlight = hlImg;
            hlGO.SetActive(false);

            // 2. IconContainer & Img_ItemIcon: 52x52 px lọt lòng (Padding 15px), Center, preserveAspect = true
            GameObject iconContainer = new GameObject("IconContainer", typeof(RectTransform));
            iconContainer.transform.SetParent(slotGO.transform, false);
            RectTransform cr = iconContainer.GetComponent<RectTransform>();
            cr.anchorMin = new Vector2(0.5f, 0.5f);
            cr.anchorMax = new Vector2(0.5f, 0.5f);
            cr.pivot     = new Vector2(0.5f, 0.5f);
            cr.anchoredPosition = Vector2.zero;
            cr.sizeDelta = new Vector2(52f, 52f);

            GameObject iconGO = new GameObject("Img_ItemIcon", typeof(RectTransform), typeof(Image));
            iconGO.transform.SetParent(iconContainer.transform, false);
            RectTransform ir = iconGO.GetComponent<RectTransform>();
            ir.anchorMin = new Vector2(0.5f, 0.5f);
            ir.anchorMax = new Vector2(0.5f, 0.5f);
            ir.pivot     = new Vector2(0.5f, 0.5f);
            ir.anchoredPosition = Vector2.zero;
            ir.sizeDelta = new Vector2(52f, 52f);

            Image iconImg = iconGO.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.enabled = false;
            iconImg.raycastTarget = false;
            slotUI.slotIcon = iconImg;

            // 3. Phím tắt Txt_KeyNumber (1, 2, 3, 4 ở Hotbar) - Góc trên trái: Pos (6, -6), Font size 14 Bold Cyan #00F5FF
            if (isToolbar)
            {
                GameObject hkGO = new GameObject("Txt_KeyNumber", typeof(RectTransform), typeof(TextMeshProUGUI));
                hkGO.transform.SetParent(slotGO.transform, false);
                RectTransform hkr = hkGO.GetComponent<RectTransform>();
                hkr.anchorMin = new Vector2(0f, 1f);
                hkr.anchorMax = new Vector2(0f, 1f);
                hkr.pivot     = new Vector2(0f, 1f);
                hkr.anchoredPosition = new Vector2(6f, -6f);
                hkr.sizeDelta = new Vector2(24f, 24f);

                TextMeshProUGUI hkTxt = hkGO.GetComponent<TextMeshProUGUI>();
                if (font != null) hkTxt.font = font;
                hkTxt.alignment = TextAlignmentOptions.TopLeft;
                hkTxt.fontSize = 14f;
                hkTxt.fontStyle = FontStyles.Bold;
                hkTxt.color = new Color(0f, 0.96f, 1f, 1f); // #00F5FF Cyan Neon
                hkTxt.text = (slotIndex + 1).ToString();
                hkTxt.raycastTarget = false;
                slotUI.slotHotkeyText = hkTxt;
            }

            // 4. Số lượng Txt_StackCount - Góc dưới phải: Anchor Bottom-Right, Pivot (1, 0), Pos (-6, 6), Font size 13.5-14 Bold White có Outline
            GameObject amtGO = new GameObject("Txt_StackCount", typeof(RectTransform), typeof(TextMeshProUGUI));
            amtGO.transform.SetParent(slotGO.transform, false);
            RectTransform ar = amtGO.GetComponent<RectTransform>();
            ar.anchorMin = new Vector2(1f, 0f);
            ar.anchorMax = new Vector2(1f, 0f);
            ar.pivot     = new Vector2(1f, 0f);
            ar.anchoredPosition = new Vector2(-6f, 6f);
            ar.sizeDelta = new Vector2(44f, 22f);

            TextMeshProUGUI amtTxt = amtGO.GetComponent<TextMeshProUGUI>();
            if (font != null) amtTxt.font = font;
            amtTxt.alignment = TextAlignmentOptions.BottomRight;
            amtTxt.fontSize = 13.5f;
            amtTxt.fontStyle = FontStyles.Bold;
            amtTxt.color = Color.white;
            amtTxt.text = "";
            amtTxt.raycastTarget = false;
            amtTxt.outlineWidth = 0.25f;
            amtTxt.outlineColor = new Color32(0, 0, 0, 230);
            slotUI.slotAmountText = amtTxt;

            hlGO.transform.SetAsFirstSibling();
            iconContainer.transform.SetSiblingIndex(1);
            amtGO.transform.SetAsLastSibling();

            return slotUI;
        }

        [MenuItem("OUTBREAK/Inventory/2. Nâng cấp trực tiếp ToolbarPanel & BagPanel trên Scene hiện tại")]
        public static void ApplyToCurrentScene()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (sceneName.IndexOf("Lobby", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                sceneName.IndexOf("Login", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                EditorUtility.DisplayDialog("Cảnh báo", $"Không được gắn Inventory vào scene '{sceneName}'! Hãy mở Map chơi (như Map1_MedicalFacility) rồi thực hiện.", "OK");
                return;
            }

            Sprite sprSlotSlate  = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_SLATE);
            Sprite sprSlotCyan   = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_CYAN);
            Sprite sprSlotOrange = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_ORANGE);
            Sprite sprGlassPanel = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_GLASS_PANEL);
            TMP_FontAsset font   = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PATH)
                                   ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Nunito-VariableFont_wght SDF.asset")
                                   ?? TMPro.TMP_Settings.defaultFontAsset;

            // 1. Tìm ToolbarPanel và BagPanel có sẵn trong Scene (nằm trong Canvas =========)
            GameObject toolbarGO = GameObject.Find("ToolbarPanel") ?? GameObject.Find("Panel_Toolbar");
            GameObject bagGO = GameObject.Find("BagPanel") ?? GameObject.Find("Panel_InventoryTab");

            // Tìm Canvas chính của Scene (thường là Canvas =========)
            Canvas targetCanvas = null;
            if (toolbarGO != null) targetCanvas = toolbarGO.GetComponentInParent<Canvas>();
            if (targetCanvas == null && bagGO != null) targetCanvas = bagGO.GetComponentInParent<Canvas>();
            if (targetCanvas == null)
            {
                var allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var c in allCanvases)
                {
                    if (c.name.Contains("Canvas") && !c.name.Contains("CCTV") && !c.name.Contains("Quiz"))
                    {
                        targetCanvas = c;
                        break;
                    }
                }
            }

            if (targetCanvas == null)
            {
                Debug.LogWarning("[InventoryUIBuilder] Không tìm thấy Canvas trong Scene hiện tại!");
                return;
            }

            // Ghi nhận Undo toàn bộ thay đổi
            Undo.RegisterFullObjectHierarchyUndo(targetCanvas.gameObject, "Upgrade Inventory Sci-Fi in Scene");

            float totalWidth = 258f; // Chiều rộng chuẩn xác của Hotbar & Bag

            // 2. Nâng cấp ToolbarPanel (Hotbar 4 ô) có sẵn
            if (toolbarGO != null)
            {
                RectTransform tbRT = toolbarGO.GetComponent<RectTransform>();
                tbRT.anchorMin = new Vector2(1f, 0f);
                tbRT.anchorMax = new Vector2(1f, 0f);
                tbRT.pivot = new Vector2(1f, 0f);
                tbRT.anchoredPosition = new Vector2(-30f, 30f);
                tbRT.sizeDelta = new Vector2(totalWidth, 60f);

                HorizontalLayoutGroup hg = toolbarGO.GetComponent<HorizontalLayoutGroup>();
                if (hg == null) hg = toolbarGO.AddComponent<HorizontalLayoutGroup>();
                hg.childControlWidth = false;
                hg.childControlHeight = false;
                hg.childForceExpandWidth = false;
                hg.childForceExpandHeight = false;
                hg.childAlignment = TextAnchor.MiddleRight;
                hg.spacing = 6f;

                // Nâng cấp từng ô trong Toolbar
                var slotUIs = toolbarGO.GetComponentsInChildren<InventorySlotUI>(true);
                for (int i = 0; i < slotUIs.Length; i++)
                {
                    var s = slotUIs[i];
                    RectTransform sRT = s.GetComponent<RectTransform>();
                    sRT.sizeDelta = new Vector2(60f, 60f);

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

                    // Tắt outline cũ
                    var outline = s.GetComponent<Outline>();
                    if (outline != null) outline.enabled = false;

                    // Tắt slotNameText
                    if (s.slotNameText != null) s.slotNameText.enabled = false;

                    // Thêm/cập nhật HotkeyText (1, 2, 3, 4)
                    Transform hkT = s.transform.Find("HotkeyText");
                    if (hkT == null)
                    {
                        GameObject hkGO = new GameObject("HotkeyText", typeof(RectTransform), typeof(TextMeshProUGUI));
                        hkGO.transform.SetParent(s.transform, false);
                        hkT = hkGO.transform;
                    }
                    RectTransform hkr = hkT.GetComponent<RectTransform>();
                    hkr.anchorMin = new Vector2(0f, 1f);
                    hkr.anchorMax = new Vector2(0f, 1f);
                    hkr.pivot = new Vector2(0f, 1f);
                    hkr.anchoredPosition = new Vector2(4f, -3f);
                    hkr.sizeDelta = new Vector2(18f, 18f);

                    TextMeshProUGUI hkTxt = hkT.GetComponent<TextMeshProUGUI>();
                    if (font != null) hkTxt.font = font;
                    hkTxt.fontSize = 11f;
                    hkTxt.fontStyle = FontStyles.Bold;
                    hkTxt.color = new Color(0.5f, 0.98f, 1f, 0.95f);
                    hkTxt.text = (i + 1).ToString();
                    hkTxt.alignment = TextAlignmentOptions.TopLeft;
                    s.slotHotkeyText = hkTxt;
                }
            }

            // 3. Nâng cấp BagPanel (Kho đồ 12 ô) có sẵn
            if (bagGO != null)
            {
                RectTransform bagRT = bagGO.GetComponent<RectTransform>();
                bagRT.anchorMin = new Vector2(1f, 0f);
                bagRT.anchorMax = new Vector2(1f, 0f);
                bagRT.pivot = new Vector2(1f, 0f);
                bagRT.anchoredPosition = new Vector2(-30f, 102f); // Cách Hotbar 12px
                bagRT.sizeDelta = new Vector2(totalWidth, 226f);

                Image bagImg = bagGO.GetComponent<Image>();
                if (bagImg != null)
                {
                    bagImg.sprite = sprGlassPanel;
                    bagImg.type = Image.Type.Sliced;
                    bagImg.color = new Color(5f / 255f, 15f / 255f, 23f / 255f, 0.88f);
                }

                // Tắt outline cũ của BagPanel
                var bOutline = bagGO.GetComponent<Outline>();
                if (bOutline != null) bOutline.enabled = false;

                // Thêm/cập nhật Header "KHO TRANG BỊ [TAB]"
                Transform hdrT = bagGO.transform.Find("Header_Panel");
                if (hdrT == null)
                {
                    GameObject hdrGO = new GameObject("Header_Panel", typeof(RectTransform));
                    hdrGO.transform.SetParent(bagGO.transform, false);
                    hdrT = hdrGO.transform;
                }
                RectTransform hr = hdrT.GetComponent<RectTransform>();
                hr.anchorMin = new Vector2(0f, 1f);
                hr.anchorMax = new Vector2(1f, 1f);
                hr.pivot = new Vector2(0.5f, 1f);
                hr.anchoredPosition = new Vector2(0f, -4f);
                hr.sizeDelta = new Vector2(0f, 28f);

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
                tr.offsetMin = new Vector2(12f, 0f);
                tr.offsetMax = new Vector2(-12f, 0f);

                TextMeshProUGUI titleTxt = titleT.GetComponent<TextMeshProUGUI>();
                if (font != null) titleTxt.font = font;
                titleTxt.text = "KHO TRANG BỊ  <color=#00F5FF>[TAB]</color>";
                titleTxt.fontSize = 11.5f;
                titleTxt.fontStyle = FontStyles.Bold;
                titleTxt.characterSpacing = 1.2f;
                titleTxt.color = new Color(0.75f, 0.92f, 1f, 0.95f);
                titleTxt.alignment = TextAlignmentOptions.MidlineLeft;

                // Nâng cấp từng ô trong Túi đồ
                var bagSlots = bagGO.GetComponentsInChildren<InventorySlotUI>(true);
                for (int i = 0; i < bagSlots.Length; i++)
                {
                    var s = bagSlots[i];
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
            }

            // 4. Đồng bộ tham chiếu vào InventoryUIManager
            InventoryUIManager manager = targetCanvas.GetComponentInChildren<InventoryUIManager>(true);
            if (manager != null)
            {
                manager.toolbarPanel = toolbarGO;
                manager.inventoryBagPanel = bagGO;
                manager.rootCanvas = targetCanvas;

                List<InventorySlotUI> allSlotsList = new List<InventorySlotUI>();
                if (toolbarGO != null) allSlotsList.AddRange(toolbarGO.GetComponentsInChildren<InventorySlotUI>(true));
                if (bagGO != null) allSlotsList.AddRange(bagGO.GetComponentsInChildren<InventorySlotUI>(true));
                manager.slots = allSlotsList.ToArray();

                for (int i = 0; i < manager.slots.Length; i++)
                {
                    if (manager.slots[i] != null)
                    {
                        manager.slots[i].slotIndex = i;
                        manager.slots[i].parentUIManager = manager;
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log($"<color=#22C55E>[InventoryUIBuilder] ĐÃ NÂNG CẤP TRỰC TIẾP TOOLBAR VÀ BAGPANEL TRÊN CANVAS THÀNH CÔNG!</color>");
            EditorUtility.DisplayDialog("Thành công", "Đã nâng cấp ToolbarPanel và BagPanel trên Scene hiện tại sang giao diện Sci-Fi Glassmorphism hoàn chỉnh!\nNhấn Ctrl + S để lưu Scene lại.", "OK");
        }
    }
}
#endif

