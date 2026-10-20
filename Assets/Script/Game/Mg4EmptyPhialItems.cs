namespace Outbreak.Game
{
    /// <summary>MG4 – 3 lọ rỗng nhặt từ bàn lab, bắt buộc lắp lại trước khi đong dung dịch.</summary>
    public static class Mg4EmptyPhialItems
    {
        public const string EmptyPhial = "item_mg4_empty_phial";
        public const string EmptyPhialDisplayName = "Lọ Rỗng Pha Chế";
        public const int RequiredCount = 3;

        /// <summary>Ống sau khi đong, chưa điều nhiệt. Id vẫn là item_mg4_prepared_vial.</summary>
        public const string NearStableVaccine = ChemicalMixingStation.PreparedVialItemId;
        public const string NearStableDisplayName = "Vaccine gần hoàn thiện";

        /// <summary>Ống sau khi điều nhiệt về 50/50/50. Id vẫn là item_vaccine_fever.</summary>
        public const string FinalDisplayName = "Vaccine hoàn thiện";
    }
}
