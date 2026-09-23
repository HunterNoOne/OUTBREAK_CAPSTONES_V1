using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Fusion;

namespace OUTBREAK.Lobby
{
    public class LobbyUIManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private NetWorkManager networkManager;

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
        [SerializeField] private Button btnDisconnect;           // Thoát phòng
        [SerializeField] private TextMeshProUGUI txtStatusMessage;

        private string currentRoomCode;
        private bool isCodeVisible = true;

        public string CurrentRoomCode => currentRoomCode;
        public TMP_InputField InputRoomCode => inputRoomCode;

        private void Awake()
        {
            // Bảo vệ tuyệt đối [NEW]_Canvas_Lobby: nếu roomPanel bị gán nhầm vào Canvas mới, hủy liên kết để không tắt nhầm
            if (roomPanel != null && (roomPanel.name == "[NEW]_Canvas_Lobby" || roomPanel.name.Contains("Canvas")))
            {
                roomPanel = null;
            }

            if (menuPanel != null && (menuPanel.name == "[NEW]_Canvas_Lobby" || menuPanel.name.Contains("Canvas")))
            {
                menuPanel = null;
            }
        }

        private void Start()
        {
            // Ensure cursor is visible and unlocked so we can click buttons
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            networkManager = NetWorkManager.Instance;
            if (networkManager == null)
                networkManager = Object.FindAnyObjectByType<NetWorkManager>();

            // Subscribe to network events
            if (networkManager != null)
            {
                networkManager.OnJoinFailed          += ShowError;
                networkManager.OnHostFailed          += ShowError;
                networkManager.OnRoomCreated         += code => {
                    currentRoomCode = code;
                    ShowRoomPanel(code);
                    ShowStatus($"Phòng đã tạo! Mã: {code}", Color.green);
                };
                networkManager.OnRoomJoined          += code => {
                    currentRoomCode = code;
                    ShowRoomPanel(code);
                    ShowStatus($"Đã vào phòng {code}!", Color.green);
                };
                networkManager.OnDisconnectedFromRoom += OnDisconnected;
            }

            btnCreateRoom?.onClick.AddListener(OnCreateRoomClicked);
            btnJoinRoom?.onClick.AddListener(OnJoinRoomClicked);
            btnCopyCode?.onClick.AddListener(OnCopyCodeClicked);
            btnToggleCodeVisibility?.onClick.AddListener(OnToggleVisibilityClicked);
            btnStartGame?.onClick.AddListener(OnStartGameClicked);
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
            if (networkManager != null)
            {
                networkManager.OnJoinFailed          -= ShowError;
                networkManager.OnHostFailed          -= ShowError;
                networkManager.OnDisconnectedFromRoom -= OnDisconnected;
            }
        }

        private void ShowError(string msg)
        {
            ShowStatus(msg, Color.red);
        }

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
            ShowStatus("Đang thoát phòng...", Color.yellow);
            networkManager?.Disconnect();
        }

        private void OnDisconnected()
        {
            ShowStatus("Đã thoát phòng.", Color.white);
            currentRoomCode = null;
            ShowMenuPanel();
        }

        private void Update()
        {
            HandleCursorLock();

            // Only show Start Game button if we are the Host (Server)
            // Không can thiệp ẩn Btn_Ready của [NEW]_Canvas_Lobby
            if (btnStartGame != null && btnStartGame.gameObject.name != "Btn_Ready")
            {
                bool isHost = networkManager != null
                    && networkManager.runner != null
                    && networkManager.runner.IsServer;
                btnStartGame.gameObject.SetActive(isHost);
            }
        }

        private void HandleCursorLock()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void OnCreateRoomClicked()
        {
            // Generate random 6-character code
            currentRoomCode = GenerateRandomCode(6);
            if (networkManager != null)
            {
                networkManager.StartHostWithCode(currentRoomCode);
            }
            ShowRoomPanel(currentRoomCode);
        }

        public void OnJoinRoomClicked()
        {
            string code = inputRoomCode != null ? inputRoomCode.text.Trim().ToUpper() : "";
            if (string.IsNullOrEmpty(code))
            {
                ShowStatus("Vui lòng nhập mã phòng!", Color.yellow);
                return;
            }

            currentRoomCode = code;
            if (networkManager != null)
            {
                networkManager.JoinRoomWithCode(currentRoomCode);
            }
            ShowRoomPanel(currentRoomCode);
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

        private void UpdateRoomCodeDisplay()
        {
            if (txtRoomCode != null)
            {
                txtRoomCode.text = isCodeVisible ? $"MÃ PHÒNG: {currentRoomCode}" : "MÃ PHÒNG: ******";
            }
        }

        [Header("Map Selection")]
        [SerializeField] private MapSelectionUI mapSelectionUI;

        public void OnStartGameClicked()
        {
            if (networkManager == null || networkManager.runner == null || !networkManager.runner.IsRunning)
            {
                Debug.Log("<color=#00FFA3><b>[LobbyUI] [CHẾ ĐỘ MOCK TEST]</b> Host bắt đầu game! (Không có Fusion Runner đang chạy, test UI thành công)</color>");
                return;
            }

            if (!networkManager.runner.IsServer)
            {
                Debug.LogWarning("[LobbyUI] Chỉ Host mới được bắt đầu game!");
                return;
            }

            RoleAssigner.AutoAssignRoles(networkManager.runner);

            string scenePath = mapSelectionUI != null && mapSelectionUI.CurrentMap != null
                ? mapSelectionUI.CurrentMap.ScenePath
                : "Assets/Scenes/Trieu/GameScene.unity";

            int sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath(scenePath);

            if (sceneIndex == -1)
            {
                // Fallback to GameScene
                scenePath = "Assets/Scenes/Trieu/GameScene.unity";
                sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath(scenePath);
            }

            if (sceneIndex == -1)
            {
                Debug.LogError($"[LobbyUI] KHÔNG TÌM THẤY GameScene trong Build Settings!\n" +
                               $"Hãy vào File > Build Settings và Add scene: {scenePath}");
                ShowStatus("Lỗi: GameScene chưa được thêm vào Build Settings!", Color.red);
                return;
            }

            Debug.Log($"[LobbyUI] Loading {scenePath} (index={sceneIndex})...");
            networkManager.runner.LoadScene(SceneRef.FromIndex(sceneIndex));
        }


        public void ShowMenuPanel()
        {
            if (menuPanel != null && !menuPanel.name.Contains("Canvas"))
                menuPanel.SetActive(true);

            // Tuyệt đối không bao giờ tắt [NEW]_Canvas_Lobby hay bất kỳ Canvas nào
            if (roomPanel != null && roomPanel != menuPanel && !roomPanel.name.Contains("Canvas"))
            {
                roomPanel.SetActive(false);
            }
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

        private string GenerateRandomCode(int length)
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
