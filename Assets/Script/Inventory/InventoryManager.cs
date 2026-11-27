using Fusion;
using UnityEngine;
using System;
using System.Collections.Generic;
using Outbreak.Crafting;

namespace Outbreak.Inventory
{
    public class InventoryManager : NetworkBehaviour
    {
        [Serializable]
        private class StartingItem
        {
            public string itemId = "item_flashlight";
            [Min(1)] public int amount = 1;
            [Range(0f, 100f)] public float durability = 100f;
        }

        [Serializable]
        private class RoleStartingItems
        {
            public OUTBREAK.Core.PlayerRole role;
            public List<StartingItem> items = new List<StartingItem>();
        }

        // 0-4: Toolbar, 5+(BAG_COLUMNS*BAG_ROWS): Bag
        public const int TOOLBAR_SIZE = 5; // 5 ô thanh phím tắt (Toolbar)
        public const int INVENTORY_SIZE = 17; // 5 toolbar + 12 bag (4 cột x 3 hàng)

        [Networked, Capacity(INVENTORY_SIZE)]
        public NetworkArray<InventoryItem> Items { get; }

        /// <summary>Index ô toolbar đang được chọn (0-3). Đồng bộ mạng.</summary>
        [Networked]
        public int SelectedSlotIndex { get; set; }

        // Networked properties chỉ hợp lệ sau callback Spawned() của chính component này.
        private bool _isNetworkReady;
        public bool IsNetworkReady => _isNetworkReady;
        private readonly InventoryItem[] _lastRenderedItems = new InventoryItem[INVENTORY_SIZE];
        private int _lastRenderedSelectedSlot = -1;
        private bool _hasRenderedInventory;

        [Header("Item Database")]
        [Tooltip("Kéo asset ItemDatabase.asset vào đây")]
        public ItemDatabase itemDatabase;

        [Header("Drop / Throw")]
        [Tooltip("Khoảng cách tính từ người chơi khi thả đồ (m)")]
#pragma warning disable CS0414
        [SerializeField] private float dropOffset = 1.2f;
#pragma warning restore CS0414
        [Tooltip("Lực đẩy nhỏ khi Drop (không phải throw)")]
        [SerializeField] private float dropImpulse = 2f;

        [Header("Starting Items")]
        [Tooltip("Danh sách vật phẩm cấp theo role khi nhân vật xuất hiện trong map trận đấu. Để trống trên prefab nhân vật lobby.")]
        [SerializeField] private List<RoleStartingItems> startingItemsByRole = new List<RoleStartingItems>
        {
            new RoleStartingItems
            {
                role = OUTBREAK.Core.PlayerRole.DCA,
                items = new List<StartingItem>
                {
                    new StartingItem { itemId = "item_flashlight", amount = 1, durability = 100f }
                }
            },
            new RoleStartingItems
            {
                role = OUTBREAK.Core.PlayerRole.Survivor,
                items = new List<StartingItem>
                {
                    new StartingItem { itemId = "item_flashlight", amount = 1, durability = 100f }
                }
            },
            new RoleStartingItems
            {
                role = OUTBREAK.Core.PlayerRole.Infected,
                items = new List<StartingItem>()
            }
        };

        private bool _startingItemsGranted;

        public Action OnInventoryChanged;
        public Action OnNetworkReady;

        public override void Spawned()
        {
            _isNetworkReady = true;
            OnNetworkReady?.Invoke();
            OnInventoryChanged?.Invoke();
            TryGrantStartingItemsForRole();
        }

        public void GrantStartingItems(OUTBREAK.Core.PlayerRole role)
        {
            if (!_isNetworkReady
                || !HasStateAuthority
                || _startingItemsGranted
                || OUTBREAK.Game.MapSpawnManager.Instance == null)
            {
                return;
            }
            _startingItemsGranted = true;

            RoleStartingItems roleItems = null;
            if (startingItemsByRole != null)
            {
                foreach (RoleStartingItems configuredRole in startingItemsByRole)
                {
                    if (configuredRole == null || configuredRole.role != role) continue;
                    if (roleItems != null)
                    {
                        Debug.LogError($"[InventoryManager] Có nhiều loadout khởi đầu cho role '{role}'.", this);
                        return;
                    }
                    roleItems = configuredRole;
                }
            }

            if (roleItems == null || roleItems.items == null || roleItems.items.Count == 0) return;
            HashSet<string> processedItemIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (StartingItem startingItem in roleItems.items)
            {
                if (startingItem == null || string.IsNullOrWhiteSpace(startingItem.itemId) || startingItem.amount <= 0)
                {
                    Debug.LogWarning("[InventoryManager] Bỏ qua cấu hình vật phẩm khởi đầu không hợp lệ.", this);
                    continue;
                }

                string itemId = startingItem.itemId.Trim();
                if (!processedItemIds.Add(itemId))
                {
                    Debug.LogWarning($"[InventoryManager] ID '{itemId}' bị lặp trong danh sách vật phẩm khởi đầu; hãy dùng một dòng và chỉnh Amount.", this);
                    continue;
                }

                if (HasItem(itemId)) continue;

                ItemData itemData = itemDatabase != null ? itemDatabase.GetById(itemId) : null;
                if (itemData == null)
                {
                    Debug.LogError($"[InventoryManager] Không tìm thấy ItemData cho vật phẩm khởi đầu '{itemId}'.", this);
                    continue;
                }

                int maxStack = Mathf.Max(1, itemData.maxStack);
                int remaining = startingItem.amount;
                int requestedAmount = remaining;
                while (remaining > 0)
                {
                    int amountToAdd = Mathf.Min(remaining, maxStack);
                    if (!CanAddItem(itemId, amountToAdd)
                        || !AddItem(itemId, amountToAdd, startingItem.durability))
                    {
                        Debug.LogError($"[InventoryManager] Không thể cấp đủ vật phẩm khởi đầu '{itemId}'.", this);
                        break;
                    }

                    remaining -= amountToAdd;
                }

                if (remaining == 0)
                {
                    Debug.Log($"[InventoryManager] Đã cấp {requestedAmount} '{itemId}' khởi đầu cho role '{role}'.", this);
                }
            }
        }

        private void TryGrantStartingItemsForRole()
        {
            if (!HasStateAuthority || OUTBREAK.Game.MapSpawnManager.Instance == null) return;

            OUTBREAK.Game.PlayerState playerState = GetComponent<OUTBREAK.Game.PlayerState>();
            if (playerState == null || !playerState.IsNetworkReady) return;

            GrantStartingItems(playerState.CurrentRole);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _isNetworkReady = false;
            _hasRenderedInventory = false;
        }

        public override void Render()
        {
            if (!_isNetworkReady) return;
            bool changed = !_hasRenderedInventory
                           || SelectedSlotIndex != _lastRenderedSelectedSlot;
            for (int i = 0; i < INVENTORY_SIZE; i++)
            {
                InventoryItem current = Items[i];
                InventoryItem previous = _lastRenderedItems[i];
                if (!_hasRenderedInventory
                    || !string.Equals(current.ItemId.ToString(), previous.ItemId.ToString(),
                        StringComparison.Ordinal)
                    || current.Amount != previous.Amount
                    || !Mathf.Approximately(current.Durability, previous.Durability))
                    changed = true;
                _lastRenderedItems[i] = current;
            }
            _lastRenderedSelectedSlot = SelectedSlotIndex;
            _hasRenderedInventory = true;
            if (changed) OnInventoryChanged?.Invoke();
        }

        // ─────────────────────────────── Add ─────────────────────────────────

        public bool AddItem(string itemId, int amount, float durability = 100f)
        {
            if (!HasStateAuthority) return false;
            if (string.IsNullOrEmpty(itemId) || amount <= 0) return false;

            ItemData data = itemDatabase != null ? itemDatabase.GetById(itemId) : null;
            int maxStack = data != null ? data.maxStack : 1;

            // 1. Kiểm tra cộng dồn vào các ô đã có cùng itemId (ưu tiên 4 ô toolbar rồi đến 12 ô bag)
            for (int i = 0; i < INVENTORY_SIZE; i++)
            {
                if (!Items[i].IsEmpty && string.Equals(Items[i].ItemId.ToString(), itemId, StringComparison.OrdinalIgnoreCase))
                {
                    int spaceLeft = maxStack - Items[i].Amount;
                    if (spaceLeft > 0)
                    {
                        int addAmt = Mathf.Min(spaceLeft, amount);
                        var updated = new InventoryItem();
                        updated.ItemId = Items[i].ItemId;
                        updated.Amount = Items[i].Amount + addAmt;
                        updated.Durability = Items[i].Durability; // Giữ nguyên độ bền cũ
                        Items.Set(i, updated);

                        amount -= addAmt;
                        if (amount <= 0)
                        {
                            RPC_NotifyInventoryChanged();
                            return true;
                        }
                    }
                }
            }

            // 2. Tìm ô trống (ưu tiên toolbar 0-3, sau đó đến bag 4-15)
            for (int i = 0; i < INVENTORY_SIZE; i++)
            {
                if (Items[i].IsEmpty)
                {
                    var newItem = new InventoryItem();
                    newItem.ItemId = itemId;
                    newItem.Amount = amount;
                    newItem.Durability = durability;
                    Items.Set(i, newItem);

                    RPC_NotifyInventoryChanged();
                    return true;
                }
            }

            Debug.LogWarning($"[InventoryManager] Toàn bộ kho đồ ({INVENTORY_SIZE} ô) đã đầy! Không thể nhặt thêm '{itemId}'.");
            return false;
        }

        public bool AddItemToToolbarAndSelect(string itemId, int amount = 1, float durability = 100f)
        {
            if (!HasStateAuthority || string.IsNullOrEmpty(itemId) || amount <= 0) return false;

            ItemData data = itemDatabase != null ? itemDatabase.GetById(itemId) : null;
            int maxStack = data != null ? data.maxStack : 1;
            int slot = -1;

            for (int i = 0; i < TOOLBAR_SIZE; i++)
            {
                if (!Items[i].IsEmpty
                    && string.Equals(Items[i].ItemId.ToString(), itemId, StringComparison.OrdinalIgnoreCase)
                    && maxStack - Items[i].Amount >= amount)
                {
                    slot = i;
                    break;
                }
            }

            if (slot < 0)
            {
                for (int i = 0; i < TOOLBAR_SIZE; i++)
                {
                    if (Items[i].IsEmpty)
                    {
                        slot = i;
                        break;
                    }
                }
            }

            if (slot < 0) return false;

            InventoryItem item = Items[slot];
            if (item.IsEmpty)
            {
                item.ItemId = itemId;
                item.Amount = amount;
                item.Durability = durability;
            }
            else
            {
                item.Amount += amount;
            }

            Items.Set(slot, item);
            SelectedSlotIndex = slot;
            RPC_NotifyInventoryChanged();
            return true;
        }

        /// <summary>Place a newly made vial in hand, moving the held item to the bag if the toolbar is full.</summary>
        public bool AddItemToHandWithBagFallback(string itemId, int amount = 1)
        {
            if (AddItemToToolbarAndSelect(itemId, amount)) return true;
            if (!HasStateAuthority || !CanAddItem(itemId, amount)) return false;
            ItemData data = itemDatabase != null ? itemDatabase.GetById(itemId) : null;
            if (data == null || amount > Mathf.Max(1, data.maxStack)) return false;

            int bagSlot = -1;
            for (int i = TOOLBAR_SIZE; i < INVENTORY_SIZE; i++)
            {
                if (!Items[i].IsEmpty) continue;
                bagSlot = i;
                break;
            }
            if (bagSlot < 0) return false;

            int handSlot = SelectedSlotIndex >= 0 && SelectedSlotIndex < TOOLBAR_SIZE
                ? SelectedSlotIndex : 0;
            InventoryItem[] snapshot = CreateSnapshot();
            snapshot[bagSlot] = snapshot[handSlot];
            snapshot[handSlot] = new InventoryItem
            {
                ItemId = itemId,
                Amount = amount,
                Durability = 100f
            };
            SelectedSlotIndex = handSlot;
            CommitSnapshot(snapshot);
            return true;
        }

        public bool CanAddItem(string itemId, int amount = 1)
        {
            return !string.IsNullOrEmpty(itemId) && amount > 0
                && TryAddToSnapshot(CreateSnapshot(), itemId, amount);
        }

        /// <summary>
        /// Yêu cầu thêm vật phẩm - an toàn trên cả Host và Client thông qua RPC.
        /// </summary>
        public void RequestAddItem(string itemId, int amount, float durability = 100f)
        {
            if (HasStateAuthority || (Object == null || !Object.IsValid))
            {
                AddItem(itemId, amount, durability);
            }
            else
            {
                RPC_RequestAddItem(itemId, amount, durability);
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestAddItem(string itemId, int amount, float durability)
        {
            AddItem(itemId, amount, durability);
        }

        public bool IsFull()
        {
            for (int i = 0; i < INVENTORY_SIZE; i++)
            {
                if (Items[i].IsEmpty) return false;
            }
            return true;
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
                if (!Items[i].IsEmpty
                    && string.Equals(Items[i].ItemId.ToString(), itemId, StringComparison.OrdinalIgnoreCase))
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

        public void RequestSelectSlot(int index)
        {
            if (index < 0 || index >= INVENTORY_SIZE) return;
            if (HasStateAuthority || (Object == null || !Object.IsValid))
            {
                SelectedSlotIndex = index;
            }
            else
            {
                RPC_RequestSelectSlot(index);
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestSelectSlot(int index)
        {
            if (index >= 0 && index < INVENTORY_SIZE)
            {
                SelectedSlotIndex = index;
            }
        }

        // ─────────────────────────────── Swap ────────────────────────────────

        public void RequestSwapItems(int indexA, int indexB)
        {
            if (HasStateAuthority || (Object == null || !Object.IsValid))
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
            if (!HasStateAuthority && Object != null && Object.IsValid) return;

            if (indexA >= 0 && indexA < INVENTORY_SIZE && indexB >= 0 && indexB < INVENTORY_SIZE)
            {
                var itemA = Items[indexA];
                var itemB = Items[indexB];

                string idA = itemA.ItemId.ToString().ToLower();
                string idB = itemB.ItemId.ToString().ToLower();

                // Nếu cả hai ô cùng loại item và có thể cộng dồn (Stacking)
                if (!itemA.IsEmpty && !itemB.IsEmpty && string.Equals(idA, idB, StringComparison.OrdinalIgnoreCase))
                {
                    ItemData stackData = itemDatabase != null ? itemDatabase.GetById(itemA.ItemId.ToString()) : null;
                    int maxStack = stackData != null ? stackData.maxStack : 1;
                    if (maxStack > 1)
                    {
                        int spaceInB = maxStack - itemB.Amount;
                        if (spaceInB > 0)
                        {
                            int moveAmt = Mathf.Min(spaceInB, itemA.Amount);
                            itemB.Amount += moveAmt;
                            itemA.Amount -= moveAmt;

                            if (itemA.Amount <= 0)
                            {
                                itemA = new InventoryItem();
                            }

                            Items.Set(indexA, itemA);
                            Items.Set(indexB, itemB);
                            RPC_NotifyInventoryChanged();
                            return;
                        }
                    }
                }

                var temp = itemA;
                Items.Set(indexA, itemB);
                Items.Set(indexB, temp);

                RPC_NotifyInventoryChanged();
            }
        }

        // ─────────────────────────────── Query & Helper ───────────────────────

        public bool HasItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || Object == null || !Object.IsValid) return false;
            for (int i = 0; i < INVENTORY_SIZE; i++)
            {
                if (!Items[i].IsEmpty && string.Equals(Items[i].ItemId.ToString(), itemId, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public bool RemoveItemById(string itemId, int count = 1)
        {
            if (!HasStateAuthority || string.IsNullOrEmpty(itemId) || count <= 0) return false;
            InventoryItem[] snapshot = CreateSnapshot();
            if (!TryRemoveFromSnapshot(snapshot, itemId, count)) return false;
            CommitSnapshot(snapshot);
            return true;
        }

        /// <summary>
        /// Yêu cầu xóa vật phẩm theo ID - an toàn trên cả Host và Client thông qua RPC.
        /// </summary>
        public void RequestRemoveItemById(string itemId, int count = 1)
        {
            if (HasStateAuthority || (Object == null || !Object.IsValid))
            {
                RemoveItemById(itemId, count);
            }
            else
            {
                RPC_RequestRemoveItemById(itemId, count);
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestRemoveItemById(string itemId, int count)
        {
            RemoveItemById(itemId, count);
        }

        public int CountItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return 0;
            return CountInSnapshot(CreateSnapshot(), itemId);
        }

        public bool CanCraft(CraftingRecipe recipe)
        {
            if (recipe == null || recipe.ingredients == null || string.IsNullOrEmpty(recipe.outputItemId))
                return false;
            InventoryItem[] snapshot = CreateSnapshot();
            foreach (CraftingIngredient ingredient in recipe.ingredients)
            {
                if (string.IsNullOrEmpty(ingredient.itemId) || ingredient.amount <= 0
                    || !TryRemoveFromSnapshot(snapshot, ingredient.itemId, ingredient.amount))
                    return false;
            }
            return TryAddToSnapshot(snapshot, recipe.outputItemId, recipe.outputAmount);
        }

        public bool TryCraftTransaction(CraftingRecipe recipe)
        {
            if (!HasStateAuthority || recipe == null || recipe.ingredients == null
                || string.IsNullOrEmpty(recipe.outputItemId) || recipe.outputAmount <= 0)
                return false;

            InventoryItem[] snapshot = CreateSnapshot();
            foreach (CraftingIngredient ingredient in recipe.ingredients)
            {
                if (string.IsNullOrEmpty(ingredient.itemId) || ingredient.amount <= 0
                    || !TryRemoveFromSnapshot(snapshot, ingredient.itemId, ingredient.amount))
                    return false;
            }
            if (!TryAddToSnapshot(snapshot, recipe.outputItemId, recipe.outputAmount)) return false;
            CommitSnapshot(snapshot);
            return true;
        }

        // -- MG4: Combine 3 formula fragments -> official sheet -----------------

        public bool CanCombineMg4Formula()
        {
            return HasItem(Outbreak.Game.Mg4FormulaItems.Frag1)
                   && HasItem(Outbreak.Game.Mg4FormulaItems.Frag2)
                   && HasItem(Outbreak.Game.Mg4FormulaItems.Frag3)
                   && !HasItem(Outbreak.Game.Mg4FormulaItems.Complete);
        }

        public void RequestCombineMg4Formula()
        {
            bool isNetworkActive = Object != null && Runner != null && Runner.IsRunning;
            if (!isNetworkActive || HasStateAuthority)
                TryCombineMg4FormulaOnAuthority();
            else
                RPC_RequestCombineMg4Formula();
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestCombineMg4Formula()
        {
            TryCombineMg4FormulaOnAuthority();
        }

        private bool TryCombineMg4FormulaOnAuthority()
        {
            bool isNetworkActive = Object != null && Object.IsValid && Runner != null && Runner.IsRunning;
            if (isNetworkActive && !HasStateAuthority) return false;
            if (!CanCombineMg4Formula()) return false;

            InventoryItem[] snapshot = CreateSnapshot();
            if (!TryRemoveFromSnapshot(snapshot, Outbreak.Game.Mg4FormulaItems.Frag1, 1)
                || !TryRemoveFromSnapshot(snapshot, Outbreak.Game.Mg4FormulaItems.Frag2, 1)
                || !TryRemoveFromSnapshot(snapshot, Outbreak.Game.Mg4FormulaItems.Frag3, 1)
                || !TryAddToSnapshot(snapshot, Outbreak.Game.Mg4FormulaItems.Complete, 1))
                return false;

            for (int i = 0; i < TOOLBAR_SIZE; i++)
            {
                if (!snapshot[i].IsEmpty
                    && string.Equals(snapshot[i].ItemId.ToString(),
                        Outbreak.Game.Mg4FormulaItems.Complete, StringComparison.OrdinalIgnoreCase))
                {
                    SelectedSlotIndex = i;
                    break;
                }
            }
            CommitSnapshot(snapshot);

            if (isNetworkActive)
                RPC_NotifyMg4FormulaCombined();
            else
                Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                    "Decoded 3 USBs -> Formula unlocked. Press E at the Computer Terminal to view.");
            return true;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority)]
        private void RPC_NotifyMg4FormulaCombined()
        {
            Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                "Decoded 3 USBs -> Formula unlocked. Press E at the Computer Terminal to view.");
        }

        public void RequestGrantDecodedFormula(string itemId = null)
        {
            string targetId = string.IsNullOrEmpty(itemId) ? Outbreak.Game.Mg4FormulaItems.Complete : itemId;
            bool isNetworkActive = Object != null && Object.IsValid && Runner != null && Runner.IsRunning;
            if (!isNetworkActive || HasStateAuthority)
            {
                TryGrantDecodedFormulaOnAuthority(targetId);
            }
            else
            {
                RPC_RequestGrantDecodedFormula(targetId);
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestGrantDecodedFormula(string itemId)
        {
            TryGrantDecodedFormulaOnAuthority(itemId);
        }

        private bool TryGrantDecodedFormulaOnAuthority(string itemId)
        {
            bool isNetworkActive = Object != null && Object.IsValid && Runner != null && Runner.IsRunning;
            if (isNetworkActive && !HasStateAuthority) return false;
            if (string.IsNullOrEmpty(itemId) || HasItem(itemId)) return false;

            if (!AddItem(itemId, 1)) return false;

            if (isNetworkActive)
            {
                RPC_NotifyMg4FormulaCombined();
            }
            else
            {
                Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                    "Decoded 3 USBs -> Formula unlocked. Press E at the Computer Terminal to view.");
            }

            return true;
        }

        private InventoryItem[] CreateSnapshot()
        {
            InventoryItem[] snapshot = new InventoryItem[INVENTORY_SIZE];
            if (Object == null || !Object.IsValid) return snapshot;
            for (int i = 0; i < INVENTORY_SIZE; i++) snapshot[i] = Items[i];
            return snapshot;
        }

        private static int CountInSnapshot(InventoryItem[] snapshot, string itemId)
        {
            int total = 0;
            foreach (InventoryItem item in snapshot)
            {
                if (!item.IsEmpty && string.Equals(item.ItemId.ToString(), itemId, StringComparison.OrdinalIgnoreCase))
                    total += item.Amount;
            }
            return total;
        }

        private static bool TryRemoveFromSnapshot(InventoryItem[] snapshot, string itemId, int amount)
        {
            if (CountInSnapshot(snapshot, itemId) < amount) return false;
            for (int i = 0; i < snapshot.Length && amount > 0; i++)
            {
                InventoryItem item = snapshot[i];
                if (item.IsEmpty || !string.Equals(item.ItemId.ToString(), itemId, StringComparison.OrdinalIgnoreCase))
                    continue;
                int removed = Mathf.Min(item.Amount, amount);
                item.Amount -= removed;
                amount -= removed;
                if (item.Amount <= 0) item.ItemId = string.Empty;
                snapshot[i] = item;
            }
            return amount == 0;
        }

        private bool TryAddToSnapshot(InventoryItem[] snapshot, string itemId, int amount)
        {
            if (string.IsNullOrEmpty(itemId) || amount <= 0) return false;
            if (itemDatabase == null)
            {
                Debug.LogWarning($"[InventoryManager] itemDatabase bị NULL! Hãy gán ItemDatabase vào Player prefab.");
                return false;
            }
            ItemData data = itemDatabase.GetById(itemId);
            if (data == null)
            {
                Debug.LogWarning($"[InventoryManager] Không tìm thấy '{itemId}' trong ItemDatabase!");
                return false;
            }
            int maxStack = Mathf.Max(1, data.maxStack);

            for (int i = 0; i < snapshot.Length && amount > 0; i++)
            {
                InventoryItem item = snapshot[i];
                if (item.IsEmpty || !string.Equals(item.ItemId.ToString(), itemId, StringComparison.OrdinalIgnoreCase))
                    continue;
                int added = Mathf.Min(maxStack - item.Amount, amount);
                if (added <= 0) continue;
                item.Amount += added;
                amount -= added;
                snapshot[i] = item;
            }

            if (data.itemType == ItemType.Resource)
            {
                AddToEmptySlots(snapshot, itemId, maxStack, ref amount, TOOLBAR_SIZE, INVENTORY_SIZE);
                AddToEmptySlots(snapshot, itemId, maxStack, ref amount, 0, TOOLBAR_SIZE);
            }
            else
            {
                AddToEmptySlots(snapshot, itemId, maxStack, ref amount, 0, INVENTORY_SIZE);
            }
            return amount == 0;
        }

        private static void AddToEmptySlots(
            InventoryItem[] snapshot,
            string itemId,
            int maxStack,
            ref int amount,
            int start,
            int end)
        {
            for (int i = start; i < end && amount > 0; i++)
            {
                if (!snapshot[i].IsEmpty) continue;
                int added = Mathf.Min(maxStack, amount);
                snapshot[i] = new InventoryItem { ItemId = itemId, Amount = added };
                amount -= added;
            }
        }

        private void CommitSnapshot(InventoryItem[] snapshot)
        {
            for (int i = 0; i < INVENTORY_SIZE; i++) Items.Set(i, snapshot[i]);
            RPC_NotifyInventoryChanged();
        }

        public void UseSelectedItem()
        {
            if (SelectedSlotIndex < 0 || SelectedSlotIndex >= INVENTORY_SIZE) return;
            RequestUseItem(SelectedSlotIndex);
        }

        // ─────────────────────────────── Use Item ────────────────────────────

        public void RequestUseItem(int slotIndex)
        {
            if (TryOpenMg4FormulaLocally(slotIndex)) return;
            if (TryOpenEvacQuizTabletLocally(slotIndex)) return;
            if (TryOpenDcaTabletLocally(slotIndex)) return;
            bool isNetworkActive = Object != null && Runner != null && Runner.IsRunning;
            if (!isNetworkActive || HasStateAuthority)
            {
                UseItem(slotIndex);
            }
            else
            {
                RPC_RequestUseItem(slotIndex);
            }
        }

        // DCA Tablet opens a local Screen Space Overlay UI on the local player holding it.
        private bool TryOpenDcaTabletLocally(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= INVENTORY_SIZE) return false;
            InventoryItem item = Items[slotIndex];
            if (item.IsEmpty) return false;

            string itemId = item.ItemId.ToString();
            if (!string.Equals(itemId, "item_dca_tablet", System.StringComparison.OrdinalIgnoreCase))
                return false;

            if (Object != null && Object.IsValid && !HasInputAuthority) return true;

            var playerState = GetComponent<OUTBREAK.Game.PlayerState>();
            if (playerState == null) playerState = GetComponentInChildren<OUTBREAK.Game.PlayerState>();
            if (playerState != null && (playerState.IsInfected || playerState.IsIncapacitated))
                return true;

            var player = GetComponent<PlayerController>();
            if (player == null) return true;

            var bag = Outbreak.UI.InventoryUIManager.EnsureInstanceInScene();
            if (bag != null && Outbreak.UI.InventoryUIManager.IsBagOpen) bag.CloseBag();

            var tablet = OUTBREAK.DCA.DCATabletScreenController.EnsureInstance();
            if (tablet != null)
            {
                if (OUTBREAK.DCA.DCATabletScreenController.IsTabletOpen)
                    tablet.CloseTablet();
                else
                    tablet.OpenTablet(player);
            }
            return true;
        }

        // Evacuation Quiz Tablet opens a local UI on the player holding it.
        // Executing it on StateAuthority would open the quiz UI on Host instead of the remote client.
        private bool TryOpenEvacQuizTabletLocally(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= INVENTORY_SIZE) return false;
            InventoryItem item = Items[slotIndex];
            if (item.IsEmpty) return false;

            string itemId = item.ItemId.ToString();
            if (!string.Equals(itemId, Outbreak.Inventory.ItemBehaviors.EvacQuizTabletBehavior.DefaultItemId, System.StringComparison.OrdinalIgnoreCase))
                return false;

            if (Object != null && Object.IsValid && !HasInputAuthority) return true;

            ItemData data = itemDatabase != null ? itemDatabase.GetById(itemId) : null;

            var bag = Outbreak.UI.InventoryUIManager.EnsureInstanceInScene();
            if (bag != null && Outbreak.UI.InventoryUIManager.IsBagOpen) bag.CloseBag();

            if (QuizUIController.IsQuizOpen && QuizUIController.Instance != null)
            {
                QuizUIController.Instance.ForceClose();
                return true;
            }

            Outbreak.Inventory.ItemBehaviors.ItemBehaviorDispatcher.TryExecute(itemId, gameObject, data, out _);
            return true;
        }

        // Formula pages are a local reading UI. Opening them on StateAuthority
        // cannot work for a remote player's camera/input authority.
        private bool TryOpenMg4FormulaLocally(int slotIndex)
        {
            if (Object != null && Object.IsValid && !HasInputAuthority) return false;
            if (slotIndex < 0 || slotIndex >= INVENTORY_SIZE) return false;
            InventoryItem item = Items[slotIndex];
            if (item.IsEmpty) return false;

            string itemId = item.ItemId.ToString();
            int page = itemId == Outbreak.Game.Mg4FormulaItems.Frag1 ? 1
                : itemId == Outbreak.Game.Mg4FormulaItems.Frag2 ? 2
                : itemId == Outbreak.Game.Mg4FormulaItems.Frag3 ? 3 : 0;
            bool assembled = itemId == Outbreak.Game.Mg4FormulaItems.Complete;
            if (page == 0 && !assembled) return false;

            var player = GetComponent<PlayerController>();
            var station = UnityEngine.Object.FindFirstObjectByType<Outbreak.Game.ChemicalMixingStation>();
            if (player == null || station == null)
            {
                Outbreak.UI.ItemToastNotificationUI.ShowNotification("Chemical mixing station not found.");
                return true;
            }

            var bag = Outbreak.UI.InventoryUIManager.EnsureInstanceInScene();
            if (bag != null && Outbreak.UI.InventoryUIManager.IsBagOpen) bag.CloseBag();
            if (assembled)
            {
                if (!station.OpenAssembledFormulaFromInventory(player))
                    Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                        "Cannot open formula sheet right now. Close the current UI and try again.");
            }
            else
            {
                station.OpenFormulaFromInventory(player, page);
            }
            return true;
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestUseItem(int slotIndex)
        {
            UseItem(slotIndex);
        }

        public bool UseItem(int slotIndex)
        {
            bool isNetworkActive = Object != null && Runner != null && Runner.IsRunning;
            if (isNetworkActive && !HasStateAuthority) return false;
            if (slotIndex < 0 || slotIndex >= INVENTORY_SIZE) return false;

            var item = Items[slotIndex];
            if (item.IsEmpty) return false;

            ItemData data = itemDatabase != null ? itemDatabase.GetById(item.ItemId.ToString()) : null;
            if (data == null) return false;

            bool used = false;
            bool shouldConsume = false;

            // ── Ưu tiên xử lý qua hệ thống Modular ItemBehaviors ─────────────
            if (Outbreak.Inventory.ItemBehaviors.ItemBehaviorDispatcher.TryExecute(data.itemId, gameObject, data, out bool mustConsume))
            {
                used = true;
                shouldConsume = mustConsume;
            }
            // Kiểm tra phân loại hành động của vật phẩm
            else if (data.actionType == ItemActionType.Equippable)
            {
                // Nếu là đồ trang bị -> Gửi lệnh sang PlayerEquipmentManager
                var equipmentManager = GetComponent<OUTBREAK.Game.PlayerEquipmentManager>();
                if (equipmentManager != null)
                {
                    used = equipmentManager.EquipItem(data);
                    shouldConsume = false; // Đồ trang bị thì không biến mất
                }
            }
            else if (data.actionType == ItemActionType.Consumable)
            {
                // Nếu là đồ tiêu thụ (Thuốc, thức ăn...) -> Chạy các hiệu ứng
                if (data.effects != null && data.effects.Count > 0)
                {
                    foreach (var effect in data.effects)
                    {
                        if (effect.ApplyEffect(gameObject))
                        {
                            used = true;
                        }
                    }
                }
                else
                {
                    // Fallback logic cũ (nếu chưa chuyển sang xài ItemEffect)
                    var playerState = GetComponent<OUTBREAK.Game.PlayerState>();
                    var stamina = GetComponent<PlayerStamina>();
                    string baseId = data.itemId.ToLower();
                    
                    if (baseId.Contains("radar") || baseId.Contains("scanner"))
                    {
                        if (OUTBREAK.UI.ItemRadarScanner.Instance != null)
                            OUTBREAK.UI.ItemRadarScanner.Instance.ToggleRadar();
                        used = true;
                        shouldConsume = false;
                    }
                    else if (baseId.Contains("medkit") || baseId.Contains("firstaid") || baseId.Contains("heal"))
                    {
                        if (playerState != null) playerState.HealWithMedkit(40f);
                        if (stamina != null) stamina.RestoreStamina(20f);
                        used = true;
                        shouldConsume = true;
                    }
                    else if (baseId.Contains("vaccine") || baseId.Contains("cure") || baseId.Contains("antidote"))
                    {
                        if (playerState != null) playerState.CureDisease(15f);
                        if (stamina != null) stamina.RestoreStamina(25f);
                        used = true;
                        shouldConsume = true;
                    }
                    else if (baseId.Contains("adrenaline") || baseId.Contains("stim") || baseId.Contains("energy"))
                    {
                        if (stamina != null) stamina.ResetStamina();
                        used = true;
                        shouldConsume = true;
                    }
                    else if (baseId.Contains("battery"))
                    {
                        // Thay vì sạc thẳng, người dùng yêu cầu kéo thả trong túi đồ.
                        used = false;
                        shouldConsume = false;
                        Debug.Log("[InventoryManager] Hãy kéo thả Pin vào Đèn pin trong túi đồ để thay pin.");
                    }
                    else if (baseId.Contains("flashlight"))
                    {
                        // Chuột phải vào đèn pin để tháo pin ra
                        if (item.Durability > 0)
                        {
                            bool added = AddItem("item_battery", 1, item.Durability);
                            if (added)
                            {
                                item.Durability = 0;
                                Items.Set(slotIndex, item);
                                used = true;
                                shouldConsume = false; // Không tiêu thụ đèn pin, chỉ trừ Durability
                                Debug.Log("[InventoryManager] Đã tháo pin khỏi đèn.");
                            }
                            else
                            {
                                Debug.LogWarning("[InventoryManager] Túi đầy, không thể tháo pin!");
                                used = false;
                            }
                        }
                        else
                        {
                            Debug.Log("[InventoryManager] Đèn pin đã hết pin, không có gì để tháo.");
                            used = false;
                        }
                    }
                    else
                    {
                        if (playerState != null) playerState.DamagePercentage = Mathf.Max(0f, playerState.DamagePercentage - 30f);
                        if (stamina != null) stamina.RestoreStamina(40f);
                        used = true;
                        shouldConsume = true;
                    }
                }
                
                if (used && data.effects != null && data.effects.Count > 0)
                {
                    shouldConsume = true; // Mặc định đồ Consumable có effects sẽ bị tiêu thụ
                }
            }
            else
            {
                // ActionType.None
                used = false;
            }

            if (used)
            {
                if (shouldConsume)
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
                }

                RPC_NotifyItemUsed();
                RPC_NotifyItemUsedToOwner(data.itemId.ToString());
                RPC_NotifyInventoryChanged();
                Debug.Log($"[InventoryManager] Đã sử dụng/trang bị vật phẩm '{data.itemName}' ở ô {slotIndex}.");
            }

            return used;
        }

        // ─────────────────────────────── Drop / Throw ────────────────────────

        public void RequestDropItemAtSlot(int slotIndex, bool isThrow = false)
        {
            if (slotIndex < 0 || slotIndex >= INVENTORY_SIZE) return;
            if (HasStateAuthority)
            {
                Vector3 origin = transform.position + Vector3.up * 0.6f;
                DropItemAtSlot(slotIndex, origin, transform.forward, isThrow);
            }
            else
            {
                RPC_RequestDropItemAtSlot(slotIndex, isThrow);
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestDropItemAtSlot(int slotIndex, bool isThrow)
        {
            Vector3 origin = transform.position + Vector3.up * 0.6f;
            DropItemAtSlot(slotIndex, origin, transform.forward, isThrow);
        }

        /// <summary>
        /// Thả hoặc chọi item ở ô SelectedSlotIndex ra ngoài thế giới.
        /// </summary>
        public void DropSelectedItem(Vector3 origin, Vector3 forward, bool isThrow)
        {
            DropItemAtSlot(SelectedSlotIndex, origin, forward, isThrow);
        }

        public void DropItemAtSlot(int slotIndex, Vector3 origin, Vector3 forward, bool isThrow)
        {
            if (!HasStateAuthority) return;
            if (Runner == null) return;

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

            Vector3 flatForward = new Vector3(forward.x, 0f, forward.z).normalized;
            if (flatForward.sqrMagnitude < 0.001f)
                flatForward = transform.forward;

            // 1. Khoảng cách spawn an toàn (offset phía trước mặt người chơi)
            float desiredDist = isThrow ? 0.95f : 0.8f;
            float actualDistance = desiredDist;

            // Kiểm tra chướng ngại vật/tường phía trước mặt để không bao giờ spawn xuyên tường/vật cản
            float rayStartOffset = 0.3f;
            Vector3 rayStart = origin + flatForward * rayStartOffset;
            float rayDist = desiredDist - rayStartOffset + 0.3f;

            if (Physics.Raycast(rayStart, flatForward, out RaycastHit wallHit, rayDist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!wallHit.collider.transform.IsChildOf(transform) && wallHit.collider.gameObject != gameObject)
                {
                    // Lùi lại trước mặt tường tối thiểu 0.2m, không kẹt trong collider của tường
                    actualDistance = Mathf.Clamp(rayStartOffset + wallHit.distance - 0.2f, 0.4f, desiredDist);
                }
            }

            // 2. Tọa độ spawn
            Vector3 spawnPos = origin + flatForward * actualDistance;

            // Kiểm tra sàn nhà: nếu điểm spawn quá sát sàn hoặc dưới sàn thì nâng lên tối thiểu 0.15m
            if (Physics.Raycast(spawnPos + Vector3.up * 0.5f, Vector3.down, out RaycastHit floorHit, 3f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!floorHit.collider.transform.IsChildOf(transform) && floorHit.collider.gameObject != gameObject)
                {
                    spawnPos.y = Mathf.Max(spawnPos.y, floorHit.point.y + 0.15f);
                }
            }

            Quaternion spawnRot = Quaternion.LookRotation(flatForward);

            // 3. Spawn prefab lên mạng
            NetworkObject spawnedObj = Runner.Spawn(
                data.dropPrefab,
                spawnPos,
                spawnRot,
                inputAuthority: null);

            if (spawnedObj == null)
            {
                Debug.LogError($"[InventoryManager] Runner.Spawn thất bại cho item '{data.itemName}'!");
                return;
            }

            // 4. Bỏ qua va chạm giữa người chơi và vật phẩm vừa rơi ra (tránh CharacterController ép kẹt/đẩy văng)
            Collider[] playerColliders = GetComponentsInChildren<Collider>(true);
            Collider[] itemColliders = spawnedObj.GetComponentsInChildren<Collider>(true);
            foreach (var pc in playerColliders)
            {
                if (pc == null) continue;
                foreach (var ic in itemColliders)
                {
                    if (ic != null)
                    {
                        Physics.IgnoreCollision(pc, ic, true);
                    }
                }
            }

            var charController = GetComponent<CharacterController>();
            if (charController != null)
            {
                foreach (var ic in itemColliders)
                {
                    if (ic != null)
                    {
                        Physics.IgnoreCollision(charController, ic, true);
                    }
                }
            }

            // 5. Cấu hình Rigidbody và lực ném/thả chuẩn hóa
            var rb = spawnedObj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
                rb.linearDamping = 0.8f;
                rb.angularDamping = 0.8f;
                rb.maxLinearVelocity = 20f;
                if (rb.mass < 0.5f || rb.mass > 2.0f)
                {
                    rb.mass = 1.0f;
                }

                if (isThrow)
                {
                    float angle = Mathf.Clamp(data.throwAngle > 0f ? data.throwAngle : 15f, 0f, 60f);
                    float force = Mathf.Clamp(data.throwForce > 0f ? data.throwForce : 8f, 1f, 15f);
                    // Hướng ném chếch lên angle độ về phía trước mặt
                    Vector3 throwDir = (flatForward + Vector3.up * Mathf.Tan(angle * Mathf.Deg2Rad)).normalized;
                    if (float.IsNaN(throwDir.x) || float.IsInfinity(throwDir.x))
                    {
                        throwDir = (flatForward + Vector3.up * 0.25f).normalized;
                    }

                    rb.linearVelocity = throwDir * force;
                    rb.angularVelocity = new Vector3(
                        UnityEngine.Random.Range(-2f, 2f),
                        UnityEngine.Random.Range(-2f, 2f),
                        UnityEngine.Random.Range(-2f, 2f));
                }
                else
                {
                    // Khi thả nhẹ (phím G): chỉ áp lực đẩy nhỏ về phía trước để item rơi tự nhiên xuống sàn
                    Vector3 dropDir = (flatForward * 0.5f + Vector3.down * 0.5f).normalized;
                    rb.linearVelocity = dropDir * Mathf.Clamp(dropImpulse, 0.5f, 3f);
                    rb.angularVelocity = Vector3.zero;
                }
            }

            // 6. Gán đúng số lượng thả (mỗi lần thả 1 cái)
            var pickup = spawnedObj.GetComponent<Interaction.ItemPickupInteractable>();
            if (pickup != null)
            {
                pickup.InitFromInventory(item.ItemId.ToString(), 1, data, item.Durability);
            }

            // 7. Trừ số lượng trong inventory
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
            Debug.Log($"[InventoryManager] Đã {(isThrow ? "chọi" : "thả")} vật phẩm '{data.itemName}' (x1) tại {spawnPos}.");
        }

        // ─────────────────────────────── RPC ─────────────────────────────────

        public void UpdateItemDurability(int index, float durability)
        {
            if (HasStateAuthority) {
                var item = Items[index];
                item.Durability = durability;
                Items.Set(index, item);
            } else {
                RPC_UpdateItemDurability(index, durability);
            }
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_UpdateItemDurability(int index, float durability)
        {
            if (index >= 0 && index < INVENTORY_SIZE)
            {
                var item = Items[index];
                item.Durability = durability;
                Items.Set(index, item);
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyItemUsed()
        {
            var heldVisual = GetComponentInChildren<Outbreak.Visual.PlayerHeldItemVisual>();
            if (heldVisual != null)
            {
                heldVisual.TriggerUseAnimation();
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority)]
        private void RPC_NotifyItemUsedToOwner(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return;

            string idLower = itemId.ToLower();
            if (idLower.Contains("adrenaline"))
            {
                Outbreak.UI.StatusBuffHUD.TriggerAdrenalineBuff(10f);
                Outbreak.UI.ItemToastNotificationUI.ShowNotification("Đã tiêm Ống Tiêm Adrenaline! (+100% Thể Lực)");
            }
            else if (idLower.Contains("gloves"))
            {
                Outbreak.UI.StatusBuffHUD.TriggerGlovesBuff();
                Outbreak.UI.ItemToastNotificationUI.ShowNotification("Đã đeo Găng Tay Tiệt Trùng! (+30% Sửa máy)");
            }
            else if (idLower.Contains("sedative") || idLower.Contains("pill"))
            {
                Outbreak.UI.StatusBuffHUD.TriggerSedativeBuff(30f);
                Outbreak.UI.ItemToastNotificationUI.ShowNotification("Đã uống Thuốc An Thần! (Giảm căng thẳng)");
            }
            else if (idLower.Contains("mask"))
            {
                Outbreak.UI.StatusBuffHUD.TriggerMaskBuff();
                Outbreak.UI.ItemToastNotificationUI.ShowNotification("Đã đeo Khẩu Trang Y Tế! (Bảo hộ)");
            }
            else
            {
                ItemData d = itemDatabase != null ? itemDatabase.GetById(itemId) : null;
                string name = d != null ? d.itemName : itemId;
                Outbreak.UI.ItemToastNotificationUI.ShowNotification($"Đã sử dụng {name}!");
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyInventoryChanged()
        {
            OnInventoryChanged?.Invoke();
        }
    }
}
