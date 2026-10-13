using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

namespace Outbreak.Interaction.GeneratorPuzzle.Editor
{
    [CustomEditor(typeof(Stage2_Voltage))]
    public class Stage2_VoltageEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            Stage2_Voltage voltage = (Stage2_Voltage)target;

            EditorGUILayout.Space(15);
            EditorGUILayout.LabelField("⚡ Stage 2 Quick Tools", EditorStyles.boldLabel);

            // Nút 1: Tự động dựng giao diện nếu chưa có
            GUI.backgroundColor = new Color(0.2f, 0.6f, 1f, 1f);
            if (GUILayout.Button("🛠️ Tự Động Tạo Giao Diện Đầy Đủ (Auto-Build UI)", GUILayout.Height(36)))
            {
                BuildStage2UI(voltage);
            }

            EditorGUILayout.Space(5);

            // Nút 2: Randomize đề bài
            GUI.backgroundColor = new Color(0.2f, 0.85f, 0.45f, 1f);
            if (GUILayout.Button("🎲 Tạo Đề Bài Mới (Randomize Solvable Set)", GUILayout.Height(32)))
            {
                Undo.RecordObject(voltage, "Randomize Voltage Puzzle");
                voltage.CollectSwitches();
                voltage.GenerateSolvablePuzzle();
                EditorUtility.SetDirty(voltage);
            }

            EditorGUILayout.Space(5);

            // Nút 3: Test Solve
            GUI.backgroundColor = new Color(1f, 0.75f, 0.2f, 1f);
            if (GUILayout.Button("⚡ Thử Nghiệm Bật 220V (Auto-Solve Test)", GUILayout.Height(28)))
            {
                voltage.AutoSolveForTest();
                EditorUtility.SetDirty(voltage);
            }

            GUI.backgroundColor = Color.white;
        }

        [MenuItem("GameObject/UI/Outbreak - Tạo Panel Vòng 2 (Voltage)", false, 10)]
        public static void CreateStage2PanelMenu(MenuCommand menuCommand)
        {
            GameObject parent = menuCommand.context as GameObject;
            if (parent == null)
            {
#if UNITY_2023_1_OR_NEWER
                var genUI = UnityEngine.Object.FindFirstObjectByType<GeneratorPuzzleUI>(FindObjectsInactive.Include);
#else
                var genUI = UnityEngine.Object.FindObjectOfType<GeneratorPuzzleUI>(true);
#endif
                if (genUI != null) parent = genUI.gameObject;
            }

            if (parent == null)
            {
                EditorUtility.DisplayDialog("Thông báo", "Vui lòng chọn GameObject 'Panel_GeneratorPuzzle' trong Hierarchy trước khi tạo Panel Vòng 2!", "OK");
                return;
            }

            // Kiểm tra xem đã có Panel_Stage2_Voltage chưa
            Transform existing = parent.transform.Find("Panel_Stage2_Voltage");
            GameObject panelObj;
            if (existing != null)
            {
                panelObj = existing.gameObject;
            }
            else
            {
                panelObj = new GameObject("Panel_Stage2_Voltage", typeof(RectTransform));
                GameObjectUtility.SetParentAndAlign(panelObj, parent);
                Undo.RegisterCreatedObjectUndo(panelObj, "Create Panel_Stage2_Voltage");
            }

            Stage2_Voltage stage2 = panelObj.GetComponent<Stage2_Voltage>();
            if (stage2 == null)
            {
                stage2 = Undo.AddComponent<Stage2_Voltage>(panelObj);
            }

            BuildStage2UI(stage2);

            // Gán vào GeneratorPuzzleUI nếu có
            GeneratorPuzzleUI puzzleUI = parent.GetComponent<GeneratorPuzzleUI>();
            if (puzzleUI == null) puzzleUI = parent.GetComponentInParent<GeneratorPuzzleUI>();
            if (puzzleUI != null)
            {
                Undo.RecordObject(puzzleUI, "Assign Voltage Panel");
                puzzleUI.voltagePanel = panelObj;
                EditorUtility.SetDirty(puzzleUI);
            }

            Selection.activeGameObject = panelObj;
            EditorUtility.SetDirty(panelObj);
            Debug.Log("<color=green><b>[Stage2_Voltage]</b> Đã tạo thành công Panel Vòng 2 (Voltage) trong Hierarchy!</color>");
        }

        public static void BuildStage2UI(Stage2_Voltage voltage)
        {
            Undo.RegisterFullObjectHierarchyUndo(voltage.gameObject, "Build Stage 2 UI");

            RectTransform rootRt = voltage.GetComponent<RectTransform>();
            if (rootRt == null)
            {
                rootRt = voltage.gameObject.AddComponent<RectTransform>();
            }

            // Đảm bảo Panel phủ vừa vặn
            rootRt.anchorMin = new Vector2(0f, 0f);
            rootRt.anchorMax = new Vector2(1f, 1f);
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // 1. Tiêu đề
            Transform titleTrans = voltage.transform.Find("Header_Title");
            GameObject titleObj = titleTrans != null ? titleTrans.gameObject : new GameObject("Header_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(voltage.transform, false);
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 1f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -40f);
            titleRt.sizeDelta = new Vector2(600f, 50f);
            TextMeshProUGUI titleTmp = titleObj.GetComponent<TextMeshProUGUI>();
            titleTmp.text = "⚡ CÂN BẰNG ĐIỆN ÁP MÁY PHÁT ⚡";
            titleTmp.fontSize = 26;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.color = new Color(0.3f, 0.9f, 1f, 1f);

            // 2. Khung hiển thị Volt Meter (Center Top) - Phong cách đồng hồ công nghiệp Sci-Fi cao cấp
            Transform meterTrans = voltage.transform.Find("Panel_Meter");
            GameObject meterObj = meterTrans != null ? meterTrans.gameObject : new GameObject("Panel_Meter", typeof(RectTransform), typeof(Image));
            meterObj.transform.SetParent(voltage.transform, false);
            RectTransform meterRt = meterObj.GetComponent<RectTransform>();
            meterRt.anchorMin = new Vector2(0.5f, 1f);
            meterRt.anchorMax = new Vector2(0.5f, 1f);
            meterRt.anchoredPosition = new Vector2(0f, -135f);
            meterRt.sizeDelta = new Vector2(580f, 140f);
            Image meterBg = meterObj.GetComponent<Image>();
            meterBg.color = new Color(0.05f, 0.08f, 0.12f, 0.98f); // Kim loại tối sâu Gunmetal

            // Nhãn tiêu đề công nghiệp góc trên bên trái
            Transform meterHeaderTrans = meterObj.transform.Find("Meter_SubHeader");
            GameObject meterHeaderObj = meterHeaderTrans != null ? meterHeaderTrans.gameObject : new GameObject("Meter_SubHeader", typeof(RectTransform), typeof(TextMeshProUGUI));
            meterHeaderObj.transform.SetParent(meterObj.transform, false);
            RectTransform mHeadRt = meterHeaderObj.GetComponent<RectTransform>();
            mHeadRt.anchorMin = new Vector2(0f, 1f);
            mHeadRt.anchorMax = new Vector2(0f, 1f);
            mHeadRt.pivot = new Vector2(0f, 1f);
            mHeadRt.anchoredPosition = new Vector2(20f, -10f);
            mHeadRt.sizeDelta = new Vector2(300f, 20f);
            TextMeshProUGUI mHeadTmp = meterHeaderObj.GetComponent<TextMeshProUGUI>();
            mHeadTmp.text = "● VOLT-METER 220V AC // BSL-4 GRID";
            mHeadTmp.fontSize = 11;
            mHeadTmp.color = new Color(0.2f, 0.75f, 1f, 0.8f);

            // --- KHUNG KÍNH HIỂN THỊ SỐ KÉP (TWIN DIGITAL READOUT WINDOWS) ---
            // Hộp 1: Số thực tế (Actual Voltage Box)
            Transform actBoxTrans = meterObj.transform.Find("Box_ActualVoltage");
            GameObject actBoxObj = actBoxTrans != null ? actBoxTrans.gameObject : new GameObject("Box_ActualVoltage", typeof(RectTransform), typeof(Image));
            actBoxObj.transform.SetParent(meterObj.transform, false);
            RectTransform actRt = actBoxObj.GetComponent<RectTransform>();
            actRt.anchorMin = new Vector2(0.5f, 1f);
            actRt.anchorMax = new Vector2(0.5f, 1f);
            actRt.anchoredPosition = new Vector2(-125f, -48f);
            actRt.sizeDelta = new Vector2(180f, 54f);
            Image actBg = actBoxObj.GetComponent<Image>();
            actBg.color = new Color(0.02f, 0.04f, 0.07f, 1f);

            // Sub-label "CURRENT LOAD"
            Transform actSubTrans = actBoxObj.transform.Find("SubLabel");
            GameObject actSubObj = actSubTrans != null ? actSubTrans.gameObject : new GameObject("SubLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            actSubObj.transform.SetParent(actBoxObj.transform, false);
            RectTransform actSubRt = actSubObj.GetComponent<RectTransform>();
            actSubRt.anchorMin = new Vector2(0f, 1f);
            actSubRt.anchorMax = new Vector2(1f, 1f);
            actSubRt.anchoredPosition = new Vector2(0f, -8f);
            actSubRt.sizeDelta = new Vector2(0f, 14f);
            TextMeshProUGUI actSubTmp = actSubObj.GetComponent<TextMeshProUGUI>();
            actSubTmp.text = "⚡ ĐIỆN ÁP HIỆN TẠI (ACTUAL)";
            actSubTmp.fontSize = 9;
            actSubTmp.alignment = TextAlignmentOptions.Center;
            actSubTmp.color = new Color(0.6f, 0.7f, 0.8f, 0.9f);

            // Text số thực tế
            Transform curVoltTrans = actBoxObj.transform.Find("Text_CurrentVoltage");
            GameObject curVoltObj = curVoltTrans != null ? curVoltTrans.gameObject : new GameObject("Text_CurrentVoltage", typeof(RectTransform), typeof(TextMeshProUGUI));
            curVoltObj.transform.SetParent(actBoxObj.transform, false);
            RectTransform curRt = curVoltObj.GetComponent<RectTransform>();
            curRt.anchorMin = new Vector2(0f, 0f);
            curRt.anchorMax = new Vector2(1f, 1f);
            curRt.anchoredPosition = new Vector2(0f, -6f);
            curRt.sizeDelta = Vector2.zero;
            TextMeshProUGUI curTmp = curVoltObj.GetComponent<TextMeshProUGUI>();
            curTmp.text = "0 V";
            curTmp.fontSize = 28;
            curTmp.alignment = TextAlignmentOptions.Center;
            curTmp.fontStyle = FontStyles.Bold;
            curTmp.color = new Color(0.96f, 0.62f, 0.04f, 1f);
            voltage.currentVoltageTmp = curTmp;

            // Đèn LED tròn trung tâm giữa 2 hộp số
            Transform centerLedTrans = meterObj.transform.Find("LED_CenterIndicator");
            GameObject centerLedObj = centerLedTrans != null ? centerLedTrans.gameObject : new GameObject("LED_CenterIndicator", typeof(RectTransform), typeof(Image));
            centerLedObj.transform.SetParent(meterObj.transform, false);
            RectTransform centerLedRt = centerLedObj.GetComponent<RectTransform>();
            centerLedRt.anchorMin = new Vector2(0.5f, 1f);
            centerLedRt.anchorMax = new Vector2(0.5f, 1f);
            centerLedRt.anchoredPosition = new Vector2(0f, -48f);
            centerLedRt.sizeDelta = new Vector2(16f, 16f);
            Image centerLedImg = centerLedObj.GetComponent<Image>();
            centerLedImg.color = new Color(0.96f, 0.62f, 0.04f, 1f);
            voltage.statusLedIndicator = centerLedImg;

            // Hộp 2: Số mục tiêu (Target Voltage Box)
            Transform tgtBoxTrans = meterObj.transform.Find("Box_TargetVoltage");
            GameObject tgtBoxObj = tgtBoxTrans != null ? tgtBoxTrans.gameObject : new GameObject("Box_TargetVoltage", typeof(RectTransform), typeof(Image));
            tgtBoxObj.transform.SetParent(meterObj.transform, false);
            RectTransform tgtRt = tgtBoxObj.GetComponent<RectTransform>();
            tgtRt.anchorMin = new Vector2(0.5f, 1f);
            tgtRt.anchorMax = new Vector2(0.5f, 1f);
            tgtRt.anchoredPosition = new Vector2(125f, -48f);
            tgtRt.sizeDelta = new Vector2(180f, 54f);
            Image tgtBg = tgtBoxObj.GetComponent<Image>();
            tgtBg.color = new Color(0.02f, 0.04f, 0.07f, 1f);

            // Sub-label "TARGET GRID"
            Transform tgtSubTrans = tgtBoxObj.transform.Find("SubLabel");
            GameObject tgtSubObj = tgtSubTrans != null ? tgtSubTrans.gameObject : new GameObject("SubLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            tgtSubObj.transform.SetParent(tgtBoxObj.transform, false);
            RectTransform tgtSubRt = tgtSubObj.GetComponent<RectTransform>();
            tgtSubRt.anchorMin = new Vector2(0f, 1f);
            tgtSubRt.anchorMax = new Vector2(1f, 1f);
            tgtSubRt.anchoredPosition = new Vector2(0f, -8f);
            tgtSubRt.sizeDelta = new Vector2(0f, 14f);
            TextMeshProUGUI tgtSubTmp = tgtSubObj.GetComponent<TextMeshProUGUI>();
            tgtSubTmp.text = "★ CHUẨN LƯỚI ĐIỆN (TARGET)";
            tgtSubTmp.fontSize = 9;
            tgtSubTmp.alignment = TextAlignmentOptions.Center;
            tgtSubTmp.color = new Color(0.6f, 0.7f, 0.8f, 0.9f);

            // Text số mục tiêu
            Transform targetVoltTrans = tgtBoxObj.transform.Find("Text_TargetVoltage");
            GameObject targetVoltObj = targetVoltTrans != null ? targetVoltTrans.gameObject : new GameObject("Text_TargetVoltage", typeof(RectTransform), typeof(TextMeshProUGUI));
            targetVoltObj.transform.SetParent(tgtBoxObj.transform, false);
            RectTransform tgtTextRt = targetVoltObj.GetComponent<RectTransform>();
            tgtTextRt.anchorMin = new Vector2(0f, 0f);
            tgtTextRt.anchorMax = new Vector2(1f, 1f);
            tgtTextRt.anchoredPosition = new Vector2(0f, -6f);
            tgtTextRt.sizeDelta = Vector2.zero;
            TextMeshProUGUI tgtTmp = targetVoltObj.GetComponent<TextMeshProUGUI>();
            tgtTmp.text = "220 V";
            tgtTmp.fontSize = 28;
            tgtTmp.alignment = TextAlignmentOptions.Center;
            tgtTmp.fontStyle = FontStyles.Bold;
            tgtTmp.color = new Color(0.2f, 0.85f, 1f, 1f); // Xanh cyan chuẩn
            voltage.targetVoltageTmp = tgtTmp;

            // --- THANH ĐO VOLTAGE SLIDER & VẠCH CHIA ĐỘ ---
            Transform sliderTrans = meterObj.transform.Find("Slider_VoltageMeter");
            GameObject sliderObj = sliderTrans != null ? sliderTrans.gameObject : new GameObject("Slider_VoltageMeter", typeof(RectTransform), typeof(Slider));
            sliderObj.transform.SetParent(meterObj.transform, false);
            RectTransform sliderRt = sliderObj.GetComponent<RectTransform>();
            sliderRt.anchorMin = new Vector2(0.5f, 0f);
            sliderRt.anchorMax = new Vector2(0.5f, 0f);
            sliderRt.anchoredPosition = new Vector2(0f, 38f);
            sliderRt.sizeDelta = new Vector2(520f, 20f);
            Slider vSlider = sliderObj.GetComponent<Slider>();
            vSlider.minValue = 0f;
            vSlider.maxValue = 1f;
            vSlider.interactable = false;

            // Slider Background rãnh kim loại
            Transform slBgTrans = sliderObj.transform.Find("Background");
            GameObject slBgObj = slBgTrans != null ? slBgTrans.gameObject : new GameObject("Background", typeof(RectTransform), typeof(Image));
            slBgObj.transform.SetParent(sliderObj.transform, false);
            RectTransform slBgRt = slBgObj.GetComponent<RectTransform>();
            slBgRt.anchorMin = Vector2.zero;
            slBgRt.anchorMax = Vector2.one;
            slBgRt.sizeDelta = Vector2.zero;
            Image slBgImg = slBgObj.GetComponent<Image>();
            slBgImg.color = new Color(0.08f, 0.11f, 0.16f, 1f);

            // Vùng Vạch Đích Xanh Neon (Target Safe Zone Highlight) xung quanh mốc 220V (220/320 = 68.75%)
            Transform safeZoneTrans = sliderObj.transform.Find("TargetSafeZone");
            GameObject safeZoneObj = safeZoneTrans != null ? safeZoneTrans.gameObject : new GameObject("TargetSafeZone", typeof(RectTransform), typeof(Image));
            safeZoneObj.transform.SetParent(sliderObj.transform, false);
            RectTransform safeZoneRt = safeZoneObj.GetComponent<RectTransform>();
            safeZoneRt.anchorMin = new Vector2(0.6875f, 0f);
            safeZoneRt.anchorMax = new Vector2(0.6875f, 1f);
            safeZoneRt.sizeDelta = new Vector2(18f, 0f);
            safeZoneRt.anchoredPosition = Vector2.zero;
            Image safeZoneImg = safeZoneObj.GetComponent<Image>();
            safeZoneImg.color = new Color(0.1f, 0.95f, 0.45f, 0.35f); // Vùng xanh dạ quang

            // Slider Fill Area
            Transform fillAreaTrans = sliderObj.transform.Find("Fill Area");
            GameObject fillAreaObj = fillAreaTrans != null ? fillAreaTrans.gameObject : new GameObject("Fill Area", typeof(RectTransform));
            fillAreaObj.transform.SetParent(sliderObj.transform, false);
            RectTransform fillAreaRt = fillAreaObj.GetComponent<RectTransform>();
            fillAreaRt.anchorMin = Vector2.zero;
            fillAreaRt.anchorMax = Vector2.one;
            fillAreaRt.sizeDelta = Vector2.zero;

            Transform fillTrans = fillAreaObj.transform.Find("Fill");
            GameObject fillObj = fillTrans != null ? fillTrans.gameObject : new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObj.transform.SetParent(fillAreaObj.transform, false);
            RectTransform fillRt = fillObj.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.sizeDelta = Vector2.zero;
            Image fillImg = fillObj.GetComponent<Image>();
            fillImg.color = new Color(0.96f, 0.62f, 0.04f, 1f);
            vSlider.fillRect = fillRt;
            voltage.voltageMeterSlider = vSlider;
            voltage.voltageMeterFill = fillImg;

            // Vạch Marker 220V trên Slider
            Transform markerTrans = sliderObj.transform.Find("TargetMarker");
            GameObject markerObj = markerTrans != null ? markerTrans.gameObject : new GameObject("TargetMarker", typeof(RectTransform), typeof(Image));
            markerObj.transform.SetParent(sliderObj.transform, false);
            RectTransform markerRt = markerObj.GetComponent<RectTransform>();
            markerRt.anchorMin = new Vector2(0.5f, 0.5f);
            markerRt.anchorMax = new Vector2(0.5f, 0.5f);
            markerRt.sizeDelta = new Vector2(3f, 26f);
            Image markerImg = markerObj.GetComponent<Image>();
            markerImg.color = new Color(1f, 1f, 1f, 0.95f);
            voltage.targetMarkerLine = markerRt;

            // Mũi tên con trỏ kim đo trượt (Needle Pointer Arrow)
            Transform needleTrans = sliderObj.transform.Find("NeedlePointer");
            GameObject needleObj = needleTrans != null ? needleTrans.gameObject : new GameObject("NeedlePointer", typeof(RectTransform), typeof(TextMeshProUGUI));
            needleObj.transform.SetParent(sliderObj.transform, false);
            RectTransform needleRt = needleObj.GetComponent<RectTransform>();
            needleRt.anchorMin = new Vector2(0.5f, 1f);
            needleRt.anchorMax = new Vector2(0.5f, 1f);
            needleRt.sizeDelta = new Vector2(16f, 16f);
            needleRt.anchoredPosition = new Vector2(0f, 6f);
            TextMeshProUGUI needleTmp = needleObj.GetComponent<TextMeshProUGUI>();
            needleTmp.text = "▼";
            needleTmp.fontSize = 13;
            needleTmp.alignment = TextAlignmentOptions.Center;
            needleTmp.color = Color.white;
            voltage.needlePointer = needleRt;

            // Dãy nhãn vạch chia độ bên dưới thanh đo (0V, 100V, 200V, 220★, 300V)
            Transform tickTrans = meterObj.transform.Find("TickMarks_Label");
            GameObject tickObj = tickTrans != null ? tickTrans.gameObject : new GameObject("TickMarks_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            tickObj.transform.SetParent(meterObj.transform, false);
            RectTransform tickRt = tickObj.GetComponent<RectTransform>();
            tickRt.anchorMin = new Vector2(0.5f, 0f);
            tickRt.anchorMax = new Vector2(0.5f, 0f);
            tickRt.anchoredPosition = new Vector2(0f, 14f);
            tickRt.sizeDelta = new Vector2(530f, 18f);
            TextMeshProUGUI tickTmp = tickObj.GetComponent<TextMeshProUGUI>();
            tickTmp.text = "0V           |  50V          |  100V         |  150V        |  200V      [220★]     |  300V";
            tickTmp.fontSize = 10;
            tickTmp.alignment = TextAlignmentOptions.Center;
            tickTmp.color = new Color(0.45f, 0.55f, 0.65f, 0.8f);

            // 3. Status Text cảnh báo & hướng dẫn (Card công nghiệp có viền)
            Transform statusTrans = voltage.transform.Find("Panel_StatusCard");
            GameObject statusCardObj = statusTrans != null ? statusTrans.gameObject : new GameObject("Panel_StatusCard", typeof(RectTransform), typeof(Image));
            statusCardObj.transform.SetParent(voltage.transform, false);
            RectTransform statusCardRt = statusCardObj.GetComponent<RectTransform>();
            statusCardRt.anchorMin = new Vector2(0.5f, 1f);
            statusCardRt.anchorMax = new Vector2(0.5f, 1f);
            statusCardRt.anchoredPosition = new Vector2(0f, -232f);
            statusCardRt.sizeDelta = new Vector2(580f, 34f);
            Image statusCardBg = statusCardObj.GetComponent<Image>();
            statusCardBg.color = new Color(0.06f, 0.08f, 0.12f, 0.95f);

            Transform statusTextTrans = statusCardObj.transform.Find("Text_StatusMessage");
            GameObject statusObj = statusTextTrans != null ? statusTextTrans.gameObject : new GameObject("Text_StatusMessage", typeof(RectTransform), typeof(TextMeshProUGUI));
            statusObj.transform.SetParent(statusCardObj.transform, false);
            RectTransform statusRt = statusObj.GetComponent<RectTransform>();
            statusRt.anchorMin = Vector2.zero;
            statusRt.anchorMax = Vector2.one;
            statusRt.sizeDelta = Vector2.zero;
            statusRt.anchoredPosition = Vector2.zero;
            TextMeshProUGUI statusTmp = statusObj.GetComponent<TextMeshProUGUI>();
            statusTmp.text = "⚠️ THIẾU ĐIỆN ÁP: CẦN THÊM +220V ĐỂ ĐẠT 220V";
            statusTmp.fontSize = 15;
            statusTmp.alignment = TextAlignmentOptions.Center;
            statusTmp.fontStyle = FontStyles.Bold;
            statusTmp.color = new Color(0.96f, 0.62f, 0.04f, 1f);
            voltage.statusMessageTmp = statusTmp;

            // 4. Thanh nạp ổn định dòng điện (Stabilize bar)
            Transform stabTrans = voltage.transform.Find("Slider_Stabilize");
            GameObject stabObj = stabTrans != null ? stabTrans.gameObject : new GameObject("Slider_Stabilize", typeof(RectTransform), typeof(Slider));
            stabObj.transform.SetParent(voltage.transform, false);
            RectTransform stabRt = stabObj.GetComponent<RectTransform>();
            stabRt.anchorMin = new Vector2(0.5f, 1f);
            stabRt.anchorMax = new Vector2(0.5f, 1f);
            stabRt.anchoredPosition = new Vector2(0f, -260f);
            stabRt.sizeDelta = new Vector2(440f, 10f);
            Slider stabSlider = stabObj.GetComponent<Slider>();
            stabSlider.minValue = 0f;
            stabSlider.maxValue = 1f;
            stabSlider.interactable = false;

            Transform stabFillAreaTrans = stabObj.transform.Find("Fill Area");
            GameObject stabFillArea = stabFillAreaTrans != null ? stabFillAreaTrans.gameObject : new GameObject("Fill Area", typeof(RectTransform));
            stabFillArea.transform.SetParent(stabObj.transform, false);
            RectTransform stabFillAreaRt = stabFillArea.GetComponent<RectTransform>();
            stabFillAreaRt.anchorMin = Vector2.zero;
            stabFillAreaRt.anchorMax = Vector2.one;
            stabFillAreaRt.sizeDelta = Vector2.zero;

            Transform stabFillTrans = stabFillArea.transform.Find("Fill");
            GameObject stabFill = stabFillTrans != null ? stabFillTrans.gameObject : new GameObject("Fill", typeof(RectTransform), typeof(Image));
            stabFill.transform.SetParent(stabFillArea.transform, false);
            RectTransform stabFillRt = stabFill.GetComponent<RectTransform>();
            stabFillRt.anchorMin = Vector2.zero;
            stabFillRt.anchorMax = Vector2.one;
            stabFillRt.sizeDelta = Vector2.zero;
            Image stabFillImg = stabFill.GetComponent<Image>();
            stabFillImg.color = new Color(0.1f, 0.95f, 0.45f, 1f);
            stabSlider.fillRect = stabFillRt;
            voltage.stabilizeSlider = stabSlider;

            // Text Countdown
            Transform stabTextTrans = voltage.transform.Find("Text_StabilizeCountdown");
            GameObject stabTextObj = stabTextTrans != null ? stabTextTrans.gameObject : new GameObject("Text_StabilizeCountdown", typeof(RectTransform), typeof(TextMeshProUGUI));
            stabTextObj.transform.SetParent(voltage.transform, false);
            RectTransform stabTxtRt = stabTextObj.GetComponent<RectTransform>();
            stabTxtRt.anchorMin = new Vector2(0.5f, 1f);
            stabTxtRt.anchorMax = new Vector2(0.5f, 1f);
            stabTxtRt.anchoredPosition = new Vector2(0f, -278f);
            stabTxtRt.sizeDelta = new Vector2(440f, 20f);
            TextMeshProUGUI stabTmp = stabTextObj.GetComponent<TextMeshProUGUI>();
            stabTmp.text = "";
            stabTmp.fontSize = 14;
            stabTmp.alignment = TextAlignmentOptions.Center;
            stabTmp.color = new Color(0.2f, 1f, 0.5f, 1f);
            voltage.stabilizeCountdownTmp = stabTmp;

            // 5. Container Switches Grid (2 hàng 3 cột)
            Transform containerTrans = voltage.transform.Find("Container_Switches");
            GameObject containerObj = containerTrans != null ? containerTrans.gameObject : new GameObject("Container_Switches", typeof(RectTransform), typeof(GridLayoutGroup));
            containerObj.transform.SetParent(voltage.transform, false);
            RectTransform contRt = containerObj.GetComponent<RectTransform>();
            contRt.anchorMin = new Vector2(0.5f, 0f);
            contRt.anchorMax = new Vector2(0.5f, 0f);
            contRt.anchoredPosition = new Vector2(0f, 150f);
            contRt.sizeDelta = new Vector2(560f, 220f);

            GridLayoutGroup grid = containerObj.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(165f, 95f);
            grid.spacing = new Vector2(25f, 20f);
            grid.childAlignment = TextAnchor.MiddleCenter;

            // Tạo 6 công tắc VoltageSwitch
            int totalSwitches = 6;
            int[] defaultValues = new int[] { 100, 80, 40, 60, -30, -50 };

            for (int i = 0; i < totalSwitches; i++)
            {
                string swName = $"Switch_{i + 1}";
                Transform swTrans = containerObj.transform.Find(swName);
                GameObject swObj = swTrans != null ? swTrans.gameObject : new GameObject(swName, typeof(RectTransform), typeof(Image), typeof(Button), typeof(VoltageSwitch));
                swObj.transform.SetParent(containerObj.transform, false);

                VoltageSwitch vSwitch = swObj.GetComponent<VoltageSwitch>();
                vSwitch.voltageValue = defaultValues[i];
                vSwitch.switchLabel = $"MẠCH #{i + 1}";

                Image swBg = swObj.GetComponent<Image>();
                swBg.color = new Color(0.12f, 0.15f, 0.18f, 1f);
                vSwitch.backgroundImage = swBg;

                Button swBtn = swObj.GetComponent<Button>();
                vSwitch.button = swBtn;

                // Label Text (MẠCH #X)
                Transform lblTrans = swObj.transform.Find("LabelText");
                GameObject lblObj = lblTrans != null ? lblTrans.gameObject : new GameObject("LabelText", typeof(RectTransform), typeof(TextMeshProUGUI));
                lblObj.transform.SetParent(swObj.transform, false);
                RectTransform lblRt = lblObj.GetComponent<RectTransform>();
                lblRt.anchorMin = new Vector2(0f, 0.6f);
                lblRt.anchorMax = new Vector2(1f, 1f);
                lblRt.sizeDelta = Vector2.zero;
                lblRt.anchoredPosition = new Vector2(0f, -5f);
                TextMeshProUGUI lblTmp = lblObj.GetComponent<TextMeshProUGUI>();
                lblTmp.text = vSwitch.switchLabel;
                lblTmp.fontSize = 14;
                lblTmp.alignment = TextAlignmentOptions.Center;
                lblTmp.color = new Color(0.7f, 0.75f, 0.8f, 1f);
                vSwitch.labelTmp = lblTmp;

                // Value Text (+100V)
                Transform valTrans = swObj.transform.Find("ValueText");
                GameObject valObj = valTrans != null ? valTrans.gameObject : new GameObject("ValueText", typeof(RectTransform), typeof(TextMeshProUGUI));
                valObj.transform.SetParent(swObj.transform, false);
                RectTransform valRt = valObj.GetComponent<RectTransform>();
                valRt.anchorMin = new Vector2(0f, 0.2f);
                valRt.anchorMax = new Vector2(1f, 0.65f);
                valRt.sizeDelta = Vector2.zero;
                valRt.anchoredPosition = Vector2.zero;
                TextMeshProUGUI valTmp = valObj.GetComponent<TextMeshProUGUI>();
                valTmp.fontSize = 20;
                valTmp.alignment = TextAlignmentOptions.Center;
                valTmp.fontStyle = FontStyles.Bold;
                vSwitch.valueTmp = valTmp;

                // Status LED
                Transform ledTrans = swObj.transform.Find("StatusLED");
                GameObject ledObj = ledTrans != null ? ledTrans.gameObject : new GameObject("StatusLED", typeof(RectTransform), typeof(Image));
                ledObj.transform.SetParent(swObj.transform, false);
                RectTransform swLedRt = ledObj.GetComponent<RectTransform>();
                swLedRt.anchorMin = new Vector2(0.5f, 0.1f);
                swLedRt.anchorMax = new Vector2(0.5f, 0.1f);
                swLedRt.anchoredPosition = Vector2.zero;
                swLedRt.sizeDelta = new Vector2(40f, 8f);
                Image swLedImg = ledObj.GetComponent<Image>();
                swLedImg.color = vSwitch.offLedColor;
                vSwitch.statusLed = swLedImg;

                vSwitch.UpdateVisual();
            }

            voltage.CollectSwitches();
            voltage.CalculateVoltage();

            EditorUtility.SetDirty(voltage);
            Debug.Log("<color=green><b>[Stage2_VoltageEditor]</b> Đã tự động tạo giao diện Vòng 2 hoàn chỉnh!</color>");
        }
    }
}
