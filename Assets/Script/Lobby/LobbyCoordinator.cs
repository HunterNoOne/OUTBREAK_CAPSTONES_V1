using UnityEngine;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Nhạc trưởng điều phối giao diện Canvas Lobby.
    /// Gắn trực tiếp lên [NEW]_Canvas_Lobby.
    /// Quản lý chuyển đổi giữa 2 trạng thái: Sảnh ngoài (Panel_RoomActions) và Trong phòng (HUD Game).
    /// </summary>
    public class LobbyCoordinator : MonoBehaviour
    {
        [Header("Panels State")]
        [SerializeField] private GameObject panelPreRoom;
        [SerializeField] private GameObject panelInRoom;

        [Header("Child Modules")]
        [SerializeField] private LobbyRoomActionsModule roomActionsModule;
        [SerializeField] private LobbyHeaderModule headerModule;
        [SerializeField] private LobbyMapModule mapModule;
        [SerializeField] private LobbyPlayerRosterModule rosterModule;
        [SerializeField] private LobbyMatchStartModule matchStartModule;

        [Header("Header TopRight Bar")]
        [SerializeField] private GameObject headerTopRightBar;
        [SerializeField] private UnityEngine.UI.Button btnSettings;
        [SerializeField] private LobbySettingsModal settingsModal;

        [Header("Root Panels to Toggle (Legacy Compatibility)")]
        [SerializeField] private GameObject panelRoomActions;
        [SerializeField] private GameObject areaRoomCode;
        [SerializeField] private GameObject panelMapSelection;
        [SerializeField] private GameObject panelPlayerList;
        [SerializeField] private GameObject headerPlayerList;
        [SerializeField] private GameObject btnReadyRoot;

        [Header("Header User Profile UI")]
        [SerializeField] private TMPro.TMP_Text txtUsername;
        [SerializeField] private UnityEngine.UI.Image imgAvatar;
        [SerializeField] private TMPro.TextMeshProUGUI txtAccountName;

        public static LobbyCoordinator Instance { get; private set; }
        public bool IsInRoom { get; private set; } = false;
        public bool IsHost { get; private set; } = true;
        public string CurrentRoomCode { get; private set; } = "";
        private bool isLeavingRoomIntentionally = false;
        private bool isMigratingHost = false;

        public bool IsSettingsModalOpen => settingsModal != null && settingsModal.gameObject.activeSelf;

        public bool IsAnyLobbyMenuOpen()
        {
            return !IsInRoom || IsSettingsModalOpen;
        }

        private void Reset() => AutoSetupAll();
        private void Awake()
        {
            Instance = this;
            AutoSetupAll();
            UpdateAccountProfile();
            // Đảm bảo ban đầu ẩn toàn bộ UI trong phòng (Map, Roster, Header Đội hình, Ready, Mã phòng)
            SetLobbyState(false, "OUT-2026", true);
        }

        [ContextMenu("⚡ Auto Setup All Modules")]
        public void AutoSetupAll()
        {
            if (panelPreRoom == null)
            {
                var tr = transform.Find("Panel_PreRoom_State") ?? transform.Find("Panel_RoomActions");
                if (tr != null) panelPreRoom = tr.gameObject;
            }

            if (panelInRoom == null)
            {
                var tr = transform.Find("Panel_InRoom_State");
                if (tr != null) panelInRoom = tr.gameObject;
            }

            if (headerTopRightBar == null)
            {
                var tr = transform.Find("Header_TopRight_Bar") ??
                         transform.Find("Header_TopBar/RightStatusGroup") ??
                         transform.Find("Header_TopBar/Header_TopRight_Bar");
                if (tr != null) headerTopRightBar = tr.gameObject;
            }

            // 1. Tự tìm các Panel theo đúng cây Hierarchy thực tế
            if (areaRoomCode == null)
            {
                var tr = transform.Find("Panel_InRoom_State/Bottom_Action_Bar/RoomCode_Tag") ??
                         transform.Find("Area_RoomCode");
                if (tr != null) areaRoomCode = tr.gameObject;
            }

            if (panelMapSelection == null)
            {
                var tr = transform.Find("Panel_InRoom_State/Left_MapSelection_Panel") ??
                         transform.Find("Panel_MapSelection");
                if (tr != null) panelMapSelection = tr.gameObject;
            }

            if (panelPlayerList == null)
            {
                var tr = transform.Find("Panel_InRoom_State/Right_Squad_Panel") ??
                         transform.Find("Panel_PlayerList");
                if (tr != null) panelPlayerList = tr.gameObject;
            }

            if (headerPlayerList == null)
            {
                var tr = transform.Find("Panel_InRoom_State/Right_Squad_Panel/Header_PlayerList") ??
                         transform.Find("Header_PlayerList");
                if (tr == null)
                {
                    var allTmp = GetComponentsInChildren<TMPro.TextMeshProUGUI>(true);
                    foreach (var tmp in allTmp)
                    {
                        if (tmp.gameObject.name == "Header_PlayerList" || tmp.text.Contains("ĐỘI HÌNH ĐẶC NHIỆM"))
                        {
                            tr = tmp.transform;
                            break;
                        }
                    }
                }
                if (tr != null) headerPlayerList = tr.gameObject;
            }

            if (btnReadyRoot == null)
            {
                var tr = transform.Find("Panel_InRoom_State/Bottom_Action_Bar/Btn_StartGame") ??
                         transform.Find("Btn_Ready");
                if (tr != null) btnReadyRoot = tr.gameObject;
            }

            if (btnSettings == null)
            {
                var tr = transform.Find("Header_TopRight_Bar/Btn_Settings") ??
                         transform.Find("Header_TopBar/RightStatusGroup/Btn_Settings") ??
                         transform.Find("Header_Top/RightStatusGroup/Btn_Settings");
                if (tr != null) btnSettings = tr.GetComponent<UnityEngine.UI.Button>();
            }

            if (btnSettings == null)
            {
                foreach (var btn in GetComponentsInChildren<UnityEngine.UI.Button>(true))
                {
                    if (btn != null && btn.gameObject.name == "Btn_Settings")
                    {
                        btnSettings = btn;
                        break;
                    }
                }
            }

            if (btnSettings != null)
            {
                btnSettings.onClick.RemoveListener(HandleSettingsClicked);
                btnSettings.onClick.AddListener(HandleSettingsClicked);
            }

            if (settingsModal == null)
            {
                settingsModal = GetComponentInChildren<LobbySettingsModal>(true);
                if (settingsModal == null)
                {
                    settingsModal = FindFirstObjectByType<LobbySettingsModal>(FindObjectsInactive.Include);
                }
            }

            // 2. Kết nối roomActionsModule vào panelPreRoom
            if (panelPreRoom != null && roomActionsModule == null)
            {
                roomActionsModule = panelPreRoom.GetComponent<LobbyRoomActionsModule>();
            }
            if (roomActionsModule == null && panelRoomActions != null)
            {
                roomActionsModule = panelRoomActions.GetComponent<LobbyRoomActionsModule>();
            }
            if (roomActionsModule == null)
            {
                roomActionsModule = GetComponentInChildren<LobbyRoomActionsModule>(true);
            }

            if (mapModule == null) mapModule = GetComponentInChildren<LobbyMapModule>(true);
            if (rosterModule == null) rosterModule = GetComponentInChildren<LobbyPlayerRosterModule>(true);
            if (matchStartModule == null) matchStartModule = GetComponentInChildren<LobbyMatchStartModule>(true);
            if (headerModule == null) headerModule = GetComponentInChildren<LobbyHeaderModule>(true);

            EnsureSettingsModal();
        }

        private void Start()
        {
            AutoSetupAll();

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            bool alreadyConnected = net != null && net.runner != null && net.runner.IsRunning && !string.IsNullOrEmpty(net.runner.SessionInfo.Name);

            if (alreadyConnected)
            {
                // Nếu đã kết nối phòng từ trước (ví dụ từ màn hình khác sang)
                string code = !string.IsNullOrEmpty(net.runner.SessionInfo.Name) ? net.runner.SessionInfo.Name : "OUT-2026";
                SetLobbyState(true, code, net.runner.IsServer);
            }
            else
            {
                // Luồng chuẩn: Mới vào Lobby -> Chỉ hiện thanh TẠO PHÒNG / NHẬP MÃ! Ẩn toàn bộ UI phòng và Đội hình đặc nhiệm.
                SetLobbyState(false, "OUT-2026", true);
            }
        }

        private float rosterPollTimer = 0f;

        private void Update()
        {
            if (IsInRoom)
            {
                rosterPollTimer += Time.deltaTime;
                if (rosterPollTimer >= 0.5f)
                {
                    rosterPollTimer = 0f;
                    if (rosterModule != null) rosterModule.RefreshRoster();

                    // Đồng bộ Map từ Host sang Client nếu Client đang kết nối
                    var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
                    if (net != null && net.runner != null && net.runner.IsRunning && !net.runner.IsServer)
                    {
                        int hostMapIndex = -1;
                        var host = LobbyPlayer3D.GetHostPlayer();
                        if (host != null)
                        {
                            hostMapIndex = host.SelectedMapIndex;
                        }
                        else
                        {
                            var pcs = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
                            if (pcs != null)
                            {
                                foreach (var pc in pcs)
                                {
                                    if (pc != null && pc.Object != null && pc.Object.HasStateAuthority)
                                    {
                                        hostMapIndex = pc.SelectedMapIndex;
                                        break;
                                    }
                                }
                            }
                        }

                        if (hostMapIndex >= 0 && mapModule != null && mapModule.SelectedMapIndex != hostMapIndex)
                        {
                            mapModule.SetMapIndex(hostMapIndex);
                        }
                    }
                }
            }

            // Phím ESC: Bỏ bắt phím ESC để mở cài đặt (tránh trùng logic thoát khóa con trỏ chuột theo yêu cầu)
            /*
            bool escPressed = false;
            try
            {
                if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
                    escPressed = true;
            }
            catch { }

            if (!escPressed)
            {
                try
                {
                    if (Input.GetKeyDown(KeyCode.Escape))
                        escPressed = true;
                }
                catch { }
            }

            if (escPressed)
            {
                if (settingsModal != null && settingsModal.gameObject.activeSelf)
                {
                    settingsModal.Close();
                }
            }
            */
        }

        private void OnEnable()
        {
            if (roomActionsModule == null)
            {
                roomActionsModule = GetComponentInChildren<LobbyRoomActionsModule>(true);
            }
            if (roomActionsModule != null)
            {
                roomActionsModule.OnRoomEntered -= HandleRoomEntered;
                roomActionsModule.OnRoomEntered += HandleRoomEntered;
            }

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null)
            {
                net.OnPlayerJoinedEvent += HandlePlayerJoinedNetwork;
                net.OnRoomJoined += HandleRoomJoinedNetwork;
            }
        }

        private void OnDisable()
        {
            if (roomActionsModule != null)
            {
                roomActionsModule.OnRoomEntered -= HandleRoomEntered;
            }

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null)
            {
                net.OnPlayerJoinedEvent -= HandlePlayerJoinedNetwork;
                net.OnRoomJoined -= HandleRoomJoinedNetwork;
            }
        }

        private void HandleRoomJoinedNetwork(string code)
        {
            Debug.Log($"<color=#00FF88>[LobbyCoordinator] Client kết nối phòng thành công qua mạng: {code}</color>");
            SetLobbyState(true, code, isHost: false);
        }

        private void HandlePlayerJoinedNetwork(Fusion.NetworkRunner runner, Fusion.PlayerRef player)
        {
            Debug.Log($"<color=#00FF88>[LobbyCoordinator] Người chơi {player.PlayerId} vừa vào phòng! Cập nhật danh sách...</color>");
            if (rosterModule != null)
            {
                rosterModule.RefreshRoster();
            }
        }

        private void HandleRoomEntered(string code, bool isHost)
        {
            SetLobbyState(true, code, isHost);
        }

        public void SetLobbyState(bool inRoom, string roomCode, bool isHost = true)
        {
            IsInRoom = inRoom;
            IsHost = isHost;
            CurrentRoomCode = roomCode;

            // 1. Chuyển đổi 2 Panel trạng thái chính: PreRoom vs InRoom
            if (panelPreRoom != null) panelPreRoom.SetActive(!inRoom);
            if (panelInRoom != null) panelInRoom.SetActive(inRoom);

            // 2. Tương thích ngược với các GameObject cũ nếu chưa gom vào panelInRoom
            if (panelRoomActions != null && panelRoomActions != panelPreRoom) panelRoomActions.SetActive(!inRoom);
            if (areaRoomCode != null && (panelInRoom == null || !areaRoomCode.transform.IsChildOf(panelInRoom.transform))) areaRoomCode.SetActive(inRoom);
            if (panelMapSelection != null && (panelInRoom == null || !panelMapSelection.transform.IsChildOf(panelInRoom.transform))) panelMapSelection.SetActive(inRoom);
            if (panelPlayerList != null && (panelInRoom == null || !panelPlayerList.transform.IsChildOf(panelInRoom.transform))) panelPlayerList.SetActive(inRoom);
            if (headerPlayerList != null && (panelInRoom == null || !headerPlayerList.transform.IsChildOf(panelInRoom.transform))) headerPlayerList.SetActive(inRoom);
            if (btnReadyRoot != null) btnReadyRoot.SetActive(inRoom);

            if (headerModule != null) headerModule.SetRoomCode(roomCode);
            if (mapModule != null) mapModule.SetHostState(isHost);
            if (matchStartModule != null)
            {
                matchStartModule.gameObject.SetActive(inRoom);
                matchStartModule.SetHostState(isHost);
            }
            if (rosterModule != null) rosterModule.RefreshRoster();
            UpdateAccountProfile();

            // Mở khóa tương tác chuột để xoay nhân vật 3D trên bục Lobby
            if (inRoom)
            {
                isLeavingRoomIntentionally = false;
                var presenter = GetComponent<LobbyUIInteractivePresenter>();
                if (presenter == null) presenter = gameObject.AddComponent<LobbyUIInteractivePresenter>();
                presenter.enabled = true;

                // Tắt chặn raycast của Dark_Overlay để chuột click xuyên xuống nhân vật 3D
                var overlayTr = transform.Find("Dark_Overlay");
                if (overlayTr != null)
                {
                    var img = overlayTr.GetComponent<UnityEngine.UI.Image>();
                    if (img != null) img.raycastTarget = false;

                    var cg = overlayTr.GetComponent<CanvasGroup>();
                    if (cg != null)
                    {
                        cg.blocksRaycasts = false;
                        cg.interactable = false;
                    }
                }

                // Xóa focus trên UI EventSystem để bàn phím & chuột nhận tương tác bình thường
                if (UnityEngine.EventSystems.EventSystem.current != null)
                {
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                }

                // Khóa chuột để người chơi điều khiển xoay camera và di chuyển trong Lobby (giữ Alt để mở chuột bấm UI)
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;

                // Polling liên tục làm mới danh sách người chơi phòng khi Client vừa kết nối vào
                StopCoroutine("RoutineAutoRefreshRoster");
                StartCoroutine(RoutineAutoRefreshRoster());
            }
            else
            {
                isLeavingRoomIntentionally = false;
                isMigratingHost = false;
                StopCoroutine("RoutineAutoRefreshRoster");

                if (roomActionsModule != null)
                {
                    roomActionsModule.ResetActionsUI();
                }

                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;

                EnsureSceneCameraActive();
            }
        }

        public void LeaveRoom()
        {
            Debug.Log("<color=#FFD700>[LobbyCoordinator] Người chơi thực hiện RỜI PHÒNG chủ động...</color>");
            isLeavingRoomIntentionally = true;

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null && net.runner != null && net.runner.IsRunning)
            {
                try { net.runner.Shutdown(); } catch { }
            }

            SetLobbyState(false, "");
            EnsureSceneCameraActive();
        }

        /// <summary>
        /// Phương án 2: Khi Chủ phòng (Host) rời hoặc rớt mạng, tự động đẩy người chơi Client lên làm Chủ phòng mới!
        /// </summary>
        public async void HandleHostDisconnected()
        {
            if (isLeavingRoomIntentionally)
            {
                Debug.Log("[LobbyCoordinator] Người chơi chủ động rời phòng, không chạy auto-promotion.");
                return;
            }

            if (!IsInRoom)
            {
                Debug.Log("[LobbyCoordinator] Đã ở ngoài sảnh, bỏ qua xử lý mất Host.");
                return;
            }

            if (IsHost)
            {
                Debug.Log("[LobbyCoordinator] Là Host hiện tại, bỏ qua auto-promotion.");
                return;
            }

            if (isMigratingHost)
            {
                Debug.LogWarning("[LobbyCoordinator] Đang trong tiến trình chuyển giao Host, bỏ qua gọi trùng.");
                return;
            }

            isMigratingHost = true;
            string roomCode = CurrentRoomCode;
            Debug.Log($"<color=#FFD700>[LobbyCoordinator] PHƯƠNG ÁN 2: Host đã ngắt kết nối! Bắt đầu chuyển giao phòng {roomCode} lên làm Chủ phòng mới...</color>");

            OUTBREAK.Game.LoadingScreenManager.Instance?.ShowLoading(
                "Chuyển Giao Chủ Phòng",
                "Chủ phòng trước đã rời phòng.\nĐang tự động chuyển giao quyền Chủ phòng cho bạn..."
            );

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null && net.runner != null)
            {
                try { await net.runner.Shutdown(); } catch { }
            }

            // Chờ một chút để Cloud giải phóng session cũ
            await System.Threading.Tasks.Task.Delay(1000);

            if (this == null) return;

            bool success = false;
            if (net != null && !string.IsNullOrEmpty(roomCode))
            {
                net.StartHostWithCode(roomCode);

                float elapsed = 0f;
                while (elapsed < 6f)
                {
                    if (net.runner != null && net.runner.IsRunning && net.runner.IsServer)
                    {
                        success = true;
                        break;
                    }
                    await System.Threading.Tasks.Task.Delay(100);
                    if (this == null) return;
                    elapsed += 0.1f;
                }
            }

            if (this == null) return;
            OUTBREAK.Game.LoadingScreenManager.Instance?.HideLoading();
            isMigratingHost = false;

            if (success)
            {
                Debug.Log($"<color=#00FF88>[LobbyCoordinator] Chuyển giao thành công! Bạn hiện là CHỦ PHÒNG mới của phòng {roomCode}!</color>");
                SetLobbyState(true, roomCode, isHost: true);
                if (matchStartModule != null) matchStartModule.SetHostState(true);
                if (mapModule != null) mapModule.SetHostState(true);
                if (rosterModule != null) rosterModule.RefreshRoster();
            }
            else
            {
                Debug.LogWarning($"[LobbyCoordinator] Không thể khởi tạo lại Host cho phòng {roomCode}. An toàn quay về sảnh chính.");
                SetLobbyState(false, "");
            }
        }

        public void EnsureSceneCameraActive()
        {
            PlayerCamera.RestoreSceneCamera();

            if (Camera.main != null && Camera.main.gameObject.activeInHierarchy)
                return;

            var allCams = Resources.FindObjectsOfTypeAll<Camera>();
            foreach (var cam in allCams)
            {
                if (cam != null && cam.gameObject.scene.isLoaded && cam.name.Contains("Main Camera"))
                {
                    cam.gameObject.SetActive(true);
                    cam.enabled = true;
                    cam.tag = "MainCamera";
                    break;
                }
            }
        }

        private System.Collections.IEnumerator RoutineAutoRefreshRoster()
        {
            while (IsInRoom)
            {
                if (rosterModule != null)
                {
                    rosterModule.RefreshRoster();
                }
                yield return new WaitForSeconds(0.5f);
            }
        }

        private void HandleSettingsClicked()
        {
            Debug.Log("<color=#00FFA3>[LobbyCoordinator] Người chơi vừa CLICK nút CÀI ĐẶT (Btn_Settings)! Đang mở Settings Modal...</color>");
            EnsureSettingsModal();

            if (settingsModal != null)
            {
                settingsModal.Open();
                Debug.Log($"<color=#00FFA3>[LobbyCoordinator] Đã gọi Open() trên Settings Modal: {settingsModal.gameObject.name}, Active={settingsModal.gameObject.activeSelf}</color>");
            }
            else
            {
                Debug.LogError("<color=#FF4444>[LobbyCoordinator] KHÔNG TÌM THẤY LobbySettingsModal trong Scene! Hãy kéo Prefab/GameObject Cài đặt vào Canvas hoặc gán vào ô Settings Modal của LobbyCoordinator.</color>");
            }
        }

        public void EnsureSettingsModal()
        {
            if (settingsModal == null)
            {
                settingsModal = GetComponentInChildren<LobbySettingsModal>(true);
                if (settingsModal == null)
                {
                    settingsModal = FindFirstObjectByType<LobbySettingsModal>(FindObjectsInactive.Include);
                }

                // Fallback nếu người dùng đặt tên GameObject là Modal_Settings hoặc Panel_Settings trên Canvas
                if (settingsModal == null)
                {
                    Transform t = transform.Find("Modal_Settings") ?? transform.Find("Panel_Settings") ?? transform.Find("Popup_Settings");
                    if (t != null)
                    {
                        settingsModal = t.GetComponent<LobbySettingsModal>() ?? t.gameObject.AddComponent<LobbySettingsModal>();
                    }
                }
            }
        }

        public void UpdateAccountProfile()
        {
#if UNITY_EDITOR
            if (GameSession.CurrentUser == null)
            {
                GameSession.CurrentUser = new UserProfileData
                {
                    username = "Tester_Google",
                    email = "tester@gmail.com"
                };
            }
#endif

            if (txtUsername == null && txtAccountName == null)
            {
                var tr = transform.Find("Header_TopRight_Bar/UserProfile_Card/Txt_Username")
                    ?? transform.Find("Header_TopRight_Bar/UserProfile_Card/Text")
                    ?? transform.Find("Header_TopBar/RightStatusGroup/UserProfile_Panel/Txt_Username")
                    ?? transform.Find("Header_TopBar/RightStatusGroup/Txt_AccountName");
                if (tr != null) txtUsername = tr.GetComponent<TMPro.TMP_Text>();
            }

            string username = (GameSession.CurrentUser != null && !string.IsNullOrEmpty(GameSession.CurrentUser.username))
                ? GameSession.CurrentUser.username
                : (Application.isEditor ? "Tester_Google" : "Khách");

            if (txtUsername != null)
            {
                txtUsername.text = username;
                txtUsername.overflowMode = TMPro.TextOverflowModes.Ellipsis;
                txtUsername.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            }
            else if (txtAccountName != null)
            {
                txtAccountName.text = username;
                txtAccountName.overflowMode = TMPro.TextOverflowModes.Ellipsis;
                txtAccountName.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            }
        }
    }
}
