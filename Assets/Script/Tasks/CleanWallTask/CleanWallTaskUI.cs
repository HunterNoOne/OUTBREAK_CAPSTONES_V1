using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using OUTBREAK.Game;
using Outbreak.Game.Workflow;
using Outbreak.UI;

namespace Outbreak.CleanWallTask
{
    /// <summary>
    /// Gắn lên GameObject CleanWallCanvas.
    /// Điều khiển toàn bộ UI và logic nhiệm vụ lau tường:
    ///   - Người chơi bấm và kéo chuột để lau các vết bẩn
    ///   - Khăn lau (Cloth Towel) di chuyển bám sát theo chuột (hỗ trợ cả New Input System và Legacy)
    ///   - Hiển thị thanh tiến độ %, thông báo hoàn thành
    ///   - Khóa / mở input người chơi tương tự các nhiệm vụ khác
    /// </summary>
    public class CleanWallTaskUI : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, ITaskMinigame
    {
        // ── Inspector References ──────────────────────────────────────────
        [Header("Main Panels")]
        [Tooltip("Bảng Panel chính bên trong CleanWallCanvas")]
        [SerializeField] private GameObject cleanWallPanel;

        [Tooltip("Nút đóng / thoát khỏi nhiệm vụ (hoặc bấm ESC)")]
        [SerializeField] private Button closeButton;

        [Header("Text & Progress Visuals")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI instructionText;
        [SerializeField] private TextMeshProUGUI progressText;
        [SerializeField] private Slider progressBar;

        [Header("Completed Panel")]
        [Tooltip("Panel hiện lên khi lau sạch tường")]
        [SerializeField] private GameObject completedPanel;
        [SerializeField] private TextMeshProUGUI completedText;

        [Header("Cloth Towel Follower")]
        [Tooltip("Khăn lau trên Canvas (RectTransform) sẽ tự động bám theo con trỏ chuột")]
        [SerializeField] private RectTransform towelFollower;

        [Tooltip("Góc nghiêng nhẹ của khăn lau khi di chuyển để tạo cảm giác tự nhiên")]
        [SerializeField] private float towelTiltAngle = 15f;

        [Header("Dirt Cleaning Settings")]
        [Tooltip("GameObject / Transform chứa các vết bẩn (Dirt Spots / Images)")]
        [SerializeField] private Transform dirtContainer;

        [Tooltip("Bán kính lau của khăn (pixel trên màn hình)")]
        [SerializeField] private float cleanRadius = 75f;

        [Tooltip("Tốc độ lau sạch mỗi giây khi nhấn giữ chuột và chà")]
        [SerializeField] private float cleanSpeed = 2.5f;

        [Tooltip("Thời gian (giây) hiển thị bảng Hoàn Thành trước khi tự đóng")]
        [SerializeField] private float completedDisplayDuration = 2.0f;

        [Header("Audio (Tùy chọn)")]
        [SerializeField] private AudioSource cleanAudioSource;

        // ── Runtime Variables ─────────────────────────────────────────────
        private Canvas _canvas;
        private RectTransform _canvasRect;
        private Camera _canvasCamera;

        private PlayerController _player;
        private Action _onCompletedCallback;

        private List<DirtSpot> _dirtSpots = new List<DirtSpot>();
        private bool _isOpen = false;
        private bool _isCompleted = false;
        private bool _isPointerDragging = false;
        private Vector2 _lastMousePos;

        // ──────────────────────────────────────────────────────────────────

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
            _canvasRect = GetComponent<RectTransform>();

            // CleanWallCanvas mặc định ban đầu ẩn
            gameObject.SetActive(false);

            if (closeButton != null)
            {
                closeButton.onClick.AddListener(CloseCleanWallTask);
            }

            ConfigureTowelGraphic();
        }

        private void Update()
        {
            if (!_isOpen) return;

            UpdateCanvasCamera();
            CheckEscapeKey();
            UpdateTowelPosition();
            HandleCleaningInput();
        }

        // ── EventSystem Drag Handlers ─────────────────────────────────────

        public void OnPointerDown(PointerEventData eventData)
        {
            _isPointerDragging = true;
        }

        public void OnDrag(PointerEventData eventData)
        {
            _isPointerDragging = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPointerDragging = false;
        }

        // ── ITaskMinigame Implementation ─────────────────────────────────
        public bool IsOpen => _isOpen;
        public string MinigameId => "CleanWallTask";

        private Action _onClosedCallback;
        private Action<MinigameResult> _minigameResultCallback;
        private ThreatSensor _threatSensor;

        private void OnDisable()
        {
            if (_isOpen)
            {
                CloseCleanWallTask();
            }
            EscapeInputCoordinator.UnregisterBlocker(this);
            PlayerInputLockScope.ForceUnlockPlayer(_player);
        }

        private void OnDestroy()
        {
            EscapeInputCoordinator.UnregisterBlocker(this);
            PlayerInputLockScope.ForceUnlockPlayer(_player);
        }

        // ── Public API ────────────────────────────────────────────────────

        /// <summary>
        /// Mở CleanWallCanvas khi người chơi bấm E tại Dirt Area.
        /// </summary>
        public void OpenCleanWallTask(PlayerController player, Action onCompleted, Action onClosed = null)
        {
            _player = player;
            _onCompletedCallback = onCompleted;
            _onClosedCallback = onClosed;
            _isOpen = true;
            EscapeInputCoordinator.RegisterBlocker(this);
            _player?.GetComponent<OUTBREAK.Game.PlayerState>()?.SetRepairingMachine(true);
            _isCompleted = false;
            _isPointerDragging = false;

            if (_threatSensor == null)
            {
                _threatSensor = GetComponent<ThreatSensor>();
                if (_threatSensor == null)
                    _threatSensor = gameObject.AddComponent<ThreatSensor>();
                _threatSensor.OnThreatDetected -= HandleThreatDetected;
                _threatSensor.OnThreatDetected += HandleThreatDetected;
            }
            _threatSensor.StartMonitoring(player);

            // Bật Canvas
            gameObject.SetActive(true);

            if (cleanWallPanel != null)
                cleanWallPanel.SetActive(true);

            if (completedPanel != null)
                completedPanel.SetActive(false);

            ConfigureTowelGraphic();

            // Tìm và khởi tạo các vết bẩn trong dirtContainer
            CollectAndResetDirtSpots();

            // Khởi tạo text và thanh tiến độ
            SetupUI();

            // Khóa di chuyển và camera nhân vật
            SetPlayerInputLocked(true);

            _lastMousePos = GetCurrentMousePosition();
            UpdateTowelPosition();

            Debug.Log("[CleanWallTaskUI] CleanWallCanvas đã mở 100%.");
        }

        public void OpenCleanWallTask(PlayerController player, Action onCompleted)
        {
            OpenCleanWallTask(player, onCompleted, null);
        }

        public void StartMinigame(PlayerController player, object contextData, Action<MinigameResult> onFinished)
        {
            _minigameResultCallback = onFinished;
            OpenCleanWallTask(player, () =>
            {
                var cb = _minigameResultCallback;
                _minigameResultCallback = null;
                cb?.Invoke(MinigameResult.Success);
            }, () =>
            {
                if (!_isCompleted)
                {
                    var cb = _minigameResultCallback;
                    _minigameResultCallback = null;
                    cb?.Invoke(MinigameResult.Cancelled);
                }
            });
        }

        public void AbortMinigame(string reason = "", bool playAlarmSound = false)
        {
            if (!_isOpen) return;
            Debug.LogWarning($"[CleanWallTaskUI] Buộc dừng Minigame: {reason}");
            var cb = _minigameResultCallback;
            _minigameResultCallback = null;
            cb?.Invoke(MinigameResult.AbortedThreat);
            CloseCleanWallTask();
        }

        private void HandleThreatDetected(string reason)
        {
            AbortMinigame(reason, true);
        }

        /// <summary>
        /// Đóng CleanWallCanvas và trả lại quyền điều khiển cho người chơi.
        /// </summary>
        public void CloseCleanWallTask()
        {
            if (!_isOpen) return;
            _player?.GetComponent<OUTBREAK.Game.PlayerState>()?.SetRepairingMachine(false);
            _isOpen = false;
            EscapeInputCoordinator.UnregisterBlocker(this);
            _isPointerDragging = false;

            if (_threatSensor != null)
                _threatSensor.StopMonitoring();

            // Mở lại input di chuyển và camera an toàn
            SetPlayerInputLocked(false);
            PlayerInputLockScope.ForceUnlockPlayer(_player);

            // Tắt âm thanh lau nếu đang phát
            if (cleanAudioSource != null && cleanAudioSource.isPlaying)
                cleanAudioSource.Stop();

            _onClosedCallback?.Invoke();
            _onClosedCallback = null;

            // Ẩn Canvas
            gameObject.SetActive(false);

            Debug.Log("[CleanWallTaskUI] CleanWallCanvas đã đóng.");
        }

        // ── Input Detection Helpers (New Input System & Legacy) ───────────

        private Vector2 GetCurrentMousePosition()
        {
            // 1. New Input System (activeInputHandler = 1)
            try
            {
                if (UnityEngine.InputSystem.Mouse.current != null)
                {
                    return UnityEngine.InputSystem.Mouse.current.position.ReadValue();
                }
            }
            catch { }

            // 2. Legacy Input fallback
            try
            {
                return Input.mousePosition;
            }
            catch { }

            return _lastMousePos;
        }

        private bool IsMousePressed()
        {
            if (_isPointerDragging) return true;

            // 1. New Input System
            try
            {
                if (UnityEngine.InputSystem.Mouse.current != null)
                {
                    if (UnityEngine.InputSystem.Mouse.current.leftButton.isPressed)
                        return true;
                }
            }
            catch { }

            // 2. Legacy Input
            try
            {
                if (Input.GetMouseButton(0))
                    return true;
            }
            catch { }

            return false;
        }

        // ── Towel Movement & Visuals ──────────────────────────────────────

        private void ConfigureTowelGraphic()
        {
            if (towelFollower != null)
            {
                // Luôn hiển thị trên cùng để không bị panel hoặc vết bẩn đè lên
                towelFollower.SetAsLastSibling();

                // Đảm bảo khăn lau KHÔNG chặn raycast của chuột khi bấm kéo
                Graphic[] graphics = towelFollower.GetComponentsInChildren<Graphic>(true);
                for (int i = 0; i < graphics.Length; i++)
                {
                    graphics[i].raycastTarget = false;
                }
            }
        }

        private void UpdateTowelPosition()
        {
            if (towelFollower == null) return;

            Vector2 mousePos = GetCurrentMousePosition();

            // Cập nhật vị trí khăn lau bám theo chuột 100%
            if (_canvas == null || _canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                towelFollower.position = new Vector3(mousePos.x, mousePos.y, 0f);
            }
            else
            {
                Camera cam = (_canvas.renderMode == RenderMode.ScreenSpaceCamera) ? _canvas.worldCamera : Camera.main;
                RectTransform parentRect = towelFollower.parent as RectTransform;

                if (parentRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, mousePos, cam, out Vector2 localPoint))
                {
                    towelFollower.localPosition = localPoint;
                }
                else
                {
                    towelFollower.position = new Vector3(mousePos.x, mousePos.y, 0f);
                }
            }

            // Hiệu ứng nghiêng nhẹ khi di chuyển khăn lau
            Vector2 mouseDelta = mousePos - _lastMousePos;
            if (mouseDelta.sqrMagnitude > 1f)
            {
                float targetAngle = Mathf.Clamp(-mouseDelta.x * 1.5f, -towelTiltAngle, towelTiltAngle);
                towelFollower.localRotation = Quaternion.Euler(0f, 0f, targetAngle);
            }
            else
            {
                towelFollower.localRotation = Quaternion.Lerp(towelFollower.localRotation, Quaternion.identity, Time.unscaledDeltaTime * 10f);
            }

            _lastMousePos = mousePos;
        }

        // ── Cleaning Mechanic ─────────────────────────────────────────────

        private void HandleCleaningInput()
        {
            if (_isCompleted) return;

            bool isPressing = IsMousePressed();
            Vector2 mousePos = GetCurrentMousePosition();

            if (isPressing)
            {
                bool isCleaningAny = false;
                Camera cam = (_canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? _canvas.worldCamera : null;

                for (int i = 0; i < _dirtSpots.Count; i++)
                {
                    DirtSpot spot = _dirtSpots[i];
                    if (spot == null || spot.IsClean) continue;

                    RectTransform rect = spot.RectTransform;
                    if (rect == null) continue;

                    bool inRange = false;

                    // 1. Kiểm tra chuột nằm trong Rect của vết bẩn
                    if (RectTransformUtility.RectangleContainsScreenPoint(rect, mousePos, cam))
                    {
                        inRange = true;
                    }
                    else
                    {
                        // 2. Kiểm tra bán kính quanh vết bẩn
                        Vector2 spotScreenPos = RectTransformUtility.WorldToScreenPoint(cam, rect.position);
                        float distance = Vector2.Distance(mousePos, spotScreenPos);
                        float effectiveRadius = cleanRadius + Mathf.Max(rect.rect.width, rect.rect.height) * 0.45f;
                        if (distance <= effectiveRadius)
                        {
                            inRange = true;
                        }
                    }

                    if (inRange)
                    {
                        // Người chơi chà chuột qua lại lau nhanh hơn
                        float scrubMultiplier = Mathf.Clamp((mousePos - _lastMousePos).magnitude * 0.15f + 1.0f, 1.0f, 3.0f);
                        spot.Clean(cleanSpeed * scrubMultiplier * Time.unscaledDeltaTime);
                        isCleaningAny = true;
                    }
                }

                // Âm thanh lau
                if (isCleaningAny)
                {
                    if (cleanAudioSource != null && !cleanAudioSource.isPlaying)
                        cleanAudioSource.Play();
                }
                else
                {
                    if (cleanAudioSource != null && cleanAudioSource.isPlaying)
                        cleanAudioSource.Stop();
                }

                CalculateOverallProgress();
            }
            else
            {
                if (cleanAudioSource != null && cleanAudioSource.isPlaying)
                    cleanAudioSource.Stop();
            }
        }

        private void CalculateOverallProgress()
        {
            if (_dirtSpots.Count == 0)
            {
                Debug.LogWarning("[CleanWallTaskUI] Không có vết bẩn nào trong danh sách.");
                return;
            }

            float totalDirtiness = 0f;
            for (int i = 0; i < _dirtSpots.Count; i++)
            {
                if (_dirtSpots[i] != null)
                    totalDirtiness += _dirtSpots[i].CurrentDirtiness;
            }

            float progress = 1f - (totalDirtiness / _dirtSpots.Count);
            progress = Mathf.Clamp01(progress);

            UpdateProgressUI(progress);

            // Khi độ sạch đạt 98% trở lên thì hoàn thành
            if (progress >= 0.98f && !_isCompleted)
            {
                _isCompleted = true;
                UpdateProgressUI(1f);
                StartCoroutine(ShowCompletedAndCloseRoutine());
            }
        }

        private void UpdateProgressUI(float progress)
        {
            int percent = Mathf.RoundToInt(progress * 100f);

            if (progressText != null)
                progressText.text = $"Progress: {percent}%";

            if (progressBar != null)
                progressBar.value = progress;
        }

        private IEnumerator ShowCompletedAndCloseRoutine()
        {
            if (cleanAudioSource != null && cleanAudioSource.isPlaying)
                cleanAudioSource.Stop();

            if (completedPanel != null)
            {
                completedPanel.SetActive(true);
                if (completedText != null)
                    completedText.text = "✓ COMPLETED!\nThe wall is sparkling clean.";
            }

            // Gọi callback báo cáo hoàn thành cho DirtAreaInteraction
            _onCompletedCallback?.Invoke();
            _onCompletedCallback = null;

            Debug.Log("[CleanWallTaskUI] Nhiệm vụ lau tường HOÀN THÀNH!");

            yield return new WaitForSecondsRealtime(completedDisplayDuration);

            CloseCleanWallTask();
        }

        // ── Helper Methods ────────────────────────────────────────────────

        private void SetupUI()
        {
            if (titleText != null)
                titleText.text = "Task: Clean the Wall";

            if (instructionText != null)
                instructionText.text = "Click and drag the cloth to scrub all stains off the wall!";

            if (completedPanel != null)
                completedPanel.SetActive(false);

            UpdateProgressUI(0f);
        }

        private void UpdateCanvasCamera()
        {
            if (_canvas == null) return;
            _canvasCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            if (_canvasCamera == null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                _canvasCamera = Camera.main;
        }

        private void CollectAndResetDirtSpots()
        {
            _dirtSpots.Clear();

            Transform searchRoot = dirtContainer != null ? dirtContainer : (cleanWallPanel != null ? cleanWallPanel.transform : transform);

            // 1. Tìm các component DirtSpot có sẵn
            DirtSpot[] foundSpots = searchRoot.GetComponentsInChildren<DirtSpot>(true);
            for (int i = 0; i < foundSpots.Length; i++)
            {
                foundSpots[i].ResetSpot();
                _dirtSpots.Add(foundSpots[i]);
            }

            // 2. Nếu chưa gắn DirtSpot, tự động tìm Graphic (Image / RawImage)
            if (_dirtSpots.Count == 0)
            {
                Graphic[] graphics = searchRoot.GetComponentsInChildren<Graphic>(true);
                for (int i = 0; i < graphics.Length; i++)
                {
                    if (graphics[i].gameObject == gameObject ||
                        (cleanWallPanel != null && graphics[i].gameObject == cleanWallPanel) ||
                        (towelFollower != null && graphics[i].transform.IsChildOf(towelFollower)))
                        continue;

                    DirtSpot spot = graphics[i].GetComponent<DirtSpot>();
                    if (spot == null)
                        spot = graphics[i].gameObject.AddComponent<DirtSpot>();

                    spot.ResetSpot();
                    _dirtSpots.Add(spot);
                }
            }

            // 3. Nếu vẫn chưa có và dirtContainer có các GameObject con trực tiếp
            if (_dirtSpots.Count == 0 && dirtContainer != null)
            {
                for (int i = 0; i < dirtContainer.childCount; i++)
                {
                    Transform child = dirtContainer.GetChild(i);
                    if (child == towelFollower) continue;

                    DirtSpot spot = child.GetComponent<DirtSpot>();
                    if (spot == null)
                        spot = child.gameObject.AddComponent<DirtSpot>();

                    spot.ResetSpot();
                    _dirtSpots.Add(spot);
                }
            }

            Debug.Log($"[CleanWallTaskUI] Đã tìm thấy {_dirtSpots.Count} vết bẩn cần lau.");
        }

        private void SetPlayerInputLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;

            if (_player != null)
            {
                var cam = _player.GetComponent<PlayerCamera>();
                if (cam != null) cam.enabled = !locked;

                var detector = _player.GetComponent<PlayerInteractionDetector>();
                if (detector != null) detector.enabled = !locked;
            }
        }

        private void CheckEscapeKey()
        {
            bool escPressed = false;
            try
            {
                if (UnityEngine.InputSystem.Keyboard.current != null)
                    escPressed = UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
            }
            catch { }

            try
            {
                if (Input.GetKeyDown(KeyCode.Escape)) escPressed = true;
            }
            catch { }

            if (escPressed)
            {
                EscapeInputCoordinator.ConsumeEscapeThisFrame();
                CloseCleanWallTask();
            }
        }
    }
}
