using UnityEngine;
using Outbreak.Interaction;
using Outbreak.Game;
using OUTBREAK.Game;
using OUTBREAK.Core;

namespace Outbreak.DrainCleanTask
{
    /// <summary>
    /// Gắn lên GameObject LAB3_Drain (ví dụ: LAB3_Drain_ARMORY.001,...).
    /// Triển khai IInteractable cho nhiệm vụ Dọn Cống Thoát Khí:
    ///   - Chỉ Role Survivor và DCA mới được tương tác (khi test offline / test scene cho phép).
    ///   - Khi được DrainCleanTaskManager chọn ngẫu nhiên trong trận (IsActiveDrain == true),
    ///     khi lại gần sẽ 100% hiện prompt "[E] Dọn cống thoát khí".
    ///   - Bấm phím E -> 100% mở DrainCleanCanvas.
    ///   - Khi dọn xong rác trong Canvas -> Gọi ReportComplete() báo cáo cho TaskManager và đồng bộ mạng.
    /// </summary>
    public class DrainInteraction : MonoBehaviour, IInteractable, ILocalClientInteractable
    {
        // ── Inspector Settings ────────────────────────────────────────────
        [Header("Drain Clean Task UI")]
        [Tooltip("Kéo DrainCleanTaskUI (trên DrainCleanCanvas) vào đây (nếu để trống script tự tìm)")]
        [SerializeField] private DrainCleanTaskUI drainCleanTaskUI;

        [Header("Interaction Settings")]
        [Tooltip("Prompt hiển thị khi người chơi lại gần nắp cống")]
        [SerializeField] private string customPrompt = "Clean vent drain";

        [Tooltip("Khoảng cách tối đa để tương tác (mét)")]
        [SerializeField] private float interactionDistance = 4.5f;

        [Header("Active State")]
        [Tooltip("Được quản lý bởi DrainCleanTaskManager: chỉ 1 cống được kích hoạt trong mỗi trận")]
        [SerializeField] private bool isActiveDrain = true;

        [SerializeField] private NetworkSessionMutex sessionMutex;

        // ── IInteractable Properties ──────────────────────────────────────
        public InteractType InteractionType => InteractType.Instant;
        public float HoldDuration => 0f;

        private GameTaskObject _taskObj;
        private bool _taskDone = false;
        private PlayerController _playerInTrigger = null;
        private Fusion.PlayerRef _activeSessionPlayer = Fusion.PlayerRef.None;

        public bool IsActiveDrain => isActiveDrain;
        public bool IsTaskDone => _taskDone;

        private void Awake()
        {
            _taskObj = GetComponent<GameTaskObject>();
            if (sessionMutex == null) sessionMutex = GetComponent<NetworkSessionMutex>();

            EnsureTriggerCollider();
        }

        private void EnsureTriggerCollider()
        {
            Collider[] existingColliders = GetComponentsInChildren<Collider>();
            bool hasTrigger = false;

            foreach (var col in existingColliders)
            {
                if (col != null && col.isTrigger)
                {
                    hasTrigger = true;
                    break;
                }
            }

            // Nếu chưa có bất kỳ trigger nào, thêm BoxCollider làm vùng nhận diện
            if (!hasTrigger)
            {
                BoxCollider box = gameObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(3.5f, 2.5f, 3.5f);
                box.center = new Vector3(0f, 0.5f, 0f);
            }
        }

        private void OnEnable()
        {
            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTaskCompleted += HandleTaskCompletedNetwork;
            }
            if (sessionMutex != null)
            {
                sessionMutex.OnLocalSessionLost += HandleLocalSessionLost;
            }
        }

        private void OnDisable()
        {
            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTaskCompleted -= HandleTaskCompletedNetwork;
            }
            if (sessionMutex != null)
            {
                sessionMutex.OnLocalSessionLost -= HandleLocalSessionLost;
            }
            ReleaseSessionMutex();
        }

        private void OnDestroy()
        {
            if (sessionMutex != null)
            {
                sessionMutex.OnLocalSessionLost -= HandleLocalSessionLost;
            }
            ReleaseSessionMutex();
        }

        private void Start()
        {
            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTaskCompleted -= HandleTaskCompletedNetwork;
                TaskManager.Instance.OnTaskCompleted += HandleTaskCompletedNetwork;
            }

            // Tìm sẵn DrainCleanTaskUI
            if (drainCleanTaskUI == null)
            {
                drainCleanTaskUI = Object.FindFirstObjectByType<DrainCleanTaskUI>(FindObjectsInactive.Include);
                if (drainCleanTaskUI == null)
                {
                    GameObject canvasObj = GameObject.Find("DrainCleanCanvas");
                    if (canvasObj != null)
                    {
                        drainCleanTaskUI = canvasObj.GetComponent<DrainCleanTaskUI>();
                    }
                }
            }
        }

        private void Update()
        {
            if (_taskDone || !isActiveDrain) return;

            // Kiểm tra người chơi xung quanh (hỗ trợ cả khi đứng trong trigger hoặc đứng sát cống)
            PlayerController targetPlayer = _playerInTrigger;
            if (targetPlayer == null)
            {
                targetPlayer = FindNearbyPlayer();
            }

            if (targetPlayer != null && CanInteract(targetPlayer))
            {
                if (OUTBREAK.DCA.DCATabletScreenController.BlocksWorldInteraction || QuizUIController.BlocksWorldInteraction) return;
                bool ePressed = false;
                try
                {
                    if (UnityEngine.InputSystem.Keyboard.current != null)
                        ePressed = UnityEngine.InputSystem.Keyboard.current.eKey.wasPressedThisFrame;
                }
                catch { }

                try
                {
                    if (Input.GetKeyDown(KeyCode.E)) ePressed = true;
                }
                catch { }

                if (ePressed)
                {
                    OnInteract(targetPlayer);
                }
            }
        }

        private PlayerController FindNearbyPlayer()
        {
            // Tìm player gần nhất trong bán kính interactionDistance
            PlayerController[] players = Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var pc in players)
            {
                if (pc != null && GetDistanceToPlayer(pc) <= interactionDistance)
                {
                    return pc;
                }
            }
            return null;
        }

        // ── Trigger Zone Detection ────────────────────────────────────────

        private void OnTriggerEnter(Collider other)
        {
            var pc = other.GetComponentInParent<PlayerController>();
            if (pc != null)
            {
                _playerInTrigger = pc;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            var pc = other.GetComponentInParent<PlayerController>();
            if (pc != null && _playerInTrigger == pc)
            {
                _playerInTrigger = null;
            }
        }

        // ── Configuration API ─────────────────────────────────────────────

        /// <summary>
        /// Kích hoạt hoặc vô hiệu hóa điểm cống này (được gọi bởi DrainCleanTaskManager).
        /// </summary>
        public void SetDrainActive(bool active)
        {
            isActiveDrain = active;

            // Kích hoạt GameTaskObject nếu có để TaskManager quản lý
            if (active && _taskObj != null)
            {
                _taskObj.Activate();
            }
        }

        // ── ILocalClientInteractable ─────────────────────────────────────
        public void OnLocalInteract(PlayerController player)
        {
            OnInteract(player);
        }

        // ── IInteractable Implementation ──────────────────────────────────

        public string GetInteractionPrompt(PlayerController player)
        {
            if (_taskDone)
                return "Vent drain cleaned [OK]";

            // Nếu cống này không được chọn trong trận -> không hiện prompt E
            if (!isActiveDrain)
                return string.Empty;

            Fusion.PlayerRef localRef = ResolvePlayerRef(player);
            if (sessionMutex != null && sessionMutex.IsOccupiedByOther(localRef))
            {
                return NetworkSessionMutex.BusyPromptText;
            }
            if (_taskObj != null && TaskManager.Instance != null && TaskManager.Instance.IsTaskBeingWorkedByOther(_taskObj, localRef))
            {
                return "A teammate is cleaning...";
            }

            return $"[E] {customPrompt}";
        }

        public bool CanInteract(PlayerController player)
        {
            if (player == null) return false;
            if (_taskDone) return false;
            if (!isActiveDrain) return false;

            Fusion.PlayerRef localRef = ResolvePlayerRef(player);
            if (sessionMutex != null && sessionMutex.IsOccupiedByOther(localRef))
            {
                return false;
            }
            if (_taskObj != null && TaskManager.Instance != null && TaskManager.Instance.IsTaskBeingWorkedByOther(_taskObj, localRef))
            {
                return false;
            }

            // Kiểm tra Role: Chỉ cấm khi người chơi là Infected
            // (Survivor, DCA, hoặc khi test playmode Unassigned đều được tương tác 100%)
            var state = player.GetComponent<PlayerState>();
            if (state != null && state.IsNetworkReady)
            {
                if (state.IsInfected || state.CurrentRole == PlayerRole.Infected)
                    return false;
            }

            // Nếu người chơi đang đứng trong Trigger collider thì luôn hợp lệ
            if (_playerInTrigger == player)
                return true;

            // Kiểm tra khoảng cách
            float dist = GetDistanceToPlayer(player);
            return dist <= interactionDistance;
        }

        public void OnInteract(PlayerController player)
        {
            if (!CanInteract(player)) return;

            // Tìm DrainCleanTaskUI nếu chưa gán Inspector
            if (drainCleanTaskUI == null)
            {
                drainCleanTaskUI = Object.FindFirstObjectByType<DrainCleanTaskUI>(FindObjectsInactive.Include);
                if (drainCleanTaskUI == null)
                {
                    GameObject canvasObj = GameObject.Find("DrainCleanCanvas");
                    if (canvasObj != null)
                    {
                        drainCleanTaskUI = canvasObj.GetComponent<DrainCleanTaskUI>();
                    }
                }
            }

            if (drainCleanTaskUI == null)
            {
                Debug.LogError("[DrainInteraction] Không tìm thấy DrainCleanTaskUI trong scene! " +
                               "Hãy đảm bảo DrainCleanCanvas có trong Hierarchy và được gắn script DrainCleanTaskUI.");
                return;
            }

            if (sessionMutex != null)
            {
                Fusion.PlayerRef localRef = ResolvePlayerRef(player);
                sessionMutex.RequestAcquire(localRef, granted =>
                {
                    if (!granted)
                    {
                        Outbreak.UI.ItemToastNotificationUI.ShowNotification(NetworkSessionMutex.BusyPromptText);
                        return;
                    }
                    if (!this || _taskDone || !isActiveDrain)
                    {
                        sessionMutex.Release(localRef);
                        return;
                    }
                    _activeSessionPlayer = localRef;
                    OpenDrainUI(player);
                });
                return;
            }

            OpenDrainUI(player);
        }

        private void OpenDrainUI(PlayerController player)
        {
            TaskManager.Instance?.NotifyTaskSession(_taskObj, true);

            drainCleanTaskUI.OpenDrainCleanTask(
                player,
                OnDrainTaskCompleted,
                HandleDrainClosed
            );

            Debug.Log($"[DrainInteraction] Đã mở DrainCleanCanvas tại cống: {gameObject.name}");
        }

        private void HandleDrainClosed()
        {
            TaskManager.Instance?.NotifyTaskSession(_taskObj, false);
            ReleaseSessionMutex();
        }

        private void HandleLocalSessionLost()
        {
            _activeSessionPlayer = Fusion.PlayerRef.None;
            if (drainCleanTaskUI != null && drainCleanTaskUI.IsOpen)
            {
                drainCleanTaskUI.CloseDrainCleanTask();
            }
        }

        private void ReleaseSessionMutex()
        {
            if (sessionMutex != null && _activeSessionPlayer != Fusion.PlayerRef.None)
            {
                Fusion.PlayerRef holder = _activeSessionPlayer;
                _activeSessionPlayer = Fusion.PlayerRef.None;
                sessionMutex.Release(holder);
            }
        }

        private static Fusion.PlayerRef ResolvePlayerRef(PlayerController player)
        {
            if (player == null) return Fusion.PlayerRef.None;
            if (player.Object != null && player.Object.IsValid && player.Object.InputAuthority != Fusion.PlayerRef.None)
                return player.Object.InputAuthority;
            if (player.Runner != null)
                return player.Runner.LocalPlayer;
            return Fusion.PlayerRef.None;
        }

        public void OnHoldProgress(PlayerController player, float progress) { /* Dạng Instant */ }
        public void OnCancelInteract(PlayerController player) { /* Dạng Instant */ }

        // ── Callbacks & Network Sync ──────────────────────────────────────

        private void OnDrainTaskCompleted()
        {
            if (_taskDone) return;
            _taskDone = true;

            TaskManager.Instance?.NotifyTaskSession(_taskObj, false);
            ReleaseSessionMutex();

            // 1. Báo cáo qua DrainCleanTaskManager để kích hoạt tăng tiến độ 0/3 -> 1/3
            if (DrainCleanTaskManager.Instance != null)
            {
                DrainCleanTaskManager.Instance.ReportDrainTaskComplete();
            }
            else
            {
                // 2. Fallback trực tiếp nếu không qua Manager
                GameTaskObject targetTask = _taskObj;
                if (targetTask == null)
                {
                    GameTaskObject[] allTasks = Object.FindObjectsByType<GameTaskObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                    foreach (var t in allTasks)
                    {
                        if (!string.IsNullOrEmpty(t.displayName) && 
                           (t.displayName.IndexOf("cống", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            t.displayName.IndexOf("drain", System.StringComparison.OrdinalIgnoreCase) >= 0))
                        {
                            targetTask = t;
                            break;
                        }
                    }
                }

                if (targetTask != null)
                {
                    targetTask.Activate();
                    targetTask.ReportComplete();
                }

                if (TaskManager.Instance != null)
                {
                    if (targetTask != null) TaskManager.Instance.CompleteTask(targetTask);
                    else TaskManager.Instance.CompleteTask(1);
                }
            }

            Debug.Log($"[DrainInteraction] Cống {gameObject.name} đã được dọn sạch 100%! Tiến độ nhiệm vụ đã tăng (0/3 -> 1/3).");
        }

        private void HandleTaskCompletedNetwork(GameTaskObject completedTask)
        {
            if (completedTask == null) return;

            bool isDrain = (_taskObj != null && completedTask == _taskObj)
                        || (DrainCleanTaskManager.Instance != null && completedTask == DrainCleanTaskManager.Instance.TaskObject)
                        || (!string.IsNullOrEmpty(completedTask.displayName) && (completedTask.displayName.IndexOf("Cống", System.StringComparison.OrdinalIgnoreCase) >= 0 || completedTask.displayName.IndexOf("Drain", System.StringComparison.OrdinalIgnoreCase) >= 0));

            if (isDrain)
            {
                _taskDone = true;
                TaskManager.Instance?.NotifyTaskSession(_taskObj, false);
                ReleaseSessionMutex();
                if (_taskObj != null) _taskObj.MarkComplete();
                Debug.Log($"[DrainInteraction] Task {_taskObj?.displayName} đã hoàn thành qua mạng!");
            }
        }

        // ── Helpers ───────────────────────────────────────────────────────

        private float GetDistanceToPlayer(PlayerController player)
        {
            Vector3 playerPos = player.transform.position;
            Collider[] colliders = GetComponentsInChildren<Collider>();
            float minDist = Vector3.Distance(transform.position, playerPos);

            foreach (var c in colliders)
            {
                if (c != null && c.enabled)
                {
                    Vector3 closest = c.bounds.ClosestPoint(playerPos);
                    float d = Vector3.Distance(closest, playerPos);
                    if (d < minDist) minDist = d;
                }
            }

            return minDist;
        }
    }
}
