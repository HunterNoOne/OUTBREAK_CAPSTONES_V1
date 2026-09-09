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

        // ─────────────────────────────── Swap ────────────────────────────────

        public void RequestSwapItems(int indexA, int indexB)
        {
            if (HasStateAuthority)
            {
                SwapItems(indexA, indexB);
            }
            else
            {
                RPC_RequestSwapItems(indexA, indexB);
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestSwapItems(int indexA, int indexB)
        {
            SwapItems(indexA, indexB);
        }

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

        // ─────────────────────────────── Use Item ────────────────────────────

        public void RequestUseItem(int slotIndex)
        {
            if (HasStateAuthority)
            {
                UseItem(slotIndex);
            }
            else
            {
                RPC_RequestUseItem(slotIndex);
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestUseItem(int slotIndex)
        {
            UseItem(slotIndex);
        }

        public bool UseItem(int slotIndex)
        {
            if (!HasStateAuthority) return false;
            if (slotIndex < 0 || slotIndex >= INVENTORY_SIZE) return false;

            var item = Items[slotIndex];
            if (item.IsEmpty) return false;

            ItemData data = itemDatabase != null ? itemDatabase.GetById(item.ItemId.ToString()) : null;
            if (data == null) return false;

            bool used = false;
            var playerState = GetComponent<OUTBREAK.Game.PlayerState>();
            var stamina = GetComponent<PlayerStamina>();

            if (data.itemType == ItemType.Consumable)
            {
                if (playerState != null)
                {
                    playerState.DamagePercentage = Mathf.Max(0f, playerState.DamagePercentage - 30f);
                    string lowerId = data.itemId.ToLower();
                    if (lowerId.Contains("vaccine") || lowerId.Contains("cure"))
                    {
                        playerState.CurrentDisease = OUTBREAK.Game.DiseaseType.None;
                    }
                    used = true;
                }

                if (stamina != null)
                {
                    stamina.CurrentStamina = Mathf.Min(stamina.MaxStamina, stamina.CurrentStamina + 40f);
                    used = true;
                }
            }
            else
            {
                used = true;
            }

            if (used)
            {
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
                Debug.Log($"[InventoryManager] Đã sử dụng vật phẩm '{data.itemName}' ở ô {slotIndex}.");
            }

            return used;
        }

        // ─────────────────────────────── Drop / Throw ────────────────────────

        /// <summary>
        /// Thả hoặc chọi item ở ô SelectedSlotIndex ra ngoài thế giới.
        /// </summary>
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

                    Vector3 throwDir = Quaternion.AngleAxis(-angle, Vector3.Cross(forward, Vector3.up)) * forward;
                    rb.AddForce(throwDir.normalized * force, ForceMode.Impulse);
                }

                var pickup = spawnedObj.GetComponent<Interaction.ItemPickupInteractable>();
                if (pickup != null)
                {
                    pickup.InitFromInventory(item.ItemId.ToString(), item.Amount, data);
                }
            }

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
