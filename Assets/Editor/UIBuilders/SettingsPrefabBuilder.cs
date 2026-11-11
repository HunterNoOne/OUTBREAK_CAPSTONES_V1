using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.Lobby;

namespace OUTBREAK.Editor
{
    /// <summary>
    /// Công cụ Editor tạo Prefab Cài đặt chuẩn 2 CỘT (Master-Detail) Sci-Fi Glassmorphism AAA cho game OUTBREAK.
    /// Khắc phục 100% hiện tượng xuyên thấu nền (Background Bleed-Through) bằng Card Backdrop nguyên khối.
    /// Thiết kế chuẩn hóa: Tab Bar có LED Indicator, các nút chức năng đồng bộ và tương phản cao.
    /// Tuyệt đối KHÔNG sinh GameObject UI bằng code lúc chơi game.
    /// </summary>
    public static class SettingsPrefabBuilder
    {
        [MenuItem("Outbreak/UI Builders/Build Settings Modal Prefab", false, 20)]
        [MenuItem("Outbreak/UI Builders/Build Settings Modal Prefab (Alt)", false, 20)]
        public static void BuildPrefabAndAttachToScene()
        {
            string prefabDir = "Assets/Prefabs/UI";
            if (!Directory.Exists(prefabDir))
            {
                Directory.CreateDirectory(prefabDir);
                AssetDatabase.Refresh();
            }

            string prefabPath = $"{prefabDir}/Modal_Settings.prefab";

            // 1. Tải Font tiếng Việt chuẩn OUTBREAK
            TMP_FontAsset fontTitle = LoadFontAsset("Assets/Fonts/SVN-Avo_Bold_SDF.asset");
            TMP_FontAsset fontBody  = LoadFontAsset("Assets/Fonts/SVN-Avo SDF.asset");
            if (fontTitle == null) fontTitle = TMP_Settings.defaultFontAsset;
            if (fontBody == null)  fontBody  = fontTitle;

            // 2. Tải toàn bộ Sprite UI gốc chất lượng cao của dự án
            Sprite sprPanelGlass = LoadSprite("Assets/Resources/UI/spr_panel_glass_neon.png");
            Sprite sprSlotCyan   = LoadSprite("Assets/Resources/UI/spr_panel_slot_cyan.png");
            Sprite sprSlotSlate  = LoadSprite("Assets/Resources/UI/spr_panel_slot_slate.png");
            Sprite sprSlotOrange = LoadSprite("Assets/Resources/UI/spr_panel_slot_orange.png");
            Sprite sprInputField = LoadSprite("Assets/Resources/UI/spr_input_field.png");
            Sprite sprIconGear   = LoadSprite("Assets/Resources/UI/spr_icon_settings.png");
            Sprite sprSliderHandle = EnsureSliderHandleSprite();

            // 3. Root Modal_Settings (Phủ toàn Canvas)
            GameObject root = new GameObject("Modal_Settings", typeof(RectTransform));
            RectTransform rootRT = root.GetComponent<RectTransform>();
            rootRT.anchorMin = Vector2.zero;
            rootRT.anchorMax = Vector2.one;
            rootRT.offsetMin = Vector2.zero;
            rootRT.offsetMax = Vector2.zero;

            // 4. Dim Background (Lớp phủ tối điện ảnh đen mờ sâu, chặn 100% click xuống background)
            GameObject dim = new GameObject("Dim_Background", typeof(RectTransform), typeof(Image), typeof(Button));
            dim.transform.SetParent(root.transform, false);
            RectTransform dimRT = dim.GetComponent<RectTransform>();
            dimRT.anchorMin = Vector2.zero;
            dimRT.anchorMax = Vector2.one;
            dimRT.offsetMin = Vector2.zero;
            dimRT.offsetMax = Vector2.zero;
            Image dimImg = dim.GetComponent<Image>();
            dimImg.color = new Color(0.01f, 0.02f, 0.04f, 0.90f); // Tối sầm sảnh để nổi bật popup
            dimImg.raycastTarget = true;

            // 5. Dialog_Card (Khung kích thước chuẩn 960 x 590)
            GameObject card = new GameObject("Dialog_Card", typeof(RectTransform), typeof(CanvasGroup));
            card.transform.SetParent(root.transform, false);
            RectTransform cardRT = card.GetComponent<RectTransform>();
            cardRT.anchorMin = new Vector2(0.5f, 0.5f);
            cardRT.anchorMax = new Vector2(0.5f, 0.5f);
            cardRT.pivot = new Vector2(0.5f, 0.5f);
            cardRT.anchoredPosition = Vector2.zero;
            cardRT.sizeDelta = new Vector2(960f, 590f);

            CanvasGroup cg = card.GetComponent<CanvasGroup>();
            cg.alpha = 1f;
            cg.interactable = true;
            cg.blocksRaycasts = true;

            // 5.0 CARD BACKDROP (TẤM CHẮN ĐEN NGUYÊN KHỐI - CHỐNG XUYÊN THẤU 100%)
            // Đây là yếu tố cốt lõi giúp chặn đứng hoàn toàn chữ "TẠO PHÒNG" hay sảnh phía sau đè lên!
            GameObject cardBackdrop = new GameObject("Card_Backdrop", typeof(RectTransform), typeof(Image));
            cardBackdrop.transform.SetParent(card.transform, false);
            RectTransform cbdRT = cardBackdrop.GetComponent<RectTransform>();
            cbdRT.anchorMin = Vector2.zero;
            cbdRT.anchorMax = Vector2.one;
            cbdRT.offsetMin = Vector2.zero;
            cbdRT.offsetMax = Vector2.zero;
            Image cbdImg = cardBackdrop.GetComponent<Image>();
            cbdImg.color = new Color(0.04f, 0.07f, 0.11f, 0.99f); // Nền đen xanh thẫm đặc quánh
            cbdImg.raycastTarget = true;

            // 5.1 Khung viền Neon Cyan ngoài (Frame Glow)
            GameObject cardFrame = new GameObject("Card_Frame", typeof(RectTransform), typeof(Image));
            cardFrame.transform.SetParent(card.transform, false);
            RectTransform cfRT = cardFrame.GetComponent<RectTransform>();
            cfRT.anchorMin = Vector2.zero;
            cfRT.anchorMax = Vector2.one;
            cfRT.offsetMin = Vector2.zero;
            cfRT.offsetMax = Vector2.zero;
            Image cfImg = cardFrame.GetComponent<Image>();
            cfImg.sprite = sprPanelGlass;
            cfImg.type = Image.Type.Sliced;
            cfImg.color = Color.white;
            cfImg.raycastTarget = false;

            // 5.2 Vạch phát quang nóc card (Glow Top Line)
            GameObject topGlow = new GameObject("TopGlow", typeof(RectTransform), typeof(Image));
            topGlow.transform.SetParent(card.transform, false);
            RectTransform tgRT = topGlow.GetComponent<RectTransform>();
            tgRT.anchorMin = new Vector2(0.5f, 1f);
            tgRT.anchorMax = new Vector2(0.5f, 1f);
            tgRT.pivot = new Vector2(0.5f, 1f);
            tgRT.anchoredPosition = new Vector2(0f, -3f);
            tgRT.sizeDelta = new Vector2(380f, 2.5f);
            Image tgImg = topGlow.GetComponent<Image>();
            tgImg.sprite = sprSlotCyan;
            tgImg.type = Image.Type.Sliced;
            tgImg.color = new Color(0f, 0.95f, 1f, 0.9f);
            tgImg.raycastTarget = false;

            // 5.3 Header Bar
            GameObject headerBar = new GameObject("Header_Bar", typeof(RectTransform));
            headerBar.transform.SetParent(card.transform, false);
            RectTransform hbRT = headerBar.GetComponent<RectTransform>();
            hbRT.anchorMin = new Vector2(0f, 1f);
            hbRT.anchorMax = new Vector2(1f, 1f);
            hbRT.pivot = new Vector2(0.5f, 1f);
            hbRT.anchoredPosition = new Vector2(0f, -12f);
            hbRT.sizeDelta = new Vector2(-44f, 52f);

            // Icon Bánh Răng
            if (sprIconGear != null)
            {
                GameObject iconGearObj = new GameObject("Icon_Gear", typeof(RectTransform), typeof(Image));
                iconGearObj.transform.SetParent(headerBar.transform, false);
                RectTransform igRT = iconGearObj.GetComponent<RectTransform>();
                igRT.anchorMin = new Vector2(0f, 0.5f);
                igRT.anchorMax = new Vector2(0f, 0.5f);
                igRT.pivot = new Vector2(0f, 0.5f);
                igRT.anchoredPosition = new Vector2(12f, 0f);
                igRT.sizeDelta = new Vector2(32f, 32f);
                Image igImg = iconGearObj.GetComponent<Image>();
                igImg.sprite = sprIconGear;
                igImg.color = new Color(0f, 0.95f, 1f, 0.95f);
                igImg.raycastTarget = false;
            }

            // Tag Sci-Fi nhỏ
            GameObject tagObj = new GameObject("Txt_Tag", typeof(RectTransform), typeof(TextMeshProUGUI));
            tagObj.transform.SetParent(headerBar.transform, false);
            RectTransform tagRT = tagObj.GetComponent<RectTransform>();
            tagRT.anchorMin = new Vector2(0f, 1f);
            tagRT.anchorMax = new Vector2(0f, 1f);
            tagRT.pivot = new Vector2(0f, 1f);
            tagRT.anchoredPosition = new Vector2(54f, -4f);
            tagRT.sizeDelta = new Vector2(350f, 16f);
            TextMeshProUGUI tagTxt = tagObj.GetComponent<TextMeshProUGUI>();
            tagTxt.font = fontTitle;
            tagTxt.text = "OUTBREAK // CONFIGURATION SYSTEM";
            tagTxt.fontSize = 10f;
            tagTxt.fontStyle = FontStyles.Bold;
            tagTxt.characterSpacing = 2.2f;
            tagTxt.color = new Color(0f, 0.88f, 1f, 0.85f);

            // Tiêu đề chính
            GameObject titleObj = new GameObject("Txt_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(headerBar.transform, false);
            RectTransform titleRT = titleObj.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0f, 0f);
            titleRT.anchorMax = new Vector2(0f, 0f);
            titleRT.pivot = new Vector2(0f, 0f);
            titleRT.anchoredPosition = new Vector2(54f, 4f);
            titleRT.sizeDelta = new Vector2(350f, 28f);
            TextMeshProUGUI titleTxt = titleObj.GetComponent<TextMeshProUGUI>();
            titleTxt.font = fontTitle;
            titleTxt.text = "CÀI ĐẶT HỆ THỐNG";
            titleTxt.fontSize = 20;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.color = Color.white;

            // Nút đóng góc phải "Btn_CloseX"
            GameObject closeXObj = new GameObject("Btn_CloseX", typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIButtonHoverEffect));
            closeXObj.transform.SetParent(headerBar.transform, false);
            RectTransform cxRT = closeXObj.GetComponent<RectTransform>();
            cxRT.anchorMin = new Vector2(1f, 0.5f);
            cxRT.anchorMax = new Vector2(1f, 0.5f);
            cxRT.pivot = new Vector2(1f, 0.5f);
            cxRT.anchoredPosition = new Vector2(-6f, 0f);
            cxRT.sizeDelta = new Vector2(36f, 36f);

            Image cxImg = closeXObj.GetComponent<Image>();
            cxImg.sprite = sprSlotSlate;
            cxImg.type = Image.Type.Sliced;
            cxImg.color = new Color(0.18f, 0.28f, 0.38f, 0.9f);

            GameObject xTextObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            xTextObj.transform.SetParent(closeXObj.transform, false);
            RectTransform xtRT = xTextObj.GetComponent<RectTransform>();
            xtRT.anchorMin = Vector2.zero;
            xtRT.anchorMax = Vector2.one;
            xtRT.sizeDelta = Vector2.zero;
            TextMeshProUGUI xtTxt = xTextObj.GetComponent<TextMeshProUGUI>();
            xtTxt.font = fontTitle;
            xtTxt.text = "X";
            xtTxt.fontSize = 17;
            xtTxt.fontStyle = FontStyles.Bold;
            xtTxt.color = new Color(0f, 0.95f, 1f, 1f);
            xtTxt.alignment = TextAlignmentOptions.Center;

            // Đường phân cách trên (Divider Top)
            GameObject divTop = new GameObject("Divider_Top", typeof(RectTransform), typeof(Image));
            divTop.transform.SetParent(card.transform, false);
            RectTransform dtRT = divTop.GetComponent<RectTransform>();
            dtRT.anchorMin = new Vector2(0.5f, 1f);
            dtRT.anchorMax = new Vector2(0.5f, 1f);
            dtRT.pivot = new Vector2(0.5f, 1f);
            dtRT.anchoredPosition = new Vector2(0f, -68f);
            dtRT.sizeDelta = new Vector2(900f, 1.5f);
            Image dtImg = divTop.GetComponent<Image>();
            dtImg.sprite = sprSlotCyan;
            dtImg.type = Image.Type.Sliced;
            dtImg.color = new Color(0f, 0.9f, 1f, 0.25f);
            dtImg.raycastTarget = false;

            // 6. Content_Area (Khu vực 2 cột)
            GameObject contentArea = new GameObject("Content_Area", typeof(RectTransform));
            contentArea.transform.SetParent(card.transform, false);
            RectTransform caRT = contentArea.GetComponent<RectTransform>();
            caRT.anchorMin = Vector2.zero;
            caRT.anchorMax = Vector2.one;
            caRT.offsetMin = new Vector2(28f, 75f);
            caRT.offsetMax = new Vector2(-28f, -76f);

            // 6.0 Nền mờ cho khu vực Panel bên phải
            GameObject panelBackplate = new GameObject("Panel_Backplate", typeof(RectTransform), typeof(Image));
            panelBackplate.transform.SetParent(contentArea.transform, false);
            RectTransform pbpRT = panelBackplate.GetComponent<RectTransform>();
            pbpRT.anchorMin = Vector2.zero;
            pbpRT.anchorMax = Vector2.one;
            pbpRT.offsetMin = new Vector2(240f, 0f);
            pbpRT.offsetMax = Vector2.zero;
            Image pbpImg = panelBackplate.GetComponent<Image>();
            pbpImg.sprite = sprSlotSlate;
            pbpImg.type = Image.Type.Sliced;
            pbpImg.color = new Color(0.03f, 0.06f, 0.10f, 0.75f);

            // Đường phân cách dọc giữa Sidebar và Panels
            GameObject vDiv = new GameObject("Vertical_Divider", typeof(RectTransform), typeof(Image));
            vDiv.transform.SetParent(contentArea.transform, false);
            RectTransform vdRT = vDiv.GetComponent<RectTransform>();
            vdRT.anchorMin = new Vector2(0f, 0f);
            vdRT.anchorMax = new Vector2(0f, 1f);
            vdRT.pivot = new Vector2(0.5f, 0.5f);
            vdRT.anchoredPosition = new Vector2(230f, 0f);
            vdRT.sizeDelta = new Vector2(1.5f, 0f);
            Image vdImg = vDiv.GetComponent<Image>();
            vdImg.sprite = sprSlotCyan;
            vdImg.type = Image.Type.Sliced;
            vdImg.color = new Color(0f, 0.9f, 1f, 0.20f);
            vdImg.raycastTarget = false;

            // 6.1. Sidebar_Tabs (Cột trái rộng 220, có thanh chỉ báo LED active)
            GameObject sidebar = new GameObject("Sidebar_Tabs", typeof(RectTransform), typeof(VerticalLayoutGroup));
            sidebar.transform.SetParent(contentArea.transform, false);
            RectTransform sbRT = sidebar.GetComponent<RectTransform>();
            sbRT.anchorMin = new Vector2(0f, 0f);
            sbRT.anchorMax = new Vector2(0f, 1f);
            sbRT.pivot = new Vector2(0f, 0.5f);
            sbRT.anchoredPosition = Vector2.zero;
            sbRT.sizeDelta = new Vector2(220f, 0f);

            VerticalLayoutGroup sbVLG = sidebar.GetComponent<VerticalLayoutGroup>();
            sbVLG.spacing = 10f;
            sbVLG.childControlWidth = true;
            sbVLG.childControlHeight = false;
            sbVLG.childForceExpandWidth = true;
            sbVLG.childForceExpandHeight = false;

            Button tabBtnAccount  = CreateTabButtonWithIndicator(sidebar.transform, "Tab_Btn_Account", "01  TÀI KHOẢN", true, sprSlotSlate, fontTitle);
            Button tabBtnAudio    = CreateTabButtonWithIndicator(sidebar.transform, "Tab_Btn_Audio", "02  ÂM THANH", false, sprSlotSlate, fontTitle);
            Button tabBtnGraphics = CreateTabButtonWithIndicator(sidebar.transform, "Tab_Btn_Graphics", "03  ĐỒ HỌA", false, sprSlotSlate, fontTitle);
            Button tabBtnControls = CreateTabButtonWithIndicator(sidebar.transform, "Tab_Btn_Controls", "04  ĐIỀU KHIỂN", false, sprSlotSlate, fontTitle);

            // 6.2. Panels_Container (Cột phải rộng 645)
            GameObject panelsContainer = new GameObject("Panels_Container", typeof(RectTransform));
            panelsContainer.transform.SetParent(contentArea.transform, false);
            RectTransform pcRT = panelsContainer.GetComponent<RectTransform>();
            pcRT.anchorMin = Vector2.zero;
            pcRT.anchorMax = Vector2.one;
            pcRT.offsetMin = new Vector2(250f, 8f);
            pcRT.offsetMax = new Vector2(-10f, -8f);

            // ── PANEL 1: Panel_Account ──
            GameObject panelAccount = new GameObject("Panel_Account", typeof(RectTransform), typeof(VerticalLayoutGroup));
            panelAccount.transform.SetParent(panelsContainer.transform, false);
            RectTransform paRT = panelAccount.GetComponent<RectTransform>();
            paRT.anchorMin = Vector2.zero;
            paRT.anchorMax = Vector2.one;
            paRT.offsetMin = Vector2.zero;
            paRT.offsetMax = Vector2.zero;

            VerticalLayoutGroup paVLG = panelAccount.GetComponent<VerticalLayoutGroup>();
            paVLG.spacing = 10f;
            paVLG.childControlWidth = true;
            paVLG.childControlHeight = false;
            paVLG.childForceExpandWidth = true;
            paVLG.childForceExpandHeight = false;

            CreateAccountRowSimple(panelAccount.transform, "Row_Username", "TÊN ĐĂNG NHẬP", "---", 
                sprSlotSlate, fontTitle, fontBody, out TextMeshProUGUI txtUsername);

            CreateAccountRowWithButton(panelAccount.transform, "Row_UID", "UID NGƯỜI CHƠI", "---", "SAO CHÉP",
                sprSlotSlate, sprSlotCyan, fontTitle, fontBody, out TextMeshProUGUI txtPlayerUID, out Button btnCopyUID, 115f);

            CreateAccountRowWithButton(panelAccount.transform, "Row_Nickname", "BIỆT DANH HIỂN THỊ", "---", "ĐỔI TÊN",
                sprSlotSlate, sprSlotCyan, fontTitle, fontBody, out TextMeshProUGUI txtNickname, out Button btnEditNickname, 115f);

            CreateAccountRowWithButton(panelAccount.transform, "Row_Google", "LIÊN KẾT GMAIL / GOOGLE", "[CHƯA LIÊN KẾT] Dễ mất dữ liệu", "LIÊN KẾT GOOGLE",
                sprSlotSlate, sprSlotCyan, fontTitle, fontBody, out TextMeshProUGUI txtGoogleStatus, out Button btnLinkGoogle, 170f);

            // Dòng thông báo trạng thái liên kết
            GameObject linkStatusObj = new GameObject("Txt_LinkStatus", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            linkStatusObj.transform.SetParent(panelAccount.transform, false);
            linkStatusObj.GetComponent<LayoutElement>().preferredHeight = 26f;
            TextMeshProUGUI txtLinkStatus = linkStatusObj.GetComponent<TextMeshProUGUI>();
            txtLinkStatus.font = fontBody;
            txtLinkStatus.text = "";
            txtLinkStatus.fontSize = 13f;
            txtLinkStatus.color = new Color(0f, 0.92f, 1f, 0.95f);
            txtLinkStatus.alignment = TextAlignmentOptions.Center;

            // ── PANEL 2: Panel_Audio ──
            GameObject panelAudio = new GameObject("Panel_Audio", typeof(RectTransform), typeof(VerticalLayoutGroup));
            panelAudio.transform.SetParent(panelsContainer.transform, false);
            RectTransform paudRT = panelAudio.GetComponent<RectTransform>();
            paudRT.anchorMin = Vector2.zero;
            paudRT.anchorMax = Vector2.one;
            paudRT.offsetMin = Vector2.zero;
            paudRT.offsetMax = Vector2.zero;

            VerticalLayoutGroup paudVLG = panelAudio.GetComponent<VerticalLayoutGroup>();
            paudVLG.spacing = 10f;
            paudVLG.childControlWidth = true;
            paudVLG.childControlHeight = false;
            paudVLG.childForceExpandWidth = true;
            paudVLG.childForceExpandHeight = false;

            Slider sMaster = CreateSciFiSliderRowLayout(panelAudio.transform, "Slider_MasterVolume", "ÂM LƯỢNG TỔNG (MASTER)", 
                sprSlotSlate, sprInputField, sprSlotCyan, sprSliderHandle, fontTitle, out TextMeshProUGUI txtMasterVal);

            Slider sMusic = CreateSciFiSliderRowLayout(panelAudio.transform, "Slider_MusicVolume", "NHẠC NỀN (MUSIC / BGM)", 
                sprSlotSlate, sprInputField, sprSlotCyan, sprSliderHandle, fontTitle, out TextMeshProUGUI txtMusicVal);

            Slider sSFX = CreateSciFiSliderRowLayout(panelAudio.transform, "Slider_SFXVolume", "HIỆU ỨNG ÂM THANH (SFX)", 
                sprSlotSlate, sprInputField, sprSlotCyan, sprSliderHandle, fontTitle, out TextMeshProUGUI txtSFXVal);

            CreateInfoCard(panelAudio.transform, "Card_AudioInfo", 
                "<b>THÔNG TIN HỆ THỐNG ÂM THANH:</b>\n" +
                "• Tối ưu hóa âm thanh không gian 3D (Spatial Audio) theo vị trí quái vật và tiếng bước chân.\n" +
                "• Khuyên dùng tai nghe (Headphones) để định hướng nguy hiểm chuẩn xác nhất trong bóng tối.", 
                sprSlotSlate, fontBody, 110f);

            // ── PANEL 3: Panel_Graphics ──
            GameObject panelGraphics = new GameObject("Panel_Graphics", typeof(RectTransform), typeof(VerticalLayoutGroup));
            panelGraphics.transform.SetParent(panelsContainer.transform, false);
            RectTransform pgRT = panelGraphics.GetComponent<RectTransform>();
            pgRT.anchorMin = Vector2.zero;
            pgRT.anchorMax = Vector2.one;
            pgRT.offsetMin = Vector2.zero;
            pgRT.offsetMax = Vector2.zero;

            VerticalLayoutGroup pgVLG = panelGraphics.GetComponent<VerticalLayoutGroup>();
            pgVLG.spacing = 10f;
            pgVLG.childControlWidth = true;
            pgVLG.childControlHeight = false;
            pgVLG.childForceExpandWidth = true;
            pgVLG.childForceExpandHeight = false;

            Toggle toggleFullscreen = CreateSciFiToggleRowLayout(panelGraphics.transform, "Toggle_Fullscreen", "CHẾ ĐỘ TOÀN MÀN HÌNH (FULLSCREEN)", 
                sprSlotSlate, sprInputField, sprSliderHandle, fontTitle);

            Toggle toggleVSync = CreateSciFiToggleRowLayout(panelGraphics.transform, "Toggle_VSync", "ĐỒNG BỘ DỌC (V-SYNC - KHÓA TẦN SỐ QUÉT)", 
                sprSlotSlate, sprInputField, sprSliderHandle, fontTitle);

            Toggle toggleShowFPS = CreateSciFiToggleRowLayout(panelGraphics.transform, "Toggle_ShowFPS", "HIỂN THỊ CHỈ SỐ KHUNG HÌNH (SHOW FPS)", 
                sprSlotSlate, sprInputField, sprSliderHandle, fontTitle);

            CreateInfoCard(panelGraphics.transform, "Card_GraphicsInfo", 
                "<b>GHI CHÚ HỆ THỐNG:</b>\n" +
                "• Độ phân giải và tần số quét (Hz) tự động tối ưu hóa đồng bộ theo cấu hình phần cứng màn hình.\n" +
                "• Bật V-Sync giúp loại bỏ hiện tượng xé hình (Screen Tearing) và duy trì khung hình ổn định.", 
                sprSlotSlate, fontBody, 110f);

            // ── PANEL 4: Panel_Controls ──
            GameObject panelControls = new GameObject("Panel_Controls", typeof(RectTransform), typeof(VerticalLayoutGroup));
            panelControls.transform.SetParent(panelsContainer.transform, false);
            RectTransform pconRT = panelControls.GetComponent<RectTransform>();
            pconRT.anchorMin = Vector2.zero;
            pconRT.anchorMax = Vector2.one;
            pconRT.offsetMin = Vector2.zero;
            pconRT.offsetMax = Vector2.zero;

            VerticalLayoutGroup pconVLG = panelControls.GetComponent<VerticalLayoutGroup>();
            pconVLG.spacing = 10f;
            pconVLG.childControlWidth = true;
            pconVLG.childControlHeight = false;
            pconVLG.childForceExpandWidth = true;
            pconVLG.childForceExpandHeight = false;

            Slider sSensitivity = CreateSciFiSliderRowLayout(panelControls.transform, "Slider_MouseSensitivity", "ĐỘ NHẠY CHUỘT (SENSITIVITY)", 
                sprSlotSlate, sprInputField, sprSlotCyan, sprSliderHandle, fontTitle, out TextMeshProUGUI txtSensVal, 0.1f, 5.0f, 1.5f);

            Toggle toggleInvertY = CreateSciFiToggleRowLayout(panelControls.transform, "Toggle_InvertY", "ĐẢO NGƯỢC TRỤC Y (INVERT MOUSE Y)", 
                sprSlotSlate, sprInputField, sprSliderHandle, fontTitle);

            CreateInfoCard(panelControls.transform, "Card_Keybinds", 
                "<b>SƠ ĐỒ PHÍM ĐIỀU KHIỂN CHÍNH:</b>\n" +
                "• <b>W, A, S, D</b> : Di chuyển nhân vật\n" +
                "• <b>Left Shift</b> : Chạy nhanh (Sprint)\n" +
                "• <b>E</b> : Tương tác nhặt đồ / mở cửa / sửa điện\n" +
                "• <b>F</b> : Bật / Tắt đèn pin\n" +
                "• <b>Tab</b> : Mở túi đồ (Inventory)\n" +
                "• <b>ESC</b> : Cài đặt / Tạm dừng trò chơi", 
                sprSlotSlate, fontBody, 150f);

            // Mặc định kích hoạt Tab 0 (Tài khoản)
            panelAccount.SetActive(true);
            panelAudio.SetActive(false);
            panelGraphics.SetActive(false);
            panelControls.SetActive(false);

            // Đường phân cách dưới (Divider Bottom)
            GameObject divBottom = new GameObject("Divider_Bottom", typeof(RectTransform), typeof(Image));
            divBottom.transform.SetParent(card.transform, false);
            RectTransform dbRT = divBottom.GetComponent<RectTransform>();
            dbRT.anchorMin = new Vector2(0.5f, 0f);
            dbRT.anchorMax = new Vector2(0.5f, 0f);
            dbRT.pivot = new Vector2(0.5f, 0f);
            dbRT.anchoredPosition = new Vector2(0f, 68f);
            dbRT.sizeDelta = new Vector2(900f, 1.5f);
            Image dbImg = divBottom.GetComponent<Image>();
            dbImg.sprite = sprSlotCyan;
            dbImg.type = Image.Type.Sliced;
            dbImg.color = new Color(0f, 0.9f, 1f, 0.20f);
            dbImg.raycastTarget = false;

            // 7. Footer_Action_Bar (Hàng nút bấm bên dưới)
            GameObject footerBar = new GameObject("Footer_Action_Bar", typeof(RectTransform));
            footerBar.transform.SetParent(card.transform, false);
            RectTransform fbRT = footerBar.GetComponent<RectTransform>();
            fbRT.anchorMin = new Vector2(0f, 0f);
            fbRT.anchorMax = new Vector2(1f, 0f);
            fbRT.pivot = new Vector2(0.5f, 0f);
            fbRT.anchoredPosition = new Vector2(0f, 14f);
            fbRT.sizeDelta = new Vector2(-44f, 46f);

            // Left Actions (Đăng xuất, Thoát game)
            GameObject leftActions = new GameObject("Left_Actions", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            leftActions.transform.SetParent(footerBar.transform, false);
            RectTransform laRT = leftActions.GetComponent<RectTransform>();
            laRT.anchorMin = new Vector2(0f, 0.5f);
            laRT.anchorMax = new Vector2(0f, 0.5f);
            laRT.pivot = new Vector2(0f, 0.5f);
            laRT.anchoredPosition = Vector2.zero;
            laRT.sizeDelta = new Vector2(360f, 44f);

            HorizontalLayoutGroup laHLG = leftActions.GetComponent<HorizontalLayoutGroup>();
            laHLG.spacing = 12f;
            laHLG.childControlWidth = false;
            laHLG.childControlHeight = true;
            laHLG.childForceExpandWidth = false;

            Button btnLogout   = CreateSciFiButton(leftActions.transform, "Btn_Logout", "ĐĂNG XUẤT", new Vector2(155f, 44f), sprSlotOrange, Color.white, new Color(0.92f, 0.48f, 0.10f, 0.95f), fontTitle);
            Button btnQuitGame = CreateSciFiButton(leftActions.transform, "Btn_QuitGame", "THOÁT GAME", new Vector2(160f, 44f), sprSlotOrange, Color.white, new Color(0.88f, 0.18f, 0.24f, 0.95f), fontTitle);

            // Right Actions (Mặc định, Áp dụng)
            GameObject rightActions = new GameObject("Right_Actions", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rightActions.transform.SetParent(footerBar.transform, false);
            RectTransform raRT = rightActions.GetComponent<RectTransform>();
            raRT.anchorMin = new Vector2(1f, 0.5f);
            raRT.anchorMax = new Vector2(1f, 0.5f);
            raRT.pivot = new Vector2(1f, 0.5f);
            raRT.anchoredPosition = Vector2.zero;
            raRT.sizeDelta = new Vector2(360f, 44f);

            HorizontalLayoutGroup raHLG = rightActions.GetComponent<HorizontalLayoutGroup>();
            raHLG.spacing = 12f;
            raHLG.childAlignment = TextAnchor.MiddleRight;
            raHLG.childControlWidth = false;
            raHLG.childControlHeight = true;
            raHLG.childForceExpandWidth = false;

            // Nút MẶC ĐỊNH có khung viền Sci-Fi xám xanh kim loại
            Button btnResetDefault = CreateSciFiButton(rightActions.transform, "Btn_ResetDefault", "MẶC ĐỊNH", new Vector2(145f, 44f), sprSlotSlate, new Color(0.88f, 0.94f, 1f, 1f), new Color(0.20f, 0.30f, 0.42f, 0.95f), fontTitle);
            // Nút ÁP DỤNG & ĐÓNG nổi bật với viền Cyan rực rỡ
            Button btnApplyClose   = CreateSciFiButton(rightActions.transform, "Btn_ApplyClose", "ÁP DỤNG & ĐÓNG", new Vector2(200f, 44f), sprSlotCyan, Color.white, new Color(0f, 0.85f, 1f, 1f), fontTitle);

            // 8. Kết nối Serialized Properties cho LobbySettingsModal
            LobbySettingsModal modal = root.AddComponent<LobbySettingsModal>();
            SerializedObject so = new SerializedObject(modal);
            so.FindProperty("dimBackground").objectReferenceValue = dim;
            so.FindProperty("dialogCard").objectReferenceValue = cardRT;
            so.FindProperty("dialogCanvasGroup").objectReferenceValue = cg;

            so.FindProperty("tabBtnAccount").objectReferenceValue = tabBtnAccount;
            so.FindProperty("tabBtnAudio").objectReferenceValue = tabBtnAudio;
            so.FindProperty("tabBtnGraphics").objectReferenceValue = tabBtnGraphics;
            so.FindProperty("tabBtnControls").objectReferenceValue = tabBtnControls;

            so.FindProperty("panelAccount").objectReferenceValue = panelAccount;
            so.FindProperty("panelAudio").objectReferenceValue = panelAudio;
            so.FindProperty("panelGraphics").objectReferenceValue = panelGraphics;
            so.FindProperty("panelControls").objectReferenceValue = panelControls;

            so.FindProperty("sliderMasterVolume").objectReferenceValue = sMaster;
            so.FindProperty("txtMasterVolumeValue").objectReferenceValue = txtMasterVal;
            so.FindProperty("sliderMusicVolume").objectReferenceValue = sMusic;
            so.FindProperty("txtMusicVolumeValue").objectReferenceValue = txtMusicVal;
            so.FindProperty("sliderSFXVolume").objectReferenceValue = sSFX;
            so.FindProperty("txtSFXVolumeValue").objectReferenceValue = txtSFXVal;

            so.FindProperty("toggleFullscreen").objectReferenceValue = toggleFullscreen;
            so.FindProperty("toggleVSync").objectReferenceValue = toggleVSync;
            so.FindProperty("toggleShowFPS").objectReferenceValue = toggleShowFPS;

            so.FindProperty("sliderMouseSensitivity").objectReferenceValue = sSensitivity;
            so.FindProperty("txtMouseSensitivityValue").objectReferenceValue = txtSensVal;
            so.FindProperty("toggleInvertY").objectReferenceValue = toggleInvertY;

            so.FindProperty("txtUsername").objectReferenceValue = txtUsername;
            so.FindProperty("txtPlayerUID").objectReferenceValue = txtPlayerUID;
            so.FindProperty("btnCopyUID").objectReferenceValue = btnCopyUID;
            so.FindProperty("txtNickname").objectReferenceValue = txtNickname;
            so.FindProperty("btnEditNickname").objectReferenceValue = btnEditNickname;
            so.FindProperty("txtGoogleStatus").objectReferenceValue = txtGoogleStatus;
            so.FindProperty("btnLinkGoogle").objectReferenceValue = btnLinkGoogle;
            so.FindProperty("txtLinkStatus").objectReferenceValue = txtLinkStatus;

            so.FindProperty("btnLogout").objectReferenceValue = btnLogout;
            so.FindProperty("btnQuitGame").objectReferenceValue = btnQuitGame;
            so.FindProperty("btnResetDefault").objectReferenceValue = btnResetDefault;
            so.FindProperty("btnContinue").objectReferenceValue = btnApplyClose;
            so.FindProperty("btnClose").objectReferenceValue = btnApplyClose;
            so.FindProperty("btnCloseX").objectReferenceValue = closeXObj.GetComponent<Button>();
            so.ApplyModifiedProperties();

            // 9. Lưu trực tiếp thành Prefab Asset
            root.SetActive(false);
            GameObject prefabAsset = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Debug.Log($"<color=#00FFA3><b>[OUTBREAK] ĐÃ LƯU PREFAB CÀI ĐẶT SCI-FI 2 CỘT TẠI:</b> {prefabPath}</color>");

            // 10. Gắn / Cập nhật tức thì vào Canvas trong Scene hiện tại
            GameObject canvasObj = GameObject.Find("[NEW]_Canvas_Lobby") ?? GameObject.Find("Canvas");
            if (canvasObj != null)
            {
                Transform oldModal = canvasObj.transform.Find("Modal_Settings");
                if (oldModal != null)
                {
                    Undo.DestroyObjectImmediate(oldModal.gameObject);
                }

                GameObject sceneInstance = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset, canvasObj.transform);
                sceneInstance.name = "Modal_Settings";
                sceneInstance.SetActive(true);
                Undo.RegisterCreatedObjectUndo(sceneInstance, "Attach Modal_Settings Prefab");
                Selection.activeGameObject = sceneInstance;
                EditorGUIUtility.PingObject(sceneInstance);

                LobbyCoordinator coord = canvasObj.GetComponent<LobbyCoordinator>();
                if (coord != null)
                {
                    SerializedObject coordSO = new SerializedObject(coord);
                    var smProp = coordSO.FindProperty("settingsModal");
                    if (smProp != null)
                    {
                        smProp.objectReferenceValue = sceneInstance.GetComponent<LobbySettingsModal>();
                        coordSO.ApplyModifiedProperties();
                    }
                }

                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
                Debug.Log("<color=#00FFA3><b>[OUTBREAK] Đã cắm Modal_Settings đồng bộ vào Scene hiện tại thành công!</b></color>");
            }

            Object.DestroyImmediate(root);
        }

        // ── Helper Builders ──────────────────────────────────────────────────────────

        private static Button CreateTabButtonWithIndicator(Transform parent, string name, string text, bool isActive, Sprite sprBg, TMP_FontAsset font)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(UIButtonHoverEffect));
            btnObj.transform.SetParent(parent, false);
            btnObj.GetComponent<LayoutElement>().preferredHeight = 48f;

            Image img = btnObj.GetComponent<Image>();
            img.sprite = sprBg;
            img.type = Image.Type.Sliced;
            img.color = isActive 
                ? new Color(0f, 0.95f, 1f, 0.35f) 
                : new Color(0.08f, 0.13f, 0.20f, 0.85f);

            Button btn = btnObj.GetComponent<Button>();

            // Thanh vạch LED chỉ báo phát quang bên trái
            GameObject indObj = new GameObject("Indicator", typeof(RectTransform), typeof(Image));
            indObj.transform.SetParent(btnObj.transform, false);
            RectTransform indRT = indObj.GetComponent<RectTransform>();
            indRT.anchorMin = new Vector2(0f, 0.5f);
            indRT.anchorMax = new Vector2(0f, 0.5f);
            indRT.pivot = new Vector2(0f, 0.5f);
            indRT.anchoredPosition = new Vector2(3f, 0f);
            indRT.sizeDelta = new Vector2(4f, 28f);
            Image indImg = indObj.GetComponent<Image>();
            indImg.color = new Color(0f, 1f, 0.85f, 1f);
            indObj.SetActive(isActive);

            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform tr = txtObj.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(20f, 0f);
            tr.offsetMax = new Vector2(-10f, 0f);

            TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 13f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = 1.6f;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.color = isActive ? new Color(0f, 1f, 0.85f, 1f) : new Color(0.60f, 0.72f, 0.85f, 0.85f);
            tmp.alignment = TextAlignmentOptions.MidlineLeft;

            return btn;
        }

        private static void CreateAccountRowSimple(Transform parent, string name, string labelText, string defaultValue,
            Sprite sprBg, TMP_FontAsset fontLabel, TMP_FontAsset fontVal, out TextMeshProUGUI txtValue)
        {
            GameObject row = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            row.GetComponent<LayoutElement>().preferredHeight = 52f;

            Image img = row.GetComponent<Image>();
            img.sprite = sprBg;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.06f, 0.10f, 0.16f, 0.95f);

            // Label
            GameObject lblObj = new GameObject("Txt_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblObj.transform.SetParent(row.transform, false);
            RectTransform lblRT = lblObj.GetComponent<RectTransform>();
            lblRT.anchorMin = new Vector2(0f, 0f);
            lblRT.anchorMax = new Vector2(0.42f, 1f);
            lblRT.offsetMin = new Vector2(16f, 0f);
            lblRT.offsetMax = Vector2.zero;
            TextMeshProUGUI lblTxt = lblObj.GetComponent<TextMeshProUGUI>();
            lblTxt.font = fontLabel;
            lblTxt.text = labelText;
            lblTxt.fontSize = 12f;
            lblTxt.fontStyle = FontStyles.Bold;
            lblTxt.textWrappingMode = TextWrappingModes.NoWrap;
            lblTxt.color = new Color(0.70f, 0.82f, 0.94f, 0.9f);
            lblTxt.alignment = TextAlignmentOptions.MidlineLeft;

            // Value
            GameObject valObj = new GameObject("Txt_UsernameValue", typeof(RectTransform), typeof(TextMeshProUGUI));
            valObj.transform.SetParent(row.transform, false);
            RectTransform valRT = valObj.GetComponent<RectTransform>();
            valRT.anchorMin = new Vector2(0.42f, 0f);
            valRT.anchorMax = new Vector2(1f, 1f);
            valRT.offsetMin = Vector2.zero;
            valRT.offsetMax = new Vector2(-16f, 0f);
            txtValue = valObj.GetComponent<TextMeshProUGUI>();
            txtValue.font = fontVal;
            txtValue.text = defaultValue;
            txtValue.fontSize = 13.5f;
            txtValue.fontStyle = FontStyles.Bold;
            txtValue.textWrappingMode = TextWrappingModes.NoWrap;
            txtValue.color = new Color(0f, 1f, 0.85f, 1f);
            txtValue.alignment = TextAlignmentOptions.MidlineRight;
        }

        private static void CreateAccountRowWithButton(Transform parent, string name, string labelText, string defaultValue, string btnText,
            Sprite sprBg, Sprite sprBtnBg, TMP_FontAsset fontLabel, TMP_FontAsset fontVal, out TextMeshProUGUI txtValue, out Button btn, float btnWidth = 115f)
        {
            GameObject row = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            row.GetComponent<LayoutElement>().preferredHeight = 52f;

            Image img = row.GetComponent<Image>();
            img.sprite = sprBg;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.06f, 0.10f, 0.16f, 0.95f);

            // Label
            GameObject lblObj = new GameObject("Txt_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblObj.transform.SetParent(row.transform, false);
            RectTransform lblRT = lblObj.GetComponent<RectTransform>();
            lblRT.anchorMin = new Vector2(0f, 0f);
            lblRT.anchorMax = new Vector2(0.35f, 1f);
            lblRT.offsetMin = new Vector2(16f, 0f);
            lblRT.offsetMax = Vector2.zero;
            TextMeshProUGUI lblTxt = lblObj.GetComponent<TextMeshProUGUI>();
            lblTxt.font = fontLabel;
            lblTxt.text = labelText;
            lblTxt.fontSize = 11.5f;
            lblTxt.fontStyle = FontStyles.Bold;
            lblTxt.textWrappingMode = TextWrappingModes.NoWrap;
            lblTxt.color = new Color(0.70f, 0.82f, 0.94f, 0.9f);
            lblTxt.alignment = TextAlignmentOptions.MidlineLeft;

            // Value text
            string valObjName = name == "Row_UID" ? "Txt_UIDValue" : (name == "Row_Nickname" ? "Txt_NicknameValue" : "Txt_GoogleStatus");
            GameObject valObj = new GameObject(valObjName, typeof(RectTransform), typeof(TextMeshProUGUI));
            valObj.transform.SetParent(row.transform, false);
            RectTransform valRT = valObj.GetComponent<RectTransform>();
            valRT.anchorMin = new Vector2(0.35f, 0f);
            valRT.anchorMax = new Vector2(0.72f, 1f);
            valRT.offsetMin = Vector2.zero;
            valRT.offsetMax = new Vector2(-10f, 0f);
            txtValue = valObj.GetComponent<TextMeshProUGUI>();
            txtValue.font = fontVal;
            txtValue.text = defaultValue;
            txtValue.fontSize = 12.5f;
            txtValue.textWrappingMode = TextWrappingModes.NoWrap;
            txtValue.color = name == "Row_Google" ? new Color(1f, 0.65f, 0.45f, 1f) : Color.white;
            txtValue.alignment = TextAlignmentOptions.MidlineLeft;

            // Action Button
            string btnObjName = name == "Row_UID" ? "Btn_CopyUID" : (name == "Row_Nickname" ? "Btn_EditNickname" : "Btn_LinkGoogle");
            GameObject btnObj = new GameObject(btnObjName, typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIButtonHoverEffect));
            btnObj.transform.SetParent(row.transform, false);
            RectTransform bRT = btnObj.GetComponent<RectTransform>();
            bRT.anchorMin = new Vector2(1f, 0.5f);
            bRT.anchorMax = new Vector2(1f, 0.5f);
            bRT.pivot = new Vector2(1f, 0.5f);
            bRT.anchoredPosition = new Vector2(-12f, 0f);
            bRT.sizeDelta = new Vector2(btnWidth, 34f);

            Image bImg = btnObj.GetComponent<Image>();
            bImg.sprite = sprBtnBg;
            bImg.type = Image.Type.Sliced;
            bImg.color = Color.white;

            btn = btnObj.GetComponent<Button>();

            GameObject btObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            btObj.transform.SetParent(btnObj.transform, false);
            RectTransform btRT = btObj.GetComponent<RectTransform>();
            btRT.anchorMin = Vector2.zero;
            btRT.anchorMax = Vector2.one;
            btRT.sizeDelta = Vector2.zero;
            TextMeshProUGUI bTxt = btObj.GetComponent<TextMeshProUGUI>();
            bTxt.font = fontLabel;
            bTxt.text = btnText;
            bTxt.fontSize = 11.5f;
            bTxt.fontStyle = FontStyles.Bold;
            bTxt.textWrappingMode = TextWrappingModes.NoWrap;
            bTxt.color = Color.white;
            bTxt.alignment = TextAlignmentOptions.Center;
        }

        private static Slider CreateSciFiSliderRowLayout(Transform parent, string name, string labelText,
            Sprite sprSlotSlate, Sprite sprInputField, Sprite sprSlotCyan, Sprite sprHandle, TMP_FontAsset font, out TextMeshProUGUI txtVal,
            float min = 0f, float max = 1f, float defVal = 1f)
        {
            GameObject row = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Slider), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            row.GetComponent<LayoutElement>().preferredHeight = 52f;

            Image rowImg = row.GetComponent<Image>();
            rowImg.sprite = sprSlotSlate;
            rowImg.type = Image.Type.Sliced;
            rowImg.color = new Color(0.06f, 0.10f, 0.16f, 0.95f);

            // Label
            GameObject lblObj = new GameObject("Txt_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblObj.transform.SetParent(row.transform, false);
            RectTransform lblRT = lblObj.GetComponent<RectTransform>();
            lblRT.anchorMin = new Vector2(0f, 0.5f);
            lblRT.anchorMax = new Vector2(0f, 0.5f);
            lblRT.pivot = new Vector2(0f, 0.5f);
            lblRT.anchoredPosition = new Vector2(16f, 0f);
            lblRT.sizeDelta = new Vector2(250f, 32f);
            TextMeshProUGUI lblTxt = lblObj.GetComponent<TextMeshProUGUI>();
            lblTxt.font = font;
            lblTxt.text = labelText;
            lblTxt.fontSize = 12f;
            lblTxt.fontStyle = FontStyles.Bold;
            lblTxt.textWrappingMode = TextWrappingModes.NoWrap;
            lblTxt.color = new Color(0.85f, 0.94f, 1f, 1f);
            lblTxt.alignment = TextAlignmentOptions.MidlineLeft;

            // Slider Track
            GameObject trackObj = new GameObject("SliderTrack", typeof(RectTransform));
            trackObj.transform.SetParent(row.transform, false);
            RectTransform trkRT = trackObj.GetComponent<RectTransform>();
            trkRT.anchorMin = new Vector2(1f, 0.5f);
            trkRT.anchorMax = new Vector2(1f, 0.5f);
            trkRT.pivot = new Vector2(1f, 0.5f);
            trkRT.anchoredPosition = new Vector2(-75f, 0f);
            trkRT.sizeDelta = new Vector2(240f, 16f);

            // Track Background (Rãnh âm sâu)
            GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(trackObj.transform, false);
            RectTransform bgRT = bgObj.GetComponent<RectTransform>();
            bgRT.anchorMin = new Vector2(0f, 0.30f);
            bgRT.anchorMax = new Vector2(1f, 0.70f);
            bgRT.offsetMin = Vector2.zero;
            bgRT.offsetMax = Vector2.zero;
            Image bgImg = bgObj.GetComponent<Image>();
            bgImg.sprite = sprInputField;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = new Color(0.02f, 0.05f, 0.10f, 0.95f);

            // Fill Area
            GameObject faObj = new GameObject("Fill Area", typeof(RectTransform));
            faObj.transform.SetParent(trackObj.transform, false);
            RectTransform faRT = faObj.GetComponent<RectTransform>();
            faRT.anchorMin = new Vector2(0f, 0.30f);
            faRT.anchorMax = new Vector2(1f, 0.70f);
            faRT.offsetMin = Vector2.zero;
            faRT.offsetMax = Vector2.zero;

            GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObj.transform.SetParent(faObj.transform, false);
            RectTransform fillRT = fillObj.GetComponent<RectTransform>();
            fillRT.anchorMin = Vector2.zero;
            fillRT.anchorMax = Vector2.one;
            fillRT.offsetMin = Vector2.zero;
            fillRT.offsetMax = Vector2.zero;
            Image fillImg = fillObj.GetComponent<Image>();
            fillImg.sprite = sprSlotCyan;
            fillImg.type = Image.Type.Sliced;
            fillImg.color = new Color(0f, 0.95f, 1f, 1f);

            // Handle Slide Area
            GameObject hsaObj = new GameObject("Handle Slide Area", typeof(RectTransform));
            hsaObj.transform.SetParent(trackObj.transform, false);
            RectTransform hsaRT = hsaObj.GetComponent<RectTransform>();
            hsaRT.anchorMin = Vector2.zero;
            hsaRT.anchorMax = Vector2.one;
            hsaRT.offsetMin = new Vector2(10f, 0f);
            hsaRT.offsetMax = new Vector2(-10f, 0f);

            // Handle (Núm kéo tròn phát sáng Sci-Fi)
            GameObject hObj = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            hObj.transform.SetParent(hsaObj.transform, false);
            RectTransform hRT = hObj.GetComponent<RectTransform>();
            hRT.sizeDelta = new Vector2(22f, 22f);
            Image hImg = hObj.GetComponent<Image>();
            hImg.sprite = sprHandle != null ? sprHandle : sprSlotCyan;
            hImg.type = Image.Type.Simple;
            hImg.preserveAspect = true;
            hImg.color = Color.white;

            // Slider Component
            Slider slider = row.GetComponent<Slider>();
            slider.targetGraphic = hImg;
            slider.fillRect = fillRT;
            slider.handleRect = hRT;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = defVal;

            // Value text
            GameObject valObj = new GameObject("Txt_Value", typeof(RectTransform), typeof(TextMeshProUGUI));
            valObj.transform.SetParent(row.transform, false);
            RectTransform valRT = valObj.GetComponent<RectTransform>();
            valRT.anchorMin = new Vector2(1f, 0.5f);
            valRT.anchorMax = new Vector2(1f, 0.5f);
            valRT.pivot = new Vector2(1f, 0.5f);
            valRT.anchoredPosition = new Vector2(-16f, 0f);
            valRT.sizeDelta = new Vector2(52f, 30f);
            txtVal = valObj.GetComponent<TextMeshProUGUI>();
            txtVal.font = font;
            txtVal.text = max == 1f ? $"{Mathf.RoundToInt(defVal * 100)}%" : defVal.ToString("F1");
            txtVal.fontSize = 13f;
            txtVal.fontStyle = FontStyles.Bold;
            txtVal.textWrappingMode = TextWrappingModes.NoWrap;
            txtVal.color = new Color(0f, 0.95f, 1f, 1f);
            txtVal.alignment = TextAlignmentOptions.MidlineRight;

            return slider;
        }

        private static Toggle CreateSciFiToggleRowLayout(Transform parent, string name, string labelText,
            Sprite sprSlotSlate, Sprite sprInputField, Sprite sprHandle, TMP_FontAsset font)
        {
            GameObject row = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Toggle), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            row.GetComponent<LayoutElement>().preferredHeight = 52f;

            Image rowImg = row.GetComponent<Image>();
            rowImg.sprite = sprSlotSlate;
            rowImg.type = Image.Type.Sliced;
            rowImg.color = new Color(0.06f, 0.10f, 0.16f, 0.95f);

            // Label
            GameObject lblObj = new GameObject("Txt_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblObj.transform.SetParent(row.transform, false);
            RectTransform lblRT = lblObj.GetComponent<RectTransform>();
            lblRT.anchorMin = new Vector2(0f, 0.5f);
            lblRT.anchorMax = new Vector2(0f, 0.5f);
            lblRT.pivot = new Vector2(0f, 0.5f);
            lblRT.anchoredPosition = new Vector2(16f, 0f);
            lblRT.sizeDelta = new Vector2(380f, 32f);
            TextMeshProUGUI lblTxt = lblObj.GetComponent<TextMeshProUGUI>();
            lblTxt.font = font;
            lblTxt.text = labelText;
            lblTxt.fontSize = 12f;
            lblTxt.fontStyle = FontStyles.Bold;
            lblTxt.textWrappingMode = TextWrappingModes.NoWrap;
            lblTxt.color = new Color(0.85f, 0.94f, 1f, 1f);
            lblTxt.alignment = TextAlignmentOptions.MidlineLeft;

            // Switch Background
            GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(row.transform, false);
            RectTransform bgRT = bgObj.GetComponent<RectTransform>();
            bgRT.anchorMin = new Vector2(1f, 0.5f);
            bgRT.anchorMax = new Vector2(1f, 0.5f);
            bgRT.pivot = new Vector2(1f, 0.5f);
            bgRT.anchoredPosition = new Vector2(-16f, 0f);
            bgRT.sizeDelta = new Vector2(56f, 26f);
            Image bgImg = bgObj.GetComponent<Image>();
            bgImg.sprite = sprInputField;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = new Color(0.04f, 0.08f, 0.14f, 0.95f);

            // Switch Handle
            GameObject hObj = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            hObj.transform.SetParent(bgObj.transform, false);
            RectTransform hRT = hObj.GetComponent<RectTransform>();
            hRT.anchorMin = new Vector2(0.5f, 0.5f);
            hRT.anchorMax = new Vector2(0.5f, 0.5f);
            hRT.pivot = new Vector2(0.5f, 0.5f);
            hRT.anchoredPosition = new Vector2(14f, 0f);
            hRT.sizeDelta = new Vector2(20f, 20f);
            Image hImg = hObj.GetComponent<Image>();
            hImg.sprite = sprHandle != null ? sprHandle : sprInputField;
            hImg.type = Image.Type.Simple;
            hImg.preserveAspect = true;
            hImg.color = new Color(0f, 0.95f, 1f, 1f);

            Toggle t = row.GetComponent<Toggle>();
            t.targetGraphic = bgImg;
            t.graphic = hImg;
            t.isOn = true;

            return t;
        }

        private static void CreateInfoCard(Transform parent, string name, string infoText, Sprite sprBg, TMP_FontAsset font, float height = 130f)
        {
            GameObject cardObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            cardObj.transform.SetParent(parent, false);
            cardObj.GetComponent<LayoutElement>().preferredHeight = height;

            Image img = cardObj.GetComponent<Image>();
            img.sprite = sprBg;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.04f, 0.07f, 0.12f, 0.85f);

            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(cardObj.transform, false);
            RectTransform tr = txtObj.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(16f, 12f);
            tr.offsetMax = new Vector2(-16f, -12f);

            TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = infoText;
            tmp.fontSize = 12.5f;
            tmp.lineSpacing = 15f;
            tmp.color = new Color(0.8f, 0.88f, 0.95f, 0.85f);
            tmp.alignment = TextAlignmentOptions.TopLeft;
        }

        private static Button CreateSciFiButton(Transform parent, string name, string text, Vector2 size, 
            Sprite bgSprite, Color textColor, Color tintColor, TMP_FontAsset font)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(UIButtonHoverEffect));
            btnObj.transform.SetParent(parent, false);
            LayoutElement le = btnObj.GetComponent<LayoutElement>();
            le.preferredWidth = size.x;
            le.preferredHeight = size.y;

            Image img = btnObj.GetComponent<Image>();
            img.sprite = bgSprite;
            img.type = Image.Type.Sliced;
            img.color = tintColor;

            Button btn = btnObj.GetComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = cb;

            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform tr = txtObj.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.sizeDelta = Vector2.zero;
            TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 13f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.color = textColor;
            tmp.alignment = TextAlignmentOptions.Center;

            return btn;
        }

        private static TMP_FontAsset LoadFontAsset(string path)
        {
            TMP_FontAsset fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (fa != null) return fa;

            string[] guids = AssetDatabase.FindAssets("SVN-Avo t:TMP_FontAsset");
            if (guids.Length > 0)
            {
                string p = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(p);
            }
            return null;
        }

        private static Sprite LoadSprite(string path)
        {
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null)
            {
                string resPath = path.Replace("Assets/Resources/", "").Replace(".png", "").Replace(".jpg", "");
                sp = Resources.Load<Sprite>(resPath);
            }
            return sp;
        }

        private static Sprite EnsureSliderHandleSprite()
        {
            string path = "Assets/Resources/UI/spr_slider_handle_neon.png";
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp != null) return sp;

            int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float maxR = size * 0.48f;
            Color cyan = new Color(0f, 0.95f, 1f, 1f);
            Color white = Color.white;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    if (dist <= 5.5f)
                    {
                        tex.SetPixel(x, y, white);
                    }
                    else if (dist <= 10f)
                    {
                        float t = (dist - 5.5f) / 4.5f;
                        tex.SetPixel(x, y, Color.Lerp(white, cyan, t));
                    }
                    else if (dist <= maxR)
                    {
                        float t = (dist - 10f) / (maxR - 10f);
                        Color c = cyan;
                        c.a = Mathf.Lerp(1f, 0f, t);
                        tex.SetPixel(x, y, c);
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            byte[] bytes = tex.EncodeToPNG();
            File.WriteAllBytes(path, bytes);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spritePixelsPerUnit = 100;
                ti.filterMode = FilterMode.Bilinear;
                ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
