using UnityEngine;
using Outbreak.Interaction;
using Outbreak.Game;
using OUTBREAK.Game;

namespace Outbreak.CleanWallTask
{
    /// <summary>
    /// Gắn lên GameObject "Dirt Area" (Prefab) cùng với GameTaskObject và BoxCollider.
    /// Yêu cầu nhiệm vụ:
    ///   - Chỉ Role Survivor và DCA mới được tương tác (offline / test scene thì cho phép).
    ///   - Khi người chơi tiến vào Dirt Area và bấm E (Lau Sạch Tường) -> 100% hiện CleanWallCanvas.
    ///   - Khi hoàn thành lau sạch tường -> hoàn thành nhiệm vụ và Dirt Area 100% biến mất.
    ///   - Đồng bộ mạng: Khi nhiệm vụ hoàn thành, Dirt Area biến mất trên tất cả các client.
    /// </summary>
    [RequireComponent(typeof(GameTaskObject))]
    public class DirtAreaInteraction : MonoBehaviour, IInteractable, ILocalClientInteractable
    {
        // ── Inspector Settings ────────────────────────────────────────────
        [Header("Clean Wall UI")]
        [Tooltip("Kéo CleanWallTaskUI (trên CleanWallCanvas) vào đây (nếu để trống script tự tìm)")]
        [SerializeField] private CleanWallTaskUI cleanWallTaskUI;

        [Header("Interaction Settings")]
        [Tooltip("Prompt hiển thị khi người chơi nhìn / lại gần vết bẩn")]
        [SerializeField] private string customPrompt = "Lau Sạch Tường";

        [Tooltip("Khoảng cách tối đa để tương tác (mét)")]
        [SerializeField] private float interactionDistance = 3.5f;

        // ── IInteractable Properties ──────────────────────────────────────
        public InteractType InteractionType => InteractType.Instant;
        public float HoldDuration => 0f;

        // ── Runtime State ─────────────────────────────────────────────────
        private GameTaskObject _taskObj;
        private bool _taskDone = false;
        private PlayerController _playerInTrigger = null;

        // ──────────────────────────────────────────────────────────────────

        private void Awake()
        {
            _taskObj = GetComponent<GameTaskObject>();
        }

        private void OnEnable()
        {
            // Đăng ký nhận sự kiện TaskManager để đồng bộ qua mạng khi bất kỳ ai hoàn thành task
            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTaskCompleted += HandleTaskCompletedNetwork;
            }
        }

        private void OnDisable()
        {
            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTaskCompleted -= HandleTaskCompletedNetwork;
            }
        }

        private void Start()
        {
            // Fallback đăng ký lại nếu TaskManager khởi tạo muộn hơn Awake
            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTaskCompleted -= HandleTaskCompletedNetwork;
                TaskManager.Instance.OnTaskCompleted += HandleTaskCompletedNetwork;
            }
        }

        private void Update()
        {
            if (_taskDone) return;
            if (OUTBREAK.DCA.DCATabletScreenController.BlocksWorldInteraction || QuizUIController.BlocksWorldInteraction) return;

            // Hỗ trợ thêm: Khi người chơi đã tiến vào trong Trigger của Dirt Area và bấm E
            // Đảm bảo 100% luôn phản hồi kể cả khi góc ngắm raycast không trúng tâm
            if (_playerInTrigger != null && CanInteract(_playerInTrigger))
            {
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
                    OnInteract(_playerInTrigger);
                }
            }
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

        // ── ILocalClientInteractable ─────────────────────────────────────
        public void OnLocalInteract(PlayerController player)
        {
            OnInteract(player);
        }

        // ── IInteractable Implementation ──────────────────────────────────

        public string GetInteractionPrompt(PlayerController player)
        {
            if (_taskDone)
                return "Tường đã được lau sạch [OK]";

            // Bỏ qua check active khi TaskManager chưa có (test offline / độc lập)
            if (_taskObj != null && TaskManager.Instance != null && !_taskObj.IsTaskActive)
                return string.Empty;

            // Kiểm tra Mutex Lock nếu có người chơi khác đang lau
            Fusion.PlayerRef localRef = (player != null && player.Runner != null) ? player.Runner.LocalPlayer : Fusion.PlayerRef.None;
            if (_taskObj != null && TaskManager.Instance != null && TaskManager.Instance.IsTaskBeingWorkedByOther(_taskObj, localRef))
            {
                return "Đang có đồng đội dọn dẹp...";
            }

            return $"[E] {customPrompt}";
        }

        public bool CanInteract(PlayerController player)
        {
            if (player == null) return false;
            if (_taskDone) return false;

            // Kiểm tra xem có người chơi khác đang thực hiện task này không
            Fusion.PlayerRef localRef = (player.Runner != null) ? player.Runner.LocalPlayer : Fusion.PlayerRef.None;
            if (_taskObj != null && TaskManager.Instance != null && TaskManager.Instance.IsTaskBeingWorkedByOther(_taskObj, localRef))
            {
                return false;
            }

            // Chỉ Survivor và DCA mới được tương tác.
            // Nếu PlayerState chưa sẵn sàng (offline / test scene độc lập không qua Lobby)
            // thì vẫn cho phép để dễ dàng kiểm tra.
            var state = player.GetComponent<PlayerState>();
            if (state != null && state.IsNetworkReady)
            {
                if (!state.IsSurvivor && !state.IsDCA)
                    return false;
            }

            // Kiểm tra task active từ TaskManager (bỏ qua khi test offline)
            if (_taskObj != null && TaskManager.Instance != null && !_taskObj.IsTaskActive)
                return false;

            // Nếu người chơi đang đứng trong Trigger collider của Dirt Area thì luôn hợp lệ
            if (_playerInTrigger == player)
                return true;

            // Kiểm tra khoảng cách
            float dist = GetDistanceToPlayer(player);
            return dist <= interactionDistance;
        }

        public void OnInteract(PlayerController player)
        {
            if (!CanInteract(player)) return;

            // Tìm CleanWallTaskUI nếu chưa gán Inspector
            if (cleanWallTaskUI == null)
            {
                cleanWallTaskUI = Object.FindFirstObjectByType<CleanWallTaskUI>(FindObjectsInactive.Include);
            }

            if (cleanWallTaskUI == null)
            {
                Debug.LogError("[DirtAreaInteraction] Không tìm thấy CleanWallTaskUI trong scene! " +
                               "Hãy kéo CleanWallTaskUI vào Inspector hoặc đảm bảo CleanWallCanvas có trong scene.");
                return;
            }

            // Chiếm giữ Mutex phiên làm việc của task này
            TaskManager.Instance?.NotifyTaskSession(_taskObj, true);

            // 100% Mở CleanWallCanvas
            cleanWallTaskUI.OpenCleanWallTask(
                player,
                OnCleanWallTaskCompleted,
                () => TaskManager.Instance?.NotifyTaskSession(_taskObj, false)
            );

            Debug.Log("[DirtAreaInteraction] Đã mở CleanWallCanvas cho người chơi.");
        }

        public void OnHoldProgress(PlayerController player, float progress) { /* Dạng Instant - không dùng */ }

        public void OnCancelInteract(PlayerController player) { /* Dạng Instant - không dùng */ }

        // ── Callbacks & Network Sync ──────────────────────────────────────

        private void OnCleanWallTaskCompleted()
        {
            if (_taskDone) return;
            _taskDone = true;

            // Giải phóng Mutex phiên làm việc
            TaskManager.Instance?.NotifyTaskSession(_taskObj, false);

            // Báo cáo hoàn thành nhiệm vụ cho TaskManager
            _taskObj?.ReportComplete();

            // 100% Dirt Area biến mất ngay lập tức
            gameObject.SetActive(false);

            Debug.Log("[DirtAreaInteraction] Nhiệm vụ lau tường hoàn thành! Dirt Area đã biến mất 100%.");
        }

        private void HandleTaskCompletedNetwork(GameTaskObject completedTask)
        {
            // Khi bất kỳ client nào (hoặc Host) hoàn thành task này
            if (completedTask != null && completedTask == _taskObj)
            {
                _taskDone = true;
                TaskManager.Instance?.NotifyTaskSession(_taskObj, false);
                gameObject.SetActive(false);
                Debug.Log($"[DirtAreaInteraction] Task {_taskObj.displayName} đã hoàn thành qua mạng -> Dirt Area ẩn 100%.");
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
                    Vector3 closest = c.ClosestPoint(playerPos);
                    float d = Vector3.Distance(closest, playerPos);
                    if (d < minDist) minDist = d;
                }
            }

            return minDist;
        }
    }
}
