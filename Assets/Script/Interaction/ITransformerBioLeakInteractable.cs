using OUTBREAK.Game;
using Outbreak.Game;

namespace Outbreak.Interaction
{
    /// <summary>
    /// Giao diện dành riêng cho 2 máy biến áp chịu cơ chế phá hoại:
    /// "QUÁ ÁP SINH HỌC & RÒ RỈ" từ quái vật Infected (phím [Q])
    /// và cơ chế sửa chữa vá rò rỉ (giữ [E] trong 10 giây) của DCA / Survivor.
    /// </summary>
    public interface ITransformerBioLeakInteractable
    {
        /// <summary>Máy biến áp có đang ở trạng thái bị rò rỉ & quá áp sinh học không.</summary>
        bool IsBioLeaking { get; }

        /// <summary>Kiểm tra Infected có thể kích hoạt [Q] để làm rò rỉ máy không (chỉ khi máy đã sửa xong).</summary>
        bool CanInfectedBioLeak(PlayerController player);

        /// <summary>Infected kích hoạt phá hoại [Q] làm rò rỉ & quá áp sinh học.</summary>
        void SabotageBioLeak(PlayerState state);

        /// <summary>Kiểm tra DCA/Survivor có thể tương tác giữ [E] 10s để sửa rò rỉ không.</summary>
        bool CanSurvivorRepairLeak(PlayerController player);

        /// <summary>Survivor/DCA hoàn tất giữ [E] 10 giây để khắc phục rò rỉ & reset chuỗi minigame 3 vòng.</summary>
        void CompleteRepairBioLeak(PlayerState state);
    }
}
