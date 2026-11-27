using Outbreak.Inventory;

namespace Outbreak.Game
{
    /// <summary>Item IDs for MG4 formula USBs and decoded drive.</summary>
    public static class Mg4FormulaItems
    {
        public const string Frag1 = "item_mg4_formula_1";
        public const string Frag2 = "item_mg4_formula_2";
        public const string Frag3 = "item_mg4_formula_3";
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
            1 => "Formula USB 1/3",
            2 => "Formula USB 2/3",
            3 => "Formula USB 3/3",
            _ => "Formula USB"
        };

        public const string CompleteDisplayName = "Decoded Formula Drive";

        /// <summary>Returns true if the player holds this USB or the decoded drive.</summary>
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
