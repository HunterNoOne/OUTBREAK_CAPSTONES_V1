using Fusion;
using UnityEngine;
using System;

namespace Outbreak.Inventory
{
    public class InventoryManager : NetworkBehaviour
    {
        // 0-3: Toolbar, 4+(BAG_COLUMNS*BAG_ROWS): Bag
        public const int INVENTORY_SIZE = 16; // 4 toolbar + 12 bag (4 cột x 3 hàng)

        [Networked, Capacity(INVENTORY_SIZE)]
        public NetworkArray<InventoryItem> Items { get; }

        /// <summary>Index ô toolbar đang được chọn (0-3). Đồng bộ mạng.</summary>
        [Networked]
        public int SelectedSlotIndex { get; set; }

        [Header("Item Database")]
        [Tooltip("Kéo asset ItemDatabase.asset vào đây")]
        public ItemDatabase itemDatabase;

        [Header("Drop / Throw")]
        [Tooltip("Khoảng cách tính từ người chơi khi thả đồ (m)")]
        [SerializeField] private float dropOffset = 1.2f;
        [Tooltip("Lực đẩy nhỏ khi Drop (không phải throw)")]
        [SerializeField] private float dropImpulse = 2f;

        public Action OnInventoryChanged;

        public override void Spawned()
        {
            OnInventoryChanged?.Invoke();
        }

        // ─────────────────────────────── Add ─────────────────────────────────

        public bool AddItem(string itemId, int amount)
        {
            if (!HasStateAuthority) return false;

            // Tìm ô trống đầu tiên
            for (int i = 0; i < INVENTORY_SIZE; i++)
            {
                if (Items[i].IsEmpty)
                {
                    var newItem = new InventoryItem();
                    newItem.ItemId = itemId;
                    newItem.Amount = amount;
                    Items.Set(i, newItem);

                    RPC_NotifyInventoryChanged();
                    return true;
                }
            }

            Debug.LogWarning("[InventoryManager] Inventory is full!");
            return false;
        }

        // ─────────────────────────────── Remove ──────────────────────────────

        public void RemoveItem(int index)
        {
            if (!HasStateAuthority) return;

            if (index >= 0 && index < INVENTORY_SIZE)
            {
                var emptyItem = new InventoryItem();
                emptyItem.ItemId = string.Empty;
                emptyItem.Amount = 0;
                Items.Set(index, emptyItem);

                RPC_NotifyInventoryChanged();
            }
        }

        public bool HasItem(string itemId, out int index)
        {
            index = -1;
            for (int i = 0; i < INVENTORY_SIZE; i++)
            {
                if (!Items[i].IsEmpty && Items[i].ItemId.ToString() == itemId)
                {
                    index = i;
                    return true;
                }
            }
            return false;
        }

        public void ConsumeItem(int index, int amount = 1)
        {
            if (!HasStateAuthority) return;

            if (index >= 0 && index < INVENTORY_SIZE)
            {
                var item = Items[index];
                if (!item.IsEmpty)
                {
                    if (item.Amount > amount)
                    {
                        item.Amount -= amount;
                        Items.Set(index, item);
                    }
                    else
                    {
                        RemoveItem(index);
                        return; // RemoveItem already calls RPC_NotifyInventoryChanged
                    }
                    RPC_NotifyInventoryChanged();
                }
            }
        }

        // ─────────────────────────────── Swap ────────────────────────────────

        public void SwapItems(int indexA, int indexB)
        {
            if (!HasStateAuthority) return;

            if (indexA >= 0 && indexA < INVENTORY_SIZE && indexB >= 0 && indexB < INVENTORY_SIZE)
            {
                var temp = Items[indexA];
                Items.Set(indexA, Items[indexB]);
                Items.Set(indexB, temp);

                RPC_NotifyInventoryChanged();
            }
        }

        // ─────────────────────────────── Drop / Throw ────────────────────────

        /// <summary>
        /// Thả hoặc chọi item ở ô SelectedSlotIndex ra ngoài thế giới.
        /// </summary>
        /// <param name="origin">Vị trí phát ra (vd: camera position)</param>
        /// <param name="forward">Hướng nhìn của người chơi</param>
        /// <param name="isThrow">true = chọi mạnh, false = thả nhẹ</param>
        public void DropSelectedItem(Vector3 origin, Vector3 forward, bool isThrow)
        {
            if (!HasStateAuthority) return;
            if (Runner == null) return;

            int slotIndex = SelectedSlotIndex;
            if (slotIndex < 0 || slotIndex >= INVENTORY_SIZE) return;

            var item = Items[slotIndex];
            if (item.IsEmpty) return;

            // Tra cứu data để lấy prefab
            ItemData data = itemDatabase != null ? itemDatabase.GetById(item.ItemId.ToString()) : null;
            if (data == null || data.dropPrefab == null)
            {
                Debug.LogWarning($"[InventoryManager] Không tìm thấy ItemData hoặc dropPrefab cho itemId='{item.ItemId}'");
                return;
            }

            // Vị trí spawn: trước mặt người chơi một khoảng dropOffset
            Vector3 spawnPos = origin + forward.normalized * dropOffset + Vector3.up * 0.3f;
            Quaternion spawnRot = Quaternion.LookRotation(forward);

            // Spawn prefab lên mạng
            NetworkObject spawnedObj = Runner.Spawn(
                data.dropPrefab,
                spawnPos,
                spawnRot,
                inputAuthority: null);

            // Áp lực Throw nếu cần
            if (spawnedObj != null)
            {
                var rb = spawnedObj.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    float angle = isThrow ? data.throwAngle : 5f;
                    float force = isThrow ? data.throwForce : dropImpulse;

                    // Góc ngẩng
                    Vector3 throwDir = Quaternion.AngleAxis(-angle, Vector3.Cross(forward, Vector3.up)) * forward;
                    rb.AddForce(throwDir.normalized * force, ForceMode.Impulse);
                }

                // Gán dữ liệu item cho interactable
                var pickup = spawnedObj.GetComponent<Interaction.ItemPickupInteractable>();
                if (pickup != null)
                {
                    pickup.InitFromInventory(item.ItemId.ToString(), item.Amount, data);
                }
            }

            // Giảm số lượng hoặc xóa ô
            if (item.Amount > 1)
            {
                var updated = new InventoryItem();
                updated.ItemId = item.ItemId;
                updated.Amount = item.Amount - 1;
                Items.Set(slotIndex, updated);
            }
            else
            {
                RemoveItem(slotIndex);
            }

            RPC_NotifyInventoryChanged();
        }

        // ─────────────────────────────── RPC ─────────────────────────────────

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyInventoryChanged()
        {
            OnInventoryChanged?.Invoke();
        }
    }
}
