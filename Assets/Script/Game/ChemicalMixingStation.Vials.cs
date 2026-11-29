using Fusion;
using Outbreak.Inventory;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Game
{
    /// <summary>
    /// MG4 — Bước 0 (nhặt/lắp 3 lọ rỗng) & Bước 1 (đong A/B/C, xuất ống gần ổn định, gắn vào picpod2, lọ vỡ).
    /// </summary>
    public partial class ChemicalMixingStation
    {
        public int SelectedSourceVial => _selectedSourceVial;

        // ── Bước 0: Nhặt & Lắp 3 lọ rỗng ─────────────────────────────────

        public int CountEmptyPhialsInInventory(PlayerController player)
        {
            InventoryManager inventory = player != null ? player.Inventory : null;
            return inventory != null ? inventory.CountItem(emptyPhialItemId) : 0;
        }

        public bool LocalPlayerHasEmptyPhialsReady()
            => CountEmptyPhialsInInventory(_localPlayer) >= RequiredEmptyPhials;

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

        public int NextEmptyPhialSlot()
        {
            int mask = 0;
            if (CanReadNetworkedState()) mask = EmptyPhialsInsertedMask;
            for (int i = 0; i < RequiredEmptyPhials; i++)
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

        public int CountInsertedEmptyPhials()
        {
            if (!CanReadNetworkedState()) return 0;
            int mask = EmptyPhialsInsertedMask;
            int count = 0;
            for (int i = 0; i < RequiredEmptyPhials; i++)
            {
                if ((mask & (1 << i)) != 0) count++;
            }
            return count;
        }

        public bool LocalPlayerHoldsAnyEmptyPhial()
        {
            InventoryManager inventory = _localPlayer != null ? _localPlayer.Inventory : null;
            return inventory != null && inventory.HasItem(emptyPhialItemId);
        }

        public bool LocalPlayerHoldsPhial(int index)
            => index >= 0 && index < RequiredEmptyPhials && LocalPlayerHoldsAnyEmptyPhial();

        public bool TryLoadEmptyPhials(PlayerController player)
        {
            EnsureOfflineInitialized();
            if (player == null || !player.HasInputAuthority) return false;
            if (IsComplete || IsCoolingDown) return false;
            if (EmptyPhialsLoaded) return true;

            int next = NextEmptyPhialSlot();
            if (next < 0) return true;

            InventoryManager inventory = player.Inventory;
            if (inventory == null || !inventory.HasItem(emptyPhialItemId))
            {
                _feedback = $"Need {EmptyPhialDisplayName} in inventory to put on the table.";
                RefreshChemicalUI(_chemicalTaskUI);
                return false;
            }

            if (!IsNetworkValid)
            {
                inventory.RequestRemoveItemById(emptyPhialItemId, 1);
                ApplyInsertEmptyPhialOnAuthority(next);
            }
            else if (HasStateAuthority)
            {
                if (!inventory.RemoveItemById(emptyPhialItemId, 1))
                {
                    _feedback = $"Need {EmptyPhialDisplayName} in inventory to put on the table.";
                    RefreshChemicalUI(_chemicalTaskUI);
                    return false;
                }
                ApplyInsertEmptyPhialOnAuthority(next);
            }
            else if (player.Object != null)
            {
                RPC_RequestLoadEmptyPhials(player.Object.Id, next);
                _feedback = $"Inserting {EmptyPhialDisplayName} onto bench.";
                RefreshWorldVialVisuals();
                RefreshChemicalUI(_chemicalTaskUI);
                return true;
            }
            else
            {
                return false;
            }

            _feedback = EmptyPhialsLoaded
                ? "All 3 empty phials inserted. Ready to measure (Step 1)."
                : $"Inserted {EmptyPhialDisplayName} onto bench ({CountInsertedEmptyPhials()}/{RequiredEmptyPhials}).";
            RefreshWorldVialVisuals();
            RefreshChemicalUI(_chemicalTaskUI);
            return true;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestLoadEmptyPhials(NetworkId playerId, int phialIndex, RpcInfo info = default)
        {
            if (IsComplete || IsCoolingDown || EmptyPhialsLoaded) return;
            if (!TrySurvivorAtStation(playerId, info, out PlayerController player)) return;
            if (phialIndex < 0 || phialIndex > 2) return;
            if ((EmptyPhialsInsertedMask & (1 << phialIndex)) != 0) return;

            InventoryManager inventory = player.Inventory;
            if (inventory == null || !inventory.HasItem(emptyPhialItemId))
                return;
            if (!inventory.RemoveItemById(emptyPhialItemId, 1))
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
                SynthesisStage = StageVialMeasuring;
            }
            RefreshWorldVialVisuals();
        }

        // ── Bước 1: Thao tác UI Đong dung dịch ────────────────────────────

        public void OnVialClicked(int vialIndex)
        {
            if (!_isOpen || _isFormulaView || vialIndex < 0 || vialIndex > 2) return;
            if (!EmptyPhialsLoaded)
            {
                _feedback = $"You need to place {RequiredEmptyPhials} empty vials on the table before filling them.";
                RefreshChemicalUI(_chemicalTaskUI);
                return;
            }
            if (SynthesisStage != StageVialMeasuring) return;

            PlayerState state = _localPlayer != null ? _localPlayer.GetComponent<PlayerState>() : null;
            if (state != null && !state.IsSurvivor && !state.IsDCA) return;

            if (_selectedSourceVial < 0)
            {
                int amount = vialIndex == 0 ? CurA : vialIndex == 1 ? CurB : CurC;
                if (amount <= 0)
                {
                    _feedback = $"Vial {VaccineSynthesisPuzzle.VialName(vialIndex)} is empty; please select a vial containing a solution to serve as the source vial..";
                    RefreshChemicalUI(_chemicalTaskUI);
                    return;
                }
                _selectedSourceVial = vialIndex;
                _feedback = $"Selected vial {VaccineSynthesisPuzzle.VialName(vialIndex)} as the source. Please click on the target vial to pour into.";
                RefreshChemicalUI(_chemicalTaskUI);
                return;
            }

            if (_selectedSourceVial == vialIndex)
            {
                _selectedSourceVial = -1;
                _feedback = "Chosen Vial Cancelled.";
                RefreshChemicalUI(_chemicalTaskUI);
                return;
            }

            int src = _selectedSourceVial;
            _selectedSourceVial = -1;
            RequestPourVial(src, vialIndex);
        }

        public void ResetVials()
        {
            if (!_isOpen || _isFormulaView) return;
            _selectedSourceVial = -1;
            RequestResetVials();
        }

        /// <summary>Lab UI: lắp 3 lọ rỗng hoặc xuất Vaccine gần ổn định.</summary>
        public void ConfirmInsertVial()
        {
            if (!_isOpen || _isFormulaView || _openUiContext != VaccineSynthesisUiContext.LabBench) return;
            if (!EmptyPhialsLoaded)
            {
                TryLoadEmptyPhials(_localPlayer);
                return;
            }

            TryExportPreparedVial(_localPlayer);
        }

        public bool PlayerHasPreparedVial(PlayerController player)
        {
            InventoryManager inventory = player != null ? player.Inventory : null;
            return inventory != null && inventory.HasItem(preparedVialItemId);
        }

        public bool LocalPlayerHasPreparedVial() => PlayerHasPreparedVial(_localPlayer);

        public bool TryExportPreparedVial(PlayerController player)
        {
            EnsureOfflineInitialized();
            if (player == null || !player.HasInputAuthority) return false;
            if (IsComplete || IsCoolingDown) return false;
            if (!EmptyPhialsLoaded) return false;
            if (CurC != TargetC) return false;
            if (SynthesisStage != StageVialMeasuring && SynthesisStage != StageVialReadyToInsert) return false;

            InventoryManager inventory = player.Inventory;
            if (inventory == null) return false;

            // Đã xuất rồi và vẫn còn ống trên người → không nhân bản.
            if (PreparedVialExported && inventory.HasItem(preparedVialItemId))
            {
                _feedback = $"You already have {NearStableDisplayName}. Take it to your PicPod 2 to attach it.";
                RefreshChemicalUI(_chemicalTaskUI);
                return true;
            }

            if (!inventory.AddItemToToolbarAndSelect(preparedVialItemId, 1))
            {
                _feedback = $"Inventory/toolbar full — unable to collect {NearStableDisplayName}. Please clear some space and try again.";
                RefreshChemicalUI(_chemicalTaskUI);
                return false;
            }

            if (!IsNetworkValid)
            {
                ApplyExportPreparedVialOnAuthority();
            }
            else if (player.Object != null)
            {
                RPC_RequestExportPreparedVial(player.Object.Id);
            }

            _feedback = $"Retrieved {NearStableDisplayName}. Moving it to the picpod2 machine to install into the bay.";
            RefreshWorldVialVisuals();
            RefreshChemicalUI(_chemicalTaskUI);
            return true;
        }

        public bool TryInsertPreparedVial(PlayerController player)
        {
            EnsureOfflineInitialized();
            if (player == null || !player.HasInputAuthority) return false;
            if (IsComplete || IsCoolingDown) return false;
            if (SynthesisStage == StageThermalControl || SynthesisStage == StageCompleted)
                return true;
            if (SynthesisStage != StageVialReadyToInsert && !(SynthesisStage == StageVialMeasuring && CurC == TargetC))
                return false;

            InventoryManager inventory = player.Inventory;
            if (inventory == null || !inventory.HasItem(preparedVialItemId))
                return false;

            inventory.RequestRemoveItemById(preparedVialItemId, 1);

            if (!IsNetworkValid)
            {
                ApplyInsertVialOnAuthority();
                RefreshWorldVialVisuals();
                return true;
            }

            if (player.Object != null)
                RPC_RequestInsertVial(player.Object.Id);
            RefreshWorldVialVisuals();
            return true;
        }

        public void TryInsertPreparedVialFromUi()
        {
            if (_localPlayer == null) return;
            if (!TryInsertPreparedVial(_localPlayer))
            {
                _feedback = $"Need {NearStableDisplayName} in inventory to insert.";
            }
            else
            {
                _feedback = $"Inserted {NearStableDisplayName} into machine. Phial removed from bag.";
            }
            RefreshWorldVialVisuals();
            RefreshChemicalUI(_chemicalTaskUI);
        }

        // ── Gửi yêu cầu đong/gắn qua mạng (Hỗ trợ cả Fusion & Offline) ───

        private void RequestPourVial(int sourceIndex, int targetIndex)
        {
            if (!IsNetworkValid)
            {
                ApplyPourOnAuthority(sourceIndex, targetIndex);
                RefreshChemicalUI(_chemicalTaskUI);
                return;
            }
            if (_localPlayer != null && _localPlayer.Object != null)
                RPC_RequestPourVial(_localPlayer.Object.Id, sourceIndex, targetIndex);
        }

        private void RequestResetVials()
        {
            if (!IsNetworkValid)
            {
                ApplyResetVialsOnAuthority();
                _feedback = "Vials reset to initial state.";
                RefreshChemicalUI(_chemicalTaskUI);
                return;
            }
            if (_localPlayer != null && _localPlayer.Object != null)
                RPC_RequestResetVials(_localPlayer.Object.Id);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestExportPreparedVial(NetworkId playerId, RpcInfo info = default)
        {
            if (IsComplete || IsCoolingDown) return;
            if (!TrySurvivorNearLabOrPod(playerId, info, out _)) return;
            if (CurC != TargetC) return;
            ApplyExportPreparedVialOnAuthority();
        }

        private void ApplyExportPreparedVialOnAuthority()
        {
            if (CurC != TargetC) return;
            if (SynthesisStage != StageVialMeasuring && SynthesisStage != StageVialReadyToInsert) return;
            SynthesisStage = StageVialReadyToInsert;
            PreparedVialExported = true;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestPourVial(NetworkId playerId, int sourceIndex, int targetIndex, RpcInfo info = default)
        {
            if (IsComplete || IsCoolingDown) return;
            if (!TrySurvivorAtStation(playerId, info, out _)) return;
            ApplyPourOnAuthority(sourceIndex, targetIndex);
        }

        private void ApplyPourOnAuthority(int sourceIndex, int targetIndex)
        {
            if (SynthesisStage != StageVialMeasuring || !EmptyPhialsLoaded) return;

            int a = CurA, b = CurB, c = CurC;
            int poured = VaccineSynthesisPuzzle.Pour(CapA, CapB, CapC, ref a, ref b, ref c, sourceIndex, targetIndex);
            if (poured <= 0) return;

            CurA = a;
            CurB = b;
            CurC = c;
            PoursUsed++;

            if (CurC == TargetC)
            {
                SynthesisStage = StageVialReadyToInsert;
                _feedback =
                    $"Exact! Vial C has exactly {TargetC} ml. Click [TAKE {NearStableDisplayName.ToUpperInvariant()}].";
                return;
            }

            if (PoursUsed >= MaxPours)
            {
                // Hết lượt rót -> về ban đầu theo đúng luật MG4
                CurA = CapA;
                CurB = 0;
                CurC = 0;
                PoursUsed = 0;
                _feedback = "Out of pour attempts! Liquid reset to Vial A.";
            }
            else
            {
                _feedback = $"Poured {poured} ml from Vial {VaccineSynthesisPuzzle.VialName(sourceIndex)} to Vial {VaccineSynthesisPuzzle.VialName(targetIndex)}.";
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestResetVials(NetworkId playerId, RpcInfo info = default)
        {
            if (IsComplete || IsCoolingDown) return;
            if (!TrySurvivorAtStation(playerId, info, out _)) return;
            ApplyResetVialsOnAuthority();
        }

        private void ApplyResetVialsOnAuthority()
        {
            if (!EmptyPhialsLoaded) return;
            if (SynthesisStage != StageVialMeasuring && SynthesisStage != StageVialReadyToInsert) return;
            CurA = CapA;
            CurB = 0;
            CurC = 0;
            PoursUsed = 0;
            SynthesisStage = StageVialMeasuring;
            PreparedVialExported = false;
            RefreshWorldVialVisuals();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestInsertVial(NetworkId playerId, RpcInfo info = default)
        {
            if (IsComplete || IsCoolingDown) return;
            if (!TrySurvivorNearLabOrPod(playerId, info, out _)) return;
            ApplyInsertVialOnAuthority();
        }

        private void ApplyInsertVialOnAuthority()
        {
            // Cho phép gắn khi đã xuất ống (ReadyToInsert) hoặc vừa đong xong TargetC.
            if (SynthesisStage == StageThermalControl || SynthesisStage == StageCompleted) return;
            if (CurC != TargetC && SynthesisStage != StageVialReadyToInsert) return;
            SynthesisStage = StageThermalControl;
            PreparedVialExported = true;
            CurrentTemp = StartTemp;
            ThermalMovesUsed = 0;
            _feedback =
                $"Inserted {NearStableDisplayName} into picpod2! " +
                "Calibrate 3 chambers to 50.";
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestBreakVialOnBite(NetworkId playerId, RpcInfo info = default)
        {
            if (IsComplete || SynthesisStage != StageVialMeasuring) return;
            if (!TrySurvivorAtStation(playerId, info, out _)) return;

            if (SpareVialsLeft > 1)
                SpareVialsLeft--;
            else
                SpareVialsLeft = 3; // Hết giá 3 lọ -> lấy khay lọ dự phòng mới

            CurA = CapA;
            CurB = 0;
            CurC = 0;
            PoursUsed = 0;
        }
    }
}
