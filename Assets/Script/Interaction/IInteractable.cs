using Fusion;
using UnityEngine;

namespace Outbreak.Interaction
{
    public enum InteractType
    {
        Instant, // Nhấn 1 lần phím E (nhặt đồ, mở cửa, gạt công tắc)
        Hold     // Giữ phím E theo thời gian (sửa máy, mở hòm, giải cứu)
    }

    public interface IInteractable
    {
        /// Kiểu tương tác (Instant hoặc Hold)
        InteractType InteractionType { get; }

        /// Thời gian cần giữ phím (giây) nếu là dạng Hold
        float HoldDuration { get; }

        /// Text hiển thị cho UI (Ví dụ: "Nhặt Băng Gạc", "Mở Cửa", "Sửa Máy Phát")
        string GetInteractionPrompt(PlayerController player);

        /// Kiểm tra xem người chơi hiện tại có đủ điều kiện tương tác không
        bool CanInteract(PlayerController player);

        /// Thực thi tương tác khi hoàn tất (sau khi bấm với Instant, hoặc giữ đủ thời gian với Hold)
        void OnInteract(PlayerController player);

        /// Cập nhật tiến độ khi đang giữ phím (chỉ dùng cho dạng Hold, progress từ 0.0 -> 1.0)
        void OnHoldProgress(PlayerController player, float progress);

        /// Gọi khi người chơi nhả phím giữa chừng hoặc di chuyển ra ngoài tầm tương tác
        void OnCancelInteract(PlayerController player);
    }
}
