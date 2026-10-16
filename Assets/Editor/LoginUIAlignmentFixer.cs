using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;

namespace OUTBREAK.Editor
{
    /// <summary>
    /// Công cụ Editor hỗ trợ căn chỉnh chuẩn hóa Form_Register và Placeholder Form_Login trực tiếp trong Scene.
    /// Giúp người chơi có thể chỉnh sửa trực quan trên Inspector mà không bị lệch ngoài viền.
    /// </summary>
    [InitializeOnLoad]
    public static class LoginUIAlignmentFixer
    {
        static LoginUIAlignmentFixer()
        {
            EditorSceneManager.sceneOpened += (sc, mode) =>
            {
                EditorApplication.delayCall += () => ApplyFixToActiveScene(false);
            };
        }

        [MenuItem("Tools/OUTBREAK/🛠 Căn Chỉnh UI Đăng Ký (Fix Form Register)", false, 10)]
        public static void FixCurrentOpenScene()
        {
            ApplyFixToActiveScene(true);
        }

        [MenuItem("Tools/OUTBREAK/✏ Đổi Placeholder Đăng Nhập -> Tên tài khoản hoặc Email", false, 11)]
        public static void ChangeLoginPlaceholderMenu()
        {
            ApplyFixToActiveScene(true);
        }

        [InitializeOnLoadMethod]
        private static void OnProjectLoaded()
        {
            EditorApplication.delayCall += () =>
            {
                ApplyFixToActiveScene(false);
            };
        }

        public static void ApplyFixToActiveScene(bool logSuccess = false)
        {
            if (Application.isPlaying || EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            var scene = EditorSceneManager.GetActiveScene();

            // 1. Cập nhật Placeholder của ô đăng nhập email thành: Tên tài khoản hoặc Email
            bool updatedPlaceholder = false;
            var allInputs = Object.FindObjectsByType<TMP_InputField>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var input in allInputs)
            {
                if (input.name == "Input_Email" || input.name == "Input_LoginEmail")
                {
                    if (input.placeholder is TextMeshProUGUI placeholder)
                    {
                        Undo.RecordObject(placeholder, "Update Login Email Placeholder");
                        placeholder.text = "Tên tài khoản hoặc Email";
                        placeholder.enableAutoSizing = true;
                        placeholder.fontSizeMin = 13f;
                        placeholder.fontSizeMax = 18f;
                        placeholder.textWrappingMode = TextWrappingModes.NoWrap;
                        placeholder.SetAllDirty();
                        placeholder.ForceMeshUpdate();
                        EditorUtility.SetDirty(placeholder);
                        EditorUtility.SetDirty(placeholder.gameObject);
                        EditorUtility.SetDirty(input);
                        updatedPlaceholder = true;
                    }
                }
            }

            var allTexts = Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var txt in allTexts)
            {
                if (txt.name == "Placeholder" && txt.transform.parent != null && 
                    (txt.transform.parent.name == "Input_Email" || txt.transform.parent.name == "Input_LoginEmail"))
                {
                    Undo.RecordObject(txt, "Update Login Email Placeholder");
                    txt.text = "Tên tài khoản hoặc Email";
                    txt.enableAutoSizing = true;
                    txt.fontSizeMin = 13f;
                    txt.fontSizeMax = 18f;
                    txt.textWrappingMode = TextWrappingModes.NoWrap;
                    txt.SetAllDirty();
                    txt.ForceMeshUpdate();
                    EditorUtility.SetDirty(txt);
                    EditorUtility.SetDirty(txt.gameObject);
                    updatedPlaceholder = true;
                }
            }

            // 2. Căn chỉnh Form_Register
            GameObject card = GameObject.Find("Panel_LoginCard") ?? GameObject.Find("LoginCardPanel");
            Transform formRegTr = null;

            if (card != null)
            {
                formRegTr = card.transform.Find("Form_Register");
            }
            if (formRegTr == null)
            {
                GameObject f = GameObject.Find("Form_Register");
                if (f != null) formRegTr = f.transform;
            }

            if (formRegTr != null)
            {
                // Khung chứa Form_Register
                RectTransform regRT = formRegTr.GetComponent<RectTransform>();
                if (regRT != null)
                {
                    Undo.RecordObject(regRT, "Fix Form_Register RT");
                    regRT.anchorMin = Vector2.zero;
                    regRT.anchorMax = Vector2.one;
                    regRT.anchoredPosition = new Vector2(0f, -25f);
                    regRT.sizeDelta = new Vector2(-60f, -110f);
                    regRT.pivot = new Vector2(0.5f, 0.5f);
                }

                // Tắt Input_RegEmail
                Transform emailTr = formRegTr.Find("Input_RegEmail");
                if (emailTr != null)
                {
                    Undo.RecordObject(emailTr.gameObject, "Disable Input_RegEmail");
                    emailTr.gameObject.SetActive(false);
                }

                // Căn chỉnh Input_RegUsername
                Transform userTr = formRegTr.Find("Input_RegUsername");
                if (userTr != null)
                {
                    Undo.RecordObject(userTr.gameObject, "Fix Input_RegUsername");
                    userTr.gameObject.SetActive(true);
                    RectTransform uRT = userTr.GetComponent<RectTransform>();
                    if (uRT != null)
                    {
                        Undo.RecordObject(uRT, "Fix Input_RegUsername RT");
                        uRT.anchorMin = new Vector2(0.5f, 1f);
                        uRT.anchorMax = new Vector2(0.5f, 1f);
                        uRT.pivot = new Vector2(0.5f, 1f);
                        uRT.anchoredPosition = new Vector2(0f, -18f);
                        uRT.sizeDelta = new Vector2(420f, 52f);
                    }
                }

                // Căn chỉnh Input_RegPassword
                Transform passTr = formRegTr.Find("Input_RegPassword");
                if (passTr != null)
                {
                    Undo.RecordObject(passTr.gameObject, "Fix Input_RegPassword");
                    passTr.gameObject.SetActive(true);
                    RectTransform pRT = passTr.GetComponent<RectTransform>();
                    if (pRT != null)
                    {
                        Undo.RecordObject(pRT, "Fix Input_RegPassword RT");
                        pRT.anchorMin = new Vector2(0.5f, 1f);
                        pRT.anchorMax = new Vector2(0.5f, 1f);
                        pRT.pivot = new Vector2(0.5f, 1f);
                        pRT.anchoredPosition = new Vector2(0f, -85f);
                        pRT.sizeDelta = new Vector2(420f, 52f);
                    }
                }

                // Căn chỉnh Btn_SubmitRegister
                Transform btnTr = formRegTr.Find("Btn_SubmitRegister");
                if (btnTr != null)
                {
                    Undo.RecordObject(btnTr.gameObject, "Fix Btn_SubmitRegister");
                    btnTr.gameObject.SetActive(true);
                    RectTransform bRT = btnTr.GetComponent<RectTransform>();
                    if (bRT != null)
                    {
                        Undo.RecordObject(bRT, "Fix Btn_SubmitRegister RT");
                        bRT.anchorMin = new Vector2(0.5f, 1f);
                        bRT.anchorMax = new Vector2(0.5f, 1f);
                        bRT.pivot = new Vector2(0.5f, 1f);
                        bRT.anchoredPosition = new Vector2(0f, -160f);
                        bRT.sizeDelta = new Vector2(420f, 56f);
                    }
                }

                // Căn chỉnh Txt_StatusMessage
                Transform statusTr = formRegTr.Find("Txt_StatusMessage");
                if (statusTr != null)
                {
                    Undo.RecordObject(statusTr.gameObject, "Fix Txt_StatusMessage");
                    RectTransform sRT = statusTr.GetComponent<RectTransform>();
                    if (sRT != null)
                    {
                        Undo.RecordObject(sRT, "Fix Txt_StatusMessage RT");
                        sRT.anchorMin = new Vector2(0.5f, 1f);
                        sRT.anchorMax = new Vector2(0.5f, 1f);
                        sRT.pivot = new Vector2(0.5f, 1f);
                        sRT.anchoredPosition = new Vector2(0f, -230f);
                        sRT.sizeDelta = new Vector2(420f, 28f);
                    }
                }

                EditorSceneManager.MarkSceneDirty(scene);
                if (logSuccess)
                {
                    Debug.Log("<color=#00FFA3><b>[OUTBREAK] Đã cập nhật Placeholder 'Tên tài khoản hoặc Email' và căn chỉnh Form_Register thành công!</b></color>");
                }
            }
            else if (updatedPlaceholder)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (logSuccess)
                {
                    Debug.Log("<color=#00FFA3><b>[OUTBREAK] Đã cập nhật Placeholder 'Tên tài khoản hoặc Email' thành công!</b></color>");
                }
            }
        }
    }
}
