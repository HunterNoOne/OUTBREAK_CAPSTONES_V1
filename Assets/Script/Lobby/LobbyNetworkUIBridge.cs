using System;
using System.Collections;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Cầu nối điều khiển logic mạng (Networking), luồng Tạo / Vào phòng trực tiếp trên sảnh (Direct Room Actions)
    /// và đồng bộ trạng thái phòng (Room State, Map Selection 2 chiều, Player Slots) cho [NEW]_Canvas_Lobby.
    /// Tích hợp đầy đủ từ logic mẫu của Trieu_LobbyScene và LobbyUIManager.
    /// </summary>
    public class LobbyNetworkUIBridge : MonoBehaviour, INetworkRunnerCallbacks
    {
        [Header("Network & Scene Managers")]
        [SerializeField] private NetWorkManager networkManager;
        [SerializeField] private LobbyUIManager lobbyUIManager;
        [SerializeField] private MapSelectionUI mapSelectionUI;

        [Header("Panels")]
        [SerializeField] private GameObject panelMenuModal;
        [SerializeField] private GameObject panelRoom;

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
        [SerializeField] private Button btnTestDirectRoom;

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

        private bool isMockMode = false;
        private bool isClientReady = false;
        private int lastSyncedMapIndex = 0;
        private string currentRoomCode = "OUT-2026";
        private float playerPollTimer = 0f;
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
                isMockMode = false;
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
            // Cưỡng chế Canvas luôn mở và con trỏ chuột luôn tự do
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            Canvas canvas = GetComponent<Canvas>();
            if (canvas != null && !canvas.enabled) canvas.enabled = true;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            DisableLobbyMovementAndCrosshair();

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

        private void DisableLobbyMovementAndCrosshair()
        {
            // Vô hiệu hóa CharacterController trên mọi nhân vật trong sảnh chờ để đứng yên trên bục
            var charControllers = FindObjectsByType<CharacterController>(FindObjectsSortMode.None);
            foreach (var cc in charControllers)
            {
                if (cc != null && cc.enabled)
                {
                    cc.enabled = false;
                }
            }

            // Vô hiệu hóa PlayerCamera để giải phóng góc nhìn và con trỏ chuột
            var cameras = FindObjectsByType<PlayerCamera>(FindObjectsSortMode.None);
            foreach (var cam in cameras)
            {
                if (cam != null && cam.enabled)
                {
                    cam.enabled = false;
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

            // Slots
            if (playerSlots == null || playerSlots.Count == 0)
            {
                Transform list = root.Find("Panel_PlayerList");
                if (list != null)
                {
                    playerSlots = new List<PlayerSlotUI>();
                    for (int i = 0; i < 4; i++)
                    {
                        Transform st = list.Find($"Slot_{i}");
                        if (st != null)
                        {
                            playerSlots.Add(new PlayerSlotUI
                            {
                                rootSlot = st.gameObject,
                                txtPlayerName = st.Find("Txt_PlayerName")?.GetComponent<TextMeshProUGUI>(),
                                txtStatus = st.Find("Txt_Status")?.GetComponent<TextMeshProUGUI>(),
                                imgAvatar = st.Find("Img_Avatar")?.GetComponent<Image>(),
                                imgPing = st.Find("Img_PingIcon")?.GetComponent<Image>(),
                                badgeHost = st.Find("Badge_Host")?.gameObject
                            });
                        }
                    }
                }
            }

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

            if (btnTestDirectRoom != null)
            {
                btnTestDirectRoom.onClick.RemoveListener(OpenTestRoomDirectly);
                btnTestDirectRoom.onClick.AddListener(OpenTestRoomDirectly);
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
            if (btnTestDirectRoom != null) btnTestDirectRoom.onClick.RemoveListener(OpenTestRoomDirectly);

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
            EnsureMapCardStructure(btnMapResearchLab, "KHUYÊN DÙNG");
            EnsureMapCardStructure(btnMapSchool, "THỬ THÁCH");

            // Toggles
            if (panelRoomActions != null) panelRoomActions.SetActive(!inRoom);
            if (areaRoomCode != null) areaRoomCode.SetActive(inRoom);
            if (btnExitRoom != null) btnExitRoom.gameObject.SetActive(inRoom);
            if (btnReady != null) btnReady.gameObject.SetActive(inRoom);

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
            for (int i = 0; i < playerSlots.Count; i++)
            {
                var slot = playerSlots[i];
                if (slot == null) continue;

                if (slot.txtPlayerName != null)
                {
                    slot.txtPlayerName.text = "Chưa vào phòng";
                    slot.txtPlayerName.color = new Color(0.6f, 0.7f, 0.8f, 0.6f);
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

                if (slot.imgPing != null)
                {
                    slot.imgPing.color = new Color(0.3f, 0.4f, 0.5f, 0.3f);
                }
            }
        }

        #endregion

        #region Ensure Structure Dynamically (Panel_RoomActions & Map Cards)

        public void EnsurePanelRoomActions()
        {
            Transform root = panelRoom != null ? panelRoom.transform : transform;
            Transform existing = root.Find("Panel_RoomActions") ?? transform.Find("Panel_RoomActions");
            if (existing != null)
            {
                panelRoomActions = existing.gameObject;
                RectTransform exRect = panelRoomActions.GetComponent<RectTransform>();
                if (exRect != null)
                {
                    exRect.anchoredPosition = new Vector2(60f, -95f);
                    exRect.sizeDelta = new Vector2(360f, 42f);
                }

                Image exBg = panelRoomActions.GetComponent<Image>();
                if (exBg != null)
                {
                    exBg.color = new Color(0.027f, 0.082f, 0.125f, 0.85f); // #071520
                }

                btnCreateRoomAction = panelRoomActions.transform.Find("Btn_CreateRoom")?.GetComponent<Button>();
                if (btnCreateRoomAction != null)
                {
                    RectTransform cbR = btnCreateRoomAction.GetComponent<RectTransform>();
                    if (cbR != null)
                    {
                        cbR.anchoredPosition = new Vector2(6f, 0f);
                        cbR.sizeDelta = new Vector2(105f, 30f);
                    }
                    Image cbI = btnCreateRoomAction.GetComponent<Image>();
                    if (cbI != null) cbI.color = new Color(0.12f, 0.72f, 0.48f, 0.95f); // Emerald Ready Green

                    btnCreateRoomAction.onClick.RemoveListener(OnCreateRoomClicked);
                    btnCreateRoomAction.onClick.AddListener(OnCreateRoomClicked);
                }

                Transform divT = panelRoomActions.transform.Find("Divider");
                if (divT != null)
                {
                    RectTransform divR = divT.GetComponent<RectTransform>();
                    if (divR != null)
                    {
                        divR.anchoredPosition = new Vector2(118f, 0f);
                        divR.sizeDelta = new Vector2(1.2f, 20f);
                    }
                    Image divI = divT.GetComponent<Image>();
                    if (divI != null) divI.color = new Color(0.0f, 0.90f, 1.0f, 0.35f);
                }

                inputJoinCode = panelRoomActions.transform.Find("Input_JoinCode")?.GetComponent<TMP_InputField>();
                if (inputJoinCode != null)
                {
                    RectTransform inR = inputJoinCode.GetComponent<RectTransform>();
                    if (inR != null)
                    {
                        inR.anchoredPosition = new Vector2(125f, 0f);
                        inR.sizeDelta = new Vector2(178f, 30f);
                    }
                    Image inI = inputJoinCode.GetComponent<Image>();
                    if (inI != null) inI.color = Color.clear; // Nền hoàn toàn trong suốt

                    if (inputJoinCode.placeholder is TextMeshProUGUI phT)
                    {
                        phT.text = "NHẬP MÃ...";
                        phT.fontSize = 11.5f;
                        phT.alignment = TextAlignmentOptions.Center;
                        phT.color = new Color(0.45f, 0.65f, 0.75f, 0.55f);
                    }
                    if (inputJoinCode.textComponent != null)
                    {
                        inputJoinCode.textComponent.fontSize = 13.5f;
                        inputJoinCode.textComponent.alignment = TextAlignmentOptions.Center;
                        inputJoinCode.textComponent.color = new Color(0f, 0.90f, 1f, 1f);
                    }
                }

                btnJoinRoomAction = panelRoomActions.transform.Find("Btn_JoinRoom")?.GetComponent<Button>();
                if (btnJoinRoomAction != null)
                {
                    RectTransform jbR = btnJoinRoomAction.GetComponent<RectTransform>();
                    if (jbR != null)
                    {
                        jbR.anchorMin = new Vector2(1f, 0.5f);
                        jbR.anchorMax = new Vector2(1f, 0.5f);
                        jbR.pivot = new Vector2(1f, 0.5f);
                        jbR.anchoredPosition = new Vector2(-6f, 0f);
                        jbR.sizeDelta = new Vector2(44f, 30f);
                    }
                    Image jbI = btnJoinRoomAction.GetComponent<Image>();
                    if (jbI != null) jbI.color = new Color(0.0f, 0.72f, 0.85f, 0.95f);

                    btnJoinRoomAction.onClick.RemoveListener(OnJoinRoomClicked);
                    btnJoinRoomAction.onClick.AddListener(OnJoinRoomClicked);
                }
                return;
            }

            // Tạo động Panel_RoomActions (Chuẩn phong cách Sci-Fi Glassmorphism 360x42)
            GameObject actionsObj = new GameObject("Panel_RoomActions", typeof(RectTransform));
            actionsObj.transform.SetParent(root, false);
            panelRoomActions = actionsObj;

            RectTransform rect = actionsObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(60f, -95f);
            rect.sizeDelta = new Vector2(360f, 42f);

            Image bg = actionsObj.AddComponent<Image>();
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.027f, 0.082f, 0.125f, 0.85f); // #071520 kính mờ

            // 1. Nút Tạo Phòng (Capsule, xanh ngọc neon / xanh lá cùng tone nút Bắt đầu trận)
            GameObject createBtnObj = new GameObject("Btn_CreateRoom", typeof(RectTransform));
            createBtnObj.transform.SetParent(actionsObj.transform, false);
            RectTransform cbRect = createBtnObj.GetComponent<RectTransform>();
            cbRect.anchorMin = new Vector2(0f, 0.5f);
            cbRect.anchorMax = new Vector2(0f, 0.5f);
            cbRect.pivot = new Vector2(0f, 0.5f);
            cbRect.anchoredPosition = new Vector2(6f, 0f);
            cbRect.sizeDelta = new Vector2(105f, 30f);

            Image cbImg = createBtnObj.AddComponent<Image>();
            cbImg.type = Image.Type.Sliced;
            cbImg.color = new Color(0.12f, 0.72f, 0.48f, 0.95f); // Emerald Ready Green

            btnCreateRoomAction = createBtnObj.AddComponent<Button>();
            btnCreateRoomAction.targetGraphic = cbImg;
            ColorBlock cbColors = btnCreateRoomAction.colors;
            cbColors.normalColor = Color.white;
            cbColors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            cbColors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btnCreateRoomAction.colors = cbColors;
            createBtnObj.AddComponent<UIButtonHoverEffect>();

            GameObject cbTxtObj = new GameObject("Text", typeof(RectTransform));
            cbTxtObj.transform.SetParent(createBtnObj.transform, false);
            RectTransform cbtRect = cbTxtObj.GetComponent<RectTransform>();
            cbtRect.anchorMin = Vector2.zero;
            cbtRect.anchorMax = Vector2.one;
            cbtRect.offsetMin = Vector2.zero;
            cbtRect.offsetMax = Vector2.zero;
            TextMeshProUGUI cbTxt = cbTxtObj.AddComponent<TextMeshProUGUI>();
            cbTxt.text = "TẠO PHÒNG";
            cbTxt.fontSize = 12f;
            cbTxt.fontStyle = FontStyles.Bold;
            cbTxt.color = Color.white;
            cbTxt.alignment = TextAlignmentOptions.Center;
            cbTxt.textWrappingMode = TextWrappingModes.NoWrap;

            // 2. Vạch ngăn cách mỏng màu cyan mờ
            GameObject dividerObj = new GameObject("Divider", typeof(RectTransform));
            dividerObj.transform.SetParent(actionsObj.transform, false);
            RectTransform divRect = dividerObj.GetComponent<RectTransform>();
            divRect.anchorMin = new Vector2(0f, 0.5f);
            divRect.anchorMax = new Vector2(0f, 0.5f);
            divRect.pivot = new Vector2(0.5f, 0.5f);
            divRect.anchoredPosition = new Vector2(118f, 0f);
            divRect.sizeDelta = new Vector2(1.2f, 20f);
            Image divImg = dividerObj.AddComponent<Image>();
            divImg.color = new Color(0.0f, 0.90f, 1.0f, 0.35f);
            divImg.raycastTarget = false;

            // 3. Input Mã Phòng: Nền hoàn toàn trong suốt, chữ in hoa căn giữa, placeholder "NHẬP MÃ..."
            GameObject inputObj = new GameObject("Input_JoinCode", typeof(RectTransform));
            inputObj.transform.SetParent(actionsObj.transform, false);
            RectTransform inRect = inputObj.GetComponent<RectTransform>();
            inRect.anchorMin = new Vector2(0f, 0.5f);
            inRect.anchorMax = new Vector2(0f, 0.5f);
            inRect.pivot = new Vector2(0f, 0.5f);
            inRect.anchoredPosition = new Vector2(125f, 0f);
            inRect.sizeDelta = new Vector2(178f, 30f);

            Image inImg = inputObj.AddComponent<Image>();
            inImg.color = Color.clear; // Nền hoàn toàn trong suốt

            inputJoinCode = inputObj.AddComponent<TMP_InputField>();
            inputJoinCode.characterLimit = 8;
            inputJoinCode.characterValidation = TMP_InputField.CharacterValidation.Alphanumeric;

            // Placeholder Text
            GameObject phObj = new GameObject("Placeholder", typeof(RectTransform));
            phObj.transform.SetParent(inputObj.transform, false);
            RectTransform phRect = phObj.GetComponent<RectTransform>();
            phRect.anchorMin = Vector2.zero;
            phRect.anchorMax = Vector2.one;
            phRect.offsetMin = new Vector2(4f, 0f);
            phRect.offsetMax = new Vector2(-4f, 0f);
            TextMeshProUGUI phTxt = phObj.AddComponent<TextMeshProUGUI>();
            phTxt.text = "NHẬP MÃ...";
            phTxt.fontSize = 11.5f;
            phTxt.fontStyle = FontStyles.Italic;
            phTxt.color = new Color(0.45f, 0.65f, 0.75f, 0.55f);
            phTxt.alignment = TextAlignmentOptions.Center;
            inputJoinCode.placeholder = phTxt;

            // Text
            GameObject txtAreaObj = new GameObject("Text", typeof(RectTransform));
            txtAreaObj.transform.SetParent(inputObj.transform, false);
            RectTransform taRect = txtAreaObj.GetComponent<RectTransform>();
            taRect.anchorMin = Vector2.zero;
            taRect.anchorMax = Vector2.one;
            taRect.offsetMin = new Vector2(4f, 0f);
            taRect.offsetMax = new Vector2(-4f, 0f);
            TextMeshProUGUI inText = txtAreaObj.AddComponent<TextMeshProUGUI>();
            inText.fontSize = 13.5f;
            inText.fontStyle = FontStyles.Bold;
            inText.color = new Color(0f, 0.90f, 1f, 1f);
            inText.alignment = TextAlignmentOptions.Center;
            inputJoinCode.textComponent = inText;

            // 4. Nút Vào Phòng: Nút nhỏ bo góc phải có chữ "VÀO", màu neon đồng bộ
            GameObject joinBtnObj = new GameObject("Btn_JoinRoom", typeof(RectTransform));
            joinBtnObj.transform.SetParent(actionsObj.transform, false);
            RectTransform jbRect = joinBtnObj.GetComponent<RectTransform>();
            jbRect.anchorMin = new Vector2(1f, 0.5f);
            jbRect.anchorMax = new Vector2(1f, 0.5f);
            jbRect.pivot = new Vector2(1f, 0.5f);
            jbRect.anchoredPosition = new Vector2(-6f, 0f);
            jbRect.sizeDelta = new Vector2(44f, 30f);

            Image jbImg = joinBtnObj.AddComponent<Image>();
            jbImg.type = Image.Type.Sliced;
            jbImg.color = new Color(0.0f, 0.72f, 0.85f, 0.95f); // Cyan neon

            btnJoinRoomAction = joinBtnObj.AddComponent<Button>();
            btnJoinRoomAction.targetGraphic = jbImg;
            ColorBlock jbColors = btnJoinRoomAction.colors;
            jbColors.normalColor = Color.white;
            jbColors.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
            jbColors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btnJoinRoomAction.colors = jbColors;
            joinBtnObj.AddComponent<UIButtonHoverEffect>();

            GameObject jbTxtObj = new GameObject("Text", typeof(RectTransform));
            jbTxtObj.transform.SetParent(joinBtnObj.transform, false);
            RectTransform jbtRect = jbTxtObj.GetComponent<RectTransform>();
            jbtRect.anchorMin = Vector2.zero;
            jbtRect.anchorMax = Vector2.one;
            jbtRect.offsetMin = Vector2.zero;
            jbtRect.offsetMax = Vector2.zero;
            TextMeshProUGUI jbTxt = jbTxtObj.AddComponent<TextMeshProUGUI>();
            jbTxt.text = "VÀO";
            jbTxt.fontSize = 12f;
            jbTxt.fontStyle = FontStyles.Bold;
            jbTxt.color = Color.white;
            jbTxt.alignment = TextAlignmentOptions.Center;
            jbTxt.textWrappingMode = TextWrappingModes.NoWrap;

            // Wire Listeners
            btnCreateRoomAction.onClick.AddListener(OnCreateRoomClicked);
            btnJoinRoomAction.onClick.AddListener(OnJoinRoomClicked);
        }

        public void EnsureMapCardStructure(Button btn, string defaultBadgeText)
        {
            if (btn == null) return;
            btn.transition = Selectable.Transition.None;

            // Đảm bảo nền card giữ nguyên màu chuẩn, không bị ám cyan
            Image cardBg = btn.GetComponent<Image>();
            if (cardBg != null)
            {
                cardBg.color = Color.white;
            }

            // Dọn dẹp viền đặc cũ che mất ảnh thumbnail nếu có
            Transform oldBorder = btn.transform.Find("Selection_Border");
            if (oldBorder != null && oldBorder.Find("Edge_Top") == null)
            {
                Destroy(oldBorder.gameObject);
                oldBorder = null;
            }
            Transform oldHighlight = btn.transform.Find("Border_Highlight");
            if (oldHighlight != null && oldHighlight.Find("Edge_Top") == null)
            {
                Destroy(oldHighlight.gameObject);
                oldHighlight = null;
            }

            // Đảm bảo Image_Thumbnail không bao giờ bị đổi màu và gán sprite sạch
            Transform thumbT = btn.transform.Find("Image_Thumbnail");
            if (thumbT != null)
            {
                Image thumbImg = thumbT.GetComponent<Image>();
                if (thumbImg != null)
                {
                    thumbImg.color = Color.white;
                    if (btn == btnMapResearchLab || btn.name.Contains("ResearchLab"))
                    {
                        Sprite cleanSprite = Resources.Load<Sprite>("UI/Map1_Thumbnail_Clean") ?? Resources.Load<Sprite>("UI/spr_map1_thumb");
                        if (cleanSprite != null)
                        {
                            thumbImg.sprite = cleanSprite;
                        }
                    }
                }
            }

            // Đảm bảo Selection_Outline với 4 cạnh mỏng (ruột rỗng 100% trong suốt)
            Transform outlineT = btn.transform.Find("Selection_Outline");
            if (outlineT == null)
            {
                GameObject outlineObj = new GameObject("Selection_Outline", typeof(RectTransform));
                outlineObj.transform.SetParent(btn.transform, false);
                RectTransform outRect = outlineObj.GetComponent<RectTransform>();
                outRect.anchorMin = Vector2.zero;
                outRect.anchorMax = Vector2.one;
                outRect.offsetMin = Vector2.zero;
                outRect.offsetMax = Vector2.zero;

                Color outlineColor = new Color(0.0f, 0.96f, 1.0f, 1.0f); // Neon Cyan

                CreateCardEdgeLine(outlineObj.transform, "Edge_Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 3.5f), outlineColor);
                CreateCardEdgeLine(outlineObj.transform, "Edge_Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 3.5f), outlineColor);
                CreateCardEdgeLine(outlineObj.transform, "Edge_Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(3.5f, 0f), outlineColor);
                CreateCardEdgeLine(outlineObj.transform, "Edge_Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(3.5f, 0f), outlineColor);

                outlineT = outlineObj.transform;
            }

            // Đảm bảo Badge hiển thị
            Transform badgeT = btn.transform.Find("Badge");
            if (badgeT == null)
            {
                Transform legacyBadge = btn.transform.Find("Badge_Default") ?? btn.transform.Find("Badge_Selected");
                if (legacyBadge != null)
                {
                    legacyBadge.name = "Badge";
                    badgeT = legacyBadge;
                }
                else
                {
                    GameObject badgeObj = new GameObject("Badge", typeof(RectTransform));
                    badgeObj.transform.SetParent(btn.transform, false);
                    RectTransform bRect = badgeObj.GetComponent<RectTransform>();
                    bRect.anchorMin = new Vector2(1f, 1f);
                    bRect.anchorMax = new Vector2(1f, 1f);
                    bRect.pivot = new Vector2(1f, 1f);
                    bRect.anchoredPosition = new Vector2(-10f, -10f);
                    bRect.sizeDelta = new Vector2(96f, 24f);

                    Image bImg = badgeObj.AddComponent<Image>();
                    bImg.type = Image.Type.Sliced;
                    bImg.color = new Color(0.08f, 0.14f, 0.22f, 0.85f);
                    bImg.raycastTarget = false;

                    GameObject bTxtObj = new GameObject("Text", typeof(RectTransform));
                    bTxtObj.transform.SetParent(badgeObj.transform, false);
                    RectTransform btRect = bTxtObj.GetComponent<RectTransform>();
                    btRect.anchorMin = Vector2.zero;
                    btRect.anchorMax = Vector2.one;
                    btRect.offsetMin = Vector2.zero;
                    btRect.offsetMax = Vector2.zero;

                    TextMeshProUGUI btTxt = bTxtObj.AddComponent<TextMeshProUGUI>();
                    btTxt.text = defaultBadgeText;
                    btTxt.fontSize = 11;
                    btTxt.fontStyle = FontStyles.Bold;
                    btTxt.color = new Color(0.7f, 0.8f, 0.9f, 0.85f);
                    btTxt.alignment = TextAlignmentOptions.Center;
                    btTxt.textWrappingMode = TextWrappingModes.NoWrap;

                    badgeT = badgeObj.transform;
                }
            }
        }

        private static void CreateCardEdgeLine(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 size, Color color)
        {
            GameObject edge = new GameObject(name, typeof(RectTransform));
            edge.transform.SetParent(parent, false);
            RectTransform r = edge.GetComponent<RectTransform>();
            r.anchorMin = aMin;
            r.anchorMax = aMax;
            r.pivot = pivot;
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = size;
            Image img = edge.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        private void ApplyMapCardState(Button btn, bool isSelected, string defaultBadgeText)
        {
            if (btn == null) return;
            btn.transition = Selectable.Transition.None;

            // 1. Viền sáng Selection_Outline (4 cạnh, ruột rỗng trong suốt)
            Transform outlineT = btn.transform.Find("Selection_Outline") ?? btn.transform.Find("Selection_Border");
            if (outlineT != null)
            {
                outlineT.gameObject.SetActive(isSelected);
            }

            // 2. Bảo vệ ảnh Thumbnail: Luôn giữ nguyên màu trắng, không đổi màu
            Transform thumbT = btn.transform.Find("Image_Thumbnail");
            if (thumbT != null)
            {
                Image thumbImg = thumbT.GetComponent<Image>();
                if (thumbImg != null)
                {
                    thumbImg.color = Color.white;
                }
            }

            // 3. Bảo vệ nền Card_Background: Luôn giữ Color.white để hiển thị sprite tối chuẩn
            Image mainImg = btn.GetComponent<Image>();
            if (mainImg != null)
            {
                mainImg.color = Color.white;
            }

            // 4. Badge: Cập nhật text và màu nền badge
            Transform badgeT = btn.transform.Find("Badge");
            if (badgeT != null)
            {
                TextMeshProUGUI txt = badgeT.GetComponentInChildren<TextMeshProUGUI>(true);
                if (txt != null)
                {
                    txt.text = isSelected ? "ĐÃ CHỌN" : defaultBadgeText;
                    txt.color = isSelected ? Color.white : new Color(0.7f, 0.8f, 0.9f, 0.85f);
                }

                Image bImg = badgeT.GetComponent<Image>();
                if (bImg != null)
                {
                    bImg.color = isSelected ? new Color(0.0f, 0.75f, 0.85f, 0.95f) : new Color(0.08f, 0.14f, 0.22f, 0.85f);
                }
            }

            // Hỗ trợ cả cấu trúc 2 badge riêng biệt nếu có trong scene
            Transform badgeSelT = btn.transform.Find("Badge_Selected");
            if (badgeSelT != null) badgeSelT.gameObject.SetActive(isSelected);
            Transform badgeDefT = btn.transform.Find("Badge_Default");
            if (badgeDefT != null) badgeDefT.gameObject.SetActive(!isSelected);
        }

        #endregion

        #region Actions: Tạo & Vào Phòng (Direct & Modal)

        public void OnCreateRoomClicked()
        {
            isMockMode = false;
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
            isMockMode = false;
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

        public void OpenTestRoomDirectly()
        {
            isMockMode = true;
            currentRoomCode = "OUT-2026";
            SetLobbyState(true, "OUT-2026");
            Debug.Log("<color=#00FFA3><b>[LobbyUIBridge]</b> Đã vào phòng thành công! Toàn bộ quyền Host được bật để kiểm tra giao diện.</color>");
        }

        public void OnExitRoomClicked()
        {
            Debug.Log("<color=#FFD700>[LobbyUIBridge] Thoát phòng, quay lại trạng thái Chưa Vào Phòng.</color>");
            isMockMode = false;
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
        public void OnConnectedToServer(NetworkRunner runner)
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
        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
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
                if (isMockMode) return true;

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

            sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Trieu/Map1_MedicalFacility.unity");
            if (sceneIndex != -1) return sceneIndex;

            sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Map1_MedicalFacility.unity");
            if (sceneIndex != -1) return sceneIndex;

            sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Trieu/Map2_BioResearch.unity");
            if (sceneIndex != -1) return sceneIndex;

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

        #endregion

        #region Player List Synchronization (Slot 0..3)

        private static Sprite GetAvatarSprite(int index)
        {
            if (cachedAvatars == null)
            {
                cachedAvatars = new Sprite[4];
                for (int i = 0; i < 4; i++)
                {
                    cachedAvatars[i] = Resources.Load<Sprite>($"UI/spr_avatar_{i}");
                }
            }
            int safeIdx = Mathf.Clamp(index, 0, 3);
            return cachedAvatars[safeIdx] ?? cachedAvatars[0];
        }

        public void RefreshPlayerListUI()
        {
            if (!isInRoom)
            {
                SetSlotsUnjoined();
                return;
            }

            NetworkRunner runner = (networkManager != null) ? networkManager.runner : null;

            if (runner != null && runner.IsRunning)
            {
                RegisterRunnerCallbacks(runner);

                List<PlayerRef> activePlayers = new List<PlayerRef>(runner.ActivePlayers);

                // Identify Host PlayerRef
                var host3D = LobbyPlayer3D.GetHostPlayer();
                PlayerRef hostRef = PlayerRef.None;

                if (runner.IsServer)
                {
                    hostRef = runner.LocalPlayer;
                }
                else if (host3D != null && host3D.Object != null)
                {
                    hostRef = host3D.Object.InputAuthority != PlayerRef.None ? host3D.Object.InputAuthority : host3D.Object.StateAuthority;
                }

                if (hostRef == PlayerRef.None && activePlayers.Count > 0)
                {
                    int minId = int.MaxValue;
                    foreach (var p in activePlayers)
                    {
                        if (p.PlayerId < minId)
                        {
                            minId = p.PlayerId;
                            hostRef = p;
                        }
                    }
                }

                // Sort: Host always Slot 0, others by PlayerId ascending
                activePlayers.Sort((a, b) =>
                {
                    if (a == hostRef) return -1;
                    if (b == hostRef) return 1;
                    return a.PlayerId.CompareTo(b.PlayerId);
                });

                var lobby3DList = FindObjectsByType<LobbyPlayer3D>(FindObjectsSortMode.None);

                for (int i = 0; i < playerSlots.Count; i++)
                {
                    var slot = playerSlots[i];
                    if (slot == null) continue;

                    if (i < activePlayers.Count)
                    {
                        PlayerRef pRef = activePlayers[i];
                        bool isThisHost = (pRef == hostRef) || (runner.IsServer && pRef == runner.LocalPlayer);
                        bool isLocal = (pRef == runner.LocalPlayer);

                        LobbyPlayer3D p3D = null;
                        if (lobby3DList != null)
                        {
                            foreach (var lp in lobby3DList)
                            {
                                if (lp != null && lp.Object != null)
                                {
                                    if (lp.Object.InputAuthority == pRef || (isThisHost && lp.Object.HasStateAuthority))
                                    {
                                        p3D = lp;
                                        break;
                                    }
                                }
                            }
                        }

                        // Determine Name
                        string playerName = "";
                        if (isLocal)
                        {
                            if (GameSession.IsAuthenticated && GameSession.CurrentUser != null && !string.IsNullOrEmpty(GameSession.CurrentUser.username))
                            {
                                playerName = GameSession.CurrentUser.username + " (Bạn)";
                            }
                            else
                            {
                                playerName = isThisHost ? "Bạn (Chủ phòng)" : "Bạn (Thành viên)";
                            }
                        }
                        else if (p3D != null && !string.IsNullOrEmpty(p3D.PlayerName))
                        {
                            playerName = p3D.PlayerName;
                        }
                        else
                        {
                            playerName = isThisHost ? $"Chủ phòng (Player {pRef.PlayerId})" : $"Player {pRef.PlayerId}";
                        }

                        // Determine Status
                        string statusText = "";
                        Color statusColor = new Color(0f, 1f, 0.533f); // Emerald green

                        if (isThisHost)
                        {
                            statusText = "ĐÃ SẴN SÀNG";
                            statusColor = new Color(0f, 1f, 0.533f);
                        }
                        else if (isLocal)
                        {
                            statusText = isClientReady ? "ĐÃ SẴN SÀNG" : "ĐANG CHUẨN BỊ";
                            statusColor = isClientReady ? new Color(0f, 1f, 0.533f) : new Color(0.9f, 0.7f, 0.2f);
                        }
                        else if (p3D != null)
                        {
                            statusText = p3D.IsReady ? "ĐÃ SẴN SÀNG" : "ĐANG CHUẨN BỊ";
                            statusColor = p3D.IsReady ? new Color(0f, 1f, 0.533f) : new Color(0.9f, 0.7f, 0.2f);
                        }
                        else
                        {
                            statusText = "ĐANG CHUẨN BỊ";
                            statusColor = new Color(0.9f, 0.7f, 0.2f);
                        }

                        // Apply to slot UI
                        SetSlotOccupied(slot, i, playerName, statusText, statusColor, isThisHost);
                    }
                    else
                    {
                        SetSlotWaiting(slot);
                    }
                }
            }
            else
            {
                UpdateMockOrStandaloneSlots();
            }
        }

        private void SetSlotOccupied(PlayerSlotUI slot, int index, string playerName, string statusText, Color statusColor, bool isHost)
        {
            if (slot == null) return;

            if (slot.txtPlayerName != null)
            {
                slot.txtPlayerName.text = playerName;
                slot.txtPlayerName.color = Color.white;
                RectTransform pnRect = slot.txtPlayerName.GetComponent<RectTransform>();
                if (pnRect != null) pnRect.anchoredPosition = new Vector2(95f, 12f);
            }

            if (slot.txtStatus != null)
            {
                slot.txtStatus.gameObject.SetActive(true);
                slot.txtStatus.text = statusText;
                slot.txtStatus.color = statusColor;
            }

            if (slot.badgeHost != null)
            {
                slot.badgeHost.SetActive(isHost);
            }

            if (slot.imgAvatar != null)
            {
                slot.imgAvatar.gameObject.SetActive(true);
                slot.imgAvatar.color = Color.white;
                Sprite av = GetAvatarSprite(index);
                if (av != null) slot.imgAvatar.sprite = av;

                Transform plus = slot.imgAvatar.transform.Find("Txt_Plus");
                if (plus != null) plus.gameObject.SetActive(false);
            }

            if (slot.imgPing != null)
            {
                slot.imgPing.gameObject.SetActive(true);
                slot.imgPing.color = new Color(0f, 1f, 0.533f, 0.95f); // Wifi xanh sáng
            }
        }

        private void SetSlotWaiting(PlayerSlotUI slot)
        {
            if (slot == null) return;

            if (slot.txtPlayerName != null)
            {
                slot.txtPlayerName.text = "Đang chờ...";
                slot.txtPlayerName.color = new Color(0.886f, 0.91f, 0.941f, 0.85f);
                RectTransform pnRect = slot.txtPlayerName.GetComponent<RectTransform>();
                if (pnRect != null) pnRect.anchoredPosition = new Vector2(95f, 0f);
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
                slot.imgPing.gameObject.SetActive(true);
                slot.imgPing.color = new Color(0.4f, 0.5f, 0.6f, 0.45f); // Xám mờ
            }
        }

        private void UpdateMockOrStandaloneSlots()
        {
            if (playerSlots.Count == 0 || playerSlots[0] == null) return;

            string myName = IsHost ? "Bạn (Chủ phòng)" : "Bạn (Thành viên)";
            if (GameSession.IsAuthenticated && GameSession.CurrentUser != null && !string.IsNullOrEmpty(GameSession.CurrentUser.username))
            {
                myName = GameSession.CurrentUser.username + " (Bạn)";
            }

            // Slot 0: Local profile
            SetSlotOccupied(playerSlots[0], 0, myName, "ĐÃ SẴN SÀNG", new Color(0f, 1f, 0.533f), IsHost);

            // Slots 1..3: Waiting
            for (int i = 1; i < playerSlots.Count; i++)
            {
                SetSlotWaiting(playerSlots[i]);
            }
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
            btnTestDirectRoom = testDirectBtn;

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
