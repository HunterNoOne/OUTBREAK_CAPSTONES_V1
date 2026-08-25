using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OUTBREAK.Lobby.Editor
{
    public class LobbyUISetup : EditorWindow
    {
        [MenuItem("OUTBREAK/Setup Lobby UI", false, 20)]
        public static void SetupLobby()
        {
            // 1. Ensure Canvas
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasObj = new GameObject("LobbyCanvas");
                canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvasObj.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                canvasObj.AddComponent<GraphicRaycaster>();
            }

            // 1.5 Ensure EventSystem
            UnityEngine.EventSystems.EventSystem evtSystem = FindObjectOfType<UnityEngine.EventSystems.EventSystem>();
            if (evtSystem == null)
            {
                GameObject eventObj = new GameObject("EventSystem");
                eventObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
                eventObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            // 2. Create LobbyUIManager
            GameObject managerObj = new GameObject("LobbyUIManager");
            LobbyUIManager uiManager = managerObj.AddComponent<LobbyUIManager>();

            // 3. Create Menu Panel
            GameObject menuPanel = new GameObject("MenuPanel");
            menuPanel.transform.SetParent(canvas.transform, false);
            RectTransform menuRect = menuPanel.AddComponent<RectTransform>();
            menuRect.anchorMin = new Vector2(0.5f, 0.5f);
            menuRect.anchorMax = new Vector2(0.5f, 0.5f);
            menuRect.sizeDelta = new Vector2(400, 300);
            
            Image menuBg = menuPanel.AddComponent<Image>();
            menuBg.color = new Color(0, 0, 0, 0.8f);

            // Create Room Button
            Button btnCreate = CreateButton(menuPanel.transform, "BtnCreateRoom", "Tạo Phòng Mới", new Vector2(0, 50));
            
            // Input Code
            GameObject inputObj = new GameObject("InputRoomCode");
            inputObj.transform.SetParent(menuPanel.transform, false);
            RectTransform inputRect = inputObj.AddComponent<RectTransform>();
            inputRect.anchoredPosition = new Vector2(0, -20);
            inputRect.sizeDelta = new Vector2(200, 40);
            Image inputBg = inputObj.AddComponent<Image>();
            inputBg.color = Color.white;
            TMP_InputField inputField = inputObj.AddComponent<TMP_InputField>();
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(inputObj.transform, false);
            TextMeshProUGUI inputText = textObj.AddComponent<TextMeshProUGUI>();
            inputText.color = Color.black;
            inputText.alignment = TextAlignmentOptions.Center;
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;
            inputField.textComponent = inputText;

            // Join Room Button
            Button btnJoin = CreateButton(menuPanel.transform, "BtnJoinRoom", "Vào Phòng", new Vector2(0, -80));

            // 4. Create Room Panel
            GameObject roomPanel = new GameObject("RoomPanel");
            roomPanel.transform.SetParent(canvas.transform, false);
            RectTransform roomRect = roomPanel.AddComponent<RectTransform>();
            roomRect.anchorMin = Vector2.zero;
            roomRect.anchorMax = Vector2.one;
            roomRect.sizeDelta = Vector2.zero;
            roomPanel.SetActive(false);

            // Room Code Text
            GameObject codeTextObj = new GameObject("TxtRoomCode");
            codeTextObj.transform.SetParent(roomPanel.transform, false);
            RectTransform codeRect = codeTextObj.AddComponent<RectTransform>();
            codeRect.anchorMin = new Vector2(0.5f, 1);
            codeRect.anchorMax = new Vector2(0.5f, 1);
            codeRect.anchoredPosition = new Vector2(0, -50);
            codeRect.sizeDelta = new Vector2(300, 50);
            TextMeshProUGUI codeText = codeTextObj.AddComponent<TextMeshProUGUI>();
            codeText.text = "Mã Phòng: ******";
            codeText.fontSize = 24;
            codeText.alignment = TextAlignmentOptions.Center;

            // Copy Button
            Button btnCopy = CreateButton(roomPanel.transform, "BtnCopy", "Copy Code", new Vector2(-80, -100));
            // Toggle Button
            Button btnToggle = CreateButton(roomPanel.transform, "BtnToggle", "Ẩn/Hiện", new Vector2(80, -100));

            // Disconnect Button (top-left of Room Panel, red)
            Button btnDisconnect = CreateButton(roomPanel.transform, "BtnDisconnect", "Thoát Phòng", new Vector2(0, 0));
            RectTransform discRect = btnDisconnect.GetComponent<RectTransform>();
            discRect.anchorMin = new Vector2(0, 1);
            discRect.anchorMax = new Vector2(0, 1);
            discRect.pivot = new Vector2(0, 1);
            discRect.anchoredPosition = new Vector2(20, -20);
            discRect.sizeDelta = new Vector2(130, 40);
            btnDisconnect.GetComponent<Image>().color = new Color(0.8f, 0.15f, 0.15f); // Red

            // Start Game Button (bottom-right)
            Button btnStart = CreateButton(roomPanel.transform, "BtnStartGame", "Bắt Đầu Game", new Vector2(0, 50));
            RectTransform startRect = btnStart.GetComponent<RectTransform>();
            startRect.anchorMin = new Vector2(1, 0);
            startRect.anchorMax = new Vector2(1, 0);
            startRect.pivot = new Vector2(1, 0);
            startRect.anchoredPosition = new Vector2(-50, 50);

            // Status Text (center bottom of Menu Panel)
            GameObject statusObj = new GameObject("TxtStatusMessage");
            statusObj.transform.SetParent(menuPanel.transform, false);
            RectTransform statusRect = statusObj.AddComponent<RectTransform>();
            statusRect.anchoredPosition = new Vector2(0, -140);
            statusRect.sizeDelta = new Vector2(360, 40);
            TextMeshProUGUI statusTxt = statusObj.AddComponent<TextMeshProUGUI>();
            statusTxt.fontSize = 14;
            statusTxt.alignment = TextAlignmentOptions.Center;
            statusTxt.color = Color.red;

            // 5. Setup references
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
            so.ApplyModifiedProperties();

            // Create 3D Spawn Points in Scene
            GameObject spawnPoints = new GameObject("Lobby_SpawnPoints");
            CreateSpawnPoint(spawnPoints.transform, "Spawn_0", new Vector3(-2, 0, 0));
            CreateSpawnPoint(spawnPoints.transform, "Spawn_1", new Vector3(0, 0, 0));
            CreateSpawnPoint(spawnPoints.transform, "Spawn_2", new Vector3(2, 0, 0));
            CreateSpawnPoint(spawnPoints.transform, "Spawn_3", new Vector3(4, 0, 0));

            Selection.activeGameObject = managerObj;
            EditorGUIUtility.PingObject(managerObj);
            Debug.Log("[OUTBREAK] Setup Lobby UI thành công!");
        }

        private static Button CreateButton(Transform parent, string name, string text, Vector2 pos)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            RectTransform rect = btnObj.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(150, 40);
            Image img = btnObj.AddComponent<Image>();
            img.color = new Color(0.2f, 0.6f, 0.2f);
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
            
            return btn;
        }

        private static void CreateSpawnPoint(Transform parent, string name, Vector3 pos)
        {
            GameObject sp = new GameObject(name);
            sp.transform.SetParent(parent);
            sp.transform.position = pos;
        }
    }
}
