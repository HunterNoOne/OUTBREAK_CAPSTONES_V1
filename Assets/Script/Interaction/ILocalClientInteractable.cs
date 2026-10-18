namespace Outbreak.Interaction
{
    /// <summary>
    /// Giao diện dành cho các vật thể tương tác yêu cầu mở UI hoặc xử lý cục bộ
    /// ngay trên máy người chơi bấm phím tương tác (thay vì chuyển tiếp RPC lên Host).
    /// Ví dụ: Mở giao diện Minigame, bảng chế tạo, bảng nhập mật khẩu.
    /// </summary>
    public interface ILocalClientInteractable : IInteractable
    {
        /// <summary>
        /// Thực thi tương tác cục bộ trên máy client của người chơi đang tương tác.
        /// </summary>
        void OnLocalInteract(PlayerController player);
    }
}
