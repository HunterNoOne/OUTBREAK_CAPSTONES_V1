using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

namespace Outbreak.CircuitMinigame.Editor
{
    /// <summary>
    /// Công cụ 1-Click Auto-Builder giao diện Minigame Mạch Điện chuẩn phong cách Marvel's Spider-Man:
    /// - Hộp số điện áp Sci-Fi [ VOLTAGE: 8 ] và [ TARGET: 5 ] hai bên
    /// - 5 vạch LED trạng thái ở giữa (INCORRECT VOLTAGE / CIRCUIT COMPLETE)
    /// - Lưới mạch điện bát giác (Octagon Plates) viền kim loại 4 ốc vít
    /// - Rãnh mạch điện (Dual-rail PCB Traces) có lõi neon và mũi tên định hướng >>
    /// - Huy hiệu biến áp tròn (+3, -4) và mô-đun pin nguồn [ ⚡ ], chip đích
    /// </summary>
    [CustomEditor(typeof(CircuitMinigameManager))]
    public class CircuitCanvasBuilderEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            CircuitMinigameManager manager = (CircuitMinigameManager)target;

            EditorGUILayout.Space(15);
            EditorGUILayout.LabelField("⚡ Marvel's Spider-Man Style 1-Click Builder", EditorStyles.boldLabel);

            GUI.backgroundColor = new Color(0.1f, 0.85f, 0.55f, 1f);
            if (GUILayout.Button("🚀 DỰNG GIAO DIỆN SPIDER-MAN LAB (1-Click Auto-Build UI)", GUILayout.Height(42)))
            {
                BuildFullCircuitUI(manager.gameObject);
            }

            EditorGUILayout.Space(8);
            GUI.backgroundColor = new Color(0.3f, 0.75f, 1f, 1f);
            if (GUILayout.Button("📦 TẠO TRỌN BỘ 5 MÀN CHƠI (LEVEL POOL + KHAY TỰ GHÉP)", GUILayout.Height(36)))
            {
                GenerateSampleLevelPool();
            }

            GUI.backgroundColor = Color.white;
        }

        [MenuItem("Outbreak/⚡ Circuit Minigame/Tạo Trọn Bộ 5 Màn Chơi (Level Pool + Khay Tự Ghép)", false, 20)]
        public static void GenerateSampleLevelPoolMenuItem()
        {
            GenerateSampleLevelPool();
        }

        [MenuItem("GameObject/UI/Outbreak - Tạo Bảng Mạch Điều Áp (Circuit Canvas)", false, 10)]
        public static void CreateCircuitCanvasMenuItem(MenuCommand menuCommand)
        {
            GameObject contextGo = menuCommand.context as GameObject;
            BuildFullCircuitUI(contextGo);
        }

        public static GameObject BuildFullCircuitUI(GameObject parentOrExisting = null)
        {
            GameObject rootGo = null;

            if (parentOrExisting != null && parentOrExisting.GetComponent<CircuitMinigameManager>() != null)
            {
                rootGo = parentOrExisting;
            }
            else
            {
                rootGo = new GameObject("CircuitMinigameCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
                if (parentOrExisting != null)
                {
                    GameObjectUtility.SetParentAndAlign(rootGo, parentOrExisting);
                }
                Undo.RegisterCreatedObjectUndo(rootGo, "Create Circuit Minigame Canvas");
            }

            // 1. Canvas & CanvasScaler (1920x1080 Match 0.5)
            Canvas canvas = rootGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 50;

            CanvasScaler scaler = rootGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var manager = rootGo.GetComponent<CircuitMinigameManager>() ?? rootGo.AddComponent<CircuitMinigameManager>();
            manager.mainCanvas = rootGo;

            // 2. Dim Background (Đen mờ phủ toàn màn hình)
            Transform dimTrans = rootGo.transform.Find("DimBackground");
            GameObject dimGo = dimTrans != null ? dimTrans.gameObject : new GameObject("DimBackground", typeof(RectTransform), typeof(Image));
            dimGo.transform.SetParent(rootGo.transform, false);
            RectTransform dimRt = dimGo.GetComponent<RectTransform>();
            StretchAll(dimRt);
            Image dimImg = dimGo.GetComponent<Image>();
            dimImg.color = new Color(0.02f, 0.05f, 0.08f, 0.88f); // Blueprint Dark
            dimImg.raycastTarget = true;

            // 3. Main Panel (Khung trung tâm chuẩn Sci-Fi)
            Transform panelTrans = rootGo.transform.Find("MainCircuitPanel");
            GameObject panelGo = panelTrans != null ? panelTrans.gameObject : new GameObject("MainCircuitPanel", typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(rootGo.transform, false);
            RectTransform panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.sizeDelta = new Vector2(880, 920);
            panelRt.anchoredPosition = Vector2.zero;
            Image panelImg = panelGo.GetComponent<Image>();
            panelImg.color = new Color(0.04f, 0.08f, 0.12f, 0.98f); // Cyan Slate Base

            // Nút Close [X] ở góc trên phải
            Transform closeBtnTrans = panelGo.transform.Find("Btn_Close");
            GameObject closeBtnGo = closeBtnTrans != null ? closeBtnTrans.gameObject : new GameObject("Btn_Close", typeof(RectTransform), typeof(Image), typeof(Button));
            closeBtnGo.transform.SetParent(panelGo.transform, false);
            RectTransform closeBtnRt = closeBtnGo.GetComponent<RectTransform>();
            closeBtnRt.anchorMin = new Vector2(1f, 1f);
            closeBtnRt.anchorMax = new Vector2(1f, 1f);
            closeBtnRt.pivot = new Vector2(1f, 1f);
            closeBtnRt.sizeDelta = new Vector2(36, 36);
            closeBtnRt.anchoredPosition = new Vector2(-15, -15);
            closeBtnGo.GetComponent<Image>().color = new Color(0.85f, 0.22f, 0.25f, 0.85f);
            CreateTMPText(closeBtnGo.transform, "Text", "✕", 20, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            Button closeBtn = closeBtnGo.GetComponent<Button>();
            manager.closeButton = closeBtn;

            // 3.5. Stage Indicator Badge (VÒNG 1 / 3)
            Transform stageTrans = panelGo.transform.Find("StageIndicatorBadge");
            GameObject stageGo = stageTrans != null ? stageTrans.gameObject : new GameObject("StageIndicatorBadge", typeof(RectTransform), typeof(Image));
            stageGo.transform.SetParent(panelGo.transform, false);
            RectTransform stageRt = stageGo.GetComponent<RectTransform>();
            stageRt.anchorMin = new Vector2(0.5f, 1f);
            stageRt.anchorMax = new Vector2(0.5f, 1f);
            stageRt.pivot = new Vector2(0.5f, 1f);
            stageRt.sizeDelta = new Vector2(240, 26);
            stageRt.anchoredPosition = new Vector2(0, -8);
            Image stageImg = stageGo.GetComponent<Image>();
            stageImg.sprite = CircuitProceduralTextures.GetBracketBox();
            stageImg.type = Image.Type.Sliced;
            stageImg.color = new Color(0.08f, 0.22f, 0.32f, 0.95f);

            Transform stageTxtTrans = stageGo.transform.Find("StageText");
            TextMeshProUGUI stageTmp = stageTxtTrans != null ? stageTxtTrans.GetComponent<TextMeshProUGUI>() : CreateTMPText(stageGo.transform, "StageText", "◆ VÒNG 1 / 3 ◆", 12, FontStyles.Bold, new Color(0f, 1f, 0.65f, 1f), TextAlignmentOptions.Center);
            RectTransform stageTxtRt = stageTmp.GetComponent<RectTransform>();
            StretchAll(stageTxtRt);
            manager.stageIndicatorText = stageTmp;

            // 4. Header Spider-Man Style (Voltage Box Trái - LED Center - Target Box Phải)
            Transform headerTrans = panelGo.transform.Find("SpiderManHeader");
            GameObject headerGo = headerTrans != null ? headerTrans.gameObject : new GameObject("SpiderManHeader", typeof(RectTransform), typeof(CircuitVoltageGaugeUI));
            headerGo.transform.SetParent(panelGo.transform, false);
            RectTransform headerRt = headerGo.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0.5f, 1f);
            headerRt.anchorMax = new Vector2(0.5f, 1f);
            headerRt.pivot = new Vector2(0.5f, 1f);
            headerRt.sizeDelta = new Vector2(800, 110);
            headerRt.anchoredPosition = new Vector2(0, -36);

            var gaugeUI = headerGo.GetComponent<CircuitVoltageGaugeUI>();
            manager.voltageGaugeUI = gaugeUI;

            // ── Left: VOLTAGE BOX [ 8 ] ──
            GameObject voltBoxGo = new GameObject("VoltageBox", typeof(RectTransform), typeof(Image));
            voltBoxGo.transform.SetParent(headerGo.transform, false);
            RectTransform vbRt = voltBoxGo.GetComponent<RectTransform>();
            vbRt.anchorMin = new Vector2(0f, 0.5f);
            vbRt.anchorMax = new Vector2(0f, 0.5f);
            vbRt.pivot = new Vector2(0f, 0.5f);
            vbRt.sizeDelta = new Vector2(130, 90);
            vbRt.anchoredPosition = new Vector2(20, 0);
            Image vbImg = voltBoxGo.GetComponent<Image>();
            vbImg.sprite = CircuitProceduralTextures.GetBracketBox();
            vbImg.type = Image.Type.Sliced;
            vbImg.color = Color.white;

            var voltLabel = CreateTMPText(voltBoxGo.transform, "Label", "VOLTAGE", 12, FontStyles.Bold, new Color(0.45f, 0.70f, 0.85f), TextAlignmentOptions.Center);
            RectTransform vlRt = voltLabel.GetComponent<RectTransform>();
            vlRt.anchorMin = new Vector2(0f, 1f);
            vlRt.anchorMax = new Vector2(1f, 1f);
            vlRt.anchoredPosition = new Vector2(0, -16);

            var voltVal = CreateTMPText(voltBoxGo.transform, "Value", "8", 44, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            RectTransform vvRt = voltVal.GetComponent<RectTransform>();
            vvRt.anchorMin = new Vector2(0f, 0f);
            vvRt.anchorMax = new Vector2(1f, 1f);
            vvRt.anchoredPosition = new Vector2(0, -10);
            gaugeUI.voltageHeaderValueText = voltVal;

            // ── Right: TARGET BOX [ 5 ] ──
            GameObject tgtBoxGo = new GameObject("TargetBox", typeof(RectTransform), typeof(Image));
            tgtBoxGo.transform.SetParent(headerGo.transform, false);
            RectTransform tbRt = tgtBoxGo.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(1f, 0.5f);
            tbRt.anchorMax = new Vector2(1f, 0.5f);
            tbRt.pivot = new Vector2(1f, 0.5f);
            tbRt.sizeDelta = new Vector2(130, 90);
            tbRt.anchoredPosition = new Vector2(-20, 0);
            Image tbImg = tgtBoxGo.GetComponent<Image>();
            tbImg.sprite = CircuitProceduralTextures.GetBracketBox();
            tbImg.type = Image.Type.Sliced;
            tbImg.color = Color.white;

            var tgtLabel = CreateTMPText(tgtBoxGo.transform, "Label", "TARGET", 12, FontStyles.Bold, new Color(0.45f, 0.70f, 0.85f), TextAlignmentOptions.Center);
            RectTransform tlRt = tgtLabel.GetComponent<RectTransform>();
            tlRt.anchorMin = new Vector2(0f, 1f);
            tlRt.anchorMax = new Vector2(1f, 1f);
            tlRt.anchoredPosition = new Vector2(0, -16);

            var tgtVal = CreateTMPText(tgtBoxGo.transform, "Value", "5", 44, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            RectTransform tvRt = tgtVal.GetComponent<RectTransform>();
            tvRt.anchorMin = new Vector2(0f, 0f);
            tvRt.anchorMax = new Vector2(1f, 1f);
            tvRt.anchoredPosition = new Vector2(0, -10);
            gaugeUI.targetHeaderValueText = tgtVal;

            // ── Center: 5 SEGMENTED LED PILLS + STATUS TEXT ──
            GameObject statusCenterGo = new GameObject("StatusCenter", typeof(RectTransform));
            statusCenterGo.transform.SetParent(headerGo.transform, false);
            RectTransform scRt = statusCenterGo.GetComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0.5f, 0.5f);
            scRt.anchorMax = new Vector2(0.5f, 0.5f);
            scRt.pivot = new Vector2(0.5f, 0.5f);
            scRt.sizeDelta = new Vector2(340, 90);
            scRt.anchoredPosition = Vector2.zero;

            // Hàng 5 đèn LED
            GameObject ledRowGo = new GameObject("LedRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            ledRowGo.transform.SetParent(statusCenterGo.transform, false);
            RectTransform lrRt = ledRowGo.GetComponent<RectTransform>();
            lrRt.anchorMin = new Vector2(0.5f, 1f);
            lrRt.anchorMax = new Vector2(0.5f, 1f);
            lrRt.pivot = new Vector2(0.5f, 1f);
            lrRt.sizeDelta = new Vector2(240, 36);
            lrRt.anchoredPosition = new Vector2(0, -10);

            var hlg = ledRowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            gaugeUI.ledSegments = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                GameObject ledGo = new GameObject($"LED_{i}", typeof(RectTransform), typeof(Image));
                ledGo.transform.SetParent(ledRowGo.transform, false);
                RectTransform ledRt = ledGo.GetComponent<RectTransform>();
                ledRt.sizeDelta = new Vector2(38, 24);
                Image ledImg = ledGo.GetComponent<Image>();
                ledImg.sprite = CircuitProceduralTextures.GetLedSegment();
                ledImg.color = new Color(1.0f, 0.22f, 0.25f, 1f); // Mặc định Đỏ cảnh báo
                gaugeUI.ledSegments[i] = ledImg;
            }

            // Dòng chữ Status phía dưới LEDs
            var statusTxt = CreateTMPText(statusCenterGo.transform, "StatusText", "INCORRECT VOLTAGE", 15, FontStyles.Bold, new Color(1.0f, 0.22f, 0.25f), TextAlignmentOptions.Center);
            RectTransform stRt = statusTxt.GetComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0f, 0f);
            stRt.anchorMax = new Vector2(1f, 0f);
            stRt.anchoredPosition = new Vector2(0, 16);
            gaugeUI.ledStatusText = statusTxt;

            // 5. Grid Board Container (Lưới bát giác 4x4)
            Transform boardTrans = panelGo.transform.Find("GridBoard");
            GameObject boardGo = boardTrans != null ? boardTrans.gameObject : new GameObject("GridBoard", typeof(RectTransform), typeof(GridLayoutGroup), typeof(CircuitBoardUI));
            boardGo.transform.SetParent(panelGo.transform, false);
            RectTransform boardRt = boardGo.GetComponent<RectTransform>();
            boardRt.anchorMin = new Vector2(0.5f, 0.5f);
            boardRt.anchorMax = new Vector2(0.5f, 0.5f);
            boardRt.pivot = new Vector2(0.5f, 0.5f);
            boardRt.sizeDelta = new Vector2(600, 600);
            boardRt.anchoredPosition = new Vector2(0, 15);

            var boardUI = boardGo.GetComponent<CircuitBoardUI>();
            boardUI.gridContainer = boardRt;
            manager.boardUI = boardUI;

            var gridLayout = boardGo.GetComponent<GridLayoutGroup>();
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 4;
            gridLayout.cellSize = new Vector2(134, 134);
            gridLayout.spacing = new Vector2(12, 12);
            gridLayout.childAlignment = TextAnchor.MiddleCenter;

            // Sinh 16 ô CircuitCellUI (Lưới 4x4)
            CircuitCellUI[] cellList = new CircuitCellUI[16];
            for (int i = 0; i < 16; i++)
            {
                Transform existingCell = boardGo.transform.Find($"Cell_{i:D2}");
                GameObject cellGo = existingCell != null ? existingCell.gameObject : CreateSpiderManCellUI(boardGo.transform, i);
                cellList[i] = cellGo.GetComponent<CircuitCellUI>();
                cellList[i].cellIndex = i;
            }
            boardUI.cellViews = cellList;

            // 6. Spider-Man Piece Tray (Khay Linh Kiện Tự Ghép)
            Transform trayTrans = panelGo.transform.Find("PieceTray");
            GameObject trayGo = trayTrans != null ? trayTrans.gameObject : new GameObject("PieceTray", typeof(RectTransform), typeof(CircuitPieceTrayUI));
            trayGo.transform.SetParent(panelGo.transform, false);
            RectTransform trayRt = trayGo.GetComponent<RectTransform>();
            trayRt.anchorMin = new Vector2(0.5f, 0f);
            trayRt.anchorMax = new Vector2(0.5f, 0f);
            trayRt.pivot = new Vector2(0.5f, 0f);
            trayRt.sizeDelta = new Vector2(660, 85);
            trayRt.anchoredPosition = new Vector2(0, 68);

            var trayUI = trayGo.GetComponent<CircuitPieceTrayUI>();
            manager.pieceTrayUI = trayUI;

            // Slots Container
            Transform slotsContainerTrans = trayGo.transform.Find("SlotsContainer");
            GameObject slotsContainerGo = slotsContainerTrans != null ? slotsContainerTrans.gameObject : new GameObject("SlotsContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            slotsContainerGo.transform.SetParent(trayGo.transform, false);
            RectTransform scRt2 = slotsContainerGo.GetComponent<RectTransform>();
            scRt2.anchorMin = new Vector2(0.5f, 0.5f);
            scRt2.anchorMax = new Vector2(0.5f, 0.5f);
            scRt2.pivot = new Vector2(0.5f, 0.5f);
            scRt2.sizeDelta = new Vector2(620, 56);
            scRt2.anchoredPosition = new Vector2(0, 10);

            var hlgSlots = slotsContainerGo.GetComponent<HorizontalLayoutGroup>();
            hlgSlots.spacing = 12;
            hlgSlots.childAlignment = TextAnchor.MiddleCenter;
            hlgSlots.childControlWidth = false;
            hlgSlots.childControlHeight = false;
            trayUI.slotsContainer = scRt2;

            // Hint Text
            var trayHintTmp = CreateTMPText(trayGo.transform, "TrayHintText", "CHỌN LINH KIỆN ➔ CLICK Ô TRỐNG TRÊN BÀN ĐỂ GẮN  |  [CHUỘT PHẢI] ĐỂ THU HỒI", 11, FontStyles.Bold, new Color(0.45f, 0.75f, 0.85f), TextAlignmentOptions.Center);
            RectTransform thRt = trayHintTmp.GetComponent<RectTransform>();
            thRt.anchorMin = new Vector2(0f, 0f);
            thRt.anchorMax = new Vector2(1f, 0f);
            thRt.anchoredPosition = new Vector2(0, 6);
            trayUI.trayHintText = trayHintTmp;

            // Pre-create 6 piece slots
            for (int i = 0; i < 6; i++)
            {
                Transform existingSlot = slotsContainerGo.transform.Find($"Slot_{i}");
                if (existingSlot == null)
                {
                    CreatePieceSlotUI(slotsContainerGo.transform, i);
                }
            }

            // 7. Footer (Thanh điều khiển phong cách Gamepad / Keyboard)
            Transform footerTrans = panelGo.transform.Find("Footer");
            GameObject footerGo = footerTrans != null ? footerTrans.gameObject : new GameObject("Footer", typeof(RectTransform));
            footerGo.transform.SetParent(panelGo.transform, false);
            RectTransform footerRt = footerGo.GetComponent<RectTransform>();
            footerRt.anchorMin = new Vector2(0f, 0f);
            footerRt.anchorMax = new Vector2(1f, 0f);
            footerRt.pivot = new Vector2(0.5f, 0f);
            footerRt.sizeDelta = new Vector2(-60, 50);
            footerRt.anchoredPosition = new Vector2(0, 14);

            // Nút Reset
            Transform resetBtnTrans = footerGo.transform.Find("Btn_Reset");
            GameObject resetBtnGo = resetBtnTrans != null ? resetBtnTrans.gameObject : new GameObject("Btn_Reset", typeof(RectTransform), typeof(Image), typeof(Button));
            resetBtnGo.transform.SetParent(footerGo.transform, false);
            RectTransform resetBtnRt = resetBtnGo.GetComponent<RectTransform>();
            resetBtnRt.anchorMin = new Vector2(0f, 0.5f);
            resetBtnRt.anchorMax = new Vector2(0f, 0.5f);
            resetBtnRt.pivot = new Vector2(0f, 0.5f);
            resetBtnRt.sizeDelta = new Vector2(180, 42);
            resetBtnRt.anchoredPosition = new Vector2(0, 0);
            Image resetImg = resetBtnGo.GetComponent<Image>();
            resetImg.sprite = CircuitProceduralTextures.GetBracketBox();
            resetImg.type = Image.Type.Sliced;
            resetImg.color = Color.white;
            CreateTMPText(resetBtnGo.transform, "Text", "↺ RESET CIRCUIT", 13, FontStyles.Bold, new Color(0.7f, 0.9f, 1f), TextAlignmentOptions.Center);
            Button resetBtn = resetBtnGo.GetComponent<Button>();
            manager.resetButton = resetBtn;

            // Hướng dẫn phím
            var hintTmp = CreateTMPText(footerGo.transform, "HintText", "[CLICK CHUỘT TRÁI] XOAY MẠCH  |  [R] ĐẶT LẠI  |  [ESC] THOÁT", 13, FontStyles.Bold, new Color(0.45f, 0.65f, 0.8f), TextAlignmentOptions.Right);
            RectTransform hintRt = hintTmp.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(0.35f, 0.5f);
            hintRt.anchorMax = new Vector2(1f, 0.5f);
            hintRt.anchoredPosition = new Vector2(0, 0);

            EditorUtility.SetDirty(rootGo);
            Selection.activeGameObject = rootGo;
            Debug.Log($"<color=#00FFA3><b>[CircuitMinigame]</b> Đã dựng hoàn tất giao diện Marvel's Spider-Man Lab UI: {rootGo.name}!</color>");

            return rootGo;
        }

        private static GameObject CreateSpiderManCellUI(Transform parent, int index)
        {
            GameObject cellGo = new GameObject($"Cell_{index:D2}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(CircuitCellUI));
            cellGo.transform.SetParent(parent, false);
            RectTransform cellRt = cellGo.GetComponent<RectTransform>();
            cellRt.sizeDelta = new Vector2(138, 138);

            var cellUI = cellGo.GetComponent<CircuitCellUI>();
            cellUI.cellIndex = index;

            // Tấm nền bát giác / Ổ cắm mờ
            Image bgImg = cellGo.GetComponent<Image>();
            bgImg.sprite = CircuitProceduralTextures.GetOctagonPlate();
            bgImg.color = Color.white;
            cellUI.cellBackground = bgImg;
            cellUI.clickButton = cellGo.GetComponent<Button>();

            // Khung xoay vi mạch (Visual Container)
            GameObject vContainer = new GameObject("VisualContainer", typeof(RectTransform));
            vContainer.transform.SetParent(cellGo.transform, false);
            StretchAll(vContainer.GetComponent<RectTransform>());
            cellUI.visualContainer = vContainer.GetComponent<RectTransform>();

            // 1. Rãnh dây dẫn (Wire Track)
            GameObject wireGo = new GameObject("WireTrack", typeof(RectTransform), typeof(Image));
            wireGo.transform.SetParent(vContainer.transform, false);
            StretchAll(wireGo.GetComponent<RectTransform>());
            Image wireImg = wireGo.GetComponent<Image>();
            wireImg.sprite = CircuitProceduralTextures.GetWireStraight();
            wireImg.color = cellUI.unpoweredTrackColor;
            wireImg.raycastTarget = false;
            cellUI.wireTrackImage = wireImg;

            // 2. Mũi tên định hướng dòng chảy >> (Flow Arrow)
            GameObject arrowGo = new GameObject("FlowArrow", typeof(RectTransform), typeof(Image));
            arrowGo.transform.SetParent(vContainer.transform, false);
            RectTransform arrowRt = arrowGo.GetComponent<RectTransform>();
            arrowRt.anchorMin = new Vector2(0.5f, 0.5f);
            arrowRt.anchorMax = new Vector2(0.5f, 0.5f);
            arrowRt.sizeDelta = new Vector2(36, 24);
            Image arrowImg = arrowGo.GetComponent<Image>();
            arrowImg.sprite = CircuitProceduralTextures.GetFlowArrow();
            arrowImg.color = cellUI.activeNeonColor;
            arrowImg.raycastTarget = false;
            arrowGo.SetActive(false);
            cellUI.flowArrowImage = arrowImg;

            // 3. Huy hiệu biến áp tròn (Modifier Dial)
            GameObject modDialGo = new GameObject("ModifierDial", typeof(RectTransform), typeof(Image));
            modDialGo.transform.SetParent(vContainer.transform, false);
            RectTransform modDialRt = modDialGo.GetComponent<RectTransform>();
            modDialRt.anchorMin = new Vector2(0.5f, 0.5f);
            modDialRt.anchorMax = new Vector2(0.5f, 0.5f);
            modDialRt.sizeDelta = new Vector2(76, 76);
            Image modDialImg = modDialGo.GetComponent<Image>();
            modDialImg.sprite = CircuitProceduralTextures.GetModifierDial();
            modDialImg.color = Color.white;
            modDialImg.raycastTarget = false;
            modDialGo.SetActive(false);
            cellUI.modifierDialImage = modDialImg;

            // Chữ số Volt (+3, -4)
            var modTmp = CreateTMPText(modDialGo.transform, "ModifierText", "+3", 22, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            RectTransform modRt = modTmp.GetComponent<RectTransform>();
            StretchAll(modRt);
            cellUI.modifierText = modTmp;

            // 4. Mô-đun pin nguồn [ ⚡ ]
            GameObject srcGo = new GameObject("SourceModule", typeof(RectTransform), typeof(Image));
            srcGo.transform.SetParent(vContainer.transform, false);
            RectTransform srcRt = srcGo.GetComponent<RectTransform>();
            srcRt.anchorMin = new Vector2(0.5f, 0.5f);
            srcRt.anchorMax = new Vector2(0.5f, 0.5f);
            srcRt.sizeDelta = new Vector2(104, 104);
            Image srcImg = srcGo.GetComponent<Image>();
            srcImg.sprite = CircuitProceduralTextures.GetBatterySource();
            srcImg.color = cellUI.sourceColor;
            srcImg.raycastTarget = false;
            srcGo.SetActive(false);
            cellUI.sourceModuleImage = srcImg;

            // 5. Mô-đun vi mạch đích (Microchip)
            GameObject tgtGo = new GameObject("TargetModule", typeof(RectTransform), typeof(Image));
            tgtGo.transform.SetParent(vContainer.transform, false);
            RectTransform tgtRt = tgtGo.GetComponent<RectTransform>();
            tgtRt.anchorMin = new Vector2(0.5f, 0.5f);
            tgtRt.anchorMax = new Vector2(0.5f, 0.5f);
            tgtRt.sizeDelta = new Vector2(104, 104);
            Image tgtImg = tgtGo.GetComponent<Image>();
            tgtImg.sprite = CircuitProceduralTextures.GetMicrochipTarget();
            tgtImg.color = cellUI.targetColor;
            tgtImg.raycastTarget = false;
            tgtGo.SetActive(false);
            cellUI.targetModuleImage = tgtImg;

            // 6. Biểu tượng khóa xoay
            GameObject lockGo = new GameObject("LockIndicator", typeof(RectTransform), typeof(Image));
            lockGo.transform.SetParent(cellGo.transform, false);
            RectTransform lockRt = lockGo.GetComponent<RectTransform>();
            lockRt.anchorMin = new Vector2(1f, 1f);
            lockRt.anchorMax = new Vector2(1f, 1f);
            lockRt.sizeDelta = new Vector2(18, 18);
            lockRt.anchoredPosition = new Vector2(-12, -12);
            lockGo.GetComponent<Image>().color = new Color(0.9f, 0.7f, 0.2f, 0.85f);
            lockGo.SetActive(false);
            cellUI.lockIndicator = lockGo;

            return cellGo;
        }

        private static TextMeshProUGUI CreateTMPText(Transform parent, string name, string text, float fontSize, FontStyles style, Color color, TextAlignmentOptions align)
        {
            GameObject txtGo = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static GameObject CreatePieceSlotUI(Transform parent, int index)
        {
            GameObject slotGo = new GameObject($"Slot_{index}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(CircuitPieceSlotUI));
            slotGo.transform.SetParent(parent, false);
            RectTransform rt = slotGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(56, 56);

            var slotUI = slotGo.GetComponent<CircuitPieceSlotUI>();
            slotUI.slotIndex = index;

            Image bg = slotGo.GetComponent<Image>();
            bg.sprite = CircuitProceduralTextures.GetOctagonPlate();
            bg.color = Color.white;
            slotUI.slotBackground = bg;
            slotUI.clickButton = slotGo.GetComponent<Button>();

            // Wire thumbnail
            GameObject wireGo = new GameObject("WireThumbnail", typeof(RectTransform), typeof(Image));
            wireGo.transform.SetParent(slotGo.transform, false);
            StretchAll(wireGo.GetComponent<RectTransform>());
            Image wireImg = wireGo.GetComponent<Image>();
            wireImg.sprite = CircuitProceduralTextures.GetWireStraight();
            wireImg.color = new Color(0f, 1f, 0.65f, 1f);
            wireImg.raycastTarget = false;
            slotUI.pieceWireImage = wireImg;

            // Modifier dial
            GameObject dialGo = new GameObject("ModifierDial", typeof(RectTransform), typeof(Image));
            dialGo.transform.SetParent(slotGo.transform, false);
            RectTransform dialRt = dialGo.GetComponent<RectTransform>();
            dialRt.anchorMin = new Vector2(0.5f, 0.5f);
            dialRt.anchorMax = new Vector2(0.5f, 0.5f);
            dialRt.sizeDelta = new Vector2(34, 34);
            Image dialImg = dialGo.GetComponent<Image>();
            dialImg.sprite = CircuitProceduralTextures.GetModifierDial();
            dialImg.raycastTarget = false;
            dialGo.SetActive(false);
            slotUI.modifierDialImage = dialImg;

            var modTxt = CreateTMPText(dialGo.transform, "Text", "+3", 11, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            StretchAll(modTxt.GetComponent<RectTransform>());
            slotUI.modifierText = modTxt;

            // Count badge
            var countTxt = CreateTMPText(slotGo.transform, "CountBadge", "x2", 11, FontStyles.Bold, Color.white, TextAlignmentOptions.BottomRight);
            RectTransform cRt = countTxt.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 0f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.sizeDelta = new Vector2(-4, -4);
            cRt.anchoredPosition = new Vector2(-2, 2);
            slotUI.countText = countTxt;

            // Selection highlight
            GameObject hiGo = new GameObject("SelectionHighlight", typeof(RectTransform), typeof(Image));
            hiGo.transform.SetParent(slotGo.transform, false);
            StretchAll(hiGo.GetComponent<RectTransform>());
            Image hiImg = hiGo.GetComponent<Image>();
            hiImg.sprite = CircuitProceduralTextures.GetBracketBox();
            hiImg.color = new Color(0f, 1f, 0.8f, 0.95f);
            hiImg.raycastTarget = false;
            hiGo.SetActive(false);
            slotUI.selectionHighlight = hiGo;

            return slotGo;
        }

        private static void StretchAll(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
        }

        public static void GenerateSampleLevelPool()
        {
            string folder = "Assets/Prefab/Level Data";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                System.IO.Directory.CreateDirectory(Application.dataPath + "/Prefab/Level Data");
                AssetDatabase.Refresh();
            }

            var levels = new System.Collections.Generic.List<CircuitLevelData>();

            // 1. Level 1: Basics (24V -> 15V, Pure Rotation)
            var l1 = SaveOrCreateLevelAsset($"{folder}/Level_01_Basics.asset", lvl =>
            {
                lvl.levelId = "Level_01_Basics";
                lvl.levelTitle = "Level 1: Cơ Bản (24V ➔ 15V)";
                lvl.description = "Xoay các đoạn mạch trên bàn để dẫn nguồn 24V qua các bộ giảm áp (-5V, -4V) về đúng 15V.";
                lvl.rows = 4;
                lvl.cols = 4;
                lvl.sourceVoltage = 24;
                lvl.targetVoltage = 15;
                lvl.maxSafeVoltage = 50;
                lvl.sourceIndex = 0;
                lvl.sourcePortDirection = CircuitDirection.Right;
                lvl.targetIndex = 15;
                lvl.targetPortDirection = CircuitDirection.Left;

                lvl.cells = new System.Collections.Generic.List<CircuitCellConfig>
                {
                    new CircuitCellConfig(1, CellType.Corner, rotation: 1, rotatable: true), // Goal: Left-Down (rotation 2)
                    new CircuitCellConfig(5, CellType.VoltageModifier, rotation: 1, rotatable: true, delta: -5), // Goal: Up-Down
                    new CircuitCellConfig(9, CellType.VoltageModifier, rotation: 1, rotatable: true, delta: -4), // Goal: Up-Down
                    new CircuitCellConfig(13, CellType.Corner, rotation: 2, rotatable: true), // Goal: Up-Right (rotation 0)
                    new CircuitCellConfig(14, CellType.Straight, rotation: 0, rotatable: true), // Goal: Left-Right (rotation 1)
                    new CircuitCellConfig(2, CellType.Corner, rotation: 3, rotatable: true),
                    new CircuitCellConfig(6, CellType.Straight, rotation: 0, rotatable: true),
                    new CircuitCellConfig(10, CellType.Corner, rotation: 1, rotatable: true)
                };
                lvl.pieceInventory = new System.Collections.Generic.List<CircuitPieceInventoryItem>();
            });
            levels.Add(l1);

            // 2. Level 2: Spider-Man Lab (8V -> 5V, Khay tự ghép linh kiện)
            var l2 = SaveOrCreateLevelAsset($"{folder}/Level_02_SpiderMan_Lab.asset", lvl =>
            {
                lvl.levelId = "Level_02_SpiderMan_Lab";
                lvl.levelTitle = "Level 2: Thí Nghiệm Spider-Man (8V ➔ 5V)";
                lvl.description = "Tự tay lắp ráp linh kiện từ khay vào các ổ cắm mờ (Ghost Sockets) để giảm điện áp từ 8V về 5V.";
                lvl.rows = 4;
                lvl.cols = 4;
                lvl.sourceVoltage = 8;
                lvl.targetVoltage = 5;
                lvl.maxSafeVoltage = 20;
                lvl.sourceIndex = 0;
                lvl.sourcePortDirection = CircuitDirection.Right;
                lvl.targetIndex = 15;
                lvl.targetPortDirection = CircuitDirection.Up;

                lvl.cells = new System.Collections.Generic.List<CircuitCellConfig>
                {
                    new CircuitCellConfig(1, CellType.Corner, rotation: 2, rotatable: true), // Left-Down
                    new CircuitCellConfig(9, CellType.Corner, rotation: 0, rotatable: true), // Up-Right
                    new CircuitCellConfig(11, CellType.Corner, rotation: 2, rotatable: true), // Left-Down
                    new CircuitCellConfig(2, CellType.Straight, rotation: 1, rotatable: true),
                    new CircuitCellConfig(6, CellType.Corner, rotation: 3, rotatable: true)
                };

                lvl.pieceInventory = new System.Collections.Generic.List<CircuitPieceInventoryItem>
                {
                    new CircuitPieceInventoryItem(CellType.Straight, 1),
                    new CircuitPieceInventoryItem(CellType.VoltageModifier, 1, -3),
                    new CircuitPieceInventoryItem(CellType.Corner, 1)
                };
            });
            levels.Add(l2);

            // 3. Level 3: Tech Branch (20V -> 12V)
            var l3 = SaveOrCreateLevelAsset($"{folder}/Level_03_TechBranch.asset", lvl =>
            {
                lvl.levelId = "Level_03_TechBranch";
                lvl.levelTitle = "Level 3: Phân Phối Kỹ Thuật (20V ➔ 12V)";
                lvl.description = "Dùng 2 bộ giảm áp (-4V) và các đoạn rẽ góc để kết nối nguồn 20V về đích 12V.";
                lvl.rows = 4;
                lvl.cols = 4;
                lvl.sourceVoltage = 20;
                lvl.targetVoltage = 12;
                lvl.maxSafeVoltage = 40;
                lvl.sourceIndex = 0;
                lvl.sourcePortDirection = CircuitDirection.Right;
                lvl.targetIndex = 15;
                lvl.targetPortDirection = CircuitDirection.Left;

                lvl.cells = new System.Collections.Generic.List<CircuitCellConfig>
                {
                    new CircuitCellConfig(14, CellType.Straight, rotation: 0, rotatable: true),
                    new CircuitCellConfig(2, CellType.Corner, rotation: 1, rotatable: true),
                    new CircuitCellConfig(6, CellType.Straight, rotation: 0, rotatable: true)
                };

                lvl.pieceInventory = new System.Collections.Generic.List<CircuitPieceInventoryItem>
                {
                    new CircuitPieceInventoryItem(CellType.Corner, 2),
                    new CircuitPieceInventoryItem(CellType.VoltageModifier, 2, -4),
                    new CircuitPieceInventoryItem(CellType.Straight, 1)
                };
            });
            levels.Add(l3);

            // 4. Level 4: High Voltage (36V -> 18V)
            var l4 = SaveOrCreateLevelAsset($"{folder}/Level_04_HighVoltage.asset", lvl =>
            {
                lvl.levelId = "Level_04_HighVoltage";
                lvl.levelTitle = "Level 4: Điện Cao Thế (36V ➔ 18V)";
                lvl.description = "Hạ áp từ nguồn phát 36V về 18V an toàn bằng các cụm biến áp công suất lớn (-10V, -8V).";
                lvl.rows = 4;
                lvl.cols = 4;
                lvl.sourceVoltage = 36;
                lvl.targetVoltage = 18;
                lvl.maxSafeVoltage = 60;
                lvl.sourceIndex = 0;
                lvl.sourcePortDirection = CircuitDirection.Right;
                lvl.targetIndex = 15;
                lvl.targetPortDirection = CircuitDirection.Left;

                lvl.cells = new System.Collections.Generic.List<CircuitCellConfig>
                {
                    new CircuitCellConfig(1, CellType.Corner, rotation: 2, rotatable: true),
                    new CircuitCellConfig(5, CellType.Straight, rotation: 0, rotatable: true),
                    new CircuitCellConfig(13, CellType.Corner, rotation: 0, rotatable: true),
                    new CircuitCellConfig(2, CellType.Straight, rotation: 1, rotatable: true),
                    new CircuitCellConfig(6, CellType.Corner, rotation: 1, rotatable: true)
                };

                lvl.pieceInventory = new System.Collections.Generic.List<CircuitPieceInventoryItem>
                {
                    new CircuitPieceInventoryItem(CellType.VoltageModifier, 1, -10),
                    new CircuitPieceInventoryItem(CellType.VoltageModifier, 1, -8),
                    new CircuitPieceInventoryItem(CellType.Corner, 1),
                    new CircuitPieceInventoryItem(CellType.Straight, 1)
                };
            });
            levels.Add(l4);

            // 5. Level 5: Complex Grid (24V -> 15V)
            var l5 = SaveOrCreateLevelAsset($"{folder}/Level_05_ComplexGrid.asset", lvl =>
            {
                lvl.levelId = "Level_05_ComplexGrid";
                lvl.levelTitle = "Level 5: Vi Xử Lý Trung Tâm (24V ➔ 15V)";
                lvl.description = "Mạch điện phức hợp kết hợp bù áp (+3V) và hạ áp (-12V) để đạt đúng điện áp chuẩn 15V.";
                lvl.rows = 4;
                lvl.cols = 4;
                lvl.sourceVoltage = 24;
                lvl.targetVoltage = 15;
                lvl.maxSafeVoltage = 50;
                lvl.sourceIndex = 0;
                lvl.sourcePortDirection = CircuitDirection.Right;
                lvl.targetIndex = 15;
                lvl.targetPortDirection = CircuitDirection.Up;

                lvl.cells = new System.Collections.Generic.List<CircuitCellConfig>
                {
                    new CircuitCellConfig(1, CellType.Straight, rotation: 1, rotatable: true),
                    new CircuitCellConfig(3, CellType.Corner, rotation: 2, rotatable: true),
                    new CircuitCellConfig(6, CellType.Straight, rotation: 0, rotatable: true),
                    new CircuitCellConfig(10, CellType.Corner, rotation: 1, rotatable: true)
                };

                lvl.pieceInventory = new System.Collections.Generic.List<CircuitPieceInventoryItem>
                {
                    new CircuitPieceInventoryItem(CellType.VoltageModifier, 1, 3),
                    new CircuitPieceInventoryItem(CellType.VoltageModifier, 1, -12),
                    new CircuitPieceInventoryItem(CellType.Straight, 1),
                    new CircuitPieceInventoryItem(CellType.Corner, 2)
                };
            });
            levels.Add(l5);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

#if UNITY_2023_1_OR_NEWER
            var interactables = Object.FindObjectsByType<SecondaryRegulatorCircuitInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var managers = Object.FindObjectsByType<CircuitMinigameManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
            var interactables = Object.FindObjectsOfType<SecondaryRegulatorCircuitInteractable>(true);
            var managers = Object.FindObjectsOfType<CircuitMinigameManager>(true);
#endif
            foreach (var inter in interactables)
            {
                inter.levelPool = new System.Collections.Generic.List<CircuitLevelData>(levels);
                inter.levelData = levels[0];
                inter.playMode = LevelPlayMode.RandomStages;
                inter.roundsPerMatch = 3;
                EditorUtility.SetDirty(inter);
            }

            foreach (var mgr in managers)
            {
                mgr.activeLevelData = levels[0];
                EditorUtility.SetDirty(mgr);
            }

            Debug.Log($"<color=#00FFA3><b>[CircuitMinigame]</b> Đã tạo thành công bộ 5 màn chơi vào '{folder}' và tự động liên kết vào SecondaryRegulatorCircuitInteractable (Chế độ mặc định: 3 Vòng / Trận - RandomStages)!</color>");
            EditorUtility.DisplayDialog("Circuit Minigame Level Pool", $"Đã tạo thành công 5 màn chơi phong cách Spider-Man vào thư mục '{folder}'!\n\n1. Level 1: Cơ Bản (24V -> 15V, Xoay)\n2. Level 2: Spider-Man Lab (8V -> 5V, Khay linh kiện)\n3. Level 3: Phân Phối (20V -> 12V)\n4. Level 4: Cao Thế (36V -> 18V)\n5. Level 5: Phức Hợp (24V -> 15V, +3V & -12V)\n\nĐã tự động thiết lập 3 VÒNG / TRẬN (RandomStages) vào SecondaryRegulatorCircuitInteractable trong Scene!", "OK");
        }

        private static CircuitLevelData SaveOrCreateLevelAsset(string path, System.Action<CircuitLevelData> setup)
        {
            var asset = AssetDatabase.LoadAssetAtPath<CircuitLevelData>(path);
            bool isNew = (asset == null);
            if (isNew)
            {
                asset = ScriptableObject.CreateInstance<CircuitLevelData>();
            }
            setup(asset);
            if (isNew)
            {
                AssetDatabase.CreateAsset(asset, path);
            }
            else
            {
                EditorUtility.SetDirty(asset);
            }
            return asset;
        }
    }
}
