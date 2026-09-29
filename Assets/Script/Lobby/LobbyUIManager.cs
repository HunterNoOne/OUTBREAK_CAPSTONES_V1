using System;
using System.Collections.Generic;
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

        // Flag tĩnh để giữ trạng thái qua các lần load scene
        public static bool ReturnedFromGame = false;
        public static string LastRoomCode = null;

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
                networkManager = UnityEngine.Object.FindAnyObjectByType<NetWorkManager>();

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
            // Chỉ ép mở chuột khi chưa vào phòng (ở Menu tạo/nhập mã phòng).
            // Khi đã vào phòng, nhường quyền điều khiển con trỏ cho PlayerCamera (hỗ trợ Alt / Middle Click).
            bool inRoom = (OUTBREAK.Lobby.LobbyNetworkUIBridge.Instance != null && OUTBREAK.Lobby.LobbyNetworkUIBridge.Instance.IsInRoom)
                          || (networkManager != null && networkManager.runner != null && networkManager.runner.IsRunning);

            if (!inRoom)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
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
            OnJoinRoomClicked(null);
        }

        public void OnJoinRoomClicked(string overrideCode)
        {
            string code = !string.IsNullOrEmpty(overrideCode) ? overrideCode.Trim().ToUpper() : (inputRoomCode != null ? inputRoomCode.text.Trim().ToUpper() : "");
            if (string.IsNullOrEmpty(code))
            {
                ShowStatus("Vui lòng nhập mã phòng!", Color.yellow);
                return;
            }

            currentRoomCode = code;
            if (networkManager != null)
            {
                // Lắng nghe sự kiện Join thành công trước khi hiển thị UI phòng
                System.Action<string> onJoinSuccess = null;
                onJoinSuccess = (joinedCode) => 
                {
                    networkManager.OnRoomJoined -= onJoinSuccess;
                    ShowRoomPanel(joinedCode);
                };
                networkManager.OnRoomJoined += onJoinSuccess;

                networkManager.JoinRoomWithCode(currentRoomCode);
            }
            else
            {
                ShowRoomPanel(currentRoomCode);
            }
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
            if (btnStartGame != null)
                btnStartGame.interactable = false;

            if (networkManager == null)
            {
                networkManager = NetWorkManager.Instance ?? UnityEngine.Object.FindAnyObjectByType<NetWorkManager>();
            }

            if (networkManager == null)
            {
                Debug.LogError("[LobbyUI] Không tìm thấy NetWorkManager!");
                ShowStatus("Lỗi: Không tìm thấy NetWorkManager!", Color.red);
                if (btnStartGame != null) btnStartGame.interactable = true;
                return;
            }

            ShowStatus("Đang tải trận...", Color.cyan);

            // Case 1: Runner is already active
            if (networkManager.runner != null && networkManager.runner.IsRunning)
            {
                if (!networkManager.runner.IsServer)
                {
                    Debug.LogWarning("[LobbyUI] Chỉ Host mới có quyền bắt đầu trận!");
                    ShowStatus("Chỉ Host mới có quyền bắt đầu trận!", Color.yellow);
                    if (btnStartGame != null) btnStartGame.interactable = true;
                    return;
                }

                ExecuteStartGame();
                return;
            }

            // Case 2: Runner not running yet -> Auto start host with room code and load scene when ready
            string codeToUse = !string.IsNullOrEmpty(currentRoomCode) ? currentRoomCode : "OUT-" + UnityEngine.Random.Range(1000, 9999);
            currentRoomCode = codeToUse;

            Action<string> onCreatedHandler = null;
            onCreatedHandler = (code) =>
            {
                networkManager.OnRoomCreated -= onCreatedHandler;
                ExecuteStartGame();
            };
            networkManager.OnRoomCreated += onCreatedHandler;

            Action<string> onFailedHandler = null;
            onFailedHandler = (err) =>
            {
                networkManager.OnHostFailed -= onFailedHandler;
                ShowStatus($"Lỗi khởi tạo phòng: {err}", Color.red);
                if (btnStartGame != null) btnStartGame.interactable = true;
            };
            networkManager.OnHostFailed += onFailedHandler;

            networkManager.StartHostWithCode(codeToUse);
        }

        private void ExecuteStartGame()
        {
            if (networkManager == null || networkManager.runner == null || !networkManager.runner.IsRunning)
            {
                ShowStatus("Lỗi kết nối Runner!", Color.red);
                if (btnStartGame != null) btnStartGame.interactable = true;
                return;
            }

            if (!networkManager.runner.IsServer)
            {
                ShowStatus("Chỉ Host mới có quyền bắt đầu!", Color.yellow);
                if (btnStartGame != null) btnStartGame.interactable = true;
                return;
            }

            // [TẠM TẮT ĐỂ TEST - MỞ LẠI KHI CẦN] Quy tắc tối thiểu 4 người chơi
            /*
            int activeCount = new List<PlayerRef>(networkManager.runner.ActivePlayers).Count;
            if (activeCount < 4)
            {
                ShowStatus("Cần tối thiểu 4 người chơi để bắt đầu trận đấu!", Color.yellow);
                if (btnStartGame != null) btnStartGame.interactable = true;
                return;
            }
            */

            // Kiểm tra toàn bộ người chơi khác đã Sẵn sàng chưa
            var activeLobbyPlayers = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            if (activeLobbyPlayers != null)
            {
                foreach (var lp in activeLobbyPlayers)
                {
                    if (lp != null && lp.Object != null)
                    {
                        bool isHost = lp.Object.HasStateAuthority || (networkManager.runner.IsServer && lp.Object.InputAuthority == networkManager.runner.LocalPlayer);
                        if (!isHost && !lp.IsReady)
                        {
                            ShowStatus("Vẫn còn người chơi đang chuẩn bị!", Color.yellow);
                            if (btnStartGame != null) btnStartGame.interactable = true;
                            return;
                        }
                    }
                }
            }

            RoleAssigner.AutoAssignRoles(networkManager.runner);

            int sceneIndex = ResolveGameplaySceneIndex();
            if (sceneIndex == -1)
            {
                Debug.LogError("[LobbyUI] KHÔNG TÌM THẤY GameScene trong Build Settings!");
                ShowStatus("Lỗi: Không tìm thấy Gameplay Scene trong Build Settings!", Color.red);
                if (btnStartGame != null) btnStartGame.interactable = true;
                return;
            }

            string scenePath = UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(sceneIndex);
            Debug.Log($"<color=#00FFA3>[LobbyUI] Host bắt đầu trận! Loading {scenePath} (index={sceneIndex})...</color>");
            networkManager.runner.LoadScene(SceneRef.FromIndex(sceneIndex));
        }

        private int ResolveGameplaySceneIndex()
        {
            string scenePath = mapSelectionUI != null && mapSelectionUI.CurrentMap != null
                ? mapSelectionUI.CurrentMap.ScenePath
                : MapDatabase.GetMap(0).ScenePath;

            int sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath(scenePath);
            if (sceneIndex != -1) return sceneIndex;

            // Fallback 1: Map 1 in Trieu
            sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Trieu/Map1_MedicalFacility.unity");
            if (sceneIndex != -1) return sceneIndex;

            // Fallback 2: Map 1 in Scenes root
            sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Map1_MedicalFacility.unity");
            if (sceneIndex != -1) return sceneIndex;

            // Fallback 3: Map 2
            sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Trieu/Map2_BioResearch.unity");
            if (sceneIndex != -1) return sceneIndex;

            // Fallback 4: Iterate scene count in build settings
            int sceneCount = UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings;
            for (int i = 0; i < sceneCount; i++)
            {
                string path = UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(i);
                if (path.Contains("Map1") || path.Contains("Medical") || path.Contains("GameScene") || path.Contains("BioResearch"))
                {
                    return i;
                }
            }

            return -1;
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
                stringChars[i] = chars[UnityEngine.Random.Range(0, chars.Length)];
            }
            return new string(stringChars);
        }
    }
}
