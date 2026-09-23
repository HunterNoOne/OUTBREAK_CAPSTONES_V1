using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Outbreak.EditorScripts
{
    public class QuizUISetup : EditorWindow
    {
        [MenuItem("OUTBREAK/Setup Quiz UI Canvas")]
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

            // 2. Modal Panel
            GameObject modalGO = CreateUIObject("QuizModalPanel", canvasGO.transform);
            Image modalImg = modalGO.AddComponent<Image>();
            modalImg.color = new Color32(15, 23, 42, 230); // Dark Slate Blue
            SetRect(modalGO, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); // Stretch

            // 3. Main Quiz Panel
            GameObject panelQuizGO = CreateUIObject("Panel_Quiz", modalGO.transform);
            SetRect(panelQuizGO, new Vector2(0.2f, 0.1f), new Vector2(0.8f, 0.9f), Vector2.zero, Vector2.zero);
            controller.GetType().GetField("panelQuiz", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, panelQuizGO);

            // --- Header ---
            GameObject headerGO = CreateUIObject("HeaderPanel", panelQuizGO.transform);
            SetRect(headerGO, new Vector2(0, 0.85f), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            
            TextMeshProUGUI txtTitle = CreateText("Text_Title", headerGO.transform, "TRáº M KIáº¾N THá»¨C Y Táº¾", 40, TextAlignmentOptions.Center);
            SetRect(txtTitle.gameObject, new Vector2(0, 0.5f), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            controller.GetType().GetField("txtTitle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtTitle);

            TextMeshProUGUI txtIndex = CreateText("Text_QuestionIndex", headerGO.transform, "CÃ¢u 1 / 10", 30, TextAlignmentOptions.Left);
            SetRect(txtIndex.gameObject, new Vector2(0.05f, 0), new Vector2(0.4f, 0.5f), Vector2.zero, Vector2.zero);
            controller.GetType().GetField("txtQuestionIndex", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtIndex);

            TextMeshProUGUI txtSkill = CreateText("Text_SkillPoints", headerGO.transform, "Skill Point: 0", 30, TextAlignmentOptions.Right);
            txtSkill.color = new Color32(245, 158, 11, 255); // Yellow
            SetRect(txtSkill.gameObject, new Vector2(0.6f, 0), new Vector2(0.95f, 0.5f), Vector2.zero, Vector2.zero);
            controller.GetType().GetField("txtSkillPoints", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtSkill);

            // --- Timer ---
            GameObject timerGO = CreateUIObject("TimerPanel", panelQuizGO.transform);
            SetRect(timerGO, new Vector2(0.1f, 0.8f), new Vector2(0.9f, 0.83f), Vector2.zero, Vector2.zero);

            GameObject sliderGO = CreateUIObject("Slider_Timer", timerGO.transform);
            SetRect(sliderGO, new Vector2(0, 0), new Vector2(0.9f, 1), Vector2.zero, Vector2.zero);
            Slider slider = sliderGO.AddComponent<Slider>();
            
            GameObject fillArea = CreateUIObject("Fill Area", sliderGO.transform);
            SetRect(fillArea, Vector2.zero, Vector2.one, new Vector2(-5,0), new Vector2(15,0));
            GameObject fill = CreateUIObject("Fill", fillArea.transform);
            SetRect(fill, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image fillImg = fill.AddComponent<Image>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            controller.GetType().GetField("sliderTimer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, slider);
            controller.GetType().GetField("imgTimerFill", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, fillImg);

            TextMeshProUGUI txtTimer = CreateText("Text_Timer", timerGO.transform, "30s", 30, TextAlignmentOptions.Right);
            SetRect(txtTimer.gameObject, new Vector2(0.9f, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            controller.GetType().GetField("txtTimerCountdown", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtTimer);

            // --- Question ---
            GameObject questionGO = CreateUIObject("QuestionPanel", panelQuizGO.transform);
            SetRect(questionGO, new Vector2(0.05f, 0.6f), new Vector2(0.95f, 0.75f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI txtQ = CreateText("Text_Question", questionGO.transform, "Ná»™i dung cÃ¢u há»i?", 35, TextAlignmentOptions.TopLeft);
            txtQ.textWrappingMode = TextWrappingModes.Normal;
            SetRect(txtQ.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            controller.GetType().GetField("txtQuestion", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtQ);

            // --- Options ---
            GameObject optionsGO = CreateUIObject("OptionsGroup", panelQuizGO.transform);
            SetRect(optionsGO, new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.55f), Vector2.zero, Vector2.zero);
            VerticalLayoutGroup vlg = optionsGO.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 15;
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;

            Button[] btns = new Button[4];
            TextMeshProUGUI[] txtOpts = new TextMeshProUGUI[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject btnGO = CreateUIObject($"Button_Option{(char)('A' + i)}", optionsGO.transform);
                Image btnImg = btnGO.AddComponent<Image>();
                btnImg.color = new Color32(30, 41, 59, 255);
                Button btn = btnGO.AddComponent<Button>();
                LayoutElement le = btnGO.AddComponent<LayoutElement>();
                le.minHeight = 60;
                
                TextMeshProUGUI t = CreateText("Text", btnGO.transform, $"{(char)('A' + i)}. Option", 28, TextAlignmentOptions.Left);
                t.margin = new Vector4(20, 0, 20, 0);
                SetRect(t.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

                btns[i] = btn;
                txtOpts[i] = t;
            }
            controller.GetType().GetField("btnOptions", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, btns);
            controller.GetType().GetField("txtOptions", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtOpts);

            // 4. Feedback Panel
            GameObject panelFbGO = CreateUIObject("Panel_Feedback", panelQuizGO.transform);
            SetRect(panelFbGO, new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero); // Cover quiz panel
            Image fbImg = panelFbGO.AddComponent<Image>();
            fbImg.color = new Color32(15, 23, 42, 250);
            panelFbGO.SetActive(false);
            controller.GetType().GetField("panelFeedback", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, panelFbGO);

            TextMeshProUGUI txtFbRes = CreateText("Text_Result", panelFbGO.transform, "ÄÃºng/Sai", 50, TextAlignmentOptions.Center);
            SetRect(txtFbRes.gameObject, new Vector2(0, 0.7f), new Vector2(1, 0.9f), Vector2.zero, Vector2.zero);
            controller.GetType().GetField("txtFeedbackResult", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtFbRes);

            TextMeshProUGUI txtFbExp = CreateText("Text_Explanation", panelFbGO.transform, "Giáº£i thÃ­ch...", 30, TextAlignmentOptions.Center);
            txtFbExp.textWrappingMode = TextWrappingModes.Normal;
            SetRect(txtFbExp.gameObject, new Vector2(0.1f, 0.3f), new Vector2(0.9f, 0.6f), Vector2.zero, Vector2.zero);
            controller.GetType().GetField("txtFeedbackExplanation", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtFbExp);

            GameObject btnNextGO = CreateUIObject("Button_Next", panelFbGO.transform);
            SetRect(btnNextGO, new Vector2(0.3f, 0.1f), new Vector2(0.7f, 0.2f), Vector2.zero, Vector2.zero);
            Image nImg = btnNextGO.AddComponent<Image>();
            nImg.color = new Color32(6, 182, 212, 255); // Cyan
            Button btnNext = btnNextGO.AddComponent<Button>();
            TextMeshProUGUI tNext = CreateText("Text", btnNextGO.transform, "CÃ¢u tiáº¿p theo ->", 30, TextAlignmentOptions.Center);
            SetRect(tNext.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            controller.GetType().GetField("btnNextQuestion", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, btnNext);

            // 5. Result Panel
            GameObject panelResGO = CreateUIObject("Panel_Result", modalGO.transform);
            SetRect(panelResGO, new Vector2(0.25f, 0.2f), new Vector2(0.75f, 0.8f), Vector2.zero, Vector2.zero);
            Image resImg = panelResGO.AddComponent<Image>();
            resImg.color = new Color32(30, 41, 59, 255);
            panelResGO.SetActive(false);
            controller.GetType().GetField("panelResult", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, panelResGO);

            TextMeshProUGUI txtResTitle = CreateText("Text_Title", panelResGO.transform, "Tá»”NG Káº¾T", 50, TextAlignmentOptions.Center);
            SetRect(txtResTitle.gameObject, new Vector2(0, 0.8f), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            controller.GetType().GetField("txtResultTitle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtResTitle);

            TextMeshProUGUI txtResScore = CreateText("Text_Score", panelResGO.transform, "Äáº¡t 8/10", 40, TextAlignmentOptions.Center);
            SetRect(txtResScore.gameObject, new Vector2(0, 0.6f), new Vector2(1, 0.8f), Vector2.zero, Vector2.zero);
            controller.GetType().GetField("txtResultScore", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtResScore);

            GameObject passGO = CreateUIObject("Panel_Passed", panelResGO.transform);
            SetRect(passGO, new Vector2(0, 0.2f), new Vector2(1, 0.6f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI txtPass = CreateText("Text_Reward", passGO.transform, "ðŸŽ‰ +1 SKILL POINT!", 35, TextAlignmentOptions.Center);
            txtPass.color = new Color32(16, 185, 129, 255);
            SetRect(txtPass.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            controller.GetType().GetField("panelPassedReward", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, passGO);
            controller.GetType().GetField("txtRewardNotification", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtPass);

            GameObject failGO = CreateUIObject("Panel_Failed", panelResGO.transform);
            SetRect(failGO, new Vector2(0, 0.2f), new Vector2(1, 0.6f), Vector2.zero, Vector2.zero);
            TextMeshProUGUI txtFail = CreateText("Text_Advice", failGO.transform, "Cáº§n cá»‘ gáº¯ng thÃªm!", 30, TextAlignmentOptions.Center);
            txtFail.color = new Color32(239, 68, 68, 255);
            SetRect(txtFail.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            controller.GetType().GetField("panelFailedAdvice", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, failGO);
            controller.GetType().GetField("txtFailedAdvice", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, txtFail);

            GameObject btnCloseGO = CreateUIObject("Button_Close", panelResGO.transform);
            SetRect(btnCloseGO, new Vector2(0.3f, 0.05f), new Vector2(0.7f, 0.15f), Vector2.zero, Vector2.zero);
            Image cImg = btnCloseGO.AddComponent<Image>();
            cImg.color = new Color32(100, 116, 139, 255);
            Button btnClose = btnCloseGO.AddComponent<Button>();
            TextMeshProUGUI tClose = CreateText("Text", btnCloseGO.transform, "QUAY Láº I TRáº¬N Äáº¤U", 25, TextAlignmentOptions.Center);
            SetRect(tClose.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            controller.GetType().GetField("btnCloseQuiz", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(controller, btnClose);

            // Ensure deactivated at start
            canvasGO.SetActive(false);
            
            Selection.activeGameObject = canvasGO;
            Debug.Log("QuizCanvas has been generated! You can now save it as a Prefab.");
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
            tmpro.raycastTarget = false; // TrÃ¡nh text cháº·n tia click vÃ o Button
            return tmpro;
        }
    }
}

