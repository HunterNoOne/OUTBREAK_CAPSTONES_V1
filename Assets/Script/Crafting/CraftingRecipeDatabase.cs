using System;
using System.Collections.Generic;
using UnityEngine;

namespace Outbreak.Crafting
{
    [CreateAssetMenu(fileName = "CraftingRecipeDatabase", menuName = "Outbreak/Crafting/Recipe Database")]
    public sealed class CraftingRecipeDatabase : ScriptableObject
    {
        [SerializeField] private List<CraftingRecipe> recipes = new();
        public IReadOnlyList<CraftingRecipe> Recipes => recipes;

        public CraftingRecipe GetById(string recipeId)
        {
            if (string.IsNullOrWhiteSpace(recipeId)) return null;
            return recipes.Find(recipe => recipe != null
                && string.Equals(recipe.recipeId, recipeId, StringComparison.OrdinalIgnoreCase));
        }
    }
}
