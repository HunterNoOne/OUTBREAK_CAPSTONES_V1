namespace OUTBREAK.Game
{

    public enum DiseaseType : byte
    {
        None = 0,
        Weakness = 1,     // Nhận nhiều Knockback hơn
        Paralysis = 2,    // Chạy chậm, nhảy thấp, khi gục không thể bò
        Bleeding = 3,     // Từ từ tăng % Sát thương (Chưa triển khai logic DOT ngay lập tức, nhưng có thể dùng cho UI)
        Frenzy = 4        // Dành cho loại đặc biệt
    }
}
