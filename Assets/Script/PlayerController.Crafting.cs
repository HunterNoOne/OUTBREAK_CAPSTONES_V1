using Fusion;
using Outbreak.Crafting;

public partial class PlayerController
{
    [Networked] private ulong UnlockedRecipes { get; set; }

    public bool HasRecipe(CraftingRecipe recipe) => recipe != null &&
        (recipe.unlockedByDefault || (recipe.unlockIndex >= 0 && recipe.unlockIndex < 64 &&
        (UnlockedRecipes & (1UL << recipe.unlockIndex)) != 0));

    public bool TryUnlockRecipe(CraftingRecipe recipe)
    {
        if (!HasStateAuthority || recipe == null || _playerState == null || !_playerState.IsSurvivor)
            return false;
        if (HasRecipe(recipe)) return true;
        if (recipe.unlockIndex < 0 || recipe.unlockIndex >= 64 || !TryConsumeSkillPoint(recipe.unlockCost))
            return false;
        UnlockedRecipes |= 1UL << recipe.unlockIndex;
        return true;
    }
}
