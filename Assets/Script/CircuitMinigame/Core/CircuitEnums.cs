namespace Outbreak.CircuitMinigame
{
    /// <summary>
    /// 4 hướng của cổng kết nối theo chiều kim đồng hồ.
    /// </summary>
    public enum CircuitDirection : byte
    {
        Up = 0,
        Right = 1,
        Down = 2,
        Left = 3
    }

    /// <summary>
    /// Phân loại ô bàn mạch điện.
    /// </summary>
    public enum CellType : byte
    {
        Empty = 0,           // Ô trống, cách điện, đóng vai trò chướng ngại vật
        Source = 1,          // Nguồn cấp điện thế ban đầu (V_source)
        Target = 2,          // Đích cần cấp điện thế danh định (V_target)
        Straight = 3,        // Dây thẳng: 2 cổng đối diện (180°)
        Corner = 4,          // Dây góc cua: 2 cổng vuông góc (90°)
        TJunction = 5,       // Ngã ba: 3 cổng kết nối
        Cross = 6,           // Ngã tư: 4 cổng kết nối thông suốt
        VoltageModifier = 7  // Ô điều biến điện áp (chứa DeltaV: +/- Vôn)
    }

    /// <summary>
    /// Trạng thái hoạt động của bàn mạch điện.
    /// </summary>
    public enum CircuitState : byte
    {
        Disconnected = 0,          // Chưa có đường dẫn hợp lệ hai chiều tới Target
        ConnectedWrongVoltage = 1, // Đã nối thông Target nhưng điện áp không đúng mục tiêu
        Overloaded = 2,            // Điện áp vượt ngưỡng an toàn cho phép
        Completed = 3              // Đã nối thông và điện thế đạt chính xác mục tiêu (Thắng)
    }
}
