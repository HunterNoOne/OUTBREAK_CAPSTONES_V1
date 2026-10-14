using System.Collections;
using UnityEngine;
using Outbreak.Interaction;
using OUTBREAK.DCA;
using OUTBREAK.Game;

namespace Outbreak.PasswordDoor
{
    /// <summary>
    /// Gắn lên Prefab DoorPasswordBoard (Cube hoặc Empty GameObject).
    /// Kéo prefab này làm con của bất kỳ LAB3_Door... (ví dụ: LAB3_Door_11_HUB.001).
    /// 
    /// - Cả 3 role (Survivor, DCA, Infected) đều có thể tiếp cận và bấm E để nhập mật khẩu.
    /// - Khi nhập đúng 4 chữ số theo mã Morse gợi ý, cửa tương ứng (Bio_AutoDoor_Open) sẽ mở ngay lập tức.
    /// - Chỉ mở đúng cửa gắn script này, không mở các cửa khác.
    /// </summary>
    public class DoorPasswordBoard : MonoBehaviour, IInteractable
    {
        [Header("Target Door References")]
        [Tooltip("BioAutoDoorController của cửa cần mở. Để trống sẽ tự động tìm trên GameObject cha.")]
        [SerializeField] private BioAutoDoorController targetDoorController;

        [Tooltip("Animator của cửa. Để trống sẽ tự động tìm trên cửa.")]
        [SerializeField] private Animator targetDoorAnimator;

        [Header("Interaction Settings")]
        [SerializeField] private string interactionPrompt = "Nhập Mật Khẩu Cửa";
        [SerializeField] private float maxInteractDistance = 3.0f;

        [Header("Audio (Tùy chọn)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip sfxSuccess;
        [SerializeField] private AudioClip sfxWrong;

        // Mã Morse chuẩn cho các chữ số từ 0 - 9
        public static readonly string[] MorseDigits = new string[10]
        {
            "- - - - -", // 0
            "• - - - -", // 1
            "• • - - -", // 2
            "• • • - -", // 3
            "• • • • -", // 4
            "• • • • •", // 5
            "- • • • •", // 6
            "- - • • •", // 7
            "- - - • •", // 8
            "- - - - •"  // 9
        };

        private string _targetPassword = "";
        private string[] _morseCodes = new string[4];
        private bool _isUnlocked = false;

        public string TargetPassword => _targetPassword;
        public string[] MorseCodes => _morseCodes;
        public bool IsUnlocked => _isUnlocked;

        /// <summary>
        /// Cửa có đang đóng hay không.
        /// Khi mới vào game, cửa luôn MỞ YÊN.
        /// Chỉ khi DCA nhấn nút đóng cửa (targetDoorController.IsClosed = true) thì mới tính là đóng.
        /// </summary>
        public bool IsDoorCurrentlyClosed
        {
            get
            {
                if (targetDoorController != null)
                    return targetDoorController.IsClosed;
                return !_isUnlocked;
            }
        }

        // ── IInteractable Implementation ──────────────────────────────────────────
        public InteractType InteractionType => InteractType.Instant;
        public float HoldDuration => 0f;

        public string GetInteractionPrompt(PlayerController player)
        {
            if (!IsDoorCurrentlyClosed) return "Cửa đang mở ✓";
            return $"[E] {interactionPrompt}";
        }

        public bool CanInteract(PlayerController player)
        {
            if (IsWaitingForPhase) return false;

            // Chỉ tương tác mở bảng mã khi cửa đang bị đóng (DCA đã đóng)
            return IsDoorCurrentlyClosed;
        }

        /// <summary>
        /// Cửa là nhiệm vụ của 1 giai đoạn (VD: Kho Mật) nhưng chưa tới giai đoạn đó.
        /// Mở sớm thì task không bao giờ được tính → trận bị kẹt, nên chặn nhập mã.
        /// </summary>
        private bool IsWaitingForPhase
        {
            get
            {
                return TryGetComponent(out Outbreak.Game.GameTaskObject task) && !task.IsTaskActive;
            }
        }

        public void OnInteract(PlayerController player)
        {
            if (!IsDoorCurrentlyClosed) return;
            OpenPasswordCanvas(player);
        }

        public void OnHoldProgress(PlayerController player, float progress) { }
        public void OnCancelInteract(PlayerController player) { }

        // ── Unity Lifecycle ───────────────────────────────────────────────────────

        private void Awake()
        {
            // Tự động tìm BioAutoDoorController trên cha nếu chưa gán
            if (targetDoorController == null)
            {
                targetDoorController = GetComponentInParent<BioAutoDoorController>();
                if (targetDoorController == null)
                    targetDoorController = GetComponentInChildren<BioAutoDoorController>();
            }

            // Tự động tìm Animator nếu chưa gán
            if (targetDoorAnimator == null)
            {
                if (targetDoorController != null)
                    targetDoorAnimator = targetDoorController.GetComponent<Animator>();
                if (targetDoorAnimator == null)
                    targetDoorAnimator = GetComponentInParent<Animator>();
                if (targetDoorAnimator == null)
                    targetDoorAnimator = GetComponentInChildren<Animator>();
            }

            // Đảm bảo có Collider để PlayerInteractionDetector quét được
            var col = GetComponent<Collider>();
            if (col == null)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                box.size = new Vector3(1f, 1f, 1f);
                box.isTrigger = true;
            }

            UpdatePasswordFromDoor();
        }

        /// <summary>
        /// Đồng bộ mật mã mới nhất từ BioAutoDoorController (đồng bộ qua mạng Fusion)
        /// hoặc tự tạo mật mã ngẫu nhiên mới nếu không gắn trên controller.
        /// Đảm bảo mỗi trận mới 100% đổi sang mật mã khác nhau.
        /// </summary>
        public void UpdatePasswordFromDoor()
        {
            if (targetDoorController != null && targetDoorController.PasswordCode >= 0)
            {
                _targetPassword = targetDoorController.PasswordCode.ToString("D4");
            }
            else if (string.IsNullOrEmpty(_targetPassword))
            {
                int d0 = Random.Range(0, 10);
                int d1 = Random.Range(0, 10);
                int d2 = Random.Range(0, 10);
                int d3 = Random.Range(0, 10);

                while (d0 == d1 && d1 == d2 && d2 == d3)
                {
                    d3 = Random.Range(0, 10);
                }

                _targetPassword = $"{d0}{d1}{d2}{d3}";
            }

            _morseCodes = new string[4];
            for (int i = 0; i < 4; i++)
            {
                int digit = _targetPassword[i] - '0';
                _morseCodes[i] = MorseDigits[digit];
            }
        }

        // ── Trigger Zone Backup (Đảm bảo 100% bấm E là mở UI) ─────────────────────

        private void OnTriggerStay(Collider other)
        {
            if (!IsDoorCurrentlyClosed) return;

            // Kiểm tra xem đối tượng có phải là người chơi không
            var player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;

            // Chỉ xử lý phím E trên máy của người chơi đó (Local Player)
            if (player.Object != null && player.Object.IsValid && !player.HasInputAuthority)
                return;

            bool ePressed = false;
            try
            {
                if (UnityEngine.InputSystem.Keyboard.current != null)
                    ePressed = UnityEngine.InputSystem.Keyboard.current.eKey.wasPressedThisFrame;
            }
            catch { }

            if (!ePressed)
            {
                try { ePressed = Input.GetKeyDown(KeyCode.E); } catch { }
            }

            if (ePressed)
            {
                OpenPasswordCanvas(player);
            }
        }

        // ── Mở Canvas ─────────────────────────────────────────────────────────────

        public void OpenPasswordCanvas(PlayerController player)
        {
            if (!IsDoorCurrentlyClosed || IsWaitingForPhase) return;

            // Luôn cập nhật mã mới nhất từ cửa trước khi mở canvas
            UpdatePasswordFromDoor();

            if (PasswordDoorUI.Instance == null)
            {
                PasswordDoorUI.Instance = Object.FindFirstObjectByType<PasswordDoorUI>(FindObjectsInactive.Include);
            }

            if (PasswordDoorUI.Instance != null)
            {
                PasswordDoorUI.Instance.Open(player, this);
            }
            else
            {
                Debug.LogError("[DoorPasswordBoard] Không tìm thấy PasswordDoorCanvas trong Scene! Hãy thêm PasswordDoorCanvas vào Scene.");
            }
        }

        // ── Mở Cửa Khi Giải Mã Đúng ──────────────────────────────────────────────

        public void UnlockDoor()
        {
            _isUnlocked = true;

            // Mở đúng cửa này thông qua BioAutoDoorController (Đồng bộ qua Fusion RPC)
            if (targetDoorController != null)
            {
                targetDoorController.RequestOpenDoor();
            }
            // Fallback nếu cửa chỉ dùng Animator đơn thuần
            else if (targetDoorAnimator != null)
            {
                targetDoorAnimator.enabled = true;
                targetDoorAnimator.SetTrigger("Open");
                targetDoorAnimator.Play("Bio_AutoDoor_Open");
            }

            if (audioSource != null && sfxSuccess != null)
            {
                audioSource.PlayOneShot(sfxSuccess);
            }

            // Nếu cửa này là 1 nhiệm vụ (VD: "Mở Kho Mật" ở Giai đoạn 2) → báo hoàn thành.
            if (TryGetComponent(out Outbreak.Game.GameTaskObject task))
                task.ReportComplete();

            Debug.Log($"[DoorPasswordBoard] Mật khẩu chính xác! ĐÃ MỞ CỬA: {(targetDoorController != null ? targetDoorController.name : gameObject.name)}");
        }
    }
}
