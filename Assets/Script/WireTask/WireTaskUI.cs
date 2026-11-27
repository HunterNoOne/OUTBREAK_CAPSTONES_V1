using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Outbreak.Game.Workflow;

namespace Outbreak.WireTask
{
    /// <summary>
    /// Script BẮT BUỘC gắn lên WireCanvas.
    /// Điều khiển toàn bộ trạng thái UI của nhiệm vụ nối dây:
    ///   - Ẩn/hiện WireCanvas
    ///   - Khoá / mở input di chuyển và camera
    ///   - Hiển thị feedback nối đúng / nối sai
    ///   - Hiển thị màn hình hoàn thành
    ///   - Gọi callback hoàn thành để EBoxInteraction báo cáo TaskManager
    /// </summary>
    public class WireTaskUI : MonoBehaviour, ITaskMinigame
    {
        // ── Inspector — UI References ─────────────────────────────────────
        [Header("Root Panel (bắt buộc)")]
        [Tooltip("Panel chính bên trong WireCanvas — kéo WirePanel vào đây")]
        [SerializeField] private GameObject wirePanel;

        [Header("Text Elements")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI instructionText;
        [SerializeField] private TextMeshProUGUI progressText;
        [SerializeField] private TextMeshProUGUI feedbackText;

        [Header("Buttons")]
        [Tooltip("Nút đóng / thoát khỏi nhiệm vụ (bấm ESC hoặc nút X)")]
        [SerializeField] private Button closeButton;

        [Header("Completed Panel")]
        [Tooltip("Panel hiện lên khi hoàn thành toàn bộ 4 dây")]
        [SerializeField] private GameObject completedPanel;
        [SerializeField] private TextMeshProUGUI completedText;

        [Header("Wire Connectors (Left Side — theo thứ tự Red/Yellow/Blue/Orange)")]
        [SerializeField] private WireConnector connectorRed;
        [SerializeField] private WireConnector connectorYellow;
        [SerializeField] private WireConnector connectorBlue;
        [SerializeField] private WireConnector connectorOrange;

        [Header("Wire Sockets (Right Side — theo thứ tự Red/Yellow/Blue/Orange)")]
        [SerializeField] private WireSocket socketRed;
        [SerializeField] private WireSocket socketYellow;
        [SerializeField] private WireSocket socketBlue;
        [SerializeField] private WireSocket socketOrange;

        [Header("Right Side Container (để shuffle vị trí socket ngẫu nhiên)")]
        [Tooltip("Kéo GameObject RightSide vào đây — chứa 4 WireSocket con")]
        [SerializeField] private Transform rightSideContainer;

        [Header("Feedback Settings")]
        [Tooltip("Màu chữ khi nối đúng")]
        [SerializeField] private Color colorCorrect = new Color(0.2f, 1f, 0.2f, 1f);
        [Tooltip("Màu chữ khi nối sai")]
        [SerializeField] private Color colorWrong   = new Color(1f, 0.3f, 0.3f, 1f);
        [Tooltip("Thời gian (giây) hiển thị feedback trước khi tự ẩn")]
        [SerializeField] private float feedbackDuration = 1.8f;
        [Tooltip("Thời gian (giây) hiển thị màn hình Hoàn Thành trước khi tự đóng")]
        [SerializeField] private float completedDisplayDuration = 2.0f;

        // ── Private ───────────────────────────────────────────────────────
        public static WireTaskManager CurrentManager { get; private set; }
        private WireTaskManager  _activeManager;
        private EBoxInteraction  _currentEBox;
        private PlayerController _player;
        private Action           _onCompletedCallback;
        private Coroutine        _feedbackCoroutine;
        private bool             _isOpen = false;
        private EBoxInteraction  _activeBox;

        // E-Box bị phá: số dây rối còn phải rút trước khi được nối
        private int              _tangledRemaining;
        private Coroutine        _sabotageRoutine;
        private Vector2          _panelHomePos;
        private bool             _panelHomeSaved;
        private static readonly WireTaskManager.WireColor[] AllColors =
        {
            WireTaskManager.WireColor.Red, WireTaskManager.WireColor.Yellow,
            WireTaskManager.WireColor.Blue, WireTaskManager.WireColor.Orange,
        };

        private bool IsUntangling => _tangledRemaining > 0;

        public bool IsOpen => _isOpen;
        public EBoxInteraction ActiveBox => _activeBox;

        // ── ITaskMinigame State ───────────────────────────────────────────
        public string MinigameId => "WireTask";
        private Action<MinigameResult> _minigameResultCallback;
        private ThreatSensor _threatSensor;

        // Lookup nhanh connector / socket theo WireColor
        private Dictionary<WireTaskManager.WireColor, WireConnector> _connectors;
        private Dictionary<WireTaskManager.WireColor, WireSocket>    _sockets;

        // ─────────────────────────────────────────────────────────────────

        private void Awake()
        {
            // WireCanvas ban đầu ẩn
            gameObject.SetActive(false);

            EnsureLookupDictionaries();

            // Gắn nút đóng
            if (closeButton != null)
                closeButton.onClick.AddListener(CloseWireTask);

            foreach (var connector in _connectors.Values)
            {
                if (connector != null)
                    connector.Untangled += HandleConnectorUntangled;
            }
        }

        private void EnsureLookupDictionaries()
        {
            if (_connectors == null || _connectors.Count == 0)
            {
                _connectors = new Dictionary<WireTaskManager.WireColor, WireConnector>
                {
                    { WireTaskManager.WireColor.Red,    connectorRed    },
                    { WireTaskManager.WireColor.Yellow, connectorYellow },
                    { WireTaskManager.WireColor.Blue,   connectorBlue   },
                    { WireTaskManager.WireColor.Orange, connectorOrange },
                };
            }

            if (_sockets == null || _sockets.Count == 0)
            {
                _sockets = new Dictionary<WireTaskManager.WireColor, WireSocket>
                {
                    { WireTaskManager.WireColor.Red,    socketRed    },
                    { WireTaskManager.WireColor.Yellow, socketYellow },
                    { WireTaskManager.WireColor.Blue,   socketBlue   },
                    { WireTaskManager.WireColor.Orange, socketOrange },
                };
            }
        }

        private void OnDisable()
        {
            if (_isOpen)
            {
                CloseWireTask();
            }
            PlayerInputLockScope.ForceUnlockPlayer(_player);
        }

        private void OnDestroy()
        {
            PlayerInputLockScope.ForceUnlockPlayer(_player);
            SetActiveManager(null);
        }

        private void SetActiveManager(WireTaskManager manager)
        {
            if (_activeManager != null)
            {
                _activeManager.OnWireConnected     -= HandleWireConnected;
                _activeManager.OnWireTaskCompleted -= HandleWireTaskCompleted;
                _activeManager.OnWireTaskReset     -= HandleWireTaskReset;
            }

            _activeManager = manager;
            CurrentManager = manager;

            if (_activeManager != null)
            {
                _activeManager.OnWireConnected     += HandleWireConnected;
                _activeManager.OnWireTaskCompleted += HandleWireTaskCompleted;
                _activeManager.OnWireTaskReset     += HandleWireTaskReset;
            }
        }

        private void Update()
        {
            if (!_isOpen) return;

            // Phím ESC đóng panel (giống QuizUIController pattern)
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

            if (escPressed) CloseWireTask();
        }

        // ── Public API ────────────────────────────────────────────────────

        /// <summary>
        /// Mở WireCanvas. Gọi bởi EBoxInteraction.OnInteract().
        /// </summary>
        public void OpenWireTask(PlayerController player, Action onCompleted, EBoxInteraction source = null)
        {
            OpenWireTask(player, source, onCompleted);
        }

        public void OpenWireTask(PlayerController player, Action onCompleted)
        {
            OpenWireTask(player, null, onCompleted);
        }

        /// <summary>
        /// Mở WireCanvas độc lập cho một E-Box cụ thể.
        /// </summary>
        public void OpenWireTask(PlayerController player, EBoxInteraction eBox, Action onCompleted)
        {
            _player              = player;
            _currentEBox         = eBox;
            _activeBox           = eBox;
            _onCompletedCallback = onCompleted;
            _isOpen              = true;
            _player?.GetComponent<OUTBREAK.Game.PlayerState>()?.SetRepairingMachine(true);

            // 1. Xác định WireTaskManager độc lập của riêng E-Box này
            WireTaskManager manager = null;
            if (eBox != null)
            {
                manager = eBox.GetComponent<WireTaskManager>();
                if (manager == null)
                    manager = eBox.gameObject.AddComponent<WireTaskManager>();
            }
            if (manager == null)
            {
                manager = FindFirstObjectByType<WireTaskManager>();
            }

            SetActiveManager(manager);
            _activeBox?.NotifyWireSession(true);

            if (_threatSensor == null)
            {
                _threatSensor = GetComponent<ThreatSensor>();
                if (_threatSensor == null)
                    _threatSensor = gameObject.AddComponent<ThreatSensor>();
                _threatSensor.OnThreatDetected -= HandleThreatDetected;
                _threatSensor.OnThreatDetected += HandleThreatDetected;
            }
            _threatSensor.StartMonitoring(player);

            // 2. Kích hoạt Canvas trước
            gameObject.SetActive(true);

            // 3. Đảm bảo dictionaries đã sẵn sàng
            EnsureLookupDictionaries();

            // 4. Xóa toàn bộ đường dây cũ và reset socket về bình thường
            ResetAllVisuals();
            ResetAllWireVisuals();

            // 5. Khởi tạo lại lượt nối dây mới cho riêng E-Box này
            if (_activeManager != null)
            {
                _activeManager.ResetTask();
            }

            // E-Box bị Infected phá → dây cắm loạn, phải rút hết rồi nối lại từ đầu
            _tangledRemaining = 0;
            if (_activeBox != null && _activeBox.IsSabotaged)
            {
                _sabotageRoutine = StartCoroutine(BeginSabotagedLayout());
            }
            else
            {
                // 6. Shuffle vị trí socket ngẫu nhiên
                ShuffleSocketOrder();
            }

            // 7. Ẩn panel hoàn thành khi mở mới
            if (completedPanel != null)
                completedPanel.SetActive(false);

            // 8. Cập nhật text hiển thị
            SetupUI();

            // 9. Khoá input di chuyển
            SetPlayerInputLocked(true);

            Debug.Log($"[WireTaskUI] Đã mở WireCanvas độc lập cho {(eBox != null ? eBox.gameObject.name : "E-Box")}.");
        }

        public void StartMinigame(PlayerController player, object contextData, Action<MinigameResult> onFinished)
        {
            _minigameResultCallback = onFinished;
            EBoxInteraction box = contextData as EBoxInteraction;
            OpenWireTask(player, box, () =>
            {
                var cb = _minigameResultCallback;
                _minigameResultCallback = null;
                cb?.Invoke(MinigameResult.Success);
            });
        }

        public void AbortMinigame(string reason = "", bool playAlarmSound = false)
        {
            if (!_isOpen) return;
            Debug.LogWarning($"[WireTaskUI] Buộc dừng WireMinigame: {reason}");
            var cb = _minigameResultCallback;
            _minigameResultCallback = null;
            cb?.Invoke(MinigameResult.AbortedThreat);
            CloseWireTask();
        }

        private void HandleThreatDetected(string reason)
        {
            AbortMinigame(reason, true);
        }

        /// <summary>Đóng WireCanvas và trả lại input cho người chơi.</summary>
        public void AbortFromSabotage()
        {
            _onCompletedCallback = null;
            var cb = _minigameResultCallback;
            _minigameResultCallback = null;
            cb?.Invoke(MinigameResult.AbortedThreat);
            CloseWireTask();
        }

        public void CloseWireTask()
        {
            if (!_isOpen) return;
            _player?.GetComponent<OUTBREAK.Game.PlayerState>()?.SetRepairingMachine(false);
            _isOpen = false;
            EBoxInteraction box = _activeBox;
            _activeBox = null;
            box?.NotifyWireSession(false);

            if (_threatSensor != null)
                _threatSensor.StopMonitoring();

            // Huỷ coroutine feedback nếu đang chạy
            if (_feedbackCoroutine != null)
            {
                StopCoroutine(_feedbackCoroutine);
                _feedbackCoroutine = null;
            }

            if (_sabotageRoutine != null)
            {
                StopCoroutine(_sabotageRoutine);
                _sabotageRoutine = null;
            }
            _tangledRemaining = 0;
            RestorePanelPosition();

            // Mở lại input di chuyển an toàn
            SetPlayerInputLocked(false);
            PlayerInputLockScope.ForceUnlockPlayer(_player);

            // Reset visual để không còn đường dây thừa
            ResetAllVisuals();

            // Gỡ bỏ active manager
            SetActiveManager(null);

            // Ẩn WireCanvas
            gameObject.SetActive(false);

            Debug.Log("[WireTaskUI] WireCanvas đã đóng.");
        }

        /// <summary>
        /// Reset toàn bộ connectors và sockets về trạng thái ban đầu sạch sẽ.
        /// </summary>
        public void ResetAllVisuals()
        {
            EnsureLookupDictionaries();

            if (_connectors != null)
            {
                foreach (var kvp in _connectors)
                {
                    if (kvp.Value != null)
                    {
                        kvp.Value.ResetConnector();
                    }
                }
            }

            if (_sockets != null)
            {
                foreach (var kvp in _sockets)
                {
                    if (kvp.Value != null)
                    {
                        kvp.Value.SetNormal();
                    }
                }
            }
        }

        // ── Event Handlers ────────────────────────────────────────────────

        private void HandleWireConnected(WireTaskManager.WireColor color,
                                         WireTaskManager.ConnectionResult result)
        {
            EnsureLookupDictionaries();

            if (result == WireTaskManager.ConnectionResult.Correct)
            {
                // Đánh dấu socket trước để lấy vị trí world
                WireSocket socket = null;
                if (_sockets.TryGetValue(color, out socket) && socket != null)
                    socket.MarkConnected();

                // Snap DragLine của connector đến vị trí socket (giữ lại đường dây)
                if (_connectors.TryGetValue(color, out var connector) && connector != null)
                {
                    if (socket != null)
                        connector.MarkConnectedToSocket(socket.transform.position);
                    else
                        connector.MarkConnected();
                }

                // Hiện feedback đúng
                ShowFeedback($"[OK] {GetColorName(color)} wire connected!", colorCorrect);
            }
            else
            {
                // Nối sai — feedback đỏ, rồi reset visual
                ShowFeedback("[!] Incorrect connection! Try again from start.", colorWrong);
            }

            UpdateProgressText();
        }

        private void HandleWireTaskCompleted()
        {
            // Hiện màn hình hoàn thành rồi tự đóng sau vài giây
            StartCoroutine(ShowCompletedAndClose());
        }

        private void HandleWireTaskReset()
        {
            ResetAllVisuals();
            UpdateProgressText();
        }

        // ── Private Helpers ───────────────────────────────────────────────

        private void SetupUI()
        {
            bool sabotaged = _activeBox != null && _activeBox.IsSabotaged;

            if (titleText != null)
                titleText.text = sabotaged ? "E-BOX SABOTAGED!" : "Task: Rewire Electrical Box";

            if (instructionText != null)
                instructionText.text = sabotaged
                    ? "Wires tangled! Click each wire plug on the left to unplug incorrect wires,\n" +
                      "then reconnect all 4 wires from scratch."
                    : "Drag left wire plugs to the matching color sockets on the right.\n" +
                      "Incorrect connections will reset your progress!";

            if (feedbackText != null)
                feedbackText.text = string.Empty;

            UpdateProgressText();
        }

        private void UpdateProgressText()
        {
            if (progressText == null || WireTaskManager.Instance == null) return;
            if (IsUntangling)
            {
                progressText.text = $"Untangle wires: {AllColors.Length - _tangledRemaining} / {AllColors.Length}";
                return;
            }
            int connected = WireTaskManager.Instance.ConnectedCount;
            progressText.text = $"{connected} / 4 wires connected";
        }

        private void ShowFeedback(string message, Color color)
        {
            if (feedbackText == null) return;

            if (_feedbackCoroutine != null)
                StopCoroutine(_feedbackCoroutine);

            feedbackText.text  = message;
            feedbackText.color = color;
            feedbackText.gameObject.SetActive(true);

            _feedbackCoroutine = StartCoroutine(HideFeedbackAfterDelay(feedbackDuration));
        }

        private IEnumerator HideFeedbackAfterDelay(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (feedbackText != null)
                feedbackText.text = string.Empty;
            _feedbackCoroutine = null;
        }

        private IEnumerator ShowCompletedAndClose()
        {
            // Dừng feedback hiện tại (nếu có)
            if (_feedbackCoroutine != null)
            {
                StopCoroutine(_feedbackCoroutine);
                _feedbackCoroutine = null;
            }

            // Hiện CompletedPanel
            if (completedPanel != null)
            {
                completedPanel.SetActive(true);
                if (completedText != null)
                    completedText.text = "[COMPLETED]\nAll wires properly connected.";
            }

            if (feedbackText != null)
                feedbackText.text = string.Empty;

            // Gọi callback minigame
            var cb = _minigameResultCallback;
            _minigameResultCallback = null;
            cb?.Invoke(MinigameResult.Success);

            // Gọi callback báo hoàn thành nhiệm vụ cho EBoxInteraction/TaskManager
            _onCompletedCallback?.Invoke();
            _onCompletedCallback = null;

            Debug.Log("[WireTaskUI] Nhiệm vụ nối dây HOÀN THÀNH — đang đóng sau " +
                      $"{completedDisplayDuration}s.");

            // Đợi rồi tự đóng
            yield return new WaitForSecondsRealtime(completedDisplayDuration);

            CloseWireTask();
        }

        /// <summary>
        /// Khoá / mở input di chuyển và camera theo pattern chuẩn của dự án
        /// (giống QuizUIController.SetPlayerInputLocked).
        /// </summary>
        private void SetPlayerInputLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible   = locked;

            if (_player != null)
            {
                // Tạm dừng camera xoay khi WireCanvas mở
                var cam = _player.GetComponent<PlayerCamera>();
                if (cam != null) cam.enabled = !locked;

                // Tạm dừng detector tương tác khác trong khi làm nhiệm vụ
                var detector = _player.GetComponent<PlayerInteractionDetector>();
                if (detector != null) detector.enabled = !locked;
            }

            if (!locked)
            {
                PlayerInputLockScope.ForceUnlockPlayer(_player);
            }
        }

        // ── E-Box bị phá ──────────────────────────────────────────────────

        private void ResetAllWireVisuals()
        {
            foreach (var connector in _connectors.Values)
            {
                if (connector == null) continue;
                connector.ResetConnector();
                connector.SetDragLocked(false);
            }
            foreach (var socket in _sockets.Values)
                socket?.SetNormal();
        }

        private IEnumerator BeginSabotagedLayout()
        {
            _tangledRemaining = AllColors.Length;
            foreach (var connector in _connectors.Values)
                connector?.SetDragLocked(true);

            // Xáo luôn đầu dây bên trái cho rối mắt
            Transform leftSide = connectorRed != null ? connectorRed.transform.parent : null;
            ShuffleChildren(leftSide);
            UpdateProgressText();

            // Chờ layout cập nhật vị trí mới rồi mới vẽ dây sai
            yield return null;
            Canvas.ForceUpdateCanvases();

            WireTaskManager.WireColor[] wrong = RandomDerangement();
            for (int i = 0; i < AllColors.Length; i++)
            {
                if (_connectors.TryGetValue(AllColors[i], out var connector) && connector != null
                    && _sockets.TryGetValue(wrong[i], out var socket) && socket != null)
                    connector.ShowTangledTo(socket.transform.position);
            }

            ShowFeedback("Wires tangled! Unplug all misplaced wires first.", colorWrong);
            yield return ShakePanel(0.6f, 14f);
            _sabotageRoutine = null;
        }

        private void HandleConnectorUntangled(WireConnector connector)
        {
            if (!_isOpen || !IsUntangling) return;
            _tangledRemaining--;

            if (_tangledRemaining > 0)
            {
                ShowFeedback($"Unplugged {GetColorName(connector.wireColor)} wire — {_tangledRemaining} tangled wires remaining", colorCorrect);
            }
            else
            {
                // Gỡ xong → bắt đầu lại nhiệm vụ nối dây từ đầu
                foreach (var c in _connectors.Values)
                    c?.SetDragLocked(false);
                WireTaskManager.Instance?.ResetTask();
                ShowFeedback("All tangled wires removed! Now reconnect all 4 wires.", colorCorrect);
            }

            UpdateProgressText();
        }

        /// <summary>Hoán vị không có điểm cố định: không dây nào cắm đúng ổ của nó.</summary>
        private static WireTaskManager.WireColor[] RandomDerangement()
        {
            var result = (WireTaskManager.WireColor[])AllColors.Clone();
            System.Random rng = new System.Random();
            bool hasFixedPoint;
            do
            {
                for (int i = result.Length - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (result[i], result[j]) = (result[j], result[i]);
                }
                hasFixedPoint = false;
                for (int i = 0; i < result.Length; i++)
                    if (result[i] == AllColors[i]) hasFixedPoint = true;
            } while (hasFixedPoint);
            return result;
        }

        private IEnumerator ShakePanel(float duration, float strength)
        {
            RectTransform panel = wirePanel != null ? wirePanel.transform as RectTransform : null;
            if (panel == null) yield break;

            if (!_panelHomeSaved)
            {
                _panelHomePos = panel.anchoredPosition;
                _panelHomeSaved = true;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                float damp = 1f - elapsed / duration;
                panel.anchoredPosition = _panelHomePos + UnityEngine.Random.insideUnitCircle * strength * damp;
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            panel.anchoredPosition = _panelHomePos;
        }

        private void RestorePanelPosition()
        {
            if (!_panelHomeSaved || wirePanel == null) return;
            if (wirePanel.transform is RectTransform panel)
                panel.anchoredPosition = _panelHomePos;
        }

        private static void ShuffleChildren(Transform container)
        {
            if (container == null || container.childCount < 2) return;
            System.Random rng = new System.Random();
            for (int i = container.childCount - 1; i > 0; i--)
                container.GetChild(i).SetSiblingIndex(rng.Next(i + 1));
        }

        /// <summary>Trả về tên màu dây để hiển thị feedback.</summary>
        private static string GetColorName(WireTaskManager.WireColor color)
        {
            switch (color)
            {
                case WireTaskManager.WireColor.Red:    return "Red";
                case WireTaskManager.WireColor.Yellow: return "Yellow";
                case WireTaskManager.WireColor.Blue:   return "Blue";
                case WireTaskManager.WireColor.Orange: return "Orange";
                default:                               return color.ToString();
            }
        }

        /// <summary>
        /// Shuffle thứ tự sibling của 4 WireSocket trong RightSideContainer.
        /// Mỗi socket giữ nguyên màu (socketColor) nhưng vị trí Y thay đổi ngẫu nhiên.
        /// </summary>
        private void ShuffleSocketOrder()
        {
            if (rightSideContainer == null) return;

            int childCount = rightSideContainer.childCount;
            if (childCount < 2) return;

            // Thu thập tất cả transform con
            Transform[] children = new Transform[childCount];
            for (int i = 0; i < childCount; i++)
                children[i] = rightSideContainer.GetChild(i);

            // Fisher-Yates shuffle
            System.Random rng = new System.Random();
            for (int i = childCount - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                // Swap sibling index
                children[i].SetSiblingIndex(j);
                children[j].SetSiblingIndex(i);
                // Swap array để track đúng
                Transform temp = children[i];
                children[i] = children[j];
                children[j] = temp;
            }

            Debug.Log("[WireTaskUI] Đã shuffle thứ tự socket ngẫu nhiên.");
        }
    }
}
