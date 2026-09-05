using Fusion;
using UnityEngine;
using Outbreak.Game;

namespace Outbreak.Interaction
{
    [RequireComponent(typeof(Collider))]
    public class EscapeZone : NetworkBehaviour
    {
        [Header("Escape Zone Settings")]
        [Tooltip("Nếu true, chỉ cần 1 người chạy vào là thắng game. Nếu false, cần quản lý đếm số người thoát.")]
        [SerializeField] private bool teamWinOnFirstEscape = true;

        private void Awake()
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            // Chỉ server mới có quyền xử lý logic thắng
            if (Runner == null || !Runner.IsServer) return;

            // Kiểm tra xem cửa đã được mở chưa
            if (EscapeManager.Instance != null && EscapeManager.Instance.IsEscapeAvailable)
            {
                PlayerController player = other.GetComponentInParent<PlayerController>();
                if (player != null)
                {
                    HandlePlayerEscaped(player);
                }
            }
        }

        private void HandlePlayerEscaped(PlayerController player)
        {
            Debug.Log($"[EscapeZone] Người chơi {player.Object.InputAuthority} đã chạy vào khu vực thoát hiểm!");

            if (teamWinOnFirstEscape)
            {
                // Gọi tới EscapeManager để kích hoạt logic Win
                if (EscapeManager.Instance != null)
                {
                    EscapeManager.Instance.TriggerGameWin();
                }
            }
            else
            {
            }
        }
    }
}
