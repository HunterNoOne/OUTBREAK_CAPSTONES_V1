using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Outbreak.EditorScripts
{
    public class QuizUISetup : EditorWindow
    {
        [MenuItem("OUTBREAK/Setup Quiz UI Canvas (Metro Survival Style)")]
        public static void CreateQuizCanvas()
        {
            // 0. Ensure EventSystem exists in the scene for UI clicks
            if (UnityEngine.EventSystems.EventSystem.current == null)
            {
                GameObject eventSystemGO = new GameObject("EventSystem");
                eventSystemGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
                eventSystemGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            // 1. Create Canvas
            GameObject canvasGO = new GameObject("QuizCanvas");
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            
            canvasGO.AddComponent<GraphicRaycaster>();

            // Attach QuizUIController
            QuizUIController controller = canvasGO.AddComponent<QuizUIController>();

            // 2. Modal Overlay (Atmospheric dark vignette)
            GameObject modalGO = CreateUIObject("QuizModalPanel", canvasGO.transform);
            Image modalImg = modalGO.AddComponent<Image>();
            modalImg.color = new Color32(12, 10, 9, 215); // Deep charcoal shadow
            SetRect(modalGO, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // 3. Main Survival Tablet Frame (Khung tablet da & kim loại phong cách Metro)
            GameObject tabletFrameGO = CreateUIObject("MetroTablet_Frame", modalGO.transform);
            SetRect(tabletFrameGO, new Vector2(0.12f, 0.08f), new Vector2(0.88f, 0.92f), Vector2.zero, Vector2.zero);
            Image frameImg = tabletFrameGO.AddComponent<Image>();
            frameImg.color = new Color32(43, 30, 22, 255); // Aged Leather Brown #2B1E16

            // --- Cột thiết bị cơ khí bên trái (La bàn / Đồng hồ áp suất / Công tắc) ---
            GameObject leftPanelGO = CreateUIObject("Left_ApparatusPanel", tabletFrameGO.transform);
            SetRect(leftPanelGO, new Vector2(0f, 0f), new Vector2(0.18f, 1f), Vector2.zero, Vector2.zero);
            Image leftImg = leftPanelGO.AddComponent<Image>();
            leftImg.color = new Color32(40, 44, 45, 255); // Oxidized Industrial Steel

            // Vành la bàn / Đồng hồ đo kim analog
            GameObject compassGO = CreateUIObject("AnalogCompass_Dial", leftPanelGO.transform);
            SetRect(compassGO, new Vector2(0.15f, 0.68f), new Vector2(0.85f, 0.94f), Vector2.zero, Vector2.zero);
            Image compassImg = compassGO.AddComponent<Image>();
            compassImg.color = new Color32(65, 70, 72, 255);
            TextMeshProUGUI txtCompass = CreateText("Dial_Mark", compassGO.transform, "NWSE\n[▲]", 22, TextAlignmentOptions.Center);
            txtCompass.color = new Color32(217, 119, 6, 255); // Brass / Amber
            SetRect(txtCompass.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Đồng hồ đo áp / Geiger Counter Mini
            GameObject gaugeGO = CreateUIObject("AnalogGauge_Dial", leftPanelGO.transform);
            SetRect(gaugeGO, new Vector2(0.2f, 0.44f), new Vector2(0.8f, 0.64f), Vector2.zero, Vector2.zero);
            Image gaugeImg = gaugeGO.AddComponent<Image>();
            gaugeImg.color = new Color32(50, 54, 56, 255);
            TextMeshProUGUI txtGauge = CreateText("Gauge_Mark", gaugeGO.transform, "RAD\n0.42", 20, TextAlignmentOptions.Center);
            txtGauge.color = new Color32(234, 179, 8, 255); // Warning Yellow
            SetRect(txtGauge.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Công tắc chuyển mạch cơ khí (Toggle Switch)
            GameObject switchGO = CreateUIObject("ToggleSwitch_Plate", leftPanelGO.transform);
            SetRect(switchGO, new Vector2(0.25f, 0.12f), new Vector2(0.75f, 0.38f), Vector2.zero, Vector2.zero);
            Image switchImg = switchGO.AddComponent<Image>();
            switchImg.color = new Color32(28, 30, 31, 255);
            TextMeshProUGUI txtSwitch = CreateText("Switch_Label", switchGO.transform, "PWR\n[ | ]", 20, TextAlignmentOptions.Center);
            txtSwitch.color = new Color32(156, 163, 175, 255);
            SetRect(txtSwitch.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // --- Khung bản đồ giấy cổ / Bản tin tác chiến ở giữa ---
            GameObject panelQuizGO = CreateUIObject("Panel_Quiz", tabletFrameGO.transform);
            SetRect(panelQuizGO, new Vector2(0.19f, 0.03f), new Vector2(0.97f, 0.97f), Vector2.zero, Vector2.zero);
            Image paperImg = panelQuizGO.AddComponent<Image>();
            paperImg.color = new Color32(204, 185, 148, 255); // Vintage Parchment / Yellowed Paper #CCB994
            controller.GetType().GetField("panelQuiz", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, panelQuizGO);

            // Khung nẹp góc kim loại bắt vít (Bolted Metal Corner Brackets)
            CreateCornerBracket("Bracket_TL", panelQuizGO.transform, new Vector2(0, 0.88f), new Vector2(0.12f, 1f));
            CreateCornerBracket("Bracket_TR", panelQuizGO.transform, new Vector2(0.88f, 0.88f), new Vector2(1f, 1f));
            CreateCornerBracket("Bracket_BL", panelQuizGO.transform, new Vector2(0, 0), new Vector2(0.12f, 0.12f));
            CreateCornerBracket("Bracket_BR", panelQuizGO.transform, new Vector2(0.88f, 0), new Vector2(1f, 0.12f));

            // --- Header: Đóng dấu quân sự / Tiêu đề nhật trình ---
            GameObject headerGO = CreateUIObject("HeaderPanel", panelQuizGO.transform);
            SetRect(headerGO, new Vector2(0.08f, 0.86f), new Vector2(0.92f, 0.98f), Vector2.zero, Vector2.zero);
            
            TextMeshProUGUI txtTitle = CreateText("Text_Title", headerGO.transform, "BẢN ĐỒ CHIẾN THUẬT & TRUY VẾT DỊCH TỄ", 34, TextAlignmentOptions.Center);
            txtTitle.color = new Color32(44, 34, 25, 255); // Mực in cổ đen nâu
            txtTitle.fontStyle = FontStyles.Bold;
            SetRect(txtTitle.gameObject, new Vector2(0, 0.45f), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            controller.GetType().GetField("txtTitle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtTitle);

            TextMeshProUGUI txtIndex = CreateText("Text_QuestionIndex", headerGO.transform, "MỤC 01 / 10", 24, TextAlignmentOptions.Left);
            txtIndex.color = new Color32(110, 40, 30, 255); // Dấu mộc đỏ quân sự
            txtIndex.fontStyle = FontStyles.Bold;
            SetRect(txtIndex.gameObject, new Vector2(0.02f, 0), new Vector2(0.4f, 0.45f), Vector2.zero, Vector2.zero);
            controller.GetType().GetField("txtQuestionIndex", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtIndex);

            // --- Thanh thời gian kiểu dây cháy chậm / vạch chia quân sự ---
            GameObject timerGO = CreateUIObject("TimerPanel", panelQuizGO.transform);
            SetRect(timerGO, new Vector2(0.08f, 0.81f), new Vector2(0.92f, 0.85f), Vector2.zero, Vector2.zero);

            GameObject sliderGO = CreateUIObject("Slider_Timer", timerGO.transform);
            SetRect(sliderGO, new Vector2(0, 0), new Vector2(0.88f, 1), Vector2.zero, Vector2.zero);
            Slider slider = sliderGO.AddComponent<Slider>();
            
            // Thanh nền rãnh kim loại rỉ sét
            Image sliderBg = sliderGO.AddComponent<Image>();
            sliderBg.color = new Color32(75, 60, 48, 255);

            GameObject fillArea = CreateUIObject("Fill Area", sliderGO.transform);
            SetRect(fillArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            GameObject fill = CreateUIObject("Fill", fillArea.transform);
            SetRect(fill, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color32(78, 128, 78, 255); // Military Olive Green
            slider.fillRect = fill.GetComponent<RectTransform>();
            controller.GetType().GetField("sliderTimer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, slider);
            controller.GetType().GetField("imgTimerFill", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, fillImg);

            TextMeshProUGUI txtTimer = CreateText("Text_Timer", timerGO.transform, "15s", 26, TextAlignmentOptions.Right);
            txtTimer.color = new Color32(80, 40, 30, 255);
            txtTimer.fontStyle = FontStyles.Bold;
            SetRect(txtTimer.gameObject, new Vector2(0.88f, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            controller.GetType().GetField("txtTimerCountdown", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtTimer);

            // --- Khung nội dung câu hỏi (Giấy ghi chú dán đè) ---
            GameObject questionGO = CreateUIObject("QuestionPanel", panelQuizGO.transform);
            SetRect(questionGO, new Vector2(0.08f, 0.58f), new Vector2(0.92f, 0.79f), Vector2.zero, Vector2.zero);
            Image qBg = questionGO.AddComponent<Image>();
            qBg.color = new Color32(220, 203, 170, 240); // Khung giấy nhạt dán đè
            
            TextMeshProUGUI txtQ = CreateText("Text_Question", questionGO.transform, "Nội dung chỉ lệnh y tế tác chiến...", 30, TextAlignmentOptions.TopLeft);
            txtQ.color = new Color32(28, 25, 23, 255);
            txtQ.textWrappingMode = TMPro.TextWrappingModes.Normal;
            txtQ.margin = new Vector4(20, 15, 20, 15);
            SetRect(txtQ.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            controller.GetType().GetField("txtQuestion", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtQ);

            // --- Danh sách 4 lựa chọn (Nút bấm kiểu tấm kim loại / nhãn dán quân phục) ---
            GameObject optionsGO = CreateUIObject("OptionsGroup", panelQuizGO.transform);
            SetRect(optionsGO, new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.55f), Vector2.zero, Vector2.zero);
            VerticalLayoutGroup vlg = optionsGO.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10;
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;

            Button[] btns = new Button[4];
            TextMeshProUGUI[] txtOpts = new TextMeshProUGUI[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject btnGO = CreateUIObject($"Button_Option{(char)('A' + i)}", optionsGO.transform);
                Image btnImg = btnGO.AddComponent<Image>();
                btnImg.color = new Color32(52, 43, 35, 245); // Dark Weathered Leather/Iron #342B23
                Button btn = btnGO.AddComponent<Button>();
                LayoutElement le = btnGO.AddComponent<LayoutElement>();
                le.minHeight = 56;
                
                TextMeshProUGUI t = CreateText("Text", btnGO.transform, $"{(char)('A' + i)}. [Lựa chọn chiến thuật]", 24, TextAlignmentOptions.Left);
                t.color = new Color32(235, 225, 205, 255);
                t.margin = new Vector4(25, 0, 20, 0);
                SetRect(t.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

                btns[i] = btn;
                txtOpts[i] = t;
            }
            controller.GetType().GetField("btnOptions", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, btns);
            controller.GetType().GetField("txtOptions", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtOpts);

            // 4. Feedback Panel (Con dấu Đóng Mộc Đỏ / Xanh phong cách Metro)
            GameObject panelFbGO = CreateUIObject("Panel_Feedback", panelQuizGO.transform);
            SetRect(panelFbGO, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image fbImg = panelFbGO.AddComponent<Image>();
            fbImg.color = new Color32(18, 16, 14, 248);
            panelFbGO.SetActive(false);
            controller.GetType().GetField("panelFeedback", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, panelFbGO);

            TextMeshProUGUI txtFbRes = CreateText("Text_Result", panelFbGO.transform, "XÁC NHẬN CHÍNH XÁC", 48, TextAlignmentOptions.Center);
            txtFbRes.fontStyle = FontStyles.Bold;
            SetRect(txtFbRes.gameObject, new Vector2(0, 0.72f), new Vector2(1, 0.9f), Vector2.zero, Vector2.zero);
            controller.GetType().GetField("txtFeedbackResult", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtFbRes);

            TextMeshProUGUI txtFbExp = CreateText("Text_Explanation", panelFbGO.transform, "Giải thích thông tin chuyên môn phòng dịch...", 28, TextAlignmentOptions.Center);
            txtFbExp.color = new Color32(215, 205, 185, 255);
            txtFbExp.textWrappingMode = TMPro.TextWrappingModes.Normal;
            SetRect(txtFbExp.gameObject, new Vector2(0.1f, 0.32f), new Vector2(0.9f, 0.65f), Vector2.zero, Vector2.zero);
            controller.GetType().GetField("txtFeedbackExplanation", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtFbExp);

            GameObject btnNextGO = CreateUIObject("Button_Next", panelFbGO.transform);
            SetRect(btnNextGO, new Vector2(0.35f, 0.12f), new Vector2(0.65f, 0.24f), Vector2.zero, Vector2.zero);
            Image nImg = btnNextGO.AddComponent<Image>();
            nImg.color = new Color32(78, 128, 78, 255); // Olive Green
            Button btnNext = btnNextGO.AddComponent<Button>();
            TextMeshProUGUI tNext = CreateText("Text", btnNextGO.transform, "TIẾP TỤC NHẬT TRÌNH →", 26, TextAlignmentOptions.Center);
            tNext.color = Color.white;
            tNext.fontStyle = FontStyles.Bold;
            SetRect(tNext.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            controller.GetType().GetField("btnNextQuestion", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, btnNext);

            // 5. Result Panel (Báo cáo tổng kết đợt sơ tán)
            GameObject panelResGO = CreateUIObject("Panel_Result", modalGO.transform);
            SetRect(panelResGO, new Vector2(0.2f, 0.15f), new Vector2(0.8f, 0.85f), Vector2.zero, Vector2.zero);
            Image resImg = panelResGO.AddComponent<Image>();
            resImg.color = new Color32(32, 26, 22, 255);
            panelResGO.SetActive(false);
            controller.GetType().GetField("panelResult", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, panelResGO);

            TextMeshProUGUI txtResTitle = CreateText("Text_Title", panelResGO.transform, "TỔNG KẾT ĐÁNH GIÁ SƠ TÁN", 46, TextAlignmentOptions.Center);
            txtResTitle.color = new Color32(234, 179, 8, 255);
            txtResTitle.fontStyle = FontStyles.Bold;
            SetRect(txtResTitle.gameObject, new Vector2(0, 0.82f), new Vector2(1, 0.98f), Vector2.zero, Vector2.zero);
            controller.GetType().GetField("txtResultTitle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtResTitle);

            TextMeshProUGUI txtResScore = CreateText("Text_Score", panelResGO.transform, "ĐẠT: 8 / 10 CÂU ĐÚNG", 36, TextAlignmentOptions.Center);
            txtResScore.color = new Color32(220, 210, 190, 255);
            SetRect(txtResScore.gameObject, new Vector2(0, 0.65f), new Vector2(1, 0.8f), Vector2.zero, Vector2.zero);
            controller.GetType().GetField("txtResultScore", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtResScore);

            GameObject passGO = CreateUIObject("Panel_Passed", panelResGO.transform);
            SetRect(passGO, new Vector2(0, 0.25f), new Vector2(1, 0.62f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI txtPass = CreateText("Text_Reward", passGO.transform, "★ XUẤT SẮC! THỜI GIAN CỨU VIỆN ĐÃ ĐƯỢC RÚT NGẮN TỐI ĐA ★", 30, TextAlignmentOptions.Center);
            txtPass.color = new Color32(78, 180, 78, 255);
            SetRect(txtPass.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            controller.GetType().GetField("panelPassedReward", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, passGO);
            controller.GetType().GetField("txtRewardNotification", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtPass);

            GameObject failGO = CreateUIObject("Panel_Failed", panelResGO.transform);
            SetRect(failGO, new Vector2(0, 0.25f), new Vector2(1, 0.62f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI txtFail = CreateText("Text_Advice", failGO.transform, "CẢNH BÁO: KẾT QUẢ KHÔNG ĐẠT YÊU CẦU PHÒNG DỊCH!", 28, TextAlignmentOptions.Center);
            txtFail.color = new Color32(220, 60, 60, 255);
            SetRect(txtFail.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            controller.GetType().GetField("panelFailedAdvice", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, failGO);
            controller.GetType().GetField("txtFailedAdvice", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtFail);

            GameObject btnCloseGO = CreateUIObject("Button_Close", panelResGO.transform);
            SetRect(btnCloseGO, new Vector2(0.32f, 0.08f), new Vector2(0.68f, 0.2f), Vector2.zero, Vector2.zero);
            Image cImg = btnCloseGO.AddComponent<Image>();
            cImg.color = new Color32(75, 60, 48, 255);
            Button btnClose = btnCloseGO.AddComponent<Button>();
            TextMeshProUGUI tClose = CreateText("Text", btnCloseGO.transform, "ĐÓNG TABLET [ESC]", 24, TextAlignmentOptions.Center);
            tClose.color = new Color32(230, 220, 200, 255);
            SetRect(tClose.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            controller.GetType().GetField("btnCloseQuiz", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, btnClose);

            // Ensure deactivated at start
            canvasGO.SetActive(false);
            
            Selection.activeGameObject = canvasGO;
            Debug.Log("<color=#F59E0B>[QuizUISetup] Đã tạo thành công QuizCanvas phong cách Metro Survival Tactical Tablet!</color>");
        }

        private static void CreateCornerBracket(string name, Transform parent, Vector2 min, Vector2 max)
        {
            GameObject bracketGO = CreateUIObject(name, parent);
            SetRect(bracketGO, min, max, Vector2.zero, Vector2.zero);
            Image img = bracketGO.AddComponent<Image>();
            img.color = new Color32(45, 48, 50, 230); // Oxidized Metal Corner
            img.raycastTarget = false;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            return go;
        }

        private static void SetRect(GameObject go, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, TextAlignmentOptions align)
        {
            GameObject go = CreateUIObject(name, parent);
            TextMeshProUGUI tmpro = go.AddComponent<TextMeshProUGUI>();
            tmpro.text = text;
            tmpro.fontSize = size;
            tmpro.alignment = align;
            tmpro.color = Color.white;
            tmpro.raycastTarget = false; // Tránh text chặn tia click vào Button
            return tmpro;
        }
    }
}
