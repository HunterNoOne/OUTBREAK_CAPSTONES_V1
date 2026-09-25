using Fusion;

namespace Outbreak.Inventory
{
    public partial class InventoryManager
    {
        public bool IsNetworkReady => Object != null && Object.IsValid;

        public bool AddItem(string itemId, int amount, float durability)
        {
            if (!AddItem(itemId, amount)) return false;
            if (!HasStateAuthority) return true;
            for (int i = 0; i < INVENTORY_SIZE; i++)
            {
                var item = Items[i];
                if (item.IsEmpty || item.ItemId.ToString() != itemId) continue;
                item.Durability = durability;
                Items.Set(i, item);
                break;
            }
            return true;
        }

        public void UpdateItemDurability(int index, float durability)
        {
            if (index < 0 || index >= INVENTORY_SIZE) return;
            if (HasStateAuthority) SetDurability(index, durability);
            else if (HasInputAuthority) RPC_UpdateItemDurability(index, durability);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_UpdateItemDurability(int index, float durability)
        {
            if (index >= 0 && index < INVENTORY_SIZE) SetDurability(index, durability);
        }

        private void SetDurability(int index, float durability)
        {
            var item = Items[index];
            if (item.IsEmpty) return;
            item.Durability = UnityEngine.Mathf.Clamp(durability, 0f, 100f);
            Items.Set(index, item);
        }
    }
}
