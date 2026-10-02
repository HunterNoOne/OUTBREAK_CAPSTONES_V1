using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.Lobby;

namespace OUTBREAK.Editor
{
    /// <summary>
    /// Công cụ Editor tạo Prefab Cài đặt chuẩn theo ngôn ngữ thiết kế Sci-Fi Glassmorphism của game OUTBREAK.
    /// Sử dụng trực tiếp bộ Sprite UI gốc của dự án:
    /// - spr_panel_glass_neon: Khung kính xanh đêm mờ viền Neon Cyan phát quang
    /// - spr_panel_slot_cyan: Thanh / Nút Cyan phát quang
    /// - spr_panel_slot_slate: Hàng tuỳ chỉnh kính mờ
    /// - spr_panel_slot_orange: Nút cảnh báo Thoát Game (Crimson / Orange neon)
    /// - spr_input_field: Rãnh trượt Slider / Toggle
    /// - spr_icon_settings: Icon bánh răng Cyberpunk
    /// Tuyệt đối KHÔNG sinh GameObject UI bằng code lúc chơi game.
    /// </summary>
    public static class SettingsPrefabBuilder
    {
        [MenuItem("OUTBREAK/⚙️ Tạo Prefab Cài Đặt (Modal_Settings)", false, 20)]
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
            TMP_FontAsset fontTitle = LoadFontAsset("Assets/Fonts/SVN-Avo Bold SDF.asset");
            TMP_FontAsset fontBody = LoadFontAsset("Assets/Fonts/SVN-Avo SDF.asset");
            if (fontTitle == null) fontTitle = TMP_Settings.defaultFontAsset;
            if (fontBody == null) fontBody = fontTitle;

            // 2. Tải toàn bộ Sprite UI gốc chất lượng cao của dự án
            Sprite sprPanelGlass = LoadSprite("Assets/Resources/UI/spr_panel_glass_neon.png");
            Sprite sprSlotCyan   = LoadSprite("Assets/Resources/UI/spr_panel_slot_cyan.png");
            Sprite sprSlotSlate  = LoadSprite("Assets/Resources/UI/spr_panel_slot_slate.png");
            Sprite sprSlotOrange = LoadSprite("Assets/Resources/UI/spr_panel_slot_orange.png");
            Sprite sprInputField = LoadSprite("Assets/Resources/UI/spr_input_field.png");
            Sprite sprIconGear   = LoadSprite("Assets/Resources/UI/spr_icon_settings.png");

            // 3. Root Modal_Settings (Phủ toàn Canvas)
            GameObject root = new GameObject("Modal_Settings", typeof(RectTransform));
            RectTransform rootRT = root.GetComponent<RectTransform>();
            rootRT.anchorMin = Vector2.zero;
            rootRT.anchorMax = Vector2.one;
            rootRT.offsetMin = Vector2.zero;
            rootRT.offsetMax = Vector2.zero;

            // 4. Dim Background (Lớp phủ tối điện ảnh đen xanh sâu, raycast block)
            GameObject dim = new GameObject("Dim_Background", typeof(RectTransform), typeof(Image), typeof(Button));
            dim.transform.SetParent(root.transform, false);
            RectTransform dimRT = dim.GetComponent<RectTransform>();
            dimRT.anchorMin = Vector2.zero;
            dimRT.anchorMax = Vector2.one;
            dimRT.offsetMin = Vector2.zero;
            dimRT.offsetMax = Vector2.zero;
            Image dimImg = dim.GetComponent<Image>();
            dimImg.color = new Color(0.015f, 0.04f, 0.075f, 0.78f);
            dimImg.raycastTarget = true;

            // 5. Dialog_Card (Khung kính Sci-Fi Glassmorphism chuẩn đồng bộ với RoomCodeCard & MapSelectionCard)
            GameObject card = new GameObject("Dialog_Card", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            card.transform.SetParent(root.transform, false);
            RectTransform cardRT = card.GetComponent<RectTransform>();
            cardRT.anchorMin = new Vector2(0.5f, 0.5f);
            cardRT.anchorMax = new Vector2(0.5f, 0.5f);
            cardRT.pivot = new Vector2(0.5f, 0.5f);
            cardRT.anchoredPosition = Vector2.zero;
            cardRT.sizeDelta = new Vector2(530f, 465f);

            Image cardImg = card.GetComponent<Image>();
            cardImg.sprite = sprPanelGlass;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = Color.white; // Hiển thị màu gốc của spr_panel_glass_neon (xanh đen mờ + viền neon cyan)
            cardImg.raycastTarget = true;

            CanvasGroup cg = card.GetComponent<CanvasGroup>();
            cg.alpha = 1f;
            cg.interactable = true;
            cg.blocksRaycasts = true;

            // 5.1 Vạch phát quang mảnh trên nóc (Glow Top Line)
            GameObject topGlow = new GameObject("TopGlow", typeof(RectTransform), typeof(Image));
            topGlow.transform.SetParent(card.transform, false);
            RectTransform tgRT = topGlow.GetComponent<RectTransform>();
            tgRT.anchorMin = new Vector2(0.5f, 1f);
            tgRT.anchorMax = new Vector2(0.5f, 1f);
            tgRT.pivot = new Vector2(0.5f, 1f);
            tgRT.anchoredPosition = new Vector2(0f, -3f);
            tgRT.sizeDelta = new Vector2(240f, 2.5f);
            Image tgImg = topGlow.GetComponent<Image>();
            tgImg.sprite = sprSlotCyan;
            tgImg.type = Image.Type.Sliced;
            tgImg.color = new Color(0f, 0.95f, 1f, 0.9f);
            tgImg.raycastTarget = false;

            // 5.2 Header: Icon Bánh Răng + Tag + Tiêu Đề
            // Icon bánh răng bên trái tiêu đề
            if (sprIconGear != null)
            {
                GameObject iconGearObj = new GameObject("Icon_Gear", typeof(RectTransform), typeof(Image));
                iconGearObj.transform.SetParent(card.transform, false);
                RectTransform igRT = iconGearObj.GetComponent<RectTransform>();
                igRT.anchorMin = new Vector2(0f, 1f);
                igRT.anchorMax = new Vector2(0f, 1f);
                igRT.pivot = new Vector2(0f, 1f);
                igRT.anchoredPosition = new Vector2(30f, -28f);
                igRT.sizeDelta = new Vector2(32f, 32f);
                Image igImg = iconGearObj.GetComponent<Image>();
                igImg.sprite = sprIconGear;
                igImg.color = new Color(0f, 0.92f, 1f, 0.95f);
                igImg.raycastTarget = false;
            }

            // Tag Sci-Fi nhỏ
            GameObject tagObj = new GameObject("Txt_Tag", typeof(RectTransform), typeof(TextMeshProUGUI));
            tagObj.transform.SetParent(card.transform, false);
            RectTransform tagRT = tagObj.GetComponent<RectTransform>();
            tagRT.anchorMin = new Vector2(0f, 1f);
            tagRT.anchorMax = new Vector2(0f, 1f);
            tagRT.pivot = new Vector2(0f, 1f);
            tagRT.anchoredPosition = new Vector2(72f, -22f);
            tagRT.sizeDelta = new Vector2(300f, 16f);
            TextMeshProUGUI tagTxt = tagObj.GetComponent<TextMeshProUGUI>();
            tagTxt.font = fontTitle;
            tagTxt.text = "OUTBREAK // CONFIGURATION";
            tagTxt.fontSize = 10.5f;
            tagTxt.fontStyle = FontStyles.Bold;
            tagTxt.characterSpacing = 2.5f;
            tagTxt.color = new Color(0f, 0.88f, 1f, 0.85f);

            // Tiêu đề chính "CÀI ĐẶT HỆ THỐNG"
            GameObject titleObj = new GameObject("Txt_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(card.transform, false);
            RectTransform titleRT = titleObj.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0f, 1f);
            titleRT.anchorMax = new Vector2(0f, 1f);
            titleRT.pivot = new Vector2(0f, 1f);
            titleRT.anchoredPosition = new Vector2(72f, -38f);
            titleRT.sizeDelta = new Vector2(300f, 28f);
            TextMeshProUGUI titleTxt = titleObj.GetComponent<TextMeshProUGUI>();
            titleTxt.font = fontTitle;
            titleTxt.text = "CÀI ĐẶT HỆ THỐNG";
            titleTxt.fontSize = 20;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.color = Color.white;

            // Nút đóng góc phải "Btn_CloseX"
            GameObject closeXObj = new GameObject("Btn_CloseX", typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIButtonHoverEffect));
            closeXObj.transform.SetParent(card.transform, false);
            RectTransform cxRT = closeXObj.GetComponent<RectTransform>();
            cxRT.anchorMin = new Vector2(1f, 1f);
            cxRT.anchorMax = new Vector2(1f, 1f);
            cxRT.pivot = new Vector2(1f, 1f);
            cxRT.anchoredPosition = new Vector2(-22f, -24f);
            cxRT.sizeDelta = new Vector2(32f, 32f);

            Image cxImg = closeXObj.GetComponent<Image>();
            cxImg.sprite = sprSlotSlate;
            cxImg.type = Image.Type.Sliced;
            cxImg.color = new Color(0.2f, 0.35f, 0.48f, 0.9f);

            GameObject xTextObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            xTextObj.transform.SetParent(closeXObj.transform, false);
            RectTransform xtRT = xTextObj.GetComponent<RectTransform>();
            xtRT.anchorMin = Vector2.zero;
            xtRT.anchorMax = Vector2.one;
            xtRT.sizeDelta = Vector2.zero;
            TextMeshProUGUI xtTxt = xTextObj.GetComponent<TextMeshProUGUI>();
            xtTxt.font = fontTitle;
            xtTxt.text = "X";
            xtTxt.fontSize = 15;
            xtTxt.fontStyle = FontStyles.Bold;
            xtTxt.color = new Color(0f, 0.92f, 1f, 0.95f);
            xtTxt.alignment = TextAlignmentOptions.Center;

            // Đường phân cách trên (Header Divider)
            GameObject divTop = new GameObject("Divider_Top", typeof(RectTransform), typeof(Image));
            divTop.transform.SetParent(card.transform, false);
            RectTransform dtRT = divTop.GetComponent<RectTransform>();
            dtRT.anchorMin = new Vector2(0.5f, 1f);
            dtRT.anchorMax = new Vector2(0.5f, 1f);
            dtRT.pivot = new Vector2(0.5f, 1f);
            dtRT.anchoredPosition = new Vector2(0f, -76f);
            dtRT.sizeDelta = new Vector2(470f, 1.5f);
            Image dtImg = divTop.GetComponent<Image>();
            dtImg.sprite = sprSlotCyan;
            dtImg.type = Image.Type.Sliced;
            dtImg.color = new Color(0f, 0.9f, 1f, 0.3f);
            dtImg.raycastTarget = false;

            // 6. Các dòng điều khiển (Sliders & Toggle)
            float startY = -92f;
            float rowSpacing = 56f;

            Slider sMaster = CreateSciFiSliderRow(card.transform, "Slider_MasterVolume", "ÂM LƯỢNG TỔNG", startY, 
                sprSlotSlate, sprInputField, sprSlotCyan, fontTitle);

            Slider sMusic = CreateSciFiSliderRow(card.transform, "Slider_MusicVolume", "NHẠC NỀN (BGM)", startY - rowSpacing, 
                sprSlotSlate, sprInputField, sprSlotCyan, fontTitle);

            Slider sSFX = CreateSciFiSliderRow(card.transform, "Slider_SFXVolume", "HIỆU ỨNG (SFX)", startY - rowSpacing * 2f, 
                sprSlotSlate, sprInputField, sprSlotCyan, fontTitle);

            Toggle tFullscreen = CreateSciFiToggleRow(card.transform, "Toggle_Fullscreen", "CHẾ ĐỘ TOÀN MÀN HÌNH", startY - rowSpacing * 3f, 
                sprSlotSlate, sprInputField, sprSlotCyan, fontTitle);

            // Đường phân cách dưới (Bottom Divider)
            GameObject divBottom = new GameObject("Divider_Bottom", typeof(RectTransform), typeof(Image));
            divBottom.transform.SetParent(card.transform, false);
            RectTransform dbRT = divBottom.GetComponent<RectTransform>();
            dbRT.anchorMin = new Vector2(0.5f, 1f);
            dbRT.anchorMax = new Vector2(0.5f, 1f);
            dbRT.pivot = new Vector2(0.5f, 1f);
            dbRT.anchoredPosition = new Vector2(0f, -342f);
            dbRT.sizeDelta = new Vector2(470f, 1.5f);
            Image dbImg = divBottom.GetComponent<Image>();
            dbImg.sprite = sprSlotCyan;
            dbImg.type = Image.Type.Sliced;
            dbImg.color = new Color(0f, 0.9f, 1f, 0.22f);
            dbImg.raycastTarget = false;

            // 7. Hàng Nút Hành Động Phía Dưới
            float btnY = -368f;
            // Nút TIẾP TỤC (Cyan Neon)
            Button btnCont = CreateSciFiButton(card.transform, "Btn_Continue", "TIẾP TỤC", 
                new Vector2(-118f, btnY), new Vector2(210f, 46f), sprSlotCyan, 
                new Color(0.02f, 0.08f, 0.15f, 1f), Color.white, fontTitle);

            // Nút THOÁT GAME (Crimson Red / Orange Neon)
            Button btnQuit = CreateSciFiButton(card.transform, "Btn_QuitGame", "THOÁT GAME", 
                new Vector2(118f, btnY), new Vector2(210f, 46f), sprSlotOrange, 
                Color.white, new Color(0.92f, 0.24f, 0.24f, 1f), fontTitle);

            // 8. Kết nối Serialized Properties cho LobbySettingsModal
            LobbySettingsModal modal = root.AddComponent<LobbySettingsModal>();
            SerializedObject so = new SerializedObject(modal);
            so.FindProperty("dimBackground").objectReferenceValue = dim;
            so.FindProperty("dialogCard").objectReferenceValue = cardRT;
            so.FindProperty("dialogCanvasGroup").objectReferenceValue = cg;
            so.FindProperty("sliderMasterVolume").objectReferenceValue = sMaster;
            so.FindProperty("txtMasterVolumeValue").objectReferenceValue = sMaster.transform.Find("Txt_Value")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("sliderMusicVolume").objectReferenceValue = sMusic;
            so.FindProperty("txtMusicVolumeValue").objectReferenceValue = sMusic.transform.Find("Txt_Value")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("sliderSFXVolume").objectReferenceValue = sSFX;
            so.FindProperty("txtSFXVolumeValue").objectReferenceValue = sSFX.transform.Find("Txt_Value")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("toggleFullscreen").objectReferenceValue = tFullscreen;
            so.FindProperty("btnContinue").objectReferenceValue = btnCont;
            so.FindProperty("btnQuitGame").objectReferenceValue = btnQuit;
            so.FindProperty("btnClose").objectReferenceValue = btnCont;
            so.FindProperty("btnCloseX").objectReferenceValue = closeXObj.GetComponent<Button>();
            so.ApplyModifiedProperties();

            // 9. Lưu trực tiếp thành Prefab Asset
            root.SetActive(false);
            GameObject prefabAsset = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Debug.Log($"<color=#00FFA3><b>[OUTBREAK] ĐÃ LƯU PREFAB CÀI ĐẶT SCI-FI GLASSMORHPISM:</b> {prefabPath}</color>");

            // 10. Gắn / Cập nhật tức thì vào Canvas trong Scene Dat_Lobby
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
                // Bật active trên Scene để Designer xem trực tiếp và chỉnh tay trong Scene View
                // Khi bấm Play, script LobbySettingsModal.Start() sẽ tự động ẩn nó
                sceneInstance.SetActive(true);
                Undo.RegisterCreatedObjectUndo(sceneInstance, "Attach Modal_Settings Prefab");
                Selection.activeGameObject = sceneInstance;
                EditorGUIUtility.PingObject(sceneInstance);

                LobbyCoordinator coord = canvasObj.GetComponent<LobbyCoordinator>();
                if (coord != null)
                {
                    SerializedObject coordSO = new SerializedObject(coord);
                    coordSO.FindProperty("settingsModal").objectReferenceValue = sceneInstance.GetComponent<LobbySettingsModal>();
                    coordSO.ApplyModifiedProperties();
                }

                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
                Debug.Log("<color=#00FFA3><b>[OUTBREAK] Đã cắm Modal_Settings đồng bộ vào Scene Dat_Lobby thành công!</b></color>");
            }

            Object.DestroyImmediate(root);
        }

        private static Slider CreateSciFiSliderRow(Transform parent, string name, string labelText, float posY, 
            Sprite sprSlotSlate, Sprite sprInputField, Sprite sprSlotCyan, TMP_FontAsset font)
        {
            // Panel hàng kính mờ con (Row Card)
            GameObject row = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Slider));
            row.transform.SetParent(parent, false);
            RectTransform rowRT = row.GetComponent<RectTransform>();
            rowRT.anchorMin = new Vector2(0.5f, 1f);
            rowRT.anchorMax = new Vector2(0.5f, 1f);
            rowRT.pivot = new Vector2(0.5f, 1f);
            rowRT.anchoredPosition = new Vector2(0f, posY);
            rowRT.sizeDelta = new Vector2(470f, 48f);

            Image rowImg = row.GetComponent<Image>();
            rowImg.sprite = sprSlotSlate;
            rowImg.type = Image.Type.Sliced;
            rowImg.color = new Color(0.10f, 0.18f, 0.28f, 0.65f); // Kính mờ xanh đen nhẹ

            // Label tiêu đề hàng bên trái
            GameObject lblObj = new GameObject("Txt_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblObj.transform.SetParent(row.transform, false);
            RectTransform lblRT = lblObj.GetComponent<RectTransform>();
            lblRT.anchorMin = new Vector2(0f, 0.5f);
            lblRT.anchorMax = new Vector2(0f, 0.5f);
            lblRT.pivot = new Vector2(0f, 0.5f);
            lblRT.anchoredPosition = new Vector2(18f, 0f);
            lblRT.sizeDelta = new Vector2(175f, 32f);
            TextMeshProUGUI lblTxt = lblObj.GetComponent<TextMeshProUGUI>();
            lblTxt.font = font;
            lblTxt.text = labelText;
            lblTxt.fontSize = 12.5f;
            lblTxt.fontStyle = FontStyles.Bold;
            lblTxt.color = new Color(0.85f, 0.94f, 1f, 1f); // Trắng băng rõ nét trên nền kính tối
            lblTxt.alignment = TextAlignmentOptions.MidlineLeft;

            // Rãnh Slider
            GameObject trackObj = new GameObject("SliderTrack", typeof(RectTransform));
            trackObj.transform.SetParent(row.transform, false);
            RectTransform trkRT = trackObj.GetComponent<RectTransform>();
            trkRT.anchorMin = new Vector2(0.5f, 0.5f);
            trkRT.anchorMax = new Vector2(0.5f, 0.5f);
            trkRT.pivot = new Vector2(0.5f, 0.5f);
            trkRT.anchoredPosition = new Vector2(68f, 0f);
            trkRT.sizeDelta = new Vector2(180f, 18f);

            // Nền rãnh (Background bar)
            GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(trackObj.transform, false);
            RectTransform bgRT = bgObj.GetComponent<RectTransform>();
            bgRT.anchorMin = new Vector2(0f, 0.25f);
            bgRT.anchorMax = new Vector2(1f, 0.75f);
            bgRT.offsetMin = Vector2.zero;
            bgRT.offsetMax = Vector2.zero;
            Image bgImg = bgObj.GetComponent<Image>();
            bgImg.sprite = sprInputField;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = new Color(0.03f, 0.08f, 0.14f, 0.95f);

            // Fill Area
            GameObject faObj = new GameObject("Fill Area", typeof(RectTransform));
            faObj.transform.SetParent(trackObj.transform, false);
            RectTransform faRT = faObj.GetComponent<RectTransform>();
            faRT.anchorMin = new Vector2(0f, 0.25f);
            faRT.anchorMax = new Vector2(1f, 0.75f);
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
            fillImg.color = new Color(0f, 0.92f, 1f, 1f); // Neon Cyan phát sáng

            // Handle Slide Area
            GameObject hsaObj = new GameObject("Handle Slide Area", typeof(RectTransform));
            hsaObj.transform.SetParent(trackObj.transform, false);
            RectTransform hsaRT = hsaObj.GetComponent<RectTransform>();
            hsaRT.anchorMin = Vector2.zero;
            hsaRT.anchorMax = Vector2.one;
            hsaRT.offsetMin = new Vector2(-6f, 0f);
            hsaRT.offsetMax = new Vector2(6f, 0f);

            GameObject hObj = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            hObj.transform.SetParent(hsaObj.transform, false);
            RectTransform hRT = hObj.GetComponent<RectTransform>();
            hRT.sizeDelta = new Vector2(18f, 22f);
            Image hImg = hObj.GetComponent<Image>();
            hImg.sprite = sprSlotCyan;
            hImg.type = Image.Type.Sliced;
            hImg.color = Color.white;

            // Slider Component
            Slider slider = row.GetComponent<Slider>();
            slider.targetGraphic = hImg;
            slider.fillRect = fillRT;
            slider.handleRect = hRT;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            // Text phần trăm bên phải ("100%")
            GameObject valObj = new GameObject("Txt_Value", typeof(RectTransform), typeof(TextMeshProUGUI));
            valObj.transform.SetParent(row.transform, false);
            RectTransform valRT = valObj.GetComponent<RectTransform>();
            valRT.anchorMin = new Vector2(1f, 0.5f);
            valRT.anchorMax = new Vector2(1f, 0.5f);
            valRT.pivot = new Vector2(1f, 0.5f);
            valRT.anchoredPosition = new Vector2(-16f, 0f);
            valRT.sizeDelta = new Vector2(50f, 30f);
            TextMeshProUGUI valTxt = valObj.GetComponent<TextMeshProUGUI>();
            valTxt.font = font;
            valTxt.text = "100%";
            valTxt.fontSize = 13;
            valTxt.fontStyle = FontStyles.Bold;
            valTxt.color = new Color(0f, 0.92f, 1f, 1f); // Neon Cyan
            valTxt.alignment = TextAlignmentOptions.MidlineRight;

            return slider;
        }

        private static Toggle CreateSciFiToggleRow(Transform parent, string name, string labelText, float posY, 
            Sprite sprSlotSlate, Sprite sprInputField, Sprite sprSlotCyan, TMP_FontAsset font)
        {
            GameObject row = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Toggle));
            row.transform.SetParent(parent, false);
            RectTransform rowRT = row.GetComponent<RectTransform>();
            rowRT.anchorMin = new Vector2(0.5f, 1f);
            rowRT.anchorMax = new Vector2(0.5f, 1f);
            rowRT.pivot = new Vector2(0.5f, 1f);
            rowRT.anchoredPosition = new Vector2(0f, posY);
            rowRT.sizeDelta = new Vector2(470f, 48f);

            Image rowImg = row.GetComponent<Image>();
            rowImg.sprite = sprSlotSlate;
            rowImg.type = Image.Type.Sliced;
            rowImg.color = new Color(0.10f, 0.18f, 0.28f, 0.65f);

            // Label bên trái
            GameObject lblObj = new GameObject("Txt_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblObj.transform.SetParent(row.transform, false);
            RectTransform lblRT = lblObj.GetComponent<RectTransform>();
            lblRT.anchorMin = new Vector2(0f, 0.5f);
            lblRT.anchorMax = new Vector2(0f, 0.5f);
            lblRT.pivot = new Vector2(0f, 0.5f);
            lblRT.anchoredPosition = new Vector2(18f, 0f);
            lblRT.sizeDelta = new Vector2(250f, 32f);
            TextMeshProUGUI lblTxt = lblObj.GetComponent<TextMeshProUGUI>();
            lblTxt.font = font;
            lblTxt.text = labelText;
            lblTxt.fontSize = 12.5f;
            lblTxt.fontStyle = FontStyles.Bold;
            lblTxt.color = new Color(0.85f, 0.94f, 1f, 1f);
            lblTxt.alignment = TextAlignmentOptions.MidlineLeft;

            // Rãnh Switch nền
            GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(row.transform, false);
            RectTransform bgRT = bgObj.GetComponent<RectTransform>();
            bgRT.anchorMin = new Vector2(1f, 0.5f);
            bgRT.anchorMax = new Vector2(1f, 0.5f);
            bgRT.pivot = new Vector2(1f, 0.5f);
            bgRT.anchoredPosition = new Vector2(-16f, 0f);
            bgRT.sizeDelta = new Vector2(62f, 26f);
            Image bgImg = bgObj.GetComponent<Image>();
            bgImg.sprite = sprInputField;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = new Color(0.04f, 0.16f, 0.25f, 0.95f);

            // Nút gạt Switch Handle
            GameObject hObj = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            hObj.transform.SetParent(bgObj.transform, false);
            RectTransform hRT = hObj.GetComponent<RectTransform>();
            hRT.anchorMin = new Vector2(0.5f, 0.5f);
            hRT.anchorMax = new Vector2(0.5f, 0.5f);
            hRT.pivot = new Vector2(0.5f, 0.5f);
            hRT.anchoredPosition = new Vector2(16f, 0f);
            hRT.sizeDelta = new Vector2(24f, 20f);
            Image hImg = hObj.GetComponent<Image>();
            hImg.sprite = sprSlotCyan;
            hImg.type = Image.Type.Sliced;
            hImg.color = new Color(0f, 0.92f, 1f, 1f);

            Toggle t = row.GetComponent<Toggle>();
            t.targetGraphic = bgImg;
            t.graphic = hImg;
            t.isOn = true;

            return t;
        }

        private static Button CreateSciFiButton(Transform parent, string name, string text, Vector2 pos, Vector2 size, 
            Sprite bgSprite, Color textColor, Color tintColor, TMP_FontAsset font)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIButtonHoverEffect));
            btnObj.transform.SetParent(parent, false);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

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
            tmp.fontSize = 15;
            tmp.fontStyle = FontStyles.Bold;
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
    }
}
