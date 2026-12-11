using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.UI;

namespace OUTBREAK.Editor
{
    public static class CreateCleanLoginUI
    {
        [MenuItem("Outbreak/UI Builders/Create Clean Login UI", false, 0)]
        public static void BuildLoginUI()
        {
            // ─────────────────────────────────────────────────────────────────
            // 0. KIỂM TRA SCENE & DỌN DẸP BẢN CŨ TRIỆT ĐỂ
            // ─────────────────────────────────────────────────────────────────
            var activeScene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            if (!activeScene.name.ToLower().Contains("login"))
            {
                bool openLogin = EditorUtility.DisplayDialog(
                    "Nhắc nhở Scene",
                    $"Bạn đang mở scene '{activeScene.name}' (Lobby), không phải scene Login!\n\nBạn có muốn tự động mở scene 'Dat_Login.unity' để dựng không?",
                    "Mở Dat_Login và Dựng", "Vẫn dựng ở scene này"
                );

                if (openLogin)
                {
                    string loginPath = "Assets/Scenes/Dat/Dat_Login.unity";
                    if (System.IO.File.Exists(loginPath))
                    {
                        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(loginPath);
                    }
                }
            }

            // Dọn dẹp bản cũ của Panel_LoginCard (TUYỆT ĐỐI KHÔNG XÓA Canvas, Background_Image hay Logo 3D)
            GameObject oldCard = GameObject.Find("Panel_LoginCard");
            if (oldCard != null)
            {
                Undo.DestroyObjectImmediate(oldCard);
            }

            // ─────────────────────────────────────────────────────────────────
            // 1. TẢI / TẠO FONT ASSET CHO FORM
            // ─────────────────────────────────────────────────────────────────
            TMP_FontAsset fontForm = GetFormFontAsset();

            // ─────────────────────────────────────────────────────────────────
            // 2. CANVAS SCALER ROOT (1920x1080 Full HD PC)
            //    Tái sử dụng [NEW]_Canvas_Login nếu đã có để bảo vệ Background_Image của user
            // ─────────────────────────────────────────────────────────────────
            GameObject canvasObj = GameObject.Find("[NEW]_Canvas_Login");
            if (canvasObj == null)
            {
                canvasObj = new GameObject("[NEW]_Canvas_Login", typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(canvasObj, "Create [NEW]_Canvas_Login");

                Canvas canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 10;

                CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;

                canvasObj.AddComponent<GraphicRaycaster>();
            }

            // Load / Tạo Sprites giao diện chuẩn thiết kế (Procedural 9-slice Sci-Fi Glass)
            Sprite sprPanel     = GetOrCreateProceduralGlassCardSprite(); // Lưu tại Assets/Textures/Procedural_GlassCard.png (9-slice 40,40,40,40)
            Sprite sprInput     = CreateInputBgSprite();    // Viền xanh ngọc #2DD4BF thanh mảnh, nền #0B131B Alpha 0.9
            Sprite sprBtnGreen  = Resources.Load<Sprite>("UI/spr_btn_ready_green");
            Sprite sprBtnGoogle = Resources.Load<Sprite>("UI/spr_btn_google");
            Sprite sprIconMail  = LoadOrCreateSprite("UI/spr_icon_mail", CreateMailIconSprite);
            Sprite sprIconLock  = LoadOrCreateSprite("UI/spr_icon_lock", CreateLockIconSprite);
            Sprite sprIconEye   = GetOrCreateCrispEyeIconSprite();
            Sprite sprIconGoogle= LoadOrCreateSprite("UI/spr_icon_google", CreateGoogleIconSprite);
            Sprite sprIconUser  = GetOrCreateUserIconSprite();

            // ─────────────────────────────────────────────────────────────────
            // 3. PANEL_LOGINCARD (Width = 650, Height = 430, Neo bên phải màn hình 1920x1080)
            //    DÒNG SetParent gán trực tiếp vào canvasObj.transform ngay khi tạo!
            // ─────────────────────────────────────────────────────────────────
            GameObject panelObj = new GameObject("Panel_LoginCard", typeof(RectTransform));
            panelObj.transform.SetParent(canvasObj.transform, false); // CHA TRỰC TIẾP LÀ CANVAS
            RectTransform cardRect = panelObj.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = new Vector2(400f, 0f);
            cardRect.sizeDelta = new Vector2(650f, 560f);

            Image cardImg = panelObj.AddComponent<Image>();
            cardImg.sprite = sprPanel;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = Color.white;

            // ─────────────────────────────────────────────────────────────────
            // 5. HEADERTABS: "ĐĂNG NHẬP" / "ĐĂNG KÝ" (Width = 550, Height = 48, Căn chính giữa)
            // ─────────────────────────────────────────────────────────────────
            GameObject tabsObj = new GameObject("HeaderTabs", typeof(RectTransform));
            tabsObj.transform.SetParent(panelObj.transform, false);
            RectTransform tabsRect = tabsObj.GetComponent<RectTransform>();
            tabsRect.anchorMin = new Vector2(0.5f, 1f);
            tabsRect.anchorMax = new Vector2(0.5f, 1f);
            tabsRect.pivot = new Vector2(0.5f, 1f);
            tabsRect.anchoredPosition = new Vector2(0f, -30f); // Cách mép trên 30px, căn chính giữa panel
            tabsRect.sizeDelta = new Vector2(550f, 48f);       // Đồng bộ Width = 550, Height = 48

            // Sprite bo tròn góc mềm mại (capsule/rounded) cho Tab
            Sprite sprTabCapsule = CreateRoundedRectSprite(128, 64, 30, 0f, Color.white, Color.white);

            Color tabActiveColor   = new Color(0.055f, 0.227f, 0.271f, 1f); // Xanh ngọc đậm #0E3A45
            Color tabInactiveColor = Color.clear;                          // Nền trong suốt
            Color textActiveColor  = Color.white;
            Color textInactiveColor= new Color(0.392f, 0.455f, 0.545f, 1f); // Xám #64748B

            Button btnTabLogin = CreateTab(tabsObj.transform, "Tab_Login", "LOGIN",
                new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(-3f, 0f),
                tabActiveColor, textActiveColor, fontForm, sprTabCapsule);

            Button btnTabRegister = CreateTab(tabsObj.transform, "Tab_Register", "REGISTER",
                new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(3f, 0f), new Vector2(0f, 0f),
                tabInactiveColor, textInactiveColor, fontForm, sprTabCapsule);

            // ─────────────────────────────────────────────────────────────────
            // 6. FORM CONTAINER (Form_Login - Chiều rộng hàng = 550px, Giãn dòng 22px)
            // ─────────────────────────────────────────────────────────────────
            GameObject formLogin = new GameObject("Form_Login", typeof(RectTransform));
            formLogin.transform.SetParent(panelObj.transform, false);
            RectTransform formRect = formLogin.GetComponent<RectTransform>();
            formRect.anchorMin = Vector2.zero;
            formRect.anchorMax = Vector2.one;
            formRect.offsetMin = new Vector2(50f, 35f);
            formRect.offsetMax = new Vector2(-50f, -78f);

            const float itemW = 550f;
            const float itemH = 52f;
            const float submitH = 58f;

            TMP_InputField inEmail = CreateInputField(formLogin.transform, "Input_Email", "Username or Email",
                sprIconMail, null, sprInput,
                new Vector2(0f, -18f), new Vector2(itemW, itemH), false, fontForm);

            TMP_InputField inPass = CreateInputField(formLogin.transform, "Input_Password", "Password",
                sprIconLock, sprIconEye, sprInput,
                new Vector2(0f, -86f), new Vector2(itemW, itemH), true, fontForm);

            CreateTextLinkButton(formLogin.transform, "Btn_ForgotPassword", "Forgot Password?",
                new Vector2(175f, -146f), new Vector2(200f, 28f), fontForm, TextAlignmentOptions.MidlineRight);

            Button btnGoogle = CreateGoogleButton(formLogin.transform, "Btn_GoogleLogin", "Sign in with Google",
                sprIconGoogle, sprBtnGoogle,
                new Vector2(0f, -188f), new Vector2(itemW, itemH), fontForm);

            Button btnSubmit = CreateActionBtn(formLogin.transform, "Btn_SubmitLogin", "LOGIN",
                sprBtnGreen,
                new Vector2(0f, -256f), new Vector2(itemW, submitH), fontForm, addGlow: true);

            CreateStatusText(formLogin.transform, "Txt_StatusMessage",
                new Vector2(0f, -326f), new Vector2(itemW, 26f), fontForm);

            inEmail.onSubmit.AddListener((val) => inPass.Select());
            inPass.onSubmit.AddListener((val) => btnSubmit.onClick.Invoke());

            GameObject formRegister = new GameObject("Form_Register", typeof(RectTransform));
            formRegister.transform.SetParent(panelObj.transform, false);
            RectTransform regRect = formRegister.GetComponent<RectTransform>();
            regRect.anchorMin = Vector2.zero;
            regRect.anchorMax = Vector2.one;
            regRect.offsetMin = new Vector2(50f, 28f);
            regRect.offsetMax = new Vector2(-50f, -78f);

            const float regItemH = 48f;
            TMP_InputField inRegEmail = CreateInputField(formRegister.transform, "Input_RegEmail", "Email",
                sprIconMail, null, sprInput,
                new Vector2(-80f, -14f), new Vector2(390f, regItemH), false, fontForm);

            CreateSecondaryBtn(formRegister.transform, "Btn_SendOtp", "Send OTP",
                sprInput, new Vector2(201f, -14f), new Vector2(148f, regItemH), fontForm);

            TMP_InputField inRegOtp = CreateInputField(formRegister.transform, "Input_RegOtp", "OTP Code (6 digits)",
                sprIconLock, null, sprInput,
                new Vector2(0f, -74f), new Vector2(itemW, regItemH), false, fontForm);
            inRegOtp.characterLimit = 6;
            inRegOtp.contentType = TMP_InputField.ContentType.IntegerNumber;

            TMP_InputField inRegUser = CreateInputField(formRegister.transform, "Input_RegUsername", "Username",
                sprIconUser, null, sprInput,
                new Vector2(0f, -134f), new Vector2(itemW, regItemH), false, fontForm);

            TMP_InputField inRegPass = CreateInputField(formRegister.transform, "Input_RegPassword", "Password",
                sprIconLock, sprIconEye, sprInput,
                new Vector2(0f, -194f), new Vector2(itemW, regItemH), true, fontForm);

            Button btnRegSubmit = CreateActionBtn(formRegister.transform, "Btn_SubmitRegister", "CREATE ACCOUNT",
                sprBtnGreen,
                new Vector2(0f, -258f), new Vector2(itemW, 54f), fontForm, addGlow: true);

            CreateStatusText(formRegister.transform, "Txt_RegStatusMessage",
                new Vector2(0f, -322f), new Vector2(itemW, 26f), fontForm);

            inRegEmail.onSubmit.AddListener((val) => inRegOtp.Select());
            inRegOtp.onSubmit.AddListener((val) => inRegUser.Select());
            inRegUser.onSubmit.AddListener((val) => inRegPass.Select());
            inRegPass.onSubmit.AddListener((val) => btnRegSubmit.onClick.Invoke());

            GameObject formForgot = new GameObject("Form_ForgotPassword", typeof(RectTransform));
            formForgot.transform.SetParent(panelObj.transform, false);
            RectTransform forgotRect = formForgot.GetComponent<RectTransform>();
            forgotRect.anchorMin = Vector2.zero;
            forgotRect.anchorMax = Vector2.one;
            forgotRect.offsetMin = new Vector2(50f, 28f);
            forgotRect.offsetMax = new Vector2(-50f, -78f);

            TMP_InputField inForgotEmail = CreateInputField(formForgot.transform, "Input_ForgotEmail", "Registered Email",
                sprIconMail, null, sprInput,
                new Vector2(-80f, -14f), new Vector2(390f, regItemH), false, fontForm);

            CreateSecondaryBtn(formForgot.transform, "Btn_ForgotSendOtp", "Send OTP",
                sprInput, new Vector2(201f, -14f), new Vector2(148f, regItemH), fontForm);

            TMP_InputField inForgotOtp = CreateInputField(formForgot.transform, "Input_ForgotOtp", "OTP Code (6 digits)",
                sprIconLock, null, sprInput,
                new Vector2(0f, -74f), new Vector2(itemW, regItemH), false, fontForm);
            inForgotOtp.characterLimit = 6;
            inForgotOtp.contentType = TMP_InputField.ContentType.IntegerNumber;

            TMP_InputField inForgotNewPass = CreateInputField(formForgot.transform, "Input_ForgotNewPassword", "New Password",
                sprIconLock, sprIconEye, sprInput,
                new Vector2(0f, -134f), new Vector2(itemW, regItemH), true, fontForm);

            Button btnForgotSubmit = CreateActionBtn(formForgot.transform, "Btn_SubmitForgotPassword", "RESET PASSWORD",
                sprBtnGreen,
                new Vector2(0f, -198f), new Vector2(itemW, 54f), fontForm, addGlow: true);

            CreateTextLinkButton(formForgot.transform, "Btn_BackToLogin", "Back to Login",
                new Vector2(0f, -264f), new Vector2(240f, 34f), fontForm, TextAlignmentOptions.Center);

            CreateStatusText(formForgot.transform, "Txt_ForgotStatusMessage",
                new Vector2(0f, -308f), new Vector2(itemW, 26f), fontForm);

            inForgotEmail.onSubmit.AddListener((val) => inForgotOtp.Select());
            inForgotOtp.onSubmit.AddListener((val) => inForgotNewPass.Select());
            inForgotNewPass.onSubmit.AddListener((val) => btnForgotSubmit.onClick.Invoke());

            formForgot.SetActive(false);

            // ─────────────────────────────────────────────────────────────────
            // 8. LOGIC CHUYỂN ĐỔI TAB (LoginTabSwitcher + Persistent Listeners)
            // ─────────────────────────────────────────────────────────────────
            LoginTabSwitcher switcher = tabsObj.AddComponent<LoginTabSwitcher>();
            Image imgTabLogin = btnTabLogin.GetComponent<Image>();
            Image imgTabRegister = btnTabRegister.GetComponent<Image>();
            TextMeshProUGUI txtTabLogin = btnTabLogin.GetComponentInChildren<TextMeshProUGUI>();
            TextMeshProUGUI txtTabRegister = btnTabRegister.GetComponentInChildren<TextMeshProUGUI>();
            if (txtTabLogin != null)
            {
                txtTabLogin.fontSize = 18;
                txtTabLogin.fontStyle = FontStyles.Bold;
            }
            if (txtTabRegister != null)
            {
                txtTabRegister.fontSize = 18;
                txtTabRegister.fontStyle = FontStyles.Bold;
            }
            switcher.Setup(btnTabLogin, btnTabRegister, imgTabLogin, imgTabRegister, txtTabLogin, txtTabRegister, formLogin, formRegister);

            // Thêm Persistent Listener để chuyển đổi tab hoạt động ngay cả trong Editor
            UnityEditor.Events.UnityEventTools.AddPersistentListener(btnTabLogin.onClick, switcher.SelectLoginTab);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(btnTabRegister.onClick, switcher.SelectRegisterTab);

            // Khởi tạo: Mặc định Tab Đăng nhập Hiện, Tab Đăng ký Ẩn
            switcher.SelectLoginTab();

            // ─────────────────────────────────────────────────────────────────
            // 9. CẮM DÂY THAM CHIẾU VÀO CÁC CONTROLLER AUTH (Dùng chung WireOldLogicToNewUI)
            // ─────────────────────────────────────────────────────────────────
            WireOldLogicToNewUI.WireInternal(showDialog: false);

            Selection.activeGameObject = canvasObj;
            Debug.Log("<color=#00FFA3><b>[OUTBREAK]</b> DỰNG HOÀN TẤT: Chữ đứng thẳng, lề trái 50px, nút Google căn giữa!</color>");
        }

        private static void SetField(SerializedObject so, string propertyName, Object value)
        {
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop != null) prop.objectReferenceValue = value;
        }

        // ─────────────────────────────────────────────────────────────────────
        // HÀM QUÉT NẠP & GENERATE FONT ASSET (TỰ ĐỘNG BỎ QUA FILE ITALIC)
        // ─────────────────────────────────────────────────────────────────────

        public static bool IsFontAssetUsable(TMP_FontAsset font)
        {
            if (font == null) return false;
            if (font.material == null) return false;
            if (font.atlasTextures == null || font.atlasTextures.Length == 0) return false;
            if (font.atlasTextures[0] == null) return false;
            return true;
        }

        private static TMP_FontAsset GetLogoFontAsset()
        {
            // 1. Tìm TMP_FontAsset LuckiestGuy trong Assets/Fonts
            TMP_FontAsset font = FindValidFontAsset("LuckiestGuy", "Assets/Fonts");
            if (font != null) return font;

            // 2. Thử tạo TMP_FontAsset từ TTF LuckiestGuy trong Assets/Fonts
            font = TryCreateDynamicFontAssetFromTTF("LuckiestGuy");
            if (font != null) return font;

            // 3. Fallback TitanOne trong Assets/Fonts
            font = FindValidFontAsset("TitanOne", "Assets/Fonts");
            if (font != null) return font;

            font = TryCreateDynamicFontAssetFromTTF("TitanOne");
            if (font != null) return font;

            // 4. Fallback Nunito trong Assets/Fonts
            font = FindValidFontAsset("Nunito", "Assets/Fonts");
            if (font != null) return font;

            // 5. Fallback toàn bộ Project
            font = FindValidFontAsset("LuckiestGuy", null);
            if (font != null) return font;

            font = FindValidFontAsset("TitanOne", null);
            if (font != null) return font;

            font = FindValidFontAsset("Nunito", null);
            if (font != null) return font;

            // 6. Cuối cùng dùng TMP default (Đảm bảo 100% không bao giờ bị vỡ chữ)
            return TMP_Settings.defaultFontAsset;
        }

        private static TMP_FontAsset GetFormFontAsset()
        {
            // 1. Tìm Nunito trong Assets/Fonts (bỏ qua italic)
            TMP_FontAsset font = FindValidFontAsset("Nunito", "Assets/Fonts");
            if (font != null) return font;

            font = TryCreateDynamicFontAssetFromTTF("Nunito");
            if (font != null) return font;

            // 2. Tìm Fredoka trong Assets/Fonts
            font = FindValidFontAsset("Fredoka", "Assets/Fonts");
            if (font != null) return font;

            font = TryCreateDynamicFontAssetFromTTF("Fredoka");
            if (font != null) return font;

            // 3. Fallback toàn bộ project
            font = FindValidFontAsset("Nunito", null);
            if (font != null) return font;

            font = FindValidFontAsset("Fredoka", null);
            if (font != null) return font;

            return TMP_Settings.defaultFontAsset;
        }

        private static TMP_FontAsset FindValidFontAsset(string namePattern, string folder)
        {
            string filter = namePattern + " t:TMP_FontAsset";
            string[] guids = string.IsNullOrEmpty(folder)
                ? AssetDatabase.FindAssets(filter)
                : AssetDatabase.FindAssets(filter, new[] { folder });

            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.ToLower().Contains("italic")) continue;

                // TUYỆT ĐỐI chỉ nạp nếu đúng kiểu TMP_FontAsset và có material + atlas hợp lệ
                var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (IsFontAssetUsable(fontAsset))
                {
                    return fontAsset;
                }
            }

            return null;
        }

        private static TMP_FontAsset TryCreateDynamicFontAssetFromTTF(string namePattern)
        {
            string filter = namePattern + " t:Font";
            string[] guids = AssetDatabase.FindAssets(filter, new[] { "Assets/Fonts" });

            foreach (var guid in guids)
            {
                string ttfPath = AssetDatabase.GUIDToAssetPath(guid);
                if (ttfPath.ToLower().Contains("italic")) continue;

                Font rawFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
                if (rawFont == null) continue;

                string fontName = System.IO.Path.GetFileNameWithoutExtension(ttfPath);
                string sdfPath = "Assets/Fonts/" + fontName + " SDF.asset";

                // Kiểm tra xem đã có asset file trên disk chưa và có usable không
                var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(sdfPath);
                if (IsFontAssetUsable(existing))
                {
                    return existing;
                }

                // Nếu file đã tồn tại nhưng bị hỏng (material/atlas null), xóa đi tạo lại
                if (existing != null || System.IO.File.Exists(sdfPath))
                {
                    AssetDatabase.DeleteAsset(sdfPath);
                }

                try
                {
                    TMP_FontAsset created = TMP_FontAsset.CreateFontAsset(rawFont);
                    if (created != null && IsFontAssetUsable(created))
                    {
                        created.name = fontName + " SDF";

                        // Thêm đầy đủ ký tự tiếng Việt và chuyển sang STATIC ATLAS để tránh lỗi ghi đè khi Play mode
                        created.TryAddCharacters(Outbreak.EditorTools.ConvertFontsToStaticAtlas.FULL_VIETNAMESE_CHARACTERS);
                        created.atlasPopulationMode = AtlasPopulationMode.Static;

                        AssetDatabase.CreateAsset(created, sdfPath);

                        // Quan trọng: Add sub-assets (Texture và Material) vào file .asset để không bị {fileID: 0} khi reload
                        if (created.atlasTextures != null)
                        {
                            for (int i = 0; i < created.atlasTextures.Length; i++)
                            {
                                if (created.atlasTextures[i] != null)
                                {
                                    created.atlasTextures[i].name = created.name + " Atlas " + i;
                                    AssetDatabase.AddObjectToAsset(created.atlasTextures[i], created);
                                }
                            }
                        }

                        if (created.material != null)
                        {
                            created.material.name = created.name + " Material";
                            AssetDatabase.AddObjectToAsset(created.material, created);
                        }

                        EditorUtility.SetDirty(created);
                        AssetDatabase.SaveAssets();
                        AssetDatabase.Refresh();

                        // Load lại từ disk để chắc chắn 100% file lưu đúng chuẩn
                        var reloaded = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(sdfPath);
                        if (IsFontAssetUsable(reloaded))
                        {
                            Debug.Log($"<color=#00FFA3>[OUTBREAK] Đã tạo thành công TMP_FontAsset hợp lệ: {sdfPath}</color>");
                            return reloaded;
                        }
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[CreateCleanLoginUI] Không thể tạo SDF từ {ttfPath}: {ex.Message}");
                }
            }

            return null;
        }

        // ─────────────────────────────────────────────────────────────────────
        // HÀM BỔ TRỢ UGUI GÁN FONT & TINH CHỈNH ĐỨNG THẲNG HOÀN TOÀN
        // ─────────────────────────────────────────────────────────────────────

        private static Button CreateTab(Transform parent, string name, string text,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
            Color bgColor, Color textColor, TMP_FontAsset font, Sprite sprBg = null)
        {
            GameObject tabObj = new GameObject(name, typeof(RectTransform));
            tabObj.transform.SetParent(parent, false);
            RectTransform rect = tabObj.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            Image img = tabObj.AddComponent<Image>();
            if (sprBg != null)
            {
                img.sprite = sprBg;
                img.type = Image.Type.Sliced;
            }
            img.color = bgColor;

            Button btn = tabObj.AddComponent<Button>();

            GameObject txtObj = new GameObject("Text", typeof(RectTransform));
            txtObj.transform.SetParent(tabObj.transform, false);
            RectTransform tRect = txtObj.GetComponent<RectTransform>();
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 18;
            tmp.fontStyle = FontStyles.Bold; // ĐỨNG THẲNG
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = textColor;

            return btn;
        }

        private static TMP_InputField CreateInputField(Transform parent, string name, string placeholder,
            Sprite leftIcon, Sprite rightIcon, Sprite sprBg,
            Vector2 pos, Vector2 size, bool isPassword, TMP_FontAsset font)
        {
            GameObject fieldObj = new GameObject(name, typeof(RectTransform));
            fieldObj.transform.SetParent(parent, false);
            RectTransform rect = fieldObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            Image bg = fieldObj.AddComponent<Image>();
            if (sprBg != null)
            {
                bg.sprite = sprBg;
                bg.type = Image.Type.Sliced;
                bg.color = Color.white;
            }
            else
            {
                bg.color = new Color32(0x0F, 0x17, 0x2A, 0xFF);
            }

            TMP_InputField inputField = fieldObj.AddComponent<TMP_InputField>();
            inputField.targetGraphic = bg;
            inputField.transition = Selectable.Transition.ColorTint;

            ColorBlock cb = inputField.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            cb.selectedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            cb.pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            cb.colorMultiplier = 1f;
            inputField.colors = cb;

            if (leftIcon != null)
            {
                GameObject iconObj = new GameObject("Icon_Left", typeof(RectTransform));
                iconObj.transform.SetParent(fieldObj.transform, false);
                RectTransform iRect = iconObj.GetComponent<RectTransform>();
                iRect.anchorMin = new Vector2(0f, 0.5f);
                iRect.anchorMax = new Vector2(0f, 0.5f);
                iRect.pivot = new Vector2(0f, 0.5f);
                iRect.anchoredPosition = new Vector2(20f, 0f);
                iRect.sizeDelta = new Vector2(22f, 22f);

                Image iImg = iconObj.AddComponent<Image>();
                iImg.sprite = leftIcon;
                iImg.preserveAspect = true;
                iImg.color = Color.white;
            }

            if (rightIcon != null && isPassword)
            {
                GameObject eyeObj = new GameObject("Btn_EyeToggle", typeof(RectTransform));
                eyeObj.transform.SetParent(fieldObj.transform, false);
                RectTransform eRect = eyeObj.GetComponent<RectTransform>();
                eRect.anchorMin = new Vector2(1f, 0.5f);
                eRect.anchorMax = new Vector2(1f, 0.5f);
                eRect.pivot = new Vector2(1f, 0.5f);
                eRect.anchoredPosition = new Vector2(-20f, 0f);
                eRect.sizeDelta = new Vector2(22f, 22f);

                Image eImg = eyeObj.AddComponent<Image>();
                eImg.sprite = rightIcon;
                eImg.preserveAspect = true;
                eImg.color = Color.white;

                eyeObj.AddComponent<Button>();
                var toggle = eyeObj.AddComponent<PasswordVisibilityToggle>();
                toggle.SetTarget(inputField, eImg);
            }

            // Text Component Margin: Cách lề trái 50px để chừa chỗ cho icon, cách lề phải 50px
            float leftPad = 50f;
            float rightPad = 50f;

            // Text Area
            GameObject textObj = new GameObject("Text", typeof(RectTransform));
            textObj.transform.SetParent(fieldObj.transform, false);
            RectTransform tRect = textObj.GetComponent<RectTransform>();
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = new Vector2(leftPad, 0f);
            tRect.offsetMax = new Vector2(-rightPad, 0f);

            TextMeshProUGUI tmpText = textObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmpText.font = font;
            tmpText.fontSize = 19;
            tmpText.fontStyle = FontStyles.Normal; // ĐỨNG THẲNG HOÀN TOÀN
            tmpText.color = Color.white;
            tmpText.alignment = TextAlignmentOptions.MidlineLeft;

            // Placeholder: Cỡ chữ 19, Normal (ĐỨNG THẲNG HOÀN TOÀN), màu #CBD5E1
            GameObject phObj = new GameObject("Placeholder", typeof(RectTransform));
            phObj.transform.SetParent(fieldObj.transform, false);
            RectTransform phRect = phObj.GetComponent<RectTransform>();
            phRect.anchorMin = Vector2.zero;
            phRect.anchorMax = Vector2.one;
            phRect.offsetMin = new Vector2(leftPad, 0f);
            phRect.offsetMax = new Vector2(-rightPad, 0f);

            TextMeshProUGUI tmpPh = phObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmpPh.font = font;
            tmpPh.text = placeholder;
            tmpPh.fontSize = 19;
            tmpPh.fontStyle = FontStyles.Normal; // ĐỨNG THẲNG HOÀN TOÀN
            tmpPh.color = new Color(0.796f, 0.835f, 0.882f, 0.85f); // #CBD5E1 xám sáng rõ ràng
            tmpPh.alignment = TextAlignmentOptions.MidlineLeft;

            inputField.textViewport = tRect;
            inputField.textComponent = tmpText;
            inputField.placeholder = tmpPh;
            if (isPassword) inputField.contentType = TMP_InputField.ContentType.Password;

            return inputField;
        }

        private static Button CreateGoogleButton(Transform parent, string name, string text,
            Sprite icon, Sprite bgSpr, Vector2 pos, Vector2 size, TMP_FontAsset font)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform));
            btnObj.transform.SetParent(parent, false);
            RectTransform rect = btnObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            Image bg = btnObj.AddComponent<Image>();
            if (bgSpr != null)
            {
                bg.sprite = bgSpr;
                bg.type = Image.Type.Sliced;
                bg.color = new Color32(0xEF, 0x44, 0x44, 0xFF); // Tông viền đỏ-cam #EF4444
            }
            else
            {
                bg.color = new Color32(0xEF, 0x44, 0x44, 0xFF);
            }

            Button btn = btnObj.AddComponent<Button>();

            // Icon Google neo độc lập ở lề trái (Pos X = 25)
            if (icon != null)
            {
                GameObject iconObj = new GameObject("Icon_Google", typeof(RectTransform));
                iconObj.transform.SetParent(btnObj.transform, false);
                RectTransform iRect = iconObj.GetComponent<RectTransform>();
                iRect.anchorMin = new Vector2(0f, 0.5f);
                iRect.anchorMax = new Vector2(0f, 0.5f);
                iRect.pivot = new Vector2(0f, 0.5f);
                iRect.anchoredPosition = new Vector2(25f, 0f);
                iRect.sizeDelta = new Vector2(24f, 24f);

                Image iImg = iconObj.AddComponent<Image>();
                iImg.sprite = icon;
                iImg.preserveAspect = true;
            }

            // Text nút Google: Căn chính giữa nút (Center)
            GameObject txtObj = new GameObject("Text", typeof(RectTransform));
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform tRect = txtObj.GetComponent<RectTransform>();
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 19;
            tmp.fontStyle = FontStyles.Bold; // ĐỨNG THẲNG
            tmp.alignment = TextAlignmentOptions.Center; // CĂN CHÍNH GIỮA NÚT
            tmp.color = Color.white;

            return btn;
        }

        private static Button CreateActionBtn(Transform parent, string name, string text,
            Sprite bgSpr, Vector2 pos, Vector2 size, TMP_FontAsset font, bool addGlow = false)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform));
            btnObj.transform.SetParent(parent, false);
            RectTransform rect = btnObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            // Viền phát sáng nhẹ quanh nút để tạo độ nổi khối
            if (addGlow)
            {
                GameObject glowObj = new GameObject("Glow_Border", typeof(RectTransform));
                glowObj.transform.SetParent(btnObj.transform, false);
                RectTransform gRect = glowObj.GetComponent<RectTransform>();
                gRect.anchorMin = Vector2.zero;
                gRect.anchorMax = Vector2.one;
                gRect.offsetMin = new Vector2(-4f, -4f);
                gRect.offsetMax = new Vector2(4f, 4f);
                Image gImg = glowObj.AddComponent<Image>();
                gImg.sprite = bgSpr;
                gImg.type = Image.Type.Sliced;
                gImg.color = new Color(0.35f, 0.95f, 0.65f, 0.38f); // Phát sáng xanh ngọc nhẹ
            }

            Image bg = btnObj.AddComponent<Image>();
            if (bgSpr != null)
            {
                bg.sprite = bgSpr;
                bg.type = Image.Type.Sliced;
                bg.color = Color.white;
            }
            else
            {
                bg.color = new Color(0.13f, 0.77f, 0.36f, 1f);
            }

            Button btn = btnObj.AddComponent<Button>();

            GameObject txtObj = new GameObject("Text", typeof(RectTransform));
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform tRect = txtObj.GetComponent<RectTransform>();
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 20;
            tmp.fontStyle = FontStyles.Bold; // ĐỨNG THẲNG
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;

            // Đổ bóng 3D chữ tạo độ nổi khối
            tmp.outlineWidth = 0.18f;
            tmp.outlineColor = new Color32(0x14, 0x53, 0x2D, 0xFF);

            return btn;
        }

        private static TextMeshProUGUI CreateStatusText(Transform parent, string name, Vector2 pos, Vector2 size, TMP_FontAsset font)
        {
            GameObject stObj = new GameObject(name, typeof(RectTransform));
            stObj.transform.SetParent(parent, false);
            RectTransform rect = stObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            TextMeshProUGUI tmp = stObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = "";
            tmp.fontSize = 15;
            tmp.fontStyle = FontStyles.Bold; // ĐỨNG THẲNG
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.85f, 0.3f, 1f);

            return tmp;
        }

        private static Button CreateSecondaryBtn(Transform parent, string name, string text,
            Sprite bgSpr, Vector2 pos, Vector2 size, TMP_FontAsset font)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform));
            btnObj.transform.SetParent(parent, false);
            RectTransform rect = btnObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            Image bg = btnObj.AddComponent<Image>();
            if (bgSpr != null)
            {
                bg.sprite = bgSpr;
                bg.type = Image.Type.Sliced;
            }
            bg.color = new Color(0.055f, 0.35f, 0.42f, 1f);

            Button btn = btnObj.AddComponent<Button>();

            GameObject txtObj = new GameObject("Text", typeof(RectTransform));
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform tRect = txtObj.GetComponent<RectTransform>();
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 16;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;

            return btn;
        }

        private static Button CreateTextLinkButton(Transform parent, string name, string text,
            Vector2 pos, Vector2 size, TMP_FontAsset font, TextAlignmentOptions alignment)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform));
            btnObj.transform.SetParent(parent, false);
            RectTransform rect = btnObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            Image bg = btnObj.AddComponent<Image>();
            bg.color = Color.clear;

            Button btn = btnObj.AddComponent<Button>();

            GameObject txtObj = new GameObject("Text", typeof(RectTransform));
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform tRect = txtObj.GetComponent<RectTransform>();
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 15;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = alignment;
            tmp.color = new Color(0.18f, 0.83f, 0.75f, 1f);

            return btn;
        }

        // ─────────────────────────────────────────────────────────────────────
        // HÀM TẠO SPRITE PROCEDURAL (CHUẨN CHỈNH MÀU SẮC, ĐỘ DÀY VIỀN & BO GÓC)
        // ─────────────────────────────────────────────────────────────────────

        private static Sprite LoadOrCreateSprite(string resourcePath, System.Func<Sprite> fallbackCreator)
        {
            Sprite loaded = Resources.Load<Sprite>(resourcePath);
            if (loaded != null) return loaded;

            string filePath = "Assets/Resources/" + resourcePath + ".png";
            if (System.IO.File.Exists(filePath))
            {
                loaded = AssetDatabase.LoadAssetAtPath<Sprite>(filePath);
                if (loaded != null) return loaded;
            }

            return fallbackCreator != null ? fallbackCreator() : null;
        }

        private static Sprite CreateMailIconSprite()
        {
            string filePath = "Assets/Resources/UI/spr_icon_mail.png";
            Texture2D tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[64 * 64];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;

            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    bool inBody = x >= 16 && x <= 48 && y >= 18 && y <= 46;
                    bool inFold = x >= 16 && x <= 48 && y >= 18 && y <= 46 && x + y <= 62;
                    bool inOutline = x >= 18 && x <= 46 && y >= 20 && y <= 44;
                    if ((inBody && !inFold) || (inOutline && x >= 20 && x <= 44 && y >= 22 && y <= 42))
                    {
                        pixels[y * 64 + x] = new Color(1f, 1f, 1f, 1f);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            System.IO.File.WriteAllBytes(filePath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(filePath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(filePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(filePath);
        }

        private static Sprite CreateLockIconSprite()
        {
            string filePath = "Assets/Resources/UI/spr_icon_lock.png";
            Texture2D tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[64 * 64];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;

            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    int dx = x - 32;
                    int dy = y - 32;
                    bool shackle = dy <= -4 && Mathf.Abs(dx) <= 10 && Mathf.Sqrt(dx * dx + (dy + 18) * (dy + 18)) <= 12f;
                    bool body = Mathf.Abs(dx) <= 16 && dy >= -10 && dy <= 16;
                    bool bottom = Mathf.Abs(dx) <= 18 && dy >= 16 && dy <= 18;
                    if (shackle || body || bottom)
                    {
                        pixels[y * 64 + x] = new Color(1f, 1f, 1f, 1f);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            System.IO.File.WriteAllBytes(filePath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(filePath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(filePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(filePath);
        }

        private static Sprite CreateGoogleIconSprite()
        {
            string filePath = "Assets/Resources/UI/spr_icon_google.png";
            Texture2D tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[64 * 64];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;

            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float dx = x - 32f;
                    float dy = y - 32f;
                    if (dx * dx + dy * dy <= 16f * 16f)
                    {
                        pixels[y * 64 + x] = new Color(1f, 1f, 1f, 0.9f);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            System.IO.File.WriteAllBytes(filePath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(filePath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(filePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(filePath);
        }

        private static Sprite GetOrCreateUserIconSprite()
        {
            Sprite loaded = Resources.Load<Sprite>("UI/spr_icon_user");
            if (loaded != null) return loaded;

            string filePath = "Assets/Resources/UI/spr_icon_user.png";
            loaded = AssetDatabase.LoadAssetAtPath<Sprite>(filePath);
            if (loaded != null) return loaded;

            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;

            float cx = 32f;
            float headCy = 42f;
            float headR = 10.5f;

            float bodyCy = 14f;
            float bodyRx = 20f;
            float bodyRy = 13f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Head circle
                    float hdx = x - cx;
                    float hdy = y - headCy;
                    float hDist = Mathf.Sqrt(hdx * hdx + hdy * hdy);

                    // Body ellipse
                    float bdx = (x - cx) / bodyRx;
                    float bdy = (y - bodyCy) / bodyRy;
                    float bDist = Mathf.Sqrt(bdx * bdx + bdy * bdy);

                    float alpha = 0f;
                    if (hDist <= headR - 0.5f)
                    {
                        alpha = 1f;
                    }
                    else if (hDist <= headR + 0.5f)
                    {
                        alpha = Mathf.Clamp01(headR + 0.5f - hDist);
                    }

                    if (y <= 24 && bDist <= 1.0f)
                    {
                        float aBody = 1f;
                        if (bDist > 0.85f)
                        {
                            aBody = Mathf.Clamp01((1.0f - bDist) / 0.15f);
                        }
                        alpha = Mathf.Max(alpha, aBody);
                    }

                    if (alpha > 0f)
                    {
                        pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            string dir = "Assets/Resources/UI";
            if (!System.IO.Directory.Exists(dir))
            {
                System.IO.Directory.CreateDirectory(dir);
            }
            System.IO.File.WriteAllBytes(filePath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(filePath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(filePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(filePath);
        }

        private static Sprite GetOrCreateCrispEyeIconSprite()
        {
            string dir = "Assets/Resources/UI";
            if (!System.IO.Directory.Exists(dir))
            {
                System.IO.Directory.CreateDirectory(dir);
            }

            string filePath = "Assets/Resources/UI/spr_icon_eye_crisp.png";

            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;

            float cx = 32f;
            float cy = 32f;
            float eyeHalfW = 21f; // Độ dài mắt 42px
            float eyeHalfH = 11.5f; // Độ mở mắt 23px

            Color eyeColor = new Color(0.92f, 0.95f, 0.98f, 1f); // Trắng / Xám bạc sáng rõ nét

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - cx) / eyeHalfW;
                    float alpha = 0f;

                    if (Mathf.Abs(dx) <= 1.0f)
                    {
                        // Đường cong mí trên và mí dưới dạng parabol thanh mảnh sắc nét
                        float arch = eyeHalfH * (1.0f - dx * dx);
                        float yUpper = cy + arch;
                        float yLower = cy - arch;

                        float distUpper = Mathf.Abs(y - yUpper);
                        float distLower = Mathf.Abs(y - yLower);
                        float minDist = Mathf.Min(distUpper, distLower);

                        // Viền mí mắt nét mảnh dày 2.0px
                        if (minDist <= 1.1f)
                        {
                            alpha = 1.0f;
                        }
                        else if (minDist <= 2.2f)
                        {
                            alpha = Mathf.Clamp01(1.0f - (minDist - 1.1f) / 1.1f);
                        }

                        // Con ngươi (Pupil / Iris) tròn nét mảnh ở chính giữa
                        float pDist = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                        // Vòng ngoài con ngươi: bán kính 5.2px, nét mảnh
                        float ringDist = Mathf.Abs(pDist - 5.2f);
                        float ringAlpha = 0f;
                        if (ringDist <= 1.0f) ringAlpha = 1.0f;
                        else if (ringDist <= 1.8f) ringAlpha = Mathf.Clamp01(1.0f - (ringDist - 1.0f) / 0.8f);

                        // Tâm con ngươi nhỏ ở giữa (bán kính 2.2px)
                        float dotAlpha = 0f;
                        if (pDist <= 2.2f) dotAlpha = 1.0f;
                        else if (pDist <= 3.0f) dotAlpha = Mathf.Clamp01(1.0f - (pDist - 2.2f) / 0.8f);

                        alpha = Mathf.Max(alpha, Mathf.Max(ringAlpha, dotAlpha));

                        // Cắt gọt góc đuôi mắt cho sắc sảo
                        float edgeFade = Mathf.Clamp01((1.0f - Mathf.Abs(dx)) / 0.08f);
                        alpha *= edgeFade;
                    }

                    if (alpha > 0f)
                    {
                        pixels[y * size + x] = new Color(eyeColor.r, eyeColor.g, eyeColor.b, eyeColor.a * alpha);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            System.IO.File.WriteAllBytes(filePath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(filePath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(filePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(filePath);
        }

        private static Sprite GetOrCreateProceduralGlassCardSprite()
        {
            string dir = "Assets/Textures";
            if (!System.IO.Directory.Exists(dir))
            {
                System.IO.Directory.CreateDirectory(dir);
            }

            string filePath = "Assets/Textures/Procedural_GlassCard.png";

            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];

            // 1. Nền trong: Màu xanh đen sâu #06121E, Alpha = 0.65f (chuẩn kính Sci-Fi Glass mờ ảo, nổi khối trên nền phòng lab)
            Color baseFill = new Color(0.024f, 0.071f, 0.118f, 0.65f); // #06121E, Alpha = 0.65f

            // 2. Viền ngoài (Outer Border): màu Cyan Neon rực rỡ #00F5FF
            Color outerBorderColor = new Color(0.0f, 0.961f, 1.0f, 1.0f); // #00F5FF

            // 3. Viền trong (Inner Border): cách viền ngoài 6px, thanh mảnh, màu #2DD4BF (Alpha = 0.6f)
            Color innerBorderColor = new Color(0.176f, 0.831f, 0.749f, 0.60f); // #2DD4BF

            // 4. Dải ánh sáng mờ phát quang tỏa ra ngoài (Neon Outer Glow) màu Cyan Neon #00F5FF
            Color glowColor = new Color(0.0f, 0.961f, 1.0f, 1.0f); // #00F5FF

            // 5. Highlight mép trên phản xạ kính (Glass Reflection)
            Color highlightColor = new Color(0.92f, 1.0f, 0.98f, 1.0f); // Trắng ánh ngọc

            float margin = 8.0f;
            float outerR = 30.0f;

            // Tâm các góc bo tròn
            float minCorner = margin + outerR; // 38px
            float maxCorner = size - margin - outerR; // 218px

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x, minCorner, maxCorner);
                    float cy = Mathf.Clamp(y, minCorner, maxCorner);
                    float dx = x - cx;
                    float dy = y - cy;
                    float distToCenter = Mathf.Sqrt(dx * dx + dy * dy);

                    // Khoảng cách có dấu tới viền ngoài:
                    // distOuter < 0: bên trong khung
                    // distOuter = 0: ngay tâm viền ngoài
                    // distOuter > 0: ngoài khung (vùng glow phát quang tỏa ra ngoài)
                    float distOuter = distToCenter - outerR;

                    Color pixel = Color.clear;

                    // A. NỀN KÍNH BÊN TRONG (distOuter <= 0)
                    if (distOuter < 0f)
                    {
                        float edgeAa = Mathf.Clamp01(-distOuter / 0.8f);
                        pixel = new Color(baseFill.r, baseFill.g, baseFill.b, baseFill.a * edgeAa);

                        // B. VIỀN TRONG (Inner Border): cách viền ngoài 6px (tại distOuter = -6.0px)
                        float innerDist = Mathf.Abs(distOuter + 6.0f);
                        if (innerDist < 1.4f)
                        {
                            float innerIntensity = Mathf.Clamp01(1.0f - innerDist / 1.4f);
                            float blendA = innerBorderColor.a * innerIntensity;
                            float resA = Mathf.Clamp01(pixel.a + blendA * (1f - pixel.a));
                            Color blendedRgb = Color.Lerp(pixel, innerBorderColor, blendA);
                            pixel = new Color(blendedRgb.r, blendedRgb.g, blendedRgb.b, resA);
                        }

                        // C. PHẢN XẠ KÍNH MÉP TRÊN (Glass Reflection Highlight):
                        // Dải sáng mảnh ở mép trên cùng (y cao trong texture)
                        if (y > maxCorner - 4f)
                        {
                            float reflDist = Mathf.Abs(distOuter + 2.5f);
                            if (reflDist < 1.4f)
                            {
                                float reflIntensity = Mathf.Clamp01(1.0f - reflDist / 1.4f) * 0.85f;
                                float fadeX = Mathf.Clamp01(1.0f - Mathf.Abs(x - size * 0.5f) / (size * 0.46f));
                                float totalRefl = reflIntensity * fadeX;
                                pixel = Color.Lerp(pixel, highlightColor, totalRefl);
                                if (pixel.a < totalRefl) pixel.a = totalRefl;
                            }
                        }
                    }

                    // D. VIỀN NGOÀI (Outer Border): Tăng độ dày viền phát sáng neon rực rỡ #00F5FF (Alpha = 1f)
                    float outerDist = Mathf.Abs(distOuter);
                    if (outerDist < 3.2f)
                    {
                        float outerIntensity = outerDist <= 1.6f 
                            ? 1.0f 
                            : Mathf.Clamp01(1.0f - (outerDist - 1.6f) / 1.6f);
                        pixel = Color.Lerp(pixel, outerBorderColor, outerIntensity);
                    }

                    // E. HIỆU ỨNG PHÁT QUANG (Neon Outer Glow):
                    // Màu #00F5FF, Alpha lan dần từ 0.75f về 0 quanh viền ngoài (distOuter từ 0 đến 8.0px)
                    if (distOuter > 0f && distOuter <= 8.0f)
                    {
                        float glowT = Mathf.Clamp01(1.0f - distOuter / 8.0f);
                        float glowAlpha = Mathf.Pow(glowT, 1.2f) * 0.75f;
                        Color glow = new Color(glowColor.r, glowColor.g, glowColor.b, glowAlpha);
                        pixel = Color.Lerp(pixel, glow, glowAlpha);
                        if (pixel.a < glowAlpha) pixel.a = glowAlpha;
                    }

                    pixels[y * size + x] = pixel;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            System.IO.File.WriteAllBytes(filePath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(filePath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(filePath) as TextureImporter;
            if (importer != null)
            {
                bool needsReimport = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    needsReimport = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    needsReimport = true;
                }
                Vector4 expectedBorder = new Vector4(64, 64, 64, 64);
                if (importer.spriteBorder != expectedBorder)
                {
                    importer.spriteBorder = expectedBorder;
                    needsReimport = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    needsReimport = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    needsReimport = true;
                }

                if (needsReimport)
                {
                    importer.SaveAndReimport();
                }
            }

            AssetDatabase.Refresh();
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(filePath);
            if (sprite == null)
            {
                sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(64, 64, 64, 64));
            }

            return sprite;
        }

        private static Sprite CreatePanelGlassSprite()
        {
            return GetOrCreateProceduralGlassCardSprite();
        }

        private static Sprite CreateInputBgSprite()
        {
            // Input Fields: Viền bo tròn màu xanh ngọc sáng neon #5EEAD4, lòng trong suốt hoàn toàn xuyên thấu nền kính
            return CreateRoundedRectSprite(256, 80, 20, 2.8f,
                new Color(0.024f, 0.063f, 0.098f, 0.05f), // Lòng trong suốt (Alpha = 0.05f cực nhẹ ~ nhìn xuyên thấu kính)
                new Color(0.369f, 0.918f, 0.831f, 1.0f)); // #5EEAD4 Xanh ngọc neon sáng rõ rệt
        }

        private static Sprite CreateRoundedRectSprite(int width, int height, int radius, float strokeWidth, Color fillColor, Color strokeColor)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] colors = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dist = GetDistanceToRoundRect(x, y, width, height, radius);
                    if (dist < 0f)
                    {
                        if (dist > -strokeWidth + 0.8f)
                        {
                            colors[y * width + x] = strokeColor;
                        }
                        else if (dist > -strokeWidth - 0.8f)
                        {
                            float t = (dist - (-strokeWidth - 0.8f)) / 1.6f;
                            colors[y * width + x] = Color.Lerp(fillColor, strokeColor, t);
                        }
                        else
                        {
                            colors[y * width + x] = fillColor;
                        }
                    }
                    else if (dist < 1.2f)
                    {
                        float alpha = Mathf.Clamp01(1f - dist / 1.2f);
                        colors[y * width + x] = new Color(strokeColor.r, strokeColor.g, strokeColor.b, strokeColor.a * alpha);
                    }
                    else
                    {
                        colors[y * width + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(colors);
            tex.Apply();

            int b = Mathf.CeilToInt(radius + strokeWidth);
            Vector4 border = new Vector4(b, b, b, b);
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        private static float GetDistanceToRoundRect(float x, float y, float w, float h, float r)
        {
            float cx = Mathf.Clamp(x, r, w - r);
            float cy = Mathf.Clamp(y, r, h - r);
            float dx = x - cx;
            float dy = y - cy;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }
    }
}
