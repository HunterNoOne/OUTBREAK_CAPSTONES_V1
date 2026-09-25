using Fusion;
using System;

namespace Outbreak.Inventory
{
    [Serializable]
    public struct InventoryItem : INetworkStruct
    {
        public NetworkString<_32> ItemId;
        
        public int Amount;

        public float Durability; // Lượng pin / độ bền

        [Networked]
        public float Durability { get; set; } // Lượng pin / độ bền

        public bool IsEmpty => ItemId.ToString() == string.Empty || Amount <= 0;
    }
}
