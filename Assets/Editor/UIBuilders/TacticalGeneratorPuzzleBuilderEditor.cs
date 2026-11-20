#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Outbreak.Interaction.GeneratorPuzzle;

namespace Outbreak.UI.Editor
{
    /// <summary>
    /// Công cụ 1-Click nâng cấp toàn diện GeneratorPuzzleUI_Canvas theo phong cách Tactical Sci-Fi Terminal:
    /// - Menu: "Outbreak/UI/Build Tactical Generator Puzzle UI (1-Click)"
    /// - Đồng bộ bảng màu với Full Map & Tactical Player HUD:
    ///   + Deep Tactical Navy: #071522 (alpha 0.96)
    ///   + Inner Sub-Panel: #0B192C (alpha 0.92)
    ///   + Primary Cyan Border/Accents: #38BDF8, Highlight Cyan: #A5F3FC
    ///   + Emerald/Mint Success & Powered: #10B981
    ///   + Amber Objective/Warning: #F59E0B
    ///   + Danger/Overload Red: #EF4444
    ///   + Main Text: #EAF4F8, Sub Text: #9CA3AF
    /// - Tạo Tactical Header Bar, 4 góc cắt Chamfered Corner Accents, nút đóng [ESC] ĐÓNG gọn đẹp góc trên phải,
    ///   và nâng cấp toàn bộ 3 vòng chơi (Stage 1 Routing, Stage 2 Voltage, Stage 3 Frequency).
    /// </summary>
    public static class TacticalGeneratorPuzzleBuilderEditor
    {
        // Bảng màu Tactical Sci-Fi chuẩn
        public static readonly Color MainPanelBg = new Color(0.027f, 0.082f, 0.133f, 0.96f);       // #071522 (96% alpha)
        public static readonly Color SubPanelBg = new Color(0.043f, 0.098f, 0.173f, 0.92f);        // #0B192C (92% alpha)
        public static readonly Color DeepWellBg = new Color(0.020f, 0.051f, 0.090f, 0.96f);        // #050D17 (96% alpha)
        public static readonly Color HeaderBarBg = new Color(0.039f, 0.106f, 0.180f, 0.95f);       // #0A1B2E (95% alpha)
        public static readonly Color PrimaryCyan = new Color(0.220f, 0.741f, 0.973f, 1.00f);       // #38BDF8
        public static readonly Color BorderCyan = new Color(0.220f, 0.741f, 0.973f, 0.65f);        // #38BDF8 (65% alpha)
        public static readonly Color SubtleBorderCyan = new Color(0.220f, 0.741f, 0.973f, 0.35f);  // #38BDF8 (35% alpha)
        public static readonly Color HighlightCyan = new Color(0.647f, 0.953f, 0.988f, 1.00f);     // #A5F3FC
        public static readonly Color DimPipeCyan = new Color(0.278f, 0.416f, 0.510f, 1.00f);       // #476A82
        public static readonly Color EmeraldMint = new Color(0.063f, 0.725f, 0.506f, 1.00f);       // #10B981
        public static readonly Color PoweredTileBg = new Color(0.024f, 0.196f, 0.161f, 0.85f);     // #063229
        public static readonly Color SwitchOnBg = new Color(0.039f, 0.180f, 0.165f, 0.95f);        // #0A2E2A
        public static readonly Color SwitchOffLed = new Color(0.200f, 0.255f, 0.333f, 1.00f);      // #334155
        public static readonly Color AmberWarning = new Color(0.961f, 0.620f, 0.043f, 1.00f);      // #F59E0B
        public static readonly Color DangerRed = new Color(0.937f, 0.267f, 0.267f, 1.00f);         // #EF4444
        public static readonly Color CloseBtnBg = new Color(0.160f, 0.063f, 0.086f, 0.92f);        // #291016
        public static readonly Color MainTextWhite = new Color(0.918f, 0.957f, 0.973f, 1.00f);     // #EAF4F8
        public static readonly Color SubTextMuted = new Color(0.612f, 0.639f, 0.686f, 1.00f);      // #9CA3AF

        [MenuItem("Outbreak/UI/Build Tactical Generator Puzzle UI (1-Click)", false, 22)]
        public static void BuildTacticalGeneratorPuzzleUIInCurrentScene()
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            Debug.Log($"<color=#38BDF8>[TacticalGeneratorPuzzle] Bắt đầu nâng cấp GeneratorPuzzleUI_Canvas trong scene: {activeScene.name}...</color>");

            GeneratorPuzzleUI puzzleUI = Object.FindFirstObjectByType<GeneratorPuzzleUI>(FindObjectsInactive.Include);
            if (puzzleUI == null)
            {
                GameObject canvasObj = GameObject.Find("GeneratorPuzzleUI_Canvas");
                if (canvasObj != null)
                {
                    puzzleUI = canvasObj.GetComponentInChildren<GeneratorPuzzleUI>(true);
                }
            }

            if (puzzleUI == null)
            {
                Debug.LogError("<color=red>[TacticalGeneratorPuzzle] Không tìm thấy GeneratorPuzzleUI trong scene hiện tại!</color>");
                return;
            }

            Undo.SetCurrentGroupName("Build Tactical Generator Puzzle UI");
            int undoGroup = Undo.GetCurrentGroup();

            ApplyTacticalStyleToGeneratorPuzzle(puzzleUI);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(activeScene);
            Debug.Log("<color=#10B981>[TacticalGeneratorPuzzle] Hoàn tất 1-Click nâng cấp Tactical Generator Puzzle UI thành công!</color>");
        }

        public static void ApplyTacticalStyleToGeneratorPuzzle(GeneratorPuzzleUI puzzleUI)
        {
            if (puzzleUI == null) return;

            // 1. Nâng cấp Canvas cha (GeneratorPuzzleUI_Canvas)
            Canvas parentCanvas = puzzleUI.GetComponentInParent<Canvas>(true);
            if (parentCanvas != null)
            {
                Undo.RecordObject(parentCanvas, "Update GeneratorPuzzleUI_Canvas");
                parentCanvas.sortingOrder = 120;

                CanvasScaler scaler = parentCanvas.GetComponent<CanvasScaler>();
                if (scaler != null)
                {
                    Undo.RecordObject(scaler, "Update GeneratorPuzzleUI_Canvas Scaler");
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920f, 1080f);
                    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                    scaler.matchWidthOrHeight = 0.5f;
                }
            }

            // 2. Nâng cấp khung chính Panel_GeneratorPuzzle (980x650 Centered Tactical Frame)
            RectTransform panelRt = puzzleUI.GetComponent<RectTransform>();
            if (panelRt != null)
            {
                Undo.RecordObject(panelRt, "Update Panel_GeneratorPuzzle RectTransform");
                panelRt.anchorMin = new Vector2(0.5f, 0.5f);
                panelRt.anchorMax = new Vector2(0.5f, 0.5f);
                panelRt.pivot = new Vector2(0.5f, 0.5f);
                panelRt.anchoredPosition = Vector2.zero;
                panelRt.sizeDelta = new Vector2(980f, 650f);
            }

            Image panelImg = puzzleUI.GetComponent<Image>();
            if (panelImg == null) panelImg = Undo.AddComponent<Image>(puzzleUI.gameObject);
            else Undo.RecordObject(panelImg, "Update Panel_GeneratorPuzzle Image");
            panelImg.sprite = null;
            panelImg.color = MainPanelBg;
            panelImg.raycastTarget = true;

            EnsureOutline(puzzleUI.gameObject, BorderCyan, new Vector2(1.5f, -1.5f));

            // 3. Tạo Tactical Header Bar & 4 góc cắt Chamfered Corner Accents
            BuildTacticalHeaderAndCorners(puzzleUI.transform);

            // 4. Nâng cấp từng Vòng chơi (Stage 1, Stage 2, Stage 3)
            puzzleUI.AutoFindPanels();

            if (puzzleUI.routingPanel != null)
            {
                Stage1_Routing stage1 = puzzleUI.routingPanel.GetComponent<Stage1_Routing>();
                StyleStage1Routing(puzzleUI.routingPanel.transform, stage1);
            }

            if (puzzleUI.voltagePanel != null)
            {
                Stage2_Voltage stage2 = puzzleUI.voltagePanel.GetComponent<Stage2_Voltage>();
                StyleStage2Voltage(puzzleUI.voltagePanel.transform, stage2);
            }

            if (puzzleUI.frequencyPanel != null)
            {
                Stage3_Frequency stage3 = puzzleUI.frequencyPanel.GetComponent<Stage3_Frequency>();
                StyleStage3Frequency(puzzleUI.frequencyPanel.transform, stage3);
            }

            // 5. Nâng cấp nút Đóng (Btn_Close / Exit) ở góc trên phải
            StyleCloseButton(puzzleUI);

            EditorUtility.SetDirty(puzzleUI);
        }

        private static void BuildTacticalHeaderAndCorners(Transform rootPanel)
        {
            // Header Bar
            Transform headerTrans = rootPanel.Find("Tactical_Header_Bar");
            GameObject headerObj;
            if (headerTrans != null)
            {
                headerObj = headerTrans.gameObject;
            }
            else
            {
                headerObj = new GameObject("Tactical_Header_Bar", typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(headerObj, "Create Tactical_Header_Bar");
                headerObj.transform.SetParent(rootPanel, false);
                headerObj.transform.SetAsFirstSibling();
            }

            RectTransform hRt = headerObj.GetComponent<RectTransform>();
            Undo.RecordObject(hRt, "Update Tactical_Header_Bar RectTransform");
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = Vector2.zero;
            hRt.sizeDelta = new Vector2(0f, 56f);

            Image hImg = headerObj.GetComponent<Image>();
            if (hImg == null) hImg = Undo.AddComponent<Image>(headerObj);
            else Undo.RecordObject(hImg, "Update Tactical_Header_Bar Image");
            hImg.color = HeaderBarBg;
            hImg.raycastTarget = false;

            // Thanh viền sáng Cyan dưới đáy Header Bar
            CreateOrUpdateBar(
                headerObj.transform,
                "Header_Bottom_Line",
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0.5f, 0f),
                Vector2.zero,
                new Vector2(0f, 2f),
                BorderCyan);

            // Thanh nhấn Emerald góc trái Header
            CreateOrUpdateBar(
                headerObj.transform,
                "Header_Accent_Tag",
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(18f, 0f),
                new Vector2(6f, 26f),
                EmeraldMint);

            // Tiêu đề Terminal bên trái Header
            CreateOrUpdateTmpText(
                headerObj.transform,
                "Header_Terminal_Title",
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(34f, 0f),
                new Vector2(620f, 36f),
                "HỆ THỐNG KHỞI ĐỘNG MÁY PHÁT // BIO-LAB TERMINAL V3",
                17f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                MainTextWhite);

            // 4 Góc cắt Tactical Corner Accents
            Transform cornersTrans = rootPanel.Find("Tactical_Corner_Accents");
            GameObject cornersObj;
            if (cornersTrans != null)
            {
                cornersObj = cornersTrans.gameObject;
            }
            else
            {
                cornersObj = new GameObject("Tactical_Corner_Accents", typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(cornersObj, "Create Tactical_Corner_Accents");
                cornersObj.transform.SetParent(rootPanel, false);
            }

            RectTransform cRt = cornersObj.GetComponent<RectTransform>();
            Undo.RecordObject(cRt, "Update Tactical_Corner_Accents RectTransform");
            cRt.anchorMin = Vector2.zero;
            cRt.anchorMax = Vector2.one;
            cRt.pivot = new Vector2(0.5f, 0.5f);
            cRt.anchoredPosition = Vector2.zero;
            cRt.sizeDelta = Vector2.zero;

            // Top-Left (Emerald)
            CreateOrUpdateBar(cornersObj.transform, "Corner_TL_H", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(36f, 3f), EmeraldMint);
            CreateOrUpdateBar(cornersObj.transform, "Corner_TL_V", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(3f, 36f), EmeraldMint);

            // Top-Right (Cyan)
            CreateOrUpdateBar(cornersObj.transform, "Corner_TR_H", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(36f, 3f), PrimaryCyan);
            CreateOrUpdateBar(cornersObj.transform, "Corner_TR_V", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(3f, 36f), PrimaryCyan);

            // Bottom-Left (Cyan)
            CreateOrUpdateBar(cornersObj.transform, "Corner_BL_H", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, new Vector2(36f, 3f), PrimaryCyan);
            CreateOrUpdateBar(cornersObj.transform, "Corner_BL_V", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, new Vector2(3f, 36f), PrimaryCyan);

            // Bottom-Right (Emerald)
            CreateOrUpdateBar(cornersObj.transform, "Corner_BR_H", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(36f, 3f), EmeraldMint);
            CreateOrUpdateBar(cornersObj.transform, "Corner_BR_V", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(3f, 36f), EmeraldMint);
        }

        private static void StyleCloseButton(GeneratorPuzzleUI puzzleUI)
        {
            Button closeBtn = puzzleUI.closeButton;
            if (closeBtn == null)
            {
                Transform t = puzzleUI.transform.Find("Btn_Close");
                if (t == null) t = puzzleUI.transform.Find("Exit ");
                if (t == null) t = puzzleUI.transform.Find("Exit");
                if (t != null) closeBtn = t.GetComponent<Button>();
            }

            if (closeBtn == null) return;

            Undo.RecordObject(closeBtn.gameObject, "Rename Btn_Close");
            closeBtn.gameObject.name = "Btn_Close";
            closeBtn.transform.SetAsLastSibling();

            RectTransform btnRt = closeBtn.GetComponent<RectTransform>();
            if (btnRt != null)
            {
                Undo.RecordObject(btnRt, "Update Btn_Close RectTransform");
                btnRt.anchorMin = new Vector2(1f, 1f);
                btnRt.anchorMax = new Vector2(1f, 1f);
                btnRt.pivot = new Vector2(1f, 1f);
                btnRt.anchoredPosition = new Vector2(-18f, -11f);
                btnRt.sizeDelta = new Vector2(124f, 34f);
            }

            Image btnImg = closeBtn.GetComponent<Image>();
            if (btnImg != null)
            {
                Undo.RecordObject(btnImg, "Update Btn_Close Image");
                btnImg.sprite = null;
                btnImg.color = CloseBtnBg;
            }

            EnsureOutline(closeBtn.gameObject, new Color(0.937f, 0.267f, 0.267f, 0.75f), new Vector2(1.2f, -1.2f));

            TextMeshProUGUI btnTmp = closeBtn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (btnTmp != null)
            {
                Undo.RecordObject(btnTmp, "Update Btn_Close TMP");
                btnTmp.text = "[ESC] ĐÓNG";
                btnTmp.fontSize = 13f;
                btnTmp.fontStyle = FontStyles.Bold;
                btnTmp.alignment = TextAlignmentOptions.Center;
                btnTmp.color = MainTextWhite;
                btnTmp.raycastTarget = false;
            }

            puzzleUI.closeButton = closeBtn;
        }

        private static void StyleStage1Routing(Transform stage1Root, Stage1_Routing stage1)
        {
            RectTransform rt = stage1Root.GetComponent<RectTransform>();
            if (rt != null)
            {
                Undo.RecordObject(rt, "Update Panel_Stage1_Routing RectTransform");
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, -28f);
                rt.sizeDelta = new Vector2(0f, -56f);
            }

            // Tiêu đề Vòng 1
            CreateOrUpdateTmpText(
                stage1Root,
                "Stage1_Header_Title",
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -16f),
                new Vector2(680f, 34f),
                "VÒNG 1/3 // KHÔI PHỤC MẠCH DẪN NĂNG LƯỢNG",
                21f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                PrimaryCyan);

            CreateOrUpdateTmpText(
                stage1Root,
                "Stage1_SubTitle",
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -48f),
                new Vector2(680f, 22f),
                "XOAY CÁC ĐOẠN MẠCH ĐỂ KẾT NỐI DÒNG ĐIỆN TỪ NGUỒN [IN] TỚI ĐÍCH [OUT]",
                12.5f,
                FontStyles.Normal,
                TextAlignmentOptions.Center,
                SubTextMuted);

            Transform gridPipes = stage1Root.Find("Grid_Pipes");
            if (gridPipes != null)
            {
                RectTransform gridRt = gridPipes.GetComponent<RectTransform>();
                if (gridRt != null)
                {
                    Undo.RecordObject(gridRt, "Update Grid_Pipes RectTransform");
                    gridRt.anchorMin = new Vector2(0.5f, 0.5f);
                    gridRt.anchorMax = new Vector2(0.5f, 0.5f);
                    gridRt.pivot = new Vector2(0.5f, 0.5f);
                    gridRt.anchoredPosition = new Vector2(0f, -26f);
                    gridRt.sizeDelta = new Vector2(490f, 490f);
                }

                Image gridBg = gridPipes.GetComponent<Image>();
                if (gridBg == null) gridBg = Undo.AddComponent<Image>(gridPipes.gameObject);
                else Undo.RecordObject(gridBg, "Update Grid_Pipes Background");
                gridBg.color = DeepWellBg;
                gridBg.raycastTarget = false;

                EnsureOutline(gridPipes.gameObject, SubtleBorderCyan, new Vector2(1.5f, -1.5f));

                GridLayoutGroup glg = gridPipes.GetComponent<GridLayoutGroup>();
                if (glg != null)
                {
                    Undo.RecordObject(glg, "Update Grid_Pipes GridLayoutGroup");
                    glg.cellSize = new Vector2(84f, 84f);
                    glg.spacing = new Vector2(8f, 8f);
                    glg.childAlignment = TextAnchor.MiddleCenter;
                }
            }

            if (stage1 != null)
            {
                Undo.RecordObject(stage1, "Update Stage1_Routing Tiles");
                stage1.CollectTilesFromHierarchy();
                if (stage1.allTiles != null)
                {
                    for (int i = 0; i < stage1.allTiles.Length; i++)
                    {
                        PipeTile tile = stage1.allTiles[i];
                        if (tile == null) continue;

                        Undo.RecordObject(tile, $"Update PipeTile {i} Tactical Colors");
                        tile.defaultColor = DimPipeCyan;
                        tile.poweredColor = EmeraldMint;
                        tile.startColor = EmeraldMint;
                        tile.endColor = AmberWarning;
                        tile.isStartPoint = (i == 0);
                        tile.isEndPoint = (i == stage1.allTiles.Length - 1);

                        EnsureOutline(tile.gameObject, new Color(0.220f, 0.741f, 0.973f, 0.22f), new Vector2(1f, -1f));
                        tile.UpdateVisual();
                        EditorUtility.SetDirty(tile);
                    }
                }
                EditorUtility.SetDirty(stage1);
            }
        }

        private static void StyleStage2Voltage(Transform stage2Root, Stage2_Voltage stage2)
        {
            RectTransform rt = stage2Root.GetComponent<RectTransform>();
            if (rt != null)
            {
                Undo.RecordObject(rt, "Update Panel_Stage2_Voltage RectTransform");
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, -28f);
                rt.sizeDelta = new Vector2(0f, -56f);
            }

            if (stage2 != null)
            {
                Undo.RecordObject(stage2, "Update Stage2_Voltage Colors");
                stage2.normalUnderColor = AmberWarning;
                stage2.balancedGreenColor = EmeraldMint;
                stage2.overloadRedColor = DangerRed;
            }

            // 1. Header_Title
            Transform titleTrans = stage2Root.Find("Header_Title");
            if (titleTrans != null)
            {
                RectTransform tRt = titleTrans.GetComponent<RectTransform>();
                if (tRt != null)
                {
                    Undo.RecordObject(tRt, "Update Stage2 Header_Title RT");
                    tRt.anchorMin = new Vector2(0.5f, 1f);
                    tRt.anchorMax = new Vector2(0.5f, 1f);
                    tRt.anchoredPosition = new Vector2(0f, -34f);
                    tRt.sizeDelta = new Vector2(680f, 42f);
                }
                TextMeshProUGUI tmp = titleTrans.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    Undo.RecordObject(tmp, "Update Stage2 Header_Title TMP");
                    tmp.text = "VÒNG 2/3 // CÂN BẰNG ĐIỆN ÁP MÁY PHÁT (220V)";
                    tmp.fontSize = 21f;
                    tmp.color = PrimaryCyan;
                }
            }

            // 2. Panel_Meter
            Transform meterTrans = stage2Root.Find("Panel_Meter");
            if (meterTrans != null)
            {
                RectTransform mRt = meterTrans.GetComponent<RectTransform>();
                if (mRt != null)
                {
                    Undo.RecordObject(mRt, "Update Stage2 Panel_Meter RT");
                    mRt.anchorMin = new Vector2(0.5f, 1f);
                    mRt.anchorMax = new Vector2(0.5f, 1f);
                    mRt.anchoredPosition = new Vector2(0f, -135f);
                    mRt.sizeDelta = new Vector2(680f, 140f);
                }
                Image mImg = meterTrans.GetComponent<Image>();
                if (mImg != null)
                {
                    Undo.RecordObject(mImg, "Update Stage2 Panel_Meter Image");
                    mImg.color = SubPanelBg;
                }
                EnsureOutline(meterTrans.gameObject, SubtleBorderCyan, new Vector2(1.2f, -1.2f));

                // Đảm bảo Box_ActualVoltage tồn tại để hiển thị số điện áp hiện tại
                Transform actBoxTrans = meterTrans.Find("Box_ActualVoltage");
                GameObject actBoxObj = actBoxTrans != null ? actBoxTrans.gameObject : new GameObject("Box_ActualVoltage", typeof(RectTransform), typeof(Image));
                if (actBoxTrans == null) Undo.RegisterCreatedObjectUndo(actBoxObj, "Create Box_ActualVoltage");
                actBoxObj.transform.SetParent(meterTrans, false);
                RectTransform actRt = actBoxObj.GetComponent<RectTransform>();
                Undo.RecordObject(actRt, "Update Box_ActualVoltage RT");
                actRt.anchorMin = new Vector2(0.5f, 1f);
                actRt.anchorMax = new Vector2(0.5f, 1f);
                actRt.anchoredPosition = new Vector2(-145f, -48f);
                actRt.sizeDelta = new Vector2(200f, 54f);
                Image actBg = actBoxObj.GetComponent<Image>();
                actBg.color = DeepWellBg;
                EnsureOutline(actBoxObj, SubtleBorderCyan, new Vector2(1f, -1f));

                CreateOrUpdateTmpText(
                    actBoxObj.transform,
                    "SubLabel",
                    new Vector2(0f, 1f),
                    new Vector2(1f, 1f),
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -8f),
                    new Vector2(0f, 14f),
                    "ĐIỆN ÁP HIỆN TẠI (ACTUAL)",
                    9.5f,
                    FontStyles.Bold,
                    TextAlignmentOptions.Center,
                    SubTextMuted);

                TextMeshProUGUI curVoltTmp = CreateOrUpdateTmpText(
                    actBoxObj.transform,
                    "Text_CurrentVoltage",
                    Vector2.zero,
                    Vector2.one,
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -6f),
                    Vector2.zero,
                    "0 V",
                    28f,
                    FontStyles.Bold,
                    TextAlignmentOptions.Center,
                    AmberWarning);

                if (stage2 != null) stage2.currentVoltageTmp = curVoltTmp;

                // Box_TargetVoltage
                Transform tgtBoxTrans = meterTrans.Find("Box_TargetVoltage");
                if (tgtBoxTrans != null)
                {
                    RectTransform tgtRt = tgtBoxTrans.GetComponent<RectTransform>();
                    if (tgtRt != null)
                    {
                        Undo.RecordObject(tgtRt, "Update Box_TargetVoltage RT");
                        tgtRt.anchoredPosition = new Vector2(145f, -48f);
                        tgtRt.sizeDelta = new Vector2(200f, 54f);
                    }
                    Image tgtBg = tgtBoxTrans.GetComponent<Image>();
                    if (tgtBg != null)
                    {
                        Undo.RecordObject(tgtBg, "Update Box_TargetVoltage Image");
                        tgtBg.color = DeepWellBg;
                    }
                    EnsureOutline(tgtBoxTrans.gameObject, SubtleBorderCyan, new Vector2(1f, -1f));

                    Transform tgtText = tgtBoxTrans.Find("Text_TargetVoltage");
                    if (tgtText != null)
                    {
                        TextMeshProUGUI tTmp = tgtText.GetComponent<TextMeshProUGUI>();
                        if (tTmp != null)
                        {
                            Undo.RecordObject(tTmp, "Update Text_TargetVoltage TMP");
                            tTmp.color = PrimaryCyan;
                            if (stage2 != null) stage2.targetVoltageTmp = tTmp;
                        }
                    }
                }
            }

            // 3. Panel_StatusCard & Stabilize
            Transform statusTrans = stage2Root.Find("Panel_StatusCard");
            if (statusTrans != null)
            {
                RectTransform sRt = statusTrans.GetComponent<RectTransform>();
                if (sRt != null)
                {
                    Undo.RecordObject(sRt, "Update Stage2 Panel_StatusCard RT");
                    sRt.anchoredPosition = new Vector2(0f, -230f);
                    sRt.sizeDelta = new Vector2(680f, 34f);
                }
                Image sImg = statusTrans.GetComponent<Image>();
                if (sImg != null)
                {
                    Undo.RecordObject(sImg, "Update Stage2 Panel_StatusCard Image");
                    sImg.color = DeepWellBg;
                }
                EnsureOutline(statusTrans.gameObject, SubtleBorderCyan, new Vector2(1f, -1f));
            }

            Transform stabTrans = stage2Root.Find("Slider_Stabilize");
            if (stabTrans != null)
            {
                RectTransform stRt = stabTrans.GetComponent<RectTransform>();
                if (stRt != null)
                {
                    Undo.RecordObject(stRt, "Update Stage2 Slider_Stabilize RT");
                    stRt.anchoredPosition = new Vector2(0f, -260f);
                    stRt.sizeDelta = new Vector2(500f, 10f);
                }
            }

            Transform stabTxtTrans = stage2Root.Find("Text_StabilizeCountdown");
            if (stabTxtTrans != null)
            {
                RectTransform stTxtRt = stabTxtTrans.GetComponent<RectTransform>();
                if (stTxtRt != null)
                {
                    Undo.RecordObject(stTxtRt, "Update Stage2 Text_StabilizeCountdown RT");
                    stTxtRt.anchoredPosition = new Vector2(0f, -278f);
                }
            }

            // 4. Container_Switches & 6 VoltageSwitch
            Transform contTrans = stage2Root.Find("Container_Switches");
            if (contTrans != null)
            {
                RectTransform cRt = contTrans.GetComponent<RectTransform>();
                if (cRt != null)
                {
                    Undo.RecordObject(cRt, "Update Container_Switches RT");
                    cRt.anchorMin = new Vector2(0.5f, 0f);
                    cRt.anchorMax = new Vector2(0.5f, 0f);
                    cRt.anchoredPosition = new Vector2(0f, 148f);
                    cRt.sizeDelta = new Vector2(680f, 230f);
                }

                GridLayoutGroup glg = contTrans.GetComponent<GridLayoutGroup>();
                if (glg != null)
                {
                    Undo.RecordObject(glg, "Update Container_Switches GridLayoutGroup");
                    glg.cellSize = new Vector2(205f, 96f);
                    glg.spacing = new Vector2(24f, 18f);
                }
            }

            if (stage2 != null)
            {
                stage2.CollectSwitches();
                if (stage2.switches != null)
                {
                    foreach (var sw in stage2.switches)
                    {
                        if (sw == null) continue;
                        Undo.RecordObject(sw, $"Update {sw.name} Tactical Colors");
                        sw.onLedColor = EmeraldMint;
                        sw.offLedColor = SwitchOffLed;
                        sw.onBgColor = SwitchOnBg;
                        sw.offBgColor = SubPanelBg;
                        EnsureOutline(sw.gameObject, SubtleBorderCyan, new Vector2(1.2f, -1.2f));
                        sw.EnsureVisuals();
                        if (sw.labelTmp != null) sw.labelTmp.color = MainTextWhite;
                        sw.UpdateVisual();
                        EditorUtility.SetDirty(sw);
                    }
                }
                EditorUtility.SetDirty(stage2);
            }
        }

        private static void StyleStage3Frequency(Transform stage3Root, Stage3_Frequency stage3)
        {
            RectTransform rt = stage3Root.GetComponent<RectTransform>();
            if (rt != null)
            {
                Undo.RecordObject(rt, "Update Panel_Stage3_Frequency RectTransform");
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, -28f);
                rt.sizeDelta = new Vector2(0f, -56f);
            }

            if (stage3 != null)
            {
                Undo.RecordObject(stage3, "Update Stage3_Frequency Colors");
                stage3.targetWaveColor = new Color(0.220f, 0.741f, 0.973f, 0.70f);
                stage3.playerOffColor = DangerRed;
                stage3.playerNearColor = AmberWarning;
                stage3.playerSyncColor = EmeraldMint;
            }

            // 1. Header_Title
            Transform titleTrans = stage3Root.Find("Header_Title");
            if (titleTrans != null)
            {
                RectTransform tRt = titleTrans.GetComponent<RectTransform>();
                if (tRt != null)
                {
                    Undo.RecordObject(tRt, "Update Stage3 Header_Title RT");
                    tRt.anchorMin = new Vector2(0.5f, 1f);
                    tRt.anchorMax = new Vector2(0.5f, 1f);
                    tRt.anchoredPosition = new Vector2(0f, -34f);
                    tRt.sizeDelta = new Vector2(680f, 42f);
                }
                TextMeshProUGUI tmp = titleTrans.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    Undo.RecordObject(tmp, "Update Stage3 Header_Title TMP");
                    tmp.text = "VÒNG 3/3 // ĐỒNG BỘ TẦN SỐ SÓNG MÁY PHÁT";
                    tmp.fontSize = 21f;
                    tmp.color = PrimaryCyan;
                }
            }

            // 2. Panel_Oscilloscope
            Transform oscTrans = stage3Root.Find("Panel_Oscilloscope");
            if (oscTrans != null)
            {
                RectTransform oRt = oscTrans.GetComponent<RectTransform>();
                if (oRt != null)
                {
                    Undo.RecordObject(oRt, "Update Panel_Oscilloscope RT");
                    oRt.anchoredPosition = new Vector2(0f, -160f);
                    oRt.sizeDelta = new Vector2(680f, 195f);
                }
                Image oImg = oscTrans.GetComponent<Image>();
                if (oImg != null)
                {
                    Undo.RecordObject(oImg, "Update Panel_Oscilloscope Image");
                    oImg.color = DeepWellBg;
                }
                EnsureOutline(oscTrans.gameObject, SubtleBorderCyan, new Vector2(1.5f, -1.5f));

                Transform crtLabel = oscTrans.Find("CRT_Label");
                if (crtLabel != null)
                {
                    TextMeshProUGUI cTmp = crtLabel.GetComponent<TextMeshProUGUI>();
                    if (cTmp != null)
                    {
                        Undo.RecordObject(cTmp, "Update CRT_Label TMP");
                        cTmp.color = EmeraldMint;
                    }
                }
            }

            // 3. Panel_StatusCard & Stabilize
            Transform statusTrans = stage3Root.Find("Panel_StatusCard");
            if (statusTrans != null)
            {
                RectTransform sRt = statusTrans.GetComponent<RectTransform>();
                if (sRt != null)
                {
                    Undo.RecordObject(sRt, "Update Stage3 Panel_StatusCard RT");
                    sRt.anchoredPosition = new Vector2(0f, -278f);
                    sRt.sizeDelta = new Vector2(680f, 34f);
                }
                Image sImg = statusTrans.GetComponent<Image>();
                if (sImg != null)
                {
                    Undo.RecordObject(sImg, "Update Stage3 Panel_StatusCard Image");
                    sImg.color = DeepWellBg;
                }
                EnsureOutline(statusTrans.gameObject, SubtleBorderCyan, new Vector2(1f, -1f));
            }

            Transform stabTrans = stage3Root.Find("Slider_Stabilize");
            if (stabTrans != null)
            {
                RectTransform stRt = stabTrans.GetComponent<RectTransform>();
                if (stRt != null)
                {
                    Undo.RecordObject(stRt, "Update Stage3 Slider_Stabilize RT");
                    stRt.anchoredPosition = new Vector2(0f, -306f);
                    stRt.sizeDelta = new Vector2(500f, 10f);
                }
            }

            Transform stabTxtTrans = stage3Root.Find("Text_StabilizeCountdown");
            if (stabTxtTrans != null)
            {
                RectTransform stTxtRt = stabTxtTrans.GetComponent<RectTransform>();
                if (stTxtRt != null)
                {
                    Undo.RecordObject(stTxtRt, "Update Stage3 Text_StabilizeCountdown RT");
                    stTxtRt.anchoredPosition = new Vector2(0f, -324f);
                }
            }

            // 4. Panel_Controls
            Transform ctrlTrans = stage3Root.Find("Panel_Controls");
            if (ctrlTrans != null)
            {
                RectTransform cRt = ctrlTrans.GetComponent<RectTransform>();
                if (cRt != null)
                {
                    Undo.RecordObject(cRt, "Update Stage3 Panel_Controls RT");
                    cRt.anchorMin = new Vector2(0.5f, 0f);
                    cRt.anchorMax = new Vector2(0.5f, 0f);
                    cRt.anchoredPosition = new Vector2(0f, 115f);
                    cRt.sizeDelta = new Vector2(680f, 145f);
                }
                Image cImg = ctrlTrans.GetComponent<Image>();
                if (cImg != null)
                {
                    Undo.RecordObject(cImg, "Update Stage3 Panel_Controls Image");
                    cImg.color = SubPanelBg;
                }
                EnsureOutline(ctrlTrans.gameObject, SubtleBorderCyan, new Vector2(1.2f, -1.2f));

                StyleStage3ControlRow(ctrlTrans.Find("Row_Frequency"), PrimaryCyan);
                StyleStage3ControlRow(ctrlTrans.Find("Row_Amplitude"), EmeraldMint);
            }

            if (stage3 != null)
            {
                stage3.AutoWireComponents();
                EditorUtility.SetDirty(stage3);
            }
        }

        private static void StyleStage3ControlRow(Transform rowTrans, Color fillAccentColor)
        {
            if (rowTrans == null) return;

            RectTransform rRt = rowTrans.GetComponent<RectTransform>();
            if (rRt != null)
            {
                Undo.RecordObject(rRt, $"Update {rowTrans.name} RT");
                rRt.sizeDelta = new Vector2(620f, 42f);
            }

            Transform lbl = rowTrans.Find("Label");
            if (lbl != null)
            {
                TextMeshProUGUI lTmp = lbl.GetComponent<TextMeshProUGUI>();
                if (lTmp != null)
                {
                    Undo.RecordObject(lTmp, "Update Control Row Label");
                    lTmp.color = MainTextWhite;
                    lTmp.fontStyle = FontStyles.Bold;
                }
            }

            foreach (string btnName in new[] { "Btn_Minus", "Btn_Plus" })
            {
                Transform btnTrans = rowTrans.Find(btnName);
                if (btnTrans != null)
                {
                    Image bImg = btnTrans.GetComponent<Image>();
                    if (bImg != null)
                    {
                        Undo.RecordObject(bImg, $"Update {btnName} Image");
                        bImg.color = DeepWellBg;
                    }
                    EnsureOutline(btnTrans.gameObject, BorderCyan, new Vector2(1f, -1f));
                    TextMeshProUGUI bTmp = btnTrans.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (bTmp != null)
                    {
                        Undo.RecordObject(bTmp, $"Update {btnName} Text");
                        bTmp.color = HighlightCyan;
                    }
                }
            }

            Transform sliderTrans = rowTrans.Find("Slider");
            if (sliderTrans != null)
            {
                Transform bgTrans = sliderTrans.Find("Background");
                if (bgTrans != null)
                {
                    Image bgImg = bgTrans.GetComponent<Image>();
                    if (bgImg != null)
                    {
                        Undo.RecordObject(bgImg, "Update Slider Background");
                        bgImg.color = DeepWellBg;
                    }
                }

                Transform fillTrans = sliderTrans.Find("Fill Area/Fill");
                if (fillTrans != null)
                {
                    Image fillImg = fillTrans.GetComponent<Image>();
                    if (fillImg != null)
                    {
                        Undo.RecordObject(fillImg, "Update Slider Fill");
                        fillImg.color = fillAccentColor;
                    }
                }
            }

            Transform valTrans = rowTrans.Find("Text_Value");
            if (valTrans != null)
            {
                TextMeshProUGUI vTmp = valTrans.GetComponent<TextMeshProUGUI>();
                if (vTmp != null)
                {
                    Undo.RecordObject(vTmp, "Update Text_Value");
                    vTmp.color = fillAccentColor;
                }
            }
        }

        private static void EnsureOutline(GameObject obj, Color color, Vector2 distance)
        {
            if (obj == null) return;
            Outline outline = obj.GetComponent<Outline>();
            if (outline == null) outline = Undo.AddComponent<Outline>(obj);
            else Undo.RecordObject(outline, $"Update {obj.name} Outline");
            outline.effectColor = color;
            outline.effectDistance = distance;
            outline.useGraphicAlpha = false;
        }

        private static void CreateOrUpdateBar(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            Color color)
        {
            Transform child = parent.Find(name);
            GameObject obj;
            if (child != null)
            {
                obj = child.gameObject;
            }
            else
            {
                obj = new GameObject(name, typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(obj, $"Create {name}");
                obj.transform.SetParent(parent, false);
            }

            RectTransform rt = obj.GetComponent<RectTransform>();
            Undo.RecordObject(rt, $"Update {name} RectTransform");
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Image img = obj.GetComponent<Image>();
            if (img == null) img = Undo.AddComponent<Image>(obj);
            else Undo.RecordObject(img, $"Update {name} Image");
            img.color = color;
            img.raycastTarget = false;
        }

        private static TextMeshProUGUI CreateOrUpdateTmpText(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            string text,
            float fontSize,
            FontStyles fontStyle,
            TextAlignmentOptions alignment,
            Color color)
        {
            Transform child = parent.Find(name);
            GameObject obj;
            if (child != null)
            {
                obj = child.gameObject;
            }
            else
            {
                obj = new GameObject(name, typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(obj, $"Create {name}");
                obj.transform.SetParent(parent, false);
            }

            RectTransform rt = obj.GetComponent<RectTransform>();
            Undo.RecordObject(rt, $"Update {name} RectTransform");
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
            if (tmp == null) tmp = Undo.AddComponent<TextMeshProUGUI>(obj);
            else Undo.RecordObject(tmp, $"Update {name} TMP");
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = fontStyle;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
#endif
