using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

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
    ///
    /// Cấu trúc UI kỳ vọng bên trong WireCanvas:
    ///   WireCanvas  ← WireTaskUI gắn ở đây
    ///     └─ WirePanel                     (Panel chính)
    ///          ├─ TitleText                (TextMeshProUGUI — tiêu đề)
    ///          ├─ InstructionText          (TextMeshProUGUI — hướng dẫn)
    ///          ├─ ProgressText             (TextMeshProUGUI — "2/4 dây đã nối")
    ///          ├─ FeedbackText             (TextMeshProUGUI — thông báo đúng/sai)
    ///          ├─ CloseButton              (Button — đóng/thoát)
    ///          ├─ LeftSide                 (GameObject chứa 4 WireConnector)
    ///          │    ├─ WireEndpoint_Red    (Image + WireConnector [Red])
    ///          │    │    └─ DragLine       (Image — đường dây kéo)
    ///          │    ├─ WireEndpoint_Yellow (Image + WireConnector [Yellow])
    ///          │    │    └─ DragLine
    ///          │    ├─ WireEndpoint_Blue   (Image + WireConnector [Blue])
    ///          │    │    └─ DragLine
    ///          │    └─ WireEndpoint_Orange (Image + WireConnector [Orange])
    ///          │         └─ DragLine
    ///          ├─ RightSide                (GameObject chứa 4 WireSocket)
    ///          │    ├─ WireSocket_Red      (Image + WireSocket [Red])
    ///          │    ├─ WireSocket_Yellow   (Image + WireSocket [Yellow])
    ///          │    ├─ WireSocket_Blue     (Image + WireSocket [Blue])
    ///          │    └─ WireSocket_Orange   (Image + WireSocket [Orange])
    ///          └─ CompletedPanel           (GameObject — hiện khi hoàn thành)
    ///               └─ CompletedText       (TextMeshProUGUI)
    /// </summary>
    public class WireTaskUI : MonoBehaviour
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
        private PlayerController _player;
        private Action           _onCompletedCallback;
        private Coroutine        _feedbackCoroutine;
        private bool             _isOpen = false;

        // Lookup nhanh connector / socket theo WireColor
        private Dictionary<WireTaskManager.WireColor, WireConnector> _connectors;
        private Dictionary<WireTaskManager.WireColor, WireSocket>    _sockets;

        // ─────────────────────────────────────────────────────────────────

        private void Awake()
        {
            // WireCanvas ban đầu ẩn
            gameObject.SetActive(false);

            // Build lookup dictionaries (dùng null check để tránh lỗi khi Inspector chưa gán đủ)
            _connectors = new Dictionary<WireTaskManager.WireColor, WireConnector>
            {
                { WireTaskManager.WireColor.Red,    connectorRed    },
                { WireTaskManager.WireColor.Yellow, connectorYellow },
                { WireTaskManager.WireColor.Blue,   connectorBlue   },
                { WireTaskManager.WireColor.Orange, connectorOrange },
            };

            _sockets = new Dictionary<WireTaskManager.WireColor, WireSocket>
            {
                { WireTaskManager.WireColor.Red,    socketRed    },
                { WireTaskManager.WireColor.Yellow, socketYellow },
                { WireTaskManager.WireColor.Blue,   socketBlue   },
                { WireTaskManager.WireColor.Orange, socketOrange },
            };

            // Gắn nút đóng
            if (closeButton != null)
                closeButton.onClick.AddListener(CloseWireTask);
        }

        private void OnEnable()
        {
            // Subscribe events khi panel được bật
            if (WireTaskManager.Instance != null)
            {
                WireTaskManager.Instance.OnWireConnected     += HandleWireConnected;
                WireTaskManager.Instance.OnWireTaskCompleted += HandleWireTaskCompleted;
                WireTaskManager.Instance.OnWireTaskReset     += HandleWireTaskReset;
            }
        }

        private void OnDisable()
        {
            if (WireTaskManager.Instance != null)
            {
                WireTaskManager.Instance.OnWireConnected     -= HandleWireConnected;
                WireTaskManager.Instance.OnWireTaskCompleted -= HandleWireTaskCompleted;
                WireTaskManager.Instance.OnWireTaskReset     -= HandleWireTaskReset;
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
        /// <param name="player">PlayerController của người chơi bấm E</param>
        /// <param name="onCompleted">Callback gọi khi tất cả 4 dây nối đúng</param>
        public void OpenWireTask(PlayerController player, Action onCompleted)
        {
            _player              = player;
            _onCompletedCallback = onCompleted;
            _isOpen              = true;

            // Đảm bảo WireTaskManager tồn tại trong scene
            if (WireTaskManager.Instance == null)
            {
                Debug.LogError("[WireTaskUI] WireTaskManager.Instance == null! " +
                               "Hãy đặt WireTaskManager vào scene (cùng GameObject với EBoxInteraction hoặc Manager riêng).");
                return;
            }

            // Reset task về trạng thái ban đầu mỗi khi mở
            WireTaskManager.Instance.ResetTask();

            // Shuffle vị trí các socket bên phải để thứ tự ngẫu nhiên mỗi lần mở
            ShuffleSocketOrder();

            // Bật WireCanvas
            gameObject.SetActive(true);

            // Ẩn CompletedPanel khi mở mới
            if (completedPanel != null)
                completedPanel.SetActive(false);

            // Khởi tạo text
            SetupUI();

            // Khoá input di chuyển (giống pattern QuizUIController)
            SetPlayerInputLocked(true);

            Debug.Log("[WireTaskUI] WireCanvas đã mở.");
        }

        /// <summary>Đóng WireCanvas và trả lại input cho người chơi.</summary>
        public void CloseWireTask()
        {
            if (!_isOpen) return;
            _isOpen = false;

            // Huỷ coroutine feedback nếu đang chạy
            if (_feedbackCoroutine != null)
            {
                StopCoroutine(_feedbackCoroutine);
                _feedbackCoroutine = null;
            }

            // Mở lại input di chuyển
            SetPlayerInputLocked(false);

            // Ẩn WireCanvas
            gameObject.SetActive(false);

            Debug.Log("[WireTaskUI] WireCanvas đã đóng.");
        }

        // ── Event Handlers ────────────────────────────────────────────────

        private void HandleWireConnected(WireTaskManager.WireColor color,
                                         WireTaskManager.ConnectionResult result)
        {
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
                ShowFeedback($"✓ Dây {GetColorName(color)} đã nối đúng!", colorCorrect);
            }
            else
            {
                // Nối sai — feedback đỏ, rồi reset visual (event OnWireTaskReset sẽ reset connectors)
                ShowFeedback("✗ Nối sai! Hãy thử lại từ đầu.", colorWrong);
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
            // Reset tất cả visual connectors / sockets (các component tự lắng nghe event này)
            // WireConnector và WireSocket cũng subscribe OnWireTaskReset nên tự reset.
            UpdateProgressText();
        }

        // ── Private Helpers ───────────────────────────────────────────────

        private void SetupUI()
        {
            if (titleText != null)
                titleText.text = "Nhiệm Vụ: Nối Dây Điện";

            if (instructionText != null)
                instructionText.text = "Kéo đầu dây bên trái sang socket cùng màu bên phải.\n" +
                                       "Nối sai sẽ phải làm lại từ đầu!";

            if (feedbackText != null)
                feedbackText.text = string.Empty;

            UpdateProgressText();
        }

        private void UpdateProgressText()
        {
            if (progressText == null || WireTaskManager.Instance == null) return;
            int connected = WireTaskManager.Instance.ConnectedCount;
            progressText.text = $"{connected} / 4 dây đã nối đúng";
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
                    completedText.text = "✓ Hoàn Thành!\nTất cả dây đã được nối đúng.";
            }

            if (feedbackText != null)
                feedbackText.text = string.Empty;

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
        }

        /// <summary>Trả về tên tiếng Việt của màu dây để hiển thị feedback.</summary>
        private static string GetColorName(WireTaskManager.WireColor color)
        {
            switch (color)
            {
                case WireTaskManager.WireColor.Red:    return "Đỏ";
                case WireTaskManager.WireColor.Yellow: return "Vàng";
                case WireTaskManager.WireColor.Blue:   return "Xanh";
                case WireTaskManager.WireColor.Orange: return "Cam";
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
