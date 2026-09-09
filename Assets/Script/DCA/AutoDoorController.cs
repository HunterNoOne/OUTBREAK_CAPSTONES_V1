using System.Collections;
using UnityEngine;
using Fusion;

namespace OUTBREAK.DCA
{
    /// <summary>
    /// Điều khiển Cửa Tự Động 2 Cánh (AutoDoor) gồm AutoDoor-Left và AutoDoor-Right.
    /// Tuyệt đối KHÔNG dùng code để tính toán vị trí cửa - toàn bộ chuyển động do Animator đảm nhiệm.
    /// Script này quản lý State, Animator Parameter ("IsClosed"), Bộ đếm thời gian 45s tự mở lại, và Cooldown chống spam.
    /// </summary>
    public class AutoDoorController : NetworkBehaviour
    {
        [Header("Room & Door Info")]
        [Tooltip("Tên phòng hoặc mã nhận diện cửa (ví dụ: Room_LabA, Room_MainHall)")]
        [SerializeField] private string roomName = "Room_Default";
        [SerializeField] private string doorDisplayName = "Cửa Tự Động";

        [Header("Animator Setup (BẮT BUỘC)")]
        [SerializeField] private Animator doorAnimator;
        [Tooltip("Tên tham số bool trong Animator Controller (Mặc định: IsClosed)")]
        [SerializeField] private string closedBoolParam = "IsClosed";

        [Header("Door Leaves Transform (Để kiểm tra Scale và Hierarchy)")]
        [SerializeField] private Transform doorLeft;
        [SerializeField] private Transform doorRight;

        [Header("DCA Control & Timing Settings")]
        [Tooltip("Thời gian cửa đóng tự động trước khi tự mở lại (45 giây theo yêu cầu)")]
        [SerializeField] private float lockdownDuration = 45f;
        [Tooltip("Thời gian hồi chiêu sau khi cửa mở trước khi có thể đóng tiếp (chống spam)")]
        [SerializeField] private float actionCooldown = 15f;

        [Header("Audio SFX (Tùy chọn)")]
        [SerializeField] private AudioSource doorAudioSource;
        [SerializeField] private AudioClip closeSFX;
        [SerializeField] private AudioClip openSFX;

        // Trạng thái mạng Fusion
        [Networked] public NetworkBool NetworkedIsClosed { get; set; }
        [Networked] public float NetworkedRemainingTimer { get; set; }
        [Networked] public float NetworkedCooldownTimer { get; set; }

        // Trạng thái Local (cho test offline / Editor không qua Network)
        private bool localIsClosed = false;
        private float localRemainingTimer = 0f;
        private float localCooldownTimer = 0f;

        public string RoomName => roomName;
        public string DoorDisplayName => doorDisplayName;
        public bool IsClosed => (Object != null && Object.IsValid) ? (bool)NetworkedIsClosed : localIsClosed;
        public float RemainingLockdownTime => (Object != null && Object.IsValid) ? NetworkedRemainingTimer : localRemainingTimer;
        public float RemainingCooldown => (Object != null && Object.IsValid) ? NetworkedCooldownTimer : localCooldownTimer;
        public bool CanLockdown => !IsClosed && RemainingCooldown <= 0f;

        private void Awake()
        {
            if (doorAnimator == null)
            {
                doorAnimator = GetComponent<Animator>();
                if (doorAnimator == null)
                    doorAnimator = GetComponentInChildren<Animator>();
            }

            // Tự động tìm kiếm 2 cánh cửa con nếu chưa gán
            if (doorLeft == null)
            {
                var t = transform.Find("AutoDoor-Left");
                if (t != null) doorLeft = t;
            }
            if (doorRight == null)
            {
                var t = transform.Find("AutoDoor-Right");
                if (t != null) doorRight = t;
            }
        }

        public override void Spawned()
        {
            UpdateAnimatorState(IsClosed);
        }

        private void Update()
        {
            // Xử lý đếm ngược khi chạy Local (không nối mạng Fusion)
            if (Object == null || !Object.IsValid)
            {
                UpdateTimersLocal(Time.deltaTime);
                UpdateAnimatorState(localIsClosed);
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            // Xử lý đếm ngược khi chạy Server / StateAuthority Fusion
            if (NetworkedIsClosed)
            {
                NetworkedRemainingTimer -= Runner.DeltaTime;
                if (NetworkedRemainingTimer <= 0f)
                {
                    // Hết 45s: Tự động mở lại cửa!
                    NetworkedIsClosed = false;
                    NetworkedRemainingTimer = 0f;
                    NetworkedCooldownTimer = actionCooldown;
                    RPC_PlaySound(false);
                    Debug.Log($"[AutoDoor {doorDisplayName}] Hết 45 giây -> Cửa tự động MỞ lại!");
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
            // Cập nhật Animator trên client theo biến Networked
            UpdateAnimatorState(NetworkedIsClosed);
        }

        private void UpdateTimersLocal(float dt)
        {
            if (localIsClosed)
            {
                localRemainingTimer -= dt;
                if (localRemainingTimer <= 0f)
                {
                    localIsClosed = false;
                    localRemainingTimer = 0f;
                    localCooldownTimer = actionCooldown;
                    PlayLocalSFX(false);
                    Debug.Log($"[AutoDoor {doorDisplayName}] Hết 45 giây -> Cửa tự động MỞ lại (Local)!");
                }
            }
            else if (localCooldownTimer > 0f)
            {
                localCooldownTimer -= dt;
                if (localCooldownTimer < 0f) localCooldownTimer = 0f;
            }
        }

        /// <summary>
        /// Kích hoạt Animator để đóng/mở cửa. 
        /// Chuyển động vật lý do Animator Controller thực thi.
        /// </summary>
        private void UpdateAnimatorState(bool closed)
        {
            if (doorAnimator != null && !string.IsNullOrEmpty(closedBoolParam))
            {
                doorAnimator.SetBool(closedBoolParam, closed);
            }
        }

        /// <summary>
        /// DCA gọi hàm này từ Dashboard / MiniMap để đóng cửa.
        /// </summary>
        public void RequestToggleLockdownDCA()
        {
            if (IsClosed)
            {
                Debug.LogWarning($"[AutoDoor {doorDisplayName}] Cửa đang trong trạng thái đóng khẩn cấp!");
                return;
            }

            if (RemainingCooldown > 0f)
            {
                Debug.LogWarning($"[AutoDoor {doorDisplayName}] Cửa đang trong Cooldown ({RemainingCooldown:F1}s còn lại)!");
                return;
            }

            // Gửi qua mạng nếu có Fusion
            if (Object != null && Object.IsValid)
            {
                RPC_RequestCloseDoor();
            }
            else
            {
                // Local Editor Test
                localIsClosed = true;
                localRemainingTimer = lockdownDuration;
                PlayLocalSFX(true);
                Debug.Log($"[AutoDoor {doorDisplayName}] DCA ĐÃ ĐÓNG CỬA (Local)! 2 cánh khép lại trong 45 giây.");
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestCloseDoor()
        {
            if (NetworkedIsClosed || NetworkedCooldownTimer > 0f) return;

            NetworkedIsClosed = true;
            NetworkedRemainingTimer = lockdownDuration;
            RPC_PlaySound(true);
            Debug.Log($"[AutoDoor {doorDisplayName}] StateAuthority nhận lệnh: ĐÓNG CỬA trong 45 giây.");
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_PlaySound(bool closed)
        {
            PlayLocalSFX(closed);
        }

        private void PlayLocalSFX(bool closed)
        {
            if (doorAudioSource == null) return;
            AudioClip clip = closed ? closeSFX : openSFX;
            if (clip != null)
            {
                doorAudioSource.PlayOneShot(clip);
            }
        }

        /// <summary>
        /// Kiểm tra và tự động hiệu chỉnh Scale đúng theo yêu cầu thiết kế:
        /// Scale: X = 0.9405777, Y = 6.397819, Z = 3.53
        /// </summary>
        [ContextMenu("Check And Fix Door Leaves Scale")]
        public void CheckAndFixScale()
        {
            Vector3 targetScale = new Vector3(0.9405777f, 6.397819f, 3.53f);
            if (doorLeft != null)
            {
                doorLeft.localScale = targetScale;
                Debug.Log($"[AutoDoor] Đã chuẩn hóa Scale cho AutoDoor-Left: {targetScale}");
            }
            if (doorRight != null)
            {
                doorRight.localScale = targetScale;
                Debug.Log($"[AutoDoor] Đã chuẩn hóa Scale cho AutoDoor-Right: {targetScale}");
            }
        }
    }
}
