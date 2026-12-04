using System;
using System.Collections.Generic;
using Fusion;
using Outbreak.Crafting;
using Outbreak.Game;
using Outbreak.Interaction;
using Outbreak.Inventory.ItemBehaviors;
using Outbreak.UI;
using Outbreak.Visual;
using OUTBREAK.Core;
using OUTBREAK.DCA;
using OUTBREAK.Game;
using OUTBREAK.UI;
using UnityEngine;

namespace Outbreak.Inventory
{
    public class InventoryManager : NetworkBehaviour
    {
        private const string Mg4FormulaToast = "Decoded 3 USBs -> Formula unlocked. Press E at the Computer Terminal to view.";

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
            public PlayerRole role;
            public List<StartingItem> items = new List<StartingItem>();
        }

        public const int TOOLBAR_SIZE = 5;
        public const int INVENTORY_SIZE = 17;

        [Networked, Capacity(INVENTORY_SIZE)]
        public NetworkArray<InventoryItem> Items { get; }

        [Networked]
        public int SelectedSlotIndex { get; set; }

        private bool _isNetworkReady;
        public bool IsNetworkReady => _isNetworkReady;

        private readonly InventoryItem[] _lastRenderedItems = new InventoryItem[INVENTORY_SIZE];
        private int _lastRenderedSelectedSlot = -1;
        private bool _hasRenderedInventory;
        private bool _startingItemsGranted;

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
                role = PlayerRole.DCA,
                items = new List<StartingItem>
                {
                    new StartingItem { itemId = "item_flashlight", amount = 1, durability = 100f }
                }
            },
            new RoleStartingItems
            {
                role = PlayerRole.Survivor,
                items = new List<StartingItem>
                {
                    new StartingItem { itemId = "item_flashlight", amount = 1, durability = 100f }
                }
            },
            new RoleStartingItems
            {
                role = PlayerRole.Infected,
                items = new List<StartingItem>()
            }
        };

        public Action OnInventoryChanged;
        public Action OnNetworkReady;

        private bool IsNetworkActive => Object != null && Object.IsValid && Runner != null && Runner.IsRunning;
        private bool CanMutateLocally => HasStateAuthority || Object == null || !Object.IsValid;

        public override void Spawned()
        {
            _isNetworkReady = true;
            OnNetworkReady?.Invoke();
            OnInventoryChanged?.Invoke();
            TryGrantStartingItemsForRole();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _isNetworkReady = false;
            _hasRenderedInventory = false;
        }

        public override void Render()
        {
            if (!_isNetworkReady) return;
            bool changed = !_hasRenderedInventory || SelectedSlotIndex != _lastRenderedSelectedSlot;
            for (int i = 0; i < INVENTORY_SIZE; i++)
            {
                InventoryItem current = Items[i];
                InventoryItem previous = _lastRenderedItems[i];
                if (!_hasRenderedInventory
                    || !string.Equals(current.ItemId.ToString(), previous.ItemId.ToString(), StringComparison.Ordinal)
                    || current.Amount != previous.Amount
                    || !Mathf.Approximately(current.Durability, previous.Durability))
                {
                    changed = true;
                }
                _lastRenderedItems[i] = current;
            }
            _lastRenderedSelectedSlot = SelectedSlotIndex;
            _hasRenderedInventory = true;
            if (changed) OnInventoryChanged?.Invoke();
        }

        public void GrantStartingItems(PlayerRole role)
        {
            if (!_isNetworkReady || !HasStateAuthority || _startingItemsGranted || MapSpawnManager.Instance == null)
                return;

            _startingItemsGranted = true;

            RoleStartingItems roleItems = null;
            if (startingItemsByRole != null)
            {
                foreach (RoleStartingItems configuredRole in startingItemsByRole)
                {
                    if (configuredRole == null || configuredRole.role != role) continue;
                    if (roleItems != null)
                    {
                        Debug.LogError($"[InventoryManager] Duplicate starting loadout for role '{role}'.", this);
                        return;
                    }
                    roleItems = configuredRole;
                }
            }

            if (roleItems == null || roleItems.items == null || roleItems.items.Count == 0) return;

            var processedItemIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (StartingItem startingItem in roleItems.items)
            {
                if (startingItem == null || string.IsNullOrWhiteSpace(startingItem.itemId) || startingItem.amount <= 0)
                    continue;

                string itemId = startingItem.itemId.Trim();
                if (!processedItemIds.Add(itemId) || HasItem(itemId))
                    continue;

                ItemData itemData = itemDatabase != null ? itemDatabase.GetById(itemId) : null;
                if (itemData == null)
                {
                    Debug.LogError($"[InventoryManager] Missing ItemData for starting item '{itemId}'.", this);
                    continue;
                }

                int maxStack = Mathf.Max(1, itemData.maxStack);
                int remaining = startingItem.amount;
                while (remaining > 0)
                {
                    int amountToAdd = Mathf.Min(remaining, maxStack);
                    if (!CanAddItem(itemId, amountToAdd) || !AddItem(itemId, amountToAdd, startingItem.durability))
                    {
                        Debug.LogError($"[InventoryManager] Could not grant full starting item '{itemId}'.", this);
                        break;
                    }
                    remaining -= amountToAdd;
                }
            }
        }

        public bool AddItem(string itemId, int amount, float durability = 100f)
        {
            if (!HasStateAuthority || string.IsNullOrEmpty(itemId) || amount <= 0) return false;

            ItemData data = itemDatabase != null ? itemDatabase.GetById(itemId) : null;
            int maxStack = data != null ? data.maxStack : 1;

            for (int i = 0; i < INVENTORY_SIZE; i++)
            {
                if (!Items[i].IsEmpty && string.Equals(Items[i].ItemId.ToString(), itemId, StringComparison.OrdinalIgnoreCase))
                {
                    int spaceLeft = maxStack - Items[i].Amount;
                    if (spaceLeft > 0)
                    {
                        int addAmt = Mathf.Min(spaceLeft, amount);
                        var updated = new InventoryItem
                        {
                            ItemId = Items[i].ItemId,
                            Amount = Items[i].Amount + addAmt,
                            Durability = Items[i].Durability
                        };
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

            for (int i = 0; i < INVENTORY_SIZE; i++)
            {
                if (Items[i].IsEmpty)
                {
                    Items.Set(i, new InventoryItem
                    {
                        ItemId = itemId,
                        Amount = amount,
                        Durability = durability
                    });
                    RPC_NotifyInventoryChanged();
                    return true;
                }
            }

            Debug.LogWarning($"[InventoryManager] Inventory full ({INVENTORY_SIZE} slots); cannot add '{itemId}'.");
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

        public bool AddItemToHandWithBagFallback(string itemId, int amount = 1)
        {
            if (AddItemToToolbarAndSelect(itemId, amount)) return true;
            if (!HasStateAuthority || !CanAddItem(itemId, amount)) return false;

            ItemData data = itemDatabase != null ? itemDatabase.GetById(itemId) : null;
            if (data == null || amount > Mathf.Max(1, data.maxStack)) return false;

            int bagSlot = -1;
            for (int i = TOOLBAR_SIZE; i < INVENTORY_SIZE; i++)
            {
                if (Items[i].IsEmpty)
                {
                    bagSlot = i;
                    break;
                }
            }
            if (bagSlot < 0) return false;

            int handSlot = SelectedSlotIndex >= 0 && SelectedSlotIndex < TOOLBAR_SIZE ? SelectedSlotIndex : 0;
            InventoryItem[] snapshot = CreateSnapshot();
            snapshot[bagSlot] = snapshot[handSlot];
            snapshot[handSlot] = new InventoryItem { ItemId = itemId, Amount = amount, Durability = 100f };
            SelectedSlotIndex = handSlot;
            CommitSnapshot(snapshot);
            return true;
        }

        public bool CanAddItem(string itemId, int amount = 1)
        {
            return !string.IsNullOrEmpty(itemId) && amount > 0 && TryAddToSnapshot(CreateSnapshot(), itemId, amount);
        }

        public bool HasSpaceForSingleItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || Object == null || !Object.IsValid) return false;
            for (int i = 0; i < INVENTORY_SIZE; i++)
            {
                if (Items[i].IsEmpty) return true;
            }
            return CanAddItem(itemId, 1);
        }

        public void RequestAddItem(string itemId, int amount, float durability = 100f)
        {
            if (CanMutateLocally)
                AddItem(itemId, amount, durability);
            else
                RPC_RequestAddItem(itemId, amount, durability);
        }

        public bool IsFull()
        {
            for (int i = 0; i < INVENTORY_SIZE; i++)
            {
                if (Items[i].IsEmpty) return false;
            }
            return true;
        }

        public void RemoveItem(int index)
        {
            if (!HasStateAuthority || index < 0 || index >= INVENTORY_SIZE) return;

            Items.Set(index, new InventoryItem { ItemId = string.Empty, Amount = 0 });
            RPC_NotifyInventoryChanged();
        }

        public bool HasItem(string itemId, out int index)
        {
            index = -1;
            for (int i = 0; i < INVENTORY_SIZE; i++)
            {
                if (!Items[i].IsEmpty && string.Equals(Items[i].ItemId.ToString(), itemId, StringComparison.OrdinalIgnoreCase))
                {
                    index = i;
                    return true;
                }
            }
            return false;
        }

        public void ConsumeItem(int index, int amount = 1)
        {
            if (!HasStateAuthority || index < 0 || index >= INVENTORY_SIZE) return;

            var item = Items[index];
            if (item.IsEmpty) return;

            if (item.Amount > amount)
            {
                item.Amount -= amount;
                Items.Set(index, item);
                RPC_NotifyInventoryChanged();
            }
            else
            {
                RemoveItem(index);
            }
        }

        public void RequestSelectSlot(int index)
        {
            if (index < 0 || index >= INVENTORY_SIZE) return;
            if (CanMutateLocally)
                SelectedSlotIndex = index;
            else
                RPC_RequestSelectSlot(index);
        }

        public void RequestSwapItems(int indexA, int indexB)
        {
            if (CanMutateLocally)
                SwapItems(indexA, indexB);
            else
                RPC_RequestSwapItems(indexA, indexB);
        }

        public void SwapItems(int indexA, int indexB)
        {
            if (!HasStateAuthority && Object != null && Object.IsValid) return;
            if (indexA < 0 || indexA >= INVENTORY_SIZE || indexB < 0 || indexB >= INVENTORY_SIZE) return;

            var itemA = Items[indexA];
            var itemB = Items[indexB];

            if (!itemA.IsEmpty && !itemB.IsEmpty
                && string.Equals(itemA.ItemId.ToString(), itemB.ItemId.ToString(), StringComparison.OrdinalIgnoreCase))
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
                        if (itemA.Amount <= 0) itemA = new InventoryItem();

                        Items.Set(indexA, itemA);
                        Items.Set(indexB, itemB);
                        RPC_NotifyInventoryChanged();
                        return;
                    }
                }
            }

            Items.Set(indexA, itemB);
            Items.Set(indexB, itemA);
            RPC_NotifyInventoryChanged();
        }

        public bool HasItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || Object == null || !Object.IsValid) return false;
            return HasItem(itemId, out _);
        }

        public bool RemoveItemById(string itemId, int count = 1)
        {
            if (!HasStateAuthority || string.IsNullOrEmpty(itemId) || count <= 0) return false;
            InventoryItem[] snapshot = CreateSnapshot();
            if (!TryRemoveFromSnapshot(snapshot, itemId, count)) return false;
            CommitSnapshot(snapshot);
            return true;
        }

        public void RequestRemoveItemById(string itemId, int count = 1)
        {
            if (CanMutateLocally)
                RemoveItemById(itemId, count);
            else
                RPC_RequestRemoveItemById(itemId, count);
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

        public bool CanCombineMg4Formula()
        {
            return HasItem(Mg4FormulaItems.Frag1)
                   && HasItem(Mg4FormulaItems.Frag2)
                   && HasItem(Mg4FormulaItems.Frag3)
                   && !HasItem(Mg4FormulaItems.Complete);
        }

        public void RequestCombineMg4Formula()
        {
            if (!IsNetworkActive || HasStateAuthority)
                TryCombineMg4FormulaOnAuthority();
            else
                RPC_RequestCombineMg4Formula();
        }

        public void RequestGrantDecodedFormula(string itemId = null)
        {
            string targetId = string.IsNullOrEmpty(itemId) ? Mg4FormulaItems.Complete : itemId;
            if (!IsNetworkActive || HasStateAuthority)
                TryGrantDecodedFormulaOnAuthority(targetId);
            else
                RPC_RequestGrantDecodedFormula(targetId);
        }

        public void UseSelectedItem()
        {
            if (SelectedSlotIndex < 0 || SelectedSlotIndex >= INVENTORY_SIZE) return;
            RequestUseItem(SelectedSlotIndex);
        }

        public void RequestUseItem(int slotIndex)
        {
            if (TryOpenMg4FormulaLocally(slotIndex)) return;
            if (TryOpenEvacQuizTabletLocally(slotIndex)) return;
            if (TryOpenDcaTabletLocally(slotIndex)) return;

            if (!IsNetworkActive || HasStateAuthority)
                UseItem(slotIndex);
            else
                RPC_RequestUseItem(slotIndex);
        }

        public bool UseItem(int slotIndex)
        {
            if (IsNetworkActive && !HasStateAuthority) return false;
            if (slotIndex < 0 || slotIndex >= INVENTORY_SIZE) return false;

            var item = Items[slotIndex];
            if (item.IsEmpty) return false;

            ItemData data = itemDatabase != null ? itemDatabase.GetById(item.ItemId.ToString()) : null;
            if (data == null) return false;

            bool used = false;
            bool shouldConsume = false;

            if (ItemBehaviorDispatcher.TryExecute(data.itemId, gameObject, data, out bool mustConsume))
            {
                used = true;
                shouldConsume = mustConsume;
            }
            else if (data.actionType == ItemActionType.Equippable)
            {
                var equipmentManager = GetComponent<PlayerEquipmentManager>();
                if (equipmentManager != null)
                    used = equipmentManager.EquipItem(data);
            }
            else if (data.actionType == ItemActionType.Consumable)
            {
                if (data.effects != null && data.effects.Count > 0)
                {
                    foreach (var effect in data.effects)
                    {
                        if (effect.ApplyEffect(gameObject)) used = true;
                    }
                    if (used) shouldConsume = true;
                }
                else
                {
                    used = ApplyLegacyConsumableFallback(slotIndex, item, data, out shouldConsume);
                }
            }

            if (used)
            {
                if (shouldConsume) DecrementOrRemoveSlot(slotIndex, item);

                string usedItemId = data.itemId ?? string.Empty;
                if (IsNetworkActive)
                {
                    RPC_NotifyItemUsed(usedItemId);
                    RPC_NotifyItemUsedToOwner(usedItemId);
                    RPC_NotifyInventoryChanged();
                }
                else
                {
                    NotifyItemUsedLocal(usedItemId);
                }
            }

            return used;
        }

        public void RequestDropItemAtSlot(int slotIndex, bool isThrow = false)
        {
            if (slotIndex < 0 || slotIndex >= INVENTORY_SIZE) return;
            if (HasStateAuthority)
                DropItemAtSlot(slotIndex, transform.position + Vector3.up * 0.6f, transform.forward, isThrow);
            else
                RPC_RequestDropItemAtSlot(slotIndex, isThrow);
        }

        public void DropSelectedItem(Vector3 origin, Vector3 forward, bool isThrow)
        {
            DropItemAtSlot(SelectedSlotIndex, origin, forward, isThrow);
        }

        public void DropItemAtSlot(int slotIndex, Vector3 origin, Vector3 forward, bool isThrow)
        {
            if (!HasStateAuthority || Runner == null || slotIndex < 0 || slotIndex >= INVENTORY_SIZE) return;

            var item = Items[slotIndex];
            if (item.IsEmpty) return;

            ItemData data = itemDatabase != null ? itemDatabase.GetById(item.ItemId.ToString()) : null;
            if (data == null || data.dropPrefab == null)
            {
                Debug.LogWarning($"[InventoryManager] Missing ItemData or dropPrefab for itemId='{item.ItemId}'");
                return;
            }

            Vector3 flatForward = new Vector3(forward.x, 0f, forward.z).normalized;
            if (flatForward.sqrMagnitude < 0.001f) flatForward = transform.forward;

            Vector3 spawnPos = ComputeSafeDropPosition(origin, flatForward, isThrow);
            Quaternion spawnRot = Quaternion.LookRotation(flatForward);

            NetworkObject spawnedObj = Runner.Spawn(data.dropPrefab, spawnPos, spawnRot, inputAuthority: null);
            if (spawnedObj == null)
            {
                Debug.LogError($"[InventoryManager] Runner.Spawn failed for item '{data.itemName}'.");
                return;
            }

            IgnorePlayerCollision(spawnedObj.gameObject);

            var rb = spawnedObj.GetComponent<Rigidbody>();
            if (rb != null) ConfigureDroppedRigidbody(rb, flatForward, data, isThrow);

            var pickup = spawnedObj.GetComponent<ItemPickupInteractable>();
            if (pickup != null) pickup.InitFromInventory(item.ItemId.ToString(), 1, data, item.Durability);

            DecrementOrRemoveSlot(slotIndex, item);
            RPC_NotifyInventoryChanged();
        }

        public void UpdateItemDurability(int index, float durability)
        {
            if (HasStateAuthority)
            {
                var item = Items[index];
                item.Durability = durability;
                Items.Set(index, item);
            }
            else
            {
                RPC_UpdateItemDurability(index, durability);
            }
        }

        private void TryGrantStartingItemsForRole()
        {
            if (!HasStateAuthority || MapSpawnManager.Instance == null) return;
            PlayerState playerState = GetComponent<PlayerState>();
            if (playerState == null || !playerState.IsNetworkReady) return;
            GrantStartingItems(playerState.CurrentRole);
        }

        private bool TryCombineMg4FormulaOnAuthority()
        {
            if (IsNetworkActive && !HasStateAuthority) return false;
            if (!CanCombineMg4Formula()) return false;

            InventoryItem[] snapshot = CreateSnapshot();
            if (!TryRemoveFromSnapshot(snapshot, Mg4FormulaItems.Frag1, 1)
                || !TryRemoveFromSnapshot(snapshot, Mg4FormulaItems.Frag2, 1)
                || !TryRemoveFromSnapshot(snapshot, Mg4FormulaItems.Frag3, 1)
                || !TryAddToSnapshot(snapshot, Mg4FormulaItems.Complete, 1))
                return false;

            for (int i = 0; i < TOOLBAR_SIZE; i++)
            {
                if (!snapshot[i].IsEmpty && string.Equals(snapshot[i].ItemId.ToString(), Mg4FormulaItems.Complete, StringComparison.OrdinalIgnoreCase))
                {
                    SelectedSlotIndex = i;
                    break;
                }
            }
            CommitSnapshot(snapshot);

            if (IsNetworkActive)
                RPC_NotifyMg4FormulaCombined();
            else
                ItemToastNotificationUI.ShowNotification(Mg4FormulaToast);
            return true;
        }

        private bool TryGrantDecodedFormulaOnAuthority(string itemId)
        {
            if (IsNetworkActive && !HasStateAuthority) return false;
            if (string.IsNullOrEmpty(itemId) || HasItem(itemId)) return false;
            if (!AddItem(itemId, 1)) return false;

            if (IsNetworkActive)
                RPC_NotifyMg4FormulaCombined();
            else
                ItemToastNotificationUI.ShowNotification(Mg4FormulaToast);
            return true;
        }

        private bool TryOpenDcaTabletLocally(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= INVENTORY_SIZE) return false;
            InventoryItem item = Items[slotIndex];
            if (item.IsEmpty || !string.Equals(item.ItemId.ToString(), "item_dca_tablet", StringComparison.OrdinalIgnoreCase))
                return false;

            if (Object != null && Object.IsValid && !HasInputAuthority) return true;

            var playerState = GetComponent<PlayerState>() ?? GetComponentInChildren<PlayerState>();
            if (playerState != null && (playerState.IsInfected || playerState.IsIncapacitated))
                return true;

            var player = GetComponent<PlayerController>();
            if (player == null) return true;

            CloseBagIfOpen();

            var tablet = DCATabletScreenController.EnsureInstance();
            if (tablet != null)
            {
                if (DCATabletScreenController.IsTabletOpen) tablet.CloseTablet();
                else tablet.OpenTablet(player);
            }
            return true;
        }

        // Local UI items must open on InputAuthority rather than StateAuthority.
        private bool TryOpenEvacQuizTabletLocally(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= INVENTORY_SIZE) return false;
            InventoryItem item = Items[slotIndex];
            if (item.IsEmpty) return false;

            string itemId = item.ItemId.ToString();
            if (!string.Equals(itemId, EvacQuizTabletBehavior.DefaultItemId, StringComparison.OrdinalIgnoreCase))
                return false;

            if (Object != null && Object.IsValid && !HasInputAuthority) return true;

            ItemData data = itemDatabase != null ? itemDatabase.GetById(itemId) : null;
            CloseBagIfOpen();

            if (QuizUIController.IsQuizOpen && QuizUIController.Instance != null)
            {
                QuizUIController.Instance.ForceClose();
                return true;
            }

            ItemBehaviorDispatcher.TryExecute(itemId, gameObject, data, out _);
            return true;
        }

        private bool TryOpenMg4FormulaLocally(int slotIndex)
        {
            if (Object != null && Object.IsValid && !HasInputAuthority) return false;
            if (slotIndex < 0 || slotIndex >= INVENTORY_SIZE) return false;

            InventoryItem item = Items[slotIndex];
            if (item.IsEmpty) return false;

            string itemId = item.ItemId.ToString();
            int page = itemId == Mg4FormulaItems.Frag1 ? 1
                : itemId == Mg4FormulaItems.Frag2 ? 2
                : itemId == Mg4FormulaItems.Frag3 ? 3 : 0;
            bool assembled = itemId == Mg4FormulaItems.Complete;
            if (page == 0 && !assembled) return false;

            var player = GetComponent<PlayerController>();
            var station = FindFirstObjectByType<ChemicalMixingStation>();
            if (player == null || station == null)
            {
                ItemToastNotificationUI.ShowNotification("Chemical mixing station not found.");
                return true;
            }

            CloseBagIfOpen();
            if (assembled)
            {
                if (!station.OpenAssembledFormulaFromInventory(player))
                    ItemToastNotificationUI.ShowNotification("Cannot open formula sheet right now. Close the current UI and try again.");
            }
            else
            {
                station.OpenFormulaFromInventory(player, page);
            }
            return true;
        }

        private static void CloseBagIfOpen()
        {
            var bag = InventoryUIManager.EnsureInstanceInScene();
            if (bag != null && InventoryUIManager.IsBagOpen) bag.CloseBag();
        }

        private bool ApplyLegacyConsumableFallback(int slotIndex, InventoryItem item, ItemData data, out bool shouldConsume)
        {
            shouldConsume = false;
            var playerState = GetComponent<PlayerState>();
            var stamina = GetComponent<PlayerStamina>();
            string baseId = data.itemId.ToLower();

            if (baseId.Contains("radar") || baseId.Contains("scanner"))
            {
                if (ItemRadarScanner.Instance != null) ItemRadarScanner.Instance.ToggleRadar();
                return true;
            }
            if (baseId.Contains("medkit") || baseId.Contains("firstaid") || baseId.Contains("heal"))
            {
                if (playerState != null) playerState.HealWithMedkit(40f);
                if (stamina != null) stamina.RestoreStamina(20f);
                shouldConsume = true;
                return true;
            }
            if (baseId.Contains("vaccine") || baseId.Contains("cure") || baseId.Contains("antidote"))
            {
                if (playerState != null) playerState.CureDisease(15f);
                if (stamina != null) stamina.RestoreStamina(25f);
                shouldConsume = true;
                return true;
            }
            if (baseId.Contains("adrenaline") || baseId.Contains("stim") || baseId.Contains("energy"))
            {
                if (stamina != null) stamina.ResetStamina();
                shouldConsume = true;
                return true;
            }
            if (baseId.Contains("battery"))
            {
                return false;
            }
            if (baseId.Contains("flashlight"))
            {
                if (item.Durability <= 0) return false;
                if (!AddItem("item_battery", 1, item.Durability)) return false;

                item.Durability = 0;
                Items.Set(slotIndex, item);
                return true;
            }

            if (playerState != null) playerState.DamagePercentage = Mathf.Max(0f, playerState.DamagePercentage - 30f);
            if (stamina != null) stamina.RestoreStamina(40f);
            shouldConsume = true;
            return true;
        }

        private void DecrementOrRemoveSlot(int slotIndex, InventoryItem item)
        {
            if (item.Amount > 1)
            {
                Items.Set(slotIndex, new InventoryItem { ItemId = item.ItemId, Amount = item.Amount - 1 });
            }
            else
            {
                RemoveItem(slotIndex);
            }
        }

        private Vector3 ComputeSafeDropPosition(Vector3 origin, Vector3 flatForward, bool isThrow)
        {
            float desiredDist = isThrow ? 0.95f : 0.8f;
            float actualDistance = desiredDist;

            const float rayStartOffset = 0.3f;
            Vector3 rayStart = origin + flatForward * rayStartOffset;
            float rayDist = desiredDist - rayStartOffset + 0.3f;

            if (Physics.Raycast(rayStart, flatForward, out RaycastHit wallHit, rayDist, ~0, QueryTriggerInteraction.Ignore)
                && !wallHit.collider.transform.IsChildOf(transform)
                && wallHit.collider.gameObject != gameObject)
            {
                actualDistance = Mathf.Clamp(rayStartOffset + wallHit.distance - 0.2f, 0.4f, desiredDist);
            }

            Vector3 spawnPos = origin + flatForward * actualDistance;

            if (Physics.Raycast(spawnPos + Vector3.up * 0.5f, Vector3.down, out RaycastHit floorHit, 3f, ~0, QueryTriggerInteraction.Ignore)
                && !floorHit.collider.transform.IsChildOf(transform)
                && floorHit.collider.gameObject != gameObject)
            {
                spawnPos.y = Mathf.Max(spawnPos.y, floorHit.point.y + 0.15f);
            }

            return spawnPos;
        }

        private void IgnorePlayerCollision(GameObject droppedObj)
        {
            Collider[] playerColliders = GetComponentsInChildren<Collider>(true);
            Collider[] itemColliders = droppedObj.GetComponentsInChildren<Collider>(true);

            foreach (var pc in playerColliders)
            {
                if (pc == null) continue;
                foreach (var ic in itemColliders)
                {
                    if (ic != null) Physics.IgnoreCollision(pc, ic, true);
                }
            }

            var charController = GetComponent<CharacterController>();
            if (charController != null)
            {
                foreach (var ic in itemColliders)
                {
                    if (ic != null) Physics.IgnoreCollision(charController, ic, true);
                }
            }
        }

        private void ConfigureDroppedRigidbody(Rigidbody rb, Vector3 flatForward, ItemData data, bool isThrow)
        {
            rb.isKinematic = false;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.linearDamping = 0.8f;
            rb.angularDamping = 0.8f;
            rb.maxLinearVelocity = 20f;
            if (rb.mass < 0.5f || rb.mass > 2.0f) rb.mass = 1.0f;

            if (isThrow)
            {
                float angle = Mathf.Clamp(data.throwAngle > 0f ? data.throwAngle : 15f, 0f, 60f);
                float force = Mathf.Clamp(data.throwForce > 0f ? data.throwForce : 8f, 1f, 15f);
                Vector3 throwDir = (flatForward + Vector3.up * Mathf.Tan(angle * Mathf.Deg2Rad)).normalized;
                if (float.IsNaN(throwDir.x) || float.IsInfinity(throwDir.x))
                    throwDir = (flatForward + Vector3.up * 0.25f).normalized;

                rb.linearVelocity = throwDir * force;
                rb.angularVelocity = new Vector3(
                    UnityEngine.Random.Range(-2f, 2f),
                    UnityEngine.Random.Range(-2f, 2f),
                    UnityEngine.Random.Range(-2f, 2f));
            }
            else
            {
                Vector3 dropDir = (flatForward * 0.5f + Vector3.down * 0.5f).normalized;
                rb.linearVelocity = dropDir * Mathf.Clamp(dropImpulse, 0.5f, 3f);
                rb.angularVelocity = Vector3.zero;
            }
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
                Debug.LogWarning("[InventoryManager] itemDatabase is null.");
                return false;
            }
            ItemData data = itemDatabase.GetById(itemId);
            if (data == null)
            {
                Debug.LogWarning($"[InventoryManager] Item '{itemId}' not found in ItemDatabase.");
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

        private static void AddToEmptySlots(InventoryItem[] snapshot, string itemId, int maxStack, ref int amount, int start, int end)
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

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestAddItem(string itemId, int amount, float durability) => AddItem(itemId, amount, durability);

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestSelectSlot(int index)
        {
            if (index >= 0 && index < INVENTORY_SIZE) SelectedSlotIndex = index;
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestSwapItems(int indexA, int indexB) => SwapItems(indexA, indexB);

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestRemoveItemById(string itemId, int count) => RemoveItemById(itemId, count);

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestCombineMg4Formula() => TryCombineMg4FormulaOnAuthority();

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority)]
        private void RPC_NotifyMg4FormulaCombined() => ItemToastNotificationUI.ShowNotification(Mg4FormulaToast);

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestGrantDecodedFormula(string itemId) => TryGrantDecodedFormulaOnAuthority(itemId);

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestUseItem(int slotIndex) => UseItem(slotIndex);

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestDropItemAtSlot(int slotIndex, bool isThrow)
        {
            DropItemAtSlot(slotIndex, transform.position + Vector3.up * 0.6f, transform.forward, isThrow);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_UpdateItemDurability(int index, float durability)
        {
            if (index < 0 || index >= INVENTORY_SIZE) return;
            var item = Items[index];
            item.Durability = durability;
            Items.Set(index, item);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyItemUsed(string itemId)
        {
            NotifyItemUsedLocal(itemId);
        }

        private void NotifyItemUsedLocal(string itemId)
        {
            var heldVisual = GetComponentInChildren<PlayerHeldItemVisual>();
            if (heldVisual != null)
                heldVisual.TriggerUseAnimation();

            var itemAudio = GetComponent<OUTBREAK.Audio.PlayerItemAudio>();
            if (itemAudio != null)
                itemAudio.PlayForItem(itemId);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority)]
        private void RPC_NotifyItemUsedToOwner(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return;

            string idLower = itemId.ToLower();
            if (idLower.Contains("adrenaline"))
            {
                StatusBuffHUD.TriggerAdrenalineBuff(10f);
                ItemToastNotificationUI.ShowNotification("Injected Adrenaline Syringe! (+100% Stamina)");
            }
            else if (idLower.Contains("gloves"))
            {
                StatusBuffHUD.TriggerGlovesBuff();
                ItemToastNotificationUI.ShowNotification("Equipped Sterile Gloves! (+30% Repair Speed)");
            }
            else if (idLower.Contains("sedative") || idLower.Contains("pill"))
            {
                StatusBuffHUD.TriggerSedativeBuff(30f);
                ItemToastNotificationUI.ShowNotification("Took Sedative! (Reduces stress)");
            }
            else if (idLower.Contains("mask"))
            {
                StatusBuffHUD.TriggerMaskBuff();
                ItemToastNotificationUI.ShowNotification("Equipped Medical Mask! (Protection)");
            }
            else
            {
                ItemData d = itemDatabase != null ? itemDatabase.GetById(itemId) : null;
                ItemToastNotificationUI.ShowNotification($"Used {(d != null ? d.itemName : itemId)}!");
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyInventoryChanged() => OnInventoryChanged?.Invoke();
    }
}
