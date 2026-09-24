using System.Collections.Generic;
using Fusion;
using Outbreak.Inventory;
using Outbreak.Interaction;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Outbreak.Crafting
{
    public sealed class CraftingLootDirector : MonoBehaviour
    {
        private readonly HashSet<string> activated = new();
        public static CraftingLootDirector For(NetworkRunner runner) =>
            runner.GetComponent<CraftingLootDirector>() ?? runner.gameObject.AddComponent<CraftingLootDirector>();

        public bool EnsureLoot(NetworkRunner runner, Scene scene, CraftingRecipe recipe, ItemDatabase database)
        {
            if (!runner.IsServer || database == null) return false;
            string key = scene.handle + ":" + recipe.recipeId;
            if (activated.Contains(key)) return true;
            var points = new List<CraftingLootSpawnPoint>();
            foreach (var point in FindObjectsByType<CraftingLootSpawnPoint>(FindObjectsSortMode.None))
                if (point.gameObject.scene == scene && point.Available(runner, recipe.recipeId)) points.Add(point);
            if (recipe.ingredients == null || points.Count < recipe.ingredients.Length) return false;
            foreach (var ingredient in recipe.ingredients)
                if (database.GetById(ingredient.itemId)?.dropPrefab == null) return false;
            var spawned = new List<NetworkObject>();
            var reserved = new List<CraftingLootSpawnPoint>();
            try
            {
                foreach (var ingredient in recipe.ingredients)
                {
                    int index = Random.Range(0, points.Count);
                    var point = points[index]; points.RemoveAt(index);
                    var item = database.GetById(ingredient.itemId);
                    var obj = runner.Spawn(item.dropPrefab, point.transform.position + Vector3.up * 0.05f,
                        point.transform.rotation);
                    if (obj == null) throw new System.InvalidOperationException("Loot spawn failed");
                    spawned.Add(obj);
                    var pickup = obj.GetComponent<ItemPickupInteractable>();
                    pickup.NetworkItemId = ingredient.itemId;
                    pickup.NetworkItemName = item.itemName;
                    pickup.NetworkAmount = ingredient.amount;
                    point.Reserve(runner); reserved.Add(point);
                }
                activated.Add(key);
                return true;
            }
            catch (System.Exception exception)
            {
                foreach (var obj in spawned) if (obj != null && obj.IsValid) runner.Despawn(obj);
                foreach (var point in reserved) point.Release();
                Debug.LogException(exception);
                return false;
            }
        }
    }
}
