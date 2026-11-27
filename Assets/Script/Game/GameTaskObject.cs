using System;
using System.Collections.Generic;
using System.Linq;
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
        [Tooltip("Mã số định danh duy nhất (VD: 101, 102, 201...). Dùng để so khớp với TaskDatabaseSO và kiểm tra điều kiện.")]
        [SerializeField] private int taskIdInt = 0;

        [Tooltip("Để trống → tự động tạo từ tên GameObject. Không cần unique — hệ thống track bằng object reference.")]
        [SerializeField] private string taskId;

        [Tooltip("Tên hiển thị trên UI. Nhiều máy cùng loại có thể dùng cùng tên, VD: 'Sửa Máy Phát Điện'")]
        [SerializeField] public string displayName;

        [SerializeField] public Sprite taskIcon;     // Icon hiển thị trên UI

        [Header("Liên Kết Phòng (Minimap Among Us)")]
        [Tooltip("Mã phòng chứa nhiệm vụ này (HUB, GEN_MAIN, WORKSHOP, CHEMICAL, ...). Để trống sẽ lấy từ TaskDatabaseSO.")]
        [SerializeField] private string targetRoomId;

        [Tooltip("Nếu tick chọn, nhiệm vụ này sẽ BẮT BUỘC có mặt trong mỗi ván. Các nhiệm vụ còn lại sẽ random cho đủ số lượng.")]
        [SerializeField] public bool isMandatory = false;

        [Header("Phân Loại & Hồi Xuất Hiện")]
        [Tooltip("Phân loại: Mục tiêu chính theo Hồi, hay hạ tầng môi trường (E-Box) luôn luôn hoạt động.")]
        [SerializeField] public TaskCategory category = TaskCategory.MainObjective;

        [Tooltip("Nhiệm vụ này sẽ kích hoạt và hiển thị trên TaskListUI ở Hồi nào? (Chọn Lobby = Tự Động Nhận Diện)")]
        [SerializeField] public MatchAct assignedAct = MatchAct.Lobby;

        [Header("Điều Kiện Kích Hoạt (Prerequisites)")]
        [Tooltip("Danh sách Task ID bắt buộc phải hoàn thành trước thì task này mới mở")]
        [SerializeField] private int[] prerequisiteTaskIds = Array.Empty<int>();

        // taskId string chỉ dùng để debug/legacy, đọc qua property này
        public string TaskId => string.IsNullOrEmpty(taskId)
            ? $"{gameObject.name}_{GetInstanceID()}"
            : taskId;

        public int TaskIdInt
        {
            get => taskIdInt;
            set => taskIdInt = value;
        }

        public string TargetRoomId
        {
            get => targetRoomId;
            set => targetRoomId = value;
        }

        public int[] PrerequisiteTaskIds
        {
            get => prerequisiteTaskIds;
            set => prerequisiteTaskIds = value;
        }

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
            return $"[Locked] Requires entering {TaskManager.Instance.GetActTitle(assignedAct)}";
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
            EnsureRoomIdResolved();

            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.RegisterTask(this);
            }
        }

        private void Start()
        {
            EnsureRoomIdResolved();

            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.RegisterTask(this);
            }
        }

        /// <summary>
        /// Tự động đồng bộ các thông số (RoomId, TaskId, AssignedAct, Prerequisites) từ TaskDatabaseSO nếu chưa gán trực tiếp.
        /// </summary>
        public void EnsureRoomIdResolved()
        {
            var db = TaskDatabaseSO.Instance;
            if (db == null) return;

            var entry = (taskIdInt > 0) ? db.GetTask(taskIdInt) : db.FindTaskByName(displayName);
            if (entry != null)
            {
                if (taskIdInt <= 0) taskIdInt = entry.taskId;
                if (string.IsNullOrEmpty(targetRoomId)) targetRoomId = entry.roomId;
                if (assignedAct == MatchAct.Lobby) assignedAct = entry.assignedAct;
                if (prerequisiteTaskIds == null || prerequisiteTaskIds.Length == 0)
                {
                    if (entry.prerequisiteTaskIds != null && entry.prerequisiteTaskIds.Count > 0)
                    {
                        prerequisiteTaskIds = entry.prerequisiteTaskIds.ToArray();
                    }
                }
            }
        }

        /// <summary>
        /// Kiểm tra xem tất cả các nhiệm vụ điều kiện đã hoàn thành chưa.
        /// </summary>
        public bool ArePrerequisitesMet(ICollection<int> completedIds)
        {
            if (prerequisiteTaskIds == null || prerequisiteTaskIds.Length == 0) return true;
            if (completedIds == null) return false;

            for (int i = 0; i < prerequisiteTaskIds.Length; i++)
            {
                if (!completedIds.Contains(prerequisiteTaskIds[i]))
                {
                    return false;
                }
            }

            return true;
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
