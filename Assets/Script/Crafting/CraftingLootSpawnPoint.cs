using Fusion;
using UnityEngine;

namespace Outbreak.Crafting
{
    public sealed class CraftingLootSpawnPoint : MonoBehaviour
    {
        [Tooltip("Empty accepts every recipe; otherwise enter its recipe ID.")]
        public string recipeId;
        private NetworkRunner owner;
        private bool used;
        public bool Available(NetworkRunner runner, string recipe) =>
            (!used || owner != runner) && (string.IsNullOrEmpty(recipeId) || recipeId == recipe);
        public void Reserve(NetworkRunner runner) { owner = runner; used = true; }
        public void Release() { used = false; }
        private void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.2f, 0.2f);
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up);
        }
    }
}
