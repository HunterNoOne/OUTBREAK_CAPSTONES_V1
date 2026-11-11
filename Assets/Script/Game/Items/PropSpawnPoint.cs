using UnityEngine;
using System.Collections.Generic;
using Outbreak.Inventory;

namespace Outbreak.Game.Items
{
    public class PropSpawnPoint : MonoBehaviour
    {
        [Header("Spawn Settings")]
        [Tooltip("What types of items can spawn here? Leave empty to allow any.")]
        public List<ItemType> allowedTypes = new List<ItemType>();
        
        public bool IsOccupied { get; set; } = false;

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0, 1, 0, 0.5f); // Green box
            Gizmos.DrawCube(transform.position, new Vector3(0.3f, 0.05f, 0.3f));
            
            Gizmos.color = Color.blue; // Forward direction
            Gizmos.DrawRay(transform.position, transform.forward * 0.3f);
        }
    }
}
