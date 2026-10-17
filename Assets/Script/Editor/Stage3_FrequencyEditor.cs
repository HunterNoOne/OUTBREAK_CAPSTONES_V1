using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

namespace Outbreak.Interaction.GeneratorPuzzle.Editor
{
    [CustomEditor(typeof(Stage3_Frequency))]
    public class Stage3_FrequencyEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            Stage3_Frequency freq = (Stage3_Frequency)target;

            EditorGUILayout.Space(15);
            EditorGUILayout.LabelField("⚡ Stage 3 Quick Tools", EditorStyles.boldLabel);

            // Nút 1: Tự động dựng giao diện nếu chưa có
            GUI.backgroundColor = new Color(0.2f, 0.6f, 1f, 1f);
            if (GUILayout.Button("🛠️ Tự Động Tạo Giao Diện Đầy Đủ (Auto-Build UI)", GUILayout.Height(36)))
            {
                BuildStage3UI(freq);
            }

            EditorGUILayout.Space(5);

            // Nút 2: Randomize đề bài
            GUI.backgroundColor = new Color(0.2f, 0.85f, 0.45f, 1f);
            if (GUILayout.Button("🎲 Tạo Đề Bài Mới (Randomize Target Wave)", GUILayout.Height(32)))
            {
                Undo.RecordObject(freq, "Randomize Frequency Wave");
                freq.GenerateSolvablePuzzle();
                EditorUtility.SetDirty(freq);
            }

            EditorGUILayout.Space(5);

            // Nút 3: Test Solve
            GUI.backgroundColor = new Color(1f, 0.75f, 0.2f, 1f);
            if (GUILayout.Button("⚡ Thử Nghiệm Khớp Sóng 100% (Auto-Solve Test)", GUILayout.Height(28)))
            {
                freq.AutoSolveForTest();
                EditorUtility.SetDirty(freq);
            }

            GUI.backgroundColor = Color.white;
        }

        [MenuItem("GameObject/UI/Outbreak - Tạo Panel Vòng 3 (Frequency)", false, 11)]
        public static void CreateStage3PanelMenu(MenuCommand menuCommand)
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
                EditorUtility.DisplayDialog("Thông báo", "Vui lòng chọn GameObject 'Panel_GeneratorPuzzle' trong Hierarchy trước khi tạo Panel Vòng 3!", "OK");
                return;
            }

            // Kiểm tra xem đã có Panel_Stage3_Frequency chưa
            Transform existing = parent.transform.Find("Panel_Stage3_Frequency");
            GameObject panelObj;
            if (existing != null)
            {
                panelObj = existing.gameObject;
            }
            else
            {
                panelObj = new GameObject("Panel_Stage3_Frequency", typeof(RectTransform));
                GameObjectUtility.SetParentAndAlign(panelObj, parent);
                Undo.RegisterCreatedObjectUndo(panelObj, "Create Panel_Stage3_Frequency");
            }

            Stage3_Frequency stage3 = panelObj.GetComponent<Stage3_Frequency>();
            if (stage3 == null)
            {
                stage3 = Undo.AddComponent<Stage3_Frequency>(panelObj);
            }

            BuildStage3UI(stage3);

            // Gán vào GeneratorPuzzleUI nếu có
            GeneratorPuzzleUI puzzleUI = parent.GetComponent<GeneratorPuzzleUI>();
            if (puzzleUI == null) puzzleUI = parent.GetComponentInParent<GeneratorPuzzleUI>();
            if (puzzleUI != null)
            {
                Undo.RecordObject(puzzleUI, "Assign Frequency Panel");
                puzzleUI.frequencyPanel = panelObj;
                EditorUtility.SetDirty(puzzleUI);
            }

            Selection.activeGameObject = panelObj;
            EditorUtility.SetDirty(panelObj);
            Debug.Log("<color=green><b>[Stage3_Frequency]</b> Đã tạo thành công Panel Vòng 3 (Frequency) trong Hierarchy!</color>");
        }

        public static void BuildStage3UI(Stage3_Frequency freq)
        {
            Undo.RegisterFullObjectHierarchyUndo(freq.gameObject, "Build Stage 3 UI");

            RectTransform rootRt = freq.GetComponent<RectTransform>();
            if (rootRt == null)
            {
                rootRt = freq.gameObject.AddComponent<RectTransform>();
            }

            // Đảm bảo Panel phủ vừa vặn
            rootRt.anchorMin = new Vector2(0f, 0f);
            rootRt.anchorMax = new Vector2(1f, 1f);
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // 1. Tiêu đề
            Transform titleTrans = freq.transform.Find("Header_Title");
            GameObject titleObj = titleTrans != null ? titleTrans.gameObject : new GameObject("Header_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(freq.transform, false);
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 1f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -35f);
            titleRt.sizeDelta = new Vector2(600f, 45f);
            TextMeshProUGUI titleTmp = titleObj.GetComponent<TextMeshProUGUI>();
            titleTmp.text = "⚡ ĐỒNG BỘ TẦN SỐ SÓNG MÁY PHÁT ⚡";
            titleTmp.fontSize = 25;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.color = new Color(0.2f, 0.9f, 1f, 1f);

            // 2. Màn hình Oscilloscope (Center Top)
            Transform oscTrans = freq.transform.Find("Panel_Oscilloscope");
            GameObject oscObj = oscTrans != null ? oscTrans.gameObject : new GameObject("Panel_Oscilloscope", typeof(RectTransform), typeof(Image));
            oscObj.transform.SetParent(freq.transform, false);
            RectTransform oscRt = oscObj.GetComponent<RectTransform>();
            oscRt.anchorMin = new Vector2(0.5f, 1f);
            oscRt.anchorMax = new Vector2(0.5f, 1f);
            oscRt.anchoredPosition = new Vector2(0f, -160f);
            oscRt.sizeDelta = new Vector2(580f, 190f);
            Image oscBg = oscObj.GetComponent<Image>();
            oscBg.color = new Color(0.03f, 0.07f, 0.05f, 0.98f); // CRT Deep Phosphor

            // Nhãn tiêu đề màn hình CRT góc trên trái
            Transform oscHeaderTrans = oscObj.transform.Find("CRT_Label");
            GameObject oscHeaderObj = oscHeaderTrans != null ? oscHeaderTrans.gameObject : new GameObject("CRT_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            oscHeaderObj.transform.SetParent(oscObj.transform, false);
            RectTransform oscHeadRt = oscHeaderObj.GetComponent<RectTransform>();
            oscHeadRt.anchorMin = new Vector2(0f, 1f);
            oscHeadRt.anchorMax = new Vector2(0f, 1f);
            oscHeadRt.pivot = new Vector2(0f, 1f);
            oscHeadRt.anchoredPosition = new Vector2(15f, -8f);
            oscHeadRt.sizeDelta = new Vector2(250f, 20f);
            TextMeshProUGUI oscHeadTmp = oscHeaderObj.GetComponent<TextMeshProUGUI>();
            oscHeadTmp.text = "● OSCILLOSCOPE // AC SYNCHROSCOPE";
            oscHeadTmp.fontSize = 11;
            oscHeadTmp.color = new Color(0.2f, 0.8f, 0.45f, 0.8f);

            // Text % Match góc trên phải
            Transform syncTrans = oscObj.transform.Find("Text_SyncPercent");
            GameObject syncObj = syncTrans != null ? syncTrans.gameObject : new GameObject("Text_SyncPercent", typeof(RectTransform), typeof(TextMeshProUGUI));
            syncObj.transform.SetParent(oscObj.transform, false);
            RectTransform syncRt = syncObj.GetComponent<RectTransform>();
            syncRt.anchorMin = new Vector2(1f, 1f);
            syncRt.anchorMax = new Vector2(1f, 1f);
            syncRt.pivot = new Vector2(1f, 1f);
            syncRt.anchoredPosition = new Vector2(-15f, -8f);
            syncRt.sizeDelta = new Vector2(180f, 24f);
            TextMeshProUGUI syncTmp = syncObj.GetComponent<TextMeshProUGUI>();
            syncTmp.text = "SYNC: 65%";
            syncTmp.fontSize = 15;
            syncTmp.alignment = TextAlignmentOptions.Right;
            syncTmp.fontStyle = FontStyles.Bold;
            syncTmp.color = new Color(0.96f, 0.75f, 0.1f, 1f);
            freq.syncPercentTmp = syncTmp;

            // Đèn LED báo Sync góc trên phải (cạnh Text)
            Transform ledTrans = oscObj.transform.Find("LED_Sync");
            GameObject ledObj = ledTrans != null ? ledTrans.gameObject : new GameObject("LED_Sync", typeof(RectTransform), typeof(Image));
            ledObj.transform.SetParent(oscObj.transform, false);
            RectTransform ledRt = ledObj.GetComponent<RectTransform>();
            ledRt.anchorMin = new Vector2(1f, 1f);
            ledRt.anchorMax = new Vector2(1f, 1f);
            ledRt.pivot = new Vector2(1f, 1f);
            ledRt.anchoredPosition = new Vector2(-125f, -12f);
            ledRt.sizeDelta = new Vector2(12f, 12f);
            Image ledImg = ledObj.GetComponent<Image>();
            ledImg.color = new Color(0.96f, 0.75f, 0.1f, 1f);
            freq.syncStatusLed = ledImg;

            // Đường sóng tham chiếu mục tiêu (Target Wave)
            Transform targetWaveTrans = oscObj.transform.Find("Wave_Target");
            GameObject targetWaveObj = targetWaveTrans != null ? targetWaveTrans.gameObject : new GameObject("Wave_Target", typeof(RectTransform), typeof(UIWaveformRenderer));
            targetWaveObj.transform.SetParent(oscObj.transform, false);
            RectTransform targetWaveRt = targetWaveObj.GetComponent<RectTransform>();
            targetWaveRt.anchorMin = Vector2.zero;
            targetWaveRt.anchorMax = Vector2.one;
            targetWaveRt.sizeDelta = Vector2.zero;
            UIWaveformRenderer targetWave = targetWaveObj.GetComponent<UIWaveformRenderer>();
            targetWave.frequency = 5f;
            targetWave.amplitude = 40f;
            targetWave.color = new Color(0.2f, 0.75f, 1f, 0.65f); // Cyan
            targetWave.lineThickness = 3.2f;
            freq.targetWaveRenderer = targetWave;

            // Đường sóng người chơi điều khiển (Player Wave)
            Transform playerWaveTrans = oscObj.transform.Find("Wave_Player");
            GameObject playerWaveObj = playerWaveTrans != null ? playerWaveTrans.gameObject : new GameObject("Wave_Player", typeof(RectTransform), typeof(UIWaveformRenderer));
            playerWaveObj.transform.SetParent(oscObj.transform, false);
            RectTransform playerWaveRt = playerWaveObj.GetComponent<RectTransform>();
            playerWaveRt.anchorMin = Vector2.zero;
            playerWaveRt.anchorMax = Vector2.one;
            playerWaveRt.sizeDelta = Vector2.zero;
            UIWaveformRenderer playerWave = playerWaveObj.GetComponent<UIWaveformRenderer>();
            playerWave.frequency = 3.5f;
            playerWave.amplitude = 25f;
            playerWave.color = new Color(0.95f, 0.3f, 0.2f, 0.95f); // Đỏ lệch sóng
            playerWave.lineThickness = 4.0f;
            freq.playerWaveRenderer = playerWave;

            // 3. Khung Status Card cảnh báo & hướng dẫn
            Transform statusCardTrans = freq.transform.Find("Panel_StatusCard");
            GameObject statusCardObj = statusCardTrans != null ? statusCardTrans.gameObject : new GameObject("Panel_StatusCard", typeof(RectTransform), typeof(Image));
            statusCardObj.transform.SetParent(freq.transform, false);
            RectTransform scRt = statusCardObj.GetComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0.5f, 1f);
            scRt.anchorMax = new Vector2(0.5f, 1f);
            scRt.anchoredPosition = new Vector2(0f, -270f);
            scRt.sizeDelta = new Vector2(580f, 32f);
            Image scBg = statusCardObj.GetComponent<Image>();
            scBg.color = new Color(0.06f, 0.08f, 0.12f, 0.95f);

            Transform statusTextTrans = statusCardObj.transform.Find("Text_StatusMessage");
            GameObject statusObj = statusTextTrans != null ? statusTextTrans.gameObject : new GameObject("Text_StatusMessage", typeof(RectTransform), typeof(TextMeshProUGUI));
            statusObj.transform.SetParent(statusCardObj.transform, false);
            RectTransform statusRt = statusObj.GetComponent<RectTransform>();
            statusRt.anchorMin = Vector2.zero;
            statusRt.anchorMax = Vector2.one;
            statusRt.sizeDelta = Vector2.zero;
            statusRt.anchoredPosition = Vector2.zero;
            TextMeshProUGUI statusTmp = statusObj.GetComponent<TextMeshProUGUI>();
            statusTmp.text = "CÂN CHỈNH TẦN SỐ VÀ BIÊN ĐỘ ĐỂ KHỚP ĐƯỜNG SÓNG CHUẨN";
            statusTmp.fontSize = 14;
            statusTmp.alignment = TextAlignmentOptions.Center;
            statusTmp.fontStyle = FontStyles.Bold;
            statusTmp.color = new Color(0.96f, 0.75f, 0.1f, 1f);
            freq.statusMessageTmp = statusTmp;

            // 4. Thanh nạp ổn định dòng điện (Stabilize bar)
            Transform stabTrans = freq.transform.Find("Slider_Stabilize");
            GameObject stabObj = stabTrans != null ? stabTrans.gameObject : new GameObject("Slider_Stabilize", typeof(RectTransform), typeof(Slider));
            stabObj.transform.SetParent(freq.transform, false);
            RectTransform stabRt = stabObj.GetComponent<RectTransform>();
            stabRt.anchorMin = new Vector2(0.5f, 1f);
            stabRt.anchorMax = new Vector2(0.5f, 1f);
            stabRt.anchoredPosition = new Vector2(0f, -295f);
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
            stabFillImg.color = new Color(0.1f, 1f, 0.45f, 1f);
            stabSlider.fillRect = stabFillRt;
            freq.stabilizeSlider = stabSlider;

            // Text Countdown
            Transform stabTextTrans = freq.transform.Find("Text_StabilizeCountdown");
            GameObject stabTextObj = stabTextTrans != null ? stabTextTrans.gameObject : new GameObject("Text_StabilizeCountdown", typeof(RectTransform), typeof(TextMeshProUGUI));
            stabTextObj.transform.SetParent(freq.transform, false);
            RectTransform stabTxtRt = stabTextObj.GetComponent<RectTransform>();
            stabTxtRt.anchorMin = new Vector2(0.5f, 1f);
            stabTxtRt.anchorMax = new Vector2(0.5f, 1f);
            stabTxtRt.anchoredPosition = new Vector2(0f, -312f);
            stabTxtRt.sizeDelta = new Vector2(440f, 18f);
            TextMeshProUGUI stabTmp = stabTextObj.GetComponent<TextMeshProUGUI>();
            stabTmp.text = "";
            stabTmp.fontSize = 13;
            stabTmp.alignment = TextAlignmentOptions.Center;
            stabTmp.color = new Color(0.2f, 1f, 0.5f, 1f);
            freq.stabilizeCountdownTmp = stabTmp;

            // 5. Panel Controls: 2 Thanh trượt Tần số và Biên độ
            Transform ctrlTrans = freq.transform.Find("Panel_Controls");
            GameObject ctrlObj = ctrlTrans != null ? ctrlTrans.gameObject : new GameObject("Panel_Controls", typeof(RectTransform), typeof(Image));
            ctrlObj.transform.SetParent(freq.transform, false);
            RectTransform ctrlRt = ctrlObj.GetComponent<RectTransform>();
            ctrlRt.anchorMin = new Vector2(0.5f, 0f);
            ctrlRt.anchorMax = new Vector2(0.5f, 0f);
            ctrlRt.anchoredPosition = new Vector2(0f, 85f);
            ctrlRt.sizeDelta = new Vector2(580f, 135f);
            Image ctrlBg = ctrlObj.GetComponent<Image>();
            ctrlBg.color = new Color(0.08f, 0.11f, 0.15f, 0.98f);

            // --- HÀNG 1: TẦN SỐ (FREQUENCY) ---
            CreateControlRow(ctrlObj.transform, "Row_Frequency", 35f, "TẦN SỐ (Hz)", "50.0 Hz", out Slider fSlider, out Button fMinus, out Button fPlus, out TextMeshProUGUI fValTmp);
            fSlider.minValue = 30f;
            fSlider.maxValue = 70f;
            freq.frequencySlider = fSlider;
            freq.freqMinusBtn = fMinus;
            freq.freqPlusBtn = fPlus;
            freq.playerFrequencyTmp = fValTmp;

            // --- HÀNG 2: BIÊN ĐỘ (AMPLITUDE) ---
            CreateControlRow(ctrlObj.transform, "Row_Amplitude", -25f, "BIÊN ĐỘ (V)", "38 V", out Slider aSlider, out Button aMinus, out Button aPlus, out TextMeshProUGUI aValTmp);
            aSlider.minValue = 15f;
            aSlider.maxValue = 65f;
            freq.amplitudeSlider = aSlider;
            freq.ampMinusBtn = aMinus;
            freq.ampPlusBtn = aPlus;
            freq.playerAmplitudeTmp = aValTmp;

            freq.AutoWireComponents();
            freq.GenerateSolvablePuzzle();

            EditorUtility.SetDirty(freq);
            Debug.Log("<color=green><b>[Stage3_FrequencyEditor]</b> Đã tự động tạo giao diện Vòng 3 (Oscilloscope) hoàn chỉnh!</color>");
        }

        private static void CreateControlRow(Transform parent, string rowName, float posY, string label, string defaultVal,
            out Slider slider, out Button minusBtn, out Button plusBtn, out TextMeshProUGUI valueTmp)
        {
            Transform rowTrans = parent.Find(rowName);
            GameObject rowObj = rowTrans != null ? rowTrans.gameObject : new GameObject(rowName, typeof(RectTransform));
            rowObj.transform.SetParent(parent, false);
            RectTransform rowRt = rowObj.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.5f, 0.5f);
            rowRt.anchorMax = new Vector2(0.5f, 0.5f);
            rowRt.anchoredPosition = new Vector2(0f, posY);
            rowRt.sizeDelta = new Vector2(540f, 40f);

            // Label
            Transform lblTrans = rowObj.transform.Find("Label");
            GameObject lblObj = lblTrans != null ? lblTrans.gameObject : new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblObj.transform.SetParent(rowObj.transform, false);
            RectTransform lblRt = lblObj.GetComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(0f, 0.5f);
            lblRt.anchorMax = new Vector2(0f, 0.5f);
            lblRt.pivot = new Vector2(0f, 0.5f);
            lblRt.anchoredPosition = new Vector2(5f, 0f);
            lblRt.sizeDelta = new Vector2(110f, 30f);
            TextMeshProUGUI lTmp = lblObj.GetComponent<TextMeshProUGUI>();
            lTmp.text = label;
            lTmp.fontSize = 12;
            lTmp.alignment = TextAlignmentOptions.Left;
            lTmp.color = new Color(0.7f, 0.8f, 0.9f, 1f);

            // Button Minus [-]
            Transform minusTrans = rowObj.transform.Find("Btn_Minus");
            GameObject minusObj = minusTrans != null ? minusTrans.gameObject : new GameObject("Btn_Minus", typeof(RectTransform), typeof(Image), typeof(Button));
            minusObj.transform.SetParent(rowObj.transform, false);
            RectTransform mRt = minusObj.GetComponent<RectTransform>();
            mRt.anchorMin = new Vector2(0f, 0.5f);
            mRt.anchorMax = new Vector2(0f, 0.5f);
            mRt.anchoredPosition = new Vector2(135f, 0f);
            mRt.sizeDelta = new Vector2(30f, 30f);
            minusObj.GetComponent<Image>().color = new Color(0.15f, 0.2f, 0.28f, 1f);
            minusBtn = minusObj.GetComponent<Button>();

            Transform mTextTrans = minusObj.transform.Find("Text");
            GameObject mTextObj = mTextTrans != null ? mTextTrans.gameObject : new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            mTextObj.transform.SetParent(minusObj.transform, false);
            RectTransform mtRt = mTextObj.GetComponent<RectTransform>();
            mtRt.anchorMin = Vector2.zero;
            mtRt.anchorMax = Vector2.one;
            mtRt.sizeDelta = Vector2.zero;
            TextMeshProUGUI mtTmp = mTextObj.GetComponent<TextMeshProUGUI>();
            mtTmp.text = "-";
            mtTmp.fontSize = 20;
            mtTmp.alignment = TextAlignmentOptions.Center;

            // Slider
            Transform slTrans = rowObj.transform.Find("Slider");
            GameObject slObj = slTrans != null ? slTrans.gameObject : new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            slObj.transform.SetParent(rowObj.transform, false);
            RectTransform slRt = slObj.GetComponent<RectTransform>();
            slRt.anchorMin = new Vector2(0f, 0.5f);
            slRt.anchorMax = new Vector2(0f, 0.5f);
            slRt.anchoredPosition = new Vector2(280f, 0f);
            slRt.sizeDelta = new Vector2(230f, 20f);
            slider = slObj.GetComponent<Slider>();

            // Slider Background
            Transform slBgTrans = slObj.transform.Find("Background");
            GameObject slBgObj = slBgTrans != null ? slBgTrans.gameObject : new GameObject("Background", typeof(RectTransform), typeof(Image));
            slBgObj.transform.SetParent(slObj.transform, false);
            RectTransform slBgRt = slBgObj.GetComponent<RectTransform>();
            slBgRt.anchorMin = Vector2.zero;
            slBgRt.anchorMax = Vector2.one;
            slBgRt.sizeDelta = Vector2.zero;
            slBgObj.GetComponent<Image>().color = new Color(0.12f, 0.16f, 0.22f, 1f);

            // Slider Fill Area
            Transform faTrans = slObj.transform.Find("Fill Area");
            GameObject faObj = faTrans != null ? faTrans.gameObject : new GameObject("Fill Area", typeof(RectTransform));
            faObj.transform.SetParent(slObj.transform, false);
            RectTransform faRt = faObj.GetComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.sizeDelta = Vector2.zero;

            Transform fillTrans = faObj.transform.Find("Fill");
            GameObject fillObj = fillTrans != null ? fillTrans.gameObject : new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObj.transform.SetParent(faObj.transform, false);
            RectTransform fillRt = fillObj.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.sizeDelta = Vector2.zero;
            fillObj.GetComponent<Image>().color = new Color(0.2f, 0.8f, 1f, 1f);
            slider.fillRect = fillRt;

            // Button Plus [+]
            Transform plusTrans = rowObj.transform.Find("Btn_Plus");
            GameObject plusObj = plusTrans != null ? plusTrans.gameObject : new GameObject("Btn_Plus", typeof(RectTransform), typeof(Image), typeof(Button));
            plusObj.transform.SetParent(rowObj.transform, false);
            RectTransform pRt = plusObj.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 0.5f);
            pRt.anchorMax = new Vector2(0f, 0.5f);
            pRt.anchoredPosition = new Vector2(415f, 0f);
            pRt.sizeDelta = new Vector2(30f, 30f);
            plusObj.GetComponent<Image>().color = new Color(0.15f, 0.2f, 0.28f, 1f);
            plusBtn = plusObj.GetComponent<Button>();

            Transform pTextTrans = plusObj.transform.Find("Text");
            GameObject pTextObj = pTextTrans != null ? pTextTrans.gameObject : new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            pTextObj.transform.SetParent(plusObj.transform, false);
            RectTransform ptRt = pTextObj.GetComponent<RectTransform>();
            ptRt.anchorMin = Vector2.zero;
            ptRt.anchorMax = Vector2.one;
            ptRt.sizeDelta = Vector2.zero;
            TextMeshProUGUI ptTmp = pTextObj.GetComponent<TextMeshProUGUI>();
            ptTmp.text = "+";
            ptTmp.fontSize = 20;
            ptTmp.alignment = TextAlignmentOptions.Center;

            // Value Display Text
            Transform vTextTrans = rowObj.transform.Find("Text_Value");
            GameObject vTextObj = vTextTrans != null ? vTextTrans.gameObject : new GameObject("Text_Value", typeof(RectTransform), typeof(TextMeshProUGUI));
            vTextObj.transform.SetParent(rowObj.transform, false);
            RectTransform vtRt = vTextObj.GetComponent<RectTransform>();
            vtRt.anchorMin = new Vector2(1f, 0.5f);
            vtRt.anchorMax = new Vector2(1f, 0.5f);
            vtRt.pivot = new Vector2(1f, 0.5f);
            vtRt.anchoredPosition = new Vector2(-5f, 0f);
            vtRt.sizeDelta = new Vector2(80f, 30f);
            valueTmp = vTextObj.GetComponent<TextMeshProUGUI>();
            valueTmp.text = defaultVal;
            valueTmp.fontSize = 15;
            valueTmp.alignment = TextAlignmentOptions.Right;
            valueTmp.fontStyle = FontStyles.Bold;
            valueTmp.color = new Color(0.2f, 0.9f, 1f, 1f);
        }
    }
}
