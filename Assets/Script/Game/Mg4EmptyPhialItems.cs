namespace Outbreak.Game
{
    /// <summary>MG4 – 3 lọ rỗng nhặt từ bàn lab, bắt buộc lắp lại trước khi đong dung dịch.</summary>
    public static class Mg4EmptyPhialItems
    {
        public const string EmptyPhial = "item_mg4_empty_phial";
        public const string EmptyPhialDisplayName = "Lọ Rỗng Pha Chế";
        public const int RequiredCount = 3;

        /// <summary>Giữ id cũ để không gãy inventory / prefab; tên hiển thị = Vaccine gần ổn định.</summary>
        public const string NearStableVaccine = ChemicalMixingStation.PreparedVialItemId;
        public const string NearStableDisplayName = "Vaccine gần ổn định";
    }
}
