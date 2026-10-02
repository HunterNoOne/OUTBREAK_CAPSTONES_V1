using System;
using System.Collections;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Cầu nối điều khiển logic mạng (Networking), luồng Tạo / Vào phòng trực tiếp trên sảnh (Direct Room Actions)
    /// và đồng bộ trạng thái phòng (Room State, Map Selection 2 chiều, Player Slots) cho [NEW]_Canvas_Lobby.
    /// Tích hợp đầy đủ từ logic mẫu của Trieu_LobbyScene và LobbyUIManager.
    /// </summary>
    public partial class LobbyNetworkUIBridge : MonoBehaviour, INetworkRunnerCallbacks
    {
        [Header("Network & Scene Managers")]
        [SerializeField] private NetWorkManager networkManager;
        [SerializeField] private LobbyUIManager lobbyUIManager;
        [SerializeField] private MapSelectionUI mapSelectionUI;

        [Header("Panels")]
        [SerializeField] private GameObject panelMenuModal;
        [SerializeField] private GameObject panelRoom;
        [SerializeField] private GameObject panelMapSelection;
        [SerializeField] private GameObject panelPlayerList;

        [Header("Direct Room Actions (Tạo & Vào Phòng Trực Tiếp)")]
        [SerializeField] private GameObject panelRoomActions;
        [SerializeField] private Button btnCreateRoomAction;
        [SerializeField] private TMP_InputField inputJoinCode;
        [SerializeField] private Button btnJoinRoomAction;

        [Header("Legacy Menu UI (Dự phòng)")]
        [SerializeField] private Button btnCreateRoom;
        [SerializeField] private TMP_InputField inputRoomCode;
        [SerializeField] private Button btnJoinRoom;
        [SerializeField] private TextMeshProUGUI txtMenuStatus;

        [Header("Room UI - Header & Exit")]
        [SerializeField] private Button btnExitRoom;
        [SerializeField] private Button btnSettings;
        [SerializeField] private LobbySettingsModal settingsModal;
        [SerializeField] private TextMeshProUGUI txtCoinAmount;
        [SerializeField] private TextMeshProUGUI txtSkillAmount;

        [Header("Room UI - Room Code & Copy")]
        [SerializeField] private GameObject areaRoomCode;
        [SerializeField] private TextMeshProUGUI txtRoomCode;
        [SerializeField] private Button btnCopyRoomCode;
        [SerializeField] private CopyRoomCodeButton copyButtonHelper;

        [Header("Room UI - Ready / Start Game")]
        [SerializeField] private Button btnReady;
        [SerializeField] private TextMeshProUGUI txtReady;
        [SerializeField] private UIReadyPulseEffect readyPulseEffect;

        [Header("Room UI - Map Selection")]
        [SerializeField] private Button btnMapResearchLab;
        [SerializeField] private Button btnMapSchool;
        [SerializeField] private LobbyMapSelectionToggle mapToggle;

        [Header("Room UI - Dynamic Player Roster")]
        [SerializeField] private TextMeshProUGUI txtPlayerListHeader;
        [SerializeField] private TextMeshProUGUI txtPlayerListSubtitle;
        [SerializeField] private Button btnExpandRoster;
        [SerializeField] private ScrollRect scrollPlayerList;
        [SerializeField] private RectTransform playerListContent;
        [SerializeField] private LobbyPlayerRosterModal rosterModal;
        [SerializeField] private GameObject toastPanel;
        [SerializeField] private TextMeshProUGUI txtToastMessage;
        private Coroutine activeToastCoroutine;

        [Header("Room UI - Player Slots (2D Visuals)")]
        [SerializeField] private List<PlayerSlotUI> playerSlots = new List<PlayerSlotUI>();

        [Header("Room State")]
        [SerializeField] private bool isInRoom = false;
        public bool IsInRoom => isInRoom;

        [Serializable]
        public class PlayerSlotUI
        {
            public GameObject rootSlot;
            public TextMeshProUGUI txtPlayerName;
            public TextMeshProUGUI txtStatus;
            public Image imgAvatar;
            public Image imgPing;
            public GameObject badgeHost;
        }

        private bool isClientReady = false;
        private int lastSyncedMapIndex = 0;
        private string currentRoomCode = "OUT-2026";
        private float playerPollTimer = 0f;
        private float lobbyCleanupTimer = 0f;
        private NetworkRunner registeredRunner = null;
        private static Sprite[] cachedAvatars = null;

        public static LobbyNetworkUIBridge Instance { get; private set; }

        public void RegisterRunnerCallbacks(NetworkRunner r)
        {
            if (r != null && registeredRunner != r)
            {
                if (registeredRunner != null)
                {
                    try { registeredRunner.RemoveCallbacks(this); } catch { }
                }
                registeredRunner = r;
                r.AddCallbacks(this);
                Debug.Log("<color=#00F5FF>[LobbyUIBridge] Đã đăng ký INetworkRunnerCallbacks vào NetworkRunner.</color>");
            }
        }

        public void UnregisterRunnerCallbacks()
        {
            if (registeredRunner != null)
            {
                try { registeredRunner.RemoveCallbacks(this); } catch { }
                registeredRunner = null;
            }
        }

        private void Awake()
        {
            Instance = this;
            DeactivateOldCanvas();
            ResolveReferences();
            EnsurePanelRoomActions();
            EnsurePanelPlayerListStructure();
            EnsureMapCardStructure(btnMapResearchLab, "KHUYÊN DÙNG");
            EnsureMapCardStructure(btnMapSchool, "THỬ THÁCH");
            EnsureSingleAudioListener();

            if (networkManager != null && networkManager.runner != null)
            {
                RegisterRunnerCallbacks(networkManager.runner);
            }
        }

        private void OnEnable()
        {
            EnsureSingleAudioListener();
        }

        private void Start()
        {
            BindEvents();

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // Kiểm tra trạng thái kết nối mạng thực tế
            if (networkManager != null && networkManager.runner != null && networkManager.runner.IsRunning)
            {
                RegisterRunnerCallbacks(networkManager.runner);
                string activeCode = networkManager.runner.SessionInfo.IsValid ? networkManager.runner.SessionInfo.Name : currentRoomCode;
                SetLobbyState(true, activeCode);
                RefreshPlayerListUI();
            }
            else
            {
                // Chưa kết nối phòng: Hiển thị giao diện Chưa Vào Phòng với Panel_RoomActions
                SetLobbyState(false);
            }
        }

        private void DeactivateOldCanvas()
        {
            GameObject oldCanvas = GameObject.Find("Canvas");
            if (oldCanvas != null && oldCanvas != this.gameObject)
            {
                oldCanvas.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            UnbindEvents();
            UnregisterRunnerCallbacks();
        }

        private void Update()
        {
            // Cưỡng chế Canvas luôn mở
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            Canvas canvas = GetComponent<Canvas>();
            if (canvas != null && !canvas.enabled) canvas.enabled = true;

            // Xử lý phím tắt ESC để đóng/mở Settings Modal
            HandleLobbyHotkeys();

            // Tối ưu hóa hiệu năng: Quét object mỗi 0.5s/lần
            lobbyCleanupTimer += Time.deltaTime;
            if (lobbyCleanupTimer >= 0.5f)
            {
                lobbyCleanupTimer = 0f;
                DisableLobbyMovementAndCrosshair();
            }

            if (isInRoom)
            {
                UpdateHostPrivileges();
                SyncMapSelectionFromHost();

                playerPollTimer += Time.deltaTime;
                if (playerPollTimer >= 0.5f)
                {
                    playerPollTimer = 0f;
                    RefreshPlayerListUI();
                }
            }
        }

        private void HandleLobbyHotkeys()
        {
            // [ESC]: Đóng các bảng pop-up modal nếu đang mở, hoặc mở/đóng Settings
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (rosterModal != null && rosterModal.IsOpen)
                {
                    rosterModal.Close();
                }
                else if (settingsModal != null && settingsModal.gameObject.activeSelf)
                {
                    settingsModal.Close();
                }
                else if (settingsModal != null)
                {
                    settingsModal.Open();
                }
            }
        }

        public bool IsAnyLobbyMenuOpen()
        {
            if (rosterModal != null && rosterModal.IsOpen) return true;
            if (settingsModal != null && settingsModal.gameObject.activeSelf) return true;
            if (panelRoomActions != null && panelRoomActions.activeSelf) return true;
            if (panelMenuModal != null && panelMenuModal.activeSelf) return true;
            return false;
        }

        private void DisableLobbyMovementAndCrosshair()
        {
            // Nếu đã vào phòng (isInRoom), không tắt CharacterController và PlayerCamera của local player!
            var charControllers = FindObjectsByType<CharacterController>(FindObjectsSortMode.None);
            foreach (var cc in charControllers)
            {
                if (cc != null)
                {
                    var no = cc.GetComponent<NetworkObject>();
                    if (isInRoom)
                    {
                        // Khi đã vào phòng, bật CC cho nhân vật local
                        if (no != null && (no.HasStateAuthority || no.HasInputAuthority))
                        {
                            if (!cc.enabled) cc.enabled = true;
                        }
                    }
                    else
                    {
                        // Chưa vào phòng: tắt toàn bộ CC
                        if (cc.enabled) cc.enabled = false;
                    }
                }
            }

            // Tắt model dummy LobbyCharacterVisual khi đã có player thật xuất hiện trong phòng
            if (isInRoom)
            {
                var dummyVisual = GameObject.Find("LobbyCharacterVisual");
                if (dummyVisual != null && dummyVisual.activeSelf)
                {
                    dummyVisual.SetActive(false);
                }
            }

            var cameras = FindObjectsByType<PlayerCamera>(FindObjectsSortMode.None);
            foreach (var cam in cameras)
            {
                if (cam != null)
                {
                    var no = cam.GetComponent<NetworkObject>();
                    bool isLocalPlayerCam = no != null && (no.HasInputAuthority || no.HasStateAuthority);
                    if (isInRoom && isLocalPlayerCam)
                    {
                        if (!cam.enabled) cam.enabled = true;
                    }
                    else if (!isInRoom)
                    {
                        if (cam.enabled) cam.enabled = false;
                    }
                }
            }

            // Tắt UI CrosshairDot nếu xuất hiện
            GameObject crosshair = GameObject.Find("CrosshairDot");
            if (crosshair != null && crosshair.activeSelf)
            {
                crosshair.SetActive(false);
            }

            // Đảm bảo chỉ có đúng 1 AudioListener hoạt động (tắt AudioListener trên camera phụ/nhân vật)
            EnsureSingleAudioListener();
        }

        /// <summary>
        /// Khắc phục triệt để spam 999+ cảnh báo "There are 2 audio listeners in the scene":
        /// Luôn đảm bảo duy nhất đúng 1 AudioListener hoạt động trong scene Lobby (ưu tiên Main Camera).
        /// Mọi AudioListener trên prefab nhân vật, camera phụ hoặc spawned clones đều bị tắt (enabled = false).
        /// </summary>
        public void EnsureSingleAudioListener()
        {
            var listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
            if (listeners == null || listeners.Length <= 1) return;

            AudioListener primaryListener = null;

            // 1. Ưu tiên AudioListener trên Camera.main
            if (Camera.main != null)
            {
                primaryListener = Camera.main.GetComponent<AudioListener>() ?? Camera.main.GetComponentInChildren<AudioListener>();
            }

            // 2. Tìm theo GameObject tên "Main Camera" hoặc tag "MainCamera"
            if (primaryListener == null)
            {
                var camObj = GameObject.FindGameObjectWithTag("MainCamera") ?? GameObject.Find("Main Camera");
                if (camObj != null)
                {
                    primaryListener = camObj.GetComponent<AudioListener>() ?? camObj.GetComponentInChildren<AudioListener>();
                }
            }

            // 3. Fallback: Chọn AudioListener không nằm trên nhân vật hoặc clone
            if (primaryListener == null)
            {
                foreach (var l in listeners)
                {
                    if (l == null) continue;
                    string n = l.gameObject.name.ToLower();
                    if (!n.Contains("player") && !n.Contains("character") && !n.Contains("clone") && !n.Contains("explorer"))
                    {
                        primaryListener = l;
                        break;
                    }
                }
            }

            if (primaryListener == null && listeners.Length > 0)
            {
                primaryListener = listeners[0];
            }

            // Duy trì đúng 1 AudioListener chính, tắt toàn bộ các AudioListener phụ khác
            foreach (var l in listeners)
            {
                if (l != null && l != primaryListener && l.enabled)
                {
                    l.enabled = false;
                }
            }

            if (primaryListener != null && !primaryListener.enabled)
            {
                primaryListener.enabled = true;
            }
        }

        public void ResolveReferences()
        {
            if (networkManager == null)
                networkManager = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();

            if (lobbyUIManager == null)
                lobbyUIManager = FindAnyObjectByType<LobbyUIManager>();

            if (mapSelectionUI == null)
                mapSelectionUI = FindAnyObjectByType<MapSelectionUI>();

            if (panelMenuModal == null)
            {
                Transform m = transform.Find("Panel_MenuModal");
                if (m != null) panelMenuModal = m.gameObject;
            }

            if (panelRoom == null)
            {
                Transform r = transform.Find("Panel_Room");
                if (r != null) panelRoom = r.gameObject;
            }

            Transform root = panelRoom != null ? panelRoom.transform : transform;

            // Area_RoomCode
            if (areaRoomCode == null)
            {
                Transform a = root.Find("Area_RoomCode") ?? transform.Find("Area_RoomCode");
                if (a != null) areaRoomCode = a.gameObject;
            }

            // Panel_RoomActions
            if (panelRoomActions == null)
            {
                Transform p = root.Find("Panel_RoomActions") ?? transform.Find("Panel_RoomActions");
                if (p != null) panelRoomActions = p.gameObject;
            }

            if (panelRoomActions != null)
            {
                if (btnCreateRoomAction == null)
                    btnCreateRoomAction = panelRoomActions.transform.Find("Btn_CreateRoom")?.GetComponent<Button>();
                if (inputJoinCode == null)
                    inputJoinCode = panelRoomActions.transform.Find("Input_JoinCode")?.GetComponent<TMP_InputField>();
                if (btnJoinRoomAction == null)
                    btnJoinRoomAction = panelRoomActions.transform.Find("Btn_JoinRoom")?.GetComponent<Button>();
            }

            // TopBar buttons
            if (btnExitRoom == null)
                btnExitRoom = root.Find("Header_TopBar/Btn_ExitRoom")?.GetComponent<Button>();

            // Room code text & copy
            if (txtRoomCode == null && areaRoomCode != null)
                txtRoomCode = areaRoomCode.transform.Find("Txt_RoomCode")?.GetComponent<TextMeshProUGUI>();

            if (btnCopyRoomCode == null && areaRoomCode != null)
                btnCopyRoomCode = areaRoomCode.transform.Find("Btn_CopyRoomCode")?.GetComponent<Button>();

            if (copyButtonHelper == null)
                copyButtonHelper = GetComponentInChildren<CopyRoomCodeButton>(true);

            // Ready
            if (btnReady == null)
                btnReady = root.Find("Btn_Ready")?.GetComponent<Button>();

            if (txtReady == null && btnReady != null)
                txtReady = btnReady.transform.Find("Txt_Ready")?.GetComponent<TextMeshProUGUI>();

            if (readyPulseEffect == null && btnReady != null)
                readyPulseEffect = btnReady.GetComponentInChildren<UIReadyPulseEffect>(true);

            // Map selection
            if (btnMapResearchLab == null)
                btnMapResearchLab = root.Find("Panel_MapSelection/Btn_Map_ResearchLab")?.GetComponent<Button>();

            if (btnMapSchool == null)
                btnMapSchool = root.Find("Panel_MapSelection/Btn_Map_School")?.GetComponent<Button>();

            if (mapToggle == null)
                mapToggle = GetComponentInChildren<LobbyMapSelectionToggle>(true);

            // Dynamic Player List & Roster Modal
            EnsurePanelPlayerListStructure();

            // Settings Button & Modal
            if (btnSettings == null)
            {
                btnSettings = root.Find("Header_TopBar/RightGroup/Btn_Settings")?.GetComponent<Button>()
                    ?? root.Find("Header_TopBar/RightStatusGroup/Btn_Settings")?.GetComponent<Button>()
                    ?? transform.Find("Panel_Room/Header_TopBar/RightGroup/Btn_Settings")?.GetComponent<Button>()
                    ?? transform.Find("Header_TopBar/RightGroup/Btn_Settings")?.GetComponent<Button>();
            }

            if (settingsModal == null)
            {
                Transform smT = transform.Find("Modal_Settings") ?? root.Find("Modal_Settings");
                if (smT != null)
                {
                    settingsModal = smT.GetComponent<LobbySettingsModal>() ?? smT.gameObject.AddComponent<LobbySettingsModal>();
                }
                else
                {
                    GameObject smObj = new GameObject("Modal_Settings", typeof(RectTransform));
                    smObj.transform.SetParent(transform, false);
                    settingsModal = smObj.AddComponent<LobbySettingsModal>();
                }
            }

            if (settingsModal != null)
            {
                settingsModal.EnsureUIStructure();
                settingsModal.gameObject.SetActive(false);
            }

            // Map Selection & Player List Panels
            if (panelMapSelection == null)
            {
                Transform m = root.Find("Panel_MapSelection") ?? transform.Find("Panel_MapSelection");
                if (m != null) panelMapSelection = m.gameObject;
            }

            if (panelPlayerList == null)
            {
                Transform p = root.Find("Panel_PlayerList") ?? transform.Find("Panel_PlayerList");
                if (p != null) panelPlayerList = p.gameObject;
            }

            // Dọn dẹp gợi ý phím tắt cũ nếu còn tồn tại trong Hierarchy
            Transform rootRoom = panelRoom != null ? panelRoom.transform : transform;
            Transform existingHint = rootRoom.Find("Txt_LobbyHotkeyHint") ?? transform.Find("Txt_LobbyHotkeyHint");
            if (existingHint != null)
            {
                Destroy(existingHint.gameObject);
            }
        }

        private void BindEvents()
        {
            // Direct Room Actions Buttons
            if (btnCreateRoomAction != null)
            {
                btnCreateRoomAction.onClick.RemoveListener(OnCreateRoomClicked);
                btnCreateRoomAction.onClick.AddListener(OnCreateRoomClicked);
            }

            if (btnJoinRoomAction != null)
            {
                btnJoinRoomAction.onClick.RemoveListener(OnJoinRoomClicked);
                btnJoinRoomAction.onClick.AddListener(OnJoinRoomClicked);
            }

            // Legacy Modal Menu Buttons
            if (btnCreateRoom != null)
            {
                btnCreateRoom.onClick.RemoveListener(OnCreateRoomClicked);
                btnCreateRoom.onClick.AddListener(OnCreateRoomClicked);
            }

            if (btnJoinRoom != null)
            {
                btnJoinRoom.onClick.RemoveListener(OnJoinRoomClicked);
                btnJoinRoom.onClick.AddListener(OnJoinRoomClicked);
            }

            // Room Buttons
            if (btnExitRoom != null)
            {
                btnExitRoom.onClick.RemoveListener(OnExitRoomClicked);
                btnExitRoom.onClick.AddListener(OnExitRoomClicked);
            }

            if (btnReady != null)
            {
                btnReady.onClick.RemoveListener(OnReadyOrStartClicked);
                btnReady.onClick.AddListener(OnReadyOrStartClicked);
            }

            if (btnMapResearchLab != null)
            {
                btnMapResearchLab.onClick.RemoveListener(OnSelectMap0);
                btnMapResearchLab.onClick.AddListener(OnSelectMap0);
            }

            if (btnMapSchool != null)
            {
                btnMapSchool.onClick.RemoveListener(OnSelectMap1);
                btnMapSchool.onClick.AddListener(OnSelectMap1);
            }

            if (btnSettings != null)
            {
                btnSettings.onClick.RemoveListener(OnSettingsClicked);
                btnSettings.onClick.AddListener(OnSettingsClicked);
            }

            // Network Events
            if (networkManager != null)
            {
                networkManager.OnRoomCreated -= OnRoomCreatedHandler;
                networkManager.OnRoomCreated += OnRoomCreatedHandler;

                networkManager.OnRoomJoined -= OnRoomJoinedHandler;
                networkManager.OnRoomJoined += OnRoomJoinedHandler;

                networkManager.OnPlayerJoinedEvent -= HandleNetworkPlayerJoined;
                networkManager.OnPlayerJoinedEvent += HandleNetworkPlayerJoined;

                networkManager.OnPlayerLeftEvent -= HandleNetworkPlayerLeft;
                networkManager.OnPlayerLeftEvent += HandleNetworkPlayerLeft;

                networkManager.OnHostFailed -= OnNetworkErrorHandler;
                networkManager.OnHostFailed += OnNetworkErrorHandler;

                networkManager.OnJoinFailed -= OnNetworkErrorHandler;
                networkManager.OnJoinFailed += OnNetworkErrorHandler;

                networkManager.OnDisconnectedFromRoom -= OnDisconnectedHandler;
                networkManager.OnDisconnectedFromRoom += OnDisconnectedHandler;
            }
        }

        private void UnbindEvents()
        {
            if (btnCreateRoomAction != null) btnCreateRoomAction.onClick.RemoveListener(OnCreateRoomClicked);
            if (btnJoinRoomAction != null) btnJoinRoomAction.onClick.RemoveListener(OnJoinRoomClicked);

            if (btnCreateRoom != null) btnCreateRoom.onClick.RemoveListener(OnCreateRoomClicked);
            if (btnJoinRoom != null) btnJoinRoom.onClick.RemoveListener(OnJoinRoomClicked);

            if (btnExitRoom != null) btnExitRoom.onClick.RemoveListener(OnExitRoomClicked);
            if (btnReady != null) btnReady.onClick.RemoveListener(OnReadyOrStartClicked);

            if (btnMapResearchLab != null) btnMapResearchLab.onClick.RemoveListener(OnSelectMap0);
            if (btnMapSchool != null) btnMapSchool.onClick.RemoveListener(OnSelectMap1);
            if (btnSettings != null) btnSettings.onClick.RemoveListener(OnSettingsClicked);

            if (networkManager != null)
            {
                networkManager.OnRoomCreated -= OnRoomCreatedHandler;
                networkManager.OnRoomJoined -= OnRoomJoinedHandler;
                networkManager.OnPlayerJoinedEvent -= HandleNetworkPlayerJoined;
                networkManager.OnPlayerLeftEvent -= HandleNetworkPlayerLeft;
                networkManager.OnHostFailed -= OnNetworkErrorHandler;
                networkManager.OnJoinFailed -= OnNetworkErrorHandler;
                networkManager.OnDisconnectedFromRoom -= OnDisconnectedHandler;
            }
        }
    }
}