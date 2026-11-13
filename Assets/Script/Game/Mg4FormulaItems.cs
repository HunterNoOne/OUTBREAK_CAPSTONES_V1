using Outbreak.Inventory;

namespace Outbreak.Game
{
    /// <summary>Item IDs for MG4 formula fragments → assembled document.</summary>
    public static class Mg4FormulaItems
    {
        public const string Frag1 = "item_mg4_formula_frag_1";
        public const string Frag2 = "item_mg4_formula_frag_2";
        public const string Frag3 = "item_mg4_formula_frag_3";
        public const string Complete = "item_mg4_formula_complete";

        public static string FragmentId(int pageNumber) => pageNumber switch
        {
            1 => Frag1,
            2 => Frag2,
            3 => Frag3,
            _ => string.Empty
        };

        public static string FragmentDisplayName(int pageNumber) => pageNumber switch
        {
            1 => "Mảnh Phiếu Công Thức 1/3",
            2 => "Mảnh Phiếu Công Thức 2/3",
            3 => "Mảnh Phiếu Công Thức 3/3",
            _ => "Mảnh Phiếu Công Thức"
        };

        public const string CompleteDisplayName = "Phiếu Công Thức (Bản Chính Thức)";

        /// <summary>Túi đã có đúng mảnh này, hoặc đã có bản chính thức.</summary>
        public static bool HoldsFragmentOrComplete(PlayerController player, int pageNumber)
        {
            InventoryManager inventory = player != null ? player.Inventory : null;
            if (inventory == null) return false;
            string itemId = FragmentId(pageNumber);
            if (string.IsNullOrEmpty(itemId)) return false;
            return inventory.HasItem(itemId) || inventory.HasItem(Complete);
        }
    }
}
