using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using Fusion;
using OUTBREAK.Game;
using Outbreak.Game;

namespace Outbreak.UI
{
    public class TaskListUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI counterText;
        [SerializeField] private TextMeshProUGUI actTitleText;   // Tiêu đề Hồi (Ví dụ: HỒI 1: KHỞI ĐỘNG NGUỒN ĐIỆN)
        [SerializeField] private TextMeshProUGUI timerText;      // Đồng hồ trận đấu 25:00
        [SerializeField] private Image progressBarFill;          // Thanh tiến độ mảnh 3px màu #DAB64F
        [SerializeField] private Transform taskListContainer;
        [SerializeField] private GameObject taskEntryPrefab; // Prefab có chứa class TaskEntryUI hoặc cấu trúc tương tự

        [Header("Collapsible Drawer Settings ([Tab] Toggle)")]
        [Tooltip("RectTransform của bảng nhiệm vụ để trượt ra/thụt vào khi bấm Tab (tự nhận nếu để trống)")]
        [SerializeField] private RectTransform drawerRectTransform;

        [Tooltip("Phím bật/tắt đóng mở bảng nhiệm vụ")]
        [SerializeField] private KeyCode toggleKey = KeyCode.Tab;

        [Tooltip("Vị trí X (AnchoredPosition.x) khi bảng nhiệm vụ đang mở")]
        [SerializeField] private float expandedPosX = 16f;

        [Tooltip("Vị trí X (AnchoredPosition.x) khi bảng nhiệm vụ thụt vào lề trái (để lộ nhẹ mép gợi ý [Tab])")]
        [SerializeField] private float collapsedPosX = -325f;

        [Tooltip("Tốc độ trượt đóng/mở bảng nhiệm vụ")]
        [SerializeField] private float slideSpeed = 12f;

        [Tooltip("Mặc định mở sẵn bảng nhiệm vụ khi bắt đầu trận đấu")]
        [SerializeField] private bool startExpanded = true;

        // Design System Palette Tokens
        private static readonly Color TokenPanelBg       = new Color(0.043f, 0.067f, 0.094f, 0.75f); // #0B1118 (Alpha 75%)
        private static readonly Color TokenBorderDefault = new Color(0.118f, 0.161f, 0.231f, 0.40f); // #1E293B (Alpha 40%)
        private static readonly Color TokenTextPrimary   = new Color(0.863f, 0.898f, 0.922f, 1.00f); // #DCE5EB
        private static readonly Color TokenTextSecondary = new Color(0.518f, 0.573f, 0.651f, 1.00f); // #8492A6
        private static readonly Color TokenWarningAmber  = new Color(0.855f, 0.714f, 0.310f, 1.00f); // #DAB64F

        private Dictionary<GameTaskObject, TaskEntryUI> _entries = new Dictionary<GameTaskObject, TaskEntryUI>();
        private CanvasGroup _visibility;
        private PlayerState _localPlayer;
        private TaskManager _taskManager;
        private float _nextPlayerSearch;
        private bool _isExpanded = true;
        private bool _lastVisibleState = true;

        // Cache FPS để tránh tạo chuỗi rác (GC Alloc) mỗi frame khi đồng hồ chưa đổi giây
        private int _lastDisplayedSec = -1;
        private int _lastDisplayedCompleted = -1;
        private int _lastDisplayedTotal = -1;
        private MatchAct _lastDisplayedAct = (MatchAct)(-1);
        private bool _lastExpandedTextState = true;

        private void Awake()
        {
            if (drawerRectTransform == null)
                drawerRectTransform = GetComponent<RectTransform>();

            _visibility = GetComponent<CanvasGroup>();
            if (_visibility == null)
                _visibility = gameObject.AddComponent<CanvasGroup>();

            _isExpanded = startExpanded;
            _lastExpandedTextState = _isExpanded;
            if (drawerRectTransform != null)
            {
                Vector2 pos = drawerRectTransform.anchoredPosition;
                pos.x = _isExpanded ? expandedPosX : collapsedPosX;
                drawerRectTransform.anchoredPosition = pos;
            }

            // Áp dụng Design System cho Panel nền kính mờ #0B1118 (75%) + Viền mảnh 1px #1E293B (40%)
            var panelBg = GetComponent<Image>();
            if (panelBg != null)
            {
                panelBg.color = TokenPanelBg;
                panelBg.raycastTarget = false;
            }

            var outline = GetComponent<Outline>();
            if (outline == null)
                outline = gameObject.AddComponent<Outline>();
            outline.effectColor = TokenBorderDefault;
            outline.effectDistance = new Vector2(1f, -1f);

            // Tự động liên kết thanh tiến độ 3px (Header_Divider) nếu chưa gán trên Inspector
            if (progressBarFill == null && counterText != null)
            {
                var divider = counterText.transform.Find("Header_Divider");
                if (divider != null)
                    progressBarFill = divider.GetComponent<Image>();
            }

            if (progressBarFill != null)
            {
                progressBarFill.color = TokenWarningAmber;
                progressBarFill.raycastTarget = false;
                if (progressBarFill.sprite != null)
                {
                    progressBarFill.type = Image.Type.Filled;
                    progressBarFill.fillMethod = Image.FillMethod.Horizontal;
                    progressBarFill.fillOrigin = 0;
                }
            }

            // Áp dụng màu chữ chuẩn Design System & tắt RaycastTarget thừa
            if (actTitleText != null)
            {
                actTitleText.color = TokenTextPrimary;
                actTitleText.raycastTarget = false;
            }
            if (counterText != null)
            {
                counterText.color = TokenWarningAmber;
                counterText.raycastTarget = false;
            }
            if (timerText != null)
            {
                timerText.color = TokenTextSecondary;
                timerText.raycastTarget = false;
            }

            SetVisible(false);
        }

        private bool WasToggleKeyPressedThisFrame()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && toggleKey == KeyCode.Tab && kb.tabKey.wasPressedThisFrame)
                return true;

            try
            {
                if (Input.GetKeyDown(toggleKey))
                    return true;
            }
            catch { }

            return false;
        }

        public void ToggleDrawer()
        {
            _isExpanded = !_isExpanded;
            // Force refresh header hint text when toggled
            _lastDisplayedSec = -1;
            UpdateCounter();
        }

        private void LateUpdate()
        {
            if (_localPlayer == null || _localPlayer.Object == null
                || !_localPlayer.Object.IsValid || !_localPlayer.HasInputAuthority)
            {
                _localPlayer = null;
                if (Time.unscaledTime >= _nextPlayerSearch)
                {
                    // Bind to this HUD's runner when Fusion uses multiple peers.
                    NetworkRunner runner = NetworkRunner.GetRunnerForGameObject(gameObject);
                    _localPlayer = PlayerState.FindLocalPlayer(runner);
                    _nextPlayerSearch = Time.unscaledTime + 0.5f;
                }
            }

            // Registry values are local to a process; CurrentRole is replicated to clients.
            bool visible = _localPlayer != null && _localPlayer.IsNetworkReady
                && (_localPlayer.IsSurvivor || _localPlayer.IsDCA);
            SetVisible(visible);

            if (!visible) return;

            // Nhận phím [Tab] để thò ra / thụt vào bảng nhiệm vụ
            if (WasToggleKeyPressedThisFrame())
            {
                ToggleDrawer();
            }

            // Nội suy trượt mượt RectTransform theo chiều ngang
            if (drawerRectTransform != null)
            {
                float targetX = _isExpanded ? expandedPosX : collapsedPosX;
                Vector2 currentPos = drawerRectTransform.anchoredPosition;
                if (Mathf.Abs(currentPos.x - targetX) > 0.1f)
                {
                    currentPos.x = Mathf.Lerp(currentPos.x, targetX, Time.unscaledDeltaTime * Mathf.Max(1f, slideSpeed));
                    if (Mathf.Abs(currentPos.x - targetX) <= 0.5f)
                        currentPos.x = targetX;
                    drawerRectTransform.anchoredPosition = currentPos;
                }
            }

            if (_taskManager != null)
            {
                UpdateCounter();
            }
        }

        private void SetVisible(bool visible)
        {
            if (_lastVisibleState == visible && _visibility != null)
                return;

            _lastVisibleState = visible;
            if (_visibility != null)
            {
                _visibility.alpha = visible ? 1f : 0f;
                _visibility.interactable = visible;
                _visibility.blocksRaycasts = false; // Không chặn raycast chuột khi ngắm bắn
            }
        }

        private IEnumerator Start()
        {
            Debug.Log("[TaskListUI] Đợi TaskManager.Instance...");
            // Đợi TaskManager khởi tạo xong
            while (TaskManager.Instance == null)
            {
                yield return new WaitForSeconds(0.5f);
            }
            
            Debug.Log("[TaskListUI] Đã link với TaskManager! Subscribe events...");
            _taskManager = TaskManager.Instance;
            _taskManager.OnTasksActivated += HandleTasksActivated;
            _taskManager.OnTaskCompleted += HandleTaskCompleted;
            _taskManager.OnTaskReopened += HandleTaskReopened;
            _taskManager.OnAllTasksCompleted += HandleAllTasksCompleted;
            _taskManager.OnActChanged += HandleActChanged;
            
            // Cập nhật tiêu đề Hồi hiện tại
            UpdateActHeader();

            // Nếu TaskManager đã khởi tạo xong task trước khi script này chạy
            if (_taskManager.ActiveTasks != null && _taskManager.ActiveTasks.Count > 0)
            {
                Debug.Log($"[TaskListUI] TaskManager đã có {TaskManager.Instance.ActiveTasks.Count} tasks, gọi HandleTasksActivated ngay lập tức!");
                HandleTasksActivated(_taskManager.ActiveTasks);
            }
            else
            {
                Debug.Log("[TaskListUI] TaskManager chưa kích hoạt task nào, đang chờ OnTasksActivated event...");
            }
        }

        private void OnDestroy()
        {
            if (_taskManager != null)
            {
                _taskManager.OnTasksActivated -= HandleTasksActivated;
                _taskManager.OnTaskCompleted -= HandleTaskCompleted;
                _taskManager.OnTaskReopened -= HandleTaskReopened;
                _taskManager.OnAllTasksCompleted -= HandleAllTasksCompleted;
                _taskManager.OnActChanged -= HandleActChanged;
            }
        }

        private void HandleTasksActivated(List<GameTaskObject> activeTasks)
        {
            if (taskEntryPrefab == null || taskListContainer == null)
            {
                Debug.LogError("[TaskListUI] Missing task entry prefab or container.", this);
                return;
            }
            // Xóa UI cũ (nếu có)
            foreach (Transform child in taskListContainer)
            {
                Destroy(child.gameObject);
            }
            _entries.Clear();

            // Tạo UI mới
            foreach (var task in activeTasks)
            {
                if (taskEntryPrefab == null || taskListContainer == null)
                {
                    Debug.LogError("[TaskListUI] THIẾU PREFAB HOẶC CONTAINER! Vui lòng kéo thả taskEntryPrefab và taskListContainer vào script trong Inspector.");
                    return;
                }

                var go = Instantiate(taskEntryPrefab, taskListContainer);
                var entryUI = go.GetComponent<TaskEntryUI>();
                
                if (entryUI != null)
                {
                    entryUI.Initialize(task);
                    _entries[task] = entryUI;
                }
                else
                {
                    Debug.LogError("[TaskListUI] Prefab không có script TaskEntryUI!");
                }
            }
            
            Debug.Log("[TaskListUI] Đã tạo xong danh sách UI.");

            _lastDisplayedSec = -1;
            UpdateCounter();
        }

        private void HandleTaskCompleted(GameTaskObject completedTask)
        {
            if (completedTask != null)
            {
                completedTask.MarkComplete();

                if (_entries.TryGetValue(completedTask, out var entryUI))
                {
                    entryUI.MarkAsCompleted();
                }
                else
                {
                    foreach (var kvp in _entries)
                    {
                        if (kvp.Key != null && !string.IsNullOrEmpty(kvp.Key.displayName) &&
                            string.Equals(kvp.Key.displayName, completedTask.displayName, System.StringComparison.OrdinalIgnoreCase))
                        {
                            kvp.Key.MarkComplete();
                            kvp.Value?.MarkAsCompleted();
                            break;
                        }
                    }
                }
            }
            _lastDisplayedSec = -1;
            UpdateCounter();
        }

        private void HandleTaskReopened(GameTaskObject reopenedTask)
        {
            if (reopenedTask != null && _entries.TryGetValue(reopenedTask, out TaskEntryUI entryUI))
                entryUI.MarkAsOpen();
            _lastDisplayedSec = -1;
            UpdateCounter();
        }

        private void HandleAllTasksCompleted()
        {
            _lastDisplayedSec = -1;
            UpdateCounter();
        }

        private void HandleActChanged(MatchAct newAct)
        {
            _lastDisplayedSec = -1;
            UpdateActHeader();
            UpdateCounter();
        }

        private void UpdateActHeader()
        {
            if (_taskManager != null && actTitleText != null)
            {
                actTitleText.text = _taskManager.GetActTitle(_taskManager.CurrentAct);
            }
        }

        private void UpdateCounter()
        {
            if (_taskManager == null) return;

            // Định dạng thời gian đếm ngược mm:ss (Chỉ cập nhật string khi số giây, tiến độ hoặc trạng thái đóng/mở thay đổi -> Tối ưu FPS)
            float remaining = _taskManager.MatchTimer;
            int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(remaining));
            int completed = _taskManager.CompletedTasks;
            int total = _taskManager.RequiredTotalTasks;
            MatchAct currentAct = _taskManager.CurrentAct;

            if (totalSeconds == _lastDisplayedSec &&
                completed == _lastDisplayedCompleted &&
                total == _lastDisplayedTotal &&
                currentAct == _lastDisplayedAct &&
                _isExpanded == _lastExpandedTextState)
            {
                return;
            }

            _lastDisplayedSec = totalSeconds;
            _lastDisplayedCompleted = completed;
            _lastDisplayedTotal = total;
            _lastDisplayedAct = currentAct;
            _lastExpandedTextState = _isExpanded;

            int min = totalSeconds / 60;
            int sec = totalSeconds % 60;
            string timeStr = $"{min:D2}:{sec:D2}";

            if (timerText != null)
            {
                timerText.text = $"{timeStr}  <size=85%><color=#8492A6>[Tab] {(_isExpanded ? "Ẩn" : "Hiện")}</color></size>";
            }

            if (counterText != null)
            {
                if (timerText == null)
                {
                    counterText.text = $"[HỒI {(int)currentAct}/4]  ⏱️ {timeStr}  [Tab]";
                }
                else
                {
                    counterText.text = $"{completed}/{total} Mục tiêu đã hoàn thành";
                }
            }

            if (progressBarFill != null)
            {
                float ratio = total > 0 ? Mathf.Clamp01((float)completed / total) : 0f;
                if (progressBarFill.type == Image.Type.Filled && progressBarFill.sprite != null)
                {
                    progressBarFill.fillAmount = ratio;
                }
                else
                {
                    Vector3 s = progressBarFill.rectTransform.localScale;
                    s.x = Mathf.Max(0.02f, ratio);
                    progressBarFill.rectTransform.localScale = s;
                }
            }

            if (actTitleText != null)
            {
                actTitleText.text = _taskManager.GetActTitle(currentAct);
            }
        }
    }
}
