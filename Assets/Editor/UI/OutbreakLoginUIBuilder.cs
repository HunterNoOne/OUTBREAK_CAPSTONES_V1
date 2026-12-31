using System.IO;
using OUTBREAK.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Editor.UI
{
    /// <summary>
    /// Builds the redesigned OUTBREAK Login UI using UI_Kit / UI_Kit_2 sprites & OutbreakUITheme.
    /// Saves a clean Prefab at Assets/Prefab/UI/Login/Panel_LoginCard.prefab and re-wires
    /// LoginUIController in Trieu_Login_V2.unity without modifying any Backend/Auth logic.
    /// </summary>
    public static class OutbreakLoginUIBuilder
    {
        private const string LoginScenePath = "Assets/Scenes/Trieu/V3/Trieu_Login_V2.unity";
        private const string PrefabPath = "Assets/Prefab/UI/Login/Panel_LoginCard.prefab";

        [MenuItem("Outbreak/UI Kit/2. Build Login UI (Trieu_Login_V2)", false, 2)]
        public static void BuildLoginUI()
        {
            // 1. Ensure UI Kit is imported and Theme asset is up to date
            OutbreakUITheme theme = OutbreakUIKitImporter.CreateOrUpdateThemeAsset();
            if (theme == null || theme.panel == null)
            {
                OutbreakUIKitImporter.ReimportKitAndBuildTheme();
                theme = OutbreakUIKitImporter.CreateOrUpdateThemeAsset();
            }

            // 2. Open Trieu_Login_V2 if not already open
            var activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.path != LoginScenePath && File.Exists(LoginScenePath))
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    EditorSceneManager.OpenScene(LoginScenePath);
                }
            }

            // 3. Reuse or create [NEW]_Canvas_Login (preserves Background_Image / 3D backdrop)
            GameObject canvasObj = GameObject.Find("[NEW]_Canvas_Login");
            if (canvasObj == null)
            {
                canvasObj = new GameObject("[NEW]_Canvas_Login", typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(canvasObj, "Create [NEW]_Canvas_Login");

                var canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 10;

                var scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;

                canvasObj.AddComponent<GraphicRaycaster>();
            }
            else
            {
                var scaler = canvasObj.GetComponent<CanvasScaler>();
                if (scaler != null)
                {
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920f, 1080f);
                    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                    scaler.matchWidthOrHeight = 0.5f;
                }
            }

            // Remove old Panel_LoginCard if present
            GameObject oldCard = GameObject.Find("Panel_LoginCard");
            if (oldCard != null)
            {
                Undo.DestroyObjectImmediate(oldCard);
            }

            // 4. Build Panel_LoginCard (Tactile dark slate panel with corner rivets)
            GameObject cardObj = new GameObject("Panel_LoginCard", typeof(RectTransform));
            cardObj.transform.SetParent(canvasObj.transform, false);
            var cardRect = cardObj.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = new Vector2(420f, 0f);
            cardRect.sizeDelta = new Vector2(600f, 590f);

            var cardImg = cardObj.AddComponent<Image>();
            cardImg.sprite = theme.panel;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = Color.white;

            // 5. Header Bar (Title)
            GameObject headerObj = new GameObject("HeaderBar", typeof(RectTransform));
            headerObj.transform.SetParent(cardObj.transform, false);
            var headerRect = headerObj.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.anchoredPosition = new Vector2(0f, -20f);
            headerRect.sizeDelta = new Vector2(-48f, 44f);

            var headerImg = headerObj.AddComponent<Image>();
            headerImg.sprite = theme.header;
            headerImg.type = Image.Type.Sliced;
            headerImg.color = Color.white;

            CreateLabel(headerObj.transform, "Txt_HeaderTitle", "OUTBREAK // OPERATOR ACCESS",
                20f, FontStyles.Bold, theme.colorText, theme.fontHeading, TextAlignmentOptions.MidlineLeft,
                new Vector2(18f, 0f), new Vector2(-18f, 0f));

            // 6. Header Tabs (LOGIN / REGISTER)
            GameObject tabsObj = new GameObject("HeaderTabs", typeof(RectTransform));
            tabsObj.transform.SetParent(cardObj.transform, false);
            var tabsRect = tabsObj.GetComponent<RectTransform>();
            tabsRect.anchorMin = new Vector2(0.5f, 1f);
            tabsRect.anchorMax = new Vector2(0.5f, 1f);
            tabsRect.pivot = new Vector2(0.5f, 1f);
            tabsRect.anchoredPosition = new Vector2(0f, -76f);
            tabsRect.sizeDelta = new Vector2(520f, 46f);

            Button tabLoginBtn = CreateTabButton(tabsObj.transform, "Tab_Login", "LOGIN",
                new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(-4f, 0f),
                theme, true, out Image tabLoginImg, out TextMeshProUGUI tabLoginTxt);

            Button tabRegisterBtn = CreateTabButton(tabsObj.transform, "Tab_Register", "REGISTER",
                new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(4f, 0f), new Vector2(0f, 0f),
                theme, false, out Image tabRegImg, out TextMeshProUGUI tabRegTxt);

            // 7. Form_Login
            GameObject formLogin = CreateFormContainer(cardObj.transform, "Form_Login");
            const float w = 520f;
            const float inputH = 50f;

            TMP_InputField inEmail = CreateInputField(formLogin.transform, "Input_Email", "Username or Email",
                theme.iconDoc, false, theme, new Vector2(0f, -14f), new Vector2(w, inputH), out _);

            TMP_InputField inPassword = CreateInputField(formLogin.transform, "Input_Password", "Password",
                theme.iconLock, true, theme, new Vector2(0f, -78f), new Vector2(w, inputH), out Button togglePassBtn);

            Button btnForgot = CreateTextLink(formLogin.transform, "Btn_ForgotPassword", "Forgot Password?",
                theme, new Vector2(170f, -138f), new Vector2(180f, 28f));

            Button btnLoginSubmit = CreatePrimaryButton(formLogin.transform, "Btn_SubmitLogin", "LOGIN",
                theme, new Vector2(0f, -182f), new Vector2(w, 58f), out TextMeshProUGUI loginSubmitText);

            Button btnGoogle = CreateNormalButton(formLogin.transform, "Btn_GoogleLogin", "SIGN IN WITH GOOGLE",
                theme, new Vector2(0f, -254f), new Vector2(w, 50f), out _);

            TextMeshProUGUI statusText = CreateStatusLabel(formLogin.transform, "Txt_StatusMessage",
                theme, new Vector2(0f, -322f), new Vector2(w, 34f));

            // 8. Form_Register
            GameObject formRegister = CreateFormContainer(cardObj.transform, "Form_Register");

            TMP_InputField inRegEmail = CreateInputField(formRegister.transform, "Input_RegEmail", "Email Address",
                theme.iconDoc, false, theme, new Vector2(-82f, -10f), new Vector2(356f, 46f), out _);

            Button btnSendOtp = CreateNormalButton(formRegister.transform, "Btn_SendOtp", "SEND OTP",
                theme, new Vector2(184f, -10f), new Vector2(152f, 46f), out TextMeshProUGUI sendOtpText);

            TMP_InputField inRegOtp = CreateInputField(formRegister.transform, "Input_RegOtp", "OTP Code (6 digits)",
                theme.iconCheck, false, theme, new Vector2(0f, -68f), new Vector2(w, 46f), out _);
            inRegOtp.characterLimit = 6;
            inRegOtp.contentType = TMP_InputField.ContentType.IntegerNumber;

            TMP_InputField inRegUser = CreateInputField(formRegister.transform, "Input_RegUsername", "Username",
                theme.iconBag, false, theme, new Vector2(0f, -126f), new Vector2(w, 46f), out _);

            TMP_InputField inRegPass = CreateInputField(formRegister.transform, "Input_RegPassword", "Password",
                theme.iconLock, true, theme, new Vector2(0f, -184f), new Vector2(w, 46f), out _);

            Button btnRegSubmit = CreatePrimaryButton(formRegister.transform, "Btn_SubmitRegister", "CREATE ACCOUNT",
                theme, new Vector2(0f, -246f), new Vector2(w, 54f), out _);

            TextMeshProUGUI regStatusText = CreateStatusLabel(formRegister.transform, "Txt_RegStatusMessage",
                theme, new Vector2(0f, -314f), new Vector2(w, 34f));

            formRegister.SetActive(false);

            // 9. Form_ForgotPassword
            GameObject formForgot = CreateFormContainer(cardObj.transform, "Form_ForgotPassword");

            TMP_InputField inForgotEmail = CreateInputField(formForgot.transform, "Input_ForgotEmail", "Registered Email",
                theme.iconDoc, false, theme, new Vector2(-82f, -14f), new Vector2(356f, 48f), out _);

            Button btnForgotSendOtp = CreateNormalButton(formForgot.transform, "Btn_ForgotSendOtp", "SEND OTP",
                theme, new Vector2(184f, -14f), new Vector2(152f, 48f), out TextMeshProUGUI forgotSendOtpText);

            TMP_InputField inForgotOtp = CreateInputField(formForgot.transform, "Input_ForgotOtp", "OTP Code (6 digits)",
                theme.iconCheck, false, theme, new Vector2(0f, -76f), new Vector2(w, 48f), out _);
            inForgotOtp.characterLimit = 6;
            inForgotOtp.contentType = TMP_InputField.ContentType.IntegerNumber;

            TMP_InputField inForgotNewPass = CreateInputField(formForgot.transform, "Input_ForgotNewPassword", "New Password",
                theme.iconLock, true, theme, new Vector2(0f, -138f), new Vector2(w, 48f), out _);

            Button btnForgotSubmit = CreatePrimaryButton(formForgot.transform, "Btn_SubmitForgot", "RESET PASSWORD",
                theme, new Vector2(0f, -204f), new Vector2(w, 54f), out _);

            Button btnBackToLogin = CreateNormalButton(formForgot.transform, "Btn_BackToLogin", "BACK TO LOGIN",
                theme, new Vector2(0f, -270f), new Vector2(w, 44f), out _);

            TextMeshProUGUI forgotStatusText = CreateStatusLabel(formForgot.transform, "Txt_ForgotStatusMessage",
                theme, new Vector2(0f, -326f), new Vector2(w, 30f));

            formForgot.SetActive(false);

            // 10. Attach OutbreakTabVisualSync so tab_selected / tab swaps cleanly at runtime
            var tabSync = cardObj.AddComponent<OutbreakTabVisualSync>();
            var syncSo = new SerializedObject(tabSync);
            syncSo.FindProperty("theme").objectReferenceValue = theme;
            syncSo.FindProperty("loginTab").objectReferenceValue = formLogin;
            syncSo.FindProperty("registerTab").objectReferenceValue = formRegister;
            syncSo.FindProperty("loginTabImage").objectReferenceValue = tabLoginImg;
            syncSo.FindProperty("loginTabText").objectReferenceValue = tabLoginTxt;
            syncSo.FindProperty("registerTabImage").objectReferenceValue = tabRegImg;
            syncSo.FindProperty("registerTabText").objectReferenceValue = tabRegTxt;
            syncSo.ApplyModifiedPropertiesWithoutUndo();

            // 11. Save reusable Prefab at Assets/Prefab/UI/Login/Panel_LoginCard.prefab
            string prefabDir = Path.GetDirectoryName(PrefabPath);
            if (!string.IsNullOrEmpty(prefabDir) && !Directory.Exists(prefabDir))
                Directory.CreateDirectory(prefabDir);

            PrefabUtility.SaveAsPrefabAssetAndConnect(cardObj, PrefabPath, InteractionMode.AutomatedAction);

            // 12. Wire all [SerializeField] references to existing LoginUIController in scene
            LoginUIController controller = Object.FindFirstObjectByType<LoginUIController>();
            if (controller == null)
            {
                controller = canvasObj.AddComponent<LoginUIController>();
            }

            var so = new SerializedObject(controller);
            so.FindProperty("loginTab").objectReferenceValue = formLogin;
            so.FindProperty("registerTab").objectReferenceValue = formRegister;
            so.FindProperty("forgotPasswordTab").objectReferenceValue = formForgot;
            so.FindProperty("tabLoginBtn").objectReferenceValue = tabLoginBtn;
            so.FindProperty("tabRegisterBtn").objectReferenceValue = tabRegisterBtn;
            so.FindProperty("openForgotPasswordBtn").objectReferenceValue = btnForgot;
            so.FindProperty("backToLoginBtn").objectReferenceValue = btnBackToLogin;

            so.FindProperty("loginEmailField").objectReferenceValue = inEmail;
            so.FindProperty("loginPasswordField").objectReferenceValue = inPassword;
            so.FindProperty("loginSubmitBtn").objectReferenceValue = btnLoginSubmit;
            so.FindProperty("loginSubmitBtnText").objectReferenceValue = loginSubmitText;
            so.FindProperty("googleLoginBtn").objectReferenceValue = btnGoogle;
            so.FindProperty("togglePasswordBtn").objectReferenceValue = togglePassBtn;

            so.FindProperty("regEmailField").objectReferenceValue = inRegEmail;
            so.FindProperty("regUsernameField").objectReferenceValue = inRegUser;
            so.FindProperty("regPasswordField").objectReferenceValue = inRegPass;
            so.FindProperty("regOtpField").objectReferenceValue = inRegOtp;
            so.FindProperty("sendOtpBtn").objectReferenceValue = btnSendOtp;
            so.FindProperty("sendOtpBtnText").objectReferenceValue = sendOtpText;
            so.FindProperty("regSubmitBtn").objectReferenceValue = btnRegSubmit;

            so.FindProperty("forgotEmailField").objectReferenceValue = inForgotEmail;
            so.FindProperty("forgotOtpField").objectReferenceValue = inForgotOtp;
            so.FindProperty("forgotNewPasswordField").objectReferenceValue = inForgotNewPass;
            so.FindProperty("forgotSendOtpBtn").objectReferenceValue = btnForgotSendOtp;
            so.FindProperty("forgotSendOtpBtnText").objectReferenceValue = forgotSendOtpText;
            so.FindProperty("forgotSubmitBtn").objectReferenceValue = btnForgotSubmit;

            so.FindProperty("statusText").objectReferenceValue = statusText;
            so.FindProperty("regStatusText").objectReferenceValue = regStatusText;
            so.FindProperty("forgotStatusText").objectReferenceValue = forgotStatusText;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(controller);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = cardObj;

            Debug.Log("[OutbreakLoginUIBuilder] Built new Login UI, saved Prefab, and wired LoginUIController successfully!");
        }

        private static GameObject CreateFormContainer(Transform parent, string name)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(40f, 24f);
            rt.offsetMax = new Vector2(-40f, -134f);
            return obj;
        }

        private static Button CreateTabButton(
            Transform parent, string name, string label,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
            OutbreakUITheme theme, bool selected,
            out Image img, out TextMeshProUGUI txt)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            img = obj.AddComponent<Image>();
            img.sprite = selected ? theme.tabSelected : theme.tab;
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            var btn = obj.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.None;

            txt = CreateLabel(obj.transform, "Label", label, 20f, FontStyles.Bold,
                selected ? theme.colorPrimary : theme.colorTextMuted,
                theme.fontHeading, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero);

            return btn;
        }

        private static TMP_InputField CreateInputField(
            Transform parent, string name, string placeholderText,
            Sprite leftIcon, bool isPassword, OutbreakUITheme theme,
            Vector2 pos, Vector2 size, out Button toggleBtn)
        {
            toggleBtn = null;

            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var bg = obj.AddComponent<Image>();
            bg.sprite = theme.screen;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;

            float leftPad = 16f;
            if (leftIcon != null)
            {
                var iconObj = new GameObject("Icon", typeof(RectTransform));
                iconObj.transform.SetParent(obj.transform, false);
                var iconRt = iconObj.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0f, 0.5f);
                iconRt.anchoredPosition = new Vector2(14f, 0f);
                iconRt.sizeDelta = new Vector2(22f, 22f);

                var iconImg = iconObj.AddComponent<Image>();
                iconImg.sprite = leftIcon;
                iconImg.preserveAspect = true;
                iconImg.color = theme.colorTextMuted;
                iconImg.raycastTarget = false;
                leftPad = 46f;
            }

            float rightPad = isPassword ? 66f : 16f;

            var textArea = new GameObject("Text Area", typeof(RectTransform));
            textArea.transform.SetParent(obj.transform, false);
            var taRt = textArea.GetComponent<RectTransform>();
            taRt.anchorMin = Vector2.zero;
            taRt.anchorMax = Vector2.one;
            taRt.offsetMin = new Vector2(leftPad, 6f);
            taRt.offsetMax = new Vector2(-rightPad, -6f);
            textArea.AddComponent<RectMask2D>();

            var phTxt = CreateLabel(textArea.transform, "Placeholder", placeholderText,
                18f, FontStyles.Normal, theme.colorTextMuted, theme.fontBody,
                TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.zero);
            phTxt.textWrappingMode = TextWrappingModes.NoWrap;

            var valTxt = CreateLabel(textArea.transform, "Text", "",
                18f, FontStyles.Normal, theme.colorText, theme.fontBody,
                TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.zero);
            valTxt.textWrappingMode = TextWrappingModes.NoWrap;

            var input = obj.AddComponent<TMP_InputField>();
            input.targetGraphic = bg;
            input.textViewport = taRt;
            input.textComponent = valTxt;
            input.placeholder = phTxt;
            input.fontAsset = theme.fontBody;
            input.pointSize = 18f;
            input.caretColor = theme.colorPrimary;
            input.selectionColor = new Color(theme.colorPrimary.r, theme.colorPrimary.g, theme.colorPrimary.b, 0.35f);
            input.contentType = isPassword ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;

            if (isPassword)
            {
                var togObj = new GameObject("Btn_TogglePassword", typeof(RectTransform));
                togObj.transform.SetParent(obj.transform, false);
                var togRt = togObj.GetComponent<RectTransform>();
                togRt.anchorMin = new Vector2(1f, 0.5f);
                togRt.anchorMax = new Vector2(1f, 0.5f);
                togRt.pivot = new Vector2(1f, 0.5f);
                togRt.anchoredPosition = new Vector2(-8f, 0f);
                togRt.sizeDelta = new Vector2(52f, 30f);

                var togImg = togObj.AddComponent<Image>();
                togImg.color = new Color(0f, 0f, 0f, 0f);

                toggleBtn = togObj.AddComponent<Button>();
                toggleBtn.targetGraphic = togImg;

                CreateLabel(togObj.transform, "Label", "SHOW", 13f, FontStyles.Bold,
                    theme.colorTextMuted, theme.fontHeading, TextAlignmentOptions.Center,
                    Vector2.zero, Vector2.zero);
            }

            return input;
        }

        private static Button CreatePrimaryButton(
            Transform parent, string name, string label,
            OutbreakUITheme theme, Vector2 pos, Vector2 size,
            out TextMeshProUGUI labelText)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = obj.AddComponent<Image>();
            var btn = obj.AddComponent<Button>();
            theme.ApplyPrimaryButton(btn, img);

            labelText = CreateLabel(obj.transform, "Label", label, 22f, FontStyles.Bold,
                theme.colorTextDark, theme.fontHeading, TextAlignmentOptions.Center,
                new Vector2(0f, 3f), Vector2.zero);
            labelText.raycastTarget = false;
            return btn;
        }

        private static Button CreateNormalButton(
            Transform parent, string name, string label,
            OutbreakUITheme theme, Vector2 pos, Vector2 size,
            out TextMeshProUGUI labelText)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = obj.AddComponent<Image>();
            var btn = obj.AddComponent<Button>();
            theme.ApplyNormalButton(btn, img);

            labelText = CreateLabel(obj.transform, "Label", label, 18f, FontStyles.Bold,
                theme.colorText, theme.fontHeading, TextAlignmentOptions.Center,
                new Vector2(0f, 2f), Vector2.zero);
            labelText.raycastTarget = false;
            return btn;
        }

        private static Button CreateTextLink(
            Transform parent, string name, string label,
            OutbreakUITheme theme, Vector2 pos, Vector2 size)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = obj.AddComponent<Image>();
            img.color = Color.clear;

            var btn = obj.AddComponent<Button>();
            btn.targetGraphic = img;

            var txt = CreateLabel(obj.transform, "Label", label, 15f, FontStyles.Normal,
                theme.colorPrimary, theme.fontBody, TextAlignmentOptions.MidlineRight,
                Vector2.zero, Vector2.zero);
            txt.raycastTarget = false;
            return btn;
        }

        private static TextMeshProUGUI CreateStatusLabel(
            Transform parent, string name, OutbreakUITheme theme, Vector2 pos, Vector2 size)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var txt = obj.AddComponent<TextMeshProUGUI>();
            txt.text = "";
            txt.font = theme.fontBody;
            txt.fontSize = 15f;
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = theme.colorText;
            txt.raycastTarget = false;
            return txt;
        }

        private static TextMeshProUGUI CreateLabel(
            Transform parent, string name, string text,
            float size, FontStyles style, Color color, TMP_FontAsset font,
            TextAlignmentOptions align, Vector2 offsetMin, Vector2 offsetMax)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            var txt = obj.AddComponent<TextMeshProUGUI>();
            txt.text = text;
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            return txt;
        }
    }
}
