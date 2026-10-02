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
        [Header("Child Modules")]
        [SerializeField] private LobbyRoomActionsModule roomActionsModule;
        [SerializeField] private LobbyHeaderModule headerModule;
        [SerializeField] private LobbyMapModule mapModule;
        [SerializeField] private LobbyPlayerRosterModule rosterModule;
        [SerializeField] private LobbyMatchStartModule matchStartModule;

        [Header("Root Panels to Toggle")]
        [SerializeField] private GameObject panelRoomActions;
        [SerializeField] private GameObject areaRoomCode;
        [SerializeField] private GameObject panelMapSelection;
        [SerializeField] private GameObject panelPlayerList;
        [SerializeField] private GameObject headerPlayerList;
        [SerializeField] private GameObject btnReadyRoot;
        [SerializeField] private UnityEngine.UI.Button btnSettings;
        [SerializeField] private LobbySettingsModal settingsModal;

        public static LobbyCoordinator Instance { get; private set; }
        public bool IsInRoom { get; private set; } = false;

        public bool IsAnyLobbyMenuOpen()
        {
            return !IsInRoom || (settingsModal != null && settingsModal.gameObject.activeSelf);
        }

        private void Reset() => AutoSetupAll();
        private void Awake()
        {
            Instance = this;
            AutoSetupAll();
            // Đảm bảo ban đầu ẩn toàn bộ UI trong phòng (Map, Roster, Header Đội hình, Ready, Mã phòng)
            SetLobbyState(false, "OUT-2026", true);
        }

        [ContextMenu("⚡ Auto Setup All Modules")]
        public void AutoSetupAll()
        {
            // 1. Tự tìm các Panel theo đúng cây Hierarchy thực tế
            if (areaRoomCode == null)
            {
                var tr = transform.Find("Area_RoomCode");
                if (tr != null) areaRoomCode = tr.gameObject;
            }

            if (panelMapSelection == null)
            {
                var tr = transform.Find("Panel_MapSelection");
                if (tr != null) panelMapSelection = tr.gameObject;
            }

            if (panelPlayerList == null)
            {
                var tr = transform.Find("Panel_PlayerList");
                if (tr != null) panelPlayerList = tr.gameObject;
            }

            if (headerPlayerList == null)
            {
                var tr = transform.Find("Header_PlayerList");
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
                var tr = transform.Find("Btn_Ready");
                if (tr != null) btnReadyRoot = tr.gameObject;
            }

            if (btnSettings == null)
            {
                var allButtons = Resources.FindObjectsOfTypeAll<UnityEngine.UI.Button>();
                foreach (var btn in allButtons)
                {
                    if (btn != null && btn.gameObject.name == "Btn_Settings" && btn.gameObject.scene.isLoaded)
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

            if (panelRoomActions == null)
            {
                var tr = transform.Find("Panel_RoomActions");
                if (tr != null)
                {
                    panelRoomActions = tr.gameObject;
                }
                else
                {
                    // Tự động tạo Panel_RoomActions chuẩn đẹp ngay trên Canvas!
                    var actionsObj = new GameObject("Panel_RoomActions", typeof(RectTransform));
                    actionsObj.transform.SetParent(transform, false);
                    panelRoomActions = actionsObj;
                }
            }

            // 2. Tự động gắn và kết nối các Module con vào các GameObject con nếu chưa có!
            if (panelRoomActions != null && roomActionsModule == null)
            {
                roomActionsModule = panelRoomActions.GetComponent<LobbyRoomActionsModule>();
                if (roomActionsModule == null) roomActionsModule = panelRoomActions.AddComponent<LobbyRoomActionsModule>();
            }

            if (roomActionsModule != null)
            {
                roomActionsModule.OnRoomEntered -= HandleRoomEntered;
                roomActionsModule.OnRoomEntered += HandleRoomEntered;
            }

            if (areaRoomCode != null && headerModule == null)
            {
                headerModule = areaRoomCode.GetComponent<LobbyHeaderModule>();
                if (headerModule == null) headerModule = areaRoomCode.AddComponent<LobbyHeaderModule>();
            }

            if (panelMapSelection != null && mapModule == null)
            {
                mapModule = panelMapSelection.GetComponent<LobbyMapModule>();
                if (mapModule == null) mapModule = panelMapSelection.AddComponent<LobbyMapModule>();
            }

            if (panelPlayerList != null && rosterModule == null)
            {
                rosterModule = panelPlayerList.GetComponent<LobbyPlayerRosterModule>();
                if (rosterModule == null) rosterModule = panelPlayerList.AddComponent<LobbyPlayerRosterModule>();
            }

            if (btnReadyRoot != null && matchStartModule == null)
            {
                matchStartModule = btnReadyRoot.GetComponent<LobbyMatchStartModule>();
                if (matchStartModule == null) matchStartModule = btnReadyRoot.AddComponent<LobbyMatchStartModule>();
            }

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
            if (roomActionsModule != null)
            {
                roomActionsModule.OnRoomEntered += HandleRoomEntered;
            }

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null)
            {
                net.OnPlayerJoinedEvent += HandlePlayerJoinedNetwork;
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
            }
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

            if (panelRoomActions != null) panelRoomActions.SetActive(!inRoom);

            if (areaRoomCode != null) areaRoomCode.SetActive(inRoom);
            if (panelMapSelection != null) panelMapSelection.SetActive(inRoom);
            if (panelPlayerList != null) panelPlayerList.SetActive(inRoom);
            if (headerPlayerList != null) headerPlayerList.SetActive(inRoom);
            if (btnReadyRoot != null) btnReadyRoot.SetActive(inRoom);

            if (headerModule != null) headerModule.SetRoomCode(roomCode);
            if (mapModule != null) mapModule.SetHostState(isHost);
            if (matchStartModule != null) matchStartModule.SetHostState(isHost);
            if (rosterModule != null) rosterModule.RefreshRoster();

            // Mở khóa tương tác chuột để xoay nhân vật 3D trên bục Lobby
            if (inRoom)
            {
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

                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;

                // Polling liên tục làm mới danh sách người chơi phòng khi Client vừa kết nối vào
                StopCoroutine("RoutineAutoRefreshRoster");
                StartCoroutine(RoutineAutoRefreshRoster());
            }
            else
            {
                StopCoroutine("RoutineAutoRefreshRoster");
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
    }
}
