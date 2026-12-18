using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.UI;

namespace OUTBREAK.Editor
{
    /// <summary>
    /// Editor tool to automatically discover and wire all Auth/Login controllers
    /// (e.g., LoginUIController on AuthPanel, old Canvas, or [NEW]_Canvas_Login)
    /// to the new UI components in Panel_LoginCard without modifying backend logic
    /// or altering background/logo visuals.
    /// </summary>
    public static class WireOldLogicToNewUI
    {
        // [MenuItem("Outbreak/UI Builders/Wire Old Logic To New UI", false, 0)]
        // [MenuItem("Outbreak/UI Builders/Wire Old Logic To New UI (Alt)", false, 1)]
        public static void WireMenu()
        {
            int wiredCount = WireInternal(showDialog: true);
            if (wiredCount > 0)
            {
                var activeScene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(activeScene);
            }
        }

        public static int WireInternal(bool showDialog = false)
        {
            Debug.Log("<color=#00F5FF><b>[OUTBREAK]</b> Bắt đầu quét và cắm dây Logic Đăng Nhập vào UI Mới...</color>");

            // ─────────────────────────────────────────────────────────────────
            // 1. TÌM VÀ THU THẬP CÁC THÀNH PHẦN TRÊN PANEL_LOGINCARD
            // ─────────────────────────────────────────────────────────────────
            GameObject panelCard = GameObject.Find("Panel_LoginCard");
            GameObject canvasNew = GameObject.Find("[NEW]_Canvas_Login");

            if (panelCard == null && canvasNew != null)
            {
                panelCard = canvasNew.transform.Find("Panel_LoginCard")?.gameObject;
            }

            if (panelCard == null)
            {
                // Tìm kiếm bất kỳ GameObject Panel_LoginCard nào trong scene
                foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
                {
                    if (go.name == "Panel_LoginCard" && go.scene.isLoaded)
                    {
                        panelCard = go;
                        break;
                    }
                }
            }

            if (panelCard == null)
            {
                string msg = "Không tìm thấy 'Panel_LoginCard' trong scene!\nHãy chạy menu 'OUTBREAK > 🛠 Dựng Khung UI Login Mới' trước khi cắm dây.";
                Debug.LogError($"[OUTBREAK] {msg}");
                if (showDialog) EditorUtility.DisplayDialog("Lỗi Cắm Dây", msg, "Đóng");
                return 0;
            }

            TMP_InputField inEmail = FindChildComponent<TMP_InputField>(panelCard.transform, "Input_Email");
            TMP_InputField inPass  = FindChildComponent<TMP_InputField>(panelCard.transform, "Input_Password");
            Button btnSubmit       = FindChildComponent<Button>(panelCard.transform, "Btn_SubmitLogin");
            Button btnGoogle       = FindChildComponent<Button>(panelCard.transform, "Btn_GoogleLogin");
            Button btnOpenForgot   = FindChildComponent<Button>(panelCard.transform, "Btn_ForgotPassword");
            GameObject formLogin   = panelCard.transform.Find("Form_Login")?.gameObject;

            TMP_InputField inRegEmail = FindChildComponent<TMP_InputField>(panelCard.transform, "Input_RegEmail");
            TMP_InputField inRegOtp   = FindChildComponent<TMP_InputField>(panelCard.transform, "Input_RegOtp");
            TMP_InputField inRegUser  = FindChildComponent<TMP_InputField>(panelCard.transform, "Input_RegUsername");
            TMP_InputField inRegPass  = FindChildComponent<TMP_InputField>(panelCard.transform, "Input_RegPassword");
            Button btnSendOtp         = FindChildComponent<Button>(panelCard.transform, "Btn_SendOtp");
            TextMeshProUGUI txtSendOtp = btnSendOtp != null ? btnSendOtp.GetComponentInChildren<TextMeshProUGUI>(true) : null;
            Button btnRegSubmit       = FindChildComponent<Button>(panelCard.transform, "Btn_SubmitRegister");
            GameObject formRegister   = panelCard.transform.Find("Form_Register")?.gameObject;

            GameObject formForgot          = panelCard.transform.Find("Form_ForgotPassword")?.gameObject;
            TMP_InputField inForgotEmail   = FindChildComponent<TMP_InputField>(panelCard.transform, "Input_ForgotEmail");
            TMP_InputField inForgotOtp     = FindChildComponent<TMP_InputField>(panelCard.transform, "Input_ForgotOtp");
            TMP_InputField inForgotNewPass = FindChildComponent<TMP_InputField>(panelCard.transform, "Input_ForgotNewPassword");
            Button btnForgotSendOtp        = FindChildComponent<Button>(panelCard.transform, "Btn_ForgotSendOtp");
            TextMeshProUGUI txtForgotOtp   = btnForgotSendOtp != null ? btnForgotSendOtp.GetComponentInChildren<TextMeshProUGUI>(true) : null;
            Button btnForgotSubmit         = FindChildComponent<Button>(panelCard.transform, "Btn_SubmitForgotPassword");
            Button btnBackToLogin          = FindChildComponent<Button>(panelCard.transform, "Btn_BackToLogin");

            Button tabLogin    = FindChildComponent<Button>(panelCard.transform, "Tab_Login");
            Button tabRegister = FindChildComponent<Button>(panelCard.transform, "Tab_Register");
            Transform tabsTr   = panelCard.transform.Find("HeaderTabs");

            TextMeshProUGUI statusTmp = formLogin != null ? formLogin.transform.Find("Txt_StatusMessage")?.GetComponent<TextMeshProUGUI>() : null;
            if (statusTmp == null) statusTmp = FindChildComponent<TextMeshProUGUI>(panelCard.transform, "Txt_StatusMessage");
            TextMeshProUGUI regStatusTmp = formRegister != null
                ? (formRegister.transform.Find("Txt_RegStatusMessage")?.GetComponent<TextMeshProUGUI>()
                   ?? formRegister.transform.Find("Txt_StatusMessage")?.GetComponent<TextMeshProUGUI>())
                : null;
            TextMeshProUGUI forgotStatusTmp = formForgot != null
                ? formForgot.transform.Find("Txt_ForgotStatusMessage")?.GetComponent<TextMeshProUGUI>()
                : null;

            Button eyeBtnLogin = SetupPasswordEye(inPass);
            SetupPasswordEye(inRegPass);
            SetupPasswordEye(inForgotNewPass);

            // ─────────────────────────────────────────────────────────────────
            // 3. CẮM VÀ ĐẢM BẢO LOGIC CHUYỂN TAB (LoginTabSwitcher)
            // ─────────────────────────────────────────────────────────────────
            if (tabsTr != null && tabLogin != null && tabRegister != null && formLogin != null && formRegister != null)
            {
                var switcher = tabsTr.GetComponent<LoginTabSwitcher>();
                if (switcher == null) switcher = tabsTr.gameObject.AddComponent<LoginTabSwitcher>();

                Image imgTabLogin = tabLogin.GetComponent<Image>();
                Image imgTabRegister = tabRegister.GetComponent<Image>();
                TextMeshProUGUI txtTabLogin = tabLogin.GetComponentInChildren<TextMeshProUGUI>();
                TextMeshProUGUI txtTabRegister = tabRegister.GetComponentInChildren<TextMeshProUGUI>();

                switcher.Setup(tabLogin, tabRegister, imgTabLogin, imgTabRegister, txtTabLogin, txtTabRegister, formLogin, formRegister);

                SetPersistentListener(tabLogin.onClick, switcher.SelectLoginTab);
                SetPersistentListener(tabRegister.onClick, switcher.SelectRegisterTab);

                EditorUtility.SetDirty(switcher);
                EditorUtility.SetDirty(tabLogin);
                EditorUtility.SetDirty(tabRegister);
            }

            // ─────────────────────────────────────────────────────────────────
            // 4. TÌM TẤT CẢ CÁC AUTH CONTROLLER CŨ VÀ MỚI TRONG SCENE
            // ─────────────────────────────────────────────────────────────────
            List<LoginUIController> targetControllers = new List<LoginUIController>();

            var sceneControllers = Object.FindObjectsByType<LoginUIController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var ctrl in sceneControllers)
            {
                if (!targetControllers.Contains(ctrl))
                {
                    targetControllers.Add(ctrl);
                }
            }

            // Nếu chưa có LoginUIController nào, tự động gắn vào [NEW]_Canvas_Login
            if (targetControllers.Count == 0)
            {
                GameObject host = canvasNew != null ? canvasNew : panelCard;
                var createdCtrl = host.AddComponent<LoginUIController>();
                Undo.RegisterCreatedObjectUndo(createdCtrl, "Add LoginUIController");
                targetControllers.Add(createdCtrl);
                Debug.Log($"<color=#FFD700>[OUTBREAK] Chưa có LoginUIController trong scene, đã tạo mới trên '{host.name}'.</color>");
            }

            // ─────────────────────────────────────────────────────────────────
            // 5. CẮM TOÀN BỘ THAM CHIẾU (FIELDS) VÀO TỪNG CONTROLLER
            // ─────────────────────────────────────────────────────────────────
            int successCount = 0;
            List<string> wiredLocations = new List<string>();

            foreach (var ctrl in targetControllers)
            {
                SerializedObject so = new SerializedObject(ctrl);
                so.Update();

                SetField(so, "loginEmailField", inEmail);
                SetField(so, "loginPasswordField", inPass);
                SetField(so, "loginSubmitBtn", btnSubmit);
                SetField(so, "googleLoginBtn", btnGoogle);
                if (eyeBtnLogin != null) SetField(so, "togglePasswordBtn", eyeBtnLogin);

                SetField(so, "loginTab", formLogin);
                SetField(so, "registerTab", formRegister);
                SetField(so, "forgotPasswordTab", formForgot);
                SetField(so, "tabLoginBtn", tabLogin);
                SetField(so, "tabRegisterBtn", tabRegister);
                SetField(so, "openForgotPasswordBtn", btnOpenForgot);
                SetField(so, "backToLoginBtn", btnBackToLogin);

                SetField(so, "regEmailField", inRegEmail);
                SetField(so, "regOtpField", inRegOtp);
                SetField(so, "regUsernameField", inRegUser);
                SetField(so, "regPasswordField", inRegPass);
                SetField(so, "sendOtpBtn", btnSendOtp);
                SetField(so, "sendOtpBtnText", txtSendOtp);
                SetField(so, "regSubmitBtn", btnRegSubmit);

                SetField(so, "forgotEmailField", inForgotEmail);
                SetField(so, "forgotOtpField", inForgotOtp);
                SetField(so, "forgotNewPasswordField", inForgotNewPass);
                SetField(so, "forgotSendOtpBtn", btnForgotSendOtp);
                SetField(so, "forgotSendOtpBtnText", txtForgotOtp);
                SetField(so, "forgotSubmitBtn", btnForgotSubmit);

                SetField(so, "statusText", statusTmp);
                SetField(so, "regStatusText", regStatusTmp);
                SetField(so, "forgotStatusText", forgotStatusTmp);

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(ctrl);
                EditorUtility.SetDirty(ctrl.gameObject);

                // Nếu controller có public methods ShowLoginTab/ShowRegisterTab, gắn persistent listener vào tab
                if (tabLogin != null) SetPersistentListener(tabLogin.onClick, ctrl.ShowLoginTab);
                if (tabRegister != null) SetPersistentListener(tabRegister.onClick, ctrl.ShowRegisterTab);

                string loc = ctrl.gameObject.name;
                if (ctrl.transform.parent != null) loc = $"{ctrl.transform.parent.name}/{loc}";
                wiredLocations.Add(loc);
                successCount++;
            }

            // ─────────────────────────────────────────────────────────────────
            // 6. THÔNG BÁO HOÀN THÀNH
            // ─────────────────────────────────────────────────────────────────
            string locationList = string.Join("\n - ", wiredLocations);
            string successMsg = $"Đã cắm dây thành công vào {successCount} Controller:\n - {locationList}\n\n" +
                                $"Các tham chiếu đã được kết nối đầy đủ:\n" +
                                $" • Email Field: {(inEmail != null ? inEmail.name : "NULL")}\n" +
                                $" • Password Field: {(inPass != null ? inPass.name : "NULL")}\n" +
                                $" • Nút Đăng Nhập: {(btnSubmit != null ? btnSubmit.name : "NULL")}\n" +
                                $" • Nút Google: {(btnGoogle != null ? btnGoogle.name : "NULL")}\n" +
                                $" • Nút Ẩn/Hiện Pass: {(eyeBtnLogin != null ? eyeBtnLogin.name : "NULL")}\n" +
                                $" • Chuyển Tab: {(tabLogin != null ? tabLogin.name : "NULL")} & {(tabRegister != null ? tabRegister.name : "NULL")}\n" +
                                $" • Status Message: {(statusTmp != null ? statusTmp.name : "NULL")}\n\n" +
                                $"Scene đã được đánh dấu Dirty để lưu lại an toàn.";

            Debug.Log($"<color=#00FFA3><b>[OUTBREAK] CẮM DÂY HOÀN TẤT:</b>\n{successMsg}</color>");

            if (showDialog)
            {
                EditorUtility.DisplayDialog("Cắm Dây Logic Hoàn Tất", successMsg, "OK");
            }

            return successCount;
        }

        private static Button SetupPasswordEye(TMP_InputField passField)
        {
            if (passField == null) return null;

            Transform eyeTr = passField.transform.Find("Icon_Right_Toggle");
            if (eyeTr == null)
            {
                // Quét tìm bất kỳ child nào có icon mắt
                for (int i = 0; i < passField.transform.childCount; i++)
                {
                    var child = passField.transform.GetChild(i);
                    if (child.name.ToLower().Contains("eye") || child.name.ToLower().Contains("toggle"))
                    {
                        eyeTr = child;
                        break;
                    }
                }
            }

            if (eyeTr == null) return null;

            Button eyeBtn = eyeTr.GetComponent<Button>();
            if (eyeBtn == null) eyeBtn = eyeTr.gameObject.AddComponent<Button>();

            Image eyeImg = eyeTr.GetComponent<Image>();

            var toggle = eyeTr.GetComponent<PasswordVisibilityToggle>();
            if (toggle == null) toggle = eyeTr.gameObject.AddComponent<PasswordVisibilityToggle>();
            toggle.SetTarget(passField, eyeImg);

            SetPersistentListener(eyeBtn.onClick, toggle.ToggleVisibility);

            EditorUtility.SetDirty(toggle);
            EditorUtility.SetDirty(eyeBtn);

            return eyeBtn;
        }

        private static T FindChildComponent<T>(Transform root, string exactOrPartialName) where T : Component
        {
            if (root == null) return null;

            // 1. Thử tìm chính xác
            Transform direct = root.Find(exactOrPartialName);
            if (direct != null)
            {
                T comp = direct.GetComponent<T>();
                if (comp != null) return comp;
            }

            // 2. Tìm đệ quy trong tất cả các con cháu
            var allComps = root.GetComponentsInChildren<T>(true);
            foreach (var c in allComps)
            {
                if (c.gameObject.name.Equals(exactOrPartialName, System.StringComparison.OrdinalIgnoreCase))
                {
                    return c;
                }
            }

            // 3. Tìm tương đối chứa tên
            foreach (var c in allComps)
            {
                if (c.gameObject.name.IndexOf(exactOrPartialName, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return c;
                }
            }

            return null;
        }

        private static void SetField(SerializedObject so, string propertyName, Object value)
        {
            if (value == null) return;
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
            }
        }

        private static void SetPersistentListener(Button.ButtonClickedEvent onClick, UnityEngine.Events.UnityAction call)
        {
            if (onClick == null || call == null) return;

            int count = onClick.GetPersistentEventCount();
            for (int i = 0; i < count; i++)
            {
                if (onClick.GetPersistentTarget(i) == (Object)call.Target &&
                    onClick.GetPersistentMethodName(i) == call.Method.Name)
                {
                    return; // Đã tồn tại
                }
            }

            UnityEventTools.AddPersistentListener(onClick, call);
        }
    }
}
