using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using OUTBREAK.Game;
using Outbreak.CameraRepairTask;
using Outbreak.DrainCleanTask;
using Outbreak.PasswordDoor;
using Outbreak.Interaction;
using Outbreak.WireTask;

namespace Outbreak.Game
{
    /// <summary>
    /// Hệ thống hiển thị UI Vị Trí Mục Tiêu Nhiệm Vụ (Single Task Waypoint Navigation).
    /// - Chỉ hiển thị DUY NHẤT 1 mục tiêu nhiệm vụ được chọn trên màn hình để tránh rối mắt.
    /// - Cho phép người chơi tự do chọn nhiệm vụ muốn làm (click trên TaskListUI hoặc phím tắt).
    /// - Định vị chính xác 100% vị trí thực tế của Camera hỏng, Cống, Keypad, Helipad.
    /// - Hiển thị khoảng cách theo thời gian thực [XXm] và mũi tên chỉ hướng để người chơi chạy tới.
    /// - Tối ưu hóa Zero-GC trong vòng lặp Update: cache string, throttled player query, zero-closure room lookups.
    /// </summary>
    [DisallowMultipleComponent]
    public class TaskNavigationGuide : MonoBehaviour
    {
        public static TaskNavigationGuide Instance { get; private set; }

        public static event Action<GameTaskObject> OnSelectedTaskChanged;

        #region Serialized Settings

        [Header("Cài Đặt Hiển Thị")]
        [Tooltip("Nếu bật, UI vị trí nhiệm vụ luôn luôn hiển thị trên màn hình.")]
        [SerializeField] private bool alwaysShowUI = true;

        [Tooltip("Phím tắt để đổi sang nhiệm vụ chưa hoàn thành kế tiếp (Mặc định: Phím G - tránh xung đột với phím V của Voice Chat)")]
        [SerializeField] private Key cycleTaskKey = Key.G;

        [Tooltip("Độ cao của icon hiển thị trên đầu vật thể nhiệm vụ (mét)")]
        [SerializeField] private float markerHeightOffset = 1.4f;

        [Header("Cơ Chế Mờ & Ẩn Khi Tới Gần")]
        [Tooltip("Bật tính năng tự động mờ dần và ẩn hoàn toàn khi người chơi tiến lại gần mục tiêu")]
        [SerializeField] private bool fadeWhenVeryClose = true;

        [Tooltip("Khoảng cách bắt đầu mờ dần (mét). Xa hơn mức này marker sẽ rõ nét 100%.")]
        [SerializeField] private float fadeStartDistance = 6.0f;

        [Tooltip("Khoảng cách ẩn hoàn toàn (mét). Bằng hoặc gần hơn mức này marker sẽ biến mất 100% để không che tương tác và minigame.")]
        [SerializeField] private float closeDistanceThreshold = 2.5f;

        [Tooltip("Tốc độ mờ dần và ẩn mượt mà")]
        [SerializeField] private float fadeTransitionSpeed = 6.0f;

        [Header("Giao Diện Sci-Fi")]
        [SerializeField] private Color primaryColor = new Color(0f, 0.92f, 1f, 1f); // Cyber Cyan
        [SerializeField] private Color badgeColor = new Color(1f, 0.82f, 0.15f, 1f); // Neon Amber

        #endregion

        #region Private Fields & References

        // Camera & Player Tracking
        private Transform _playerTransform;
        private PlayerState _cachedPlayerState;
        private Camera _mainCamera;
        private float _nextPlayerSearchTime = 0f;

        // UI Canvas Components
        private Canvas _uiCanvas;
        private CanvasGroup _canvasGroup;
        private GameObject _markerRoot;
        private RectTransform _markerRect;
        private CanvasGroup _markerCanvasGroup;
        private Image _bgImage;
        private Outline _outline;
        private Image _iconImage;
        private TextMeshProUGUI _badgeText;
        private TextMeshProUGUI _nameText;
        private TextMeshProUGUI _distanceText;
        private RectTransform _arrowRect;
        private Image _arrowImage;

        // State Tracking
        private GameTaskObject _selectedTask;
        private bool _isUIVisible = true;
        private bool _isSubscribedToTaskManager = false;
        private bool _isSubscribedToPowerGrid = false;

        // UI Dirty Cache (Tránh tái tạo chuỗi & vertex buffer TextMeshPro mỗi frame)
        private GameTaskObject _lastRenderedTask;
        private int _lastDisplayedDistance = -1;
        private string _lastBadgeText;
        private Color _lastBadgeColor;
        private Color _lastOutlineColor;

        // Static Cache cho World Positions
        private static Transform _cachedHelipad;

        #endregion

        #region Public Properties

        public bool IsUIVisible => _isUIVisible;
        public GameTaskObject SelectedTask => _selectedTask;
        public GameTaskObject CurrentTargetTask => _selectedTask;

        #endregion

        #region Initialization & Lifecycle

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitialize()
        {
            EnsureInstance();
        }

        /// <summary>
        /// Đảm bảo luôn có 1 instance TaskNavigationGuide hoạt động trong scene.
        /// </summary>
        public static TaskNavigationGuide EnsureInstance()
        {
            if (Instance != null) return Instance;

            var existing = UnityEngine.Object.FindFirstObjectByType<TaskNavigationGuide>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("[TaskNavigationGuide]");
            Instance = go.AddComponent<TaskNavigationGuide>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _isUIVisible = alwaysShowUI;
            InitCanvas();
            InitSingleMarkerUI();
        }

        private void Start()
        {
            EnsureMainCamera();
            FindLocalPlayer();
            TrySubscribeServices();
        }

        private void OnDestroy()
        {
            UnsubscribeServices();

            _cachedHelipad = null;

            if (_uiCanvas != null)
            {
                Destroy(_uiCanvas.gameObject);
            }

            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            HandleInput();
            EnsureMainCamera();
            EnsureServicesSubscribed();

            // Tìm và kiểm tra Player (chỉ chạy tìm kiếm khi chưa có player hoặc player bị disable)
            if (_playerTransform == null || !_playerTransform.gameObject.activeInHierarchy)
            {
                if (Time.unscaledTime >= _nextPlayerSearchTime)
                {
                    FindLocalPlayer();
                    _nextPlayerSearchTime = Time.unscaledTime + 0.5f;
                }
            }

            // Nếu người chơi là Infected, tạm thời ẩn UI nhiệm vụ của Survivor
            if (_cachedPlayerState != null && _cachedPlayerState.IsNetworkReady && _cachedPlayerState.IsInfected)
            {
                if (_canvasGroup != null) _canvasGroup.alpha = 0f;
                return;
            }

            if (!_isUIVisible)
            {
                if (_canvasGroup != null) _canvasGroup.alpha = 0f;
                return;
            }

            if (_canvasGroup != null) _canvasGroup.alpha = 1f;

            // Đảm bảo luôn có 1 nhiệm vụ hợp lệ được chọn
            EnsureValidSelectedTask();

            // Cập nhật hiển thị Marker UI duy nhất trên màn hình
            UpdateMarkerPosition();
        }

        #endregion

        #region Service Subscriptions

        private void TrySubscribeServices()
        {
            if (!_isSubscribedToTaskManager && TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTaskCompleted += HandleTaskCompleted;
                TaskManager.Instance.OnTasksActivated += HandleTasksActivated;
                TaskManager.Instance.OnActChanged += HandleActChanged;
                TaskManager.OnHelipadSelected += HandleHelipadSelected;
                TaskManager.OnEvacStateChanged += HandleEvacStateChanged;
                _isSubscribedToTaskManager = true;
            }

            if (!_isSubscribedToPowerGrid && PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.OnMainPowerChanged += HandleMainPowerChanged;
                _isSubscribedToPowerGrid = true;
            }
        }

        private void EnsureServicesSubscribed()
        {
            if (!_isSubscribedToTaskManager && TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTaskCompleted -= HandleTaskCompleted;
                TaskManager.Instance.OnTaskCompleted += HandleTaskCompleted;
                TaskManager.Instance.OnTasksActivated -= HandleTasksActivated;
                TaskManager.Instance.OnTasksActivated += HandleTasksActivated;
                TaskManager.Instance.OnActChanged -= HandleActChanged;
                TaskManager.Instance.OnActChanged += HandleActChanged;
                TaskManager.OnHelipadSelected -= HandleHelipadSelected;
                TaskManager.OnHelipadSelected += HandleHelipadSelected;
                TaskManager.OnEvacStateChanged -= HandleEvacStateChanged;
                TaskManager.OnEvacStateChanged += HandleEvacStateChanged;
                _isSubscribedToTaskManager = true;
            }

            if (!_isSubscribedToPowerGrid && PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.OnMainPowerChanged -= HandleMainPowerChanged;
                PowerGridManager.Instance.OnMainPowerChanged += HandleMainPowerChanged;
                _isSubscribedToPowerGrid = true;
            }
        }

        private void UnsubscribeServices()
        {
            if (_isSubscribedToTaskManager)
            {
                if (TaskManager.Instance != null)
                {
                    TaskManager.Instance.OnTaskCompleted -= HandleTaskCompleted;
                    TaskManager.Instance.OnTasksActivated -= HandleTasksActivated;
                    TaskManager.Instance.OnActChanged -= HandleActChanged;
                }
                TaskManager.OnHelipadSelected -= HandleHelipadSelected;
                TaskManager.OnEvacStateChanged -= HandleEvacStateChanged;
            }
            _isSubscribedToTaskManager = false;

            if (_isSubscribedToPowerGrid && PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.OnMainPowerChanged -= HandleMainPowerChanged;
            }
            _isSubscribedToPowerGrid = false;
        }

        #endregion

        #region Local Player & Input

        private void HandleInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb[cycleTaskKey].wasPressedThisFrame)
            {
                CycleNextTask();
            }
        }

        public void SetUIVisible(bool visible)
        {
            _isUIVisible = visible;
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = visible ? 1f : 0f;
            }
        }

        private void EnsureMainCamera()
        {
            if (_mainCamera != null && _mainCamera.isActiveAndEnabled) return;

            _mainCamera = Camera.main;
            if (_mainCamera != null && _mainCamera.isActiveAndEnabled) return;

            var cams = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            for (int i = 0; i < cams.Length; i++)
            {
                var cam = cams[i];
                if (cam != null && cam.isActiveAndEnabled && cam.CompareTag("MainCamera"))
                {
                    _mainCamera = cam;
                    return;
                }
            }

            for (int i = 0; i < cams.Length; i++)
            {
                var cam = cams[i];
                if (cam != null && cam.isActiveAndEnabled)
                {
                    _mainCamera = cam;
                    return;
                }
            }
        }

        private void FindLocalPlayer()
        {
            if (_playerTransform != null && _playerTransform.gameObject.activeInHierarchy)
            {
                return;
            }

            EnsureMainCamera();

            // 1. Thử qua PlayerState.FindLocalPlayer() (tìm local player bất kể runner)
            var localState = PlayerState.FindLocalPlayer();
            if (localState != null)
            {
                _cachedPlayerState = localState;
                _playerTransform = localState.transform;
                return;
            }

            // 2. Thử qua PlayerController có HasInputAuthority
            var controllers = UnityEngine.Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            for (int i = 0; i < controllers.Length; i++)
            {
                var pc = controllers[i];
                if (pc != null && (pc.Object == null || !pc.Object.IsValid || pc.HasInputAuthority))
                {
                    _playerTransform = pc.transform;
                    _cachedPlayerState = pc.GetComponent<PlayerState>();
                    return;
                }
            }

            // 3. Fallback Camera chính
            if (_mainCamera != null)
            {
                _playerTransform = _mainCamera.transform;
            }
        }

        #endregion

        #region Task Selection Logic

        /// <summary>
        /// Cho phép người chơi hoặc script chọn trực tiếp nhiệm vụ muốn theo dõi và chạy tới.
        /// </summary>
        public void SetTargetTask(GameTaskObject task)
        {
            if (task == null || task.IsCompleted) return;

            _selectedTask = task;
            OnSelectedTaskChanged?.Invoke(_selectedTask);
            Debug.Log($"[TaskNavigationGuide] Đã chọn nhiệm vụ: {_selectedTask.displayName}");
        }

        /// <summary>
        /// Chuyển đổi vòng tròn sang nhiệm vụ chưa hoàn thành kế tiếp.
        /// </summary>
        public void CycleNextTask()
        {
            if (TaskManager.Instance != null && TaskManager.Instance.CurrentAct == MatchAct.Evacuation) return;

            var activeTasks = GetActiveIncompleteTasks();
            if (activeTasks.Count <= 1) return;

            int curIdx = activeTasks.IndexOf(_selectedTask);
            int nextIdx = (curIdx + 1) % activeTasks.Count;
            SetTargetTask(activeTasks[nextIdx]);
        }

        private void EnsureValidSelectedTask()
        {
            // Trong Hồi Sơ Tán, mục tiêu là Bãi Đáp Trực Thăng được vẽ trực tiếp bởi UpdateMarkerPosition
            if (TaskManager.Instance != null && TaskManager.Instance.CurrentAct == MatchAct.Evacuation)
            {
                return;
            }

            if (_selectedTask != null)
            {
                bool isCompleted = _selectedTask.IsCompleted;

                // Kiểm tra chéo với CameraRepairTaskManager
                if (!isCompleted && CameraRepairTaskManager.Instance != null &&
                    (_selectedTask == CameraRepairTaskManager.Instance.TaskObject || ContainsIgnoreCase(_selectedTask.displayName, "Camera")))
                {
                    if (CameraRepairTaskManager.Instance.IsTaskCompleted) isCompleted = true;
                }

                // Kiểm tra chéo với DrainCleanTaskManager
                if (!isCompleted && DrainCleanTaskManager.Instance != null &&
                    (_selectedTask == DrainCleanTaskManager.Instance.TaskObject || MatchesAny(_selectedTask, "Cống", "Drain")))
                {
                    if (DrainCleanTaskManager.Instance.IsTaskCompleted) isCompleted = true;
                }

                if (isCompleted)
                {
                    _selectedTask = null;
                    SelectNextIncompleteTask();
                    return;
                }

                // Kiểm tra điều kiện phụ thuộc của luồng game:
                MatchAct currentAct = TaskManager.Instance != null ? TaskManager.Instance.CurrentAct : MatchAct.Act1_Power;
                int currentPriority = GetTaskPriority(_selectedTask, currentAct);

                // 1. Nếu cúp điện trạm khẩn cấp (blackout >= 2900) mà task hiện tại không phải sửa điện
                var powerGrid = PowerGridManager.Instance;
                if (powerGrid != null && !powerGrid.IsMainPowerOnline && currentPriority < 2900)
                {
                    _selectedTask = null;
                    SelectNextIncompleteTask();
                    return;
                }

                // 2. Nếu task hiện tại bị tụt độ ưu tiên do mất điều kiện tiên quyết (ví dụ cửa mất điện priority tụt xuống <= 400)
                if (currentPriority <= 400)
                {
                    var activeTasks = GetActiveIncompleteTasks();
                    int maxP = 0;
                    for (int i = 0; i < activeTasks.Count; i++)
                    {
                        var at = activeTasks[i];
                        if (at != null && !at.IsCompleted)
                        {
                            int p = GetTaskPriority(at, currentAct);
                            if (p > maxP) maxP = p;
                        }
                    }
                    if (maxP > 1000)
                    {
                        _selectedTask = null;
                        SelectNextIncompleteTask();
                        return;
                    }
                }

                return; // Vẫn hợp lệ và chưa ai làm xong -> tiếp tục theo dõi
            }

            _selectedTask = null;
            SelectNextIncompleteTask();
        }

        /// <summary>
        /// Tự động tìm và chọn nhiệm vụ chưa hoàn thành theo độ ưu tiên cốt truyện Hồi
        /// </summary>
        public void SelectNextIncompleteTask()
        {
            if (TaskManager.Instance != null && TaskManager.Instance.CurrentAct == MatchAct.Evacuation)
            {
                _selectedTask = null;
                return;
            }

            var activeTasks = GetActiveIncompleteTasks();
            if (activeTasks.Count == 0)
            {
                _selectedTask = null;
                if (_markerCanvasGroup != null) _markerCanvasGroup.alpha = 0f;
                if (_arrowRect != null && _arrowRect.gameObject.activeSelf) _arrowRect.gameObject.SetActive(false);
                return;
            }

            Vector3 playerPos = _playerTransform != null ? _playerTransform.position : Vector3.zero;
            MatchAct currentAct = TaskManager.Instance != null ? TaskManager.Instance.CurrentAct : MatchAct.Act1_Power;

            int highestPriority = -1;
            for (int i = 0; i < activeTasks.Count; i++)
            {
                var t = activeTasks[i];
                if (t == null || t.IsCompleted) continue;
                int p = GetTaskPriority(t, currentAct);
                if (p > highestPriority) highestPriority = p;
            }

            if (highestPriority < 0)
            {
                _selectedTask = null;
                if (_markerCanvasGroup != null) _markerCanvasGroup.alpha = 0f;
                if (_arrowRect != null && _arrowRect.gameObject.activeSelf) _arrowRect.gameObject.SetActive(false);
                return;
            }

            // Chọn nhiệm vụ gần nhất trong nhóm có độ ưu tiên cao nhất
            float nearestDist = float.MaxValue;
            GameTaskObject bestTask = null;

            for (int i = 0; i < activeTasks.Count; i++)
            {
                var t = activeTasks[i];
                if (t == null || t.IsCompleted) continue;
                if (GetTaskPriority(t, currentAct) != highestPriority) continue;

                Vector3 taskPos = GetActualTaskWorldPosition(t);
                float dist = Vector3.Distance(playerPos, taskPos);
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    bestTask = t;
                }
            }

            if (bestTask != null)
            {
                SetTargetTask(bestTask);
            }
            else
            {
                _selectedTask = null;
                if (_markerCanvasGroup != null) _markerCanvasGroup.alpha = 0f;
                if (_arrowRect != null && _arrowRect.gameObject.activeSelf) _arrowRect.gameObject.SetActive(false);
            }
        }

        #endregion

        #region Priority Hierarchy & Badges

        public static int GetTaskPriority(GameTaskObject t, MatchAct currentAct)
        {
            if (t == null || t.IsCompleted) return -1;

            var powerGrid = PowerGridManager.Instance;
            bool isMainPowerOnline = powerGrid == null || powerGrid.IsMainPowerOnline;
            bool isMainGenOnline = powerGrid == null || powerGrid.IsMainGeneratorOnline;
            bool isMainTransOnline = powerGrid == null || powerGrid.IsMainTransformerOnline;
            bool isSecRegOnline = powerGrid == null || powerGrid.IsSecondaryRegulatorOnline;

            bool isFuelGen = (powerGrid != null && powerGrid.MainGenerator != null && t.gameObject == powerGrid.MainGenerator.gameObject)
                          || t.GetComponent<FuelGeneratorInteractable>() != null
                          || MatchesAny(t, "cấp điện", "fuel");

            bool hasTransformerWord = MatchesAny(t, "biến áp", "transformer", "phát điện");
            bool hasRegulatorWord = MatchesAny(t, "điều áp", "số 3", "regulator");

            bool isMainTransformer = (powerGrid != null && powerGrid.MainGenerator != null && powerGrid.MainGenerator.gameObject != t.gameObject && !hasRegulatorWord && hasTransformerWord)
                                  || (powerGrid != null && powerGrid.MainTransformers != null && powerGrid.MainTransformers.Contains(t));

            bool isSecRegulator = (powerGrid != null && powerGrid.SecondaryRegulator != null && t == powerGrid.SecondaryRegulator)
                               || hasRegulatorWord;

            var ebox = t.GetComponent<EBoxInteraction>();
            bool isEBox = ebox != null || MatchesAny(t, "nối dây", "e-box", "ebox");

            var passBoard = t.GetComponent<DoorPasswordBoard>();
            bool isPassBoard = passBoard != null || MatchesAny(t, "mật khẩu", "kho mật", "morse");

            bool isSideQuest = (t.category == TaskCategory.SideObjective)
                            || MatchesAny(t, "cống", "drain", "camera", "dirt", "rác");

            // 0. KHẨN CẤP: LƯỚI ĐIỆN TỔNG BỊ SẬP (BLACKOUT / SABOTAGED)
            if (!isMainPowerOnline && currentAct != MatchAct.Evacuation)
            {
                if (!isMainGenOnline && isFuelGen) return 3000;
                if (isMainGenOnline && !isMainTransOnline && isMainTransformer) return 2950;
                if (!isMainGenOnline && isMainTransformer) return 1500;
            }

            // 1. HỒI 1: KHỞI ĐỘNG NGUỒN ĐIỆN (ACT 1: POWER)
            if (currentAct == MatchAct.Act1_Power)
            {
                if (!isMainGenOnline)
                {
                    if (isFuelGen) return 2000;
                    if (isMainTransformer) return 1200;
                }
                else
                {
                    if (isMainTransformer) return 2000;
                    if (isFuelGen) return -1; // Đã chạy xong
                }

                if (isEBox) return 250;
                if (isSideQuest) return 50;
                return 100;
            }

            // 2. HỒI 2: THU THẬP DỮ LIỆU LABS & KHO MẬT (ACT 2: LABS)
            if (currentAct == MatchAct.Act2_Labs)
            {
                // 2.1 Nhánh Phòng Kỹ Thuật (Tech Room / Kho Mật)
                var techRoom = FindRoomWithSecondaryRegulator();
                if (techRoom == null && passBoard != null) techRoom = passBoard.Zone;

                // B1: Máy điều áp thứ cấp (Secondary Regulator / Biến áp Tech / 220V)
                if (!isSecRegOnline && isSecRegulator)
                {
                    return 1900;
                }

                // B2: Cấp điện nội bộ Tech Room qua 2 E-Box song song
                if (isSecRegOnline && techRoom != null && !techRoom.IsRoomPowered)
                {
                    if (isEBox && (techRoom.EBox1 == ebox || techRoom.EBox2 == ebox))
                    {
                        return 1850;
                    }
                }

                // B3: Giải mã mở khóa cửa kho mật (DoorPasswordBoard)
                if (isPassBoard)
                {
                    if (passBoard != null && passBoard.IsUnlocked) return -1;
                    if (techRoom != null && techRoom.IsRoomPowered) return 1800;
                    return 400; // Chưa có điện
                }

                // B4: Thu thập tài liệu cuối trong kho mật
                if (MatchesAny(t, "tài liệu", "docs"))
                {
                    if (TaskManager.Instance != null && TaskManager.Instance.IsFinalDocsCollected) return -1;
                    if (techRoom != null && techRoom.IsPasswordUnlocked) return 1750;
                    return 350;
                }

                // 2.2 Nhánh Phòng Đông Lạnh (Cold Storage)
                var coldStorage = FindRoom("ColdStorage");
                if (coldStorage != null && (TaskManager.Instance == null || !TaskManager.Instance.IsColdStorageAnalyzed))
                {
                    if (!coldStorage.IsRoomPowered)
                    {
                        if (isEBox && (coldStorage.EBox1 == ebox || coldStorage.EBox2 == ebox))
                        {
                            return 1700;
                        }
                    }
                    if (coldStorage.IsRoomPowered && MatchesAny(t, "phân tích", "cold"))
                    {
                        return 1650;
                    }
                }

                if (isEBox) return 200;
                if (isSideQuest) return 50;
                return 100;
            }

            // 3. HỒI 3: ĐIỀU CHẾ VACCINE GỐC (ACT 3: VACCINE)
            if (currentAct == MatchAct.Act3_Vaccine)
            {
                var vaccineLab = FindRoom("VaccineLab");
                if (vaccineLab != null && !vaccineLab.IsRoomPowered)
                {
                    if (isEBox && (vaccineLab.EBox1 == ebox || vaccineLab.EBox2 == ebox))
                    {
                        return 1850;
                    }
                }

                if (MatchesAny(t, "pha chế", "vaccine", "tổng hợp"))
                {
                    return (vaccineLab != null && !vaccineLab.IsRoomPowered) ? 500 : 1800;
                }

                if (isEBox) return 200;
                if (isSideQuest) return 50;
                return 100;
            }

            // 4. HỒI 4: GIAI ĐOẠN SƠ TÁN (EVACUATION)
            if (currentAct == MatchAct.Evacuation)
            {
                if (MatchesAny(t, "sơ tán", "helipad", "bãi đáp"))
                {
                    return 5000;
                }
                return 10;
            }

            if (isSideQuest) return 50;
            return 100;
        }

        public static string GetTaskFlowBadge(GameTaskObject task, MatchAct currentAct)
        {
            if (task == null) return "[MỤC TIÊU HIỆN TẠI]";

            var powerGrid = PowerGridManager.Instance;
            bool isMainPowerOnline = powerGrid == null || powerGrid.IsMainPowerOnline;
            bool isMainGenOnline = powerGrid == null || powerGrid.IsMainGeneratorOnline;

            if (!isMainPowerOnline)
            {
                if (!isMainGenOnline && MatchesAny(task, "cấp điện", "fuel"))
                    return "[!] CÚP ĐIỆN: NẠP NHIÊN LIỆU MÁY PHÁT";
                return "[!] CÚP ĐIỆN: SỬA BIẾN ÁP CHÍNH";
            }

            if (currentAct == MatchAct.Act1_Power)
            {
                if (!isMainGenOnline) return "[HỒI 1] NẠP NHIÊN LIỆU MÁY PHÁT";
                return "[HỒI 1] KHỞI ĐỘNG BIẾN ÁP CHÍNH";
            }

            if (currentAct == MatchAct.Act2_Labs)
            {
                if (MatchesAny(task, "điều áp", "regulator", "số 3"))
                    return "[HỒI 2] ĐIỀU ÁP THỨ CẤP (TECH ROOM)";
                if (MatchesAny(task, "mật khẩu", "kho mật", "morse"))
                    return "[HỒI 2] GIẢI MÃ CỬA KHO MẬT";
                if (MatchesAny(task, "tài liệu", "docs"))
                    return "[HỒI 2] THU THẬP TÀI LIỆU CUỐI";
                if (MatchesAny(task, "phân tích", "cold"))
                    return "[HỒI 2] PHÂN TÍCH MẪU VIRUS";
                if (MatchesAny(task, "e-box", "ebox", "nối dây"))
                {
                    var ebox = task.GetComponent<EBoxInteraction>();
                    var techRoom = FindRoomWithSecondaryRegulator();
                    if (techRoom != null && (techRoom.EBox1 == ebox || techRoom.EBox2 == ebox))
                        return "[HỒI 2] NỐI DÂY E-BOX PHÒNG KỸ THUẬT";
                    var coldStorage = FindRoom("ColdStorage");
                    if (coldStorage != null && (coldStorage.EBox1 == ebox || coldStorage.EBox2 == ebox))
                        return "[HỒI 2] NỐI DÂY E-BOX KHO LẠNH";
                    return "[HỒI 2] NỐI DÂY E-BOX";
                }
            }

            if (currentAct == MatchAct.Act3_Vaccine)
            {
                if (MatchesAny(task, "pha chế", "vaccine", "tổng hợp"))
                    return "[HỒI 3] ĐIỀU CHẾ VACCINE GỐC";
                if (MatchesAny(task, "e-box", "ebox", "nối dây"))
                    return "[HỒI 3] CẤP ĐIỆN PHÒNG VACCINE";
            }

            if (currentAct == MatchAct.Evacuation)
            {
                return "[SƠ TÁN] BÃI ĐÁP TRỰC THĂNG";
            }

            bool isSideQuest = (task.category == TaskCategory.SideObjective)
                            || MatchesAny(task, "cống", "drain", "camera", "dirt", "rác");
            if (isSideQuest) return "[NHIỆM VỤ PHỤ]";

            return "[MỤC TIÊU CỐT TRUYỆN]";
        }

        public Color GetTaskBadgeColor(GameTaskObject task, MatchAct currentAct)
        {
            if (task == null) return badgeColor;
            var powerGrid = PowerGridManager.Instance;
            if (powerGrid != null && !powerGrid.IsMainPowerOnline)
            {
                return new Color(1f, 0.25f, 0.25f, 1f); // Red alert for power outage
            }

            bool isSideQuest = (task.category == TaskCategory.SideObjective)
                            || MatchesAny(task, "cống", "drain", "camera", "dirt", "rác");
            if (isSideQuest)
            {
                return new Color(0.7f, 0.85f, 1f, 0.9f);
            }

            return badgeColor;
        }

        #endregion

        #region Task Collection & Events

        private List<GameTaskObject> GetActiveIncompleteTasks()
        {
            var result = new List<GameTaskObject>(16);

            bool hasManagerTasks = TaskManager.Instance != null &&
                                   TaskManager.Instance.ActiveTasks != null &&
                                   TaskManager.Instance.ActiveTasks.Count > 0;

            if (hasManagerTasks)
            {
                var tasks = TaskManager.Instance.ActiveTasks;
                for (int i = 0; i < tasks.Count; i++)
                {
                    var t = tasks[i];
                    if (t == null || t.IsCompleted || !t.IsTaskActive) continue;
                    if (IsSpecialTaskCompleted(t)) continue;
                    result.Add(t);
                }
            }
            else
            {
                var allSceneTasks = UnityEngine.Object.FindObjectsByType<GameTaskObject>(FindObjectsSortMode.None);
                for (int i = 0; i < allSceneTasks.Length; i++)
                {
                    var t = allSceneTasks[i];
                    if (t == null || t.IsCompleted) continue;
                    if (IsSpecialTaskCompleted(t)) continue;
                    result.Add(t);
                }
            }

            // Bổ sung các E-Box chưa nối dây nếu chưa có trong danh sách
            var eboxes = UnityEngine.Object.FindObjectsByType<EBoxInteraction>(FindObjectsSortMode.None);
            for (int i = 0; i < eboxes.Length; i++)
            {
                var box = eboxes[i];
                if (box == null || box.IsFixed) continue;
                var taskObj = box.GetComponent<GameTaskObject>();
                if (taskObj != null && !taskObj.IsCompleted && !result.Contains(taskObj))
                {
                    result.Add(taskObj);
                }
            }

            // Bổ sung bảng mật khẩu nếu chưa mở khóa (đặc biệt quan trọng trong Hồi 2)
            var passBoard = UnityEngine.Object.FindFirstObjectByType<DoorPasswordBoard>(FindObjectsInactive.Include);
            if (passBoard != null && !passBoard.IsUnlocked)
            {
                var boardTask = passBoard.GetComponent<GameTaskObject>();
                if (boardTask != null && !boardTask.IsCompleted && !result.Contains(boardTask))
                {
                    result.Add(boardTask);
                }
            }

            // Bổ sung các máy móc nguồn điện chính nếu đang mất điện (dù đang ở Hồi 2 hoặc Hồi 3)
            var powerGrid = PowerGridManager.Instance;
            if (powerGrid != null)
            {
                if (!powerGrid.IsMainGeneratorOnline && powerGrid.MainGenerator != null)
                {
                    var genTask = powerGrid.MainGenerator.GetComponent<GameTaskObject>();
                    if (genTask != null && !genTask.IsCompleted && !result.Contains(genTask))
                        result.Add(genTask);
                }

                if (!powerGrid.IsMainTransformerOnline)
                {
                    if (powerGrid.MainTransformers != null)
                    {
                        for (int i = 0; i < powerGrid.MainTransformers.Count; i++)
                        {
                            var mt = powerGrid.MainTransformers[i];
                            if (mt != null && !mt.IsCompleted && !result.Contains(mt))
                                result.Add(mt);
                        }
                    }
                    else if (powerGrid.MainTransformer != null && !powerGrid.MainTransformer.IsCompleted && !result.Contains(powerGrid.MainTransformer))
                    {
                        result.Add(powerGrid.MainTransformer);
                    }
                }

                if (powerGrid.SecondaryRegulator != null && !powerGrid.IsSecondaryRegulatorOnline)
                {
                    if (!powerGrid.SecondaryRegulator.IsCompleted && !result.Contains(powerGrid.SecondaryRegulator))
                        result.Add(powerGrid.SecondaryRegulator);
                }
            }

            // Bổ sung camera nếu đang hỏng
            if (!hasManagerTasks && CameraRepairTaskManager.Instance != null && !CameraRepairTaskManager.Instance.IsTaskCompleted)
            {
                var camTask = CameraRepairTaskManager.Instance.TaskObject;
                if (camTask != null && !camTask.IsCompleted && !result.Contains(camTask))
                {
                    result.Add(camTask);
                }
            }

            return result;
        }

        private static bool IsSpecialTaskCompleted(GameTaskObject t)
        {
            if (CameraRepairTaskManager.Instance != null &&
                (t == CameraRepairTaskManager.Instance.TaskObject || ContainsIgnoreCase(t.displayName, "Camera")) &&
                CameraRepairTaskManager.Instance.IsTaskCompleted)
            {
                return true;
            }

            if (DrainCleanTaskManager.Instance != null &&
                (t == DrainCleanTaskManager.Instance.TaskObject || MatchesAny(t, "Cống", "Drain")) &&
                DrainCleanTaskManager.Instance.IsTaskCompleted)
            {
                return true;
            }

            return false;
        }

        private void HandleTaskCompleted(GameTaskObject task)
        {
            if (task == null) return;
            task.MarkComplete();

            bool isCurrent = false;
            if (_selectedTask != null)
            {
                if (_selectedTask == task) isCurrent = true;
                else if (_selectedTask.gameObject.name == task.gameObject.name) isCurrent = true;
                else if (!string.IsNullOrEmpty(_selectedTask.displayName) && _selectedTask.displayName == task.displayName) isCurrent = true;
                else if (ContainsIgnoreCase(task.displayName, "Camera") &&
                    (_selectedTask == CameraRepairTaskManager.Instance?.TaskObject || ContainsIgnoreCase(_selectedTask.displayName, "Camera"))) isCurrent = true;
                else if (MatchesAny(task, "Cống", "Drain") &&
                    (_selectedTask == DrainCleanTaskManager.Instance?.TaskObject || MatchesAny(_selectedTask, "Cống", "Drain"))) isCurrent = true;
            }

            if (isCurrent)
            {
                Debug.Log($"<color=#00FFA3>[TaskNavigationGuide] Nhiệm vụ '{task.displayName}' đã được hoàn thành qua mạng! Tự động chuyển sang nhiệm vụ tiếp theo.</color>");
                _selectedTask = null;
                SelectNextIncompleteTask();
            }
            else
            {
                EnsureValidSelectedTask();
            }
        }

        private void HandleTasksActivated(List<GameTaskObject> tasks)
        {
            _selectedTask = null;
            EnsureValidSelectedTask();
        }

        private void HandleActChanged(MatchAct newAct)
        {
            Debug.Log($"<color=#00FFA3>[TaskNavigationGuide] HỒI MỚI: {newAct}! Tự động chọn mục tiêu cốt truyện của Hồi.</color>");
            if (newAct == MatchAct.Evacuation)
            {
                Outbreak.UI.ItemToastNotificationUI.ShowNotification("GIAI ĐOẠN SƠ TÁN BẮT ĐẦU! DCA hãy chọn Bãi Đáp Trực Thăng!", new Color(0f, 0.95f, 1f, 1f));
            }
            _selectedTask = null;
            SelectNextIncompleteTask();
        }

        private void HandleHelipadSelected(int padIndex)
        {
            Debug.Log($"<color=#00FFA3>[TaskNavigationGuide] BÃI ĐÁP ĐÃ ĐƯỢC CHỌN: {padIndex}! Cập nhật dẫn đường trực thăng.</color>");
            string padName = (padIndex == 0) ? "Bãi Đáp Alpha (Cổng Tây)" : "Bãi Đáp Beta (Cổng Đông)";
            Outbreak.UI.ItemToastNotificationUI.ShowNotification($"KHẨN CẤP: Trực thăng sẽ tiếp cận tại [{padName}]! Vận chuyển Vắc-xin đến bãi đáp ngay!", new Color(0f, 0.95f, 1f, 1f));
            _selectedTask = null;
            SelectNextIncompleteTask();
        }

        private void HandleEvacStateChanged(EvacSubState newState)
        {
            Debug.Log($"<color=#00FFA3>[TaskNavigationGuide] TRẠNG THÁI SƠ TÁN THAY ĐỔI: {newState}!</color>");
            switch (newState)
            {
                case EvacSubState.InboundToHelipad:
                    var tm = TaskManager.Instance;
                    string padName = (tm != null && tm.SelectedHelipadIndex == 1) ? "Beta (Cổng Đông)" : "Alpha (Cổng Tây)";
                    Outbreak.UI.ItemToastNotificationUI.ShowNotification($"Vận chuyển Vắc-xin đến Bãi Đáp {padName} ngay!", new Color(1f, 0.85f, 0.2f, 1f));
                    break;
                case EvacSubState.DefendingZone:
                    Outbreak.UI.ItemToastNotificationUI.ShowNotification("Vắc-xin đã tới bãi đáp! Bắt đầu phòng thủ 120 giây!", new Color(0f, 1f, 0.65f, 1f));
                    break;
                case EvacSubState.BoardingWindow:
                    Outbreak.UI.ItemToastNotificationUI.ShowNotification("TRỰC THĂNG ĐÃ HẠ CÁNH! LÊN MÁY BAY NGAY (15s)!", new Color(0f, 0.95f, 1f, 1f));
                    break;
                case EvacSubState.EvacFailed:
                    Outbreak.UI.ItemToastNotificationUI.ShowNotification("SƠ TÁN THẤT BẠI! Hết thời gian lên máy bay.", new Color(1f, 0.25f, 0.25f, 1f));
                    break;
            }
            _selectedTask = null;
            SelectNextIncompleteTask();
        }

        private void HandleMainPowerChanged(bool online)
        {
            if (TaskManager.Instance != null && TaskManager.Instance.CurrentAct == MatchAct.Evacuation)
            {
                // Khi đang sơ tán, ưu tiên tuyệt đối dẫn đường đến Bãi Đáp Trực Thăng!
                return;
            }

            if (!online)
            {
                Debug.LogWarning("<color=#FF5555>[TaskNavigationGuide] CÚP ĐIỆN TOÀN TRẠM! Tự động chuyển điều hướng sang khôi phục nguồn điện.</color>");
            }
            else
            {
                Debug.Log("<color=#00FFA3>[TaskNavigationGuide] ĐÃ CÓ ĐIỆN TRỞ LẠI! Cập nhật lại mục tiêu nhiệm vụ.</color>");
            }
            _selectedTask = null;
            SelectNextIncompleteTask();
        }

        #endregion

        #region Accurate Task World Position (Camera, Drain, Keypad, Helipad)

        /// <summary>
        /// Tính toán vị trí thế giới 3D chính xác 100% của từng nhiệm vụ:
        /// - Nhiệm vụ Sửa Camera: Lấy chính xác vị trí của Camera bị hỏng (thay vì vị trí CameraRepairTaskManager).
        /// - Nhiệm vụ Dọn Cống: Lấy chính xác vị trí cống đang kích hoạt.
        /// - Bảng Mật Khẩu Cửa Kho Mật: Lấy chính xác vị trí của Keypad trên tường.
        /// - Sơ tán: Lấy vị trí Bãi đáp trực thăng.
        /// </summary>
        public static Vector3 GetActualTaskWorldPosition(GameTaskObject task)
        {
            if (task == null) return Vector3.zero;

            // 1. Kiểm tra nhiệm vụ Sửa Camera
            if (CameraRepairTaskManager.Instance != null)
            {
                bool isCameraTask = (task == CameraRepairTaskManager.Instance.TaskObject)
                                 || (task.GetComponent<CameraRepairTaskManager>() != null)
                                 || (task.gameObject != null && task.gameObject.name.Contains("CameraRepair"))
                                 || ContainsIgnoreCase(task.displayName, "Camera");

                if (isCameraTask)
                {
                    return CameraRepairTaskManager.Instance.GetBrokenCameraPosition();
                }
            }

            // 2. Kiểm tra nhiệm vụ Dọn Cống Thoát Khí
            if (DrainCleanTaskManager.Instance != null)
            {
                bool isDrainTask = (task == DrainCleanTaskManager.Instance.TaskObject)
                                 || (task.GetComponent<DrainCleanTaskManager>() != null)
                                 || (task.gameObject != null && task.gameObject.name.Contains("Drain"))
                                 || ContainsIgnoreCase(task.displayName, "Cống");

                if (isDrainTask && DrainCleanTaskManager.Instance.CurrentActiveDrain != null)
                {
                    return DrainCleanTaskManager.Instance.CurrentActiveDrain.transform.position;
                }
            }

            // 3. Kiểm tra nếu là Bảng Mật Khẩu Cửa Kho Mật
            var passBoard = task.GetComponent<DoorPasswordBoard>();
            if (passBoard != null)
            {
                return passBoard.transform.position;
            }

            // 4. Kiểm tra Sơ Tán Bãi Đáp Trực Thăng (Helipad)
            if (MatchesAny(task, "sơ tán", "helipad", "bãi đáp"))
            {
                var helipad = GetHelipadTransform();
                if (helipad != null) return helipad.position;
            }

            return task.transform.position;
        }

        private static Transform GetHelipadTransform()
        {
            var tm = TaskManager.Instance;
            if (tm != null && tm.SelectedHelipadIndex >= 0)
            {
                var activePad = EvacuationHelipad.GetHelipad(tm.SelectedHelipadIndex);
                if (activePad != null) return activePad.transform;
            }

            if (_cachedHelipad != null) return _cachedHelipad;

            var helipad = GameObject.Find("Helipad Alpha")
                       ?? GameObject.Find("Helipad Beta")
                       ?? GameObject.Find("Helipad")
                       ?? GameObject.Find("LAB3_Exit_Extraction.001");

            if (helipad != null)
            {
                _cachedHelipad = helipad.transform;
            }
            return _cachedHelipad;
        }

        #endregion

        #region Helper Methods (Zero-Alloc String & Room Lookups)

        private static bool ContainsIgnoreCase(string source, string target)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(target)) return false;
            return source.IndexOf(target, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool MatchesAny(GameTaskObject task, params string[] keywords)
        {
            if (task == null || keywords == null) return false;
            string dName = task.displayName;
            string gName = task.gameObject != null ? task.gameObject.name : null;

            for (int i = 0; i < keywords.Length; i++)
            {
                string kw = keywords[i];
                if (ContainsIgnoreCase(dName, kw) || ContainsIgnoreCase(gName, kw))
                    return true;
            }
            return false;
        }

        private static RoomPowerZone FindRoom(string roomId)
        {
            var list = RoomPowerZone.AllRooms;
            if (list == null) return null;
            for (int i = 0; i < list.Count; i++)
            {
                var r = list[i];
                if (r != null && r.RoomID == roomId) return r;
            }
            return null;
        }

        private static RoomPowerZone FindRoomWithSecondaryRegulator()
        {
            var list = RoomPowerZone.AllRooms;
            if (list == null) return null;
            for (int i = 0; i < list.Count; i++)
            {
                var r = list[i];
                if (r != null && (r.RoomID == "TechRoom" || r.RequiresSecondaryRegulator)) return r;
            }
            return null;
        }

        #endregion

        #region UI Marker Construction & Rendering

        private void InitCanvas()
        {
            GameObject canvasGO = new GameObject("[TaskNavigation_Canvas]");
            _uiCanvas = canvasGO.AddComponent<Canvas>();
            _uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _uiCanvas.sortingOrder = 95;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();

            _canvasGroup = canvasGO.AddComponent<CanvasGroup>();
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.alpha = 1f;
        }

        private void InitSingleMarkerUI()
        {
            // 1. Root
            _markerRoot = new GameObject("FocusedTaskMarker");
            _markerRoot.transform.SetParent(_uiCanvas.transform, false);
            _markerRect = _markerRoot.AddComponent<RectTransform>();
            _markerRect.sizeDelta = new Vector2(265, 72);

            _markerCanvasGroup = _markerRoot.AddComponent<CanvasGroup>();
            _markerCanvasGroup.interactable = false;
            _markerCanvasGroup.blocksRaycasts = false;
            _markerCanvasGroup.alpha = 0f;

            // 2. Nền kính mờ Sci-Fi
            GameObject bgGO = new GameObject("BG");
            bgGO.transform.SetParent(_markerRoot.transform, false);
            RectTransform bgRect = bgGO.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;

            _bgImage = bgGO.AddComponent<Image>();
            _bgImage.color = new Color(0.04f, 0.08f, 0.14f, 0.88f);

            _outline = bgGO.AddComponent<Outline>();
            _outline.effectColor = new Color(primaryColor.r, primaryColor.g, primaryColor.b, 0.95f);
            _outline.effectDistance = new Vector2(2f, -2f);

            // 3. Icon nhiệm vụ
            GameObject iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(_markerRoot.transform, false);
            RectTransform iconRect = iconGO.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(8f, 0f);
            iconRect.sizeDelta = new Vector2(38, 38);

            _iconImage = iconGO.AddComponent<Image>();
            _iconImage.color = Color.white;

            // 4. Badge nhỏ "MỤC TIÊU HIỆN TẠI"
            TMP_FontAsset fontAsset = Resources.Load<TMP_FontAsset>("Fonts/SVN-Avo Bold SDF");

            GameObject badgeGO = new GameObject("BadgeText");
            badgeGO.transform.SetParent(_markerRoot.transform, false);
            RectTransform badgeRect = badgeGO.AddComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0f, 0.7f);
            badgeRect.anchorMax = new Vector2(1f, 1f);
            badgeRect.offsetMin = new Vector2(52f, 0f);
            badgeRect.offsetMax = new Vector2(-6f, -3f);

            _badgeText = badgeGO.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) _badgeText.font = fontAsset;
            _badgeText.text = "[MỤC TIÊU ĐANG CHỌN]";
            _badgeText.fontSize = 11;
            _badgeText.fontStyle = FontStyles.Bold;
            _badgeText.color = badgeColor;
            _badgeText.alignment = TextAlignmentOptions.Left;
            _badgeText.overflowMode = TextOverflowModes.Ellipsis;

            // 5. Tên Nhiệm Vụ
            GameObject nameGO = new GameObject("NameText");
            nameGO.transform.SetParent(_markerRoot.transform, false);
            RectTransform nameRect = nameGO.AddComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0f, 0.35f);
            nameRect.anchorMax = new Vector2(1f, 0.75f);
            nameRect.offsetMin = new Vector2(52f, 0f);
            nameRect.offsetMax = new Vector2(-6f, 0f);

            _nameText = nameGO.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) _nameText.font = fontAsset;
            _nameText.text = "Nhiệm Vụ";
            _nameText.fontSize = 14;
            _nameText.fontStyle = FontStyles.Bold;
            _nameText.color = Color.white;
            _nameText.alignment = TextAlignmentOptions.Left;
            _nameText.overflowMode = TextOverflowModes.Ellipsis;

            // 6. Khoảng cách
            GameObject distGO = new GameObject("DistanceText");
            distGO.transform.SetParent(_markerRoot.transform, false);
            RectTransform distRect = distGO.AddComponent<RectTransform>();
            distRect.anchorMin = new Vector2(0f, 0f);
            distRect.anchorMax = new Vector2(1f, 0.38f);
            distRect.offsetMin = new Vector2(52f, 4f);
            distRect.offsetMax = new Vector2(-6f, 0f);

            _distanceText = distGO.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) _distanceText.font = fontAsset;
            _distanceText.text = "[0m]";
            _distanceText.fontSize = 13;
            _distanceText.fontStyle = FontStyles.Normal;
            _distanceText.color = primaryColor;
            _distanceText.alignment = TextAlignmentOptions.Left;

            // 7. Mũi tên chỉ hướng ngoài màn hình
            GameObject arrowGO = new GameObject("ArrowPointer");
            arrowGO.transform.SetParent(_markerRoot.transform, false);
            _arrowRect = arrowGO.AddComponent<RectTransform>();
            _arrowRect.sizeDelta = new Vector2(24, 24);
            _arrowRect.anchoredPosition = new Vector2(0, 44);

            _arrowImage = arrowGO.AddComponent<Image>();
            _arrowImage.color = primaryColor;
            _arrowRect.gameObject.SetActive(false);
        }

        private void UpdateMarkerPosition()
        {
            bool isEvacuation = (TaskManager.Instance != null && TaskManager.Instance.CurrentAct == MatchAct.Evacuation);

            if (!isEvacuation && (_selectedTask == null || _mainCamera == null || _playerTransform == null))
            {
                if (_markerCanvasGroup != null) _markerCanvasGroup.alpha = 0f;
                if (_arrowRect != null && _arrowRect.gameObject.activeSelf) _arrowRect.gameObject.SetActive(false);
                return;
            }

            if (isEvacuation && (_mainCamera == null || _playerTransform == null))
            {
                if (_markerCanvasGroup != null) _markerCanvasGroup.alpha = 0f;
                if (_arrowRect != null && _arrowRect.gameObject.activeSelf) _arrowRect.gameObject.SetActive(false);
                return;
            }

            Vector3 playerPos = _playerTransform.position;
            Vector3 taskWorldPos;
            string displayName;
            string flowBadge;
            Color badgeCol;
            Color targetOutline;

            if (isEvacuation)
            {
                var tm = TaskManager.Instance;
                int padIdx = tm != null ? tm.SelectedHelipadIndex : -1;
                EvacuationHelipad targetPad = null;
                if (padIdx >= 0)
                {
                    targetPad = EvacuationHelipad.GetHelipad(padIdx);
                }
                if (targetPad == null)
                {
                    targetPad = EvacuationHelipad.GetHelipad(0);
                    if (targetPad == null && EvacuationHelipad.AllHelipads.Count > 0)
                        targetPad = EvacuationHelipad.AllHelipads[0];
                }

                if (targetPad != null)
                {
                    taskWorldPos = targetPad.transform.position;
                    displayName = (padIdx >= 0) ? targetPad.DisplayName : "Bãi Đáp Trực Thăng (Chờ DCA Chọn)";
                }
                else
                {
                    var hTrans = GetHelipadTransform();
                    taskWorldPos = hTrans != null ? hTrans.position : new Vector3(-73.98859f, 0.1f, -48.147827f);
                    displayName = "Bãi Đáp Trực Thăng";
                }

                EvacSubState evacState = tm != null ? tm.CurrentEvacState : EvacSubState.None;
                bool isContested = tm != null && tm.IsEvacContested;

                if (isContested)
                {
                    flowBadge = "[!] BÃI ĐÁP BỊ TRANH CHẤP!";
                    badgeCol = new Color(1f, 0.2f, 0.2f, 1f);
                    targetOutline = new Color(1f, 0.2f, 0.2f, 0.95f);
                }
                else if (evacState == EvacSubState.BoardingWindow)
                {
                    flowBadge = "[SƠ TÁN] LÊN TRỰC THĂNG NGAY!";
                    badgeCol = new Color(0f, 0.95f, 1f, 1f);
                    targetOutline = new Color(0f, 0.95f, 1f, 0.95f);
                }
                else if (evacState == EvacSubState.DefendingZone)
                {
                    flowBadge = $"[SƠ TÁN] PHÒNG THỦ BÃI ĐÁP ({Mathf.CeilToInt(tm.EvacDefenseTimer)}s)";
                    badgeCol = new Color(0f, 1f, 0.65f, 1f);
                    targetOutline = new Color(0f, 1f, 0.65f, 0.95f);
                }
                else if (evacState == EvacSubState.InboundToHelipad)
                {
                    flowBadge = "[SƠ TÁN] VẬN CHUYỂN VẮC-XIN ĐẾN BÃI ĐÁP";
                    badgeCol = new Color(1f, 0.85f, 0.2f, 1f);
                    targetOutline = new Color(1f, 0.85f, 0.2f, 0.95f);
                }
                else
                {
                    flowBadge = "[SƠ TÁN] BÃI ĐÁP TRỰC THĂNG";
                    badgeCol = new Color(0f, 0.95f, 1f, 1f);
                    targetOutline = new Color(0f, 0.95f, 1f, 0.95f);
                }

                if (_iconImage != null && _iconImage.gameObject.activeSelf)
                {
                    _iconImage.gameObject.SetActive(false);
                }
            }
            else
            {
                taskWorldPos = GetActualTaskWorldPosition(_selectedTask);
                displayName = string.IsNullOrEmpty(_selectedTask.displayName) ? "Nhiệm Vụ" : _selectedTask.displayName;
                MatchAct currentAct = TaskManager.Instance != null ? TaskManager.Instance.CurrentAct : MatchAct.Act1_Power;
                flowBadge = GetTaskFlowBadge(_selectedTask, currentAct);
                badgeCol = GetTaskBadgeColor(_selectedTask, currentAct);

                var powerGrid = PowerGridManager.Instance;
                targetOutline = (powerGrid != null && !powerGrid.IsMainPowerOnline)
                    ? new Color(1f, 0.25f, 0.25f, 0.95f)
                    : new Color(primaryColor.r, primaryColor.g, primaryColor.b, 0.95f);

                if (_selectedTask != _lastRenderedTask)
                {
                    _lastRenderedTask = _selectedTask;
                    if (_iconImage != null)
                    {
                        if (_selectedTask.taskIcon != null)
                        {
                            _iconImage.gameObject.SetActive(true);
                            _iconImage.sprite = _selectedTask.taskIcon;
                            _iconImage.color = Color.white;
                        }
                        else
                        {
                            _iconImage.gameObject.SetActive(false);
                        }
                    }
                }
            }

            float distance = Vector3.Distance(playerPos, taskWorldPos);

            // Tính toán độ mờ (Alpha) dựa trên khoảng cách
            float targetAlpha = 1.0f;

            if (Outbreak.Interaction.GeneratorPuzzle.GeneratorPuzzleManager.IsPuzzleActive ||
                OUTBREAK.UI.GamePauseUI.IsGamePaused)
            {
                targetAlpha = 0.0f;
            }
            else if (fadeWhenVeryClose)
            {
                if (distance <= closeDistanceThreshold)
                {
                    targetAlpha = 0.0f;
                }
                else if (distance < fadeStartDistance)
                {
                    float t = Mathf.InverseLerp(closeDistanceThreshold, fadeStartDistance, distance);
                    targetAlpha = Mathf.SmoothStep(0.0f, 1.0f, t);
                }
                else
                {
                    targetAlpha = 1.0f;
                }
            }

            // Chuyển đổi độ mờ mượt mà (Smooth Fade)
            if (_markerCanvasGroup != null)
            {
                float speed = Mathf.Max(1.0f, fadeTransitionSpeed);
                _markerCanvasGroup.alpha = Mathf.MoveTowards(
                    _markerCanvasGroup.alpha,
                    targetAlpha,
                    Time.deltaTime * speed
                );
            }

            // Nếu đã ẩn hoàn toàn (alpha <= 0.001f), tắt mũi tên chỉ hướng mép màn hình
            if (_markerCanvasGroup != null && _markerCanvasGroup.alpha <= 0.001f)
            {
                if (_arrowRect != null && _arrowRect.gameObject.activeSelf)
                {
                    _arrowRect.gameObject.SetActive(false);
                }
                return;
            }

            if (_nameText != null && _nameText.text != displayName)
            {
                _nameText.text = displayName;
            }

            int roundedDist = Mathf.RoundToInt(distance);
            if (roundedDist != _lastDisplayedDistance)
            {
                _lastDisplayedDistance = roundedDist;
                if (_distanceText != null) _distanceText.text = $"[{roundedDist}m]";
            }

            if (_badgeText != null)
            {
                if (_lastBadgeText != flowBadge)
                {
                    _lastBadgeText = flowBadge;
                    _badgeText.text = flowBadge;
                }
                if (_lastBadgeColor != badgeCol)
                {
                    _lastBadgeColor = badgeCol;
                    _badgeText.color = badgeCol;
                }
            }

            if (_outline != null)
            {
                if (_lastOutlineColor != targetOutline)
                {
                    _lastOutlineColor = targetOutline;
                    _outline.effectColor = targetOutline;
                }
            }

            if (_arrowImage != null && _arrowImage.color != targetOutline)
            {
                _arrowImage.color = targetOutline;
            }

            // Tính toán vị trí 3D -> 2D Screen
            Vector3 worldTarget = taskWorldPos + Vector3.up * markerHeightOffset;
            Vector3 screenPos = _mainCamera.WorldToScreenPoint(worldTarget);

            float screenW = Screen.width;
            float screenH = Screen.height;
            float padX = 130f;
            float padY = 60f;

            bool isBehind = screenPos.z < 0f;
            if (isBehind)
            {
                screenPos.x = screenW - screenPos.x;
                screenPos.y = screenH - screenPos.y;
            }

            bool isOffScreen = isBehind ||
                               screenPos.x < padX || screenPos.x > (screenW - padX) ||
                               screenPos.y < padY || screenPos.y > (screenH - padY);

            if (isOffScreen)
            {
                // Neo marker ở mép màn hình (Screen Edge Clamping)
                Vector2 center = new Vector2(screenW * 0.5f, screenH * 0.5f);
                Vector2 dir = (new Vector2(screenPos.x, screenPos.y) - center).normalized;

                float clampedX = Mathf.Clamp(center.x + dir.x * (screenW * 0.5f - padX), padX, screenW - padX);
                float clampedY = Mathf.Clamp(center.y + dir.y * (screenH * 0.5f - padY), padY, screenH - padY);

                _markerRect.position = new Vector3(clampedX, clampedY, 0f);

                // Hiện và xoay mũi tên chỉ về hướng mục tiêu
                if (_arrowRect != null)
                {
                    _arrowRect.gameObject.SetActive(true);
                    float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                    _arrowRect.rotation = Quaternion.Euler(0, 0, angle);
                }
            }
            else
            {
                // Mục tiêu trong màn hình -> Neo đúng vị trí trên đầu vật thể nhiệm vụ (Z luôn = 0 để tránh Canvas clipping)
                _markerRect.position = new Vector3(screenPos.x, screenPos.y, 0f);
                if (_arrowRect != null)
                {
                    _arrowRect.gameObject.SetActive(false);
                }
            }
        }

        #endregion
    }
}
