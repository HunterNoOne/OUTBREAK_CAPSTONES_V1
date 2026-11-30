using UnityEngine;
using Fusion;
using OUTBREAK.Core;
using OUTBREAK.Game;
using OUTBREAK.DCA;

namespace Outbreak.PasswordDoor
{
    /// <summary>
    /// Bộ quản lý cơ chế Chống Kẹt (Anti-Stuck / Fail-Safe) cho Mini-Game 4 (Mã Morse Kho Mật).
    /// Theo tài liệu thiết kế & ghi chú:
    /// - Phút thứ 8 (480s): Nếu cửa chưa mở, hiện trực tiếp mã 4 số lên màn hình Tablet của DCA.
    /// - Phút thứ 10 (600s): Nếu cửa vẫn chưa mở, hệ thống tự động mở luôn cửa Kho Mật và phát thông báo toàn server.
    /// </summary>
    public class MG4FailSafeManager : NetworkBehaviour
    {
        public static MG4FailSafeManager Instance { get; private set; }

        [Header("Target Door")]
        [SerializeField] private BioAutoDoorController targetDoor;

        [Header("Fail-Safe Thresholds (Giây)")]
        [Tooltip("Mốc thời gian gửi mã lên Tablet DCA (Mặc định 8 phút = 480s)")]
        [SerializeField] private float minute8Threshold = 480f;

        [Tooltip("Mốc thời gian tự động mở cửa (Mặc định 10 phút = 600s)")]
        [SerializeField] private float minute10Threshold = 600f;

        [Header("State")]
        [Networked] public float NetworkedMatchTime { get; set; }
        [Networked] public NetworkBool NetworkedSentMinute8Hint { get; set; }
        [Networked] public NetworkBool NetworkedSentMinute10AutoOpen { get; set; }

        private float _localMatchTime = 0f;
        private bool _localSentMinute8 = false;
        private bool _localSentMinute10 = false;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);

            if (targetDoor == null)
            {
                targetDoor = UnityEngine.Object.FindFirstObjectByType<BioAutoDoorController>();
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            NetworkedMatchTime += Runner.DeltaTime;

            if (targetDoor == null || targetDoor.IsPasswordUnlocked) return;

            // Phút thứ 8 (480s): Gửi mã lên máy tính bảng DCA
            if (NetworkedMatchTime >= minute8Threshold && !NetworkedSentMinute8Hint)
            {
                NetworkedSentMinute8Hint = true;
                int code = targetDoor.PasswordCode;
                RPC_BroadcastMinute8Hint(code);
                Debug.Log($"[MG4FailSafe] Phút 8: Đã gửi mã khẩn cấp ({code:D4}) lên Tablet DCA.");
            }

            // Phút thứ 10 (600s): Tự động mở luôn cửa Kho Mật
            if (NetworkedMatchTime >= minute10Threshold && !NetworkedSentMinute10AutoOpen)
            {
                NetworkedSentMinute10AutoOpen = true;
                targetDoor.RequestOpenDoor();
                RPC_BroadcastMinute10AutoOpen();
                Debug.Log("[MG4FailSafe] Phút 10: Tự động mở cửa Kho Mật để chống kẹt trận.");
            }
        }

        private void Update()
        {
            // Fallback khi chạy Local / Editor không có Fusion
            if (Object != null && Object.IsValid) return;

            _localMatchTime += Time.deltaTime;

            if (targetDoor == null || targetDoor.IsPasswordUnlocked) return;

            if (_localMatchTime >= minute8Threshold && !_localSentMinute8)
            {
                _localSentMinute8 = true;
                DeliverMinute8Hint(targetDoor.PasswordCode);
            }

            if (_localMatchTime >= minute10Threshold && !_localSentMinute10)
            {
                _localSentMinute10 = true;
                targetDoor.RequestOpenDoor();
                DeliverMinute10AutoOpen();
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_BroadcastMinute8Hint(int code)
        {
            DeliverMinute8Hint(code);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_BroadcastMinute10AutoOpen()
        {
            DeliverMinute10AutoOpen();
        }

        private void DeliverMinute8Hint(int code)
        {
            // Kiểm tra xem máy này có phải là DCA không
            bool isDCA = false;
            var localPlayer = PlayerState.FindLocalPlayer(Runner);
            if (localPlayer != null && localPlayer.CurrentRole == PlayerRole.DCA)
            {
                isDCA = true;
            }
            else if (DCATabletScreenController.Instance != null && DCATabletScreenController.Instance.IsHeldByLocalPlayer)
            {
                isDCA = true;
            }

            if (isDCA)
            {
                string msg = $"[EMERGENCY HINT] SECRET VAULT CODE: {code:D4}";
                if (DCATabletScreenController.Instance != null)
                {
                    DCATabletScreenController.Instance.SetSystemLog(msg);
                }
                Debug.Log($"<color=cyan>[DCA Tablet] {msg}</color>");
            }
        }

        private void DeliverMinute10AutoOpen()
        {
            string notice = "SYSTEM: SECRET VAULT DOOR AUTO-OPENED DUE TO TIMEOUT (10:00)!";
            Debug.Log($"<color=yellow>[OUTBREAK] {notice}</color>");
            
            // Cập nhật log cho DCA Tablet
            if (DCATabletScreenController.Instance != null)
            {
                DCATabletScreenController.Instance.SetSystemLog("[SECRET VAULT DOOR OPENED]");
            }
        }
    }
}
