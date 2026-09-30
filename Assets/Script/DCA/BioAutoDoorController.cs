using System.Collections;
using UnityEngine;
using Fusion;
using OUTBREAK.Core;
using OUTBREAK.Game;

namespace OUTBREAK.DCA
{
    /// <summary>
    /// Điều khiển Bio_AutoDoor – cửa 1 tấm trượt theo trục Y (localPosition.y).
    /// Chuyển động do Animator đảm nhiệm (clip Closed: Y 2.78→0, clip Open: Y 0→2.78).
    ///
    /// BẢO VỆ XZ: Script cache localPosition.x và localPosition.z lúc Awake,
    /// restore sau mỗi frame để Animation Clip không bao giờ dịch chuyển cửa theo X/Z,
    /// dù clip có bị record nhầm hay không.
    ///
    /// Mỗi Bio_AutoDoor instance giữ nguyên vị trí XZ đã bố trí sẵn trong Scene.
    /// </summary>
    public class BioAutoDoorController : NetworkBehaviour
    {
        // ─── Inspector ────────────────────────────────────────────────────────────

        [Header("Door Info")]
        [Tooltip("Tên hiển thị trên nút bấm DCA Dashboard")]
        [SerializeField] private string doorDisplayName = "Bio Door";

        [Header("Animator Setup (BẮT BUỘC)")]
        [Tooltip("Animator gắn trên Bio_AutoDoor – đính kèm Bio_AutoDoor Controller")]
        [SerializeField] private Animator doorAnimator;

        [Tooltip("Tên Trigger 'Close' trong Animator Controller")]
        [SerializeField] private string triggerClose = "Close";

        [Tooltip("Tên Trigger 'Open' trong Animator Controller")]
        [SerializeField] private string triggerOpen = "Open";

        [Header("Timing")]
        [Tooltip("Giây cửa đóng trước khi tự mở lại")]
        [SerializeField] private float lockdownDuration = 45f;

        [Tooltip("Cooldown chống spam sau khi mở lại")]
        [SerializeField] private float actionCooldown = 15f;

        [Header("Audio (Tùy chọn)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip sfxClose;
        [SerializeField] private AudioClip sfxOpen;

        // ─── Cache vị trí XZ gốc của từng cửa ───────────────────────────────────
        // Lưu lại X và Z lúc Awake; restore mỗi LateUpdate để Animator
        // không bao giờ được dịch cửa ra khỏi vị trí đã bố trí trong Scene.
        private float _originX;
        private float _originZ;
        private bool  _originCached;

        // ─── Networked State ──────────────────────────────────────────────────────

        /// <summary>true = cửa đang đóng/khóa</summary>
        [Networked] public NetworkBool NetworkedIsClosed { get; set; }

        /// <summary>Giây còn lại cho đến khi tự mở</summary>
        [Networked] public float NetworkedRemainingTimer { get; set; }

        /// <summary>Giây cooldown sau khi mở lại</summary>
        [Networked] public float NetworkedCooldownTimer { get; set; }

        // ─── Local State (Editor / Offline Test) ─────────────────────────────────

        private bool   _localIsClosed;
        private float  _localRemainingTimer;
        private float  _localCooldownTimer;

        // ─── Properties ──────────────────────────────────────────────────────────

        public string DoorDisplayName      => doorDisplayName;

        /// <summary>Cửa có đang đóng không?</summary>
        public bool IsClosed
            => (Object != null && Object.IsValid) ? (bool)NetworkedIsClosed : _localIsClosed;

        /// <summary>Giây còn lại trước khi tự mở</summary>
        public float RemainingLockdownTime
            => (Object != null && Object.IsValid) ? NetworkedRemainingTimer : _localRemainingTimer;

        /// <summary>Giây cooldown còn lại</summary>
        public float RemainingCooldown
            => (Object != null && Object.IsValid) ? NetworkedCooldownTimer : _localCooldownTimer;

        /// <summary>Có thể đóng cửa không (không đóng + không cooldown)</summary>
        public bool CanLockdown => !IsClosed && RemainingCooldown <= 0f;

        // ─── Unity Lifecycle ──────────────────────────────────────────────────────

        private void Awake()
        {
            // Tự lấy Animator nếu chưa gán
            if (doorAnimator == null)
                doorAnimator = GetComponent<Animator>();
            if (doorAnimator == null)
                doorAnimator = GetComponentInChildren<Animator>();

            // Tắt Root Motion – đảm bảo Animator không dịch chuyển theo animation root
            if (doorAnimator != null)
                doorAnimator.applyRootMotion = false;

            // Cache X và Z gốc của cửa này (mỗi instance có giá trị riêng)
            _originX      = transform.localPosition.x;
            _originZ      = transform.localPosition.z;
            _originCached = true;
        }

        /// <summary>
        /// LateUpdate chạy SAU khi Animator đã cập nhật localPosition.
        /// Restore X và Z về giá trị gốc → chỉ Y do Animator kiểm soát.
        /// </summary>
        private void LateUpdate()
        {
            if (!_originCached) return;

            Vector3 pos = transform.localPosition;
            // Chỉ restore nếu X hoặc Z bị lệch (tránh ghi mỗi frame không cần thiết)
            if (pos.x != _originX || pos.z != _originZ)
            {
                transform.localPosition = new Vector3(_originX, pos.y, _originZ);
            }
        }

        // ─── Fusion Callbacks ─────────────────────────────────────────────────────

        public override void Spawned()
        {
            // Đồng bộ trạng thái ngay khi vừa spawn vào mạng
            ApplyAnimatorState(IsClosed);
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            if (NetworkedIsClosed)
            {
                NetworkedRemainingTimer -= Runner.DeltaTime;
                if (NetworkedRemainingTimer <= 0f)
                {
                    // Hết 45s → tự mở lại
                    NetworkedIsClosed      = false;
                    NetworkedRemainingTimer = 0f;
                    NetworkedCooldownTimer  = actionCooldown;
                    RPC_SyncOpenSound();
                    Debug.Log($"[BioAutoDoor:{doorDisplayName}] Hết {lockdownDuration}s → Tự động MỞ lại.");
                }
            }
            else if (NetworkedCooldownTimer > 0f)
            {
                NetworkedCooldownTimer -= Runner.DeltaTime;
                if (NetworkedCooldownTimer < 0f) NetworkedCooldownTimer = 0f;
            }
        }

        public override void Render()
        {
            // Client cập nhật Animator theo biến networked mỗi frame render
            ApplyAnimatorState(NetworkedIsClosed);
        }

        // ─── Local (Offline / Editor) Update ─────────────────────────────────────

        private void Update()
        {
            // Chỉ chạy khi không có Fusion
            if (Object != null && Object.IsValid) return;

            if (_localIsClosed)
            {
                _localRemainingTimer -= Time.deltaTime;
                if (_localRemainingTimer <= 0f)
                {
                    _localIsClosed       = false;
                    _localRemainingTimer = 0f;
                    _localCooldownTimer  = actionCooldown;
                    PlaySFX(false);
                    ApplyAnimatorState(false);
                    Debug.Log($"[BioAutoDoor:{doorDisplayName}] Hết {lockdownDuration}s → Tự động MỞ lại (Local).");
                }
            }
            else if (_localCooldownTimer > 0f)
            {
                _localCooldownTimer -= Time.deltaTime;
                if (_localCooldownTimer < 0f) _localCooldownTimer = 0f;
            }
            else
            {
                ApplyAnimatorState(false);
            }
        }

        // ─── Public API – DCA Button gọi ─────────────────────────────────────────

        /// <summary>
        /// DCA Dashboard gọi hàm này khi nhấn nút Bio Door.
        /// Tự kiểm tra Role + Cooldown trước khi thực thi.
        /// </summary>
        public void RequestLockdownFromDCA()
        {
            if (IsClosed)
            {
                Debug.LogWarning($"[BioAutoDoor:{doorDisplayName}] Cửa đang đóng, bỏ qua lệnh.");
                return;
            }

            if (RemainingCooldown > 0f)
            {
                Debug.LogWarning($"[BioAutoDoor:{doorDisplayName}] Còn cooldown {RemainingCooldown:F1}s.");
                return;
            }

            if (Object != null && Object.IsValid)
            {
                RPC_RequestClose();
            }
            else
            {
                // Offline / Editor test
                _localIsClosed       = true;
                _localRemainingTimer = lockdownDuration;
                PlaySFX(true);
                ApplyAnimatorState(true);
                Debug.Log($"[BioAutoDoor:{doorDisplayName}] ĐÃ ĐÓNG CỬA (Local). Tự mở sau {lockdownDuration}s.");
            }
        }

        // ─── Fusion RPC ───────────────────────────────────────────────────────────

        /// <summary>Client → StateAuthority: yêu cầu đóng cửa</summary>
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestClose()
        {
            if (NetworkedIsClosed || NetworkedCooldownTimer > 0f) return;

            NetworkedIsClosed       = true;
            NetworkedRemainingTimer = lockdownDuration;
            RPC_SyncCloseSound();
            Debug.Log($"[BioAutoDoor:{doorDisplayName}] StateAuthority: ĐÓNG CỬA trong {lockdownDuration}s.");
        }

        /// <summary>StateAuthority → All: phát âm thanh đóng</summary>
        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_SyncCloseSound() => PlaySFX(true);

        /// <summary>StateAuthority → All: phát âm thanh mở</summary>
        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_SyncOpenSound() => PlaySFX(false);

        // ─── Helpers ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Kích hoạt đúng Trigger trên Animator.
        /// Closed = true  → trigger "Close" (clip Y 2.78 → 0 xuống khóa)
        /// Closed = false → trigger "Open"  (clip Y 0 → 2.78 kéo lên)
        /// </summary>
        private void ApplyAnimatorState(bool closed)
        {
            if (doorAnimator == null) return;

            if (closed)
            {
                if (!string.IsNullOrEmpty(triggerClose))
                    doorAnimator.SetTrigger(triggerClose);
            }
            else
            {
                if (!string.IsNullOrEmpty(triggerOpen))
                    doorAnimator.SetTrigger(triggerOpen);
            }
        }

        private void PlaySFX(bool closed)
        {
            if (audioSource == null) return;
            AudioClip clip = closed ? sfxClose : sfxOpen;
            if (clip != null) audioSource.PlayOneShot(clip);
        }
    }
}
