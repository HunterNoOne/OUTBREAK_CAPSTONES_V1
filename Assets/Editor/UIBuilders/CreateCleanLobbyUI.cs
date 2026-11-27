using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.Lobby;

namespace OUTBREAK.Editor
{
    public static class CreateCleanLobbyUI
    {
        // [MenuItem("Outbreak/UI Builders/Create Clean Lobby UI", false, 2)]
        // [MenuItem("Outbreak/UI Builders/Create Clean Lobby UI (Tools)", false, 1)]
        public static void BuildLobbyUI()
        {
            // ─────────────────────────────────────────────────────────────────
            // 0. KIỂM TRA SCENE & DỌN DẸP SẠCH CÁC PHẦN TỬ CŨ / RÁC
            //    TUYỆT ĐỐI KHÔNG XÓA HAY CAN THIỆP VÀO CONTROLLER / MANAGER GỐC
            // ─────────────────────────────────────────────────────────────────
            var activeScene = EditorSceneManager.GetActiveScene();
            if (!activeScene.name.ToLower().Contains("lobby"))
            {
                bool openTarget = EditorUtility.DisplayDialog(
                    "Nhắc nhở Scene",
                    $"Bạn đang mở scene '{activeScene.name}', không phải scene 'Dat_Lobby'!\n\nBạn có muốn tự động mở scene 'Dat_Lobby.unity' để dựng không?",
                    "Mở Dat_Lobby và Dựng", "Vẫn dựng ở scene này"
                );

                if (openTarget)
                {
                    string targetPath = "Assets/Scenes/Dat/Dat_Lobby.unity";
                    if (File.Exists(targetPath))
                    {
                        activeScene = EditorSceneManager.OpenScene(targetPath);
                    }
                }
            }

            // Xóa sạch tất cả các bản [NEW]_Canvas_Lobby cũ (kể cả bản sao lưu hoặc trùng lặp)
            var allObjects = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            foreach (var go in allObjects)
            {
                if (go != null && (go.name == "[NEW]_Canvas_Lobby" || go.name.StartsWith("[NEW]_Canvas_Lobby")))
                {
                    Undo.DestroyObjectImmediate(go);
                }
            }

            // Đảm bảo RoomPanel của Canvas cũ ẩn đi để không đè/lồng vào UI mới
            GameObject oldCanvas = GameObject.Find("Canvas");
            if (oldCanvas != null)
            {
                Transform oldRoomPanel = oldCanvas.transform.Find("RoomPanel");
                if (oldRoomPanel != null && oldRoomPanel.gameObject.activeSelf)
                {
                    Undo.RecordObject(oldRoomPanel.gameObject, "Deactivate old RoomPanel");
                    oldRoomPanel.gameObject.SetActive(false);
                }
            }

            // ─────────────────────────────────────────────────────────────────
            // 1. TẢI HOẶC TỰ ĐỘNG TẠO FONT ASSET TIẾNG VIỆT CHUẨN (SVN-Avo)
            //    Hỗ trợ đầy đủ dấu tiếng Việt: CHỌN BẢN ĐỒ, ĐỘI HÌNH ĐẶC NHIỆM, SẴN SÀNG
            // ─────────────────────────────────────────────────────────────────
            TMP_FontAsset fontHeader = GetOrCreateAvoFontAsset("SVN-Avo bold.ttf", "SVN-Avo_Bold_SDF");
            TMP_FontAsset fontBody   = GetOrCreateAvoFontAsset("SVN-Avo.ttf", "SVN-Avo Regular SDF");

            // Đính kèm Nunito làm fallback để đảm bảo 100% không bao giờ thiếu ký tự tiếng Việt
            TMP_FontAsset nunitoFallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Nunito-VariableFont_wght SDF.asset");
            if (nunitoFallback != null)
            {
                if (fontHeader != null && fontHeader != nunitoFallback && !fontHeader.fallbackFontAssetTable.Contains(nunitoFallback))
                {
                    fontHeader.fallbackFontAssetTable.Add(nunitoFallback);
                }
                if (fontBody != null && fontBody != nunitoFallback && !fontBody.fallbackFontAssetTable.Contains(nunitoFallback))
                {
                    fontBody.fallbackFontAssetTable.Add(nunitoFallback);
                }
            }

            // ─────────────────────────────────────────────────────────────────
            // 2. CANVAS ROOT [NEW]_Canvas_Lobby (1920x1080 FULL HD PC)
            // ─────────────────────────────────────────────────────────────────
            GameObject canvasObj = new GameObject("[NEW]_Canvas_Lobby", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(canvasObj, "Create [NEW]_Canvas_Lobby");

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20; // Luôn hiển thị trên cùng, không bị UI cũ che

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // ─────────────────────────────────────────────────────────────────
            // 3. BACKGROUND (Tối hóa để làm nổi bật toàn bộ UI tương tác thật)
            // ─────────────────────────────────────────────────────────────────
            GameObject bgObj = new GameObject("Background_Image", typeof(RectTransform));
            bgObj.transform.SetParent(canvasObj.transform, false);
            bgObj.transform.SetSiblingIndex(0);

            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.sprite = LoadSprite("UI/Lobby_Backdrop") 
                        ?? LoadSprite("UI/spr_bg_lobby") 
                        ?? LoadConceptSprite();
            bgImg.type = Image.Type.Simple;
            bgImg.preserveAspect = false;
            bgImg.color = new Color(0.55f, 0.60f, 0.68f, 1f); 
            bgImg.raycastTarget = false;

            // Lớp phủ mờ công nghệ (Dark Sci-Fi Overlay)
            GameObject overlayObj = new GameObject("Dark_Overlay", typeof(RectTransform));
            overlayObj.transform.SetParent(canvasObj.transform, false);
            overlayObj.transform.SetSiblingIndex(1);
            RectTransform ovRect = overlayObj.GetComponent<RectTransform>();
            ovRect.anchorMin = Vector2.zero;
            ovRect.anchorMax = Vector2.one;
            ovRect.offsetMin = Vector2.zero;
            ovRect.offsetMax = Vector2.zero;
            Image ovImg = overlayObj.AddComponent<Image>();
            ovImg.color = new Color(0.02f, 0.05f, 0.09f, 0.55f);
            ovImg.raycastTarget = false;

            // ─────────────────────────────────────────────────────────────────
            // 4. KHUNG PHÒNG CHỜ (Panel_Room) - Chứa toàn bộ UI khi đã vào phòng
            // ─────────────────────────────────────────────────────────────────
            GameObject roomPanelObj = new GameObject("Panel_Room", typeof(RectTransform));
            roomPanelObj.transform.SetParent(canvasObj.transform, false);
            roomPanelObj.transform.SetSiblingIndex(2);
            RectTransform roomRect = roomPanelObj.GetComponent<RectTransform>();
            roomRect.anchorMin = Vector2.zero;
            roomRect.anchorMax = Vector2.one;
            roomRect.offsetMin = Vector2.zero;
            roomRect.offsetMax = Vector2.zero;

            // TOP BAR HEADER (Title, Tiền tệ, Cài đặt, Rời phòng)
            BuildTopBar(roomPanelObj.transform, fontHeader, fontBody);

            // CỤM AREA_ROOMCODE (Mã phòng + Nút Copy tương tác thật)
            BuildRoomCodeArea(roomPanelObj.transform, fontHeader, fontBody);

            // CỤM PANEL_ROOMACTIONS (Tạo phòng & Vào phòng trực tiếp)
            BuildRoomActionsPanel(roomPanelObj.transform, fontHeader, fontBody);

            // CỤM PANEL_MAPSELECTION (2 Nút chọn Bản đồ, không lặp text)
            BuildMapSelectionPanel(roomPanelObj.transform, fontHeader, fontBody);

            // CỤM BTN_READY (Nút SẴN SÀNG xanh lá có hiệu ứng breathing pulse)
            BuildReadyButton(roomPanelObj.transform, fontHeader);

            // CỤM PANEL_PLAYERLIST (Width=380, Height=480, VerticalLayoutGroup)
            BuildPlayerListPanel(roomPanelObj.transform, fontHeader, fontBody);

            // ─────────────────────────────────────────────────────────────────
            // 5. POPUP TẠO / VÀO PHÒNG (Panel_MenuModal) - Sci-Fi Glassmorphism (Dự phòng)
            // ─────────────────────────────────────────────────────────────────
            BuildMenuModal(canvasObj.transform, fontHeader, fontBody);

            // ─────────────────────────────────────────────────────────────────
            // 5b. POPUP CÀI ĐẶT (Modal_Settings) - Sci-Fi Glassmorphism
            // ─────────────────────────────────────────────────────────────────
            BuildSettingsModal(canvasObj.transform, fontHeader, fontBody);

            // Mặc định hiển thị Panel_Room trực tiếp để người chơi thao tác
            roomPanelObj.SetActive(true);
            Transform menuModalTrans = canvasObj.transform.Find("Panel_MenuModal");
            if (menuModalTrans != null) menuModalTrans.gameObject.SetActive(false);

            // ─────────────────────────────────────────────────────────────────
            // 6. ĐỒNG BỘ TOÀN BỘ FONT TRÊN CANVAS VỀ SVN-AVO ĐỂ KHÔNG BỊ LỖI DẤU
            // ─────────────────────────────────────────────────────────────────
            ApplyVietnameseFontsToAllTexts(canvasObj, fontHeader, fontBody);

            // ─────────────────────────────────────────────────────────────────
            // 7. BỔ SUNG TRÌNH ĐIỀU PHỐI TỔNG THỂ & CẮM DÂY LOGIC MẠNG
            // ─────────────────────────────────────────────────────────────────
            canvasObj.AddComponent<LobbyUIInteractivePresenter>();
            // WireLobbyLogicEditor.WireLogic();

            // ─────────────────────────────────────────────────────────────────
            // 8. HOÀN TẤT & ĐÁNH DẤU SCENE DIRTY
            // ─────────────────────────────────────────────────────────────────
            Selection.activeGameObject = canvasObj;
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Debug.Log("<color=#00FFA3><b>[OUTBREAK] ĐÃ CẬP NHẬT THÀNH CÔNG UI LOBBY INTERACTIVE:</b>\n" +
                      " • Panel_MenuModal: Popup kính mờ Sci-Fi tạo phòng & vào phòng.\n" +
                      " • Panel_Room: Khung phòng chờ chiến đấu đầy đủ tính năng.\n" +
                      " • Btn_ExitRoom: Nút rời phòng quay về sảnh Menu.\n" +
                      " • Nút Test Cục Bộ: Cho phép test visual phòng ngay lập tức.\n" +
                      "Toàn bộ Network Controller cũ được bảo toàn 100%.</color>");
        }

        // [MenuItem("Outbreak/UI Builders/Clean Map 1 Thumbnail", false, 15)]
        // [MenuItem("Outbreak/UI Builders/Clean Map 1 Thumbnail (Tools)", false, 15)]
        public static void CleanMap1Thumbnail()
        {
            string srcPath = "Assets/Resources/UI/spr_map1_thumb.png";
            string cleanPath = "Assets/Resources/UI/Map1_Thumbnail_Clean.png";

            if (!File.Exists(srcPath))
            {
                Debug.LogError($"[CleanMap1] Không tìm thấy file: {srcPath}");
                return;
            }

            byte[] fileData = File.ReadAllBytes(srcPath);
            Texture2D srcTex = new Texture2D(2, 2);
            srcTex.LoadImage(fileData);

            int cropTop = 8;
            int cropBottom = 5;
            int cropLeft = 7;
            int cropRight = 7;

            int newWidth = srcTex.width - cropLeft - cropRight;
            int newHeight = srcTex.height - cropTop - cropBottom;

            if (newWidth <= 0 || newHeight <= 0)
            {
                Debug.LogError("[CleanMap1] Kích thước sau crop không hợp lệ!");
                return;
            }

            Color[] pixels = srcTex.GetPixels(cropLeft, cropBottom, newWidth, newHeight);
            Texture2D cleanTex = new Texture2D(newWidth, newHeight, TextureFormat.RGBA32, false);
            cleanTex.SetPixels(pixels);
            cleanTex.Apply();

            byte[] cleanPng = cleanTex.EncodeToPNG();
            File.WriteAllBytes(cleanPath, cleanPng);
            File.WriteAllBytes(srcPath, cleanPng);

            AssetDatabase.ImportAsset(cleanPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(srcPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.Refresh();

            Sprite cleanSprite = AssetDatabase.LoadAssetAtPath<Sprite>(cleanPath) ?? AssetDatabase.LoadAssetAtPath<Sprite>(srcPath);
            if (cleanSprite != null)
            {
                GameObject map1Btn = GameObject.Find("Btn_Map_ResearchLab");
                if (map1Btn != null)
                {
                    Transform thumbT = map1Btn.transform.Find("Image_Thumbnail");
                    if (thumbT != null)
                    {
                        Image thumbImg = thumbT.GetComponent<Image>();
                        if (thumbImg != null)
                        {
                            Undo.RecordObject(thumbImg, "Update Clean Map 1 Thumbnail");
                            thumbImg.sprite = cleanSprite;
                            thumbImg.color = Color.white;
                            EditorUtility.SetDirty(thumbImg);
                            Debug.Log("<color=#00FFA3>[CleanMap1] Đã gán thành công sprite sạch vào Image_Thumbnail của Map 1 trên Scene!</color>");
                        }
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("<color=#00FFA3>[CleanMap1] Đã cạo sạch viền vàng của Map 1 thành công!</color>");
        }

        // ─────────────────────────────────────────────────────────────────────
        // PHẦN DỰNG CÁC CỤM GIAO DIỆN CON
        // ─────────────────────────────────────────────────────────────────────

        private static void BuildTopBar(Transform parent, TMP_FontAsset fontTitle, TMP_FontAsset fontBody)
        {
            GameObject topBar = new GameObject("Header_TopBar", typeof(RectTransform));
            topBar.transform.SetParent(parent, false);
            RectTransform rect = topBar.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, 0f);
            rect.sizeDelta = new Vector2(0f, 90f);

            // Nút Rời phòng "◀ RỜI PHÒNG"
            GameObject exitBtnObj = new GameObject("Btn_ExitRoom", typeof(RectTransform));
            exitBtnObj.transform.SetParent(topBar.transform, false);
            RectTransform ebRect = exitBtnObj.GetComponent<RectTransform>();
            ebRect.anchorMin = new Vector2(0f, 0.5f);
            ebRect.anchorMax = new Vector2(0f, 0.5f);
            ebRect.pivot = new Vector2(0f, 0.5f);
            ebRect.anchoredPosition = new Vector2(50f, 0f);
            ebRect.sizeDelta = new Vector2(135f, 42f);

            Image ebImg = exitBtnObj.AddComponent<Image>();
            ebImg.sprite = CreateRoundedBoxSprite(64, 12, new Color(0.35f, 0.08f, 0.12f, 0.85f), new Color(0.95f, 0.35f, 0.4f, 0.8f), 1.5f);
            ebImg.type = Image.Type.Sliced;

            Button ebBtn = exitBtnObj.AddComponent<Button>();
            ColorBlock ecb = ebBtn.colors;
            ecb.normalColor = Color.white;
            ecb.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            ecb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            ecb.selectedColor = Color.white;
            ebBtn.colors = ecb;
            exitBtnObj.AddComponent<UIButtonHoverEffect>();

            GameObject ebTxtObj = new GameObject("Txt_Exit", typeof(RectTransform));
            ebTxtObj.transform.SetParent(exitBtnObj.transform, false);
            RectTransform ebtRect = ebTxtObj.GetComponent<RectTransform>();
            ebtRect.anchorMin = Vector2.zero;
            ebtRect.anchorMax = Vector2.one;
            ebtRect.offsetMin = Vector2.zero;
            ebtRect.offsetMax = Vector2.zero;
            TextMeshProUGUI ebTxt = ebTxtObj.AddComponent<TextMeshProUGUI>();
            if (fontBody != null) ebTxt.font = fontBody;
            ebTxt.text = "◀ EXIT ROOM";
            ebTxt.fontSize = 13;
            ebTxt.fontStyle = FontStyles.Bold;
            ebTxt.color = new Color(0.99f, 0.75f, 0.75f, 1f);
            ebTxt.alignment = TextAlignmentOptions.Center;

            // Tiêu đề "MULTIPLAYER LOBBY"
            GameObject titleObj = new GameObject("Txt_LobbyTitle", typeof(RectTransform));
            titleObj.transform.SetParent(topBar.transform, false);
            RectTransform tRect = titleObj.GetComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0f, 0.5f);
            tRect.anchorMax = new Vector2(0f, 0.5f);
            tRect.pivot = new Vector2(0f, 0.5f);
            tRect.anchoredPosition = new Vector2(205f, 0f);
            tRect.sizeDelta = new Vector2(400f, 60f);

            TextMeshProUGUI titleTxt = titleObj.AddComponent<TextMeshProUGUI>();
            if (fontTitle != null) titleTxt.font = fontTitle;
            titleTxt.text = "MULTIPLAYER LOBBY";
            titleTxt.fontSize = 30;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.color = new Color(0.96f, 0.98f, 1f, 1f);
            titleTxt.alignment = TextAlignmentOptions.MidlineLeft;
            titleTxt.textWrappingMode = TextWrappingModes.NoWrap;

            // Cụm trạng thái bên phải (Coins, Skills, Settings)
            GameObject rightGroup = new GameObject("RightStatusGroup", typeof(RectTransform));
            rightGroup.transform.SetParent(topBar.transform, false);
            RectTransform rgRect = rightGroup.GetComponent<RectTransform>();
            rgRect.anchorMin = new Vector2(1f, 0.5f);
            rgRect.anchorMax = new Vector2(1f, 0.5f);
            rgRect.pivot = new Vector2(1f, 0.5f);
            rgRect.anchoredPosition = new Vector2(-60f, 0f);
            rgRect.sizeDelta = new Vector2(400f, 60f);

            // Badge Vàng Coin
            CreateCurrencyBadge(rightGroup.transform, "Badge_Coin", "3,750", LoadSprite("UI/spr_icon_coin"), new Vector2(-220f, 0f), fontBody);
            // Badge Kỹ năng
            CreateCurrencyBadge(rightGroup.transform, "Badge_Skill", "3 SKILL", LoadSprite("UI/spr_icon_skill"), new Vector2(-90f, 0f), fontBody);

            // Nút Cài đặt
            GameObject setBtnObj = new GameObject("Btn_Settings", typeof(RectTransform));
            setBtnObj.transform.SetParent(rightGroup.transform, false);
            RectTransform sRect = setBtnObj.GetComponent<RectTransform>();
            sRect.anchorMin = new Vector2(1f, 0.5f);
            sRect.anchorMax = new Vector2(1f, 0.5f);
            sRect.pivot = new Vector2(1f, 0.5f);
            sRect.anchoredPosition = new Vector2(0f, 0f);
            sRect.sizeDelta = new Vector2(48f, 48f);

            Image sImg = setBtnObj.AddComponent<Image>();
            sImg.sprite = CreateRoundedBoxSprite(64, 14, new Color(0.07f, 0.35f, 0.55f, 0.9f), new Color(0.2f, 0.75f, 0.95f, 1f), 2f);
            sImg.type = Image.Type.Sliced;

            Button sBtn = setBtnObj.AddComponent<Button>();
            ColorBlock scb = sBtn.colors;
            scb.normalColor = Color.white;
            scb.highlightedColor = new Color(1.3f, 1.3f, 1.3f, 1f);
            scb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            scb.selectedColor = Color.white;
            sBtn.colors = scb;

            // Hiệu ứng hover micro-interaction
            setBtnObj.AddComponent<UIButtonHoverEffect>();

            // Icon bánh răng
            GameObject sIconObj = new GameObject("Icon", typeof(RectTransform));
            sIconObj.transform.SetParent(setBtnObj.transform, false);
            RectTransform siRect = sIconObj.GetComponent<RectTransform>();
            siRect.anchorMin = Vector2.zero;
            siRect.anchorMax = Vector2.one;
            siRect.offsetMin = new Vector2(10f, 10f);
            siRect.offsetMax = new Vector2(-10f, -10f);
            Image siImg = sIconObj.AddComponent<Image>();
            siImg.sprite = LoadSprite("UI/spr_icon_settings");
            siImg.preserveAspect = true;
            siImg.color = Color.white;
            siImg.raycastTarget = false;
        }

        private static void CreateCurrencyBadge(Transform parent, string name, string text, Sprite icon, Vector2 pos, TMP_FontAsset font)
        {
            GameObject badge = new GameObject(name, typeof(RectTransform));
            badge.transform.SetParent(parent, false);
            RectTransform rect = badge.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(120f, 40f);

            Image bg = badge.AddComponent<Image>();
            bg.sprite = CreateRoundedBoxSprite(64, 18, new Color(0.04f, 0.10f, 0.16f, 0.85f), new Color(0.18f, 0.75f, 0.85f, 0.7f), 1.5f);
            bg.type = Image.Type.Sliced;

            if (icon != null)
            {
                GameObject icObj = new GameObject("Icon", typeof(RectTransform));
                icObj.transform.SetParent(badge.transform, false);
                RectTransform icRect = icObj.GetComponent<RectTransform>();
                icRect.anchorMin = new Vector2(0f, 0.5f);
                icRect.anchorMax = new Vector2(0f, 0.5f);
                icRect.pivot = new Vector2(0f, 0.5f);
                icRect.anchoredPosition = new Vector2(8f, 0f);
                icRect.sizeDelta = new Vector2(24f, 24f);

                Image icImg = icObj.AddComponent<Image>();
                icImg.sprite = icon;
                icImg.preserveAspect = true;
            }

            GameObject txtObj = new GameObject("Text", typeof(RectTransform));
            txtObj.transform.SetParent(badge.transform, false);
            RectTransform tRect = txtObj.GetComponent<RectTransform>();
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = new Vector2(36f, 0f);
            tRect.offsetMax = new Vector2(-10f, 0f);

            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 15;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private static void BuildRoomCodeArea(Transform parent, TMP_FontAsset fontTitle, TMP_FontAsset fontBody)
        {
            GameObject area = new GameObject("Area_RoomCode", typeof(RectTransform));
            area.transform.SetParent(parent, false);
            RectTransform rect = area.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(60f, -95f);
            rect.sizeDelta = new Vector2(360f, 42f);

            // Nền kính mờ xanh đen #071520 (Alpha = 0.85), viền neon cyan mỏng #00E5FF (Alpha = 0.40) bo góc 16px
            Image bg = area.AddComponent<Image>();
            bg.sprite = CreateRoundedBoxSprite(64, 16, new Color(0.027f, 0.082f, 0.125f, 0.85f), new Color(0.0f, 0.90f, 1.0f, 0.40f), 1.2f);
            bg.type = Image.Type.Sliced;

            // Text Mã phòng
            GameObject txtObj = new GameObject("Txt_RoomCode", typeof(RectTransform));
            txtObj.transform.SetParent(area.transform, false);
            RectTransform tRect = txtObj.GetComponent<RectTransform>();
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = new Vector2(16f, 0f);
            tRect.offsetMax = new Vector2(-55f, 0f);

            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            if (fontTitle != null) tmp.font = fontTitle;
            tmp.text = "ROOM CODE: OUT-2026";
            tmp.fontSize = 16;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = new Color(0.0f, 0.96f, 1.0f, 1.0f); // Cyan neon
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;

            // Feedback Toast Badge "ĐÃ SAO CHÉP!"
            GameObject fbObj = new GameObject("Txt_CopyFeedback", typeof(RectTransform));
            fbObj.transform.SetParent(area.transform, false);
            RectTransform fbRect = fbObj.GetComponent<RectTransform>();
            fbRect.anchorMin = new Vector2(1f, 0f);
            fbRect.anchorMax = new Vector2(1f, 0f);
            fbRect.pivot = new Vector2(1f, 1f);
            fbRect.anchoredPosition = new Vector2(0f, -6f);
            fbRect.sizeDelta = new Vector2(120f, 24f);

            Image fbBg = fbObj.AddComponent<Image>();
            fbBg.sprite = CreateRoundedBoxSprite(32, 8, new Color(0.06f, 0.45f, 0.35f, 0.95f), new Color(0.13f, 0.95f, 0.55f, 0.9f), 1.2f);
            fbBg.type = Image.Type.Sliced;
            fbBg.raycastTarget = false;

            GameObject fbTxtObj = new GameObject("Text", typeof(RectTransform));
            fbTxtObj.transform.SetParent(fbObj.transform, false);
            RectTransform fbtRect = fbTxtObj.GetComponent<RectTransform>();
            fbtRect.anchorMin = Vector2.zero;
            fbtRect.anchorMax = Vector2.one;
            fbtRect.offsetMin = Vector2.zero;
            fbtRect.offsetMax = Vector2.zero;

            TextMeshProUGUI fbTmp = fbTxtObj.AddComponent<TextMeshProUGUI>();
            if (fontTitle != null) fbTmp.font = fontTitle;
            fbTmp.text = "COPIED!";
            fbTmp.fontSize = 11;
            fbTmp.fontStyle = FontStyles.Bold;
            fbTmp.color = Color.white;
            fbTmp.alignment = TextAlignmentOptions.Center;
            fbTmp.textWrappingMode = TextWrappingModes.NoWrap;
            fbObj.SetActive(false);

            // Nút Copy mã phòng
            GameObject copyBtnObj = new GameObject("Btn_CopyRoomCode", typeof(RectTransform));
            copyBtnObj.transform.SetParent(area.transform, false);
            RectTransform cRect = copyBtnObj.GetComponent<RectTransform>();
            cRect.anchorMin = new Vector2(1f, 0.5f);
            cRect.anchorMax = new Vector2(1f, 0.5f);
            cRect.pivot = new Vector2(1f, 0.5f);
            cRect.anchoredPosition = new Vector2(-8f, 0f);
            cRect.sizeDelta = new Vector2(32f, 32f);

            Image copyImg = copyBtnObj.AddComponent<Image>();
            copyImg.sprite = LoadSprite("UI/spr_icon_copy");
            copyImg.preserveAspect = true;
            copyImg.color = new Color(0.7f, 0.9f, 1f, 1f);

            Button copyBtn = copyBtnObj.AddComponent<Button>();
            ColorBlock cb = copyBtn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.3f, 1.3f, 1.3f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            cb.selectedColor = Color.white;
            copyBtn.colors = cb;

            copyBtnObj.AddComponent<UIButtonHoverEffect>();

            // Gắn component xử lý sao chép thật và flash feedback
            CopyRoomCodeButton copyComp = copyBtnObj.AddComponent<CopyRoomCodeButton>();
            copyComp.Setup(copyBtn, copyImg, tmp, fbTmp);
        }

        private static void BuildRoomActionsPanel(Transform parent, TMP_FontAsset fontTitle, TMP_FontAsset fontBody)
        {
            GameObject actionsObj = new GameObject("Panel_RoomActions", typeof(RectTransform));
            actionsObj.transform.SetParent(parent, false);
            RectTransform rect = actionsObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(60f, -95f);
            rect.sizeDelta = new Vector2(360f, 42f);

            // Nền: Kính mờ xanh đen #071520 (Alpha = 0.85), viền neon cyan mỏng #00E5FF (Alpha = 0.40), bo góc 16px
            Image bg = actionsObj.AddComponent<Image>();
            bg.sprite = CreateRoundedBoxSprite(64, 16, new Color(0.027f, 0.082f, 0.125f, 0.85f), new Color(0.0f, 0.90f, 1.0f, 0.40f), 1.2f);
            bg.type = Image.Type.Sliced;

            // 1. Btn_CreateRoom: Dạng viên thuốc nhỏ bên trái, nền xanh ngọc neon / xanh lá (cùng tone nút BẮT ĐẦU TRẬN), chữ trắng in hoa đậm: "TẠO PHÒNG"
            GameObject createBtnObj = new GameObject("Btn_CreateRoom", typeof(RectTransform));
            createBtnObj.transform.SetParent(actionsObj.transform, false);
            RectTransform cbRect = createBtnObj.GetComponent<RectTransform>();
            cbRect.anchorMin = new Vector2(0f, 0.5f);
            cbRect.anchorMax = new Vector2(0f, 0.5f);
            cbRect.pivot = new Vector2(0f, 0.5f);
            cbRect.anchoredPosition = new Vector2(6f, 0f);
            cbRect.sizeDelta = new Vector2(105f, 30f);

            Image cbImg = createBtnObj.AddComponent<Image>();
            cbImg.sprite = CreateRoundedBoxSprite(48, 15, new Color(0.12f, 0.72f, 0.48f, 0.95f), new Color(0.40f, 0.95f, 0.65f, 0.90f), 1.2f);
            cbImg.type = Image.Type.Sliced;

            Button cbBtn = createBtnObj.AddComponent<Button>();
            cbBtn.targetGraphic = cbImg;
            ColorBlock cbc = cbBtn.colors;
            cbc.normalColor = Color.white;
            cbc.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            cbc.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            cbBtn.colors = cbc;
            createBtnObj.AddComponent<UIButtonHoverEffect>();

            GameObject cbTxtObj = new GameObject("Text", typeof(RectTransform));
            cbTxtObj.transform.SetParent(createBtnObj.transform, false);
            RectTransform cbtRect = cbTxtObj.GetComponent<RectTransform>();
            cbtRect.anchorMin = Vector2.zero;
            cbtRect.anchorMax = Vector2.one;
            cbtRect.offsetMin = Vector2.zero;
            cbtRect.offsetMax = Vector2.zero;
            TextMeshProUGUI cbTxt = cbTxtObj.AddComponent<TextMeshProUGUI>();
            if (fontTitle != null) cbTxt.font = fontTitle;
            cbTxt.text = "CREATE ROOM";
            cbTxt.fontSize = 12f;
            cbTxt.fontStyle = FontStyles.Bold;
            cbTxt.color = Color.white;
            cbTxt.alignment = TextAlignmentOptions.Center;
            cbTxt.textWrappingMode = TextWrappingModes.NoWrap;

            // 2. Vạch ngăn cách: 1 vạch mảnh màu cyan mờ
            GameObject dividerObj = new GameObject("Divider", typeof(RectTransform));
            dividerObj.transform.SetParent(actionsObj.transform, false);
            RectTransform divRect = dividerObj.GetComponent<RectTransform>();
            divRect.anchorMin = new Vector2(0f, 0.5f);
            divRect.anchorMax = new Vector2(0f, 0.5f);
            divRect.pivot = new Vector2(0.5f, 0.5f);
            divRect.anchoredPosition = new Vector2(118f, 0f);
            divRect.sizeDelta = new Vector2(1.2f, 20f);
            Image divImg = dividerObj.AddComponent<Image>();
            divImg.color = new Color(0.0f, 0.90f, 1.0f, 0.35f);
            divImg.raycastTarget = false;

            // 3. Input_JoinCode: Nền hoàn toàn trong suốt, chữ in hoa căn giữa, font TMP chuẩn của game, placeholder: "NHẬP MÃ..."
            GameObject inputObj = new GameObject("Input_JoinCode", typeof(RectTransform));
            inputObj.transform.SetParent(actionsObj.transform, false);
            RectTransform inRect = inputObj.GetComponent<RectTransform>();
            inRect.anchorMin = new Vector2(0f, 0.5f);
            inRect.anchorMax = new Vector2(0f, 0.5f);
            inRect.pivot = new Vector2(0f, 0.5f);
            inRect.anchoredPosition = new Vector2(125f, 0f);
            inRect.sizeDelta = new Vector2(178f, 30f);

            Image inImg = inputObj.AddComponent<Image>();
            inImg.color = Color.clear; // Nền hoàn toàn trong suốt

            TMP_InputField inputField = inputObj.AddComponent<TMP_InputField>();
            inputField.characterLimit = 8;
            inputField.characterValidation = TMP_InputField.CharacterValidation.Alphanumeric;

            // Placeholder Text
            GameObject phObj = new GameObject("Placeholder", typeof(RectTransform));
            phObj.transform.SetParent(inputObj.transform, false);
            RectTransform phRect = phObj.GetComponent<RectTransform>();
            phRect.anchorMin = Vector2.zero;
            phRect.anchorMax = Vector2.one;
            phRect.offsetMin = new Vector2(4f, 0f);
            phRect.offsetMax = new Vector2(-4f, 0f);
            TextMeshProUGUI phTxt = phObj.AddComponent<TextMeshProUGUI>();
            if (fontTitle != null) phTxt.font = fontTitle;
            phTxt.text = "ENTER CODE...";
            phTxt.fontSize = 11.5f;
            phTxt.fontStyle = FontStyles.Italic;
            phTxt.color = new Color(0.45f, 0.65f, 0.75f, 0.55f);
            phTxt.alignment = TextAlignmentOptions.Center;
            inputField.placeholder = phTxt;

            // Text
            GameObject txtAreaObj = new GameObject("Text", typeof(RectTransform));
            txtAreaObj.transform.SetParent(inputObj.transform, false);
            RectTransform taRect = txtAreaObj.GetComponent<RectTransform>();
            taRect.anchorMin = Vector2.zero;
            taRect.anchorMax = Vector2.one;
            taRect.offsetMin = new Vector2(4f, 0f);
            taRect.offsetMax = new Vector2(-4f, 0f);
            TextMeshProUGUI inText = txtAreaObj.AddComponent<TextMeshProUGUI>();
            if (fontTitle != null) inText.font = fontTitle;
            inText.fontSize = 13.5f;
            inText.fontStyle = FontStyles.Bold;
            inText.color = new Color(0f, 0.90f, 1f, 1f);
            inText.alignment = TextAlignmentOptions.Center;
            inputField.textComponent = inText;

            // 4. Btn_JoinRoom: Nút tròn/bo góc nhỏ bên phải có icon mũi tên -> hoặc chữ "VÀO", màu neon đồng bộ
            GameObject joinBtnObj = new GameObject("Btn_JoinRoom", typeof(RectTransform));
            joinBtnObj.transform.SetParent(actionsObj.transform, false);
            RectTransform jbRect = joinBtnObj.GetComponent<RectTransform>();
            jbRect.anchorMin = new Vector2(1f, 0.5f);
            jbRect.anchorMax = new Vector2(1f, 0.5f);
            jbRect.pivot = new Vector2(1f, 0.5f);
            jbRect.anchoredPosition = new Vector2(-6f, 0f);
            jbRect.sizeDelta = new Vector2(44f, 30f);

            Image jbImg = joinBtnObj.AddComponent<Image>();
            jbImg.sprite = CreateRoundedBoxSprite(32, 12, new Color(0.0f, 0.72f, 0.85f, 0.95f), new Color(0.0f, 0.95f, 1.0f, 1.0f), 1.2f);
            jbImg.type = Image.Type.Sliced;

            Button jbBtn = joinBtnObj.AddComponent<Button>();
            jbBtn.targetGraphic = jbImg;
            ColorBlock jbc = jbBtn.colors;
            jbc.normalColor = Color.white;
            jbc.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
            jbc.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            jbBtn.colors = jbc;
            joinBtnObj.AddComponent<UIButtonHoverEffect>();

            GameObject jbTxtObj = new GameObject("Text", typeof(RectTransform));
            jbTxtObj.transform.SetParent(joinBtnObj.transform, false);
            RectTransform jbtRect = jbTxtObj.GetComponent<RectTransform>();
            jbtRect.anchorMin = Vector2.zero;
            jbtRect.anchorMax = Vector2.one;
            jbtRect.offsetMin = Vector2.zero;
            jbtRect.offsetMax = Vector2.zero;
            TextMeshProUGUI jbTxt = jbTxtObj.AddComponent<TextMeshProUGUI>();
            if (fontTitle != null) jbTxt.font = fontTitle;
            jbTxt.text = "JOIN";
            jbTxt.fontSize = 12f;
            jbTxt.fontStyle = FontStyles.Bold;
            jbTxt.color = Color.white;
            jbTxt.alignment = TextAlignmentOptions.Center;
            jbTxt.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private static void BuildMapSelectionPanel(Transform parent, TMP_FontAsset fontTitle, TMP_FontAsset fontBody)
        {
            GameObject panel = new GameObject("Panel_MapSelection", typeof(RectTransform));
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(60f, 25f);
            rect.sizeDelta = new Vector2(340f, 430f);

            // Nền kính panel chọn map
            Image pImg = panel.AddComponent<Image>();
            pImg.sprite = LoadSprite("UI/spr_panel_glass_neon") ?? CreateGlassCardSprite();
            pImg.type = Image.Type.Sliced;
            pImg.color = new Color(1f, 1f, 1f, 0.95f);

            // Header "CHỌN BẢN ĐỒ"
            GameObject headerObj = new GameObject("Header_Title", typeof(RectTransform));
            headerObj.transform.SetParent(panel.transform, false);
            RectTransform hRect = headerObj.GetComponent<RectTransform>();
            hRect.anchorMin = new Vector2(0.5f, 1f);
            hRect.anchorMax = new Vector2(0.5f, 1f);
            hRect.pivot = new Vector2(0.5f, 1f);
            hRect.anchoredPosition = new Vector2(0f, -16f);
            hRect.sizeDelta = new Vector2(300f, 32f);

            TextMeshProUGUI hTxt = headerObj.AddComponent<TextMeshProUGUI>();
            if (fontTitle != null) hTxt.font = fontTitle;
            hTxt.text = "CHOOSE MAP";
            hTxt.fontSize = 20;
            hTxt.fontStyle = FontStyles.Bold;
            hTxt.color = new Color(0.92f, 0.96f, 1.0f, 1.0f);
            hTxt.alignment = TextAlignmentOptions.Center;
            hTxt.textWrappingMode = TextWrappingModes.NoWrap;

            // Map 1 Button: "Viện Nghiên Cứu" (Khởi tạo: Đang chọn)
            var card1 = CreateMapCardButton(panel.transform, "Btn_Map_ResearchLab", "KHUYÊN DÙNG",
                new Vector2(0f, -58f), LoadSprite("UI/Map1_Thumbnail_Clean") ?? LoadSprite("UI/spr_map1_thumb"), true, fontTitle);

            // Map 2 Button: "Trường Học"
            var card2 = CreateMapCardButton(panel.transform, "Btn_Map_School", "THỬ THÁCH",
                new Vector2(0f, -238f), LoadSprite("UI/spr_map2_thumb"), false, fontTitle);

            // Gắn controller chuyển đổi map tương tác
            LobbyMapSelectionToggle toggle = panel.AddComponent<LobbyMapSelectionToggle>();
            toggle.Setup(card1.btn, card2.btn, card1.borderImg, card2.borderImg,
                         card1.badgeTxt, card2.badgeTxt, card1.badgeImg, card2.badgeImg);
        }

        private struct MapCardResult
        {
            public Button btn;
            public Image borderImg;
            public TextMeshProUGUI badgeTxt;
            public Image badgeImg;
        }

        private static MapCardResult CreateMapCardButton(Transform parent, string name, string badgeText,
            Vector2 pos, Sprite thumbSprite, bool isSelected, TMP_FontAsset font)
        {
            GameObject card = new GameObject(name, typeof(RectTransform));
            card.transform.SetParent(parent, false);
            RectTransform rect = card.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(300f, 160f);

            // 1. Card_Background: Nền tối bo góc
            Image cardBg = card.AddComponent<Image>();
            cardBg.sprite = CreateRoundedBoxSprite(64, 16, new Color(0.04f, 0.08f, 0.14f, 0.95f), Color.clear, 0f);
            cardBg.type = Image.Type.Sliced;
            cardBg.color = Color.white;

            Button btn = card.AddComponent<Button>();
            btn.targetGraphic = cardBg;
            btn.transition = Selectable.Transition.None;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            cb.selectedColor = Color.white;
            btn.colors = cb;

            card.AddComponent<UIButtonHoverEffect>();

            // 2. Image_Thumbnail: Ảnh preview map (giữ nguyên Sprite map, Color = White, Alpha = 1, KHÔNG ĐƯỢC ĐỔI MÀU CỦA ẢNH NÀY)
            GameObject thumbObj = new GameObject("Image_Thumbnail", typeof(RectTransform));
            thumbObj.transform.SetParent(card.transform, false);
            RectTransform thRect = thumbObj.GetComponent<RectTransform>();
            thRect.anchorMin = Vector2.zero;
            thRect.anchorMax = Vector2.one;
            thRect.offsetMin = new Vector2(4f, 4f);
            thRect.offsetMax = new Vector2(-4f, -4f);

            Image thImg = thumbObj.AddComponent<Image>();
            thImg.sprite = thumbSprite ?? CreatePlaceholderMapThumb(name);
            thImg.type = Image.Type.Simple;
            thImg.preserveAspect = false;
            thImg.color = Color.white;
            thImg.raycastTarget = false;

            // 3. Selection_Outline: Viền rỗng (hollow border) sáng màu neon, ruột bên trong TRONG SUỐT (Color.clear)
            GameObject outlineObj = new GameObject("Selection_Outline", typeof(RectTransform));
            outlineObj.transform.SetParent(card.transform, false);
            RectTransform outRect = outlineObj.GetComponent<RectTransform>();
            outRect.anchorMin = Vector2.zero;
            outRect.anchorMax = Vector2.one;
            outRect.offsetMin = Vector2.zero;
            outRect.offsetMax = Vector2.zero;

            Color outlineColor = new Color(0.0f, 0.96f, 1.0f, 1.0f); // Cyan neon

            // 4 Edge lines đảm bảo 100% ruột rỗng trong suốt không bao giờ che ảnh thumbnail
            CreateEdgeLine(outlineObj.transform, "Edge_Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 3.5f), outlineColor);
            CreateEdgeLine(outlineObj.transform, "Edge_Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 3.5f), outlineColor);
            CreateEdgeLine(outlineObj.transform, "Edge_Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(3.5f, 0f), outlineColor);
            CreateEdgeLine(outlineObj.transform, "Edge_Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(3.5f, 0f), outlineColor);

            outlineObj.SetActive(isSelected);

            // 4. Badge: Text bo góc nhỏ ở góc trên bên phải của map
            GameObject badgeObj = new GameObject("Badge", typeof(RectTransform));
            badgeObj.transform.SetParent(card.transform, false);
            RectTransform bRect = badgeObj.GetComponent<RectTransform>();
            bRect.anchorMin = new Vector2(1f, 1f);
            bRect.anchorMax = new Vector2(1f, 1f);
            bRect.pivot = new Vector2(1f, 1f);
            bRect.anchoredPosition = new Vector2(-10f, -10f);
            bRect.sizeDelta = new Vector2(96f, 24f);

            Image bImg = badgeObj.AddComponent<Image>();
            bImg.sprite = CreateRoundedBoxSprite(32, 10, Color.white, Color.clear, 0f);
            bImg.type = Image.Type.Sliced;
            bImg.color = isSelected ? LobbyMapSelectionToggle.ActiveBadgeBg : LobbyMapSelectionToggle.InactiveBadgeBg;
            bImg.raycastTarget = false;

            GameObject bTxtObj = new GameObject("Text", typeof(RectTransform));
            bTxtObj.transform.SetParent(badgeObj.transform, false);
            RectTransform btRect = bTxtObj.GetComponent<RectTransform>();
            btRect.anchorMin = Vector2.zero;
            btRect.anchorMax = Vector2.one;
            btRect.offsetMin = Vector2.zero;
            btRect.offsetMax = Vector2.zero;

            TextMeshProUGUI btTxt = bTxtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) btTxt.font = font;
            btTxt.text = isSelected ? "CHOSEN" : badgeText;
            btTxt.fontSize = 11;
            btTxt.fontStyle = FontStyles.Bold;
            btTxt.color = isSelected ? Color.white : new Color(0.7f, 0.8f, 0.9f, 0.85f);
            btTxt.alignment = TextAlignmentOptions.Center;
            btTxt.textWrappingMode = TextWrappingModes.NoWrap;

            return new MapCardResult
            {
                btn = btn,
                borderImg = null,
                badgeTxt = btTxt,
                badgeImg = bImg
            };
        }

        private static void CreateEdgeLine(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 size, Color color)
        {
            GameObject edge = new GameObject(name, typeof(RectTransform));
            edge.transform.SetParent(parent, false);
            RectTransform r = edge.GetComponent<RectTransform>();
            r.anchorMin = aMin;
            r.anchorMax = aMax;
            r.pivot = pivot;
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = size;
            Image img = edge.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        private static void BuildReadyButton(Transform parent, TMP_FontAsset fontTitle)
        {
            GameObject btnObj = new GameObject("Btn_Ready", typeof(RectTransform));
            btnObj.transform.SetParent(parent, false);
            RectTransform rect = btnObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(60f, 50f);
            rect.sizeDelta = new Vector2(340f, 72f);

            // 1. Outer Glow Ring phát sáng viền xanh lá nhịp thở (Pulse)
            GameObject glowObj = new GameObject("Glow_Ring", typeof(RectTransform));
            glowObj.transform.SetParent(btnObj.transform, false);
            RectTransform gRect = glowObj.GetComponent<RectTransform>();
            gRect.anchorMin = Vector2.zero;
            gRect.anchorMax = Vector2.one;
            gRect.offsetMin = new Vector2(-10f, -10f);
            gRect.offsetMax = new Vector2(10f, 10f);

            Image glowImg = glowObj.AddComponent<Image>();
            glowImg.sprite = LoadSprite("UI/spr_btn_ready_green") ?? CreatePillButtonSprite(new Color(0.13f, 0.77f, 0.36f, 1f));
            glowImg.type = Image.Type.Sliced;
            glowImg.color = new Color(0.13f, 0.95f, 0.55f, 0.65f);
            glowImg.raycastTarget = false;

            glowObj.AddComponent<UIReadyPulseEffect>();

            // 2. Nút bấm chính
            Image btnImg = btnObj.AddComponent<Image>();
            btnImg.sprite = LoadSprite("UI/spr_btn_ready_green") ?? CreatePillButtonSprite(new Color(0.13f, 0.77f, 0.36f, 1f));
            btnImg.type = Image.Type.Sliced;
            btnImg.color = Color.white;

            Button btn = btnObj.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.28f, 1.28f, 1.28f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            cb.selectedColor = Color.white;
            btn.colors = cb;

            btnObj.AddComponent<UIButtonHoverEffect>();

            // 3. Text "SẴN SÀNG"
            GameObject txtObj = new GameObject("Txt_Ready", typeof(RectTransform));
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform tRect = txtObj.GetComponent<RectTransform>();
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            if (fontTitle != null) tmp.font = fontTitle;
            tmp.text = "READY";
            tmp.fontSize = 26;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private static void BuildPlayerListPanel(Transform parent, TMP_FontAsset fontTitle, TMP_FontAsset fontBody)
        {
            // 1. Tiêu đề danh sách phía trên: "ĐỘI HÌNH ĐẶC NHIỆM (4)"
            GameObject titleObj = new GameObject("Header_PlayerList", typeof(RectTransform));
            titleObj.transform.SetParent(parent, false);
            RectTransform thRect = titleObj.GetComponent<RectTransform>();
            thRect.anchorMin = new Vector2(1f, 0.5f);
            thRect.anchorMax = new Vector2(1f, 0.5f);
            thRect.pivot = new Vector2(1f, 0.5f);
            thRect.anchoredPosition = new Vector2(-50f, 245f);
            thRect.sizeDelta = new Vector2(380f, 36f);

            TextMeshProUGUI thTxt = titleObj.AddComponent<TextMeshProUGUI>();
            if (fontTitle != null) thTxt.font = fontTitle;
            thTxt.text = "SPECIAL OPERATIONS UNIT (4)";
            thTxt.fontSize = 20;
            thTxt.fontStyle = FontStyles.Bold;
            thTxt.color = new Color(0.92f, 0.96f, 1f, 1f);
            thTxt.alignment = TextAlignmentOptions.Center;
            thTxt.textWrappingMode = TextWrappingModes.NoWrap;

            // 2. Khung chứa Panel_PlayerList: Bỏ nền đen, chỉ đóng vai trò khung chứa layout trong suốt
            GameObject panel = new GameObject("Panel_PlayerList", typeof(RectTransform));
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-50f, -20f);
            rect.sizeDelta = new Vector2(380f, 480f);

            Image pImg = panel.AddComponent<Image>();
            pImg.color = Color.clear; // Nền hoàn toàn trong suốt
            pImg.raycastTarget = false;

            // Thiết lập VerticalLayoutGroup chuẩn theo đúng yêu cầu:
            // Spacing = 14, Alignment = UpperCenter
            // Child Control Width = true, Child Control Height = false
            // Child Force Expand Width = true, Child Force Expand Height = false
            VerticalLayoutGroup vlg = panel.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // 3. Dựng đúng 4 Slot riêng biệt (Height = 95 mỗi slot):
            // Slot 0: "Bạn (Chủ phòng)" (Avatar 1, có badge Chủ Phòng màu vàng)
            Sprite hostAvatar = LoadSprite("UI/spr_avatar_1") ?? LoadSprite("UI/spr_avatar_0");
            BuildHostSlot(panel.transform, "Slot_0", "YOU (HOST)", "READYED", hostAvatar, fontTitle, fontBody);

            // Slot 1, 2, 3: "Đang chờ..." (Khung mờ rỗng sạch sẽ, chỉ 1 dòng text căn giữa)
            for (int i = 1; i <= 3; i++)
            {
                BuildEmptyWaitingSlot(panel.transform, $"Slot_{i}", "WAITING...", fontTitle, fontBody);
            }
        }

        private static void BuildHostSlot(Transform parent, string slotName, string playerName, string subText,
            Sprite avatarSpr, TMP_FontAsset fontTitle, TMP_FontAsset fontBody)
        {
            GameObject slot = new GameObject(slotName, typeof(RectTransform));
            slot.transform.SetParent(parent, false);
            RectTransform rect = slot.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(380f, 95f);

            LayoutElement le = slot.AddComponent<LayoutElement>();
            le.minWidth = 380f;
            le.preferredWidth = 380f;
            le.minHeight = 95f;
            le.preferredHeight = 95f;

            // Nền kính mờ bo góc màu xanh đen #081826 với Alpha = 0.65f, viền phát sáng #00F5FF (Alpha = 0.8f cho Host)
            Image cardBg = slot.AddComponent<Image>();
            Color slotFill = new Color(0.031f, 0.094f, 0.149f, 0.75f);
            Color slotBorder = new Color(0.0f, 0.96f, 1.0f, 0.85f);
            cardBg.sprite = CreateRoundedBoxSprite(64, 16, slotFill, slotBorder, 2.0f);
            cardBg.type = Image.Type.Sliced;

            // 1. Img_Avatar: Căn giữa theo chiều dọc thẻ slot (anchorMin/Max Y = 0.5f, pivot = (0.5f, 0.5f), posY = 0)
            GameObject avObj = new GameObject("Img_Avatar", typeof(RectTransform));
            avObj.transform.SetParent(slot.transform, false);
            RectTransform aRect = avObj.GetComponent<RectTransform>();
            aRect.anchorMin = new Vector2(0f, 0.5f);
            aRect.anchorMax = new Vector2(0f, 0.5f);
            aRect.pivot = new Vector2(0.5f, 0.5f);
            aRect.anchoredPosition = new Vector2(48f, 0f);
            aRect.sizeDelta = new Vector2(65f, 65f);

            Image avImg = avObj.AddComponent<Image>();
            avImg.sprite = avatarSpr;
            avImg.type = Image.Type.Simple;
            avImg.preserveAspect = true;
            avImg.color = Color.white;

            // Khung viền avatar bo góc
            GameObject avFrame = new GameObject("Avatar_Frame", typeof(RectTransform));
            avFrame.transform.SetParent(avObj.transform, false);
            RectTransform afRect = avFrame.GetComponent<RectTransform>();
            afRect.anchorMin = Vector2.zero;
            afRect.anchorMax = Vector2.one;
            afRect.offsetMin = Vector2.zero;
            afRect.offsetMax = Vector2.zero;
            Image afImg = avFrame.AddComponent<Image>();
            afImg.sprite = CreateRoundedBoxSprite(64, 14, Color.clear, new Color(0f, 0.96f, 1f, 0.85f), 1.8f);
            afImg.type = Image.Type.Sliced;
            afImg.raycastTarget = false;

            // 2. Txt_PlayerName: Căn lề trái (Pos X = 95, Width = 200, Height = 35)
            // BẬT enableWordWrapping = false, overflowMode = Ellipsis, Alignment = Left / Middle
            GameObject nameObj = new GameObject("Txt_PlayerName", typeof(RectTransform));
            nameObj.transform.SetParent(slot.transform, false);
            RectTransform nRect = nameObj.GetComponent<RectTransform>();
            nRect.anchorMin = new Vector2(0f, 0.5f);
            nRect.anchorMax = new Vector2(0f, 0.5f);
            nRect.pivot = new Vector2(0f, 0.5f);
            nRect.anchoredPosition = new Vector2(95f, 12f);
            nRect.sizeDelta = new Vector2(200f, 35f);

            TextMeshProUGUI nTxt = nameObj.AddComponent<TextMeshProUGUI>();
            if (fontTitle != null) nTxt.font = fontTitle;
            nTxt.text = playerName;
            nTxt.fontSize = 17;
            nTxt.fontStyle = FontStyles.Bold;
            nTxt.color = Color.white;
            nTxt.alignment = TextAlignmentOptions.MidlineLeft;
            nTxt.textWrappingMode = TextWrappingModes.NoWrap;
            nTxt.overflowMode = TextOverflowModes.Ellipsis;

            // 3. Txt_Status: Nằm dưới tên người chơi (Pos X = 95, Pos Y = -18, Width = 200, Height = 25)
            // Chữ nhỏ màu xanh #00FF88
            GameObject subObj = new GameObject("Txt_Status", typeof(RectTransform));
            subObj.transform.SetParent(slot.transform, false);
            RectTransform sRect = subObj.GetComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0f, 0.5f);
            sRect.anchorMax = new Vector2(0f, 0.5f);
            sRect.pivot = new Vector2(0f, 0.5f);
            sRect.anchoredPosition = new Vector2(95f, -18f);
            sRect.sizeDelta = new Vector2(200f, 25f);

            TextMeshProUGUI sTxt = subObj.AddComponent<TextMeshProUGUI>();
            if (fontBody != null) sTxt.font = fontBody;
            sTxt.text = subText;
            sTxt.fontSize = 12;
            sTxt.fontStyle = FontStyles.Bold;
            sTxt.color = new Color(0.0f, 1.0f, 0.533f, 1.0f); // #00FF88
            sTxt.alignment = TextAlignmentOptions.MidlineLeft;
            sTxt.textWrappingMode = TextWrappingModes.NoWrap;

            // 4. Img_PingIcon: Icon sóng mạng căn lề phải (Pos X = -20), Size = 24x24
            GameObject stObj = new GameObject("Img_PingIcon", typeof(RectTransform));
            stObj.transform.SetParent(slot.transform, false);
            RectTransform stRect = stObj.GetComponent<RectTransform>();
            stRect.anchorMin = new Vector2(1f, 0.5f);
            stRect.anchorMax = new Vector2(1f, 0.5f);
            stRect.pivot = new Vector2(1f, 0.5f);
            stRect.anchoredPosition = new Vector2(-20f, 0f);
            stRect.sizeDelta = new Vector2(24f, 24f);

            Image stImg = stObj.AddComponent<Image>();
            stImg.sprite = LoadSprite("UI/spr_icon_wifi");
            stImg.preserveAspect = true;
            stImg.color = new Color(0.0f, 1.0f, 0.533f, 0.95f); // #00FF88

            // 5. Host Badge màu vàng ở góc trên phải
            GameObject hostBadgeObj = new GameObject("Badge_Host", typeof(RectTransform));
            hostBadgeObj.transform.SetParent(slot.transform, false);
            RectTransform hbRect = hostBadgeObj.GetComponent<RectTransform>();
            hbRect.anchorMin = new Vector2(1f, 1f);
            hbRect.anchorMax = new Vector2(1f, 1f);
            hbRect.pivot = new Vector2(1f, 1f);
            hbRect.anchoredPosition = new Vector2(-16f, -6f);
            hbRect.sizeDelta = new Vector2(86f, 18f);

            Image hbImg = hostBadgeObj.AddComponent<Image>();
            hbImg.sprite = CreateRoundedBoxSprite(32, 8, new Color(0.55f, 0.32f, 0.04f, 0.95f), new Color(0.96f, 0.62f, 0.04f, 0.95f), 1f);
            hbImg.type = Image.Type.Sliced;
            hbImg.raycastTarget = false;

            GameObject hbtObj = new GameObject("Text", typeof(RectTransform));
            hbtObj.transform.SetParent(hostBadgeObj.transform, false);
            RectTransform hbtRect = hbtObj.GetComponent<RectTransform>();
            hbtRect.anchorMin = Vector2.zero;
            hbtRect.anchorMax = Vector2.one;
            hbtRect.offsetMin = Vector2.zero;
            hbtRect.offsetMax = Vector2.zero;

            TextMeshProUGUI hbt = hbtObj.AddComponent<TextMeshProUGUI>();
            if (fontTitle != null) hbt.font = fontTitle;
            hbt.text = "HOST";
            hbt.fontSize = 10;
            hbt.fontStyle = FontStyles.Bold;
            hbt.color = new Color(1f, 0.94f, 0.54f, 1f); // Gold text
            hbt.alignment = TextAlignmentOptions.Center;
            hbt.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private static void BuildEmptyWaitingSlot(Transform parent, string slotName, string playerName,
            TMP_FontAsset fontTitle, TMP_FontAsset fontBody)
        {
            GameObject slot = new GameObject(slotName, typeof(RectTransform));
            slot.transform.SetParent(parent, false);
            RectTransform rect = slot.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(380f, 95f);

            LayoutElement le = slot.AddComponent<LayoutElement>();
            le.minWidth = 380f;
            le.preferredWidth = 380f;
            le.minHeight = 95f;
            le.preferredHeight = 95f;

            // Nền kính mờ bo góc màu xanh đen #081826 với Alpha = 0.65f, viền phát sáng nhẹ #00F5FF (Alpha = 0.5f)
            Image cardBg = slot.AddComponent<Image>();
            Color slotFill = new Color(0.031f, 0.094f, 0.149f, 0.65f);
            Color slotBorder = new Color(0.0f, 0.96f, 1.0f, 0.5f);
            cardBg.sprite = CreateRoundedBoxSprite(64, 16, slotFill, slotBorder, 1.6f);
            cardBg.type = Image.Type.Sliced;

            // 1. Img_Avatar: Căn giữa theo chiều dọc thẻ slot (anchorMin/Max Y = 0.5f, pivot = (0.5f, 0.5f), posY = 0)
            GameObject avObj = new GameObject("Img_Avatar", typeof(RectTransform));
            avObj.transform.SetParent(slot.transform, false);
            RectTransform aRect = avObj.GetComponent<RectTransform>();
            aRect.anchorMin = new Vector2(0f, 0.5f);
            aRect.anchorMax = new Vector2(0f, 0.5f);
            aRect.pivot = new Vector2(0.5f, 0.5f);
            aRect.anchoredPosition = new Vector2(48f, 0f);
            aRect.sizeDelta = new Vector2(65f, 65f);

            Image avImg = avObj.AddComponent<Image>();
            avImg.sprite = CreateRoundedBoxSprite(64, 14, new Color(0.04f, 0.10f, 0.16f, 0.55f), new Color(0.176f, 0.831f, 0.749f, 0.25f), 1.2f);
            avImg.type = Image.Type.Sliced;

            // Dấu cộng / placeholder mờ bên trong khung rỗng
            GameObject plusObj = new GameObject("Txt_Plus", typeof(RectTransform));
            plusObj.transform.SetParent(avObj.transform, false);
            RectTransform pRect = plusObj.GetComponent<RectTransform>();
            pRect.anchorMin = Vector2.zero;
            pRect.anchorMax = Vector2.one;
            pRect.offsetMin = Vector2.zero;
            pRect.offsetMax = Vector2.zero;

            TextMeshProUGUI plusTxt = plusObj.AddComponent<TextMeshProUGUI>();
            if (fontTitle != null) plusTxt.font = fontTitle;
            plusTxt.text = "+";
            plusTxt.fontSize = 22;
            plusTxt.fontStyle = FontStyles.Bold;
            plusTxt.color = new Color(0.35f, 0.45f, 0.55f, 0.45f);
            plusTxt.alignment = TextAlignmentOptions.Center;
            plusTxt.textWrappingMode = TextWrappingModes.NoWrap;

            // 2. Txt_PlayerName: Duy nhất 1 dòng text "Đang chờ..." màu trắng xám, căn giữa theo chiều dọc
            GameObject nameObj = new GameObject("Txt_PlayerName", typeof(RectTransform));
            nameObj.transform.SetParent(slot.transform, false);
            RectTransform nRect = nameObj.GetComponent<RectTransform>();
            nRect.anchorMin = new Vector2(0f, 0.5f);
            nRect.anchorMax = new Vector2(0f, 0.5f);
            nRect.pivot = new Vector2(0f, 0.5f);
            nRect.anchoredPosition = new Vector2(95f, 0f);
            nRect.sizeDelta = new Vector2(200f, 35f);

            TextMeshProUGUI nTxt = nameObj.AddComponent<TextMeshProUGUI>();
            if (fontTitle != null) nTxt.font = fontTitle;
            nTxt.text = playerName; // "Đang chờ..."
            nTxt.fontSize = 17;
            nTxt.fontStyle = FontStyles.Bold;
            nTxt.color = new Color(0.886f, 0.91f, 0.941f, 0.85f); // #E2E8F0 trắng xám
            nTxt.alignment = TextAlignmentOptions.MidlineLeft;
            nTxt.textWrappingMode = TextWrappingModes.NoWrap;
            nTxt.overflowMode = TextOverflowModes.Ellipsis;

            // 3. Txt_Status: Ẩn và clear text để tránh lặp từ (giữ GameObject cho kết nối controller sau này)
            GameObject subObj = new GameObject("Txt_Status", typeof(RectTransform));
            subObj.transform.SetParent(slot.transform, false);
            RectTransform sRect = subObj.GetComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0f, 0.5f);
            sRect.anchorMax = new Vector2(0f, 0.5f);
            sRect.pivot = new Vector2(0f, 0.5f);
            sRect.anchoredPosition = new Vector2(95f, -18f);
            sRect.sizeDelta = new Vector2(200f, 25f);

            TextMeshProUGUI sTxt = subObj.AddComponent<TextMeshProUGUI>();
            if (fontBody != null) sTxt.font = fontBody;
            sTxt.text = "";
            sTxt.fontSize = 12;
            sTxt.fontStyle = FontStyles.Bold;
            sTxt.color = new Color(0.0f, 1.0f, 0.533f, 0.7f);
            sTxt.alignment = TextAlignmentOptions.MidlineLeft;
            sTxt.textWrappingMode = TextWrappingModes.NoWrap;
            subObj.SetActive(false);

            // 4. Img_PingIcon: Icon sóng mạng căn lề phải (Pos X = -20), Size = 24x24
            GameObject stObj = new GameObject("Img_PingIcon", typeof(RectTransform));
            stObj.transform.SetParent(slot.transform, false);
            RectTransform stRect = stObj.GetComponent<RectTransform>();
            stRect.anchorMin = new Vector2(1f, 0.5f);
            stRect.anchorMax = new Vector2(1f, 0.5f);
            stRect.pivot = new Vector2(1f, 0.5f);
            stRect.anchoredPosition = new Vector2(-20f, 0f);
            stRect.sizeDelta = new Vector2(24f, 24f);

            Image stImg = stObj.AddComponent<Image>();
            stImg.sprite = LoadSprite("UI/spr_icon_wifi");
            stImg.preserveAspect = true;
            stImg.color = new Color(0.4f, 0.5f, 0.6f, 0.45f);
        }

        // ─────────────────────────────────────────────────────────────────────
        // CỤM POPUP MENU MODAL (TẠO PHÒNG / VÀO PHÒNG / TEST TRỰC TIẾP)
        // ─────────────────────────────────────────────────────────────────────

        private static void BuildMenuModal(Transform parent, TMP_FontAsset fontTitle, TMP_FontAsset fontBody)
        {
            GameObject modalObj = new GameObject("Panel_MenuModal", typeof(RectTransform));
            modalObj.transform.SetParent(parent, false);

            RectTransform mRect = modalObj.GetComponent<RectTransform>();
            mRect.anchorMin = new Vector2(0.5f, 0.5f);
            mRect.anchorMax = new Vector2(0.5f, 0.5f);
            mRect.pivot = new Vector2(0.5f, 0.5f);
            mRect.anchoredPosition = Vector2.zero;
            mRect.sizeDelta = new Vector2(540f, 500f);

            Image mImg = modalObj.AddComponent<Image>();
            mImg.sprite = CreateRoundedBoxSprite(64, 20, new Color(0.04f, 0.08f, 0.14f, 0.94f), new Color(0f, 0.85f, 1f, 0.75f), 2f);
            mImg.type = Image.Type.Sliced;

            // 1. Tag
            GameObject tagObj = new GameObject("Txt_Tag", typeof(RectTransform));
            tagObj.transform.SetParent(modalObj.transform, false);
            RectTransform tagRect = tagObj.GetComponent<RectTransform>();
            tagRect.anchorMin = new Vector2(0.5f, 1f);
            tagRect.anchorMax = new Vector2(0.5f, 1f);
            tagRect.pivot = new Vector2(0.5f, 1f);
            tagRect.anchoredPosition = new Vector2(0f, -28f);
            tagRect.sizeDelta = new Vector2(460f, 20f);
            TextMeshProUGUI tagTxt = tagObj.AddComponent<TextMeshProUGUI>();
            if (fontTitle != null) tagTxt.font = fontTitle;
            tagTxt.text = "OUTBREAK MULTIPLAYER";
            tagTxt.fontSize = 12;
            tagTxt.fontStyle = FontStyles.Bold;
            tagTxt.characterSpacing = 2f;
            tagTxt.color = new Color(0f, 0.96f, 1f, 0.9f);
            tagTxt.alignment = TextAlignmentOptions.Center;

            // 2. Main Title
            GameObject titleObj = new GameObject("Txt_ModalTitle", typeof(RectTransform));
            titleObj.transform.SetParent(modalObj.transform, false);
            RectTransform titleRect = titleObj.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.5f, 1f);
            titleRect.anchorMax = new Vector2(0.5f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -50f);
            titleRect.sizeDelta = new Vector2(460f, 40f);
            TextMeshProUGUI titleTxt = titleObj.AddComponent<TextMeshProUGUI>();
            if (fontTitle != null) titleTxt.font = fontTitle;
            titleTxt.text = "SẢNH CHỜ TRẬN ĐẤU";
            titleTxt.fontSize = 24;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.color = Color.white;
            titleTxt.alignment = TextAlignmentOptions.Center;

            // 3. Subtitle
            GameObject subObj = new GameObject("Txt_ModalSubtitle", typeof(RectTransform));
            subObj.transform.SetParent(modalObj.transform, false);
            RectTransform subRect = subObj.GetComponent<RectTransform>();
            subRect.anchorMin = new Vector2(0.5f, 1f);
            subRect.anchorMax = new Vector2(0.5f, 1f);
            subRect.pivot = new Vector2(0.5f, 1f);
            subRect.anchoredPosition = new Vector2(0f, -92f);
            subRect.sizeDelta = new Vector2(460f, 24f);
            TextMeshProUGUI subTxt = subObj.AddComponent<TextMeshProUGUI>();
            if (fontBody != null) subTxt.font = fontBody;
            subTxt.text = "Tạo phòng mới làm Chủ phòng hoặc nhập mã để tham gia";
            subTxt.fontSize = 12;
            subTxt.color = new Color(0.58f, 0.64f, 0.72f, 1f);
            subTxt.alignment = TextAlignmentOptions.Center;

            // 4. Button Create Room
            GameObject crObj = new GameObject("Btn_CreateRoom", typeof(RectTransform));
            crObj.transform.SetParent(modalObj.transform, false);
            RectTransform crRect = crObj.GetComponent<RectTransform>();
            crRect.anchorMin = new Vector2(0.5f, 1f);
            crRect.anchorMax = new Vector2(0.5f, 1f);
            crRect.pivot = new Vector2(0.5f, 1f);
            crRect.anchoredPosition = new Vector2(0f, -135f);
            crRect.sizeDelta = new Vector2(440f, 54f);

            Image crImg = crObj.AddComponent<Image>();
            crImg.sprite = CreateRoundedBoxSprite(64, 16, new Color(0f, 0.88f, 1f, 1f), new Color(0.6f, 1f, 1f, 1f), 2f);
            crImg.type = Image.Type.Sliced;

            Button crBtn = crObj.AddComponent<Button>();
            ColorBlock ccb = crBtn.colors;
            ccb.normalColor = Color.white;
            ccb.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
            ccb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            ccb.selectedColor = Color.white;
            crBtn.colors = ccb;
            crObj.AddComponent<UIButtonHoverEffect>();

            GameObject crTxtObj = new GameObject("Txt_CreateRoom", typeof(RectTransform));
            crTxtObj.transform.SetParent(crObj.transform, false);
            RectTransform crtRect = crTxtObj.GetComponent<RectTransform>();
            crtRect.anchorMin = Vector2.zero;
            crtRect.anchorMax = Vector2.one;
            crtRect.offsetMin = Vector2.zero;
            crtRect.offsetMax = Vector2.zero;
            TextMeshProUGUI crTxt = crTxtObj.AddComponent<TextMeshProUGUI>();
            if (fontTitle != null) crTxt.font = fontTitle;
            crTxt.text = "✦ TẠO PHÒNG MỚI (HOST) ✦";
            crTxt.fontSize = 17;
            crTxt.fontStyle = FontStyles.Bold;
            crTxt.color = new Color(0.02f, 0.07f, 0.12f, 1f);
            crTxt.alignment = TextAlignmentOptions.Center;

            // 5. Divider
            GameObject divObj = new GameObject("Txt_Divider", typeof(RectTransform));
            divObj.transform.SetParent(modalObj.transform, false);
            RectTransform divRect = divObj.GetComponent<RectTransform>();
            divRect.anchorMin = new Vector2(0.5f, 1f);
            divRect.anchorMax = new Vector2(0.5f, 1f);
            divRect.pivot = new Vector2(0.5f, 1f);
            divRect.anchoredPosition = new Vector2(0f, -208f);
            divRect.sizeDelta = new Vector2(440f, 20f);
            TextMeshProUGUI divTxt = divObj.AddComponent<TextMeshProUGUI>();
            if (fontBody != null) divTxt.font = fontBody;
            divTxt.text = "─── HOẶC THAM GIA BẰNG MÃ PHÒNG ───";
            divTxt.fontSize = 11;
            divTxt.color = new Color(0.39f, 0.45f, 0.55f, 1f);
            divTxt.alignment = TextAlignmentOptions.Center;

            // 6. Join Room Row (Input + Button)
            GameObject joinGroup = new GameObject("JoinGroup", typeof(RectTransform));
            joinGroup.transform.SetParent(modalObj.transform, false);
            RectTransform jgRect = joinGroup.GetComponent<RectTransform>();
            jgRect.anchorMin = new Vector2(0.5f, 1f);
            jgRect.anchorMax = new Vector2(0.5f, 1f);
            jgRect.pivot = new Vector2(0.5f, 1f);
            jgRect.anchoredPosition = new Vector2(0f, -240f);
            jgRect.sizeDelta = new Vector2(440f, 52f);

            // 6.1 Input Field Room Code
            GameObject inputObj = new GameObject("Input_RoomCode", typeof(RectTransform));
            inputObj.transform.SetParent(joinGroup.transform, false);
            RectTransform inRect = inputObj.GetComponent<RectTransform>();
            inRect.anchorMin = new Vector2(0f, 0.5f);
            inRect.anchorMax = new Vector2(0f, 0.5f);
            inRect.pivot = new Vector2(0f, 0.5f);
            inRect.anchoredPosition = new Vector2(0f, 0f);
            inRect.sizeDelta = new Vector2(285f, 52f);

            Image inImg = inputObj.AddComponent<Image>();
            inImg.sprite = CreateRoundedBoxSprite(64, 12, new Color(0.02f, 0.05f, 0.1f, 0.95f), new Color(0.12f, 0.4f, 0.6f, 0.7f), 1.5f);
            inImg.type = Image.Type.Sliced;

            TMP_InputField inputField = inputObj.AddComponent<TMP_InputField>();
            inputField.targetGraphic = inImg;
            inputField.characterLimit = 10;
            inputField.contentType = TMP_InputField.ContentType.Alphanumeric;

            // Text Viewport
            GameObject textObj = new GameObject("Text", typeof(RectTransform));
            textObj.transform.SetParent(inputObj.transform, false);
            RectTransform tRect = textObj.GetComponent<RectTransform>();
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = new Vector2(16f, 0f);
            tRect.offsetMax = new Vector2(-16f, 0f);
            TextMeshProUGUI tmpText = textObj.AddComponent<TextMeshProUGUI>();
            if (fontTitle != null) tmpText.font = fontTitle;
            tmpText.fontSize = 18;
            tmpText.fontStyle = FontStyles.Bold;
            tmpText.color = new Color(0f, 0.96f, 1f, 1f);
            tmpText.alignment = TextAlignmentOptions.MidlineLeft;

            // Placeholder
            GameObject phObj = new GameObject("Placeholder", typeof(RectTransform));
            phObj.transform.SetParent(inputObj.transform, false);
            RectTransform phRect = phObj.GetComponent<RectTransform>();
            phRect.anchorMin = Vector2.zero;
            phRect.anchorMax = Vector2.one;
            phRect.offsetMin = new Vector2(16f, 0f);
            phRect.offsetMax = new Vector2(-16f, 0f);
            TextMeshProUGUI tmpPh = phObj.AddComponent<TextMeshProUGUI>();
            if (fontBody != null) tmpPh.font = fontBody;
            tmpPh.text = "Enter Room Code...";
            tmpPh.fontSize = 15;
            tmpPh.color = new Color(0.39f, 0.45f, 0.55f, 0.85f);
            tmpPh.alignment = TextAlignmentOptions.MidlineLeft;

            inputField.textViewport = tRect;
            inputField.textComponent = tmpText;
            inputField.placeholder = tmpPh;

            // 6.2 Button Join
            GameObject joinBtnObj = new GameObject("Btn_JoinRoom", typeof(RectTransform));
            joinBtnObj.transform.SetParent(joinGroup.transform, false);
            RectTransform jbRect = joinBtnObj.GetComponent<RectTransform>();
            jbRect.anchorMin = new Vector2(1f, 0.5f);
            jbRect.anchorMax = new Vector2(1f, 0.5f);
            jbRect.pivot = new Vector2(1f, 0.5f);
            jbRect.anchoredPosition = new Vector2(0f, 0f);
            jbRect.sizeDelta = new Vector2(145f, 52f);

            Image jbImg = joinBtnObj.AddComponent<Image>();
            jbImg.sprite = CreateRoundedBoxSprite(64, 12, new Color(0.08f, 0.32f, 0.52f, 0.95f), new Color(0.2f, 0.85f, 1f, 1f), 1.8f);
            jbImg.type = Image.Type.Sliced;

            Button jbBtn = joinBtnObj.AddComponent<Button>();
            ColorBlock jcb = jbBtn.colors;
            jcb.normalColor = Color.white;
            jcb.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            jcb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            jcb.selectedColor = Color.white;
            jbBtn.colors = jcb;
            joinBtnObj.AddComponent<UIButtonHoverEffect>();

            GameObject jbTxtObj = new GameObject("Txt_Join", typeof(RectTransform));
            jbTxtObj.transform.SetParent(joinBtnObj.transform, false);
            RectTransform jbtRect = jbTxtObj.GetComponent<RectTransform>();
            jbtRect.anchorMin = Vector2.zero;
            jbtRect.anchorMax = Vector2.one;
            jbtRect.offsetMin = Vector2.zero;
            jbtRect.offsetMax = Vector2.zero;
            TextMeshProUGUI jbTxt = jbTxtObj.AddComponent<TextMeshProUGUI>();
            if (fontTitle != null) jbTxt.font = fontTitle;
            jbTxt.text = "VÀO PHÒNG";
            jbTxt.fontSize = 15;
            jbTxt.fontStyle = FontStyles.Bold;
            jbTxt.color = Color.white;
            jbTxt.alignment = TextAlignmentOptions.Center;

            // 7. Status Message Text
            GameObject statusObj = new GameObject("Txt_MenuStatus", typeof(RectTransform));
            statusObj.transform.SetParent(modalObj.transform, false);
            RectTransform stRect = statusObj.GetComponent<RectTransform>();
            stRect.anchorMin = new Vector2(0.5f, 1f);
            stRect.anchorMax = new Vector2(0.5f, 1f);
            stRect.pivot = new Vector2(0.5f, 1f);
            stRect.anchoredPosition = new Vector2(0f, -310f);
            stRect.sizeDelta = new Vector2(440f, 32f);
            TextMeshProUGUI stTxt = statusObj.AddComponent<TextMeshProUGUI>();
            if (fontBody != null) stTxt.font = fontBody;
            stTxt.text = "";
            stTxt.fontSize = 13;
            stTxt.fontStyle = FontStyles.Bold;
            stTxt.color = new Color(0f, 1f, 0.533f, 1f);
            stTxt.alignment = TextAlignmentOptions.Center;

            // 8. Bypass Fast Test Button
            GameObject directBtnObj = new GameObject("Btn_TestDirectRoom", typeof(RectTransform));
            directBtnObj.transform.SetParent(modalObj.transform, false);
            RectTransform dtRect = directBtnObj.GetComponent<RectTransform>();
            dtRect.anchorMin = new Vector2(0.5f, 1f);
            dtRect.anchorMax = new Vector2(0.5f, 1f);
            dtRect.pivot = new Vector2(0.5f, 1f);
            dtRect.anchoredPosition = new Vector2(0f, -370f);
            dtRect.sizeDelta = new Vector2(380f, 40f);

            Image dtImg = directBtnObj.AddComponent<Image>();
            dtImg.sprite = CreateRoundedBoxSprite(64, 10, new Color(0.07f, 0.14f, 0.22f, 0.8f), new Color(0.2f, 0.35f, 0.48f, 0.6f), 1f);
            dtImg.type = Image.Type.Sliced;

            Button dtBtn = directBtnObj.AddComponent<Button>();
            ColorBlock dcb = dtBtn.colors;
            dcb.normalColor = Color.white;
            dcb.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
            dcb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            dcb.selectedColor = Color.white;
            dtBtn.colors = dcb;
            directBtnObj.AddComponent<UIButtonHoverEffect>();

            GameObject dtTxtObj = new GameObject("Txt_Direct", typeof(RectTransform));
            dtTxtObj.transform.SetParent(directBtnObj.transform, false);
            RectTransform dttRect = dtTxtObj.GetComponent<RectTransform>();
            dttRect.anchorMin = Vector2.zero;
            dttRect.anchorMax = Vector2.one;
            dttRect.offsetMin = Vector2.zero;
            dttRect.offsetMax = Vector2.zero;
            TextMeshProUGUI dtTxt = dtTxtObj.AddComponent<TextMeshProUGUI>();
            if (fontBody != null) dtTxt.font = fontBody;
            dtTxt.text = "⚡ Go straight to the test room (No internet required)";
            dtTxt.fontSize = 12;
            dtTxt.fontStyle = FontStyles.Bold;
            dtTxt.color = new Color(0.58f, 0.64f, 0.72f, 0.9f);
            dtTxt.alignment = TextAlignmentOptions.Center;
        }

        // ─────────────────────────────────────────────────────────────────────
        // HÀM TIỆN ÍCH TẠO SPRITE PROCEDURAL & TẢI TÀI NGUYÊN
        // ─────────────────────────────────────────────────────────────────────

        private static void ApplyVietnameseFontsToAllTexts(GameObject root, TMP_FontAsset fontTitle, TMP_FontAsset fontBody)
        {
            if (root == null) return;
            var allTexts = root.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (var txt in allTexts)
            {
                if (txt == null) continue;
                string n = txt.gameObject.name.ToLower();
                string parentName = txt.transform.parent != null ? txt.transform.parent.name.ToLower() : "";

                bool isTitle = n.Contains("title") || n.Contains("header") || n.Contains("ready") 
                            || n.Contains("code") || n.Contains("badge") || parentName.Contains("btn")
                            || parentName.Contains("badge") || n.Contains("feedback") || n.Contains("name");

                if (isTitle && fontTitle != null)
                {
                    txt.font = fontTitle;
                }
                else if (fontBody != null)
                {
                    txt.font = fontBody;
                }

                // Luôn giữ enableWordWrapping = false cho tên người chơi và status để không bao giờ bị rớt dòng
            txt.textWrappingMode = TextWrappingModes.NoWrap;

                txt.SetAllDirty();
            }
        }

        private static TMP_FontAsset GetOrCreateAvoFontAsset(string ttfFileName, string targetAssetName)
        {
            string targetPath = $"Assets/Fonts/{targetAssetName}.asset";
            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(targetPath);
            if (fontAsset != null) return fontAsset;

            // Tìm theo tên asset trong dự án
            string[] guids = AssetDatabase.FindAssets($"{targetAssetName} t:TMP_FontAsset");
            if (guids.Length > 0)
            {
                string p = AssetDatabase.GUIDToAssetPath(guids[0]);
                var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(p);
                if (fa != null) return fa;
            }

            // Tìm bất kỳ font SVN-Avo nào đã tạo
            string searchWord = targetAssetName.ToLower().Contains("bold") ? "Avo bold" : "Avo";
            string[] avoGuids = AssetDatabase.FindAssets($"{searchWord} t:TMP_FontAsset");
            foreach (var g in avoGuids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(p);
                if (fa != null) return fa;
            }

            // Load Font TTF và tự động tạo Dynamic TMP_FontAsset chuẩn
            string ttfPath = $"Assets/Fonts/{ttfFileName}";
            Font font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null)
            {
                string[] fontGuids = AssetDatabase.FindAssets($"{Path.GetFileNameWithoutExtension(ttfFileName)} t:Font");
                if (fontGuids.Length > 0)
                {
                    ttfPath = AssetDatabase.GUIDToAssetPath(fontGuids[0]);
                    font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
                }
            }

            if (font != null)
            {
                fontAsset = TMP_FontAsset.CreateFontAsset(font);
                if (fontAsset != null)
                {
                    fontAsset.name = targetAssetName;
                    try
                    {
                        // Nạp toàn bộ ký tự tiếng Việt và chuyển sang STATIC ATLAS để không bị ghi đè khi Play mode
                        fontAsset.TryAddCharacters(Outbreak.EditorTools.ConvertFontsToStaticAtlas.FULL_VIETNAMESE_CHARACTERS);
                        fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;

                        AssetDatabase.CreateAsset(fontAsset, targetPath);
                        if (fontAsset.material != null)
                        {
                            fontAsset.material.name = targetAssetName + " Material";
                            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                        }
                        if (fontAsset.atlasTextures != null && fontAsset.atlasTextures.Length > 0 && fontAsset.atlasTextures[0] != null)
                        {
                            fontAsset.atlasTextures[0].name = targetAssetName + " Atlas";
                            AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
                        }
                        AssetDatabase.SaveAssets();
                        Debug.Log($"<color=#00FFA3>[OUTBREAK] Đã tự động tạo TMP Font Asset chuẩn tiếng Việt: {targetPath}</color>");
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogWarning($"[OUTBREAK] Sử dụng TMP_FontAsset in-memory: {ex.Message}");
                    }
                    return fontAsset;
                }
            }

            // Fallback nếu chưa có TTF
            TMP_FontAsset fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Nunito-VariableFont_wght SDF.asset");
            return fallback != null ? fallback : TMP_Settings.defaultFontAsset;
        }

        private static Sprite LoadSprite(string resourcePath)
        {
            Sprite spr = Resources.Load<Sprite>(resourcePath);
            if (spr != null) return spr;

            string assetPath = $"Assets/Resources/{resourcePath}.png";
            if (File.Exists(assetPath)) return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);

            assetPath = $"Assets/Resources/{resourcePath}.jpg";
            if (File.Exists(assetPath)) return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);

            switch (resourcePath)
            {
                case "UI/spr_icon_wifi":
                    return CreateWifiIconSprite();
                case "UI/spr_icon_lock":
                    return CreateLockIconSprite();
                case "UI/spr_icon_mail":
                    return CreateMailIconSprite();
                case "UI/spr_icon_coin":
                    return CreateCoinIconSprite();
                case "UI/spr_icon_skill":
                    return CreateSkillIconSprite();
                case "UI/spr_icon_settings":
                    return CreateSettingsIconSprite();
                default:
                    return null;
            }
        }

        private static Sprite CreateWifiIconSprite()
        {
            return CreateSimpleIconSprite("Assets/Resources/UI/spr_icon_wifi.png", (x, y, cx, cy) =>
            {
                float dist = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                if (dist > 26f) return Color.clear;
                return new Color(1f, 1f, 1f, 0.9f);
            });
        }

        private static Sprite CreateLockIconSprite()
        {
            return CreateSimpleIconSprite("Assets/Resources/UI/spr_icon_lock.png", (x, y, cx, cy) =>
            {
                float dx = x - cx;
                float dy = y - cy;
                bool body = Mathf.Abs(dx) <= 15f && Mathf.Abs(dy) <= 15f;
                bool shackle = Mathf.Abs(dx) <= 8f && dy <= -10f && Mathf.Sqrt(dx * dx + (dy + 18f) * (dy + 18f)) <= 14f;
                if (body || shackle) return new Color(1f, 1f, 1f, 1f);
                return Color.clear;
            });
        }

        private static Sprite CreateMailIconSprite()
        {
            return CreateSimpleIconSprite("Assets/Resources/UI/spr_icon_mail.png", (x, y, cx, cy) =>
            {
                float dx = x - cx;
                float dy = y - cy;
                bool envelope = Mathf.Abs(dx) <= 19f && Mathf.Abs(dy) <= 13f;
                bool fold = dx + dy <= 14f && dx - dy >= -14f;
                if (envelope && !fold) return new Color(1f, 1f, 1f, 1f);
                return Color.clear;
            });
        }

        private static Sprite CreateCoinIconSprite()
        {
            return CreateSimpleIconSprite("Assets/Resources/UI/spr_icon_coin.png", (x, y, cx, cy) =>
            {
                float dx = x - cx;
                float dy = y - cy;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                if (dist <= 16f) return new Color(1f, 0.85f, 0.28f, 1f);
                return Color.clear;
            });
        }

        private static Sprite CreateSkillIconSprite()
        {
            return CreateSimpleIconSprite("Assets/Resources/UI/spr_icon_skill.png", (x, y, cx, cy) =>
            {
                float dx = x - cx;
                float dy = y - cy;
                bool diag = Mathf.Abs(dx - dy) <= 5f || Mathf.Abs(dx + dy) <= 5f;
                if (Mathf.Abs(dx) <= 13f && Mathf.Abs(dy) <= 13f && diag) return new Color(1f, 1f, 1f, 1f);
                return Color.clear;
            });
        }

        private static Sprite CreateSettingsIconSprite()
        {
            return CreateSimpleIconSprite("Assets/Resources/UI/spr_icon_settings.png", (x, y, cx, cy) =>
            {
                float dx = x - cx;
                float dy = y - cy;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                if (dist <= 10f || (Mathf.Abs(dx) <= 2f || Mathf.Abs(dy) <= 2f)) return new Color(1f, 1f, 1f, 0.9f);
                return Color.clear;
            });
        }

        private static Sprite CreateSimpleIconSprite(string savePath, System.Func<int, int, float, float, Color> pixelPicker)
        {
            if (File.Exists(savePath))
            {
                var existing = AssetDatabase.LoadAssetAtPath<Sprite>(savePath);
                if (existing != null) return existing;
            }

            string dir = "Assets/Resources/UI";
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] px = new Color[size * size];
            float cx = size * 0.5f;
            float cy = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    px[y * size + x] = pixelPicker(x, y, cx, cy);
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(savePath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(savePath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(savePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(savePath);
        }

        private static Sprite LoadConceptSprite()
        {
            string path = "Assets/Textures/dark_stylized_lobby_1789972036003.jpg";
            if (File.Exists(path)) return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            return null;
        }

        private static Sprite CreateRoundedBoxSprite(int size, float cornerRadius, Color fill, Color border, float borderWidth)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];

            float r = cornerRadius;
            float minC = r;
            float maxC = size - r;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x, minC, maxC);
                    float cy = Mathf.Clamp(y, minC, maxC);
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));

                    Color c = Color.clear;
                    if (d <= r)
                    {
                        if (borderWidth > 0f && d >= (r - borderWidth))
                        {
                            float t = Mathf.Clamp01((r - d) / 1.0f);
                            c = Color.Lerp(border, fill, t);
                        }
                        else
                        {
                            c = fill;
                        }

                        // Anti-alias ở viền ngoài cùng
                        if (d > r - 1.0f)
                        {
                            float aa = Mathf.Clamp01(r - d);
                            c.a *= aa;
                        }
                    }
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(cornerRadius, cornerRadius, cornerRadius, cornerRadius));
        }

        private static Sprite CreateGlassCardSprite()
        {
            return CreateRoundedBoxSprite(64, 20, new Color(0.04f, 0.09f, 0.16f, 0.75f), new Color(0.0f, 0.95f, 1.0f, 0.85f), 1.8f);
        }

        private static Sprite CreatePillButtonSprite(Color color)
        {
            return CreateRoundedBoxSprite(64, 30, color, new Color(1f, 1f, 1f, 0.6f), 1.5f);
        }

        private static Sprite CreatePlaceholderMapThumb(string mapName)
        {
            int w = 128, h = 64;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color baseCol = mapName.Contains("Research") ? new Color(0.08f, 0.28f, 0.38f) : new Color(0.28f, 0.18f, 0.08f);
            Color[] pix = new Color[w * h];
            for (int i = 0; i < pix.Length; i++) pix[i] = baseCol;
            tex.SetPixels(pix);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        private static void BuildSettingsModal(Transform canvasRoot, TMP_FontAsset fontTitle, TMP_FontAsset fontBody)
        {
            Transform existing = canvasRoot.Find("Modal_Settings");
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            GameObject modalObj = new GameObject("Modal_Settings", typeof(RectTransform));
            modalObj.transform.SetParent(canvasRoot, false);
            modalObj.transform.SetAsLastSibling();

            RectTransform rt = modalObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            LobbySettingsModal settingsModal = modalObj.AddComponent<LobbySettingsModal>();
            settingsModal.EnsureUIStructure();
            modalObj.SetActive(false);
        }
    }
}

