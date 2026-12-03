using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    public class LobbyUIManager : MonoBehaviour
    {
        private static readonly string[] FallbackScenePaths =
        {
            "Assets/Scenes/Dat 1/V3/Map_bio_1_V3.unity",
            "Assets/Scenes/Trieu/V3/Map_bio_1_V3.unity",
            "Assets/Scenes/Dat/Dat01/Map_bio_1_V2.unity",
            "Assets/Scenes/Phuc/Phuc01/Map_bio_1_V2.unity",
            "Assets/Scenes/Phuc/Map_bio_1_V2.unity",
            "Assets/Scenes/Phuc/Map_bio_1.unity",
            "Assets/Scenes/Dat 1/V3/Map_bio_1_V2.unity",
            "Assets/Scenes/Dat 1/V3/Map_bio_1.unity",
            "Assets/Scenes/Trieu/V3/Map_bio_1.unity",
            "Assets/Scenes/Trieu/V2/Map_bio_1.unity",
            "Assets/Scenes/Trieu/Map1_MedicalFacility.unity",
            "Assets/Scenes/Map1_MedicalFacility.unity",
            "Assets/Scenes/Trieu/Map2_BioResearch.unity"
        };

        private static readonly string[] FallbackSceneKeywords =
        {
            "Map_bio", "Map bio", "Map1", "Medical", "GameScene", "BioResearch"
        };

        [Header("References")]
        [SerializeField] private NetWorkManager networkManager;
        [SerializeField] private MapSelectionUI mapSelectionUI;

        [Header("Panels")]
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private GameObject roomPanel;

        [Header("Menu UI")]
        [SerializeField] private Button btnCreateRoom;
        [SerializeField] private TMP_InputField inputRoomCode;
        [SerializeField] private Button btnJoinRoom;

        [Header("Room UI")]
        [SerializeField] private TextMeshProUGUI txtRoomCode;
        [SerializeField] private Button btnCopyCode;
        [SerializeField] private Button btnToggleCodeVisibility;
        [SerializeField] private Button btnStartGame;
        [SerializeField] private Button btnDisconnect;
        [SerializeField] private TextMeshProUGUI txtStatusMessage;

        private string currentRoomCode;
        private bool isCodeVisible = true;

        public string CurrentRoomCode => currentRoomCode;
        public TMP_InputField InputRoomCode => inputRoomCode;

        public static bool ReturnedFromGame = false;
        public static string LastRoomCode = null;

        private void Awake()
        {
            if (IsCanvasObject(roomPanel)) roomPanel = null;
            if (IsCanvasObject(menuPanel)) menuPanel = null;
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            networkManager = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (networkManager != null)
            {
                networkManager.OnJoinFailed += ShowError;
                networkManager.OnHostFailed += ShowError;
                networkManager.OnRoomCreated += OnRoomCreatedHandler;
                networkManager.OnRoomJoined += OnRoomJoinedHandler;
                networkManager.OnDisconnectedFromRoom += OnDisconnected;
            }

            btnCreateRoom?.onClick.AddListener(OnCreateRoomClicked);
            btnJoinRoom?.onClick.AddListener(OnJoinRoomClicked);
            btnCopyCode?.onClick.AddListener(OnCopyCodeClicked);
            btnToggleCodeVisibility?.onClick.AddListener(OnToggleVisibilityClicked);
            if (ShouldControlStartButton())
                btnStartGame.onClick.AddListener(OnStartGameClicked);
            btnDisconnect?.onClick.AddListener(OnDisconnectClicked);

            if (networkManager != null && networkManager.runner != null && networkManager.runner.IsRunning)
            {
                string code = networkManager.runner.SessionInfo.IsValid ? networkManager.runner.SessionInfo.Name : currentRoomCode;
                ShowRoomPanel(code);
            }
            else
            {
                ShowMenuPanel();
            }
        }

        private void OnDestroy()
        {
            if (networkManager == null) return;

            networkManager.OnJoinFailed -= ShowError;
            networkManager.OnHostFailed -= ShowError;
            networkManager.OnRoomCreated -= OnRoomCreatedHandler;
            networkManager.OnRoomJoined -= OnRoomJoinedHandler;
            networkManager.OnDisconnectedFromRoom -= OnDisconnected;
        }

        private void Update()
        {
            bool inRoom = (LobbyCoordinator.Instance != null && LobbyCoordinator.Instance.IsInRoom)
                          || (networkManager != null && networkManager.runner != null && networkManager.runner.IsRunning);

            if (!inRoom)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (ShouldControlStartButton())
            {
                bool isHost = networkManager != null && networkManager.runner != null && networkManager.runner.IsServer;
                btnStartGame.gameObject.SetActive(isHost);
            }
        }

        public void OnCreateRoomClicked()
        {
            currentRoomCode = GenerateRandomCode(6);
            networkManager?.StartHostWithCode(currentRoomCode);
            ShowRoomPanel(currentRoomCode);
        }

        public void OnJoinRoomClicked() => OnJoinRoomClicked(null);

        public void OnJoinRoomClicked(string overrideCode)
        {
            string code = !string.IsNullOrEmpty(overrideCode)
                ? overrideCode.Trim().ToUpper()
                : (inputRoomCode != null ? inputRoomCode.text.Trim().ToUpper() : "");

            if (string.IsNullOrEmpty(code))
            {
                ShowStatus("Please enter the room code", Color.yellow);
                return;
            }

            currentRoomCode = code;
            networkManager?.JoinRoomWithCode(currentRoomCode);
        }

        public void OnCopyCodeClicked()
        {
            if (!string.IsNullOrEmpty(currentRoomCode))
            {
                GUIUtility.systemCopyBuffer = currentRoomCode;
                Debug.Log("Copied to clipboard: " + currentRoomCode);
            }
        }

        public void OnToggleVisibilityClicked()
        {
            isCodeVisible = !isCodeVisible;
            UpdateRoomCodeDisplay();
        }

        public void OnStartGameClicked()
        {
            var matchStart = FindAnyObjectByType<LobbyMatchStartModule>();
            if (matchStart != null)
            {
                matchStart.StartGameAsHost();
                return;
            }

            if (networkManager == null || networkManager.runner == null || !networkManager.runner.IsRunning)
            {
                string codeToUse = !string.IsNullOrEmpty(currentRoomCode) ? currentRoomCode : GenerateRandomCode(6);
                networkManager?.StartHostWithCode(codeToUse);
                return;
            }

            if (!networkManager.runner.IsServer)
            {
                ShowStatus("Only the host has the authority to start!", Color.yellow);
                return;
            }

            int sceneIndex = ResolveGameplaySceneIndex();
            if (sceneIndex != -1)
            {
                networkManager.runner.LoadScene(SceneRef.FromIndex(sceneIndex));
            }
        }

        public void ShowMenuPanel()
        {
            if (menuPanel != null && !menuPanel.name.Contains("Canvas"))
                menuPanel.SetActive(true);

            if (roomPanel != null && roomPanel != menuPanel && !roomPanel.name.Contains("Canvas"))
                roomPanel.SetActive(false);
        }

        public void ShowRoomPanel(string code)
        {
            if (!string.IsNullOrEmpty(code))
                currentRoomCode = code;

            if (menuPanel != null && !menuPanel.name.Contains("Canvas"))
                menuPanel.SetActive(false);

            if (roomPanel != null)
                roomPanel.SetActive(true);

            UpdateRoomCodeDisplay();
        }

        private void OnRoomCreatedHandler(string code)
        {
            currentRoomCode = code;
            ShowRoomPanel(code);
            ShowStatus($"Room created! Code: {code}", Color.green);
        }

        private void OnRoomJoinedHandler(string code)
        {
            currentRoomCode = code;
            ShowRoomPanel(code);
            ShowStatus($"Joined room {code}!", Color.green);
        }

        private void ShowError(string msg) => ShowStatus(msg, Color.red);

        private void ShowStatus(string msg, Color color)
        {
            if (txtStatusMessage != null)
            {
                txtStatusMessage.text = msg;
                txtStatusMessage.color = color;
            }
            Debug.Log($"[LobbyUI] {msg}");
        }

        private void OnDisconnectClicked()
        {
            ShowStatus("Leaving Room...", Color.yellow);
            networkManager?.Disconnect();
        }

        private void OnDisconnected()
        {
            ShowStatus("Left the Room", Color.white);
            currentRoomCode = null;
            ShowMenuPanel();
        }

        private void UpdateRoomCodeDisplay()
        {
            if (txtRoomCode != null)
                txtRoomCode.text = isCodeVisible ? $"ROOM CODE: {currentRoomCode}" : "ROOM CODE: ******";
        }

        private bool ShouldControlStartButton()
        {
            return btnStartGame != null
                   && btnStartGame.gameObject.name != "Btn_Ready"
                   && btnStartGame.GetComponent<LobbyMatchStartModule>() == null;
        }

        private static bool IsCanvasObject(GameObject obj)
        {
            return obj != null && (obj.name == "[NEW]_Canvas_Lobby" || obj.name.Contains("Canvas"));
        }

        private int ResolveGameplaySceneIndex()
        {
            string scenePath = mapSelectionUI != null && mapSelectionUI.CurrentMap != null
                ? mapSelectionUI.CurrentMap.ScenePath
                : MapDatabase.GetMap(0).ScenePath;

            int sceneIndex = SceneUtility.GetBuildIndexByScenePath(scenePath);
            if (sceneIndex != -1) return sceneIndex;

            foreach (string fallbackPath in FallbackScenePaths)
            {
                sceneIndex = SceneUtility.GetBuildIndexByScenePath(fallbackPath);
                if (sceneIndex != -1) return sceneIndex;
            }

            int sceneCount = SceneManager.sceneCountInBuildSettings;
            for (int i = 0; i < sceneCount; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                foreach (string keyword in FallbackSceneKeywords)
                {
                    if (path.Contains(keyword)) return i;
                }
            }

            return -1;
        }

        private static string GenerateRandomCode(int length)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            char[] stringChars = new char[length];
            for (int i = 0; i < length; i++)
            {
                stringChars[i] = chars[Random.Range(0, chars.Length)];
            }
            return new string(stringChars);
        }
    }
}
