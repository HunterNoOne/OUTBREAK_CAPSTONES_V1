using System;
using System.Threading.Tasks;
using Fusion;
using OUTBREAK.Game;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    public class LobbyCoordinator : MonoBehaviour
    {
        private static readonly Vector3 DefaultLobbyCamPosition = new Vector3(-0.73199916f, 1.3980466f, -1.5839157f);
        private static readonly Quaternion DefaultLobbyCamRotation = new Quaternion(0.00027298776f, -0.9988996f, -0.045956023f, -0.009365803f);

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
        [SerializeField] private Button btnSettings;
        [SerializeField] private LobbySettingsModal settingsModal;
        [SerializeField] private LobbyNicknameModal nicknameModal;
        [SerializeField] private Button btnShop;
        [SerializeField] private LobbyShopManager shopModal;
        [SerializeField] private Button btnMatchHistory;
        [SerializeField] private LobbyMatchHistoryModal historyModal;
        [SerializeField] private TextMeshProUGUI txtCurrencyBadge;

        [Header("Root Panels to Toggle (Legacy Compatibility)")]
        [SerializeField] private GameObject panelRoomActions;
        [SerializeField] private GameObject areaRoomCode;
        [SerializeField] private GameObject panelMapSelection;
        [SerializeField] private GameObject panelPlayerList;
        [SerializeField] private GameObject headerPlayerList;
        [SerializeField] private GameObject btnReadyRoot;

        [Header("Header User Profile UI")]
        [SerializeField] private TMP_Text txtUsername;
        [SerializeField] private Image imgAvatar;
        [SerializeField] private TextMeshProUGUI txtAccountName;
        [SerializeField] private Button btnProfileCard;

        [Header("Scene Camera")]
        [SerializeField] private Camera sceneLobbyCamera;

        private Vector3 originalCameraPosition;
        private Quaternion originalCameraRotation;
        private Transform originalCameraParent;
        private bool hasSavedCameraTransform = false;
        private bool isLeavingRoomIntentionally = false;
        private bool isMigratingHost = false;
        private float rosterPollTimer = 0f;

        public static LobbyCoordinator Instance { get; private set; }
        public bool IsInRoom { get; private set; } = false;
        public bool IsHost { get; private set; } = true;
        public string CurrentRoomCode { get; private set; } = "";

        private volatile bool _hasPendingWsCoins;
        private int _pendingWsCoins;

        public bool IsSettingsModalOpen => settingsModal != null && settingsModal.gameObject.activeSelf;
        public bool IsShopModalOpen => shopModal != null && shopModal.gameObject.activeSelf;
        public bool IsHistoryModalOpen => historyModal != null && historyModal.IsHistoryModalOpen;

        private void Reset() => AutoSetupAll();

        private void Awake()
        {
            Instance = this;
            AutoSetupAll();
            UpdateAccountProfile();
            SetLobbyState(false, "OUT-2026", true);
        }

        private void Start()
        {
            CheckReturnedFromGame(forceRefresh: true);

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            bool alreadyConnected = net != null && net.runner != null && net.runner.IsRunning && !string.IsNullOrEmpty(net.runner.SessionInfo.Name);

            if (alreadyConnected)
            {
                string code = !string.IsNullOrEmpty(net.runner.SessionInfo.Name) ? net.runner.SessionInfo.Name : "OUT-2026";
                SetLobbyState(true, code, net.runner.IsServer);
            }
            else
            {
                SetLobbyState(false, "OUT-2026", true);
            }
        }

        private void OnEnable()
        {
            PlayerProfileManager.OnNicknameChanged -= HandleNicknameChanged;
            PlayerProfileManager.OnNicknameChanged += HandleNicknameChanged;
            LobbyShopManager.OnCoinsChanged -= HandleCoinsChanged;
            LobbyShopManager.OnCoinsChanged += HandleCoinsChanged;
            WebSocketSessionTransport.OnCoinsUpdated -= HandleWsCoinsUpdated;
            WebSocketSessionTransport.OnCoinsUpdated += HandleWsCoinsUpdated;

            BindUserProfileClick();
            UpdateAccountProfile();
            CheckReturnedFromGame(forceRefresh: false);

            if (roomActionsModule == null)
                roomActionsModule = GetComponentInChildren<LobbyRoomActionsModule>(true);

            if (roomActionsModule != null)
            {
                roomActionsModule.OnRoomEntered -= HandleRoomEntered;
                roomActionsModule.OnRoomEntered += HandleRoomEntered;
            }

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null)
            {
                net.OnPlayerJoinedEvent -= HandlePlayerJoinedNetwork;
                net.OnPlayerJoinedEvent += HandlePlayerJoinedNetwork;
                net.OnRoomJoined -= HandleRoomJoinedNetwork;
                net.OnRoomJoined += HandleRoomJoinedNetwork;
            }
        }

        private void OnDisable()
        {
            PlayerProfileManager.OnNicknameChanged -= HandleNicknameChanged;
            LobbyShopManager.OnCoinsChanged -= HandleCoinsChanged;
            WebSocketSessionTransport.OnCoinsUpdated -= HandleWsCoinsUpdated;

            if (btnProfileCard != null)
                btnProfileCard.onClick.RemoveListener(HandleNicknameClicked);

            if (roomActionsModule != null)
                roomActionsModule.OnRoomEntered -= HandleRoomEntered;

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null)
            {
                net.OnPlayerJoinedEvent -= HandlePlayerJoinedNetwork;
                net.OnRoomJoined -= HandleRoomJoinedNetwork;
            }
        }

        private void Update()
        {
            if (_hasPendingWsCoins)
            {
                _hasPendingWsCoins = false;
                LobbyShopManager.SetCoins(_pendingWsCoins);
                UpdateCurrencyBadge();
            }

            if (!IsInRoom) return;

            rosterPollTimer += Time.deltaTime;
            if (UnityEngine.InputSystem.Keyboard.current != null
                && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                HandleLobbyEscape();
            }
            if (rosterPollTimer < 0.5f) return;
            rosterPollTimer = 0f;

            if (rosterModule != null) rosterModule.RefreshRoster();
            SyncHostMapToClient();
        }

        public bool IsAnyLobbyMenuOpen()
        {
            return !IsInRoom
                   || IsSettingsModalOpen
                   || (nicknameModal != null && nicknameModal.gameObject.activeSelf)
                   || IsShopModalOpen
                   || IsHistoryModalOpen;
        }

        public void SetPanelsHiddenForModal(bool hidden)
        {
            var mainMenu = FindFirstObjectByType<QuizBattle.LobbyMainMenuPanel>(FindObjectsInactive.Include);
            var modeSelect = FindFirstObjectByType<QuizBattle.QuizBattleModeSelectModal>(FindObjectsInactive.Include);

            if (hidden)
            {
                if (mainMenu != null) mainMenu.gameObject.SetActive(false);
                if (modeSelect != null) modeSelect.gameObject.SetActive(false);
                if (panelPreRoom != null) panelPreRoom.SetActive(false);
                if (panelInRoom != null) panelInRoom.SetActive(false);
                return;
            }

            if (IsInRoom)
            {
                if (panelInRoom != null) panelInRoom.SetActive(true);
            }
            else if (mainMenu != null)
            {
                mainMenu.gameObject.SetActive(true);
                if (panelPreRoom != null) panelPreRoom.SetActive(false);
            }
            else if (panelPreRoom != null)
            {
                panelPreRoom.SetActive(true);
            }
        }

        [ContextMenu("Auto Setup All Modules")]
        public void AutoSetupAll()
        {
            BindButton(btnSettings, HandleSettingsClicked);

            if (btnShop != null)
            {
                var img = btnShop.GetComponent<Image>();
                if (img != null) img.raycastTarget = true;
                BindButton(btnShop, HandleShopClicked);
            }

            BindButton(btnMatchHistory, HandleMatchHistoryClicked);

            if (roomActionsModule == null && panelPreRoom != null)
                roomActionsModule = panelPreRoom.GetComponent<LobbyRoomActionsModule>();
            if (roomActionsModule == null && panelRoomActions != null)
                roomActionsModule = panelRoomActions.GetComponent<LobbyRoomActionsModule>();
            if (roomActionsModule == null)
                roomActionsModule = GetComponentInChildren<LobbyRoomActionsModule>(true);

            if (mapModule == null) mapModule = GetComponentInChildren<LobbyMapModule>(true);
            if (rosterModule == null) rosterModule = GetComponentInChildren<LobbyPlayerRosterModule>(true);
            if (matchStartModule == null) matchStartModule = GetComponentInChildren<LobbyMatchStartModule>(true);
            if (headerModule == null) headerModule = GetComponentInChildren<LobbyHeaderModule>(true);

            EnsureSettingsModal();
            EnsureShopModal();
            EnsureNicknameModal();
            BindUserProfileClick();
            CacheSceneLobbyCamera();
        }

        public void SetLobbyState(bool inRoom, string roomCode, bool isHost = true)
        {
            IsInRoom = inRoom;
            IsHost = isHost;
            CurrentRoomCode = roomCode;

            var mainMenu = FindFirstObjectByType<QuizBattle.LobbyMainMenuPanel>(FindObjectsInactive.Include);
            var modeSelect = FindFirstObjectByType<QuizBattle.QuizBattleModeSelectModal>(FindObjectsInactive.Include);

            if (inRoom)
            {
                if (mainMenu != null) mainMenu.gameObject.SetActive(false);
                if (modeSelect != null) modeSelect.gameObject.SetActive(false);
                if (panelPreRoom != null) panelPreRoom.SetActive(false);
            }
            else
            {
                if (mainMenu != null)
                {
                    mainMenu.gameObject.SetActive(true);
                    if (modeSelect != null) modeSelect.gameObject.SetActive(false);
                    if (panelPreRoom != null) panelPreRoom.SetActive(false);
                }
                else if (panelPreRoom != null)
                {
                    panelPreRoom.SetActive(true);
                }
            }
            if (panelInRoom != null) panelInRoom.SetActive(inRoom);

            if (panelRoomActions != null && panelRoomActions != panelPreRoom)
                panelRoomActions.SetActive(!inRoom);

            SetLegacyInRoomPanelActive(areaRoomCode, inRoom);
            SetLegacyInRoomPanelActive(panelMapSelection, inRoom);
            SetLegacyInRoomPanelActive(panelPlayerList, inRoom);
            SetLegacyInRoomPanelActive(headerPlayerList, inRoom);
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

            if (inRoom)
            {
                isLeavingRoomIntentionally = false;
                var presenter = GetComponent<LobbyUIInteractivePresenter>() ?? gameObject.AddComponent<LobbyUIInteractivePresenter>();
                presenter.enabled = true;

                DisableDarkOverlayRaycasts();

                if (EventSystem.current != null)
                    EventSystem.current.SetSelectedGameObject(null);

                SetCursorLocked(true);
            }
            else
            {
                isMigratingHost = false;

                if (roomActionsModule != null && !isLeavingRoomIntentionally)
                    roomActionsModule.ResetActionsUI();

                SetCursorLocked(false);
                EnsureSceneCameraActive();
            }
        }

        public async void LeaveRoom()
        {
            Debug.Log("<color=#FFD700>[LobbyCoordinator] Leaving room intentionally...</color>");
            isLeavingRoomIntentionally = true;

            SetLobbyState(false, "");
            if (roomActionsModule != null) roomActionsModule.SetButtonsInteractable(false);

            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net != null) await net.ShutdownRunnerSafe();

            DestroyAll<LobbyPlayer3D>();
            DestroyAll<PlayerController>();

            if (roomActionsModule != null) roomActionsModule.ResetActionsUI();

            isLeavingRoomIntentionally = false;
            RestoreLobbySceneCamera();
            Debug.Log("<color=#00FFA3>[LobbyCoordinator] Left room cleanly.</color>");
        }

        public async void HandleHostDisconnected()
        {
            if (isLeavingRoomIntentionally || !IsInRoom || IsHost || isMigratingHost) return;

            isMigratingHost = true;
            string roomCode = CurrentRoomCode;
            Debug.Log($"<color=#FFD700>[LobbyCoordinator] Host disconnected. Migrating room {roomCode}...</color>");

            LoadingScreenManager.Instance?.ShowLoading(
                "Host Migration",
                "The previous host has left the room.\nAutomatically transferring host privileges to you..."
            );

            bool success = false;
            try
            {
                var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
                int localPlayerId = (net != null && net.runner != null) ? net.runner.LocalPlayer.PlayerId : 0;
                if (net != null) await net.ShutdownRunnerSafe();

                // Stagger by PlayerId so remaining clients do not collide recreating the same room code.
                int staggerMs = Mathf.Clamp(localPlayerId, 0, 10) * 400;
                await Task.Delay(1000 + staggerMs);

                if (this == null) return;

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
                        await Task.Delay(100);
                        if (this == null) return;
                        elapsed += 0.1f;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LobbyCoordinator] Host migration error: {ex.Message}");
            }
            finally
            {
                LoadingScreenManager.Instance?.HideLoading();
                isMigratingHost = false;
            }

            if (this == null) return;

            if (success)
            {
                Debug.Log($"<color=#00FF88>[LobbyCoordinator] Host migration succeeded for room {roomCode}.</color>");
                SetLobbyState(true, roomCode, isHost: true);
                if (matchStartModule != null) matchStartModule.SetHostState(true);
                if (mapModule != null) mapModule.SetHostState(true);
                if (rosterModule != null) rosterModule.RefreshRoster();
            }
            else
            {
                Debug.LogWarning($"[LobbyCoordinator] Host migration failed for room {roomCode}. Returning to lobby.");
                SetLobbyState(false, "");
            }
        }

        public void EnsureSceneCameraActive()
        {
            PlayerCamera.RestoreSceneCamera();

            if (sceneLobbyCamera != null)
            {
                ActivateCamera(sceneLobbyCamera);
                return;
            }

            if (Camera.main != null && Camera.main.gameObject.activeInHierarchy && Camera.main.gameObject.scene == gameObject.scene)
            {
                sceneLobbyCamera = Camera.main;
                return;
            }

            var cam = FindSceneMainCamera();
            if (cam != null)
            {
                ActivateCamera(cam);
                sceneLobbyCamera = cam;
            }
        }

        public void RestoreLobbySceneCamera()
        {
            EnsureSceneCameraActive();

            if (sceneLobbyCamera != null)
            {
                sceneLobbyCamera.transform.SetParent(originalCameraParent);
                sceneLobbyCamera.transform.position = hasSavedCameraTransform ? originalCameraPosition : DefaultLobbyCamPosition;
                sceneLobbyCamera.transform.rotation = hasSavedCameraTransform ? originalCameraRotation : DefaultLobbyCamRotation;
                ActivateCamera(sceneLobbyCamera);
            }

            SetCursorLocked(false);
        }

        public void EnsureSettingsModal()
        {
            if (settingsModal == null)
            {
                settingsModal = GetComponentInChildren<LobbySettingsModal>(true)
                                ?? FindFirstObjectByType<LobbySettingsModal>(FindObjectsInactive.Include);
            }
        }

        public void HandleShopClicked()
        {
            EnsureShopModal();
            if (shopModal != null)
                shopModal.ToggleShop();
            else
                Debug.LogError("[LobbyCoordinator] LobbyShopManager not found.");
        }

        public void EnsureShopModal()
        {
            if (shopModal == null)
            {
                shopModal = GetComponentInChildren<LobbyShopManager>(true)
                            ?? FindFirstObjectByType<LobbyShopManager>(FindObjectsInactive.Include);
            }
        }

        public void HandleMatchHistoryClicked()
        {
            if (historyModal != null) historyModal.ToggleModal();
        }

        public async void RefreshCoinsSilentlyFromBackend()
        {
            try
            {
                if (ApiManager.Instance == null || !ApiManager.HasValidServerSession) return;

                var profile = await ApiManager.Instance.GetMyProfileAsync();
                if (profile != null)
                {
                    LobbyShopManager.SetCoins(profile.coins);
                    UpdateAccountProfile();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LobbyCoordinator] RefreshCoinsSilentlyFromBackend: {ex.Message}");
            }
        }

        public void BindUserProfileClick()
        {
            if (btnProfileCard == null) return;

            ColorBlock cb = btnProfileCard.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btnProfileCard.colors = cb;

            var img = btnProfileCard.GetComponent<Image>();
            if (img != null) img.raycastTarget = true;

            foreach (var childGraphic in btnProfileCard.GetComponentsInChildren<Graphic>(true))
            {
                if (childGraphic.gameObject != btnProfileCard.gameObject)
                    childGraphic.raycastTarget = false;
            }

            if (btnProfileCard.GetComponent<UIButtonHoverEffect>() == null)
                btnProfileCard.gameObject.AddComponent<UIButtonHoverEffect>();

            BindButton(btnProfileCard, HandleNicknameClicked);
        }

        [ContextMenu("Open Nickname Modal (Test)")]
        public void HandleNicknameClicked()
        {
            EnsureNicknameModal();
            if (nicknameModal != null)
                nicknameModal.Open();
            else if (LobbyNicknameModal.Instance != null)
                LobbyNicknameModal.Instance.Open();
            else
                Debug.LogError("[LobbyCoordinator] LobbyNicknameModal not found.");
        }

        public void EnsureNicknameModal()
        {
            if (nicknameModal != null) return;

            nicknameModal = GetComponentInChildren<LobbyNicknameModal>(true)
                            ?? FindFirstObjectByType<LobbyNicknameModal>(FindObjectsInactive.Include);

            if (nicknameModal == null)
            {
                GameObject prefab = Resources.Load<GameObject>("UI/Modal_Nickname");
                if (prefab != null)
                {
                    GameObject inst = Instantiate(prefab, transform);
                    inst.name = "Modal_Nickname";
                    nicknameModal = inst.GetComponent<LobbyNicknameModal>();
                    inst.SetActive(false);
                }
            }
        }

        public void UpdateAccountProfile()
        {
            string username = PlayerProfileManager.GetNickname();
            TMP_Text targetText = txtUsername != null ? txtUsername : txtAccountName;

            if (targetText != null)
            {
                targetText.text = username;
                targetText.overflowMode = TextOverflowModes.Ellipsis;
                targetText.textWrappingMode = TextWrappingModes.NoWrap;
            }

            UpdateCurrencyBadge();
        }

        public void UpdateCurrencyBadge()
        {
            if (txtCurrencyBadge != null)
            {
                txtCurrencyBadge.text = LobbyShopManager.GetCoins().ToString("N0");
            }
        }

        private void HandleNicknameChanged(string newName) => UpdateAccountProfile();
        private void HandleCoinsChanged(int newCoins) => UpdateCurrencyBadge();
        private void HandleRoomEntered(string code, bool isHost) => SetLobbyState(true, code, isHost);

        private void HandleRoomJoinedNetwork(string code)
        {
            Debug.Log($"<color=#00FF88>[LobbyCoordinator] Client joined room over network: {code}</color>");
            SetLobbyState(true, code, isHost: false);
        }

        private void HandlePlayerJoinedNetwork(NetworkRunner runner, PlayerRef player)
        {
            Debug.Log($"<color=#00FF88>[LobbyCoordinator] Player {player.PlayerId} joined room.</color>");
            if (rosterModule != null) rosterModule.RefreshRoster();
        }

        private void HandleLobbyEscape()
        {
            if (IsSettingsModalOpen)
            {
                settingsModal.Close();
                return;
            }

            if (!IsInRoom && panelPreRoom != null && panelPreRoom.activeSelf)
            {
                var mainMenu = FindFirstObjectByType<QuizBattle.LobbyMainMenuPanel>(FindObjectsInactive.Include);
                if (mainMenu != null)
                {
                    panelPreRoom.SetActive(false);
                    mainMenu.gameObject.SetActive(true);
                }
                return;
            }

            var modeSelect = FindFirstObjectByType<QuizBattle.QuizBattleModeSelectModal>(FindObjectsInactive.Include);
            if (modeSelect != null && modeSelect.gameObject.activeInHierarchy) return;

            var quizBattle = FindFirstObjectByType<QuizBattle.QuizBattleController>(FindObjectsInactive.Include);
            if (quizBattle != null && quizBattle.gameObject.activeInHierarchy) return;

            if (IsShopModalOpen || IsHistoryModalOpen || (nicknameModal != null && nicknameModal.gameObject.activeSelf))
                return;

            SetPanelsHiddenForModal(true);
            HandleSettingsClicked();
        }

        private void HandleSettingsClicked()
        {
            EnsureSettingsModal();
            if (settingsModal != null)
                settingsModal.Open();
            else
                Debug.LogError("[LobbyCoordinator] LobbySettingsModal not found.");
        }

        private void HandleWsCoinsUpdated(int coins, string source, long orderCode)
        {
            _pendingWsCoins = coins;
            _hasPendingWsCoins = true;
        }

        private void CheckReturnedFromGame(bool forceRefresh = false)
        {
            bool returned = LobbyUIManager.ReturnedFromGame;
            if (returned) LobbyUIManager.ReturnedFromGame = false;
            if (returned || forceRefresh)
                RefreshCoinsSilentlyFromBackend();
        }

        private void SyncHostMapToClient()
        {
            var net = NetWorkManager.Instance ?? FindAnyObjectByType<NetWorkManager>();
            if (net == null || net.runner == null || !net.runner.IsRunning || net.runner.IsServer) return;

            int hostMapIndex = -1;
            var host = LobbyPlayer3D.GetHostPlayer();
            if (host != null)
            {
                hostMapIndex = host.SelectedMapIndex;
            }
            else
            {
                var pcs = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
                foreach (var pc in pcs)
                {
                    if (pc != null && pc.Object != null && pc.Object.HasStateAuthority)
                    {
                        hostMapIndex = pc.SelectedMapIndex;
                        break;
                    }
                }
            }

            if (hostMapIndex >= 0 && mapModule != null && mapModule.SelectedMapIndex != hostMapIndex)
            {
                mapModule.SetMapIndex(hostMapIndex);
            }
        }

        private void CacheSceneLobbyCamera()
        {
            if (sceneLobbyCamera == null)
            {
                sceneLobbyCamera = FindSceneMainCamera();
                if (sceneLobbyCamera == null && Camera.main != null && Camera.main.gameObject.scene == gameObject.scene)
                    sceneLobbyCamera = Camera.main;
            }

            if (sceneLobbyCamera != null && !hasSavedCameraTransform)
            {
                originalCameraPosition = sceneLobbyCamera.transform.position;
                originalCameraRotation = sceneLobbyCamera.transform.rotation;
                originalCameraParent = sceneLobbyCamera.transform.parent;
                hasSavedCameraTransform = true;
            }
        }

        private Camera FindSceneMainCamera()
        {
            foreach (var cam in Resources.FindObjectsOfTypeAll<Camera>())
            {
                if (cam != null && cam.gameObject.scene == gameObject.scene
                    && (cam.name.Contains("Main Camera") || cam.CompareTag("MainCamera")))
                {
                    return cam;
                }
            }
            return null;
        }

        private void DisableDarkOverlayRaycasts()
        {
            // Keep Dark_Overlay non-blocking in-room so clicks reach the 3D character podium.
            var overlayTr = transform.Find("Dark_Overlay");
            if (overlayTr == null) return;

            var img = overlayTr.GetComponent<Image>();
            if (img != null) img.raycastTarget = false;

            var cg = overlayTr.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.blocksRaycasts = false;
                cg.interactable = false;
            }
        }

        private void SetLegacyInRoomPanelActive(GameObject panel, bool active)
        {
            if (panel != null && (panelInRoom == null || !panel.transform.IsChildOf(panelInRoom.transform)))
            {
                panel.SetActive(active);
            }
        }

        private static void BindButton(Button button, UnityAction action)
        {
            if (button == null) return;
            button.onClick.RemoveListener(action);
            button.onClick.AddListener(action);
        }

        private static void ActivateCamera(Camera cam)
        {
            cam.gameObject.SetActive(true);
            cam.enabled = true;
            cam.tag = "MainCamera";
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private static void DestroyAll<T>() where T : Component
        {
            var items = FindObjectsByType<T>(FindObjectsSortMode.None);
            foreach (var item in items)
            {
                if (item != null) Destroy(item.gameObject);
            }
        }
    }
}
