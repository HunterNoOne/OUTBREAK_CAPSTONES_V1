using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OUTBREAK.DCA
{
    /// <summary>
    /// Gắn lên Button trong Door_Buttons_Container của DCA_Dashboard_Canvas.
    /// Khi DCA nhấn nút → gọi RequestLockdownFromDCA() trên TẤT CẢ cửa trong danh sách.
    /// 1 nút có thể đóng đồng thời 2 cửa trở lên (do user tự kéo vào Inspector).
    /// Label nút phản ánh trạng thái tổng hợp: tất cả đóng / bất kỳ cooldown / có thể khóa.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class BioAutoDoorButton : MonoBehaviour
    {
        [Header("Liên kết BẮT BUỘC – Kéo 2 cửa trở lên vào đây")]
        [Tooltip("Danh sách các Bio_AutoDoor sẽ bị đóng CÙNG LÚC khi nhấn nút này")]
        [SerializeField] private BioAutoDoorController[] bioAutoDoors;

        [Header("UI Label (Tùy chọn)")]
        [SerializeField] private TextMeshProUGUI btnLabel;

        [SerializeField] private string labelWhenOpen   = "🔒 KHÓA BIO DOOR";
        [SerializeField] private string labelWhenClosed = "⏳ ĐANG KHÓA...";
        [SerializeField] private string labelCooldown   = "⏳ HỒI CHIÊU...";

        private Button _btn;

        // ─── Unity Lifecycle ──────────────────────────────────────────────────────

        private void Awake()
        {
            _btn = GetComponent<Button>();
            _btn.onClick.AddListener(OnButtonClicked);

            if (btnLabel == null)
                btnLabel = GetComponentInChildren<TextMeshProUGUI>();
        }

        private void Update()
        {
            if (bioAutoDoors == null || bioAutoDoors.Length == 0 || _btn == null) return;

            // Nút chỉ bấm được khi CÓ ÍT NHẤT 1 cửa còn có thể khóa
            bool anyCanLock  = AnyCanLockdown();
            bool allClosed   = AllAreClosed();
            bool anyCooldown = AnyOnCooldown();

            _btn.interactable = anyCanLock;

            if (btnLabel != null)
            {
                if (allClosed)
                {
                    // Lấy thời gian còn lại lớn nhất trong nhóm để hiển thị
                    float maxRemaining = MaxRemainingLockdownTime();
                    btnLabel.text = $"{labelWhenClosed} ({maxRemaining:F0}s)";
                }
                else if (anyCooldown && !anyCanLock)
                {
                    float maxCooldown = MaxRemainingCooldown();
                    btnLabel.text = $"{labelCooldown} ({maxCooldown:F0}s)";
                }
                else
                {
                    btnLabel.text = labelWhenOpen;
                }
            }
        }

        // ─── Button Click ─────────────────────────────────────────────────────────

        private void OnButtonClicked()
        {
            if (bioAutoDoors == null || bioAutoDoors.Length == 0)
            {
                Debug.LogWarning("[BioAutoDoorButton] Chưa gán BioAutoDoorController nào!");
                return;
            }

            // Kiểm tra quyền DCA qua Dashboard (nếu có)
            if (DCADashboardController.Instance != null)
            {
                if (!DCADashboardController.Instance.TryPerformDCAAction("Khóa Bio Doors"))
                    return;
            }

            // Đóng tất cả cửa trong danh sách cùng lúc
            int lockedCount = 0;
            foreach (BioAutoDoorController door in bioAutoDoors)
            {
                if (door == null) continue;
                if (!door.CanLockdown) continue;

                door.RequestLockdownFromDCA();
                lockedCount++;
            }

            if (lockedCount == 0)
                Debug.LogWarning("[BioAutoDoorButton] Không có cửa nào đủ điều kiện khóa.");
            else
                Debug.Log($"[BioAutoDoorButton] Đã gửi lệnh khóa cho {lockedCount} cửa.");
        }

        // ─── Helpers – Trạng thái tổng hợp nhóm cửa ─────────────────────────────

        /// <summary>Trả về true nếu CÓ ÍT NHẤT 1 cửa còn có thể khóa.</summary>
        private bool AnyCanLockdown()
        {
            foreach (BioAutoDoorController door in bioAutoDoors)
            {
                if (door != null && door.CanLockdown) return true;
            }
            return false;
        }

        /// <summary>Trả về true nếu TẤT CẢ cửa hợp lệ đang ở trạng thái đóng.</summary>
        private bool AllAreClosed()
        {
            foreach (BioAutoDoorController door in bioAutoDoors)
            {
                if (door != null && !door.IsClosed) return false;
            }
            return true;
        }

        /// <summary>Trả về true nếu CÓ ÍT NHẤT 1 cửa đang trong cooldown.</summary>
        private bool AnyOnCooldown()
        {
            foreach (BioAutoDoorController door in bioAutoDoors)
            {
                if (door != null && door.RemainingCooldown > 0f) return true;
            }
            return false;
        }

        /// <summary>Thời gian khóa còn lại LỚN NHẤT trong nhóm (để hiển thị label).</summary>
        private float MaxRemainingLockdownTime()
        {
            float max = 0f;
            foreach (BioAutoDoorController door in bioAutoDoors)
            {
                if (door != null && door.RemainingLockdownTime > max)
                    max = door.RemainingLockdownTime;
            }
            return max;
        }

        /// <summary>Cooldown còn lại LỚN NHẤT trong nhóm (để hiển thị label).</summary>
        private float MaxRemainingCooldown()
        {
            float max = 0f;
            foreach (BioAutoDoorController door in bioAutoDoors)
            {
                if (door != null && door.RemainingCooldown > max)
                    max = door.RemainingCooldown;
            }
            return max;
        }
    }
}
