using System;
using UnityEngine;

namespace Outbreak.Crafting
{
    public enum CraftingStationType : byte
    {
        Medical = 0
    }

    [Serializable]
    public struct CraftingIngredient
    {
        public string itemId;
        [Min(1)] public int amount;
    }

    [CreateAssetMenu(fileName = "CraftingRecipe", menuName = "Outbreak/Crafting/Recipe")]
    public sealed class CraftingRecipe : ScriptableObject
    {
        [Header("Identity")]
        public string recipeId;
        public string displayName;
        [TextArea(2, 4)] public string description;
        public Sprite icon;

        [Header("Requirements")]
        public CraftingStationType stationType = CraftingStationType.Medical;
        public CraftingIngredient[] ingredients;
        [Min(0.1f)] public float craftDuration = 5f;
        [Min(0)] public int skillPointCost;

        [Header("Personal Unlock")]
        public bool unlockedByDefault = true;
        [Range(0, 63)] public int unlockIndex;
        [Min(0)] public int unlockCost = 1;

        [Header("Output")]
        public string outputItemId;
        [Min(1)] public int outputAmount = 1;
    }
}
