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
    /// MG4 — điều nhiệt HIGH/MID/LOW, ổn định mẫu, trao vaccine.
    /// </summary>
    public partial class ChemicalMixingStation
    {
        // ── Thao tác UI Bước 3: Điều nhiệt 3 khoang ───────────────────────

        public void PressThermalButton(int buttonIndex)
        {
            if (!_isOpen || _isFormulaView || buttonIndex < 0 || buttonIndex > 2) return;
            RequestThermalPress(buttonIndex);
        }

        public void ResetThermal()
        {
            if (!_isOpen || _isFormulaView) return;
            RequestResetThermal();
        }

        private void RequestThermalPress(int buttonIndex)
        {
            if (!IsNetworkValid)
            {
                ApplyThermalPressOnAuthority(null, buttonIndex);
                RefreshChemicalUI(_chemicalTaskUI);
                return;
            }
            if (_localPlayer != null && _localPlayer.Object != null)
                RPC_RequestThermalPress(_localPlayer.Object.Id, buttonIndex);
        }

        private void RequestResetThermal()
        {
            if (!IsNetworkValid)
            {
                ApplyResetThermalOnAuthority();
                _feedback = "Đã đưa 3 khoang về nhiệt độ khởi điểm.";
                RefreshChemicalUI(_chemicalTaskUI);
                return;
            }
            if (_localPlayer != null && _localPlayer.Object != null)
                RPC_RequestResetThermal(_localPlayer.Object.Id);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestThermalPress(NetworkId playerId, int buttonIndex, RpcInfo info = default)
        {
            if (IsComplete || IsCoolingDown) return;
            if (!TrySurvivorAtStation(playerId, info, out PlayerController player)) return;
            if (!PlayerHasFormulaAccess(player)) return;
            ApplyThermalPressOnAuthority(player, buttonIndex);
        }

        private void ApplyThermalPressOnAuthority(PlayerController player, int buttonIndex)
        {
            if (SynthesisStage != StageThermalControl || !PlayerHasFormulaAccess(player)) return;
            if (IsThermalSettling || IsComplete) return;
            if (buttonIndex < 0 || buttonIndex > 2) return;

            Vector3Int delta = buttonIndex == 0 ? HighVec : buttonIndex == 1 ? MidVec : LowVec;
            Vector3Int next = CurrentTemp + delta;
            ThermalMovesUsed++;

            // Kiểm tra vượt biên [0, 80] -> hỏng mẫu, về giá trị đầu, mất 1 lần thử
            if (!VaccineSynthesisPuzzle.IsWithinThermalBounds(next))
            {
                HandleThermalAttemptFailed(player, $"Nhiệt độ vượt ngưỡng an toàn [0..80] ({next.x} / {next.y} / {next.z})! Hỏng mẫu, mất 1 lần thử.");
                return;
            }

            CurrentTemp = next;

            // Đạt đích (50, 50, 50) → phase ổn định trước khi trao vaccine (tránh kết thúc giật).
            if (CurrentTemp.x == VaccineSynthesisPuzzle.ThermalTarget
                && CurrentTemp.y == VaccineSynthesisPuzzle.ThermalTarget
                && CurrentTemp.z == VaccineSynthesisPuzzle.ThermalTarget)
            {
                BeginThermalSettle(player != null ? player : _localPlayer);
                return;
            }

            // Quá số lượt bấm tối đa mà chưa về (50, 50, 50)
            if (ThermalMovesUsed >= MaxThermalMoves)
            {
                HandleThermalAttemptFailed(player, $"Đã hết {MaxThermalMoves} nhịp điều nhiệt mà chưa đạt 50/50/50! Mẫu bị đặt lại, mất 1 lần thử.");
                return;
            }

            _feedback = $"Đã bấm [{ButtonName(buttonIndex)}]: Nhiệt độ 3 khoang hiện tại là {CurrentTemp.x} / {CurrentTemp.y} / {CurrentTemp.z}.";
        }

        private void BeginThermalSettle(PlayerController player)
        {
            float settle = Mathf.Max(0.5f, thermalSettleSeconds);
            _feedback = $"Đạt 50/50/50 — mẫu đang ổn định, chuẩn bị xuất {Mg4EmptyPhialItems.FinalDisplayName}…";

            if (!IsNetworkValid)
            {
                _offlineThermalSettling = true;
                _offlineThermalSettleEnd = Time.time + settle;
                RefreshChemicalUI(_chemicalTaskUI);
                return;
            }

            ThermalSettling = true;
            ThermalSettlePlayerId = player != null && player.Object != null ? player.Object.Id : default;
            if (Runner != null)
                ThermalSettleTimer = TickTimer.CreateFromSeconds(Runner, settle);
            RPC_NotifyThermalSettling(ThermalSettlePlayerId);
            RefreshChemicalUI(_chemicalTaskUI);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyThermalSettling(NetworkId playerId)
        {
            _feedback = $"Đạt 50/50/50 — mẫu đang ổn định, chuẩn bị xuất {Mg4EmptyPhialItems.FinalDisplayName}…";
            RefreshChemicalUI(_chemicalTaskUI);
        }

        private void FinishVaccineSynthesisOnAuthority(PlayerController player)
        {
            CompleteVaccineSynthesis(player);
            _feedback = $"Hoàn thành! {Mg4EmptyPhialItems.FinalDisplayName} đã vào tay — mang đi cứu Survivor.";
            if (IsNetworkValid)
                RPC_NotifyVaccineComplete(player != null && player.Object != null ? player.Object.Id : default);
            else
            {
                _pendingCloseUiAt = Time.time + Mathf.Max(0.2f, completeUiHoldSeconds);
                RefreshChemicalUI(_chemicalTaskUI);
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyVaccineComplete(NetworkId playerId)
        {
            _feedback = $"Hoàn thành! {Mg4EmptyPhialItems.FinalDisplayName} đã vào tay — mang đi cứu Survivor.";
            if (Runner != null && Runner.TryFindObject(playerId, out NetworkObject po))
            {
                PlayerController pc = po.GetComponent<PlayerController>();
                if (pc != null && pc.HasInputAuthority)
                    _pendingCloseUiAt = Time.time + Mathf.Max(0.2f, completeUiHoldSeconds);
            }
            RefreshChemicalUI(_chemicalTaskUI);
        }

        private void HandleThermalAttemptFailed(PlayerController player, string reason)
        {
            CurrentTemp = StartTemp;
            ThermalMovesUsed = 0;
            AttemptsUsed++;
            _feedback = reason;

            if (AttemptsUsed < 3) return;

            // Hết 3 lần thử -> quá nhiệt phát nổ, chờ ổn định
            if (IsNetworkValid && Runner != null)
            {
                RetryTimer = TickTimer.CreateFromSeconds(Runner, retryDelay);
                PlayerState state = player != null ? player.GetComponent<PlayerState>() : null;
                if (state != null) state.ApplyDamageAndDisease(explosionDamage, DiseaseType.None);
                if (player != null) player.ApplyStun(2f);
                RPC_Explosion();
            }
            else
            {
                AttemptsUsed = 0;
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestResetThermal(NetworkId playerId, RpcInfo info = default)
        {
            if (IsComplete || IsCoolingDown) return;
            if (!TrySurvivorAtStation(playerId, info, out _)) return;
            ApplyResetThermalOnAuthority();
        }

        private void ApplyResetThermalOnAuthority()
        {
            if (SynthesisStage != StageThermalControl || IsThermalSettling || IsComplete) return;
            CurrentTemp = StartTemp;
            ThermalMovesUsed = 0;
        }

        private void CompleteVaccineSynthesis(PlayerController player)
        {
            if (IsComplete) return;
            IsComplete = true;
            ThermalSettling = false;
            ThermalSettleTimer = TickTimer.None;
            _offlineThermalSettling = false;
            SynthesisStage = StageCompleted;
            IsSabotaged = false;

            InventoryManager inventory = player != null ? player.Inventory : null;
            bool addedToToolbar = inventory != null && inventory.AddItemToToolbarAndSelect(vaccineItemId);
            VaccineAddedToToolbar = addedToToolbar;

            if (!addedToToolbar && vaccinePickupPrefab != null && IsNetworkValid && Runner != null)
                Runner.Spawn(vaccinePickupPrefab, GetStationTop() + Vector3.up * 0.2f, Quaternion.identity);

            _task?.ReportComplete();
        }

        public static string ButtonName(int buttonIndex)
        {
            return buttonIndex switch
            {
                0 => "HIGH",
                1 => "MID",
                2 => "LOW",
                _ => "?"
            };
        }
    }
}
