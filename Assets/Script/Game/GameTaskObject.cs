using UnityEngine;

namespace Outbreak.Game
{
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

        // taskId chỉ dùng để debug, đọc qua property này
        public string TaskId => string.IsNullOrEmpty(taskId)
            ? $"{gameObject.name}_{GetInstanceID()}"
            : taskId;

        public bool IsTaskActive { get; private set; }
        public bool IsCompleted  { get; private set; }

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
