using System;
using OUTBREAK.Game;

namespace Outbreak.Game.Workflow
{
    /// <summary>
    /// Kết quả trả về có cấu trúc sau khi kết thúc một phiên chơi Minigame.
    /// </summary>
    public enum MinigameResult
    {
        /// <summary>Người chơi giải đố thành công xuất sắc toàn bộ yêu cầu.</summary>
        Success = 0,

        /// <summary>Người chơi chủ động đóng minigame (bấm ESC hoặc nút [X]).</summary>
        Cancelled = 1,

        /// <summary>Tự động văng khẩn cấp do phát hiện Infected áp sát hoặc Survivor bị đánh gục.</summary>
        AbortedThreat = 2,

        /// <summary>Thất bại do hết lượt thử / cháy nổ / sai quy trình.</summary>
        Failed = 3
    }

    /// <summary>
    /// Giao diện hợp đồng chung (Contract Interface) cho mọi phân hệ Minigame trong OUTBREAK.
    /// Cho phép TaskManager và Workflow Engine điều khiển việc mở/đóng và nhận kết quả
    /// mà không cần phụ thuộc vào lớp triển khai cụ thể.
    /// </summary>
    public interface ITaskMinigame
    {
        /// <summary>Minigame có đang mở giao diện thao tác không.</summary>
        bool IsOpen { get; }

        /// <summary>Mã định danh duy nhất của minigame (ví dụ: "WireTask", "CircuitMinigame").</summary>
        string MinigameId { get; }

        /// <summary>
        /// Bắt đầu phiên chơi minigame cho người chơi được chỉ định.
        /// </summary>
        /// <param name="player">PlayerController của người chơi tương tác.</param>
        /// <param name="contextData">Dữ liệu tùy biến truyền vào (LevelData, cấu hình, v.v.).</param>
        /// <param name="onFinished">Callback nhận kết quả khi phiên minigame kết thúc.</param>
        void StartMinigame(PlayerController player, object contextData, Action<MinigameResult> onFinished);

        /// <summary>
        /// Buộc dừng và đóng minigame khẩn cấp (do nguy hiểm, chết, hủy phiên).
        /// </summary>
        /// <param name="reason">Lý do đóng.</param>
        /// <param name="playAlarmSound">Có phát âm thanh cảnh báo nguy hiểm không.</param>
        void AbortMinigame(string reason = "", bool playAlarmSound = false);
    }
}
