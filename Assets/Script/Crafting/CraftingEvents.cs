using System;
using Fusion;

namespace Outbreak.Crafting
{
    public static class CraftingEvents
    {
        public static event Action<PlayerRef, CraftingRecipe> ItemCrafted;
        internal static void RaiseItemCrafted(PlayerRef player, CraftingRecipe recipe)
            => ItemCrafted?.Invoke(player, recipe);
    }
}
