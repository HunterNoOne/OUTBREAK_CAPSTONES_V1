using UnityEngine;

namespace Outbreak.Game.Status
{
    public enum StatusType
    {
        Buff,
        Debuff
    }

    /// <summary>
    /// Dữ liệu tĩnh định nghĩa một Trạng thái (Ví dụ: Ho, Sốt, Tăng đề kháng)
    /// </summary>
    [CreateAssetMenu(fileName = "NewStatusData", menuName = "Outbreak/Status/Status Data")]
    public class StatusData : ScriptableObject
    {
        [Header("Thông tin cơ bản")]
        public string statusId;
        public string statusName;
        public StatusType type = StatusType.Debuff;
        public Sprite icon;

        [Header("Thời gian")]
        [Tooltip("Thời gian tồn tại của status này (giây). 0 hoặc nhỏ hơn có nghĩa là vô hạn.")]
        public float duration = 0f;

        [Header("Cấu hình riêng (Tùy chọn)")]
        [Tooltip("Lượng sát thương / hồi máu mỗi giây (nếu có)")]
        public float valuePerSecond = 0f;

        [Header("Âm thanh & Hiệu ứng")]
        [Tooltip("Âm thanh phát ra khi kích hoạt trạng thái (ví dụ: tiếng Ho)")]
        public AudioClip sfxClip;
    }
}
