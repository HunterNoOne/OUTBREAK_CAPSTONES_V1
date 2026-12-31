using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using Fusion;
using OUTBREAK.Game;
using Outbreak.Game;
using OUTBREAK.UI;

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
        [SerializeField] private float expandedPosX = 28f;

        [Tooltip("Vị trí X (AnchoredPosition.x) khi bảng nhiệm vụ thụt vào lề trái (để lộ nhẹ mép gợi ý [Tab])")]
        [SerializeField] private float collapsedPosX = -325f;

        [Tooltip("Tốc độ trượt đóng/mở bảng nhiệm vụ")]
        [SerializeField] private float slideSpeed = 12f;

        [Tooltip("Mặc định mở sẵn bảng nhiệm vụ khi bắt đầu trận đấu")]
        [SerializeField] private bool startExpanded = true;

        // Design System Palette Tokens (UI_Kit)
        private static readonly Color TokenPanelBg       = new Color(1f, 1f, 1f, 0.94f);        // White tint for UI_Kit panel.png
        private static readonly Color TokenBorderDefault = new Color(0f, 0f, 0f, 0f);
        private static readonly Color TokenTextPrimary   = new Color32(0xE8, 0xE4, 0xD8, 0xFF); // #E8E4D8
        private static readonly Color TokenTextSecondary = new Color32(0x9A, 0xA0, 0xA6, 0xFF); // #9AA0A6
        private static readonly Color TokenTacticalCyan  = new Color32(0xE0, 0xA8, 0x2E, 0xFF); // #E0A82E Amber

        private Dictionary<GameTaskObject, TaskEntryUI> _entries = new Dictionary<GameTaskObject, TaskEntryUI>();
        private CanvasGroup _visibility;
        private Image _panelBackground;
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

            _isExpanded = startExpanded;
            _lastExpandedTextState = _isExpanded;
            if (drawerRectTransform != null)
            {
                Vector2 pos = drawerRectTransform.anchoredPosition;
                pos.x = _isExpanded ? expandedPosX : collapsedPosX;
                drawerRectTransform.anchoredPosition = pos;
            }

            // Áp dụng UI_Kit panel.png từ OutbreakUITheme
            var theme = OutbreakUITheme.Load();
            _panelBackground = GetComponent<Image>();
            if (_panelBackground != null)
            {
                if (theme != null && theme.panel != null)
                {
                    _panelBackground.sprite = theme.panel;
                    _panelBackground.type = Image.Type.Sliced;
                }
                _panelBackground.color = TokenPanelBg;
                _panelBackground.raycastTarget = false;
            }

            var outline = GetComponent<Outline>();
            if (outline != null)
            {
                outline.enabled = false;
            }

            // Tự động liên kết thanh tiến độ (Header_Divider) nếu chưa gán trên Inspector
            if (progressBarFill == null && counterText != null)
            {
                var divider = counterText.transform.Find("Header_Divider");
                if (divider != null)
                    progressBarFill = divider.GetComponent<Image>();
            }

            if (progressBarFill != null)
            {
                progressBarFill.color = TokenTacticalCyan;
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
                counterText.color = TokenTacticalCyan;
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
            if (_lastVisibleState == visible)
                return;

            _lastVisibleState = visible;
            if (_visibility != null)
            {
                _visibility.alpha = visible ? 1f : 0f;
                _visibility.interactable = visible;
                _visibility.blocksRaycasts = false;
            }

            if (_panelBackground != null)
            {
                _panelBackground.enabled = visible;
            }

            for (int i = 0; i < transform.childCount; i++)
            {
                transform.GetChild(i).gameObject.SetActive(visible);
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
            List<GameTaskObject> initialTasks = !_taskManager.IsPhaseMode
                ? _taskManager.GetTasksForCurrentAct()
                : _taskManager.ActiveTasks;
            if ((initialTasks == null || initialTasks.Count == 0) && _taskManager.ActiveTasks != null)
                initialTasks = _taskManager.ActiveTasks;

            if (initialTasks != null && initialTasks.Count > 0)
            {
                Debug.Log($"[TaskListUI] TaskManager đã có {initialTasks.Count} tasks, gọi HandleTasksActivated ngay lập tức!");
                HandleTasksActivated(initialTasks);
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

            List<GameTaskObject> tasksToDisplay = activeTasks;
            if (_taskManager != null && !_taskManager.IsPhaseMode)
            {
                var actTasks = _taskManager.GetTasksForCurrentAct();
                if (actTasks != null && actTasks.Count > 0)
                    tasksToDisplay = actTasks;
            }

            if (tasksToDisplay == null) return;

            // Tạo UI mới
            foreach (var task in tasksToDisplay)
            {
                if (task == null) continue;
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
                timerText.text = $"{timeStr}  <size=80%><color=#38BDF8>[Tab] {(_isExpanded ? "Hide" : "Show")}</color></size>";
            }

            if (counterText != null)
            {
                if (timerText == null)
                {
                    counterText.text = $"[ACT {(int)currentAct}/4]  ⏱️ {timeStr}  [Tab]";
                }
                else
                {
                    counterText.text = $"DIRECTIVE  <color=#38BDF8>[ {completed}/{total} ]</color>";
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
