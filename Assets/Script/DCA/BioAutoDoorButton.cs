using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OUTBREAK.DCA
{
    /// <summary>
    /// Gắn lên Button trong Door_Buttons_Container của DCA_Dashboard_Canvas (cả trên HUD và màn hình Máy Tính Bảng).
    /// Khi nhấn nút (hoặc bấm Space trên Tablet) → gọi RequestLockdownFromDCA() trên TẤT CẢ cửa trong danh sách để khóa 45 giây.
    /// Tự động Auto-Bind dữ liệu cửa từ Scene nếu nút nằm trên Máy Tính Bảng được instantiate runtime.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class BioAutoDoorButton : MonoBehaviour
    {
        [Header("Liên kết Cửa – Tự động đồng bộ từ Scene nếu để trống")]
        [Tooltip("Danh sách các Bio_AutoDoor sẽ bị đóng 45 giây CÙNG LÚC khi nhấn nút này")]
        [SerializeField] private BioAutoDoorController[] bioAutoDoors;

        [Header("UI Label (Tùy chọn)")]
        [SerializeField] private TextMeshProUGUI btnLabel;

        [SerializeField] private string labelWhenOpen   = "🔒 KHÓA BIO DOOR";
        [SerializeField] private string labelWhenClosed = "⏳ ĐANG KHÓA...";
        [SerializeField] private string labelCooldown   = "⏳ HỒI CHIÊU...";

        private Button _btn;

        public BioAutoDoorController[] Doors => bioAutoDoors;

        // ─── Unity Lifecycle ──────────────────────────────────────────────────────

        private void Awake()
        {
            _btn = GetComponent<Button>();
            _btn.onClick.RemoveListener(OnButtonClicked);
            _btn.onClick.AddListener(OnButtonClicked);

            if (btnLabel == null)
                btnLabel = GetComponentInChildren<TextMeshProUGUI>();

            AutoBindDoorsIfEmpty();
        }

        private void Start()
        {
            AutoBindDoorsIfEmpty();
        }

        private void OnEnable()
        {
            AutoBindDoorsIfEmpty();
        }

        private void Update()
        {
            if (bioAutoDoors == null || bioAutoDoors.Length == 0 || bioAutoDoors[0] == null)
            {
                AutoBindDoorsIfEmpty();
                if (bioAutoDoors == null || bioAutoDoors.Length == 0 || bioAutoDoors[0] == null)
                    return;
            }

            // Nút chỉ bấm được khi CỬA CÓ ĐIỆN VÀ còn có thể khóa
            bool anyPowered  = AnyIsPowered();
            bool anyCanLock  = AnyCanLockdown();
            bool allClosed   = AllAreClosed();
            bool anyCooldown = AnyOnCooldown();

            _btn.interactable = anyPowered && anyCanLock;

            if (btnLabel != null)
            {
                if (!anyPowered)
                {
                    btnLabel.text = GetOutageReasonText();
                }
                else if (allClosed)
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

        /// <summary>
        /// Tự động liên kết các cánh cửa tương ứng trong Scene nếu nút này nằm trên Máy tính bảng runtime.
        /// </summary>
        public void AutoBindDoorsIfEmpty()
        {
            if (bioAutoDoors != null && bioAutoDoors.Length > 0 && bioAutoDoors[0] != null)
                return;

            // 1. Tìm từ Canvas HUD gốc trong Scene
            var allButtons = Object.FindObjectsByType<BioAutoDoorButton>(FindObjectsSortMode.None);
            int myIndex = transform.GetSiblingIndex();

            // Ưu tiên 1: Cùng tên và cùng vị trí sibling index trong Door_Buttons_Container
            foreach (var other in allButtons)
            {
                if (other != this && other.gameObject.name == this.gameObject.name)
                {
                    if (other.bioAutoDoors != null && other.bioAutoDoors.Length > 0 && other.bioAutoDoors[0] != null)
                    {
                        if (other.transform.GetSiblingIndex() == myIndex)
                        {
                            this.bioAutoDoors = other.bioAutoDoors;
                            return;
                        }
                    }
                }
            }

            // Ưu tiên 2: Cùng tên GameObject
            foreach (var other in allButtons)
            {
                if (other != this && other.gameObject.name == this.gameObject.name)
                {
                    if (other.bioAutoDoors != null && other.bioAutoDoors.Length > 0 && other.bioAutoDoors[0] != null)
                    {
                        this.bioAutoDoors = other.bioAutoDoors;
                        return;
                    }
                }
            }

            // Ưu tiên 3: Quét trực tiếp các BioAutoDoorController trong Scene theo từ khóa phòng
            AutoBindDoorsByKeyword();
        }

        private void AutoBindDoorsByKeyword()
        {
            string btnName = gameObject.name.ToUpper();
            string keyword = btnName.Replace("BTN_BIODOOR_", "").Replace("BTN_", "");
            if (string.IsNullOrEmpty(keyword)) return;

            var allDoors = Object.FindObjectsByType<BioAutoDoorController>(FindObjectsSortMode.None);
            var matched = new List<BioAutoDoorController>();

            foreach (var door in allDoors)
            {
                if (door == null) continue;
                string doorId = (door.DoorDisplayName + " " + door.gameObject.name).ToUpper();
                if (doorId.Contains(keyword))
                {
                    matched.Add(door);
                }
            }

            if (matched.Count > 0)
            {
                this.bioAutoDoors = matched.ToArray();
            }
        }

        // ─── Button Click ─────────────────────────────────────────────────────────

        public void OnButtonClicked()
        {
            if (bioAutoDoors == null || bioAutoDoors.Length == 0 || bioAutoDoors[0] == null)
            {
                AutoBindDoorsIfEmpty();
            }

            if (bioAutoDoors == null || bioAutoDoors.Length == 0 || bioAutoDoors[0] == null)
            {
                Debug.LogWarning($"[BioAutoDoorButton] Nút {gameObject.name} chưa tìm thấy BioAutoDoorController tương ứng!");
                return;
            }

            // Kiểm tra quyền DCA qua Dashboard (nếu có)
            if (DCADashboardController.Instance != null)
            {
                if (!DCADashboardController.Instance.TryPerformDCAAction($"Khóa Bio Doors ({gameObject.name})"))
                    return;
            }

            // Đóng tất cả cửa trong danh sách cùng lúc trong 45 giây
            int lockedCount = 0;
            foreach (BioAutoDoorController door in bioAutoDoors)
            {
                if (door == null) continue;
                if (!door.CanLockdown) continue;

                door.RequestLockdownFromDCA();
                lockedCount++;
            }

            if (lockedCount == 0)
            {
                Debug.LogWarning($"[BioAutoDoorButton] {gameObject.name}: Cửa đang trong quá trình đóng hoặc đang hồi chiêu.");
            }
            else
            {
                Debug.Log($"[BioAutoDoorButton] {gameObject.name}: ĐÃ KHÓA 45 GIÂY THÀNH CÔNG CHO {lockedCount} CỬA!");
            }
        }

        // ─── Helpers – Trạng thái tổng hợp nhóm cửa ─────────────────────────────

        /// <summary>Trả về true nếu CÓ ÍT NHẤT 1 cửa còn có thể khóa.</summary>
        public bool AnyCanLockdown()
        {
            if (bioAutoDoors == null) return false;
            foreach (BioAutoDoorController door in bioAutoDoors)
            {
                if (door != null && door.CanLockdown) return true;
            }
            return false;
        }

        /// <summary>Trả về true nếu TẤT CẢ cửa hợp lệ đang ở trạng thái đóng.</summary>
        public bool AllAreClosed()
        {
            if (bioAutoDoors == null || bioAutoDoors.Length == 0) return false;
            foreach (BioAutoDoorController door in bioAutoDoors)
            {
                if (door != null && !door.IsClosed) return false;
            }
            return true;
        }

        /// <summary>Trả về true nếu CÓ ÍT NHẤT 1 cửa đang trong cooldown.</summary>
        public bool AnyOnCooldown()
        {
            if (bioAutoDoors == null) return false;
            foreach (BioAutoDoorController door in bioAutoDoors)
            {
                if (door != null && door.RemainingCooldown > 0f) return true;
            }
            return false;
        }

        /// <summary>Thời gian khóa còn lại LỚN NHẤT trong nhóm (để hiển thị label).</summary>
        public float MaxRemainingLockdownTime()
        {
            float max = 0f;
            if (bioAutoDoors == null) return max;
            foreach (BioAutoDoorController door in bioAutoDoors)
            {
                if (door != null && door.RemainingLockdownTime > max)
                    max = door.RemainingLockdownTime;
            }
            return max;
        }

        /// <summary>Cooldown còn lại LỚN NHẤT trong nhóm (để hiển thị label).</summary>
        public float MaxRemainingCooldown()
        {
            float max = 0f;
            if (bioAutoDoors == null) return max;
            foreach (BioAutoDoorController door in bioAutoDoors)
            {
                if (door != null && door.RemainingCooldown > max)
                    max = door.RemainingCooldown;
            }
            return max;
        }

        /// <summary>Trả về true nếu CÓ ÍT NHẤT 1 cửa còn có điện.</summary>
        public bool AnyIsPowered()
        {
            if (bioAutoDoors == null || bioAutoDoors.Length == 0) return true;
            foreach (var door in bioAutoDoors)
            {
                if (door != null && door.IsPowered) return true;
            }
            return false;
        }

        /// <summary>Hiển thị nguyên nhân mất điện cụ thể trên nhãn nút để DCA nắm được trên Tablet/Dashboard.</summary>
        public string GetOutageReasonText()
        {
            if (Outbreak.Game.PowerGridManager.Instance != null && !Outbreak.Game.PowerGridManager.Instance.IsMainPowerOnline)
            {
                if (!Outbreak.Game.PowerGridManager.Instance.IsMainGeneratorOnline)
                    return "[!] HẾT NHIÊN LIỆU PHÁT ĐIỆN";
                if (!Outbreak.Game.PowerGridManager.Instance.IsMainTransformerOnline)
                    return "[!] HỎNG BIẾN ÁP CHÍNH";
                return "[!] MẤT ĐIỆN TỔNG";
            }

            if (bioAutoDoors != null)
            {
                foreach (var door in bioAutoDoors)
                {
                    if (door != null && door.Zone != null)
                    {
                        if (door.Zone.RequiresSecondaryRegulator && Outbreak.Game.PowerGridManager.Instance != null && !Outbreak.Game.PowerGridManager.Instance.IsSecondaryRegulatorOnline)
                        {
                            return "[!] HỎNG BIẾN ÁP PHỤ (TECH)";
                        }
                        if (door.Zone.HasEBoxes && !door.Zone.IsRoomPowered)
                        {
                            return "[!] HỎNG HỘP E-BOX PHÒNG";
                        }
                    }
                }
            }

            return "[!] CỬA MẤT ĐIỆN";
        }
    }
}
