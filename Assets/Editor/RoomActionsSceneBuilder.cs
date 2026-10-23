using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.Lobby;

namespace OUTBREAK.Editor
{
    public static class RoomActionsSceneBuilder
    {
        [MenuItem("OUTBREAK/⚡ Setup Panel_RoomActions in Trieu_Lobby_V2", false, 30)]
        public static void SetupRoomActionsInScene()
        {
            string scenePath = "Assets/Scenes/Dat 1/V2/Trieu_Lobby_V2.unity";
            if (!File.Exists(scenePath))
            {
                Debug.LogError($"[RoomActionsSceneBuilder] Không tìm thấy Scene tại: {scenePath}");
                return;
            }

            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[RoomActionsSceneBuilder] Không thể mở Scene: {scenePath}");
                return;
            }

            // Tìm Canvas_Lobby
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("[RoomActionsSceneBuilder] Không tìm thấy Canvas trong Scene!");
                return;
            }

            LobbyCoordinator coord = canvas.GetComponent<LobbyCoordinator>() ?? Object.FindFirstObjectByType<LobbyCoordinator>();
            if (coord == null)
            {
                Debug.LogError("[RoomActionsSceneBuilder] Không tìm thấy LobbyCoordinator!");
                return;
            }

            // Tải font dự án nếu có
            TMP_FontAsset fontBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/SVN-Avo_Bold_SDF.asset");
            if (fontBold == null) fontBold = TMP_Settings.defaultFontAsset;

            Transform canvasTr = canvas.transform;
            Transform existingPanel = canvasTr.Find("Panel_RoomActions");
            if (existingPanel != null)
            {
                Object.DestroyImmediate(existingPanel.gameObject);
            }

            // 1. Tạo Panel_RoomActions
            GameObject panelObj = new GameObject("Panel_RoomActions", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelObj.transform.SetParent(canvasTr, false);
            panelObj.transform.SetSiblingIndex(2); // Đặt ngay sau Dark_Overlay và Header_TopBar
            panelObj.SetActive(true);

            RectTransform panelRT = panelObj.GetComponent<RectTransform>();
            panelRT.anchorMin = new Vector2(0f, 1f);
            panelRT.anchorMax = new Vector2(0f, 1f);
            panelRT.pivot = new Vector2(0f, 1f);
            panelRT.anchoredPosition = new Vector2(60f, -95f);
            panelRT.sizeDelta = new Vector2(360f, 42f);

            Image panelBg = panelObj.GetComponent<Image>();
            panelBg.color = new Color(0.027f, 0.082f, 0.125f, 0.90f);

            LobbyRoomActionsModule actionsModule = panelObj.AddComponent<LobbyRoomActionsModule>();

            // 2. Nút Tạo Phòng (Btn_CreateRoom)
            GameObject btnCreateObj = new GameObject("Btn_CreateRoom", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnCreateObj.transform.SetParent(panelObj.transform, false);
            RectTransform createRT = btnCreateObj.GetComponent<RectTransform>();
            createRT.anchorMin = new Vector2(0f, 0.5f);
            createRT.anchorMax = new Vector2(0f, 0.5f);
            createRT.pivot = new Vector2(0f, 0.5f);
            createRT.anchoredPosition = new Vector2(6f, 0f);
            createRT.sizeDelta = new Vector2(105f, 30f);

            Image createImg = btnCreateObj.GetComponent<Image>();
            createImg.color = new Color(0.12f, 0.72f, 0.48f, 0.95f);
            Button btnCreate = btnCreateObj.GetComponent<Button>();

            GameObject createTxtObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            createTxtObj.transform.SetParent(btnCreateObj.transform, false);
            RectTransform createTxtRT = createTxtObj.GetComponent<RectTransform>();
            createTxtRT.anchorMin = Vector2.zero;
            createTxtRT.anchorMax = Vector2.one;
            createTxtRT.sizeDelta = Vector2.zero;
            var createTmp = createTxtObj.GetComponent<TextMeshProUGUI>();
            if (fontBold != null) createTmp.font = fontBold;
            createTmp.text = "TẠO PHÒNG";
            createTmp.fontSize = 12f;
            createTmp.fontStyle = FontStyles.Bold;
            createTmp.color = Color.white;
            createTmp.alignment = TextAlignmentOptions.Center;

            // 3. Input Join Code (Input_JoinCode)
            GameObject inputObj = new GameObject("Input_JoinCode", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(TMP_InputField));
            inputObj.transform.SetParent(panelObj.transform, false);
            RectTransform inputRT = inputObj.GetComponent<RectTransform>();
            inputRT.anchorMin = new Vector2(0f, 0.5f);
            inputRT.anchorMax = new Vector2(0f, 0.5f);
            inputRT.pivot = new Vector2(0f, 0.5f);
            inputRT.anchoredPosition = new Vector2(118f, 0f);
            inputRT.sizeDelta = new Vector2(178f, 30f);

            Image inputBg = inputObj.GetComponent<Image>();
            inputBg.color = new Color(0f, 0f, 0f, 0.45f);
            TMP_InputField inputField = inputObj.GetComponent<TMP_InputField>();
            inputField.characterLimit = 8;

            // Text con của InputField
            GameObject inputTxtObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            inputTxtObj.transform.SetParent(inputObj.transform, false);
            RectTransform inputTxtRT = inputTxtObj.GetComponent<RectTransform>();
            inputTxtRT.anchorMin = Vector2.zero;
            inputTxtRT.anchorMax = Vector2.one;
            inputTxtRT.offsetMin = new Vector2(5f, 0f);
            inputTxtRT.offsetMax = new Vector2(-5f, 0f);
            var inputTmp = inputTxtObj.GetComponent<TextMeshProUGUI>();
            if (fontBold != null) inputTmp.font = fontBold;
            inputTmp.fontSize = 13f;
            inputTmp.fontStyle = FontStyles.Bold;
            inputTmp.color = new Color(0f, 0.9f, 1f, 1f);
            inputTmp.alignment = TextAlignmentOptions.Center;
            inputField.textComponent = inputTmp;

            // Placeholder con của InputField
            GameObject phObj = new GameObject("Placeholder", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            phObj.transform.SetParent(inputObj.transform, false);
            RectTransform phRT = phObj.GetComponent<RectTransform>();
            phRT.anchorMin = Vector2.zero;
            phRT.anchorMax = Vector2.one;
            phRT.offsetMin = new Vector2(5f, 0f);
            phRT.offsetMax = new Vector2(-5f, 0f);
            var phTmp = phObj.GetComponent<TextMeshProUGUI>();
            if (fontBold != null) phTmp.font = fontBold;
            phTmp.text = "NHẬP MÃ...";
            phTmp.fontSize = 11.5f;
            phTmp.color = new Color(0.5f, 0.7f, 0.8f, 0.6f);
            phTmp.alignment = TextAlignmentOptions.Center;
            inputField.placeholder = phTmp;

            // 4. Nút Vào Phòng (Btn_JoinRoom)
            GameObject btnJoinObj = new GameObject("Btn_JoinRoom", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnJoinObj.transform.SetParent(panelObj.transform, false);
            RectTransform joinRT = btnJoinObj.GetComponent<RectTransform>();
            joinRT.anchorMin = new Vector2(1f, 0.5f);
            joinRT.anchorMax = new Vector2(1f, 0.5f);
            joinRT.pivot = new Vector2(1f, 0.5f);
            joinRT.anchoredPosition = new Vector2(-6f, 0f);
            joinRT.sizeDelta = new Vector2(50f, 30f);

            Image joinImg = btnJoinObj.GetComponent<Image>();
            joinImg.color = new Color(0f, 0.72f, 0.85f, 0.95f);
            Button btnJoin = btnJoinObj.GetComponent<Button>();

            GameObject joinTxtObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            joinTxtObj.transform.SetParent(btnJoinObj.transform, false);
            RectTransform joinTxtRT = joinTxtObj.GetComponent<RectTransform>();
            joinTxtRT.anchorMin = Vector2.zero;
            joinTxtRT.anchorMax = Vector2.one;
            joinTxtRT.sizeDelta = Vector2.zero;
            var joinTmp = joinTxtObj.GetComponent<TextMeshProUGUI>();
            if (fontBold != null) joinTmp.font = fontBold;
            joinTmp.text = "VÀO";
            joinTmp.fontSize = 12f;
            joinTmp.fontStyle = FontStyles.Bold;
            joinTmp.color = Color.white;
            joinTmp.alignment = TextAlignmentOptions.Center;

            // 5. Nối trường cho LobbyRoomActionsModule
            SerializedObject moduleSO = new SerializedObject(actionsModule);
            moduleSO.FindProperty("btnCreateRoom").objectReferenceValue = btnCreate;
            moduleSO.FindProperty("inputJoinCode").objectReferenceValue = inputField;
            moduleSO.FindProperty("btnJoinRoom").objectReferenceValue = btnJoin;
            moduleSO.ApplyModifiedProperties();

            // 6. Nối trường cho LobbyCoordinator
            SerializedObject coordSO = new SerializedObject(coord);
            coordSO.FindProperty("panelRoomActions").objectReferenceValue = panelObj;
            coordSO.FindProperty("roomActionsModule").objectReferenceValue = actionsModule;
            coordSO.ApplyModifiedProperties();

            // 7. Đồng bộ NetWorkManager trong scene
            NetWorkManager net = Object.FindFirstObjectByType<NetWorkManager>();
            if (net != null)
            {
                SerializedObject netSO = new SerializedObject(net);
                var prop = netSO.FindProperty("lobbySceneName");
                if (prop != null)
                {
                    prop.stringValue = "Trieu_Lobby_V2";
                    netSO.ApplyModifiedProperties();
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("<color=#00FFA3><b>[RoomActionsSceneBuilder] Đã cắm Panel_RoomActions chuẩn vào Trieu_Lobby_V2 thành công 100%!</b></color>");
        }
    }
}
