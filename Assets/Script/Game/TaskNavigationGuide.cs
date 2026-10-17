using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Fusion;
using OUTBREAK.Game;
using Outbreak.CameraRepairTask;
using Outbreak.DrainCleanTask;

namespace Outbreak.Game
{
    /// <summary>
    /// Hệ thống hiển thị UI Vị Trí Mục Tiêu Nhiệm Vụ (Single Task Waypoint Navigation).
    /// - Chỉ hiển thị DUY NHẤT 1 mục tiêu nhiệm vụ được chọn trên màn hình để tránh rối mắt.
    /// - Cho phép người chơi tự do chọn nhiệm vụ muốn làm (click trên TaskListUI hoặc phím tắt).
    /// - Định vị chính xác 100% vị trí Camera đang hỏng (thay vì vị trí của Manager).
    /// - Hiển thị khoảng cách theo thời gian thực [XXm] và mũi tên chỉ hướng để người chơi chạy tới.
    /// </summary>
    [DisallowMultipleComponent]
    public class TaskNavigationGuide : MonoBehaviour
    {
        public static TaskNavigationGuide Instance { get; private set; }

        public static event Action<GameTaskObject> OnSelectedTaskChanged;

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

        // References
        private Transform _playerTransform;
        private PlayerState _cachedPlayerState;
        private Camera _mainCamera;
        private Canvas _uiCanvas;
        private CanvasGroup _canvasGroup;

        // UI Component của 1 Marker duy nhất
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

        private GameTaskObject _selectedTask;
        private bool _isUIVisible = true;
        private float _nextPlayerSearchTime = 0f;
        private bool _isSubscribedToTaskManager = false;

        public bool IsUIVisible => _isUIVisible;
        public GameTaskObject SelectedTask => _selectedTask;
        public GameTaskObject CurrentTargetTask => _selectedTask;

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
            FindLocalPlayer();

            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTaskCompleted += HandleTaskCompleted;
                TaskManager.Instance.OnTasksActivated += HandleTasksActivated;
            }
        }

        private void OnDestroy()
        {
            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTaskCompleted -= HandleTaskCompleted;
                TaskManager.Instance.OnTasksActivated -= HandleTasksActivated;
            }

            if (_uiCanvas != null)
            {
                Destroy(_uiCanvas.gameObject);
            }

            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            HandleInput();

            // Đảm bảo luôn đăng ký nhận event từ TaskManager ngay khi TaskManager xuất hiện qua mạng
            if (!_isSubscribedToTaskManager && TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTaskCompleted -= HandleTaskCompleted;
                TaskManager.Instance.OnTaskCompleted += HandleTaskCompleted;
                TaskManager.Instance.OnTasksActivated -= HandleTasksActivated;
                TaskManager.Instance.OnTasksActivated += HandleTasksActivated;
                _isSubscribedToTaskManager = true;
            }

            // Tìm và kiểm tra Player
            if (_playerTransform == null || Time.unscaledTime >= _nextPlayerSearchTime)
            {
                FindLocalPlayer();
                _nextPlayerSearchTime = Time.unscaledTime + 0.5f;
            }

            // Nếu người chơi là Infected, ẩn toàn bộ UI nhiệm vụ
            if (_cachedPlayerState != null && _cachedPlayerState.IsNetworkReady && _cachedPlayerState.IsInfected)
            {
                SetUIVisible(false);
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

        #region Local Player & Input

        private void HandleInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            // Phím tắt đổi sang nhiệm vụ khác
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

        private void FindLocalPlayer()
        {
            if (_mainCamera == null) _mainCamera = Camera.main;

            // 1. Thử qua PlayerState.FindLocalPlayer()
            NetworkRunner runner = NetworkRunner.GetRunnerForGameObject(gameObject);
            var localState = PlayerState.FindLocalPlayer(runner);
            if (localState != null)
            {
                _cachedPlayerState = localState;
                _playerTransform = localState.transform;
                return;
            }

            // 2. Thử qua PlayerController có HasInputAuthority
            var controllers = UnityEngine.Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var pc in controllers)
            {
                if (pc != null && (pc.Object == null || !pc.Object.IsValid || pc.HasInputAuthority))
                {
                    _playerTransform = pc.transform;
                    _cachedPlayerState = pc.GetComponent<PlayerState>();
                    return;
                }
            }

            // 3. Fallback Camera chính
            if (_playerTransform == null && _mainCamera != null)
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
            if (task == null || task.IsCompleted || !task.IsTaskActive) return;

            _selectedTask = task;
            OnSelectedTaskChanged?.Invoke(_selectedTask);
            Debug.Log($"[TaskNavigationGuide] Đã chọn nhiệm vụ: {_selectedTask.displayName}");
        }

        /// <summary>
        /// Chuyển đổi vòng tròn sang nhiệm vụ chưa hoàn thành kế tiếp.
        /// </summary>
        public void CycleNextTask()
        {
            var activeTasks = GetActiveIncompleteTasks();
            if (activeTasks.Count <= 1) return;

            int curIdx = activeTasks.IndexOf(_selectedTask);
            int nextIdx = (curIdx + 1) % activeTasks.Count;
            SetTargetTask(activeTasks[nextIdx]);
        }

        private void EnsureValidSelectedTask()
        {
            // Kiểm tra xem nhiệm vụ hiện tại có bị hoàn thành bởi người chơi khác hay không
            if (_selectedTask != null)
            {
                bool isCompleted = _selectedTask.IsCompleted || !_selectedTask.IsTaskActive;

                // Kiểm tra chéo với CameraRepairTaskManager
                if (!isCompleted && CameraRepairTaskManager.Instance != null &&
                    (_selectedTask == CameraRepairTaskManager.Instance.TaskObject || _selectedTask.displayName.IndexOf("Camera", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    if (CameraRepairTaskManager.Instance.IsTaskCompleted) isCompleted = true;
                }

                // Kiểm tra chéo với DrainCleanTaskManager
                if (!isCompleted && DrainCleanTaskManager.Instance != null &&
                    (_selectedTask == DrainCleanTaskManager.Instance.TaskObject || _selectedTask.displayName.IndexOf("Cống", StringComparison.OrdinalIgnoreCase) >= 0 || _selectedTask.displayName.IndexOf("Drain", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    if (DrainCleanTaskManager.Instance.IsTaskCompleted) isCompleted = true;
                }

                if (!isCompleted)
                {
                    return; // Vẫn hợp lệ và chưa ai làm xong -> tiếp tục theo dõi
                }
            }

            _selectedTask = null;
            SelectNextIncompleteTask();
        }

        /// <summary>
        /// Tự động tìm và chọn nhiệm vụ chưa hoàn thành gần nhất
        /// </summary>
        public void SelectNextIncompleteTask()
        {
            var activeTasks = GetActiveIncompleteTasks();
            if (activeTasks.Count == 0)
            {
                _selectedTask = null;
                if (_markerCanvasGroup != null) _markerCanvasGroup.alpha = 0f;
                if (_arrowRect != null && _arrowRect.gameObject.activeSelf) _arrowRect.gameObject.SetActive(false);
                return;
            }

            Vector3 playerPos = _playerTransform != null ? _playerTransform.position : Vector3.zero;
            float nearestDist = float.MaxValue;
            GameTaskObject bestTask = null;

            foreach (var t in activeTasks)
            {
                if (t == null || t.IsCompleted || !t.IsTaskActive) continue;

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

        private List<GameTaskObject> GetActiveIncompleteTasks()
        {
            var result = new List<GameTaskObject>();

            IEnumerable<GameTaskObject> source = (TaskManager.Instance != null && TaskManager.Instance.ActiveTasks != null && TaskManager.Instance.ActiveTasks.Count > 0)
                ? TaskManager.Instance.ActiveTasks
                : FindObjectsByType<GameTaskObject>(FindObjectsSortMode.None);

            foreach (var t in source)
            {
                if (t == null || t.IsCompleted || !t.IsTaskActive) continue;

                if (CameraRepairTaskManager.Instance != null &&
                    (t == CameraRepairTaskManager.Instance.TaskObject || t.displayName.IndexOf("Camera", StringComparison.OrdinalIgnoreCase) >= 0) &&
                    CameraRepairTaskManager.Instance.IsTaskCompleted)
                {
                    continue;
                }

                if (DrainCleanTaskManager.Instance != null &&
                    (t == DrainCleanTaskManager.Instance.TaskObject || t.displayName.IndexOf("Cống", StringComparison.OrdinalIgnoreCase) >= 0 || t.displayName.IndexOf("Drain", StringComparison.OrdinalIgnoreCase) >= 0) &&
                    DrainCleanTaskManager.Instance.IsTaskCompleted)
                {
                    continue;
                }

                result.Add(t);
            }

            return result;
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
                else if (task.displayName.IndexOf("Camera", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    (_selectedTask == CameraRepairTaskManager.Instance?.TaskObject || _selectedTask.displayName.IndexOf("Camera", StringComparison.OrdinalIgnoreCase) >= 0)) isCurrent = true;
                else if ((task.displayName.IndexOf("Cống", StringComparison.OrdinalIgnoreCase) >= 0 || task.displayName.IndexOf("Drain", StringComparison.OrdinalIgnoreCase) >= 0) &&
                    (_selectedTask == DrainCleanTaskManager.Instance?.TaskObject || _selectedTask.displayName.IndexOf("Cống", StringComparison.OrdinalIgnoreCase) >= 0 || _selectedTask.displayName.IndexOf("Drain", StringComparison.OrdinalIgnoreCase) >= 0)) isCurrent = true;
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

        #endregion

        #region Accurate Task World Position (Fix Camera & Drains)

        /// <summary>
        /// Tính toán vị trí thế giới 3D chính xác 100% của từng nhiệm vụ:
        /// - Nhiệm vụ Sửa Camera: Lấy chính xác vị trí của Camera bị hỏng (thay vì vị trí CameraRepairTaskManager).
        /// - Nhiệm vụ Dọn Cống: Lấy chính xác vị trí cống đang kích hoạt.
        /// - Các nhiệm vụ khác: Lấy vị trí của GameObject nhiệm vụ.
        /// </summary>
        public static Vector3 GetActualTaskWorldPosition(GameTaskObject task)
        {
            if (task == null) return Vector3.zero;

            // 1. Kiểm tra nhiệm vụ Sửa Camera
            if (CameraRepairTaskManager.Instance != null)
            {
                bool isCameraTask = (task == CameraRepairTaskManager.Instance.TaskObject)
                                 || (task.GetComponent<CameraRepairTaskManager>() != null)
                                 || (task.gameObject.name.Contains("CameraRepair"))
                                 || (!string.IsNullOrEmpty(task.displayName) && task.displayName.Contains("Camera"));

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
                                || (task.gameObject.name.Contains("Drain"))
                                || (!string.IsNullOrEmpty(task.displayName) && task.displayName.Contains("Cống"));

                if (isDrainTask && DrainCleanTaskManager.Instance.CurrentActiveDrain != null)
                {
                    return DrainCleanTaskManager.Instance.CurrentActiveDrain.transform.position;
                }
            }

            return task.transform.position;
        }

        #endregion

        #region UI Marker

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
            _markerRect.sizeDelta = new Vector2(230, 68);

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
            GameObject badgeGO = new GameObject("BadgeText");
            badgeGO.transform.SetParent(_markerRoot.transform, false);
            RectTransform badgeRect = badgeGO.AddComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0f, 0.7f);
            badgeRect.anchorMax = new Vector2(1f, 1f);
            badgeRect.offsetMin = new Vector2(52f, 0f);
            badgeRect.offsetMax = new Vector2(-6f, -3f);

            _badgeText = badgeGO.AddComponent<TextMeshProUGUI>();
            _badgeText.text = "▶ MỤC TIÊU ĐANG CHỌN";
            _badgeText.fontSize = 11;
            _badgeText.fontStyle = FontStyles.Bold;
            _badgeText.color = badgeColor;
            _badgeText.alignment = TextAlignmentOptions.Left;

            // 5. Tên Nhiệm Vụ
            GameObject nameGO = new GameObject("NameText");
            nameGO.transform.SetParent(_markerRoot.transform, false);
            RectTransform nameRect = nameGO.AddComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0f, 0.35f);
            nameRect.anchorMax = new Vector2(1f, 0.75f);
            nameRect.offsetMin = new Vector2(52f, 0f);
            nameRect.offsetMax = new Vector2(-6f, 0f);

            _nameText = nameGO.AddComponent<TextMeshProUGUI>();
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
            if (_selectedTask == null || _mainCamera == null || _playerTransform == null)
            {
                if (_markerCanvasGroup != null) _markerCanvasGroup.alpha = 0f;
                if (_arrowRect != null && _arrowRect.gameObject.activeSelf) _arrowRect.gameObject.SetActive(false);
                return;
            }

            Vector3 playerPos = _playerTransform.position;
            Vector3 taskWorldPos = GetActualTaskWorldPosition(_selectedTask);
            float distance = Vector3.Distance(playerPos, taskWorldPos);

            // Tính toán độ mờ (Alpha) dựa trên khoảng cách:
            // - Xa hơn fadeStartDistance (>= 6m): Hiển thị rõ 100% (alpha = 1.0)
            // - Trong khoảng từ 6m xuống 2.5m: Mờ dần mượt mà theo khoảng cách
            // - Gần hơn hoặc bằng closeDistanceThreshold (<= 2.5m): Ẩn hoàn toàn (alpha = 0.0)
            float targetAlpha = 1.0f;

            // Nếu đang trong minigame giải đố hoặc đang mở bảng tạm dừng -> ẩn hoàn toàn
            if (Outbreak.Interaction.GeneratorPuzzle.GeneratorPuzzleManager.IsPuzzleActive ||
                OUTBREAK.UI.GamePauseUI.IsGamePaused)
            {
                targetAlpha = 0.0f;
            }
            else if (fadeWhenVeryClose)
            {
                if (distance <= closeDistanceThreshold)
                {
                    targetAlpha = 0.0f; // Ẩn hoàn toàn 100% khi tới gần
                }
                else if (distance < fadeStartDistance)
                {
                    // Mờ dần mượt mà từ fadeStartDistance tới closeDistanceThreshold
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
                _markerCanvasGroup.alpha = Mathf.MoveTowards(
                    _markerCanvasGroup.alpha,
                    targetAlpha,
                    Time.deltaTime * fadeTransitionSpeed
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

            // Cập nhật nội dung hiển thị
            _nameText.text = string.IsNullOrEmpty(_selectedTask.displayName) ? "Nhiệm Vụ" : _selectedTask.displayName;
            _distanceText.text = $"[{Mathf.RoundToInt(distance)}m]";

            if (_selectedTask.taskIcon != null && _iconImage != null)
            {
                _iconImage.sprite = _selectedTask.taskIcon;
                _iconImage.color = Color.white;
            }
            else if (_iconImage != null)
            {
                _iconImage.color = primaryColor;
            }

            // Tính toán vị trí 3D -> 2D Screen
            Vector3 worldTarget = taskWorldPos + Vector3.up * markerHeightOffset;
            Vector3 screenPos = _mainCamera.WorldToScreenPoint(worldTarget);

            bool isBehind = screenPos.z < 0f;
            if (isBehind)
            {
                screenPos *= -1f;
            }

            float screenW = Screen.width;
            float screenH = Screen.height;
            float padX = 130f;
            float padY = 60f;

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
                // Mục tiêu trong màn hình -> Neo đúng vị trí trên đầu vật thể nhiệm vụ
                _markerRect.position = screenPos;
                if (_arrowRect != null)
                {
                    _arrowRect.gameObject.SetActive(false);
                }
            }
        }

        #endregion
    }
}
