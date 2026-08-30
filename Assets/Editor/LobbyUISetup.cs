using OUTBREAK.Game;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby.Editor
{
    public class LobbyUISetup : EditorWindow
    {
        [MenuItem("OUTBREAK/2. Setup Lobby & Loading Screen UI", false, 20)]
        public static void SetupLobby()
        {
            // 1. Ensure Canvas
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasObj = new GameObject("LobbyCanvas");
                canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvasObj.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                canvasObj.AddComponent<GraphicRaycaster>();
            }

            // 1.5 Ensure EventSystem
            UnityEngine.EventSystems.EventSystem evtSystem = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (evtSystem == null)
            {
                GameObject eventObj = new GameObject("EventSystem");
                eventObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
                eventObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            // 2. Create LobbyUIManager
            GameObject managerObj = GameObject.Find("LobbyUIManager");
            if (managerObj == null) managerObj = new GameObject("LobbyUIManager");
            LobbyUIManager uiManager = managerObj.GetComponent<LobbyUIManager>() ?? managerObj.AddComponent<LobbyUIManager>();

            // 3. Create Menu Panel
            GameObject menuPanel = GameObject.Find("MenuPanel");
            if (menuPanel != null) Object.DestroyImmediate(menuPanel);
            menuPanel = new GameObject("MenuPanel");
            menuPanel.transform.SetParent(canvas.transform, false);
            RectTransform menuRect = menuPanel.AddComponent<RectTransform>();
            menuRect.anchorMin = new Vector2(0.5f, 0.5f);
            menuRect.anchorMax = new Vector2(0.5f, 0.5f);
            menuRect.sizeDelta = new Vector2(420, 320);

            Image menuBg = menuPanel.AddComponent<Image>();
            menuBg.color = new Color(0.08f, 0.1f, 0.14f, 0.9f);

            // Menu Title
            CreateText(menuPanel.transform, "TxtTitle", "OUTBREAK LOBBY", new Vector2(0, 110), new Vector2(380, 40), 22, Color.cyan);

            // Create Room Button
            Button btnCreate = CreateButton(menuPanel.transform, "BtnCreateRoom", "Tạo Phòng Mới", new Vector2(0, 40), new Vector2(220, 45), new Color(0.15f, 0.55f, 0.3f));

            // Input Code
            GameObject inputObj = new GameObject("InputRoomCode");
            inputObj.transform.SetParent(menuPanel.transform, false);
            RectTransform inputRect = inputObj.AddComponent<RectTransform>();
            inputRect.anchoredPosition = new Vector2(0, -25);
            inputRect.sizeDelta = new Vector2(220, 40);
            Image inputBg = inputObj.AddComponent<Image>();
            inputBg.color = new Color(0.2f, 0.25f, 0.32f);
            TMP_InputField inputField = inputObj.AddComponent<TMP_InputField>();
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(inputObj.transform, false);
            TextMeshProUGUI inputText = textObj.AddComponent<TextMeshProUGUI>();
            inputText.color = Color.white;
            inputText.alignment = TextAlignmentOptions.Center;
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;
            inputField.textComponent = inputText;

            // Join Room Button
            Button btnJoin = CreateButton(menuPanel.transform, "BtnJoinRoom", "Vào Phòng", new Vector2(0, -80), new Vector2(220, 40), new Color(0.2f, 0.45f, 0.7f));

            // Status Text (center bottom of Menu Panel)
            GameObject statusObj = new GameObject("TxtStatusMessage");
            statusObj.transform.SetParent(menuPanel.transform, false);
            RectTransform statusRect = statusObj.AddComponent<RectTransform>();
            statusRect.anchoredPosition = new Vector2(0, -135);
            statusRect.sizeDelta = new Vector2(380, 30);
            TextMeshProUGUI statusTxt = statusObj.AddComponent<TextMeshProUGUI>();
            statusTxt.fontSize = 13;
            statusTxt.alignment = TextAlignmentOptions.Center;
            statusTxt.color = Color.red;

            // 4. Create Room Panel
            GameObject roomPanel = GameObject.Find("RoomPanel");
            if (roomPanel != null) Object.DestroyImmediate(roomPanel);
            roomPanel = new GameObject("RoomPanel");
            roomPanel.transform.SetParent(canvas.transform, false);
            RectTransform roomRect = roomPanel.AddComponent<RectTransform>();
            roomRect.anchorMin = Vector2.zero;
            roomRect.anchorMax = Vector2.one;
            roomRect.sizeDelta = Vector2.zero;
            roomPanel.SetActive(false);

            // Room Code Header
            GameObject codeTextObj = new GameObject("TxtRoomCode");
            codeTextObj.transform.SetParent(roomPanel.transform, false);
            RectTransform codeRect = codeTextObj.AddComponent<RectTransform>();
            codeRect.anchorMin = new Vector2(0.5f, 1);
            codeRect.anchorMax = new Vector2(0.5f, 1);
            codeRect.anchoredPosition = new Vector2(0, -40);
            codeRect.sizeDelta = new Vector2(350, 45);
            TextMeshProUGUI codeText = codeTextObj.AddComponent<TextMeshProUGUI>();
            codeText.text = "Mã Phòng: ******";
            codeText.fontSize = 26;
            codeText.alignment = TextAlignmentOptions.Center;
            codeText.color = Color.yellow;

            // Copy & Toggle Buttons
            Button btnCopy = CreateButton(roomPanel.transform, "BtnCopy", "Copy Code", new Vector2(-80, -90), new Vector2(120, 35), new Color(0.25f, 0.3f, 0.4f));
            Button btnToggle = CreateButton(roomPanel.transform, "BtnToggle", "Ẩn / Hiện", new Vector2(80, -90), new Vector2(120, 35), new Color(0.25f, 0.3f, 0.4f));

            // Disconnect Button (top-left)
            Button btnDisconnect = CreateButton(roomPanel.transform, "BtnDisconnect", "Thoát Phòng", new Vector2(0, 0), new Vector2(130, 40), new Color(0.8f, 0.2f, 0.2f));
            RectTransform discRect = btnDisconnect.GetComponent<RectTransform>();
            discRect.anchorMin = new Vector2(0, 1);
            discRect.anchorMax = new Vector2(0, 1);
            discRect.pivot = new Vector2(0, 1);
            discRect.anchoredPosition = new Vector2(25, -25);

            // Map Selection UI Card (bottom-left of Room Panel)
            MapSelectionUI mapUI = CreateMapSelectionCard(roomPanel.transform);

            // Start Game Button (bottom-right)
            Button btnStart = CreateButton(roomPanel.transform, "BtnStartGame", "BẮT ĐẦU TRẬN", new Vector2(0, 0), new Vector2(180, 50), new Color(0.15f, 0.7f, 0.35f));
            RectTransform startRect = btnStart.GetComponent<RectTransform>();
            startRect.anchorMin = new Vector2(1, 0);
            startRect.anchorMax = new Vector2(1, 0);
            startRect.pivot = new Vector2(1, 0);
            startRect.anchoredPosition = new Vector2(-40, 40);

            // 5. Create Loading Screen Overlay
            CreateLoadingScreen(canvas.transform);

            // 6. Setup references
            SerializedObject so = new SerializedObject(uiManager);
            so.Update();
            so.FindProperty("menuPanel").objectReferenceValue = menuPanel;
            so.FindProperty("roomPanel").objectReferenceValue = roomPanel;
            so.FindProperty("btnCreateRoom").objectReferenceValue = btnCreate;
            so.FindProperty("inputRoomCode").objectReferenceValue = inputField;
            so.FindProperty("btnJoinRoom").objectReferenceValue = btnJoin;
            so.FindProperty("txtRoomCode").objectReferenceValue = codeText;
            so.FindProperty("btnCopyCode").objectReferenceValue = btnCopy;
            so.FindProperty("btnToggleCodeVisibility").objectReferenceValue = btnToggle;
            so.FindProperty("btnStartGame").objectReferenceValue = btnStart;
            so.FindProperty("btnDisconnect").objectReferenceValue = btnDisconnect;
            so.FindProperty("txtStatusMessage").objectReferenceValue = statusTxt;
            so.FindProperty("mapSelectionUI").objectReferenceValue = mapUI;
            so.ApplyModifiedProperties();

            Selection.activeGameObject = managerObj;
            EditorGUIUtility.PingObject(managerObj);
            Debug.Log("<color=#50E3C2>[OUTBREAK] Setup Lobby & Loading Screen UI thành công!</color>");
        }

        private static MapSelectionUI CreateMapSelectionCard(Transform parent)
        {
            GameObject cardObj = new GameObject("MapSelectionCard");
            cardObj.transform.SetParent(parent, false);
            RectTransform cardRect = cardObj.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0, 0);
            cardRect.anchorMax = new Vector2(0, 0);
            cardRect.pivot = new Vector2(0, 0);
            cardRect.anchoredPosition = new Vector2(40, 40);
            cardRect.sizeDelta = new Vector2(340, 180);

            Image cardBg = cardObj.AddComponent<Image>();
            cardBg.color = new Color(0.08f, 0.12f, 0.18f, 0.95f);

            MapSelectionUI mapUI = cardObj.AddComponent<MapSelectionUI>();

            // Header Banner / Preview
            GameObject previewObj = new GameObject("ImgPreview");
            previewObj.transform.SetParent(cardObj.transform, false);
            RectTransform prevRect = previewObj.AddComponent<RectTransform>();
            prevRect.anchorMin = new Vector2(0, 0.55f);
            prevRect.anchorMax = new Vector2(1, 1);
            prevRect.sizeDelta = Vector2.zero;
            Image prevImg = previewObj.AddComponent<Image>();
            prevImg.color = new Color(0.15f, 0.4f, 0.7f);

            // Map Name Text
            TextMeshProUGUI nameTxt = CreateText(cardObj.transform, "TxtMapName", "Map 1: Khu Vực Thử Nghiệm", new Vector2(0, 65), new Vector2(320, 30), 16, Color.white);
            nameTxt.fontStyle = FontStyles.Bold;

            // Map Desc Text
            TextMeshProUGUI descTxt = CreateText(cardObj.transform, "TxtMapDesc", "Khu vực rộng lớn với các điểm tập kết DCA, Infected và Survivor.", new Vector2(0, -20), new Vector2(320, 55), 12, new Color(0.8f, 0.85f, 0.9f));
            descTxt.alignment = TextAlignmentOptions.TopLeft;

            // Host Controls (Prev/Next Buttons)
            GameObject hostControls = new GameObject("HostControls");
            hostControls.transform.SetParent(cardObj.transform, false);
            RectTransform hostRect = hostControls.AddComponent<RectTransform>();
            hostRect.anchorMin = Vector2.zero; hostRect.anchorMax = Vector2.one;
            hostRect.sizeDelta = Vector2.zero;

            Button btnPrev = CreateButton(hostControls.transform, "BtnPrev", "◀", new Vector2(-135, 65), new Vector2(35, 35), new Color(0.15f, 0.2f, 0.3f));
            Button btnNext = CreateButton(hostControls.transform, "BtnNext", "▶", new Vector2(135, 65), new Vector2(35, 35), new Color(0.15f, 0.2f, 0.3f));

            // Link references
            SerializedObject so = new SerializedObject(mapUI);
            so.Update();
            so.FindProperty("txtMapName").objectReferenceValue = nameTxt;
            so.FindProperty("txtMapDescription").objectReferenceValue = descTxt;
            so.FindProperty("imgMapPreview").objectReferenceValue = prevImg;
            so.FindProperty("btnPrevMap").objectReferenceValue = btnPrev;
            so.FindProperty("btnNextMap").objectReferenceValue = btnNext;
            so.FindProperty("hostControls").objectReferenceValue = hostControls;
            so.ApplyModifiedProperties();

            return mapUI;
        }

        private static void CreateLoadingScreen(Transform canvasTransform)
        {
            GameObject loadObj = GameObject.Find("LoadingScreen");
            if (loadObj != null) Object.DestroyImmediate(loadObj);

            loadObj = new GameObject("LoadingScreen");
            loadObj.transform.SetParent(canvasTransform, false);
            RectTransform rect = loadObj.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;

            Image bg = loadObj.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.05f, 0.08f, 1f);

            CanvasGroup cg = loadObj.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            loadObj.SetActive(true);

            LoadingScreenManager manager = loadObj.AddComponent<LoadingScreenManager>();

            // Title
            TextMeshProUGUI titleTxt = CreateText(loadObj.transform, "TxtTitle", "Đang Vào Trận Đấu...", new Vector2(0, 60), new Vector2(600, 45), 28, Color.white);
            titleTxt.fontStyle = FontStyles.Bold;

            // Description
            TextMeshProUGUI descTxt = CreateText(loadObj.transform, "TxtDesc", "Chuẩn bị khu vực và đồng bộ Role...", new Vector2(0, 15), new Vector2(600, 30), 16, Color.gray);

            // Spinner Icon
            GameObject spinnerObj = new GameObject("SpinnerIcon");
            spinnerObj.transform.SetParent(loadObj.transform, false);
            RectTransform spinRect = spinnerObj.AddComponent<RectTransform>();
            spinRect.anchoredPosition = new Vector2(0, -60);
            spinRect.sizeDelta = new Vector2(50, 50);
            Image spinImg = spinnerObj.AddComponent<Image>();
            spinImg.color = Color.cyan;

            // Tip Text
            TextMeshProUGUI tipTxt = CreateText(loadObj.transform, "TxtTip", "Mẹo: Hãy chú ý lắng nghe tiếng bước chân!", new Vector2(0, -180), new Vector2(700, 40), 14, new Color(0.7f, 0.85f, 1f));

            // Link references
            SerializedObject so = new SerializedObject(manager);
            so.Update();
            so.FindProperty("canvasGroup").objectReferenceValue = cg;
            so.FindProperty("txtMapTitle").objectReferenceValue = titleTxt;
            so.FindProperty("txtMapDescription").objectReferenceValue = descTxt;
            so.FindProperty("txtTip").objectReferenceValue = tipTxt;
            so.FindProperty("spinnerIcon").objectReferenceValue = spinnerObj.transform;
            so.ApplyModifiedProperties();
        }

        private static Button CreateButton(Transform parent, string name, string text, Vector2 pos, Vector2 size, Color color)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            RectTransform rect = btnObj.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            Image img = btnObj.AddComponent<Image>();
            img.color = color;
            Button btn = btnObj.AddComponent<Button>();

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform txtRect = txtObj.AddComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero; txtRect.anchorMax = Vector2.one;
            txtRect.sizeDelta = Vector2.zero;
            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.fontSize = 15;

            return btn;
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string text, Vector2 pos, Vector2 size, float fontSize, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = fontSize;
            tmp.color = color;
            return tmp;
        }
    }
}
