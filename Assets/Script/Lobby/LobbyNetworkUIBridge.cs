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
            gameObject.SetActive(true);
            Canvas canvas = GetComponent<Canvas>();
            if (canvas != null) canvas.enabled = true;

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
            gameObject.SetActive(true);
            Canvas canvas = GetComponent<Canvas>();
            if (canvas != null) canvas.enabled = true;

            DeactivateOldCanvas();
            EnsurePanelPlayerListStructure();
            EnsureSingleAudioListener();
        }

        private void Start()
        {
            gameObject.SetActive(true);
            Canvas canvas = GetComponent<Canvas>();
            if (canvas != null) canvas.enabled = true;

            DeactivateOldCanvas();
            ResolveReferences();
            EnsurePanelRoomActions();
            EnsurePanelPlayerListStructure();
            EnsureMapCardStructure(btnMapResearchLab, "KHUYÊN DÙNG");
            EnsureMapCardStructure(btnMapSchool, "THỬ THÁCH");
            EnsureSingleAudioListener();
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

        #region Lobby State Management (Chưa vào phòng vs Đã vào phòng)

        /// <summary>
        /// Chuyển đổi 2 trạng thái cốt lõi của sảnh chờ:
        /// inRoom == false: Hiện Panel_RoomActions (Tạo/Vào phòng), ẩn Area_RoomCode, ẩn Exit & Ready, slot báo "Chưa vào phòng".
        /// inRoom == true: Ẩn Panel_RoomActions, hiện Area_RoomCode (mã thật + Copy), hiện Exit & Ready, load người chơi.
        /// </summary>
        public void SetLobbyState(bool inRoom, string roomCode = "")
        {
            isInRoom = inRoom;
            if (!string.IsNullOrEmpty(roomCode)) currentRoomCode = roomCode;

            gameObject.SetActive(true);
            Canvas canvas = GetComponent<Canvas>();
            if (canvas != null) canvas.enabled = true;

            if (panelRoom != null && panelRoom != this.gameObject) panelRoom.SetActive(true);
            if (panelMenuModal != null && panelMenuModal != this.gameObject) panelMenuModal.SetActive(false);

            EnsurePanelRoomActions();
            EnsurePanelPlayerListStructure();
            EnsureMapCardStructure(btnMapResearchLab, "KHUYÊN DÙNG");
            EnsureMapCardStructure(btnMapSchool, "THỬ THÁCH");

            // Toggles
            if (panelRoomActions != null) panelRoomActions.SetActive(!inRoom);
            if (areaRoomCode != null) areaRoomCode.SetActive(inRoom);
            if (btnExitRoom != null) btnExitRoom.gameObject.SetActive(inRoom);
            if (btnReady != null) btnReady.gameObject.SetActive(inRoom);

            // Luôn hiển thị đầy đủ toàn bộ UI sảnh 2 bên theo thiết kế (cả khi chưa vào phòng lẫn khi đã vào phòng)
            if (panelMapSelection != null) panelMapSelection.SetActive(true);
            if (panelPlayerList != null) panelPlayerList.SetActive(true);

            // Căn chỉnh vị trí tiêu đề: Ra lề trái 60 khi chưa vào phòng, dời sang 205 khi đã vào phòng (nhường chỗ cho nút Rời phòng)
            Transform topBar = transform.Find("Panel_Room/Header_TopBar") ?? transform.Find("Header_TopBar");
            if (topBar != null)
            {
                Transform titleT = topBar.Find("Txt_LobbyTitle");
                if (titleT != null)
                {
                    RectTransform titleRect = titleT.GetComponent<RectTransform>();
                    if (titleRect != null)
                    {
                        titleRect.anchoredPosition = new Vector2(inRoom ? 205f : 60f, 0f);
                    }
                }
            }

            if (inRoom)
            {
                if (networkManager != null && networkManager.runner != null)
                {
                    RegisterRunnerCallbacks(networkManager.runner);
                }

                UpdateRoomCodeDisplay();
                RefreshPlayerListUI();
                UpdateHostPrivileges();

                int curMap = (mapSelectionUI != null) ? mapSelectionUI.SelectedMapIndex : lastSyncedMapIndex;
                if (curMap < 0) curMap = 0;
                SetSelectedMap(curMap);
            }
            else
            {
                SetSlotsUnjoined();

                int curMap = (mapSelectionUI != null) ? mapSelectionUI.SelectedMapIndex : lastSyncedMapIndex;
                if (curMap < 0) curMap = 0;
                SetSelectedMap(curMap);
            }
        }

        public void ShowRoom(string code)
        {
            SetLobbyState(true, code);
        }

        public void ShowMenu()
        {
            SetLobbyState(false);
        }

        private void SetSlotsUnjoined()
        {
            if (txtPlayerListHeader != null)
            {
                txtPlayerListHeader.text = "DANH SÁCH PHÒNG (0)";
            }
            if (txtPlayerListSubtitle != null)
            {
                txtPlayerListSubtitle.text = "(Tối thiểu 4 người để bắt đầu)";
            }

            for (int i = 0; i < playerSlots.Count; i++)
            {
                var slot = playerSlots[i];
                if (slot == null || slot.rootSlot == null) continue;

                if (i < 4)
                {
                    slot.rootSlot.SetActive(true);
                    if (slot.txtPlayerName != null)
                    {
                        slot.txtPlayerName.text = "Chưa vào phòng";
                        slot.txtPlayerName.color = new Color(0.6f, 0.7f, 0.8f, 0.6f);
                        RectTransform pnRect = slot.txtPlayerName.GetComponent<RectTransform>();
                        if (pnRect != null) pnRect.anchoredPosition = new Vector2(80f, 0f);
                    }

                    if (slot.txtStatus != null)
                    {
                        slot.txtStatus.text = "";
                        slot.txtStatus.gameObject.SetActive(false);
                    }

                    if (slot.badgeHost != null)
                    {
                        slot.badgeHost.SetActive(false);
                    }

                    if (slot.imgAvatar != null)
                    {
                        slot.imgAvatar.gameObject.SetActive(true);
                        slot.imgAvatar.color = new Color(1f, 1f, 1f, 0.35f);
                        Transform plus = slot.imgAvatar.transform.Find("Txt_Plus");
                        if (plus != null) plus.gameObject.SetActive(true);
                    }

                    if (slot.imgPing != null)
                    {
                        slot.imgPing.color = new Color(0.3f, 0.4f, 0.5f, 0.3f);
                    }
                }
                else
                {
                    slot.rootSlot.SetActive(false);
                }
            }
        }

        #endregion


        #region Actions: Tạo & Vào Phòng (Direct & Modal)

        public void OnCreateRoomClicked()
        {
            Debug.Log("<color=#00F5FF>[LobbyUIBridge] Người chơi bấm TẠO PHÒNG...</color>");

            if (lobbyUIManager != null)
            {
                lobbyUIManager.OnCreateRoomClicked();
                string code = lobbyUIManager.CurrentRoomCode;
                if (string.IsNullOrEmpty(code)) code = GenerateRandomCode(6);
                SetLobbyState(true, code);
            }
            else if (networkManager != null)
            {
                string code = GenerateRandomCode(6);
                currentRoomCode = code;
                networkManager.StartHostWithCode(code);
                SetLobbyState(true, code);
            }
            else
            {
                SetLobbyState(true, "OUT-" + UnityEngine.Random.Range(1000, 9999));
            }
        }

        public void OnJoinRoomClicked()
        {
            string code = "";
            if (inputJoinCode != null && !string.IsNullOrEmpty(inputJoinCode.text))
            {
                code = inputJoinCode.text.Trim().ToUpper();
            }
            else if (inputRoomCode != null && !string.IsNullOrEmpty(inputRoomCode.text))
            {
                code = inputRoomCode.text.Trim().ToUpper();
            }

            if (string.IsNullOrEmpty(code))
            {
                Debug.LogWarning("[LobbyUIBridge] Vui lòng nhập mã phòng hợp lệ để tham gia!");
                return;
            }

            Debug.Log($"<color=#00F5FF>[LobbyUIBridge] Người chơi tham gia phòng mã: {code}</color>");
            currentRoomCode = code;

            if (lobbyUIManager != null)
            {
                if (lobbyUIManager.InputRoomCode != null)
                    lobbyUIManager.InputRoomCode.text = code;
                lobbyUIManager.OnJoinRoomClicked();
                SetLobbyState(true, code);
            }
            else if (networkManager != null)
            {
                networkManager.JoinRoomWithCode(code);
                SetLobbyState(true, code);
            }
            else
            {
                SetLobbyState(true, code);
            }
        }

        public void OnExitRoomClicked()
        {
            Debug.Log("<color=#FFD700>[LobbyUIBridge] Thoát phòng, quay lại trạng thái Chưa Vào Phòng.</color>");
            isClientReady = false;

            if (networkManager != null)
            {
                networkManager.Disconnect();
            }

            SetLobbyState(false);
        }

        public void OnSettingsClicked()
        {
            if (settingsModal != null)
            {
                settingsModal.Open();
            }
            else
            {
                ResolveReferences();
                if (settingsModal != null) settingsModal.Open();
            }
        }

        #endregion

        #region Network Callbacks

        private void OnRoomCreatedHandler(string code)
        {
            if (networkManager != null && networkManager.runner != null)
            {
                RegisterRunnerCallbacks(networkManager.runner);
            }
            EnsureSingleAudioListener();
            SetLobbyState(true, code);
            RefreshPlayerListUI();
        }

        private void OnRoomJoinedHandler(string code)
        {
            if (networkManager != null && networkManager.runner != null)
            {
                RegisterRunnerCallbacks(networkManager.runner);
                if (!networkManager.runner.IsServer)
                {
                    try
                    {
                        var key = ReliableKey.FromInts(1338, 0, 0, 0);
                        networkManager.runner.SendReliableDataToServer(key, new byte[] { 1 });
                    }
                    catch { }
                }
            }
            EnsureSingleAudioListener();
            SetLobbyState(true, code);
            RefreshPlayerListUI();
        }

        private void HandleNetworkPlayerJoined(NetworkRunner r, PlayerRef p)
        {
            RegisterRunnerCallbacks(r);
            EnsureSingleAudioListener();
            RefreshPlayerListUI();

            if (r != null && r.IsServer && p != r.LocalPlayer)
            {
                try
                {
                    var key = ReliableKey.FromInts(1337, 0, 0, 0);
                    byte[] payload = new byte[] { (byte)lastSyncedMapIndex };
                    r.SendReliableDataToPlayer(p, key, payload);
                }
                catch { }
            }
        }

        private void HandleNetworkPlayerLeft(NetworkRunner r, PlayerRef p)
        {
            EnsureSingleAudioListener();
            RefreshPlayerListUI();
        }

        private void OnNetworkErrorHandler(string reason)
        {
            Debug.LogError($"[LobbyUIBridge] Network error: {reason}");
            SetLobbyState(false);
        }

        private void OnDisconnectedHandler()
        {
            SetLobbyState(false);
        }

        #endregion

        #region INetworkRunnerCallbacks Implementation

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            Debug.Log($"<color=#00F5FF>[LobbyUIBridge] OnPlayerJoined: {player}</color>");
            RegisterRunnerCallbacks(runner);
            EnsureSingleAudioListener();
            RefreshPlayerListUI();

            // Nếu là Host và có người chơi khác tham gia, đồng bộ ngay Map hiện tại tới người chơi đó
            if (runner != null && runner.IsServer && player != runner.LocalPlayer)
            {
                try
                {
                    var key = ReliableKey.FromInts(1337, 0, 0, 0);
                    byte[] payload = new byte[] { (byte)lastSyncedMapIndex };
                    runner.SendReliableDataToPlayer(player, key, payload);
                    Debug.Log($"<color=#00F5FF>[LobbyUIBridge] Host đã gửi map hiện tại ({lastSyncedMapIndex + 1}) tới người chơi mới {player.PlayerId}</color>");
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[LobbyUIBridge] Lỗi gửi map ban đầu: {ex.Message}");
                }
            }
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            Debug.Log($"<color=#FF5555>[LobbyUIBridge] OnPlayerLeft: {player}</color>");
            EnsureSingleAudioListener();
            RefreshPlayerListUI();
        }

        public void OnInput(NetworkRunner runner, NetworkInput input) { }
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
        {
            Debug.Log($"<color=#FF5555>[LobbyUIBridge] OnShutdown: {shutdownReason}</color>");
            SetLobbyState(false);
        }
        void INetworkRunnerCallbacks.OnConnectedToServer(NetworkRunner runner)
        {
            Debug.Log("<color=#00F5FF>[LobbyUIBridge] OnConnectedToServer</color>");
            RegisterRunnerCallbacks(runner);
            RefreshPlayerListUI();

            // Phía Client: Gửi tín hiệu hỏi Host về Map hiện tại
            if (runner != null && !runner.IsServer)
            {
                try
                {
                    var key = ReliableKey.FromInts(1338, 0, 0, 0);
                    runner.SendReliableDataToServer(key, new byte[] { 1 });
                    Debug.Log("<color=#00F5FF>[LobbyUIBridge] Client đã gửi yêu cầu đồng bộ Map tới Host.</color>");
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[LobbyUIBridge] Lỗi gửi yêu cầu map tới Host: {ex.Message}");
                }
            }
        }
        void INetworkRunnerCallbacks.OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
        {
            Debug.Log($"<color=#FF5555>[LobbyUIBridge] OnDisconnectedFromServer: {reason}</color>");
            SetLobbyState(false);
        }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
        {
            Debug.LogError($"[LobbyUIBridge] OnConnectFailed: {reason}");
            SetLobbyState(false);
        }
        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data)
        {
            int k0, k1, k2, k3;
            key.GetInts(out k0, out k1, out k2, out k3);

            if (k0 == 1337 && data.Array != null && data.Count > 0)
            {
                int mapIdx = data.Array[data.Offset];
                Debug.Log($"<color=#00F5FF>[LobbyUIBridge] Phía Client nhận đồng bộ Map {mapIdx + 1} từ Host qua Photon ReliableData.</color>");
                UpdateMapSelectionVisual(mapIdx);
            }
            else if (k0 == 1338 && runner != null && runner.IsServer)
            {
                try
                {
                    var keyOut = ReliableKey.FromInts(1337, 0, 0, 0);
                    byte[] payload = new byte[] { (byte)lastSyncedMapIndex };
                    runner.SendReliableDataToPlayer(player, keyOut, payload);
                    Debug.Log($"<color=#00F5FF>[LobbyUIBridge] Host đã trả lời Map {lastSyncedMapIndex + 1} cho Player {player.PlayerId}.</color>");
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[LobbyUIBridge] Lỗi gửi phản hồi map: {ex.Message}");
                }
            }
        }
        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
        public void OnSceneLoadDone(NetworkRunner runner) { }
        public void OnSceneLoadStart(NetworkRunner runner) { }
        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }

        #endregion

        #region Room Code & Copy

        public void SetRoomCode(string code)
        {
            currentRoomCode = code;
            UpdateRoomCodeDisplay();
        }

        private void UpdateRoomCodeDisplay()
        {
            if (txtRoomCode != null)
            {
                txtRoomCode.text = $"MÃ PHÒNG: {currentRoomCode}";
            }
        }

        #endregion

        #region Host Privileges & Map Selection (Bi-directional Synchronization)

        public bool IsHost
        {
            get
            {
                if (networkManager == null || networkManager.runner == null || !networkManager.runner.IsRunning)
                    return true;

                return networkManager.runner.IsServer;
            }
        }

        private void UpdateHostPrivileges()
        {
            bool host = IsHost;

            // Khóa tương tác nếu là Client, chỉ Host mới có quyền click đổi Map
            if (btnMapResearchLab != null)
            {
                btnMapResearchLab.interactable = host;
                btnMapResearchLab.transition = Selectable.Transition.None;
            }

            if (btnMapSchool != null)
            {
                btnMapSchool.interactable = host;
                btnMapSchool.transition = Selectable.Transition.None;
            }

            // Nút Ready / Start:
            // Host: "BẮT ĐẦU TRẬN"
            // Client: "SẴN SÀNG" hoặc "HỦY SẴN SÀNG"
            if (txtReady != null)
            {
                if (host)
                {
                    txtReady.text = "BẮT ĐẦU TRẬN";
                }
                else
                {
                    txtReady.text = isClientReady ? "ĐÃ SẴN SÀNG" : "SẴN SÀNG";
                }
            }
        }

        private void OnSelectMap0()
        {
            if (!IsHost) return;
            SetSelectedMap(0);
        }

        private void OnSelectMap1()
        {
            if (!IsHost) return;
            SetSelectedMap(1);
        }

        public void SelectMap(int mapIndex)
        {
            SetSelectedMap(mapIndex);
        }

        /// <summary>
        /// Cập nhật hiển thị visual chọn map trên toàn bộ các máy trong phòng.
        /// Chuyển viền sáng và badge "ĐÃ CHỌN" sang đúng thẻ map, đồng thời khóa tương tác phía Client.
        /// </summary>
        public void UpdateMapSelectionVisual(int selectedIndex)
        {
            SetSelectedMap(selectedIndex);
        }

        public void ApplyMapSelectionVisual(int mapIndex)
        {
            SetSelectedMap(mapIndex);
        }

        /// <summary>
        /// Đồng bộ và hiển thị chính xác bản đồ được chọn giữa Map 1 (0) và Map 2 (1).
        /// Hỗ trợ chuyển đổi qua lại vô hạn lần hai chiều mà không bị dính đơ.
        /// </summary>
        public void SetSelectedMap(int mapIndex)
        {
            lastSyncedMapIndex = mapIndex;

            EnsureMapCardStructure(btnMapResearchLab, "KHUYÊN DÙNG");
            EnsureMapCardStructure(btnMapSchool, "THỬ THÁCH");

            // Chuyển viền sáng Selection_Outline và badge "ĐÃ CHỌN" sang đúng thẻ map
            ApplyMapCardState(btnMapResearchLab, isSelected: mapIndex == 0, defaultBadgeText: "KHUYÊN DÙNG");
            ApplyMapCardState(btnMapSchool, isSelected: mapIndex == 1, defaultBadgeText: "THỬ THÁCH");

            if (mapSelectionUI != null)
            {
                mapSelectionUI.SelectedMapIndex = mapIndex;
            }

            if (mapToggle != null)
            {
                mapToggle.SetMapIndexVisualOnly(mapIndex);
            }

            // Đảm bảo phía Client vẫn giữ nguyên trạng thái khóa tương tác (interactable = false)
            // để Client không tự bấm phá chọn map của Host
            bool host = IsHost;
            if (btnMapResearchLab != null)
            {
                btnMapResearchLab.interactable = host;
            }
            if (btnMapSchool != null)
            {
                btnMapSchool.interactable = host;
            }

            if (host)
            {
                Debug.Log($"<color=#00F5FF>[LobbyUIBridge] Host đã chọn Bản đồ {mapIndex + 1} (SelectedMapIndex = {mapIndex})</color>");
                BroadcastMapSelection(mapIndex);
            }
            else
            {
                Debug.Log($"<color=#00F5FF>[LobbyUIBridge] Client đã đồng bộ hiển thị Bản đồ {mapIndex + 1} từ Host</color>");
            }
        }

        private void BroadcastMapSelection(int mapIndex)
        {
            NetworkRunner runner = (networkManager != null && networkManager.runner != null && networkManager.runner.IsRunning)
                ? networkManager.runner
                : registeredRunner;

            if (runner != null && runner.IsRunning && runner.IsServer)
            {
                var key = ReliableKey.FromInts(1337, 0, 0, 0);
                byte[] payload = new byte[] { (byte)mapIndex };
                foreach (var p in runner.ActivePlayers)
                {
                    if (p != runner.LocalPlayer)
                    {
                        try
                        {
                            runner.SendReliableDataToPlayer(p, key, payload);
                            Debug.Log($"<color=#00F5FF>[LobbyUIBridge] Host đã phát sóng map {mapIndex + 1} tới Player {p.PlayerId} qua Photon ReliableData.</color>");
                        }
                        catch (Exception ex)
                        {
                            Debug.LogWarning($"[LobbyUIBridge] SendReliableDataToPlayer lỗi: {ex.Message}");
                        }
                    }
                }
            }

            var activeLobbyPlayers = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            if (activeLobbyPlayers != null)
            {
                foreach (var lp in activeLobbyPlayers)
                {
                    if (lp.Object != null && lp.Object.HasStateAuthority)
                    {
                        lp.SelectedMapIndex = mapIndex;
                        lp.RpcSyncSelectedMap(mapIndex);
                        break;
                    }
                }
            }
        }

        private void SyncMapSelectionFromHost()
        {
            if (IsHost) return;

            // Luôn đảm bảo Client bị khóa tương tác
            if (btnMapResearchLab != null && btnMapResearchLab.interactable)
                btnMapResearchLab.interactable = false;

            if (btnMapSchool != null && btnMapSchool.interactable)
                btnMapSchool.interactable = false;

            var hostPlayer = LobbyPlayer3D.GetHostPlayer();
            if (hostPlayer != null && hostPlayer.SelectedMapIndex != lastSyncedMapIndex)
            {
                UpdateMapSelectionVisual(hostPlayer.SelectedMapIndex);
            }
            else if (mapSelectionUI != null && mapSelectionUI.SelectedMapIndex != lastSyncedMapIndex)
            {
                UpdateMapSelectionVisual(mapSelectionUI.SelectedMapIndex);
            }
        }

        #endregion

        #region Ready & Start Game Logic

        private void OnReadyOrStartClicked()
        {
            if (IsHost)
            {
                StartGameAsHost();
            }
            else
            {
                ToggleClientReady();
            }
        }

        private void StartGameAsHost()
        {
            Debug.Log("<color=#00FF88>[LobbyUIBridge] Host nhấn BẮT ĐẦU TRẬN!</color>");

            // [TẠM TẮT ĐỂ TEST - MỞ LẠI KHI CẦN] Quy tắc tối thiểu 4 người chơi
            /*
            int activeCount = GetActivePlayerCount();
            if (activeCount < 4)
            {
                Debug.LogWarning($"[LobbyUIBridge] Không thể bắt đầu: Phòng mới có {activeCount}/4 người chơi!");
                ShowToast("Cần tối thiểu 4 người chơi để bắt đầu trận đấu!");
                if (btnReady != null) btnReady.interactable = true;
                UpdateReadyButtonVisuals();
                return;
            }
            */

            // Kiểm tra toàn bộ người chơi khác đã Sẵn sàng chưa
            if (!CheckAllClientsReady())
            {
                Debug.LogWarning("[LobbyUIBridge] Không thể bắt đầu: Vẫn còn người chơi chưa Sẵn sàng!");
                ShowToast("Vẫn còn người chơi đang chuẩn bị!");
                if (btnReady != null) btnReady.interactable = true;
                UpdateReadyButtonVisuals();
                return;
            }

            if (btnReady != null)
                btnReady.interactable = false;

            if (txtReady != null)
                txtReady.text = "ĐANG TẢI TRẬN...";

            if (lobbyUIManager != null)
            {
                lobbyUIManager.OnStartGameClicked();
                return;
            }

            if (networkManager == null)
            {
                networkManager = NetWorkManager.Instance ?? UnityEngine.Object.FindAnyObjectByType<NetWorkManager>();
            }

            if (networkManager == null)
            {
                Debug.LogError("[LobbyUIBridge] Không tìm thấy NetWorkManager!");
                if (btnReady != null) btnReady.interactable = true;
                if (txtReady != null) txtReady.text = "BẮT ĐẦU TRẬN";
                return;
            }

            // Case 1: Runner is already active
            if (networkManager.runner != null && networkManager.runner.IsRunning)
            {
                if (!networkManager.runner.IsServer)
                {
                    Debug.LogWarning("[LobbyUIBridge] Chỉ Host mới có quyền bắt đầu trận!");
                    if (btnReady != null) btnReady.interactable = true;
                    if (txtReady != null) txtReady.text = "BẮT ĐẦU TRẬN";
                    return;
                }

                ExecuteHostSceneLoad();
                return;
            }

            // Case 2: Runner not running yet -> Auto start host with room code and load scene when ready
            string codeToUse = !string.IsNullOrEmpty(currentRoomCode) ? currentRoomCode : "OUT-" + UnityEngine.Random.Range(1000, 9999);
            currentRoomCode = codeToUse;

            Action<string> onCreatedHandler = null;
            onCreatedHandler = (code) =>
            {
                networkManager.OnRoomCreated -= onCreatedHandler;
                ExecuteHostSceneLoad();
            };
            networkManager.OnRoomCreated += onCreatedHandler;

            Action<string> onFailedHandler = null;
            onFailedHandler = (err) =>
            {
                networkManager.OnHostFailed -= onFailedHandler;
                Debug.LogError($"[LobbyUIBridge] Khởi động host thất bại: {err}");
                if (btnReady != null) btnReady.interactable = true;
                if (txtReady != null) txtReady.text = "BẮT ĐẦU TRẬN";
            };
            networkManager.OnHostFailed += onFailedHandler;

            networkManager.StartHostWithCode(codeToUse);
        }

        private void ExecuteHostSceneLoad()
        {
            if (networkManager == null || networkManager.runner == null || !networkManager.runner.IsRunning)
            {
                Debug.LogError("[LobbyUIBridge] Runner không khả dụng để tải Scene!");
                if (btnReady != null) btnReady.interactable = true;
                if (txtReady != null) txtReady.text = "BẮT ĐẦU TRẬN";
                return;
            }

            if (!networkManager.runner.IsServer)
            {
                Debug.LogWarning("[LobbyUIBridge] Chỉ Server/Host mới có quyền chuyển Scene!");
                if (btnReady != null) btnReady.interactable = true;
                if (txtReady != null) txtReady.text = "BẮT ĐẦU TRẬN";
                return;
            }

            RoleAssigner.AutoAssignRoles(networkManager.runner);

            int sceneIndex = ResolveGameplaySceneIndex();
            if (sceneIndex == -1)
            {
                Debug.LogError("[LobbyUIBridge] Không tìm thấy scene gameplay hợp lệ trong Build Settings!");
                if (btnReady != null) btnReady.interactable = true;
                if (txtReady != null) txtReady.text = "BẮT ĐẦU TRẬN";
                return;
            }

            string scenePath = UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(sceneIndex);
            Debug.Log($"<color=#00FFA3>[LobbyUIBridge] Tải màn chơi {scenePath} (Index={sceneIndex})...</color>");
            networkManager.runner.LoadScene(SceneRef.FromIndex(sceneIndex));
        }

        private int ResolveGameplaySceneIndex()
        {
            string scenePath = mapSelectionUI != null && mapSelectionUI.CurrentMap != null
                ? mapSelectionUI.CurrentMap.ScenePath
                : MapDatabase.GetMap(0).ScenePath;

            int sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath(scenePath);
            if (sceneIndex != -1) return sceneIndex;

            sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Dat/Map bio 1.unity");
            if (sceneIndex != -1) return sceneIndex;

            sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Dat/Map1_MedicalFacility.unity");
            if (sceneIndex != -1) return sceneIndex;

            sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Trieu/Map1_MedicalFacility.unity");
            if (sceneIndex != -1) return sceneIndex;

            sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Map1_MedicalFacility.unity");
            if (sceneIndex != -1) return sceneIndex;

            sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Trieu/Map2_BioResearch.unity");
            if (sceneIndex != -1) return sceneIndex;

            sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Trieu/V2/Map_bio_1.unity");
            if (sceneIndex != -1) return sceneIndex;

            int sceneCount = UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings;
            for (int i = 0; i < sceneCount; i++)
            {
                string path = UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(i);
                if (path.Contains("Map_bio") || path.Contains("Map bio")
                    || path.Contains("Map1") || path.Contains("Medical")
                    || path.Contains("GameScene") || path.Contains("BioResearch"))
                {
                    return i;
                }
            }

            return -1;
        }

        private void ToggleClientReady()
        {
            isClientReady = !isClientReady;
            Debug.Log($"<color=#00F5FF>[LobbyUIBridge] Trạng thái Client Ready: {isClientReady}</color>");

            // Đồng bộ sang Fusion Networked Object nếu có
            var activeLobbyPlayers = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            if (activeLobbyPlayers != null)
            {
                foreach (var lp in activeLobbyPlayers)
                {
                    if (lp.Object != null && lp.Object.HasInputAuthority)
                    {
                        lp.IsReady = isClientReady;
                        break;
                    }
                }
            }

            RefreshPlayerListUI();
        }

        private int GetActivePlayerCount()
        {
            if (networkManager != null && networkManager.runner != null && networkManager.runner.IsRunning)
            {
                return new List<PlayerRef>(networkManager.runner.ActivePlayers).Count;
            }
            return 1;
        }

        private bool CheckAllClientsReady()
        {
            if (networkManager == null || networkManager.runner == null || !networkManager.runner.IsRunning) return true;

            var activeLobbyPlayers = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);
            if (activeLobbyPlayers == null || activeLobbyPlayers.Length == 0) return true;

            foreach (var lp in activeLobbyPlayers)
            {
                if (lp != null && lp.Object != null)
                {
                    bool isHost = lp.Object.HasStateAuthority || (networkManager.runner.IsServer && lp.Object.InputAuthority == networkManager.runner.LocalPlayer);
                    if (!isHost && !lp.IsReady)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        public void UpdateReadyButtonVisuals()
        {
            UpdateHostPrivileges();
        }

        #endregion


        #region Setup Helper for Editor

        public void SetupReferences(
            GameObject menuModal,
            GameObject room,
            Button createRoomBtn,
            TMP_InputField roomCodeInput,
            Button joinRoomBtn,
            TextMeshProUGUI menuStatusTxt,
            Button testDirectBtn,
            Button exitRoomBtn,
            TextMeshProUGUI roomCodeText,
            Button copyBtn,
            Button readyBtn,
            TextMeshProUGUI readyTxt,
            Button map1Btn,
            Button map2Btn,
            LobbyMapSelectionToggle toggle,
            Button settingsBtn,
            List<PlayerSlotUI> slots,
            GameObject roomActionsPanel = null,
            Button createRoomActionBtn = null,
            TMP_InputField joinCodeInput = null,
            Button joinRoomActionBtn = null,
            GameObject roomCodeArea = null,
            LobbySettingsModal settings = null)
        {
            panelMenuModal = menuModal;
            panelRoom = room;

            btnCreateRoom = createRoomBtn;
            inputRoomCode = roomCodeInput;
            btnJoinRoom = joinRoomBtn;
            txtMenuStatus = menuStatusTxt;

            btnExitRoom = exitRoomBtn;
            txtRoomCode = roomCodeText;
            btnCopyRoomCode = copyBtn;
            btnReady = readyBtn;
            txtReady = readyTxt;
            btnMapResearchLab = map1Btn;
            btnMapSchool = map2Btn;
            mapToggle = toggle;
            btnSettings = settingsBtn;
            if (settings != null) settingsModal = settings;
            playerSlots = slots;

            panelRoomActions = roomActionsPanel;
            btnCreateRoomAction = createRoomActionBtn;
            inputJoinCode = joinCodeInput;
            btnJoinRoomAction = joinRoomActionBtn;
            areaRoomCode = roomCodeArea;

            ResolveReferences();
        }

        #endregion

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