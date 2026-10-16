using UnityEngine;
using Outbreak.Interaction;
using Outbreak.Game;
using OUTBREAK.Game;

namespace Outbreak.WireTask
{
    /// <summary>
    /// Gắn lên GameObject chứa E-Box.glb (cùng với GameTaskObject).
    /// Khi người chơi (Survivor hoặc DCA) lại gần và bấm E:
    ///   → Hiện WireCanvas cục bộ, khoá input di chuyển / camera.
    ///   → Khi hoàn thành nối dây → gọi GameTaskObject.ReportComplete().
    ///
    /// Dùng MonoBehaviour + IInteractable trực tiếp (không phải NetworkInteractableObject)
    /// để đảm bảo OnInteract luôn chạy trên client đang bấm E — giống pattern
    /// CraftingStationInteractable trong PlayerInteractionDetector.TriggerInteract().
    /// </summary>
    [RequireComponent(typeof(GameTaskObject))]
    public class EBoxInteraction : MonoBehaviour, IInteractable
    {
        // ── Inspector ─────────────────────────────────────────────────────
        [Header("Wire Task UI")]
        [Tooltip("Kéo WireTaskUI component (trên WireCanvas) vào đây")]
        [SerializeField] private WireTaskUI wireTaskUI;

        [Header("Interaction Settings")]
        [Tooltip("Prompt hiển thị khi người chơi đến gần E-Box")]
        [SerializeField] private string customPrompt = "Nối Dây Điện";

        [Tooltip("Khoảng cách tối đa để tương tác (metre)")]
        [SerializeField] private float interactionDistance = 3.0f;

        // ── IInteractable Properties ──────────────────────────────────────
        public InteractType InteractionType => InteractType.Instant;
        public float HoldDuration           => 0f;

        // ── Public State & Events ─────────────────────────────────────────
        public bool IsFixed => _taskDone;
        public event System.Action<EBoxInteraction, bool> OnEBoxFixedStateChanged;

        // ── Private ───────────────────────────────────────────────────────
        private GameTaskObject _taskObj;
        private bool           _taskDone = false;

        // ─────────────────────────────────────────────────────────────────

        private void Awake()
        {
            _taskObj = GetComponent<GameTaskObject>();
            if (GetComponent<WireTaskManager>() == null)
            {
                gameObject.AddComponent<WireTaskManager>();
            }
        }

        public void SetFixedState(bool isFixed)
        {
            if (_taskDone == isFixed) return;
            _taskDone = isFixed;
            OnEBoxFixedStateChanged?.Invoke(this, _taskDone);
        }

        public void SabotageEBox()
        {
            SetFixedState(false);
            var myManager = GetComponent<WireTaskManager>();
            if (myManager != null)
            {
                myManager.ResetTask();
            }
            Debug.Log($"<color=#FF5555>[EBoxInteraction] {gameObject.name} đã bị phá hoại!</color>");
        }

        // ── IInteractable ─────────────────────────────────────────────────

        public string GetInteractionPrompt(PlayerController player)
        {
            var state = player != null ? player.GetComponent<PlayerState>() : null;
            bool isInfected = (state != null && state.IsNetworkReady && state.IsInfected);

            if (isInfected)
            {
                if (_taskDone) return "[E] Phá Hoại Hộp Điện";
                return "Hộp điện đã hỏng";
            }

            if (_taskDone)
                return "E-Box đã hoạt động tốt ✓";

            return $"[E] {customPrompt}";
        }

        public bool CanInteract(PlayerController player)
        {
            if (player == null) return false;

            var state = player.GetComponent<PlayerState>();
            bool isInfected = (state != null && state.IsNetworkReady && state.IsInfected);

            if (isInfected)
            {
                // Infected chỉ có thể phá hoại khi E-Box đang chạy tốt
                if (!_taskDone) return false;
            }
            else
            {
                // Survivor / DCA chỉ sửa khi E-Box đang hỏng
                if (_taskDone) return false;

                if (state != null && state.IsNetworkReady)
                {
                    if (!state.IsSurvivor && !state.IsDCA)
                        return false;
                }
            }

            // Kiểm tra khoảng cách (dùng collider gần nhất nếu có)
            float dist = GetDistanceToPlayer(player);
            return dist <= interactionDistance;
        }

        public void OnInteract(PlayerController player)
        {
            if (!CanInteract(player)) return;

            var state = player != null ? player.GetComponent<PlayerState>() : null;
            bool isInfected = (state != null && state.IsNetworkReady && state.IsInfected);

            if (isInfected)
            {
                SabotageEBox();
                return;
            }

            // Survivor / DCA tương tác sửa nối dây:
            // Tìm WireTaskUI nếu chưa gán qua Inspector
            if (wireTaskUI == null)
            {
                wireTaskUI = Object.FindFirstObjectByType<WireTaskUI>(FindObjectsInactive.Include);
            }

            if (wireTaskUI == null)
            {
                Debug.LogError("[EBoxInteraction] Không tìm thấy WireTaskUI trong scene! " +
                               "Hãy gán WireTaskUI vào Inspector hoặc đảm bảo WireCanvas có trong scene.");
                return;
            }

            // Mở WireCanvas cục bộ cho E-Box này
            wireTaskUI.OpenWireTask(player, this, OnWireTaskCompleted);

            Debug.Log($"[EBoxInteraction] Đã mở WireCanvas độc lập cho {gameObject.name}.");
        }

        public void OnHoldProgress(PlayerController player, float progress) { /* Instant — không dùng */ }

        public void OnCancelInteract(PlayerController player) { /* Instant — không dùng */ }

        // ── Callback khi nhiệm vụ nối dây hoàn thành ─────────────────────

        private void OnWireTaskCompleted()
        {
            if (_taskDone) return;
            _taskDone = true;
            OnEBoxFixedStateChanged?.Invoke(this, true);

            // Báo cáo hoàn thành nhiệm vụ — GameTaskObject.ReportComplete() xử lý
            _taskObj?.ReportComplete();

            Debug.Log("[EBoxInteraction] Nhiệm vụ nối dây hoàn thành! Đã gọi ReportComplete.");
        }

        // ── Helper ────────────────────────────────────────────────────────

        private float GetDistanceToPlayer(PlayerController player)
        {
            Vector3 playerPos = player.transform.position;

            // Dùng collider gần nhất nếu có (giống GeneratorInteractable.CanInteract)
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
