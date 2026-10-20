using UnityEngine;

namespace Outbreak.Game
{
    public enum TaskCategory
    {
        [InspectorName("Mục Tiêu Chính (Theo Hồi)")]
        MainObjective = 0,

        [InspectorName("Hạ Tầng Phòng (E-Box, Cầu Dao - Luôn Active)")]
        RoomInfrastructure = 1,

        [InspectorName("Nhiệm Vụ Phụ (Side Quest)")]
        SideObjective = 2
    }

    public class GameTaskObject : MonoBehaviour
    {
        [Header("Task Info")]
        [Tooltip("Để trống → tự động tạo từ tên GameObject. Không cần unique — hệ thống track bằng object reference.")]
        [SerializeField] private string taskId;

        [Tooltip("Tên hiển thị trên UI. Nhiều máy cùng loại có thể dùng cùng tên, VD: 'Sửa Máy Phát Điện'")]
        [SerializeField] public string displayName;

        [SerializeField] public Sprite taskIcon;     // Icon hiển thị trên UI

        [Tooltip("Nếu tick chọn, nhiệm vụ này sẽ BẮT BUỘC có mặt trong mỗi ván. Các nhiệm vụ còn lại sẽ random cho đủ số lượng.")]
        [SerializeField] public bool isMandatory = false;

        [Header("Phân Loại & Hồi Xuất Hiện (Mở Rộng Dễ Dàng)")]
        [Tooltip("Phân loại: Mục tiêu chính theo Hồi, hay hạ tầng môi trường (E-Box) luôn luôn hoạt động.")]
        [SerializeField] public TaskCategory category = TaskCategory.MainObjective;

        [Tooltip("Nhiệm vụ này sẽ kích hoạt và hiển thị trên TaskListUI ở Hồi nào? (Chọn Lobby = Tự Động Nhận Diện)")]
        [SerializeField] public MatchAct assignedAct = MatchAct.Lobby;

        // taskId chỉ dùng để debug, đọc qua property này
        public string TaskId => string.IsNullOrEmpty(taskId)
            ? $"{gameObject.name}_{GetInstanceID()}"
            : taskId;

        public bool IsTaskActive { get; private set; }
        public bool IsCompleted  { get; private set; }

        /// <summary>Chưa tới hồi của nhiệm vụ. Lobby và All không khóa.</summary>
        public bool IsLockedByCurrentAct()
        {
            if (assignedAct == MatchAct.Lobby || assignedAct == MatchAct.All) return false;
            return TaskManager.Instance != null && TaskManager.Instance.CurrentAct < assignedAct;
        }

        public string LockedActPrompt()
        {
            if (!IsLockedByCurrentAct()) return null;
            return $"[Khoá] Cần tiến vào {TaskManager.Instance.GetActTitle(assignedAct)}";
        }

        /// <summary>Task trên chính object, rồi cha, rồi con. Không đổi thứ tự tìm.</summary>
        public static GameTaskObject FindOn(Component host)
        {
            if (host == null) return null;
            return host.GetComponent<GameTaskObject>()
                ?? host.GetComponentInParent<GameTaskObject>()
                ?? host.GetComponentInChildren<GameTaskObject>();
        }

        private void Awake()
        {
            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.RegisterTask(this);
            }
        }

        private void Start()
        {
            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.RegisterTask(this);
            }
        }

        // Được chọn trong trận: bật tương tác, model vẫn hiện
        public void Activate()
        {
            IsTaskActive = true;
        }

        // Không được chọn trong trận: tắt tương tác, model vẫn render
        public void Deactivate()
        {
            IsTaskActive = false;
        }

        /// <summary>
        /// Đánh dấu nhiệm vụ này đã hoàn thành và không còn active.
        /// Được gọi trực tiếp hoặc khi nhận sự kiện đồng bộ hoàn thành qua mạng.
        /// </summary>
        public void MarkComplete()
        {
            IsCompleted = true;
            IsTaskActive = false;
        }

        public void AcknowledgeCompleted()
        {
            IsCompleted = true;
        }

        public void Reopen()
        {
            IsCompleted = false;
            IsTaskActive = true;
        }

        public void ReportComplete()
        {
            if (IsCompleted) return;
            MarkComplete();
            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.CompleteTask(this);
            }
        }
    }
}
