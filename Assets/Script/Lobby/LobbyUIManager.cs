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

        // Flag tĩnh để giữ trạng thái qua các lần load scene
        public static bool ReturnedFromGame = false;
        public static string LastRoomCode = null;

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
                networkManager.OnRoomCreated         += code => ShowStatus($"Phòng đã tạo! Mã: {code}", Color.green);
                networkManager.OnRoomJoined          += code => ShowStatus($"Đã vào phòng {code}!", Color.green);
                networkManager.OnDisconnectedFromRoom += OnDisconnected;
            }

            btnCreateRoom.onClick.AddListener(OnCreateRoomClicked);
            btnJoinRoom.onClick.AddListener(OnJoinRoomClicked);
            btnCopyCode.onClick.AddListener(OnCopyCodeClicked);
            btnToggleCodeVisibility.onClick.AddListener(OnToggleVisibilityClicked);
            btnStartGame.onClick.AddListener(OnStartGameClicked);
            btnDisconnect?.onClick.AddListener(OnDisconnectClicked);

            // Nếu vừa từ game trở về: hiện Room Panel ngay lập tức
            if (ReturnedFromGame && !string.IsNullOrEmpty(LastRoomCode))
            {
                currentRoomCode = LastRoomCode;
                ReturnedFromGame = false; // Reset flag
                ShowRoomPanel(currentRoomCode);
                ShowStatus("Trở về phòng chờ sau trận!", new Color(0.4f, 1f, 0.4f));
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
            if (btnStartGame != null)
            {
                bool isHost = networkManager != null
                    && networkManager.runner != null
                    && networkManager.runner.IsServer;
                btnStartGame.gameObject.SetActive(isHost);
            }
        }

        private void HandleCursorLock()
        {
            if (menuPanel != null && menuPanel.activeSelf)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }

            // If we are in the room, holding LeftAlt unlocks the cursor
            bool isAltPressed = false;
            
            // Fix for Unity's New Input System
            if (UnityEngine.InputSystem.Keyboard.current != null)
            {
                isAltPressed = UnityEngine.InputSystem.Keyboard.current.leftAltKey.isPressed;
            }

            if (isAltPressed)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void OnCreateRoomClicked()
        {
            // Generate random 6-character code
            currentRoomCode = GenerateRandomCode(6);
            networkManager.StartHostWithCode(currentRoomCode);
            ShowRoomPanel(currentRoomCode);
        }

        private void OnJoinRoomClicked()
        {
            string code = inputRoomCode.text.Trim().ToUpper();
            if (string.IsNullOrEmpty(code)) return;

            currentRoomCode = code;
            networkManager.JoinRoomWithCode(currentRoomCode);
            ShowRoomPanel(currentRoomCode);
        }

        private void OnCopyCodeClicked()
        {
            if (!string.IsNullOrEmpty(currentRoomCode))
            {
                GUIUtility.systemCopyBuffer = currentRoomCode;
                Debug.Log("Copied to clipboard: " + currentRoomCode);
            }
        }

        private void OnToggleVisibilityClicked()
        {
            isCodeVisible = !isCodeVisible;
            UpdateRoomCodeDisplay();
        }

        private void UpdateRoomCodeDisplay()
        {
            if (txtRoomCode != null)
            {
                txtRoomCode.text = isCodeVisible ? $"Mã Phòng: {currentRoomCode}" : "Mã Phòng: ******";
            }
        }

        [Header("Map Selection")]
        [SerializeField] private MapSelectionUI mapSelectionUI;

        private void OnStartGameClicked()
        {
            if (networkManager == null || networkManager.runner == null || !networkManager.runner.IsServer)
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


        private void ShowMenuPanel()
        {
            if (menuPanel == null || roomPanel == null)
            {
                Debug.LogWarning("[LobbyUI] menuPanel hoặc roomPanel chưa được assign trong Inspector! Hãy chạy lại OUTBREAK > Setup Lobby UI.");
                return;
            }
            menuPanel.SetActive(true);
            roomPanel.SetActive(false);
        }

        private void ShowRoomPanel(string code)
        {
            if (menuPanel == null || roomPanel == null)
            {
                Debug.LogWarning("[LobbyUI] menuPanel hoặc roomPanel chưa được assign trong Inspector!");
                return;
            }
            menuPanel.SetActive(false);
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
