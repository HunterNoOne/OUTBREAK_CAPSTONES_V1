namespace Outbreak.Game
{
    /// <summary>MG4 – 3 lọ rỗng nhặt từ bàn lab, bắt buộc lắp lại trước khi đong dung dịch.</summary>
    public static class Mg4EmptyPhialItems
    {
        public const string EmptyPhial = "item_mg4_empty_phial";
        public const string EmptyPhialA = "item_mg4_empty_phial_a";
        public const string EmptyPhialB = "item_mg4_empty_phial_b";
        public const string EmptyPhialC = "item_mg4_empty_phial_c";
        public const string EmptyPhialDisplayName = "Lọ Rỗng Pha Chế";
        public const int RequiredCount = 3;

        public static string IdForIndex(int index) => index switch
        {
            0 => EmptyPhialA,
            1 => EmptyPhialB,
            2 => EmptyPhialC,
            _ => string.Empty
        };

        public static string DisplayNameForIndex(int index) => index switch
        {
            0 => "Lọ Rỗng A",
            1 => "Lọ Rỗng B",
            2 => "Lọ Rỗng C",
            _ => EmptyPhialDisplayName
        };

        public static int CountHeld(Outbreak.Inventory.InventoryManager inventory)
        {
            if (inventory == null) return 0;
            int count = 0;
            if (inventory.HasItem(EmptyPhialA)) count++;
            if (inventory.HasItem(EmptyPhialB)) count++;
            if (inventory.HasItem(EmptyPhialC)) count++;
            return count;
        }

        public static bool HoldsAllThree(Outbreak.Inventory.InventoryManager inventory)
            => CountHeld(inventory) >= RequiredCount;

        /// <summary>Giữ id cũ để không gãy inventory / prefab; tên hiển thị = Vaccine gần ổn định.</summary>
        public const string NearStableVaccine = ChemicalMixingStation.PreparedVialItemId;
        public const string NearStableDisplayName = "Vaccine gần ổn định";
        public const string FinalDisplayName = "Ống Vaccine Gốc";
    }
}
