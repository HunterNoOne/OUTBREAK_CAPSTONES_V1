using UnityEngine;

namespace Outbreak.Minimap
{
    /// <summary>
    /// Component gắn lên vật thể nhiệm vụ trong Scene để hiển thị dấu chấm than vàng (!)
    /// trên phòng tương ứng của Minimap.
    /// Tự động ẩn marker khi hoàn thành nhiệm vụ.
    /// </summary>
    public class MinimapTaskMarker : MonoBehaviour
    {
        [Header("Liên Kết Phòng")]
        [Tooltip("Mã định danh phòng chứa nhiệm vụ này (ví dụ: HUB, GEN_MAIN, WORKSHOP, ...)")]
        [SerializeField] private string targetRoomId;

        [Header("Trạng Thái Nhiệm Vụ")]
        [SerializeField] private bool isCompleted = false;
        [SerializeField] private bool autoRegisterOnStart = true;

        public string TargetRoomId { get => targetRoomId; set => targetRoomId = value; }
        public bool IsCompleted => isCompleted;

        private void Start()
        {
            if (autoRegisterOnStart && !isCompleted)
            {
                RegisterTask();
            }
        }

        private void OnEnable()
        {
            if (!isCompleted && MinimapController.Instance != null)
            {
                RegisterTask();
            }
        }

        private void OnDisable()
        {
            if (MinimapController.Instance != null)
            {
                MinimapController.Instance.SetRoomTaskActive(targetRoomId, false);
            }
        }

        public void RegisterTask()
        {
            if (string.IsNullOrEmpty(targetRoomId)) return;
            if (MinimapController.Instance != null)
            {
                MinimapController.Instance.SetRoomTaskActive(targetRoomId, true);
            }
        }

        /// <summary>
        /// Đánh dấu nhiệm vụ đã hoàn thành hoặc chưa hoàn thành.
        /// Khi hoàn thành, icon chấm than vàng trên phòng sẽ tự động ẩn đi.
        /// </summary>
        public void SetCompleted(bool completed)
        {
            isCompleted = completed;
            if (MinimapController.Instance != null)
            {
                MinimapController.Instance.SetRoomTaskActive(targetRoomId, !isCompleted);
            }
        }

        /// <summary>
        /// Bật hiển thị marker nhiệm vụ thủ công.
        /// </summary>
        public void ShowMarker()
        {
            SetCompleted(false);
        }

        /// <summary>
        /// Ẩn marker nhiệm vụ thủ công.
        /// </summary>
        public void HideMarker()
        {
            SetCompleted(true);
        }
    }
}
