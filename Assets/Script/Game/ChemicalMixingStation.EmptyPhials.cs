using System;
using System.Collections.Generic;
using Fusion;
using Outbreak.Inventory;
using Outbreak.Interaction;
using OUTBREAK.Game;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Outbreak.Game
{
    /// <summary>
    /// MG4 — nhặt và lắp 3 lọ rỗng.
    /// </summary>
    public partial class ChemicalMixingStation
    {
        public bool IsWorldEmptyPhialAvailable(int index)
        {
            if (index < 0 || index > 2) return false;
            if (!CanReadNetworkedState()) return true;
            if (EmptyPhialsLoaded) return false;
            return (EmptyPhialsWorldMask & (1 << index)) != 0;
        }

        public int CountEmptyPhialsInInventory(PlayerController player)
        {
            InventoryManager inventory = player != null ? player.Inventory : null;
            return inventory != null ? Mg4EmptyPhialItems.CountHeld(inventory) : 0;
        }

        public bool LocalPlayerHasEmptyPhialsReady()
            => CountEmptyPhialsInInventory(_localPlayer) >= Mg4EmptyPhialItems.RequiredCount;

        public bool AreEmptyPhialsPendingLoad()
        {
            try
            {
                if (!CanReadNetworkedState())
                    EnsureOfflineInitialized();
                return !EmptyPhialsLoaded;
            }
            catch
            {
                return true;
            }
        }

        public bool TryPickupWorldEmptyPhial(PlayerController player, int phialIndex)
        {
            EnsureOfflineInitialized();
            if (player == null || !player.HasInputAuthority) return false;
            if (EmptyPhialsLoaded || phialIndex < 0 || phialIndex > 2) return false;
            if ((EmptyPhialsWorldMask & (1 << phialIndex)) == 0) return false;

            PlayerState state = player.GetComponent<PlayerState>();
            if (state == null || state.IsIncapacitated || (!state.IsSurvivor && !state.IsDCA)) return false;
            InventoryManager inventory = player.Inventory;
            string itemId = Mg4EmptyPhialItems.IdForIndex(phialIndex);
            if (inventory == null || string.IsNullOrEmpty(itemId) || !inventory.CanAddItem(itemId, 1))
            {
                Outbreak.UI.ItemToastNotificationUI.ShowNotification("Túi đầy — không nhặt thêm lọ rỗng.");
                return false;
            }

            if (!IsNetworkValid || HasStateAuthority)
                return TryPickupWorldEmptyPhialOnAuthority(player, phialIndex);
            if (player.Object == null) return false;
            RPC_RequestPickupWorldEmptyPhial(player.Object.Id, phialIndex);
            return true;
        }

        public int NextEmptyPhialSlot()
        {
            int mask = 0;
            if (CanReadNetworkedState()) mask = EmptyPhialsInsertedMask;
            for (int i = 0; i < Mg4EmptyPhialItems.RequiredCount; i++)
            {
                if ((mask & (1 << i)) == 0) return i;
            }
            return -1;
        }

        public bool IsEmptyPhialInserted(int index)
        {
            if (index < 0 || index > 2) return false;
            if (!CanReadNetworkedState()) return false;
            return (EmptyPhialsInsertedMask & (1 << index)) != 0;
        }

        public bool LocalPlayerHoldsPhial(int index)
        {
            InventoryManager inventory = _localPlayer != null ? _localPlayer.Inventory : null;
            string itemId = Mg4EmptyPhialItems.IdForIndex(index);
            return inventory != null && !string.IsNullOrEmpty(itemId) && inventory.HasItem(itemId);
        }

        public bool TryLoadEmptyPhials(PlayerController player)
        {
            EnsureOfflineInitialized();
            if (player == null || !player.HasInputAuthority) return false;
            if (IsComplete || IsCoolingDown) return false;
            if (EmptyPhialsLoaded) return true;

            int next = NextEmptyPhialSlot();
            if (next < 0) return true;

            InventoryManager inventory = player.Inventory;
            string itemId = Mg4EmptyPhialItems.IdForIndex(next);
            if (inventory == null || string.IsNullOrEmpty(itemId) || !inventory.HasItem(itemId))
            {
                _feedback = $"Cần {Mg4EmptyPhialItems.DisplayNameForIndex(next)} trong túi để đưa vào bàn.";
                RefreshChemicalUI(_chemicalTaskUI);
                return false;
            }

            if (!IsNetworkValid)
            {
                inventory.RequestRemoveItemById(itemId, 1);
                ApplyInsertEmptyPhialOnAuthority(next);
            }
            else if (HasStateAuthority)
            {
                if (!inventory.RemoveItemById(itemId, 1))
                {
                    _feedback = $"Cần {Mg4EmptyPhialItems.DisplayNameForIndex(next)} trong túi để đưa vào bàn.";
                    RefreshChemicalUI(_chemicalTaskUI);
                    return false;
                }
                ApplyInsertEmptyPhialOnAuthority(next);
            }
            else if (player.Object != null)
            {
                RPC_RequestLoadEmptyPhials(player.Object.Id, next);
                _feedback = $"Đang đưa {Mg4EmptyPhialItems.DisplayNameForIndex(next)} vào bàn.";
                RefreshWorldVialVisuals();
                RefreshChemicalUI(_chemicalTaskUI);
                return true;
            }
            else
            {
                return false;
            }

            _feedback = EmptyPhialsLoaded
                ? "Đã lắp đủ 3 lọ rỗng lên bàn. Bắt đầu đong dung dịch (Bước 1)."
                : $"Đã đưa {Mg4EmptyPhialItems.DisplayNameForIndex(next)} vào bàn. Lọ này đã mất khỏi túi.";
            RefreshWorldVialVisuals();
            RefreshChemicalUI(_chemicalTaskUI);
            return true;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestPickupWorldEmptyPhial(NetworkId playerId, int phialIndex, RpcInfo info = default)
        {
            if (!TryPlayer(playerId, info, out PlayerController player)) return;
            TryPickupWorldEmptyPhialOnAuthority(player, phialIndex);
        }

        private bool TryPickupWorldEmptyPhialOnAuthority(PlayerController player, int phialIndex)
        {
            if (player == null || EmptyPhialsLoaded || phialIndex < 0 || phialIndex > 2)
                return false;
            if ((EmptyPhialsWorldMask & (1 << phialIndex)) == 0)
            {
                if (IsNetworkValid && player.Object != null)
                    RPC_NotifyEmptyPhialAlreadyTaken(player.Object.Id);
                return false;
            }
            PlayerState state = player.GetComponent<PlayerState>();
            if (state == null || state.IsIncapacitated || (!state.IsSurvivor && !state.IsDCA)) return false;
            Transform phial = phialIndex == 0 ? worldEmptyPhialA
                : phialIndex == 1 ? worldEmptyPhialB : worldEmptyPhialC;
            if (phial == null || Vector3.Distance(player.transform.position, phial.position) > 3.5f)
                return false;

            InventoryManager inventory = player.Inventory;
            string itemId = Mg4EmptyPhialItems.IdForIndex(phialIndex);
            if (inventory == null || string.IsNullOrEmpty(itemId) || !inventory.CanAddItem(itemId, 1))
                return false;
            if (!inventory.AddItemToToolbarAndSelect(itemId, 1)
                && !inventory.AddItem(itemId, 1))
                return false;

            ApplyPickupWorldEmptyPhialOnAuthority(phialIndex);
            int confirmedCount = Mg4EmptyPhialItems.CountHeld(inventory);
            string displayName = Mg4EmptyPhialItems.DisplayNameForIndex(phialIndex);
            if (IsNetworkValid)
                RPC_NotifyEmptyPhialPickup(player.Object.Id, phialIndex, confirmedCount);
            else
            {
                HideWorldEmptyPhialForEveryone(phialIndex);
                Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                    $"Đã nhặt {displayName} " +
                    $"({confirmedCount}/{Mg4EmptyPhialItems.RequiredCount}).");
            }
            return true;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyEmptyPhialPickup(NetworkId playerId, int phialIndex, int confirmedCount)
        {
            HideWorldEmptyPhialForEveryone(phialIndex);
            if (Runner == null || !Runner.TryFindObject(playerId, out NetworkObject playerObject))
                return;
            PlayerController player = playerObject.GetComponent<PlayerController>();
            if (player == null || !player.HasInputAuthority) return;
            Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                $"Đã nhặt {Mg4EmptyPhialItems.DisplayNameForIndex(phialIndex)} " +
                $"({confirmedCount}/{Mg4EmptyPhialItems.RequiredCount}).");
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyEmptyPhialAlreadyTaken(NetworkId playerId)
        {
            if (Runner == null || !Runner.TryFindObject(playerId, out NetworkObject playerObject))
                return;
            PlayerController player = playerObject.GetComponent<PlayerController>();
            if (player == null || !player.HasInputAuthority) return;
            Outbreak.UI.ItemToastNotificationUI.ShowNotification("Lọ rỗng này đã có người nhặt.");
        }

        private void HideWorldEmptyPhialForEveryone(int phialIndex)
        {
            Transform phial = phialIndex == 0 ? worldEmptyPhialA
                : phialIndex == 1 ? worldEmptyPhialB : worldEmptyPhialC;
            phial?.GetComponent<Mg4EmptyPhialWorldPickup>()?.MarkTakenForEveryone();
            RefreshWorldVialVisuals();
        }

        private void ApplyPickupWorldEmptyPhialOnAuthority(int phialIndex)
        {
            if (EmptyPhialsLoaded || phialIndex < 0 || phialIndex > 2) return;
            EmptyPhialsWorldMask &= ~(1 << phialIndex);
            RefreshWorldVialVisuals();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestLoadEmptyPhials(NetworkId playerId, int phialIndex, RpcInfo info = default)
        {
            if (IsComplete || IsCoolingDown || EmptyPhialsLoaded) return;
            if (!TrySurvivorAtStation(playerId, info, out PlayerController player)) return;
            if (phialIndex < 0 || phialIndex > 2) return;
            if ((EmptyPhialsInsertedMask & (1 << phialIndex)) != 0) return;

            InventoryManager inventory = player.Inventory;
            string itemId = Mg4EmptyPhialItems.IdForIndex(phialIndex);
            if (inventory == null || string.IsNullOrEmpty(itemId) || !inventory.HasItem(itemId))
                return;
            if (!inventory.RemoveItemById(itemId, 1))
                return;

            ApplyInsertEmptyPhialOnAuthority(phialIndex);
        }

        private void ApplyInsertEmptyPhialOnAuthority(int phialIndex)
        {
            if (phialIndex < 0 || phialIndex > 2 || EmptyPhialsLoaded) return;
            if ((EmptyPhialsInsertedMask & (1 << phialIndex)) != 0) return;

            EmptyPhialsInsertedMask |= 1 << phialIndex;
            if (EmptyPhialsInsertedMask == 0b111)
            {
                EmptyPhialsLoaded = true;
                EmptyPhialsWorldMask = 0;
                SynthesisStage = StageVialMeasuring;
            }
            RefreshWorldVialVisuals();
        }
    }
}
