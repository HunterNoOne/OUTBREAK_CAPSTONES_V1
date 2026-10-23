using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.Lobby;

namespace OUTBREAK.Editor
{
    /// <summary>
    /// Công cụ Editor tạo Prefab Modal Đổi Biệt Danh theo phong cách Sci-Fi Glassmorphism của OUTBREAK.
    /// Tạo ra file Prefab hoàn chỉnh lưu tại Assets/Prefabs/UI/Modal_Nickname.prefab.
    /// Cho phép Designer tự do mở Prefab chỉnh sửa trực quan trong Inspector.
    /// Tuyệt đối KHÔNG sinh GameObject UI bằng code lúc chơi game.
    /// </summary>
    public static class NicknamePrefabBuilder
    {
        [MenuItem("OUTBREAK/🏷️ Tạo Prefab Đổi Biệt Danh (Modal_Nickname)", false, 21)]
        public static void BuildPrefabAndAttachToScene()
        {
            string prefabDir = "Assets/Prefabs/UI";
            if (!Directory.Exists(prefabDir))
            {
                Directory.CreateDirectory(prefabDir);
                AssetDatabase.Refresh();
            }

            string prefabPath = $"{prefabDir}/Modal_Nickname.prefab";

            // 1. Tải Font tiếng Việt chuẩn OUTBREAK
            TMP_FontAsset fontTitle = LoadFontAsset("Assets/Fonts/SVN-Avo_Bold_SDF.asset");
            TMP_FontAsset fontBody = LoadFontAsset("Assets/Fonts/SVN-Avo SDF.asset");
            if (fontTitle == null) fontTitle = TMP_Settings.defaultFontAsset;
            if (fontBody == null) fontBody = fontTitle;

            // 2. Tải toàn bộ Sprite UI gốc của dự án
            Sprite sprPanelGlass = LoadSprite("Assets/Resources/UI/spr_panel_glass_neon.png");
            Sprite sprSlotCyan   = LoadSprite("Assets/Resources/UI/spr_panel_slot_cyan.png");
            Sprite sprSlotSlate  = LoadSprite("Assets/Resources/UI/spr_panel_slot_slate.png");
            Sprite sprInputField = LoadSprite("Assets/Resources/UI/spr_input_field.png");

            // 3. Root Modal_Nickname
            GameObject root = new GameObject("Modal_Nickname", typeof(RectTransform));
            RectTransform rootRT = root.GetComponent<RectTransform>();
            rootRT.anchorMin = Vector2.zero;
            rootRT.anchorMax = Vector2.one;
            rootRT.offsetMin = Vector2.zero;
            rootRT.offsetMax = Vector2.zero;

            // 4. Dim Background (Chặn raycast, làm mờ khung nền)
            GameObject dim = new GameObject("Dim_Background", typeof(RectTransform), typeof(Image), typeof(Button));
            dim.transform.SetParent(root.transform, false);
            RectTransform dimRT = dim.GetComponent<RectTransform>();
            dimRT.anchorMin = Vector2.zero;
            dimRT.anchorMax = Vector2.one;
            dimRT.offsetMin = Vector2.zero;
            dimRT.offsetMax = Vector2.zero;
            Image dimImg = dim.GetComponent<Image>();
            dimImg.color = new Color(0.015f, 0.04f, 0.075f, 0.78f);
            dimImg.raycastTarget = true;

            // 5. Dialog_Card
            GameObject card = new GameObject("Dialog_Card", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            card.transform.SetParent(root.transform, false);
            RectTransform cardRT = card.GetComponent<RectTransform>();
            cardRT.anchorMin = new Vector2(0.5f, 0.5f);
            cardRT.anchorMax = new Vector2(0.5f, 0.5f);
            cardRT.pivot = new Vector2(0.5f, 0.5f);
            cardRT.anchoredPosition = Vector2.zero;
            cardRT.sizeDelta = new Vector2(490f, 340f);

            Image cardImg = card.GetComponent<Image>();
            cardImg.sprite = sprPanelGlass;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = Color.white;
            cardImg.raycastTarget = true;

            CanvasGroup cg = card.GetComponent<CanvasGroup>();
            cg.alpha = 1f;
            cg.interactable = true;
            cg.blocksRaycasts = true;

            // 5.1 Vạch phát quang mảnh trên nóc (Glow Top Line)
            GameObject topGlow = new GameObject("TopGlow", typeof(RectTransform), typeof(Image));
            topGlow.transform.SetParent(card.transform, false);
            RectTransform tgRT = topGlow.GetComponent<RectTransform>();
            tgRT.anchorMin = new Vector2(0.5f, 1f);
            tgRT.anchorMax = new Vector2(0.5f, 1f);
            tgRT.pivot = new Vector2(0.5f, 1f);
            tgRT.anchoredPosition = new Vector2(0f, -3f);
            tgRT.sizeDelta = new Vector2(220f, 2.5f);
            Image tgImg = topGlow.GetComponent<Image>();
            tgImg.sprite = sprSlotCyan;
            tgImg.color = new Color(0f, 0.95f, 1f, 0.9f);
            tgImg.raycastTarget = false;

            // 5.2 Tiêu đề Modal
            GameObject titleObj = new GameObject("Txt_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(card.transform, false);
            RectTransform titleRT = titleObj.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0.5f, 1f);
            titleRT.anchorMax = new Vector2(0.5f, 1f);
            titleRT.pivot = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0f, -24f);
            titleRT.sizeDelta = new Vector2(380f, 36f);
            TextMeshProUGUI titleTxt = titleObj.GetComponent<TextMeshProUGUI>();
            titleTxt.font = fontTitle;
            titleTxt.text = "THIẾT LẬP BIỆT DANH // IDENTITY";
            titleTxt.fontSize = 17f;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.color = new Color(0f, 0.95f, 1f, 1f);
            titleTxt.alignment = TextAlignmentOptions.Center;

            // 5.3 Nút Đóng X góc trên phải
            GameObject closeXObj = new GameObject("Btn_CloseX", typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIButtonHoverEffect));
            closeXObj.transform.SetParent(card.transform, false);
            RectTransform cxRT = closeXObj.GetComponent<RectTransform>();
            cxRT.anchorMin = new Vector2(1f, 1f);
            cxRT.anchorMax = new Vector2(1f, 1f);
            cxRT.pivot = new Vector2(1f, 1f);
            cxRT.anchoredPosition = new Vector2(-16f, -16f);
            cxRT.sizeDelta = new Vector2(34f, 34f);
            Image cxImg = closeXObj.GetComponent<Image>();
            cxImg.sprite = sprSlotSlate;
            cxImg.type = Image.Type.Sliced;
            cxImg.color = new Color(0.12f, 0.22f, 0.35f, 0.85f);

            GameObject xTextObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            xTextObj.transform.SetParent(closeXObj.transform, false);
            RectTransform xtRT = xTextObj.GetComponent<RectTransform>();
            xtRT.anchorMin = Vector2.zero;
            xtRT.anchorMax = Vector2.one;
            xtRT.sizeDelta = Vector2.zero;
            TextMeshProUGUI xtTxt = xTextObj.GetComponent<TextMeshProUGUI>();
            xtTxt.font = fontTitle;
            xtTxt.text = "X";
            xtTxt.fontSize = 15;
            xtTxt.fontStyle = FontStyles.Bold;
            xtTxt.color = new Color(0f, 0.92f, 1f, 0.95f);
            xtTxt.alignment = TextAlignmentOptions.Center;

            // Đường phân cách trên (Header Divider)
            GameObject divTop = new GameObject("Divider_Top", typeof(RectTransform), typeof(Image));
            divTop.transform.SetParent(card.transform, false);
            RectTransform dtRT = divTop.GetComponent<RectTransform>();
            dtRT.anchorMin = new Vector2(0.5f, 1f);
            dtRT.anchorMax = new Vector2(0.5f, 1f);
            dtRT.pivot = new Vector2(0.5f, 1f);
            dtRT.anchoredPosition = new Vector2(0f, -66f);
            dtRT.sizeDelta = new Vector2(430f, 1.5f);
            Image dtImg = divTop.GetComponent<Image>();
            dtImg.sprite = sprSlotCyan;
            dtImg.type = Image.Type.Sliced;
            dtImg.color = new Color(0f, 0.9f, 1f, 0.3f);
            dtImg.raycastTarget = false;

            // 5.4 Text hiển thị tên hiện tại
            GameObject curNameObj = new GameObject("Txt_CurrentName", typeof(RectTransform), typeof(TextMeshProUGUI));
            curNameObj.transform.SetParent(card.transform, false);
            RectTransform cnRT = curNameObj.GetComponent<RectTransform>();
            cnRT.anchorMin = new Vector2(0.5f, 1f);
            cnRT.anchorMax = new Vector2(0.5f, 1f);
            cnRT.pivot = new Vector2(0.5f, 1f);
            cnRT.anchoredPosition = new Vector2(0f, -80f);
            cnRT.sizeDelta = new Vector2(430f, 26f);
            TextMeshProUGUI cnTxt = curNameObj.GetComponent<TextMeshProUGUI>();
            cnTxt.font = fontBody;
            cnTxt.text = "Biệt danh hiện tại: <color=#00F5FF>Agent_001</color>";
            cnTxt.fontSize = 13.5f;
            cnTxt.color = new Color(0.75f, 0.88f, 0.96f, 1f);
            cnTxt.alignment = TextAlignmentOptions.Center;

            // 5.5 Input Field nhập biệt danh mới
            GameObject inputRoot = new GameObject("Input_Nickname", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            inputRoot.transform.SetParent(card.transform, false);
            RectTransform inRT = inputRoot.GetComponent<RectTransform>();
            inRT.anchorMin = new Vector2(0.5f, 1f);
            inRT.anchorMax = new Vector2(0.5f, 1f);
            inRT.pivot = new Vector2(0.5f, 1f);
            inRT.anchoredPosition = new Vector2(0f, -120f);
            inRT.sizeDelta = new Vector2(430f, 48f);

            Image inBg = inputRoot.GetComponent<Image>();
            inBg.sprite = sprInputField;
            inBg.type = Image.Type.Sliced;
            inBg.color = new Color(0.04f, 0.16f, 0.25f, 0.95f);

            TMP_InputField inputField = inputRoot.GetComponent<TMP_InputField>();
            inputField.characterLimit = 16;
            inputField.textComponent = null;

            // Text Area Viewport
            GameObject textArea = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
            textArea.transform.SetParent(inputRoot.transform, false);
            RectTransform taRT = textArea.GetComponent<RectTransform>();
            taRT.anchorMin = Vector2.zero;
            taRT.anchorMax = Vector2.one;
            taRT.offsetMin = new Vector2(16f, 4f);
            taRT.offsetMax = new Vector2(-16f, -4f);

            // Placeholder Text
            GameObject phObj = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI));
            phObj.transform.SetParent(textArea.transform, false);
            RectTransform phRT = phObj.GetComponent<RectTransform>();
            phRT.anchorMin = Vector2.zero;
            phRT.anchorMax = Vector2.one;
            phRT.sizeDelta = Vector2.zero;
            TextMeshProUGUI phTxt = phObj.GetComponent<TextMeshProUGUI>();
            phTxt.font = fontBody;
            phTxt.text = "Nhập biệt danh (2 - 16 ký tự)...";
            phTxt.fontSize = 15f;
            phTxt.fontStyle = FontStyles.Italic;
            phTxt.color = new Color(0.45f, 0.60f, 0.72f, 0.7f);
            phTxt.alignment = TextAlignmentOptions.MidlineLeft;

            // Main Input Text
            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(textArea.transform, false);
            RectTransform textRT = txtObj.GetComponent<RectTransform>();
            textRT.anchorMin = Vector2.zero;
            textRT.anchorMax = Vector2.one;
            textRT.sizeDelta = Vector2.zero;
            TextMeshProUGUI mainTxt = txtObj.GetComponent<TextMeshProUGUI>();
            mainTxt.font = fontTitle;
            mainTxt.fontSize = 16f;
            mainTxt.fontStyle = FontStyles.Bold;
            mainTxt.color = Color.white;
            mainTxt.alignment = TextAlignmentOptions.MidlineLeft;

            inputField.textViewport = taRT;
            inputField.textComponent = mainTxt;
            inputField.placeholder = phTxt;
            inputField.fontAsset = fontTitle;

            // 5.6 Text báo lỗi Feedback
            GameObject errObj = new GameObject("Txt_ErrorFeedback", typeof(RectTransform), typeof(TextMeshProUGUI));
            errObj.transform.SetParent(card.transform, false);
            RectTransform errRT = errObj.GetComponent<RectTransform>();
            errRT.anchorMin = new Vector2(0.5f, 1f);
            errRT.anchorMax = new Vector2(0.5f, 1f);
            errRT.pivot = new Vector2(0.5f, 1f);
            errRT.anchoredPosition = new Vector2(0f, -178f);
            errRT.sizeDelta = new Vector2(430f, 26f);
            TextMeshProUGUI errTxt = errObj.GetComponent<TextMeshProUGUI>();
            errTxt.font = fontBody;
            errTxt.text = "";
            errTxt.fontSize = 13f;
            errTxt.color = new Color(1f, 0.35f, 0.35f, 1f); // Đỏ Neon cảnh báo
            errTxt.alignment = TextAlignmentOptions.Center;
            errObj.SetActive(false);

            // Đường phân cách dưới (Bottom Divider)
            GameObject divBottom = new GameObject("Divider_Bottom", typeof(RectTransform), typeof(Image));
            divBottom.transform.SetParent(card.transform, false);
            RectTransform dbRT = divBottom.GetComponent<RectTransform>();
            dbRT.anchorMin = new Vector2(0.5f, 1f);
            dbRT.anchorMax = new Vector2(0.5f, 1f);
            dbRT.pivot = new Vector2(0.5f, 1f);
            dbRT.anchoredPosition = new Vector2(0f, -220f);
            dbRT.sizeDelta = new Vector2(430f, 1.5f);
            Image dbImg = divBottom.GetComponent<Image>();
            dbImg.sprite = sprSlotCyan;
            dbImg.type = Image.Type.Sliced;
            dbImg.color = new Color(0f, 0.9f, 1f, 0.22f);
            dbImg.raycastTarget = false;

            // 5.7 Nút Hành Động (HỦY BỎ & XÁC NHẬN)
            float btnY = -246f;
            Button btnCancel = CreateSciFiButton(card.transform, "Btn_Cancel", "HỦY BỎ",
                new Vector2(-108f, btnY), new Vector2(195f, 44f), sprSlotSlate,
                new Color(0.85f, 0.92f, 1f, 1f), new Color(0.12f, 0.22f, 0.35f, 0.85f), fontTitle);

            Button btnConfirm = CreateSciFiButton(card.transform, "Btn_Confirm", "XÁC NHẬN",
                new Vector2(108f, btnY), new Vector2(195f, 44f), sprSlotCyan,
                Color.white, Color.white, fontTitle);

            // 6. Gán Serialized Properties cho LobbyNicknameModal
            LobbyNicknameModal modal = root.AddComponent<LobbyNicknameModal>();
            SerializedObject so = new SerializedObject(modal);
            so.FindProperty("dimBackground").objectReferenceValue = dim;
            so.FindProperty("dialogCard").objectReferenceValue = cardRT;
            so.FindProperty("dialogCanvasGroup").objectReferenceValue = cg;
            so.FindProperty("inputNickname").objectReferenceValue = inputField;
            so.FindProperty("txtCurrentName").objectReferenceValue = cnTxt;
            so.FindProperty("txtErrorFeedback").objectReferenceValue = errTxt;
            so.FindProperty("btnConfirm").objectReferenceValue = btnConfirm;
            so.FindProperty("btnCancel").objectReferenceValue = btnCancel;
            so.FindProperty("btnCloseX").objectReferenceValue = closeXObj.GetComponent<Button>();
            so.ApplyModifiedProperties();

            // 7. Lưu thành Prefab Asset trên đĩa (cả Assets/Prefabs/UI và Assets/Resources/UI để auto-load)
            root.SetActive(false);
            GameObject prefabAsset = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            
            string resDir = "Assets/Resources/UI";
            if (!Directory.Exists(resDir)) Directory.CreateDirectory(resDir);
            PrefabUtility.SaveAsPrefabAsset(root, $"{resDir}/Modal_Nickname.prefab");
            
            Debug.Log($"<color=#00FFA3><b>[OUTBREAK] ĐÃ LƯU PREFAB ĐỔI BIỆT DANH:</b> {prefabPath} & {resDir}/Modal_Nickname.prefab</color>");

            // 8. Cắm trực tiếp vào Canvas của Scene hiện tại nếu có
            GameObject canvasObj = GameObject.Find("[NEW]_Canvas_Lobby") ?? GameObject.Find("Canvas");
            if (canvasObj != null)
            {
                Transform oldModal = canvasObj.transform.Find("Modal_Nickname");
                if (oldModal != null)
                {
                    Undo.DestroyObjectImmediate(oldModal.gameObject);
                }

                GameObject sceneInstance = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset, canvasObj.transform);
                sceneInstance.name = "Modal_Nickname";
                sceneInstance.SetActive(false); // Ẩn mặc định khi vào sảnh
                Undo.RegisterCreatedObjectUndo(sceneInstance, "Attach Modal_Nickname Prefab");

                // Gán tham chiếu cho LobbyCoordinator
                LobbyCoordinator coord = canvasObj.GetComponent<LobbyCoordinator>();
                if (coord != null)
                {
                    SerializedObject coordSO = new SerializedObject(coord);
                    var prop = coordSO.FindProperty("nicknameModal");
                    if (prop != null)
                    {
                        prop.objectReferenceValue = sceneInstance.GetComponent<LobbyNicknameModal>();
                        coordSO.ApplyModifiedProperties();
                    }
                }

                // Cài đặt icon cây bút trên UserProfile_Card nếu có
                Transform cardTr = canvasObj.transform.Find("Header_TopRight_Bar/UserProfile_Card")
                    ?? canvasObj.transform.Find("Header_TopBar/RightStatusGroup/UserProfile_Panel");
                if (cardTr != null)
                {
                    Transform pencilTr = cardTr.Find("Icon_Edit");
                    if (pencilTr == null)
                    {
                        GameObject pencilObj = new GameObject("Icon_Edit", typeof(RectTransform), typeof(Image));
                        pencilObj.transform.SetParent(cardTr, false);
                        pencilTr = pencilObj.transform;
                        Undo.RegisterCreatedObjectUndo(pencilObj, "Create Icon_Edit");
                    }

                    RectTransform prt = pencilTr.GetComponent<RectTransform>();
                    prt.anchorMin = new Vector2(0f, 0.5f);
                    prt.anchorMax = new Vector2(0f, 0.5f);
                    prt.pivot = new Vector2(0f, 0.5f);
                    prt.anchoredPosition = new Vector2(40f, 0f);
                    prt.sizeDelta = new Vector2(16f, 16f);

                    var pencilImg = pencilTr.GetComponent<Image>();
                    pencilImg.raycastTarget = false;
                    pencilImg.color = new Color(0f, 0.95f, 1f, 0.95f);

                    Sprite editSpr = Resources.Load<Sprite>("UI/spr_icon_edit");
                    if (editSpr != null)
                    {
                        pencilImg.sprite = editSpr;
                        pencilImg.preserveAspect = true;
                    }

                    Transform txtTr = cardTr.Find("Txt_Username") ?? cardTr.Find("Text");
                    if (txtTr != null)
                    {
                        RectTransform nameRT = txtTr.GetComponent<RectTransform>();
                        if (nameRT != null)
                        {
                            nameRT.anchoredPosition = new Vector2(62f, 0f);
                            nameRT.sizeDelta = new Vector2(-68f, 0f);
                        }
                    }
                }

                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
                Debug.Log("<color=#00FFA3><b>[OUTBREAK] Đã cắm Modal_Nickname Prefab và Icon Edit vào Canvas Lobby thành công!</b></color>");
            }

            Object.DestroyImmediate(root);
        }

        private static Button CreateSciFiButton(Transform parent, string name, string text, Vector2 pos, Vector2 size,
            Sprite bgSprite, Color textColor, Color tintColor, TMP_FontAsset font)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIButtonHoverEffect));
            btnObj.transform.SetParent(parent, false);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = btnObj.GetComponent<Image>();
            img.sprite = bgSprite;
            img.type = Image.Type.Sliced;
            img.color = tintColor;

            Button btn = btnObj.GetComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = cb;

            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform tr = txtObj.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.sizeDelta = Vector2.zero;
            TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 15;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = textColor;
            tmp.alignment = TextAlignmentOptions.Center;

            return btn;
        }

        private static TMP_FontAsset LoadFontAsset(string path)
        {
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        }

        private static Sprite LoadSprite(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
