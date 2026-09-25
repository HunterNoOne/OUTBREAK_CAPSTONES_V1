using Fusion;
using System;

namespace Outbreak.Inventory
{
    [Serializable]
    public struct InventoryItem : INetworkStruct
    {
        [Networked]
        public NetworkString<_32> ItemId { get; set; }
        
        [Networked]
        public int Amount { get; set; }

        [Networked]
        public float Durability { get; set; } // Lượng pin / độ bền

        public bool IsEmpty => ItemId.ToString() == string.Empty || Amount <= 0;
    }
}
