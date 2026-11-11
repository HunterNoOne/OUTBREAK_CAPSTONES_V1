#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using OUTBREAK.Lobby;
using OUTBREAK.Core;

namespace OUTBREAK.Editor
{
    /// <summary>
    /// Công cụ Editor 1-Click tạo mới hoàn chỉnh Prefab Modal_Settings_V2:
    /// - Chuẩn tỉ lệ gốc: Dialog_Card 960 x 590 px, Content_Area constrained (0, -0.5, sizeDelta -56, -151).
    /// - Không bao giờ tràn footer: Panels_Container và Scroll_View bị giới hạn chính xác bên trong card.
    /// - Đầy đủ 4 Panel với ScrollView hỗ trợ cuộn nếu nội dung dài hơn khung nhìn.
    /// - Font chuẩn: SVN-Avo_Bold_SDF (GUID 4511620b377db9249840e4cac9929a1e) hỗ trợ 100% tiếng Việt có dấu.
    /// - Menu: Tools -> OUTBREAK -> Create New Settings UI
    /// </summary>
    public static class OutbreakGraphicsSettingsSetup
    {
        private const string OLD_PREFAB_PATH = "Assets/Prefabs/UI/Modal_Settings.prefab";
        private const string NEW_PREFAB_PATH = "Assets/Prefabs/UI/Modal_Settings_V2.prefab";

        private const string FONT_PRIMARY_PATH = "Assets/Fonts/SVN-Avo_Bold_SDF.asset";
        private const string FONT_SECONDARY_PATH = "Assets/Fonts/SVN-Avo Bold SDF.asset";

        private const string SPR_PANEL_GLASS = "Assets/Resources/UI/spr_panel_glass_neon.png";
        private const string SPR_SLOT_CYAN   = "Assets/Resources/UI/spr_panel_slot_cyan.png";
        private const string SPR_SLOT_SLATE  = "Assets/Resources/UI/spr_panel_slot_slate.png";
        private const string SPR_SLOT_ORANGE = "Assets/Resources/UI/spr_panel_slot_orange.png";
        private const string SPR_INPUT_FIELD = "Assets/Resources/UI/spr_input_field.png";
        private const string SPR_ICON_GEAR   = "Assets/Resources/UI/spr_icon_settings.png";

        // Bảng màu chuẩn AAA Sci-Fi Outbreak
        private static readonly Color ColorLabelText       = new Color(0.85f, 0.94f, 1f, 1f);
        private static readonly Color ColorCyanNeon        = new Color(0f, 0.95f, 1f, 1f);
        private static readonly Color ColorSubtleSlate     = new Color(0.65f, 0.78f, 0.90f, 0.90f);
        private static readonly Color ColorRowBg           = new Color(0.06f, 0.10f, 0.16f, 0.95f);
        private static readonly Color ColorDropdownBg      = new Color(0.04f, 0.12f, 0.20f, 0.98f);
        private static readonly Color ColorDropdownItemBg  = new Color(0.03f, 0.08f, 0.14f, 0.98f);
        private static readonly Color ColorOrangeWarning   = new Color(1f, 0.65f, 0.35f, 1f);

        [MenuItem("Outbreak/UI Builders/Create New Settings UI (Tools)", false, 10)]
        [MenuItem("Outbreak/UI Builders/Create New Settings UI", false, 10)]
        [MenuItem("Outbreak/UI Builders/Setup Complete Settings UI", false, 100)]
        public static void CreateNewSettingsUI()
        {
            string prefabDir = "Assets/Prefabs/UI";
            if (!Directory.Exists(prefabDir))
            {
                Directory.CreateDirectory(prefabDir);
                AssetDatabase.Refresh();
            }

            // 1. Tải Font & Sprite
            TMP_FontAsset fontTitle = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PRIMARY_PATH) 
                                   ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_SECONDARY_PATH) 
                                   ?? TMP_Settings.defaultFontAsset;
            TMP_FontAsset fontBody  = fontTitle;

            Sprite sprPanelGlass = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_PANEL_GLASS);
            Sprite sprSlotCyan   = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_CYAN);
            Sprite sprSlotSlate  = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_SLATE);
            Sprite sprSlotOrange = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_SLOT_ORANGE);
            Sprite sprInputField = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_INPUT_FIELD);
            Sprite sprIconGear   = AssetDatabase.LoadAssetAtPath<Sprite>(SPR_ICON_GEAR);
            Sprite sprSliderHandle = sprSlotCyan;

            // 2. Tạo Root Modal_Settings_V2 (Full Screen Canvas Match)
            GameObject root = new GameObject("Modal_Settings_V2", typeof(RectTransform));
            RectTransform rootRT = root.GetComponent<RectTransform>();
            rootRT.anchorMin = Vector2.zero;
            rootRT.anchorMax = Vector2.one;
            rootRT.offsetMin = Vector2.zero;
            rootRT.offsetMax = Vector2.zero;

            // 3. Dim Background (Nền mờ đen sâu 90% che mờ lobby)
            GameObject dim = new GameObject("Dim_Background", typeof(RectTransform), typeof(Image), typeof(Button));
            dim.transform.SetParent(root.transform, false);
            RectTransform dimRT = dim.GetComponent<RectTransform>();
            dimRT.anchorMin = Vector2.zero;
            dimRT.anchorMax = Vector2.one;
            dimRT.offsetMin = Vector2.zero;
            dimRT.offsetMax = Vector2.zero;
            Image dimImg = dim.GetComponent<Image>();
            dimImg.color = new Color(0.01f, 0.02f, 0.04f, 0.90f);
            dimImg.raycastTarget = true;

            // 4. Dialog Card (960 x 590 px - Chuẩn kích thước gốc của Outbreak)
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

            // 4.1 Card Backdrop (Đen nguyên khối 99% alpha - Anti Bleed Through)
            GameObject cardBackdrop = new GameObject("Card_Backdrop", typeof(RectTransform), typeof(Image));
            cardBackdrop.transform.SetParent(card.transform, false);
            RectTransform cbdRT = cardBackdrop.GetComponent<RectTransform>();
            cbdRT.anchorMin = Vector2.zero;
            cbdRT.anchorMax = Vector2.one;
            cbdRT.offsetMin = Vector2.zero;
            cbdRT.offsetMax = Vector2.zero;
            Image cbdImg = cardBackdrop.GetComponent<Image>();
            cbdImg.color = new Color(0.04f, 0.07f, 0.11f, 0.99f);
            cbdImg.raycastTarget = true;

            // 4.2 Card Frame Glow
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
            cfImg.color = new Color(0f, 0.95f, 1f, 0.35f);
            cfImg.raycastTarget = false;

            // 4.3 TopGlow (Dải sáng neon cyan ở cạnh trên)
            if (sprSlotCyan != null)
            {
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
                tgImg.color = new Color(0f, 0.95f, 1f, 0.90f);
                tgImg.raycastTarget = false;
            }

            // 5. Header Bar (52px height)
            GameObject headerBar = new GameObject("Header_Bar", typeof(RectTransform));
            headerBar.transform.SetParent(card.transform, false);
            RectTransform hbRT = headerBar.GetComponent<RectTransform>();
            hbRT.anchorMin = new Vector2(0f, 1f);
            hbRT.anchorMax = new Vector2(1f, 1f);
            hbRT.pivot = new Vector2(0.5f, 1f);
            hbRT.anchoredPosition = new Vector2(0f, -12f);
            hbRT.sizeDelta = new Vector2(-44f, 52f);

            // Icon Gear
            if (sprIconGear != null)
            {
                GameObject iconObj = new GameObject("Icon_Gear", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(headerBar.transform, false);
                RectTransform icRT = iconObj.GetComponent<RectTransform>();
                icRT.anchorMin = new Vector2(0f, 0.5f);
                icRT.anchorMax = new Vector2(0f, 0.5f);
                icRT.pivot = new Vector2(0f, 0.5f);
                icRT.anchoredPosition = new Vector2(16f, 0f);
                icRT.sizeDelta = new Vector2(28f, 28f);
                Image icImg = iconObj.GetComponent<Image>();
                icImg.sprite = sprIconGear;
                icImg.color = ColorCyanNeon;
            }

            // Title Text
            GameObject titleObj = new GameObject("Txt_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(headerBar.transform, false);
            RectTransform tRT = titleObj.GetComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 0.5f);
            tRT.anchorMax = new Vector2(0f, 0.5f);
            tRT.pivot = new Vector2(0f, 0.5f);
            tRT.anchoredPosition = new Vector2(56f, 0f);
            tRT.sizeDelta = new Vector2(350f, 40f);
            TextMeshProUGUI titleTxt = titleObj.GetComponent<TextMeshProUGUI>();
            titleTxt.font = fontTitle;
            titleTxt.text = "CÀI ĐẶT HỆ THỐNG";
            titleTxt.fontSize = 20f;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.characterSpacing = 2f;
            titleTxt.color = Color.white;
            titleTxt.alignment = TextAlignmentOptions.MidlineLeft;

            // Close X Button
            GameObject closeXObj = new GameObject("Btn_CloseX", typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIButtonHoverEffect));
            closeXObj.transform.SetParent(headerBar.transform, false);
            RectTransform cxRT = closeXObj.GetComponent<RectTransform>();
            cxRT.anchorMin = new Vector2(1f, 0.5f);
            cxRT.anchorMax = new Vector2(1f, 0.5f);
            cxRT.pivot = new Vector2(1f, 0.5f);
            cxRT.anchoredPosition = new Vector2(-12f, 0f);
            cxRT.sizeDelta = new Vector2(36f, 36f);
            Image cxImg = closeXObj.GetComponent<Image>();
            cxImg.sprite = sprSlotSlate;
            cxImg.type = Image.Type.Sliced;
            cxImg.color = new Color(0.2f, 0.3f, 0.4f, 0.8f);

            GameObject xTextObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            xTextObj.transform.SetParent(closeXObj.transform, false);
            RectTransform xtRT = xTextObj.GetComponent<RectTransform>();
            xtRT.anchorMin = Vector2.zero;
            xtRT.anchorMax = Vector2.one;
            xtRT.offsetMin = Vector2.zero;
            xtRT.offsetMax = Vector2.zero;
            TextMeshProUGUI xtTxt = xTextObj.GetComponent<TextMeshProUGUI>();
            xtTxt.font = fontTitle;
            xtTxt.text = "✕";
            xtTxt.fontSize = 17f;
            xtTxt.color = ColorCyanNeon;
            xtTxt.alignment = TextAlignmentOptions.Center;

            // Divider Top (y = -68, sizeDelta 900 x 1.5)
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

            // 6. Content Area (Bị khóa chết an toàn: y = -0.5, sizeDelta = -56, -151 => Height chuẩn xác 439px)
            GameObject contentArea = new GameObject("Content_Area", typeof(RectTransform));
            contentArea.transform.SetParent(card.transform, false);
            RectTransform caRT = contentArea.GetComponent<RectTransform>();
            caRT.anchorMin = Vector2.zero;
            caRT.anchorMax = Vector2.one;
            caRT.pivot = new Vector2(0.5f, 0.5f);
            caRT.anchoredPosition = new Vector2(0f, -0.5f);
            caRT.sizeDelta = new Vector2(-56f, -151f);

            // 6.0 Panel Backplate bên trong Content Area
            GameObject panelBackplate = new GameObject("Panel_Backplate", typeof(RectTransform), typeof(Image));
            panelBackplate.transform.SetParent(contentArea.transform, false);
            RectTransform pbpRT = panelBackplate.GetComponent<RectTransform>();
            pbpRT.anchorMin = Vector2.zero;
            pbpRT.anchorMax = Vector2.one;
            pbpRT.pivot = new Vector2(0.5f, 0.5f);
            pbpRT.anchoredPosition = new Vector2(120f, 0f);
            pbpRT.sizeDelta = new Vector2(-240f, 0f);
            Image pbpImg = panelBackplate.GetComponent<Image>();
            pbpImg.color = new Color(0.03f, 0.06f, 0.10f, 0.75f);

            // 6.1 Sidebar Tabs (220px width, padding top/bottom 10px, spacing 10px)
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

            // 6.1.5 Vertical Divider
            GameObject vertDivider = new GameObject("Vertical_Divider", typeof(RectTransform), typeof(Image));
            vertDivider.transform.SetParent(contentArea.transform, false);
            RectTransform vdRT = vertDivider.GetComponent<RectTransform>();
            vdRT.anchorMin = new Vector2(0f, 0f);
            vdRT.anchorMax = new Vector2(0f, 1f);
            vdRT.pivot = new Vector2(0.5f, 0.5f);
            vdRT.anchoredPosition = new Vector2(230f, 0f);
            vdRT.sizeDelta = new Vector2(1.5f, 0f);
            Image vdImg = vertDivider.GetComponent<Image>();
            vdImg.sprite = sprSlotCyan;
            vdImg.type = Image.Type.Sliced;
            vdImg.color = new Color(0f, 0.9f, 1f, 0.25f);

            // 6.2 Panels Container (anchoredPosition = (120, 0), sizeDelta = (-260, -16))
            GameObject panelsContainer = new GameObject("Panels_Container", typeof(RectTransform));
            panelsContainer.transform.SetParent(contentArea.transform, false);
            RectTransform pcRT = panelsContainer.GetComponent<RectTransform>();
            pcRT.anchorMin = new Vector2(0f, 0f);
            pcRT.anchorMax = new Vector2(1f, 1f);
            pcRT.pivot = new Vector2(0.5f, 0.5f);
            pcRT.anchoredPosition = new Vector2(120f, 0f);
            pcRT.sizeDelta = new Vector2(-260f, -16f);

            // ── PANEL 1: Panel_Account (ScrollView chống tràn) ──
            GameObject panelAccount = new GameObject("Panel_Account", typeof(RectTransform));
            panelAccount.transform.SetParent(panelsContainer.transform, false);
            SetFullRect(panelAccount);
            Transform accountContent = CreateScrollableContainer(panelAccount.transform, 10f);

            CreateAccountRowSimple(accountContent, "Row_Username", "TÊN TÀI KHOẢN", "Player_Survivor", sprSlotSlate, fontTitle, fontBody, out TextMeshProUGUI txtUsername);
            CreateAccountRowWithButton(accountContent, "Row_UID", "MÃ ĐỊNH DANH (UID)", "OB-99281-XYZ", "SAO CHÉP", sprSlotSlate, sprSlotCyan, fontTitle, fontBody, out TextMeshProUGUI txtPlayerUID, out Button btnCopyUID, 110f);
            CreateAccountRowWithButton(accountContent, "Row_Nickname", "BIỆT DANH HIỂN THỊ", "Trieu_BioHazard", "ĐỔI TÊN", sprSlotSlate, sprSlotCyan, fontTitle, fontBody, out TextMeshProUGUI txtNickname, out Button btnEditNickname, 110f);
            CreateAccountRowWithButton(accountContent, "Row_Google", "LIÊN KẾT GOOGLE", "[CHƯA LIÊN KẾT] Dễ mất dữ liệu", "LIÊN KẾT", sprSlotSlate, sprSlotOrange, fontTitle, fontBody, out TextMeshProUGUI txtGoogleStatus, out Button btnLinkGoogle, 120f);

            GameObject linkStatusObj = new GameObject("Txt_LinkStatus", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            linkStatusObj.transform.SetParent(accountContent, false);
            linkStatusObj.GetComponent<LayoutElement>().preferredHeight = 24f;
            TextMeshProUGUI txtLinkStatus = linkStatusObj.GetComponent<TextMeshProUGUI>();
            txtLinkStatus.font = fontBody;
            txtLinkStatus.fontSize = 11.5f;
            txtLinkStatus.alignment = TextAlignmentOptions.MidlineLeft;
            txtLinkStatus.color = ColorSubtleSlate;

            // ── PANEL 2: Panel_Audio (ScrollView chống tràn) ──
            GameObject panelAudio = new GameObject("Panel_Audio", typeof(RectTransform));
            panelAudio.transform.SetParent(panelsContainer.transform, false);
            SetFullRect(panelAudio);
            Transform audioContent = CreateScrollableContainer(panelAudio.transform, 10f);

            Slider sMaster = CreateSciFiSliderRowLayout(audioContent, "Slider_MasterVolume", "ÂM LƯỢNG TỔNG (MASTER)", sprSlotSlate, sprInputField, sprSlotCyan, fontTitle, out TextMeshProUGUI txtMasterVal);
            Slider sMusic  = CreateSciFiSliderRowLayout(audioContent, "Slider_MusicVolume", "NHẠC NỀN (MUSIC)", sprSlotSlate, sprInputField, sprSlotCyan, fontTitle, out TextMeshProUGUI txtMusicVal);
            Slider sSFX    = CreateSciFiSliderRowLayout(audioContent, "Slider_SFXVolume", "HIỆU ỨNG ÂM THANH (SFX)", sprSlotSlate, sprInputField, sprSlotCyan, fontTitle, out TextMeshProUGUI txtSFXVal);
            Slider sVoice  = CreateSciFiSliderRowLayout(audioContent, "Slider_VoiceVolume", "ÂM LƯỢNG ĐÀM THOẠI (VOICE OUTPUT)", sprSlotSlate, sprInputField, sprSlotCyan, fontTitle, out TextMeshProUGUI txtVoiceVal);
            Slider sMic    = CreateSciFiSliderRowLayout(audioContent, "Slider_MicVolume", "ĐỘ NHẠY MICRO (MIC INPUT)", sprSlotSlate, sprInputField, sprSlotCyan, fontTitle, out TextMeshProUGUI txtMicVal);
            TMP_Dropdown ddMicMode = CreateDropdownRow(audioContent, "Row_MicMode", "Dropdown_MicMode", "CHẾ ĐỘ MICRO (MIC MODE)", fontTitle, sprSlotSlate);

            // ── PANEL 3: Panel_Graphics (ScrollView chứa đầy đủ 9 Dropdowns + 3 Toggles + Countdown + Info Card) ──
            GameObject panelGraphics = new GameObject("Panel_Graphics", typeof(RectTransform));
            panelGraphics.transform.SetParent(panelsContainer.transform, false);
            SetFullRect(panelGraphics);
            Transform graphicsContent = CreateScrollableContainer(panelGraphics.transform, 8f);

            // 1. Thẻ thông tin Card_GraphicsInfo
            GameObject infoCard = CreateInfoCard(graphicsContent, "Card_GraphicsInfo", "<b>CẤU HÌNH ĐỒ HỌA & HIỂN THỊ HIỆN TẠI:</b>\n• Đang khởi tạo thông số...", sprSlotSlate, fontBody, 125f);
            TextMeshProUGUI txtGraphicsInfo = infoCard.transform.Find("Text")?.GetComponent<TextMeshProUGUI>();

            // 2. Khung xác nhận màn hình 15s (Ẩn mặc định)
            Transform confirmRow = CreateDisplayConfirmRow(graphicsContent, fontTitle, sprSlotCyan, sprSlotOrange);
            Button btnApplyDisplay = confirmRow.Find("Btn_ApplyDisplay")?.GetComponent<Button>();
            Button btnCancelDisplay = confirmRow.Find("Btn_CancelDisplay")?.GetComponent<Button>();
            TextMeshProUGUI txtRevertCountdown = confirmRow.Find("Txt_RevertCountdown")?.GetComponent<TextMeshProUGUI>();

            // 3. Dropdowns Hiển thị & Đồ họa
            TMP_Dropdown ddDisplayMode = CreateDropdownRow(graphicsContent, "Row_DisplayMode", "Dropdown_DisplayMode", "CHẾ ĐỘ HIỂN THỊ (DISPLAY MODE)", fontTitle, sprSlotSlate);
            TMP_Dropdown ddResolution  = CreateDropdownRow(graphicsContent, "Row_Resolution", "Dropdown_Resolution", "ĐỘ PHÂN GIẢI (RESOLUTION)", fontTitle, sprSlotSlate);
            TMP_Dropdown ddFPSCap      = CreateDropdownRow(graphicsContent, "Row_FPSCap", "Dropdown_FPSCap", "GIỚI HẠN FPS (TARGET FPS CAP)", fontTitle, sprSlotSlate);
            TMP_Dropdown ddPreset      = CreateDropdownRow(graphicsContent, "Row_GraphicsPreset", "Dropdown_GraphicsPreset", "CHẤT LƯỢNG TỔNG THỂ (PRESET)", fontTitle, sprSlotSlate);
            TMP_Dropdown ddShadow      = CreateDropdownRow(graphicsContent, "Row_ShadowQuality", "Dropdown_ShadowQuality", "CHẤT LƯỢNG BÓNG ĐỔ (SHADOW)", fontTitle, sprSlotSlate);
            TMP_Dropdown ddTexture     = CreateDropdownRow(graphicsContent, "Row_TextureQuality", "Dropdown_TextureQuality", "ĐỘ CHI TIẾT VÂN BỀ MẶT (TEXTURE)", fontTitle, sprSlotSlate);
            TMP_Dropdown ddAniso       = CreateDropdownRow(graphicsContent, "Row_Anisotropic", "Dropdown_Anisotropic", "LỌC DỊ HƯỚNG (ANISOTROPIC)", fontTitle, sprSlotSlate);
            TMP_Dropdown ddLOD         = CreateDropdownRow(graphicsContent, "Row_LODDetail", "Dropdown_LODDetail", "KHOẢNG CÁCH CHI TIẾT (LOD BIAS)", fontTitle, sprSlotSlate);
            TMP_Dropdown ddAA          = CreateDropdownRow(graphicsContent, "Row_AntiAliasing", "Dropdown_AntiAliasing", "KHỬ RĂNG CƯA HDRP (ANTI-ALIASING)", fontTitle, sprSlotSlate);

            // 4. Toggles
            Toggle togFullscreen = CreateSciFiToggleRowLayout(graphicsContent, "Toggle_Fullscreen", "CHẾ ĐỘ TOÀN MÀN HÌNH (FULLSCREEN)", sprSlotSlate, sprInputField, sprSliderHandle, fontTitle);
            Toggle togVSync      = CreateSciFiToggleRowLayout(graphicsContent, "Toggle_VSync", "ĐỒNG BỘ DỌC (V-SYNC)", sprSlotSlate, sprInputField, sprSliderHandle, fontTitle);
            Toggle togShowFPS    = CreateSciFiToggleRowLayout(graphicsContent, "Toggle_ShowFPS", "HIỂN THỊ CHỈ SỐ FPS (SHOW FPS)", sprSlotSlate, sprInputField, sprSliderHandle, fontTitle);

            // ── PANEL 4: Panel_Controls (ScrollView chống tràn) ──
            GameObject panelControls = new GameObject("Panel_Controls", typeof(RectTransform));
            panelControls.transform.SetParent(panelsContainer.transform, false);
            SetFullRect(panelControls);
            Transform controlsContent = CreateScrollableContainer(panelControls.transform, 10f);

            Slider sSensitivity = CreateSciFiSliderRowLayout(controlsContent, "Slider_MouseSensitivity", "ĐỘ NHẠY CHUỘT (SENSITIVITY)", sprSlotSlate, sprInputField, sprSlotCyan, fontTitle, out TextMeshProUGUI txtSensVal, 0.1f, 5.0f, 1.5f);
            Toggle togInvertY   = CreateSciFiToggleRowLayout(controlsContent, "Toggle_InvertY", "ĐẢO NGƯỢC TRỤC Y (INVERT MOUSE Y)", sprSlotSlate, sprInputField, sprSliderHandle, fontTitle);
            CreateInfoCard(controlsContent, "Card_Keybinds", "<b>SƠ ĐỒ PHÍM ĐIỀU KHIỂN CHÍNH:</b>\n• <b>W, A, S, D</b> : Di chuyển nhân vật\n• <b>Left Shift</b> : Chạy nhanh (Sprint)\n• <b>E</b> : Tương tác nhặt đồ / mở cửa / sửa điện\n• <b>F</b> : Bật / Tắt đèn pin\n• <b>Tab</b> : Mở túi đồ (Inventory)\n• <b>ESC</b> : Cài đặt / Tạm dừng trò chơi", sprSlotSlate, fontBody, 150f);

            // Kích hoạt mặc định Tab 0
            panelAccount.SetActive(true);
            panelAudio.SetActive(false);
            panelGraphics.SetActive(false);
            panelControls.SetActive(false);

            // Divider Bottom (y = 68, sizeDelta 900 x 1.5)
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
            dbImg.color = new Color(0f, 0.9f, 1f, 0.25f);

            // 7. Footer Bar (y = 14, sizeDelta = (-44, 46))
            GameObject footerBar = new GameObject("Footer_Action_Bar", typeof(RectTransform));
            footerBar.transform.SetParent(card.transform, false);
            RectTransform fbRT = footerBar.GetComponent<RectTransform>();
            fbRT.anchorMin = new Vector2(0f, 0f);
            fbRT.anchorMax = new Vector2(1f, 0f);
            fbRT.pivot = new Vector2(0.5f, 0f);
            fbRT.anchoredPosition = new Vector2(0f, 14f);
            fbRT.sizeDelta = new Vector2(-44f, 46f);

            // Left Actions (Logout, Quit Game)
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
            laHLG.childAlignment = TextAnchor.MiddleLeft;
            laHLG.childControlWidth = false;
            laHLG.childControlHeight = true;
            laHLG.childForceExpandWidth = false;
            laHLG.childForceExpandHeight = true;

            Button btnLogout   = CreateSciFiButton(leftActions.transform, "Btn_Logout", "ĐĂNG XUẤT", 155f, sprSlotOrange, Color.white, new Color(0.92f, 0.48f, 0.10f, 0.95f), fontTitle);
            Button btnQuitGame = CreateSciFiButton(leftActions.transform, "Btn_QuitGame", "THOÁT GAME", 160f, sprSlotOrange, Color.white, new Color(0.88f, 0.18f, 0.24f, 0.95f), fontTitle);

            // Right Actions (Reset Default, Apply & Close)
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
            raHLG.childForceExpandHeight = true;

            Button btnResetDefault = CreateSciFiButton(rightActions.transform, "Btn_ResetDefault", "MẶC ĐỊNH", 145f, sprSlotSlate, Color.white, new Color(0.20f, 0.30f, 0.42f, 0.95f), fontTitle);
            Button btnApplyClose   = CreateSciFiButton(rightActions.transform, "Btn_ApplyClose", "ÁP DỤNG & ĐÓNG", 200f, sprSlotCyan, Color.white, new Color(0f, 0.85f, 1f, 1f), fontTitle);

            // 8. Gắn các Sub-Controllers vào Root
            if (root.GetComponent<DisplaySettingsController>() == null) root.AddComponent<DisplaySettingsController>();
            if (root.GetComponent<AudioSettingsController>() == null) root.AddComponent<AudioSettingsController>();
            if (root.GetComponent<VoiceSettingsController>() == null) root.AddComponent<VoiceSettingsController>();
            if (root.GetComponent<ControlsSettingsController>() == null) root.AddComponent<ControlsSettingsController>();
            if (root.GetComponent<AccountSettingsController>() == null) root.AddComponent<AccountSettingsController>();
            if (root.GetComponent<GraphicsSettingsUIBinder>() == null) root.AddComponent<GraphicsSettingsUIBinder>();

            // 9. Gắn và liên kết Serialized Properties của LobbySettingsModal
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
            so.FindProperty("sliderVoiceVolume").objectReferenceValue = sVoice;
            so.FindProperty("txtVoiceVolumeValue").objectReferenceValue = txtVoiceVal;
            so.FindProperty("sliderMicVolume").objectReferenceValue = sMic;
            so.FindProperty("txtMicVolumeValue").objectReferenceValue = txtMicVal;
            so.FindProperty("dropdownMicMode").objectReferenceValue = ddMicMode;

            so.FindProperty("toggleFullscreen").objectReferenceValue = togFullscreen;
            so.FindProperty("toggleVSync").objectReferenceValue = togVSync;
            so.FindProperty("toggleShowFPS").objectReferenceValue = togShowFPS;
            so.FindProperty("dropdownDisplayMode").objectReferenceValue = ddDisplayMode;
            so.FindProperty("dropdownResolution").objectReferenceValue = ddResolution;
            so.FindProperty("dropdownFPSCap").objectReferenceValue = ddFPSCap;
            so.FindProperty("dropdownGraphicsPreset").objectReferenceValue = ddPreset;
            so.FindProperty("dropdownShadowQuality").objectReferenceValue = ddShadow;
            so.FindProperty("dropdownTextureQuality").objectReferenceValue = ddTexture;
            so.FindProperty("dropdownAnisotropic").objectReferenceValue = ddAniso;
            so.FindProperty("dropdownLODDetail").objectReferenceValue = ddLOD;
            so.FindProperty("dropdownAntiAliasing").objectReferenceValue = ddAA;
            so.FindProperty("txtGraphicsInfo").objectReferenceValue = txtGraphicsInfo;
            so.FindProperty("btnApplyDisplay").objectReferenceValue = btnApplyDisplay;
            so.FindProperty("btnCancelDisplay").objectReferenceValue = btnCancelDisplay;
            so.FindProperty("txtRevertCountdown").objectReferenceValue = txtRevertCountdown;

            so.FindProperty("sliderMouseSensitivity").objectReferenceValue = sSensitivity;
            so.FindProperty("txtMouseSensitivityValue").objectReferenceValue = txtSensVal;
            so.FindProperty("toggleInvertY").objectReferenceValue = togInvertY;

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

            // 10. Lưu thành Prefab Asset mới độc lập: Modal_Settings_V2.prefab
            // Để root.SetActive(true) để khi kéo vào Canvas trên Hierarchy trong Editor người dùng thấy và tương tác được ngay
            root.SetActive(true);
            GameObject newPrefabAsset = PrefabUtility.SaveAsPrefabAsset(root, NEW_PREFAB_PATH);
            UnityEngine.Object.DestroyImmediate(root);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"<color=#00FFA3><b>[OUTBREAK] TẠO THÀNH CÔNG PREFAB MỚI HOÀN CHỈNH:</b> {NEW_PREFAB_PATH}</color>\n" +
                      $"• Kích thước chuẩn card gốc: 960 x 590 px, Content Area cao 439px hoàn toàn không bị tràn.\n" +
                      $"• Tất cả các Panel đều có ScrollView đảm bảo nội dung cuộn mượt mà không bao giờ bị cắt xén.\n" +
                      $"• Dropdown List được thiết kế lại nền tối Sci-Fi đồng bộ, chữ hiển thị rõ ràng.\n" +
                      $"• Thanh trượt Volume & Micro sử dụng hình ảnh chuẩn đồng bộ 100% với Outbreak.");
        }

        // ── Helper Builders ──────────────────────────────────────────────────────────

        private static void SetFullRect(GameObject go)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Transform CreateScrollableContainer(Transform parentPanel, float spacing = 8f)
        {
            GameObject svObj = new GameObject("Scroll_View", typeof(RectTransform), typeof(ScrollRect));
            svObj.transform.SetParent(parentPanel, false);
            SetFullRect(svObj);

            ScrollRect sr = svObj.GetComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 25f;

            // Viewport có RectMask2D để clip hoàn toàn nội dung không cho tràn ra ngoài
            GameObject vpObj = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
            vpObj.transform.SetParent(svObj.transform, false);
            SetFullRect(vpObj);
            Image vpImg = vpObj.GetComponent<Image>();
            vpImg.color = new Color(0, 0, 0, 0.01f);

            // Content
            GameObject contentObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentObj.transform.SetParent(vpObj.transform, false);
            RectTransform cRT = contentObj.GetComponent<RectTransform>();
            cRT.anchorMin = new Vector2(0, 1);
            cRT.anchorMax = new Vector2(1, 1);
            cRT.pivot = new Vector2(0.5f, 1);
            cRT.sizeDelta = new Vector2(0, 0);

            VerticalLayoutGroup vlg = contentObj.GetComponent<VerticalLayoutGroup>();
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = spacing;
            vlg.padding = new RectOffset(4, 10, 4, 10);

            ContentSizeFitter csf = contentObj.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = vpObj.GetComponent<RectTransform>();
            sr.content = cRT;

            return contentObj.transform;
        }

        private static TMP_Dropdown CreateDropdownRow(Transform parent, string rowName, string dropdownName, string labelText,
            TMP_FontAsset font, Sprite sprBg)
        {
            GameObject row = new GameObject(rowName, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            row.GetComponent<LayoutElement>().preferredHeight = 52f;

            Image img = row.GetComponent<Image>();
            img.sprite = sprBg;
            img.type = Image.Type.Sliced;
            img.color = ColorRowBg;

            // Label
            GameObject lblObj = new GameObject("Txt_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblObj.transform.SetParent(row.transform, false);
            RectTransform lblRT = lblObj.GetComponent<RectTransform>();
            lblRT.anchorMin = new Vector2(0f, 0.5f);
            lblRT.anchorMax = new Vector2(0f, 0.5f);
            lblRT.pivot = new Vector2(0f, 0.5f);
            lblRT.anchoredPosition = new Vector2(16f, 0f);
            lblRT.sizeDelta = new Vector2(300f, 32f);
            TextMeshProUGUI lblTxt = lblObj.GetComponent<TextMeshProUGUI>();
            lblTxt.font = font;
            lblTxt.text = labelText;
            lblTxt.fontSize = 12f;
            lblTxt.fontStyle = FontStyles.Bold;
            lblTxt.textWrappingMode = TextWrappingModes.NoWrap;
            lblTxt.color = ColorLabelText;
            lblTxt.alignment = TextAlignmentOptions.MidlineLeft;

            // TMP_DefaultControls Dropdown
            TMP_DefaultControls.Resources resources = new TMP_DefaultControls.Resources();
            resources.standard = sprBg;
            resources.background = sprBg;
            resources.dropdown = sprBg;

            GameObject ddObj = TMP_DefaultControls.CreateDropdown(resources);
            ddObj.name = dropdownName;
            ddObj.transform.SetParent(row.transform, false);

            RectTransform ddRT = ddObj.GetComponent<RectTransform>();
            ddRT.anchorMin = new Vector2(1f, 0.5f);
            ddRT.anchorMax = new Vector2(1f, 0.5f);
            ddRT.pivot = new Vector2(1f, 0.5f);
            ddRT.anchoredPosition = new Vector2(-16f, 0f);
            ddRT.sizeDelta = new Vector2(250f, 34f);

            Image ddImg = ddObj.GetComponent<Image>();
            if (ddImg != null)
            {
                ddImg.sprite = sprBg;
                ddImg.type = Image.Type.Sliced;
                ddImg.color = ColorDropdownBg;
            }

            TMP_Dropdown dd = ddObj.GetComponent<TMP_Dropdown>();
            if (dd != null)
            {
                if (dd.captionText != null)
                {
                    dd.captionText.font = font;
                    dd.captionText.fontSize = 12f;
                    dd.captionText.color = ColorCyanNeon;
                    dd.captionText.alignment = TextAlignmentOptions.MidlineLeft;
                }

                if (dd.itemText != null)
                {
                    dd.itemText.font = font;
                    dd.itemText.fontSize = 12f;
                    dd.itemText.color = ColorLabelText;
                }

                // Cấu hình Template dropdown sci-fi nền tối sâu chống trắng bệch
                if (dd.template != null)
                {
                    Image tmplImg = dd.template.GetComponent<Image>();
                    if (tmplImg != null)
                    {
                        tmplImg.sprite = sprBg;
                        tmplImg.type = Image.Type.Sliced;
                        tmplImg.color = ColorDropdownItemBg;
                    }
                    dd.template.sizeDelta = new Vector2(0f, 180f);

                    // Viewport của template
                    Transform tVp = dd.template.Find("Viewport");
                    if (tVp != null)
                    {
                        Image tVpImg = tVp.GetComponent<Image>();
                        if (tVpImg != null)
                        {
                            tVpImg.color = ColorDropdownItemBg;
                        }

                        // Content Item
                        Transform tItem = tVp.Find("Content/Item");
                        if (tItem != null)
                        {
                            Image itemBg = tItem.GetComponent<Image>();
                            if (itemBg != null)
                            {
                                itemBg.color = new Color(0.04f, 0.08f, 0.14f, 0.98f);
                            }

                            // Item Background con trong cấu trúc TMP Dropdown
                            Transform tItemBg = tItem.Find("Item Background");
                            if (tItemBg != null)
                            {
                                Image bgImg = tItemBg.GetComponent<Image>();
                                if (bgImg != null)
                                {
                                    bgImg.color = new Color(0.04f, 0.08f, 0.14f, 0.98f);
                                }
                            }

                            // Checkmark
                            Transform tCheck = tItem.Find("Item Checkmark");
                            if (tCheck != null)
                            {
                                Image checkImg = tCheck.GetComponent<Image>();
                                if (checkImg != null)
                                {
                                    checkImg.color = ColorCyanNeon;
                                }
                            }

                            // Label: TMP Dropdown dùng "Item Label", Legacy dùng "Item Text"
                            Transform itemLabel = tItem.Find("Item Label") ?? tItem.Find("Item Text");
                            if (itemLabel != null)
                            {
                                TextMeshProUGUI itemTmp = itemLabel.GetComponent<TextMeshProUGUI>();
                                if (itemTmp != null)
                                {
                                    itemTmp.font = font;
                                    itemTmp.fontSize = 12f;
                                    itemTmp.color = Color.white;
                                }
                            }

                            // Cấu hình Toggle hiệu ứng chọn và hover neon
                            Toggle itemToggle = tItem.GetComponent<Toggle>();
                            if (itemToggle != null)
                            {
                                ColorBlock cb = itemToggle.colors;
                                cb.normalColor = new Color(0.04f, 0.08f, 0.14f, 0.98f);
                                cb.highlightedColor = new Color(0f, 0.35f, 0.50f, 1f);
                                cb.pressedColor = new Color(0f, 0.50f, 0.65f, 1f);
                                cb.selectedColor = new Color(0f, 0.40f, 0.55f, 1f);
                                itemToggle.colors = cb;
                            }
                        }
                    }
                }
            }

            return dd;
        }

        private static Transform CreateDisplayConfirmRow(Transform parent, TMP_FontAsset fontAsset, Sprite sprBtnApply, Sprite sprBtnCancel)
        {
            GameObject row = new GameObject("Row_DisplayConfirm", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.transform.SetParent(parent, false);

            LayoutElement le = row.GetComponent<LayoutElement>();
            le.preferredHeight = 44f;

            HorizontalLayoutGroup hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;

            // Text đếm ngược
            GameObject txtObj = new GameObject("Txt_RevertCountdown", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            txtObj.transform.SetParent(row.transform, false);
            TextMeshProUGUI txt = txtObj.GetComponent<TextMeshProUGUI>();
            txt.font = fontAsset;
            txt.fontSize = 12.5f;
            txt.color = new Color(1f, 0.85f, 0f, 1f);
            txt.alignment = TextAlignmentOptions.MidlineLeft;
            txt.text = "Xác nhận giữ thiết lập màn hình? Tự động hoàn tác sau 15s";
            LayoutElement txtLE = txtObj.GetComponent<LayoutElement>();
            txtLE.preferredWidth = 330f;
            txtObj.SetActive(false);

            // Nút Giữ thiết lập
            CreateSciFiButton(row.transform, "Btn_ApplyDisplay", "GIỮ THIẾT LẬP", 130f, sprBtnApply, Color.white, new Color(0f, 0.85f, 0.6f, 1f), fontAsset);
            row.transform.Find("Btn_ApplyDisplay")?.gameObject.SetActive(false);

            // Nút Hoàn tác
            CreateSciFiButton(row.transform, "Btn_CancelDisplay", "HOÀN TÁC", 110f, sprBtnCancel, Color.white, new Color(0.85f, 0.25f, 0.25f, 1f), fontAsset);
            row.transform.Find("Btn_CancelDisplay")?.gameObject.SetActive(false);

            return row.transform;
        }

        private static Button CreateTabButtonWithIndicator(Transform parent, string name, string text, bool isActive, Sprite sprBg, TMP_FontAsset font)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(UIButtonHoverEffect));
            btnObj.transform.SetParent(parent, false);
            btnObj.GetComponent<LayoutElement>().preferredHeight = 48f;

            Image img = btnObj.GetComponent<Image>();
            img.sprite = sprBg;
            img.type = Image.Type.Sliced;
            img.color = isActive ? new Color(0f, 0.95f, 1f, 0.35f) : new Color(0.08f, 0.13f, 0.20f, 0.85f);

            Button btn = btnObj.GetComponent<Button>();

            GameObject indObj = new GameObject("Indicator", typeof(RectTransform), typeof(Image));
            indObj.transform.SetParent(btnObj.transform, false);
            RectTransform indRT = indObj.GetComponent<RectTransform>();
            indRT.anchorMin = new Vector2(0f, 0.5f); indRT.anchorMax = new Vector2(0f, 0.5f); indRT.pivot = new Vector2(0f, 0.5f);
            indRT.anchoredPosition = new Vector2(4f, 0f); indRT.sizeDelta = new Vector2(4f, 26f);
            Image indImg = indObj.GetComponent<Image>();
            indImg.color = ColorCyanNeon;
            indObj.SetActive(isActive);

            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform tr = txtObj.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(20f, 0f); tr.offsetMax = new Vector2(-10f, 0f);
            TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
            tmp.font = font; tmp.text = text; tmp.fontSize = 13f; tmp.fontStyle = FontStyles.Bold; tmp.characterSpacing = 1.2f;
            tmp.color = isActive ? ColorCyanNeon : ColorSubtleSlate;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;

            return btn;
        }

        private static void CreateAccountRowSimple(Transform parent, string name, string labelText, string defaultValue,
            Sprite sprBg, TMP_FontAsset fontLabel, TMP_FontAsset fontVal, out TextMeshProUGUI txtValue)
        {
            GameObject row = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            row.GetComponent<LayoutElement>().preferredHeight = 52f;
            Image img = row.GetComponent<Image>(); img.sprite = sprBg; img.type = Image.Type.Sliced; img.color = ColorRowBg;

            GameObject lblObj = new GameObject("Txt_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblObj.transform.SetParent(row.transform, false);
            RectTransform lblRT = lblObj.GetComponent<RectTransform>();
            lblRT.anchorMin = new Vector2(0f, 0f); lblRT.anchorMax = new Vector2(0.42f, 1f); lblRT.offsetMin = new Vector2(16f, 0f); lblRT.offsetMax = Vector2.zero;
            TextMeshProUGUI lblTxt = lblObj.GetComponent<TextMeshProUGUI>();
            lblTxt.font = fontLabel; lblTxt.text = labelText; lblTxt.fontSize = 12f; lblTxt.fontStyle = FontStyles.Bold; lblTxt.color = ColorLabelText; lblTxt.alignment = TextAlignmentOptions.MidlineLeft;

            GameObject valObj = new GameObject("Txt_UsernameValue", typeof(RectTransform), typeof(TextMeshProUGUI));
            valObj.transform.SetParent(row.transform, false);
            RectTransform valRT = valObj.GetComponent<RectTransform>();
            valRT.anchorMin = new Vector2(0.42f, 0f); valRT.anchorMax = new Vector2(1f, 1f); valRT.offsetMin = Vector2.zero; valRT.offsetMax = new Vector2(-16f, 0f);
            txtValue = valObj.GetComponent<TextMeshProUGUI>();
            txtValue.font = fontVal; txtValue.text = defaultValue; txtValue.fontSize = 13f; txtValue.fontStyle = FontStyles.Bold; txtValue.color = ColorCyanNeon; txtValue.alignment = TextAlignmentOptions.MidlineRight;
        }

        private static void CreateAccountRowWithButton(Transform parent, string name, string labelText, string defaultValue, string btnText,
            Sprite sprBg, Sprite sprBtnBg, TMP_FontAsset fontLabel, TMP_FontAsset fontVal, out TextMeshProUGUI txtValue, out Button btn, float btnWidth = 105f)
        {
            GameObject row = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            row.GetComponent<LayoutElement>().preferredHeight = 52f;
            Image img = row.GetComponent<Image>(); img.sprite = sprBg; img.type = Image.Type.Sliced; img.color = ColorRowBg;

            GameObject lblObj = new GameObject("Txt_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblObj.transform.SetParent(row.transform, false);
            RectTransform lblRT = lblObj.GetComponent<RectTransform>();
            lblRT.anchorMin = new Vector2(0f, 0f); lblRT.anchorMax = new Vector2(0.35f, 1f); lblRT.offsetMin = new Vector2(16f, 0f); lblRT.offsetMax = Vector2.zero;
            TextMeshProUGUI lblTxt = lblObj.GetComponent<TextMeshProUGUI>();
            lblTxt.font = fontLabel; lblTxt.text = labelText; lblTxt.fontSize = 12f; lblTxt.fontStyle = FontStyles.Bold; lblTxt.color = ColorLabelText; lblTxt.alignment = TextAlignmentOptions.MidlineLeft;

            string valObjName = name == "Row_UID" ? "Txt_UIDValue" : (name == "Row_Nickname" ? "Txt_NicknameValue" : "Txt_GoogleStatus");
            GameObject valObj = new GameObject(valObjName, typeof(RectTransform), typeof(TextMeshProUGUI));
            valObj.transform.SetParent(row.transform, false);
            RectTransform valRT = valObj.GetComponent<RectTransform>();
            valRT.anchorMin = new Vector2(0.35f, 0f); valRT.anchorMax = new Vector2(0.72f, 1f); valRT.offsetMin = Vector2.zero; valRT.offsetMax = new Vector2(-10f, 0f);
            txtValue = valObj.GetComponent<TextMeshProUGUI>();
            txtValue.font = fontVal; txtValue.text = defaultValue; txtValue.fontSize = 12.5f; txtValue.color = name == "Row_Google" ? ColorOrangeWarning : Color.white; txtValue.alignment = TextAlignmentOptions.MidlineLeft;

            string btnObjName = name == "Row_UID" ? "Btn_CopyUID" : (name == "Row_Nickname" ? "Btn_EditNickname" : "Btn_LinkGoogle");
            GameObject btnObj = new GameObject(btnObjName, typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIButtonHoverEffect));
            btnObj.transform.SetParent(row.transform, false);
            RectTransform bRT = btnObj.GetComponent<RectTransform>();
            bRT.anchorMin = new Vector2(1f, 0.5f); bRT.anchorMax = new Vector2(1f, 0.5f); bRT.pivot = new Vector2(1f, 0.5f);
            bRT.anchoredPosition = new Vector2(-16f, 0f); bRT.sizeDelta = new Vector2(btnWidth, 34f);
            Image bImg = btnObj.GetComponent<Image>(); bImg.sprite = sprBtnBg; bImg.type = Image.Type.Sliced; bImg.color = Color.white;
            btn = btnObj.GetComponent<Button>();

            GameObject btObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            btObj.transform.SetParent(btnObj.transform, false);
            RectTransform btRT = btObj.GetComponent<RectTransform>();
            btRT.anchorMin = Vector2.zero; btRT.anchorMax = Vector2.one; btRT.sizeDelta = Vector2.zero;
            TextMeshProUGUI bTxt = btObj.GetComponent<TextMeshProUGUI>();
            bTxt.font = fontLabel; bTxt.text = btnText; bTxt.fontSize = 11.5f; bTxt.fontStyle = FontStyles.Bold; bTxt.color = Color.white; bTxt.alignment = TextAlignmentOptions.Center;
        }

        private static Slider CreateSciFiSliderRowLayout(Transform parent, string name, string labelText,
            Sprite sprSlotSlate, Sprite sprInputField, Sprite sprSlotCyan, TMP_FontAsset font, out TextMeshProUGUI txtVal,
            float min = 0f, float max = 1f, float defVal = 1f)
        {
            GameObject row = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Slider), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            row.GetComponent<LayoutElement>().preferredHeight = 52f;
            Image rowImg = row.GetComponent<Image>(); rowImg.sprite = sprSlotSlate; rowImg.type = Image.Type.Sliced; rowImg.color = ColorRowBg;

            GameObject lblObj = new GameObject("Txt_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblObj.transform.SetParent(row.transform, false);
            RectTransform lblRT = lblObj.GetComponent<RectTransform>();
            lblRT.anchorMin = new Vector2(0f, 0.5f); lblRT.anchorMax = new Vector2(0f, 0.5f); lblRT.pivot = new Vector2(0f, 0.5f);
            lblRT.anchoredPosition = new Vector2(16f, 0f); lblRT.sizeDelta = new Vector2(260f, 32f);
            TextMeshProUGUI lblTxt = lblObj.GetComponent<TextMeshProUGUI>();
            lblTxt.font = font; lblTxt.text = labelText; lblTxt.fontSize = 12f; lblTxt.fontStyle = FontStyles.Bold; lblTxt.color = ColorLabelText; lblTxt.alignment = TextAlignmentOptions.MidlineLeft;

            // SliderTrack chuẩn kích thước 240 x 16 px
            GameObject trackObj = new GameObject("SliderTrack", typeof(RectTransform));
            trackObj.transform.SetParent(row.transform, false);
            RectTransform trkRT = trackObj.GetComponent<RectTransform>();
            trkRT.anchorMin = new Vector2(1f, 0.5f); trkRT.anchorMax = new Vector2(1f, 0.5f); trkRT.pivot = new Vector2(1f, 0.5f);
            trkRT.anchoredPosition = new Vector2(-75f, 0f); trkRT.sizeDelta = new Vector2(240f, 16f);

            GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(trackObj.transform, false);
            RectTransform bgRT = bgObj.GetComponent<RectTransform>();
            bgRT.anchorMin = new Vector2(0f, 0.30f); bgRT.anchorMax = new Vector2(1f, 0.70f); bgRT.offsetMin = Vector2.zero; bgRT.offsetMax = Vector2.zero;
            Image bgImg = bgObj.GetComponent<Image>(); bgImg.sprite = sprInputField; bgImg.type = Image.Type.Sliced; bgImg.color = new Color(0.02f, 0.05f, 0.10f, 0.95f);

            GameObject faObj = new GameObject("Fill Area", typeof(RectTransform));
            faObj.transform.SetParent(trackObj.transform, false);
            RectTransform faRT = faObj.GetComponent<RectTransform>();
            faRT.anchorMin = new Vector2(0f, 0.30f); faRT.anchorMax = new Vector2(1f, 0.70f); faRT.offsetMin = Vector2.zero; faRT.offsetMax = Vector2.zero;

            GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObj.transform.SetParent(faObj.transform, false);
            RectTransform fillRT = fillObj.GetComponent<RectTransform>();
            fillRT.anchorMin = Vector2.zero; fillRT.anchorMax = Vector2.one; fillRT.offsetMin = Vector2.zero; fillRT.offsetMax = Vector2.zero;
            Image fillImg = fillObj.GetComponent<Image>(); fillImg.sprite = sprSlotCyan; fillImg.type = Image.Type.Sliced; fillImg.color = ColorCyanNeon;

            GameObject hsaObj = new GameObject("Handle Slide Area", typeof(RectTransform));
            hsaObj.transform.SetParent(trackObj.transform, false);
            RectTransform hsaRT = hsaObj.GetComponent<RectTransform>();
            hsaRT.anchorMin = Vector2.zero; hsaRT.anchorMax = Vector2.one; hsaRT.offsetMin = new Vector2(11f, 0f); hsaRT.offsetMax = new Vector2(-11f, 0f);

            GameObject hObj = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            hObj.transform.SetParent(hsaObj.transform, false);
            RectTransform hRT = hObj.GetComponent<RectTransform>();
            hRT.sizeDelta = new Vector2(22f, 22f);
            Image hImg = hObj.GetComponent<Image>(); hImg.sprite = sprSlotCyan; hImg.type = Image.Type.Simple; hImg.preserveAspect = true; hImg.color = Color.white;

            Slider slider = row.GetComponent<Slider>();
            slider.targetGraphic = hImg; slider.fillRect = fillRT; slider.handleRect = hRT; slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min; slider.maxValue = max; slider.value = defVal;

            GameObject valObj = new GameObject("Txt_Value", typeof(RectTransform), typeof(TextMeshProUGUI));
            valObj.transform.SetParent(row.transform, false);
            RectTransform valRT = valObj.GetComponent<RectTransform>();
            valRT.anchorMin = new Vector2(1f, 0.5f); valRT.anchorMax = new Vector2(1f, 0.5f); valRT.pivot = new Vector2(1f, 0.5f);
            valRT.anchoredPosition = new Vector2(-16f, 0f); valRT.sizeDelta = new Vector2(50f, 30f);
            txtVal = valObj.GetComponent<TextMeshProUGUI>();
            txtVal.font = font; txtVal.text = max == 1f ? $"{Mathf.RoundToInt(defVal * 100)}%" : defVal.ToString("F1");
            txtVal.fontSize = 13f; txtVal.fontStyle = FontStyles.Bold; txtVal.color = ColorCyanNeon; txtVal.alignment = TextAlignmentOptions.MidlineRight;

            return slider;
        }

        private static Toggle CreateSciFiToggleRowLayout(Transform parent, string name, string labelText,
            Sprite sprSlotSlate, Sprite sprInputField, Sprite sprHandle, TMP_FontAsset font)
        {
            GameObject row = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Toggle), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            row.GetComponent<LayoutElement>().preferredHeight = 52f;
            Image rowImg = row.GetComponent<Image>(); rowImg.sprite = sprSlotSlate; rowImg.type = Image.Type.Sliced; rowImg.color = ColorRowBg;

            GameObject lblObj = new GameObject("Txt_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblObj.transform.SetParent(row.transform, false);
            RectTransform lblRT = lblObj.GetComponent<RectTransform>();
            lblRT.anchorMin = new Vector2(0f, 0.5f); lblRT.anchorMax = new Vector2(0f, 0.5f); lblRT.pivot = new Vector2(0f, 0.5f);
            lblRT.anchoredPosition = new Vector2(16f, 0f); lblRT.sizeDelta = new Vector2(340f, 32f);
            TextMeshProUGUI lblTxt = lblObj.GetComponent<TextMeshProUGUI>();
            lblTxt.font = font; lblTxt.text = labelText; lblTxt.fontSize = 12f; lblTxt.fontStyle = FontStyles.Bold; lblTxt.color = ColorLabelText; lblTxt.alignment = TextAlignmentOptions.MidlineLeft;

            GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(row.transform, false);
            RectTransform bgRT = bgObj.GetComponent<RectTransform>();
            bgRT.anchorMin = new Vector2(1f, 0.5f); bgRT.anchorMax = new Vector2(1f, 0.5f); bgRT.pivot = new Vector2(1f, 0.5f);
            bgRT.anchoredPosition = new Vector2(-16f, 0f); bgRT.sizeDelta = new Vector2(56f, 26f);
            Image bgImg = bgObj.GetComponent<Image>(); bgImg.sprite = sprInputField; bgImg.type = Image.Type.Sliced; bgImg.color = new Color(0.04f, 0.08f, 0.14f, 0.95f);

            GameObject hObj = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            hObj.transform.SetParent(bgObj.transform, false);
            RectTransform hRT = hObj.GetComponent<RectTransform>();
            hRT.anchorMin = new Vector2(0.5f, 0.5f); hRT.anchorMax = new Vector2(0.5f, 0.5f); hRT.pivot = new Vector2(0.5f, 0.5f);
            hRT.anchoredPosition = new Vector2(14f, 0f); hRT.sizeDelta = new Vector2(20f, 20f);
            Image hImg = hObj.GetComponent<Image>(); hImg.sprite = sprHandle; hImg.type = Image.Type.Simple; hImg.preserveAspect = true; hImg.color = ColorCyanNeon;

            Toggle t = row.GetComponent<Toggle>();
            t.targetGraphic = bgImg; t.graphic = hImg; t.isOn = true;
            return t;
        }

        private static GameObject CreateInfoCard(Transform parent, string name, string infoText, Sprite sprBg, TMP_FontAsset font, float height = 125f)
        {
            GameObject cardObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            cardObj.transform.SetParent(parent, false);
            cardObj.GetComponent<LayoutElement>().preferredHeight = height;
            Image img = cardObj.GetComponent<Image>(); img.sprite = sprBg; img.type = Image.Type.Sliced; img.color = new Color(0.04f, 0.07f, 0.12f, 0.85f);

            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(cardObj.transform, false);
            RectTransform tr = txtObj.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(16f, 12f); tr.offsetMax = new Vector2(-16f, -12f);
            TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
            tmp.font = font; tmp.text = infoText; tmp.fontSize = 12f; tmp.lineSpacing = 15f; tmp.color = ColorLabelText; tmp.alignment = TextAlignmentOptions.TopLeft;

            return cardObj;
        }

        private static Button CreateSciFiButton(Transform parent, string name, string text, float preferredWidth, 
            Sprite bgSprite, Color textColor, Color tintColor, TMP_FontAsset font)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(UIButtonHoverEffect));
            btnObj.transform.SetParent(parent, false);
            LayoutElement le = btnObj.GetComponent<LayoutElement>();
            le.preferredWidth = preferredWidth;
            le.preferredHeight = 44f;

            Image img = btnObj.GetComponent<Image>(); img.sprite = bgSprite; img.type = Image.Type.Sliced; img.color = tintColor;
            Button btn = btnObj.GetComponent<Button>();

            GameObject textObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObj.transform.SetParent(btnObj.transform, false);
            RectTransform tr = textObj.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.sizeDelta = Vector2.zero;
            TextMeshProUGUI txt = textObj.GetComponent<TextMeshProUGUI>();
            txt.font = font; txt.text = text; txt.fontSize = 12.5f; txt.fontStyle = FontStyles.Bold; txt.characterSpacing = 1.2f; txt.color = textColor; txt.alignment = TextAlignmentOptions.Center;

            return btn;
        }
    }
}
#endif
