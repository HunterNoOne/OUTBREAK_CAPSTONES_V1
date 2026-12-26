using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using Outbreak.UI;
using OUTBREAK.UI;

namespace OUTBREAK.DCA
{
    /// <summary>
    /// Bộ điều phối chính (<b>Facade / Orchestrator</b>) cho Máy Tính Bảng DCA ở chế độ Screen Space - Overlay.
    /// - Ủy quyền hiệu ứng đóng/mở cho <see cref="DCATabletAnimator"/> (SRP).
    /// - Quản lý đa hình các tab thông qua <see cref="IDCATabletView"/> / <see cref="DCATabletViewBase"/> (Template Method).
    /// - SwitchView() luôn tắt toàn bộ panel trước khi bật đúng 1 view đích (không chồng chéo UI).
    /// - Nút Đóng (Btn_CloseDashboard), phím E và ESC luôn đóng tablet ngay lập tức.
    /// </summary>
    public class DCATabletScreenController : MonoBehaviour
    {
        public static DCATabletScreenController Instance { get; private set; }
        public static bool IsTabletOpen { get; private set; }
        public static int LastClosedFrame { get; private set; } = -1;
        public static int LastToggleFrame { get; private set; } = -1;
        public static float LastToggleUnscaledTime { get; private set; } = -10f;
        public const float ToggleCooldownSeconds = 0.18f;

        public static bool IsToggleOnCooldown =>
            Time.frameCount <= LastToggleFrame + 1 ||
            (Time.unscaledTime - LastToggleUnscaledTime) < ToggleCooldownSeconds;

        public static bool BlocksPause => IsTabletOpen || Time.frameCount == LastClosedFrame;
        public static bool BlocksWorldInteraction =>
            IsTabletOpen || Time.frameCount <= LastClosedFrame + 1 || Time.frameCount <= LastToggleFrame + 1;

        private const int OverlaySortingOrder = 150;

        public enum TabletView
        {
            MiniMap = 0,
            CCTV = 1,
            BioRadar = 2,
            GeneratorStatus = 3,
            RobotControl = 4,
            Evacuation = 5
        }

        [Header("Menu Items (Cột bên trái)")]
        [SerializeField] private Button btnMiniMap;
        [SerializeField] private Button btnSecurityCamera;
        [SerializeField] private Button btnBioRadar;
        [SerializeField] private Button btnGeneratorStatus;
        [SerializeField] private Button btnRobotControl;
        [SerializeField] private Button btnEvacuation;

        [Header("Sub-Views (Khung bên phải)")]
        [SerializeField] private GameObject viewMiniMap;
        [SerializeField] private GameObject viewCCTV;
        [SerializeField] private RawImage[] cctvRawImages;
        [SerializeField] private TextMeshProUGUI[] cctvLabels;
        [SerializeField] private GameObject viewRadar;
        [SerializeField] private GameObject viewGeneratorStatus;
        [SerializeField] private GameObject viewRobotControl;
        [SerializeField] private TextMeshProUGUI textRobotControlStatus;

        [Header("Visual Selection Colors")]
        [SerializeField] private Color selectedColor = new Color(0f, 0.94f, 1f, 1f); // Neon Cyan
        [SerializeField] private Color normalColor = new Color(0.1f, 0.16f, 0.22f, 0.95f); // Dark Slate

        [Header("Status & Log Display")]
        [SerializeField] private TextMeshProUGUI textSystemLog;
        [SerializeField] private TextMeshProUGUI textCurrentMode;

        [Header("Evacuation Selection (Bãi Đáp Trực Thăng)")]
        [SerializeField] private GameObject panelEvacChoice;
        [SerializeField] private Button btnHelipadAlpha;
        [SerializeField] private Button btnHelipadBeta;
        [SerializeField] private TextMeshProUGUI textEvacTimer;
        [SerializeField] private Button btnCloseDashboard;

        // ── OOP Collaborators & State ────────────────────────────────────
        private readonly DCATabletAnimator _animator = new DCATabletAnimator();
        private readonly Dictionary<TabletView, IDCATabletView> _views = new Dictionary<TabletView, IDCATabletView>();
        private DCATabletEvacuationView _evacuationView;
        private DCATabletSecurityCameraView _securityCameraView;
        private IDCATabletView _activeView;

        private readonly List<Button> _menuButtons = new List<Button>();
        private readonly List<TextMeshProUGUI> _menuTexts = new List<TextMeshProUGUI>();
        private readonly List<Image> _menuBackgrounds = new List<Image>();

        private readonly List<Button> _doorButtons = new List<Button>();
        private readonly Dictionary<Button, Vector3> _originalDoorScales = new Dictionary<Button, Vector3>();
        private readonly HashSet<Button> _hoverBoundDoorButtons = new HashSet<Button>();
        private readonly List<Canvas> _hiddenExternalCanvases = new List<Canvas>();
        private Button _hoveredDoorButton;
        private Button _flashedDoorButton;

        private TabletView _currentView = TabletView.MiniMap;
        private global::PlayerController _ownerPlayer;
        private bool _initialized;
        private bool _buttonsBound;
        private int _openedFrame = -1;

        public bool IsHeldByLocalPlayer => IsTabletOpen;
        public bool IsBrowsingDoors => IsTabletOpen && _currentView == TabletView.MiniMap;

        // ─────────────────────────────────────────────────────────────────
        // Singleton / Instantiation
        // ─────────────────────────────────────────────────────────────────

        private static bool IsScreenSpaceOverlay(DCATabletScreenController ctrl)
        {
            if (ctrl == null) return false;
            var canvas = ctrl.GetComponent<Canvas>();
            return canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay;
        }

        public static DCATabletScreenController EnsureInstance()
        {
            if (Instance != null && IsScreenSpaceOverlay(Instance))
                return Instance;

            var all = FindObjectsByType<DCATabletScreenController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (IsScreenSpaceOverlay(all[i]))
                {
                    Instance = all[i];
                    return all[i];
                }
            }

            var prefab = Resources.Load<GameObject>("UI/DCA_TabletScreenCanvas");
            if (prefab != null)
            {
                var go = Instantiate(prefab);
                go.name = "DCA_TabletScreenCanvas";
                var ctrl = go.GetComponent<DCATabletScreenController>();
                if (ctrl == null)
                    ctrl = go.GetComponentInChildren<DCATabletScreenController>(true);
                if (ctrl != null)
                {
                    Instance = ctrl;
                    return ctrl;
                }
            }

            Debug.LogWarning("[DCATabletScreenController] Không tìm thấy Prefab tại Resources/UI/DCA_TabletScreenCanvas!");
            return null;
        }

        // ─────────────────────────────────────────────────────────────────
        // Unity Lifecycle
        // ─────────────────────────────────────────────────────────────────

        private void Awake()
        {
            if (Instance == null && IsScreenSpaceOverlay(this))
            {
                Instance = this;
            }
            EnsureInitialized();
        }

        private void Start()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            // Nếu Canvas ScreenSpaceOverlay được bật trực tiếp từ bên ngoài (không qua OpenTablet),
            // vẫn đồng bộ IsTabletOpen = true để khóa di chuyển, giải phóng chuột và cho phép đóng bằng ESC / Btn_CloseDashboard.
            if (!IsTabletOpen && !_animator.IsAnimatingClose && IsScreenSpaceOverlay(this))
            {
                EnsureInitialized();
                _openedFrame = Time.frameCount;
                LastToggleFrame = Time.frameCount;
                LastToggleUnscaledTime = Time.unscaledTime;
                IsTabletOpen = true;
                EscapeInputCoordinator.RegisterBlocker(this);
                Instance = this;
                HideExternalGameplayCanvases();
                SetPlayerInputLocked(true);

                var cg = _animator.PanelCanvasGroup;
                if (cg != null)
                {
                    cg.alpha = 1f;
                    cg.interactable = true;
                    cg.blocksRaycasts = true;
                }

                var raycaster = GetComponent<GraphicRaycaster>();
                if (raycaster != null) raycaster.ignoreReversedGraphics = false;
            }
        }

        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            AutoBindReferences();
            SetupMenuLists();
            RefreshDoorButtons();
            _animator.EnsureTargets(transform);

            _evacuationView = new DCATabletEvacuationView(
                panelEvacChoice,
                textEvacTimer,
                btnHelipadAlpha,
                btnHelipadBeta,
                OnSelectHelipadClicked,
                LogMessage);

            _securityCameraView = new DCATabletSecurityCameraView(
                viewCCTV,
                cctvRawImages,
                cctvLabels,
                LogMessage);

            _views.Clear();
            _views[TabletView.CCTV] = _securityCameraView;
            _views[TabletView.Evacuation] = _evacuationView;

            BindButtons();
            DeactivateAllViewPanels();
        }

        private void BindButtons()
        {
            if (_buttonsBound) return;
            _buttonsBound = true;

            BindButton(btnMiniMap, () => SwitchView(TabletView.MiniMap));
            BindButton(btnSecurityCamera, () => SwitchView(TabletView.CCTV));
            BindButton(btnBioRadar, () => SwitchView(TabletView.BioRadar));
            BindButton(btnGeneratorStatus, () => SwitchView(TabletView.GeneratorStatus));
            BindButton(btnRobotControl, () => SwitchView(TabletView.RobotControl));
            BindButton(btnEvacuation, OnEvacuationTabClicked);
            BindButton(btnCloseDashboard, CloseTablet);

            _evacuationView?.BindButtons();
        }

        private void BindButton(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null || action == null) return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(PlayBeep);
            button.onClick.AddListener(action);
        }

        [Header("Tablet Audio")]
        [SerializeField] private AudioSource tabletAudioSource;
        [SerializeField] private AudioClip beepClip;
        [SerializeField] private AudioClip confirmClip;

        public void PlayBeep()
        {
            if (beepClip == null)
            {
                Debug.LogWarning("[DCATablet] beepClip chưa được gán trong Inspector!");
                return;
            }
            EnsureTabletAudioSource();
            tabletAudioSource.PlayOneShot(beepClip, 1f);
        }

        public void PlayConfirm()
        {
            if (confirmClip == null)
            {
                Debug.LogWarning("[DCATablet] confirmClip chưa được gán trong Inspector!");
                return;
            }
            EnsureTabletAudioSource();
            tabletAudioSource.PlayOneShot(confirmClip, 1f);
        }

        private void EnsureTabletAudioSource()
        {
            if (tabletAudioSource == null)
            {
                tabletAudioSource = GetComponent<AudioSource>();
                if (tabletAudioSource == null)
                    tabletAudioSource = gameObject.AddComponent<AudioSource>();
            }
            tabletAudioSource.playOnAwake = false;
            tabletAudioSource.spatialBlend = 0f;
            tabletAudioSource.mute = false;
        }

        private void OnDisable()
        {
            EscapeInputCoordinator.UnregisterBlocker(this);
            _animator.Cancel(this);
            CloseSecurityCameraIfOpen();
            RestoreExternalGameplayCanvases();

            if (IsTabletOpen)
            {
                IsTabletOpen = false;
                SetPlayerInputLocked(false);
            }
            else if (_ownerPlayer != null)
            {
                var detector = _ownerPlayer.GetComponent<PlayerInteractionDetector>();
                if (detector == null) detector = _ownerPlayer.GetComponentInChildren<PlayerInteractionDetector>(true);
                if (detector != null) detector.enabled = true;
                var cam = _ownerPlayer.GetComponent<PlayerCamera>();
                if (cam == null) cam = _ownerPlayer.GetComponentInChildren<PlayerCamera>(true);
                if (cam != null) cam.enabled = true;
            }

            _ownerPlayer = null;
            ResetDoorButtonVisuals();
        }

        private void OnDestroy()
        {
            EscapeInputCoordinator.UnregisterBlocker(this);
            RestoreExternalGameplayCanvases();

            if (IsTabletOpen)
            {
                IsTabletOpen = false;
                SetPlayerInputLocked(false);
            }

            if (Instance == this)
                Instance = null;
        }

        // ─────────────────────────────────────────────────────────────────
        // Open / Close
        // ─────────────────────────────────────────────────────────────────

        public void OpenTablet(global::PlayerController player)
        {
            if (player == null) return;

            var ps = player.GetComponent<OUTBREAK.Game.PlayerState>();
            if (ps == null) ps = player.GetComponentInChildren<OUTBREAK.Game.PlayerState>();
            if (ps != null && (ps.IsInfected || ps.IsIncapacitated))
                return;

            // Tự động đóng các UI khác đang mở để tránh chồng chéo giao diện
            CloseConflictingUIs();
            HideExternalGameplayCanvases();

            _ownerPlayer = player;
            _openedFrame = Time.frameCount;
            LastToggleFrame = Time.frameCount;
            LastToggleUnscaledTime = Time.unscaledTime;
            IsTabletOpen = true;
            EscapeInputCoordinator.RegisterBlocker(this);
            Instance = this;

            gameObject.SetActive(true);
            EnsureInitialized();

            // Đảm bảo Canvas ở chế độ ScreenSpaceOverlay, sortingOrder 150 (trên TaskListUI) và có GraphicRaycaster
            var canvas = GetComponent<Canvas>();
            if (canvas != null)
            {
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.overrideSorting = true;
                canvas.sortingOrder = OverlaySortingOrder;
            }
            var raycaster = GetComponent<GraphicRaycaster>();
            if (raycaster == null)
            {
                raycaster = gameObject.AddComponent<GraphicRaycaster>();
            }
            // Some door buttons on the minimap use negative Y scale; allow mouse clicks on them.
            raycaster.ignoreReversedGraphics = false;
            if (btnCloseDashboard != null && !btnCloseDashboard.gameObject.activeSelf)
            {
                btnCloseDashboard.gameObject.SetActive(true);
            }

            SetPlayerInputLocked(true);
            SwitchView(TabletView.MiniMap);
            _animator.PlayOpen(this);
        }

        public void CloseTablet()
        {
            if (!IsTabletOpen && !gameObject.activeSelf) return;

            LastClosedFrame = Time.frameCount;
            LastToggleFrame = Time.frameCount;
            LastToggleUnscaledTime = Time.unscaledTime;
            IsTabletOpen = false;
            EscapeInputCoordinator.UnregisterBlocker(this);

            _activeView?.OnExit();
            _activeView = null;
            CloseSecurityCameraIfOpen();

            SetPlayerInputLocked(false);
            RestoreExternalGameplayCanvases();
            DeactivateAllViewPanels();

            _animator.PlayClose(this, () =>
            {
                _ownerPlayer = null;
                if (this != null && gameObject != null)
                {
                    gameObject.SetActive(false);
                }
            });
        }

        private static void CloseConflictingUIs()
        {
            if (Outbreak.UI.InventoryUIManager.IsBagOpen)
            {
                var bag = Outbreak.UI.InventoryUIManager.EnsureInstanceInScene();
                if (bag != null) bag.CloseBag();
            }

            if (QuizUIController.IsQuizOpen && QuizUIController.Instance != null)
            {
                QuizUIController.Instance.ForceClose();
            }

            if (Outbreak.Crafting.CraftingUI.IsOpen && Outbreak.Crafting.CraftingUI.Instance != null)
            {
                Outbreak.Crafting.CraftingUI.Instance.Close(true);
            }

            Outbreak.Interaction.InteractionUI.Instance?.Hide();
        }

        private void HideExternalGameplayCanvases()
        {
            var allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < allCanvases.Length; i++)
            {
                Canvas c = allCanvases[i];
                if (c == null || !c.enabled) continue;
                if (c.transform == transform || c.transform.IsChildOf(transform) || transform.IsChildOf(c.transform))
                    continue;
                if (c.renderMode != RenderMode.ScreenSpaceOverlay && c.renderMode != RenderMode.ScreenSpaceCamera)
                    continue;
                // Chỉ bỏ qua Canvas chứa GamePauseUI khi game đang thực sự tạm dừng (tránh bỏ sót PlayerHUDCanvas chứa thanh máu)
                if (GamePauseUI.IsGamePaused && (c.GetComponentInParent<GamePauseUI>() != null || c.GetComponentInChildren<GamePauseUI>(true) != null))
                    continue;

                c.enabled = false;
                if (!_hiddenExternalCanvases.Contains(c))
                {
                    _hiddenExternalCanvases.Add(c);
                }
            }
        }

        private void RestoreExternalGameplayCanvases()
        {
            for (int i = 0; i < _hiddenExternalCanvases.Count; i++)
            {
                Canvas c = _hiddenExternalCanvases[i];
                if (c != null)
                {
                    c.enabled = true;
                }
            }
            _hiddenExternalCanvases.Clear();
        }

        private void SetPlayerInputLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;

            if (_ownerPlayer != null)
            {
                var detector = _ownerPlayer.GetComponent<PlayerInteractionDetector>();
                if (detector == null) detector = _ownerPlayer.GetComponentInChildren<PlayerInteractionDetector>(true);
                if (detector != null) detector.enabled = !locked;

                var cam = _ownerPlayer.GetComponent<PlayerCamera>();
                if (cam == null) cam = _ownerPlayer.GetComponentInChildren<PlayerCamera>(true);
                if (cam != null) cam.enabled = !locked;
            }
        }

        // ─────────────────────────────────────────────────────────────────
        // Update & Input
        // ─────────────────────────────────────────────────────────────────

        private void Update()
        {
            var kb = Keyboard.current;
            bool escPressed = kb != null && kb.escapeKey.wasPressedThisFrame;
            bool eToggleClose = kb != null && kb.eKey.wasPressedThisFrame &&
                                Time.frameCount > _openedFrame && !IsToggleOnCooldown;

            if (!IsTabletOpen)
            {
                if (escPressed && !_animator.IsAnimatingClose && gameObject.activeSelf)
                {
                    EscapeInputCoordinator.ConsumeEscapeThisFrame();
                    CloseTablet();
                }
                return;
            }

            if (ShouldAutoCloseTablet())
            {
                CloseTablet();
                return;
            }

            if (escPressed || eToggleClose)
            {
                if (escPressed) EscapeInputCoordinator.ConsumeEscapeThisFrame();
                CloseTablet();
                return;
            }

            // Tick view hiện tại hoặc cập nhật thông báo Sơ tán khi đang ở tab khác
            if (_activeView != null)
            {
                _activeView.OnTick(Time.unscaledDeltaTime);
            }
            else
            {
                _evacuationView?.TickInactivePrompt();
            }

            if (kb == null) return;

            if (_currentView == TabletView.RobotControl)
            {
                HandleRobotControlInput(kb);
            }
        }

        private void LateUpdate()
        {
            if (IsTabletOpen)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;

                // Giữ các Canvas HUD bên ngoài luôn tắt (phòng trường hợp script HUD khác tự bật lại trong Update)
                for (int i = 0; i < _hiddenExternalCanvases.Count; i++)
                {
                    Canvas c = _hiddenExternalCanvases[i];
                    if (c != null && c.enabled)
                    {
                        c.enabled = false;
                    }
                }
            }
        }

        private bool ShouldAutoCloseTablet()
        {
            if (_ownerPlayer != null)
            {
                if (_ownerPlayer.Object == null || !_ownerPlayer.Object.IsValid)
                    return true;

                var ps = _ownerPlayer.GetComponent<OUTBREAK.Game.PlayerState>();
                if (ps == null) ps = _ownerPlayer.GetComponentInChildren<OUTBREAK.Game.PlayerState>();
                if (ps != null && (ps.IsIncapacitated || ps.IsInfected))
                    return true;
            }

            var tm = Outbreak.Game.TaskManager.Instance;
            if (tm != null && (tm.IsGameWon || tm.IsGameLost))
                return true;

            return false;
        }

        // ─────────────────────────────────────────────────────────────────
        // View Switching (Single Source of Truth — zero overlapping panels)
        // ─────────────────────────────────────────────────────────────────

        public void SetView(TabletView view) => SwitchView(view);

        public void SwitchView(TabletView target)
        {
            if (_activeView != null)
            {
                _activeView.OnExit();
                _activeView = null;
            }

            // Tắt toàn bộ panel trước khi bật đúng 1 view đích
            if (target != TabletView.CCTV)
            {
                CloseSecurityCameraIfOpen();
            }
            DeactivateAllViewPanels();
            ResetDoorButtonVisuals();

            _currentView = target;

            if (_views.TryGetValue(target, out var managedView))
            {
                _activeView = managedView;
                managedView.OnEnter();
            }
            else
            {
                switch (target)
                {
                    case TabletView.MiniMap:
                        if (viewMiniMap != null) viewMiniMap.SetActive(true);
                        RefreshDoorButtons();
                        LogMessage("Hover a room and click to lock (45s) | [E] or [ESC] Close");
                        break;

                    case TabletView.BioRadar:
                        if (viewRadar != null)
                        {
                            viewRadar.SetActive(true);
                            var scanner = viewRadar.GetComponentInChildren<ItemRadarScanner>(true);
                            if (scanner != null) scanner.SetRadarActive(true);
                        }
                        LogMessage("Bio-Radar 40m active | [ESC] Close");
                        break;

                    case TabletView.GeneratorStatus:
                        if (viewGeneratorStatus != null) viewGeneratorStatus.SetActive(true);
                        LogMessage("Power grid & generator status | [ESC] Close");
                        break;

                    case TabletView.RobotControl:
                        if (viewRobotControl != null) viewRobotControl.SetActive(true);
                        UpdateRobotControlDisplay();
                        LogMessage("[Q]/[E] Switch Robot | [J]/[L] Select Route | [SPACE] Confirm");
                        break;
                }
            }

            UpdateModeHeader(target);
            UpdateNavHighlight(target);
        }

        private void CloseSecurityCameraIfOpen()
        {
            if (_securityCameraView != null)
            {
                _securityCameraView.ForceCloseCameraIfActive();
            }
        }

        private void DeactivateAllViewPanels()
        {
            if (viewMiniMap != null) viewMiniMap.SetActive(false);
            if (viewCCTV != null) viewCCTV.SetActive(false);
            if (viewRadar != null) viewRadar.SetActive(false);
            if (viewGeneratorStatus != null) viewGeneratorStatus.SetActive(false);
            if (viewRobotControl != null) viewRobotControl.SetActive(false);
            if (panelEvacChoice != null) panelEvacChoice.SetActive(false);
        }

        private void UpdateModeHeader(TabletView view)
        {
            if (textCurrentMode == null) return;

            if (_views.TryGetValue(view, out var managedView))
            {
                textCurrentMode.text = managedView.ModeLabel;
                return;
            }

            switch (view)
            {
                case TabletView.MiniMap: textCurrentMode.text = "MAP & DOORS"; break;
                case TabletView.CCTV: textCurrentMode.text = "CAMERA CCTV"; break;
                case TabletView.BioRadar: textCurrentMode.text = "BIO-RADAR 40M"; break;
                case TabletView.GeneratorStatus: textCurrentMode.text = "GENERATOR"; break;
                case TabletView.RobotControl: textCurrentMode.text = "ROBOT CONTROL"; break;
                case TabletView.Evacuation: textCurrentMode.text = "SELECT EVAC ZONE"; break;
            }
        }

        public void OnEvacuationTabClicked()
        {
            SwitchView(TabletView.Evacuation);
        }

        public void OnSelectHelipadClicked(int index)
        {
            if (_evacuationView != null && !_evacuationView.CanChooseHelipad())
                return;

            var tm = Outbreak.Game.TaskManager.Instance;
            if (tm != null)
            {
                tm.SetSelectedHelipad(index);
                string padName = index == 0 ? "ZONE A - ALPHA (WEST GATE)" : "ZONE B - BETA (EAST GATE)";
                LogMessage($"[DCA] Helicopter landing zone assigned: {padName}!");
            }

            _evacuationView?.RefreshState(true);
        }

        public void SetSystemLog(string message) => LogMessage(message);

        private void LogMessage(string msg)
        {
            if (textSystemLog != null)
            {
                textSystemLog.text = msg;
                textSystemLog.gameObject.SetActive(true);
            }
        }

        // ─────────────────────────────────────────────────────────────────
        // Reference Auto-Binding & Nav Highlight
        // ─────────────────────────────────────────────────────────────────

        private void AutoBindReferences()
        {
            Transform root = transform;

            if (btnMiniMap == null) btnMiniMap = FindChildComponent<Button>(root, "Btn_MiniMap");
            if (btnSecurityCamera == null) btnSecurityCamera = FindChildComponent<Button>(root, "Btn_SecurityCamera");
            if (btnBioRadar == null) btnBioRadar = FindChildComponent<Button>(root, "Btn_BioRadar");
            if (btnGeneratorStatus == null) btnGeneratorStatus = FindChildComponent<Button>(root, "Btn_GeneratorStatus");
            if (btnRobotControl == null)
            {
                btnRobotControl = FindChildComponent<Button>(root, "Btn_RobotControl");
                if (btnRobotControl == null) btnRobotControl = FindChildComponent<Button>(root, "btn_RobotControl");
            }
            if (btnEvacuation == null) btnEvacuation = FindChildComponent<Button>(root, "Btn_Evacuation");

            if (viewMiniMap == null)
            {
                viewMiniMap = FindChildGameObject(root, "View_Minimap");
                if (viewMiniMap == null) viewMiniMap = FindChildGameObject(root, "View_MiniMap");
            }
            if (viewCCTV == null) viewCCTV = FindChildGameObject(root, "View_CCTV");
            if (viewRadar == null) viewRadar = FindChildGameObject(root, "View_Radar");
            if (viewGeneratorStatus == null) viewGeneratorStatus = FindChildGameObject(root, "View_GeneratorStatus");
            if (viewRobotControl == null) viewRobotControl = FindChildGameObject(root, "View_RobotControl");

            if (textRobotControlStatus == null && viewRobotControl != null)
                textRobotControlStatus = viewRobotControl.GetComponentInChildren<TextMeshProUGUI>(true);

            if (textSystemLog == null) textSystemLog = FindChildComponent<TextMeshProUGUI>(root, "Text_AlertMessage");
            if (textCurrentMode == null) textCurrentMode = FindChildComponent<TextMeshProUGUI>(root, "Text_RoleBadge");

            if (panelEvacChoice == null) panelEvacChoice = FindChildGameObject(root, "Panel_EvacChoice");
            if (btnHelipadAlpha == null) btnHelipadAlpha = FindChildComponent<Button>(root, "Btn_Helipad_Alpha");
            if (btnHelipadBeta == null) btnHelipadBeta = FindChildComponent<Button>(root, "Btn_Helipad_Beta");
            if (textEvacTimer == null) textEvacTimer = FindChildComponent<TextMeshProUGUI>(root, "Text_EvacChoiceTimer");
            if (btnCloseDashboard == null) btnCloseDashboard = FindChildComponent<Button>(root, "Btn_CloseDashboard");
        }

        private void SetupMenuLists()
        {
            _menuButtons.Clear();
            _menuTexts.Clear();
            _menuBackgrounds.Clear();

            AddMenuItem(btnMiniMap);
            AddMenuItem(btnSecurityCamera);
            AddMenuItem(btnBioRadar);
            AddMenuItem(btnGeneratorStatus);
            AddMenuItem(btnRobotControl);
            AddMenuItem(btnEvacuation);
        }

        private void AddMenuItem(Button btn)
        {
            if (btn == null) return;
            _menuButtons.Add(btn);
            _menuTexts.Add(btn.GetComponentInChildren<TextMeshProUGUI>(true));
            _menuBackgrounds.Add(btn.GetComponent<Image>());
        }

        private void UpdateNavHighlight(TabletView activeView)
        {
            Button activeBtn = activeView switch
            {
                TabletView.MiniMap => btnMiniMap,
                TabletView.CCTV => btnSecurityCamera,
                TabletView.BioRadar => btnBioRadar,
                TabletView.GeneratorStatus => btnGeneratorStatus,
                TabletView.RobotControl => btnRobotControl,
                TabletView.Evacuation => btnEvacuation,
                _ => null
            };

            for (int i = 0; i < _menuButtons.Count; i++)
            {
                bool isSelected = _menuButtons[i] == activeBtn;
                if (_menuBackgrounds[i] != null)
                    _menuBackgrounds[i].color = isSelected ? selectedColor : normalColor;

                if (_menuTexts[i] != null)
                {
                    _menuTexts[i].color = isSelected ? Color.black : Color.white;
                    _menuTexts[i].fontStyle = isSelected ? FontStyles.Bold : FontStyles.Normal;
                }
            }
        }

        private static T FindChildComponent<T>(Transform parent, string childName) where T : Component
        {
            if (parent == null) return null;
            var all = parent.GetComponentsInChildren<T>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].gameObject.name.Equals(childName, StringComparison.OrdinalIgnoreCase))
                    return all[i];
            }
            return null;
        }

        private static GameObject FindChildGameObject(Transform parent, string childName)
        {
            if (parent == null) return null;
            var all = parent.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].gameObject.name.Equals(childName, StringComparison.OrdinalIgnoreCase))
                    return all[i].gameObject;
            }
            return null;
        }

        public void RefreshDoorButtons()
        {
            _doorButtons.Clear();
            if (viewMiniMap != null)
            {
                Transform container = viewMiniMap.transform.Find("Door_Buttons_Container");
                if (container == null)
                {
                    var allTrans = viewMiniMap.GetComponentsInChildren<Transform>(true);
                    for (int i = 0; i < allTrans.Length; i++)
                    {
                        if (allTrans[i].name.Equals("Door_Buttons_Container", StringComparison.OrdinalIgnoreCase))
                        {
                            container = allTrans[i];
                            break;
                        }
                    }
                }

                if (container != null)
                {
                    for (int i = 0; i < container.childCount; i++)
                    {
                        var child = container.GetChild(i);
                        var btn = child.GetComponent<Button>();
                        if (btn != null && child.gameObject.activeSelf)
                            _doorButtons.Add(btn);
                    }
                }

                if (_doorButtons.Count == 0)
                {
                    var bioBtns = viewMiniMap.GetComponentsInChildren<BioAutoDoorButton>(true);
                    for (int i = 0; i < bioBtns.Length; i++)
                    {
                        var btn = bioBtns[i].GetComponent<Button>();
                        if (btn != null && btn.gameObject.activeSelf && !_doorButtons.Contains(btn))
                            _doorButtons.Add(btn);
                    }
                }
            }

            foreach (var btn in _doorButtons)
            {
                if (btn == null) continue;
                if (!_originalDoorScales.ContainsKey(btn))
                    _originalDoorScales[btn] = btn.transform.localScale;
                BindDoorHoverEvents(btn);
            }
        }

        private void BindDoorHoverEvents(Button btn)
        {
            if (btn == null || !_hoverBoundDoorButtons.Add(btn)) return;

            var trigger = btn.GetComponent<EventTrigger>() ?? btn.gameObject.AddComponent<EventTrigger>();

            var enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enterEntry.callback.AddListener(_ => OnDoorPointerEnter(btn));
            trigger.triggers.Add(enterEntry);

            var exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exitEntry.callback.AddListener(_ => OnDoorPointerExit(btn));
            trigger.triggers.Add(exitEntry);
        }

        private void OnDoorPointerEnter(Button btn)
        {
            if (btn == null) return;

            if (_hoveredDoorButton != null && _hoveredDoorButton != btn)
                RestoreDoorButtonVisual(_hoveredDoorButton);

            _hoveredDoorButton = btn;

            if (!_originalDoorScales.TryGetValue(btn, out Vector3 baseScale))
            {
                baseScale = btn.transform.localScale;
                _originalDoorScales[btn] = baseScale;
            }
            btn.transform.localScale = new Vector3(baseScale.x * 1.06f, baseScale.y * 1.06f, baseScale.z);

            var outline = btn.GetComponent<Outline>() ?? btn.gameObject.AddComponent<Outline>();
            outline.enabled = true;
            outline.effectColor = _flashedDoorButton == btn
                ? new Color(0.2f, 1f, 0.4f, 1f)
                : new Color(0f, 0.95f, 1f, 1f);
            outline.effectDistance = new Vector2(2f, 2f);

            string doorName = GetDoorDisplayName(btn);
            var bioBtn = btn.GetComponent<BioAutoDoorButton>();
            if (bioBtn != null)
            {
                bioBtn.AutoBindDoorsIfEmpty();
                if (!bioBtn.AnyIsPowered())
                    LogMessage($"[ROOM] {doorName}: NO POWER");
                else if (bioBtn.AllAreClosed())
                    LogMessage($"[ROOM] {doorName}: LOCKED ({bioBtn.MaxRemainingLockdownTime():F0}s)");
                else if (bioBtn.AnyOnCooldown() && !bioBtn.AnyCanLockdown())
                    LogMessage($"[ROOM] {doorName}: COOLDOWN ({bioBtn.MaxRemainingCooldown():F0}s)");
                else
                    LogMessage($"[ROOM] {doorName}: READY — Click to lock (45s)");
            }
            else
            {
                LogMessage($"[ROOM] {doorName} — Click to toggle");
            }
        }

        private void OnDoorPointerExit(Button btn)
        {
            if (btn == null) return;
            if (_hoveredDoorButton == btn) _hoveredDoorButton = null;

            RestoreDoorButtonVisual(btn);

            if (_hoveredDoorButton == null && _currentView == TabletView.MiniMap)
                LogMessage("Hover a room and click to lock (45s) | [E] or [ESC] Close");
        }

        private void RestoreDoorButtonVisual(Button btn)
        {
            if (btn == null) return;
            if (_originalDoorScales.TryGetValue(btn, out Vector3 baseScale))
                btn.transform.localScale = baseScale;

            var outline = btn.GetComponent<Outline>();
            if (outline != null && _flashedDoorButton != btn)
                outline.enabled = false;
        }

        private void ResetDoorButtonVisuals()
        {
            _hoveredDoorButton = null;
            _flashedDoorButton = null;
            CancelInvoke(nameof(ResetFlashedDoorOutline));

            foreach (var btn in _doorButtons)
            {
                if (btn == null) continue;
                var outline = btn.GetComponent<Outline>();
                if (outline != null) outline.enabled = false;
                if (_originalDoorScales.TryGetValue(btn, out Vector3 baseScale))
                    btn.transform.localScale = baseScale;
            }
        }

        public void NotifyDoorLockdownIssued(Button targetBtn)
        {
            if (targetBtn == null) return;

            if (_flashedDoorButton != null && _flashedDoorButton != targetBtn)
                ResetFlashedDoorOutline();

            _flashedDoorButton = targetBtn;
            string doorName = GetDoorDisplayName(targetBtn);
            LogMessage($"► ISSUED 45S DOOR LOCKDOWN: {doorName}");

            var outline = targetBtn.GetComponent<Outline>() ?? targetBtn.gameObject.AddComponent<Outline>();
            outline.enabled = true;
            outline.effectColor = new Color(0.2f, 1f, 0.4f, 1f);
            outline.effectDistance = new Vector2(2f, 2f);

            CancelInvoke(nameof(ResetFlashedDoorOutline));
            Invoke(nameof(ResetFlashedDoorOutline), 0.25f);
        }

        private void ResetFlashedDoorOutline()
        {
            if (_flashedDoorButton == null) return;

            var btn = _flashedDoorButton;
            _flashedDoorButton = null;

            var outline = btn.GetComponent<Outline>();
            if (outline == null) return;

            if (_hoveredDoorButton == btn)
            {
                outline.effectColor = new Color(0f, 0.95f, 1f, 1f);
                outline.enabled = true;
            }
            else
            {
                outline.enabled = false;
            }
        }

        private static string GetDoorDisplayName(Button btn)
        {
            if (btn == null) return "DOOR";
            string rawName = btn.gameObject.name;
            if (rawName.StartsWith("Btn_BioDoor_", StringComparison.OrdinalIgnoreCase))
                rawName = rawName.Substring("Btn_BioDoor_".Length);
            else if (rawName.StartsWith("Btn_", StringComparison.OrdinalIgnoreCase))
                rawName = rawName.Substring("Btn_".Length);
            return rawName.Replace('_', ' ');
        }

        // ─────────────────────────────────────────────────────────────────
        // Robot Control Navigation
        // ─────────────────────────────────────────────────────────────────

        private int _selectedRobotIndex;
        private int _selectedAvailablePathIndex;
        private float _nextRobotDisplayRefreshTime;

        private static NPCRobotManager GetRobotManager()
        {
            var mgr = NPCRobotManager.Instance;
            if (mgr == null) mgr = FindAnyObjectByType<NPCRobotManager>();
            return mgr;
        }

        private static List<NPCRobot> GetRobotsList(NPCRobotManager mgr)
        {
            if (mgr != null)
            {
                if (mgr.Robots == null || mgr.Robots.Count == 0)
                    mgr.RefreshAllLists();
                if (mgr.Robots != null && mgr.Robots.Count > 0)
                    return new List<NPCRobot>(mgr.Robots);
            }

            var sceneRobots = FindObjectsByType<NPCRobot>(FindObjectsSortMode.None);
            return sceneRobots != null ? new List<NPCRobot>(sceneRobots) : new List<NPCRobot>();
        }

        private static List<NPCRobotPath> GetAvailablePaths(NPCRobot robot, NPCRobotManager mgr)
        {
            if (robot == null) return new List<NPCRobotPath>();
            if (mgr != null) return mgr.GetAvailablePathsForRobot(robot);

            var allPaths = FindObjectsByType<NPCRobotPath>(FindObjectsSortMode.None);
            var list = new List<NPCRobotPath>();
            if (allPaths != null)
            {
                for (int i = 0; i < allPaths.Length; i++)
                {
                    if (allPaths[i] != null && allPaths[i] != robot.CurrentPath)
                        list.Add(allPaths[i]);
                }
            }
            return list;
        }

        private void HandleRobotControlInput(Keyboard kb)
        {
            var mgr = GetRobotManager();
            var robots = GetRobotsList(mgr);

            if (robots == null || robots.Count == 0)
            {
                if (Time.unscaledTime >= _nextRobotDisplayRefreshTime)
                {
                    _nextRobotDisplayRefreshTime = Time.unscaledTime + 1f;
                    UpdateRobotControlDisplay();
                }
                return;
            }

            if (kb.qKey.wasPressedThisFrame)
            {
                _selectedRobotIndex = (_selectedRobotIndex - 1 + robots.Count) % robots.Count;
                _selectedAvailablePathIndex = 0;
                UpdateRobotControlDisplay();
            }
            else if (kb.eKey.wasPressedThisFrame)
            {
                _selectedRobotIndex = (_selectedRobotIndex + 1) % robots.Count;
                _selectedAvailablePathIndex = 0;
                UpdateRobotControlDisplay();
            }

            _selectedRobotIndex = Mathf.Clamp(_selectedRobotIndex, 0, robots.Count - 1);
            var currentRobot = robots[_selectedRobotIndex];
            var availablePaths = GetAvailablePaths(currentRobot, mgr);

            if (availablePaths.Count > 0)
            {
                if (kb.jKey.wasPressedThisFrame)
                {
                    _selectedAvailablePathIndex = (_selectedAvailablePathIndex - 1 + availablePaths.Count) % availablePaths.Count;
                    UpdateRobotControlDisplay();
                }
                else if (kb.lKey.wasPressedThisFrame)
                {
                    _selectedAvailablePathIndex = (_selectedAvailablePathIndex + 1) % availablePaths.Count;
                    UpdateRobotControlDisplay();
                }
                else if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                {
                    SelectAndDispatchPath(_selectedAvailablePathIndex);
                }
            }

            if (Time.unscaledTime >= _nextRobotDisplayRefreshTime)
            {
                _nextRobotDisplayRefreshTime = Time.unscaledTime + 0.5f;
                UpdateRobotControlDisplay();
            }
        }

        private void SelectAndDispatchPath(int candidateIndex)
        {
            var mgr = GetRobotManager();
            var robots = GetRobotsList(mgr);
            if (robots == null || robots.Count == 0) return;

            _selectedRobotIndex = Mathf.Clamp(_selectedRobotIndex, 0, robots.Count - 1);
            var currentRobot = robots[_selectedRobotIndex];
            var availablePaths = GetAvailablePaths(currentRobot, mgr);
            if (candidateIndex < 0 || candidateIndex >= availablePaths.Count) return;

            _selectedAvailablePathIndex = candidateIndex;
            var targetPath = availablePaths[candidateIndex];

            if (mgr != null)
                mgr.RequestAssignRobotPath(_selectedRobotIndex, candidateIndex);
            else
                currentRobot.AssignNewPath(targetPath);

            LogMessage($"[DCA] Dispatched '{currentRobot.RobotName}' to '{targetPath.PathName}'!");
            UpdateRobotControlDisplay();
        }

        public void UpdateRobotControlDisplay()
        {
            var mgr = GetRobotManager();
            var robots = GetRobotsList(mgr);

            if (textRobotControlStatus == null && viewRobotControl != null)
                textRobotControlStatus = viewRobotControl.GetComponentInChildren<TextMeshProUGUI>(true);
            if (textRobotControlStatus == null) return;

            if (robots == null || robots.Count == 0)
            {
                var sbEmpty = new System.Text.StringBuilder();
                sbEmpty.AppendLine("<size=120%><b><color=#00F0FF>=== TACTICAL NPC_ROBOT DISPATCH ===</color></b></size>");
                sbEmpty.AppendLine("<color=#FFCC00><b>[STATUS] NO NPC_ROBOT DETECTED IN AREA</b></color>");
                sbEmpty.AppendLine("• <b>[Q] / [E]</b>: Switch Robot  |  <b>[J] / [L]</b>: Select Route  |  <b>[SPACE]</b>: Confirm");
                textRobotControlStatus.text = sbEmpty.ToString();
                return;
            }

            _selectedRobotIndex = Mathf.Clamp(_selectedRobotIndex, 0, robots.Count - 1);
            var robot = robots[_selectedRobotIndex];
            var availablePaths = GetAvailablePaths(robot, mgr);

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("<size=120%><b><color=#00F0FF>=== TACTICAL NPC_ROBOT DISPATCH ===</color></b></size>");
            sb.AppendLine($"Robot [{_selectedRobotIndex + 1}/{robots.Count}]: <b><color=#FFFF00>{robot.RobotName}</color></b> ([Q]/[E])");
            sb.AppendLine($"Status: <b>{robot.CurrentState}</b> | Cooldown: <b>{(robot.IsInCooldown ? $"{Mathf.CeilToInt(robot.RemainingCooldown)}s" : "<color=#00FF88>READY</color>")}</b>");
            sb.AppendLine($"Current Route: <b><color=#FF9900>{(robot.CurrentPath != null ? robot.CurrentPath.PathName : "None")}</color></b>");
            sb.AppendLine("<color=#00FFFF>SELECT DISPATCH ROUTE:</color>");

            if (availablePaths.Count == 0)
            {
                sb.AppendLine("<color=#AAAAAA>(No alternative routes available)</color>");
            }
            else
            {
                for (int i = 0; i < availablePaths.Count; i++)
                {
                    var p = availablePaths[i];
                    bool isCursor = i == _selectedAvailablePathIndex;
                    string prefix = isCursor ? "► <color=#00FF88><b>" : "   <color=#FFFFFF>";
                    string suffix = isCursor ? "</b></color>" : "</color>";
                    float dist = Vector3.Distance(robot.transform.position, p.transform.position);
                    sb.AppendLine($"{prefix}Route {i + 1}: {p.PathName} (~{dist:F0}m){suffix}");
                }
            }

            sb.AppendLine("<size=85%><color=#88CCFF>[J]/[L]: Select route → [SPACE]: Confirm dispatch.</color></size>");
            textRobotControlStatus.text = sb.ToString();
        }
    }
}
