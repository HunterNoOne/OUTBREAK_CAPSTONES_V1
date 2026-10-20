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
            return inventory != null ? inventory.CountItem(emptyPhialItemId) : 0;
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
            if (state == null || !state.IsSurvivor || state.IsIncapacitated) return false;
            InventoryManager inventory = player.Inventory;
            if (inventory == null || !inventory.CanAddItem(emptyPhialItemId, 1))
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

        public bool TryLoadEmptyPhials(PlayerController player)
        {
            EnsureOfflineInitialized();
            if (player == null || !player.HasInputAuthority) return false;
            if (IsComplete || IsCoolingDown) return false;
            if (EmptyPhialsLoaded) return true;

            InventoryManager inventory = player.Inventory;
            if (inventory == null) return false;

            int have = inventory.CountItem(emptyPhialItemId);
            if (have < Mg4EmptyPhialItems.RequiredCount)
            {
                _feedback =
                    $"Cần {Mg4EmptyPhialItems.RequiredCount} lọ rỗng trên người (đang có {have}). " +
                    "Nhặt 3 lọ cạnh bàn rồi quay lại.";
                RefreshChemicalUI(_chemicalTaskUI);
                return false;
            }

            inventory.RequestRemoveItemById(emptyPhialItemId, Mg4EmptyPhialItems.RequiredCount);

            if (!IsNetworkValid)
            {
                ApplyLoadEmptyPhialsOnAuthority();
                RefreshWorldVialVisuals();
                RefreshChemicalUI(_chemicalTaskUI);
            }
            else if (player.Object != null)
            {
                RPC_RequestLoadEmptyPhials(player.Object.Id);
            }

            _feedback = "Đã lắp 3 lọ rỗng lên bàn. Bắt đầu đong dung dịch (Bước 1).";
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
            if ((EmptyPhialsWorldMask & (1 << phialIndex)) == 0) return false;
            PlayerState state = player.GetComponent<PlayerState>();
            if (state == null || !state.IsSurvivor || state.IsIncapacitated) return false;
            Transform phial = phialIndex == 0 ? worldEmptyPhialA
                : phialIndex == 1 ? worldEmptyPhialB : worldEmptyPhialC;
            if (phial == null || Vector3.Distance(player.transform.position, phial.position) > 3.5f)
                return false;

            InventoryManager inventory = player.Inventory;
            if (inventory == null || !inventory.CanAddItem(emptyPhialItemId, 1))
                return false;
            if (!inventory.AddItemToToolbarAndSelect(emptyPhialItemId, 1)
                && !inventory.AddItem(emptyPhialItemId, 1))
                return false;

            ApplyPickupWorldEmptyPhialOnAuthority(phialIndex);
            int confirmedCount = inventory.CountItem(emptyPhialItemId);
            if (IsNetworkValid)
                RPC_NotifyEmptyPhialPickup(player.Object.Id, confirmedCount);
            else
                Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                    $"Đã nhặt {Mg4EmptyPhialItems.EmptyPhialDisplayName} " +
                    $"({confirmedCount}/{Mg4EmptyPhialItems.RequiredCount}).");
            return true;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyEmptyPhialPickup(NetworkId playerId, int confirmedCount)
        {
            if (Runner == null || !Runner.TryFindObject(playerId, out NetworkObject playerObject))
                return;
            PlayerController player = playerObject.GetComponent<PlayerController>();
            if (player == null || !player.HasInputAuthority) return;
            Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                $"Đã nhặt {Mg4EmptyPhialItems.EmptyPhialDisplayName} " +
                $"({confirmedCount}/{Mg4EmptyPhialItems.RequiredCount}).");
        }

        private void ApplyPickupWorldEmptyPhialOnAuthority(int phialIndex)
        {
            if (EmptyPhialsLoaded || phialIndex < 0 || phialIndex > 2) return;
            EmptyPhialsWorldMask &= ~(1 << phialIndex);
            RefreshWorldVialVisuals();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestLoadEmptyPhials(NetworkId playerId, RpcInfo info = default)
        {
            if (IsComplete || IsCoolingDown || EmptyPhialsLoaded) return;
            if (!TrySurvivorAtStation(playerId, info, out _)) return;
            ApplyLoadEmptyPhialsOnAuthority();
        }

        private void ApplyLoadEmptyPhialsOnAuthority()
        {
            if (EmptyPhialsLoaded) return;
            EmptyPhialsLoaded = true;
            EmptyPhialsWorldMask = 0;
            SynthesisStage = StageVialMeasuring;
            RefreshWorldVialVisuals();
        }
    }
}
