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
    /// MG4 — Infected phá máy và khôi phục cảnh báo.
    /// </summary>
    public partial class ChemicalMixingStation
    {
        public void RequestClearSabotage(PlayerController player)
        {
            if (!IsNetworkValid)
            {
                IsSabotaged = false;
                SabotagedChamberIndex = -1;
                _feedback = "Đã khôi phục cảnh báo hiệu chuẩn trên thiết bị.";
                RefreshChemicalUI(_chemicalTaskUI);
                return;
            }
            if (player == null || player.Object == null) return;
            RPC_RequestClearSabotage(player.Object.Id);
        }

        public void ExecuteInfectedSabotageFromPod(PlayerState infectedState, bool stunned, Vector3 actorPos)
            => ExecuteInfectedSabotageOnHost(infectedState, stunned, actorPos);

        private void ExecuteInfectedSabotageOnHost(PlayerState infectedState, bool stunned, Vector3 actorPos)
        {
            if (IsNetworkValid && !HasStateAuthority) return;
            if (IsComplete || infectedState == null || !infectedState.IsInfected || infectedState.IsIncapacitated || stunned) return;
            if (IsSabotageCoolingDown || GetDistanceToPoint(actorPos) > interactionDistance + 1f) return;

            var rng = new System.Random(System.Environment.TickCount);
            Vector3Int baseTemp = SynthesisStage == StageThermalControl ? CurrentTemp : StartTemp;
            if (VaccineSynthesisPuzzle.TryComputeSabotagedThermalState(
                    baseTemp, HighVec, MidVec, LowVec, rng,
                    out Vector3Int newTemp, out VaccineSynthesisPuzzle.ThermalSolution newSol, out _))
            {
                Vector3Int diff = newTemp - baseTemp;
                SabotagedChamberIndex = Mathf.Abs(diff.x) >= Mathf.Abs(diff.y) && Mathf.Abs(diff.x) >= Mathf.Abs(diff.z)
                    ? 0
                    : Mathf.Abs(diff.y) >= Mathf.Abs(diff.z) ? 1 : 2;

                StartTemp = newTemp;
                CurrentTemp = newTemp;
                ThermalMovesUsed = 0;
                MinThermalMoves = newSol.MinSteps;
                MaxThermalMoves = newSol.MinSteps + 2;
            }

            IsSabotaged = true;
            if (IsNetworkValid && Runner != null)
                SabotageTimer = TickTimer.CreateFromSeconds(Runner, InfectedSabotageCooldownSeconds);

            infectedState.AddEvolutionPoints(InfectedSabotageExp);
            NoiseManager.Instance?.MakeNoise(transform.position, 35f, NoiseType.GeneratorFail);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestClearSabotage(NetworkId playerId, RpcInfo info = default)
        {
            if (!IsSabotaged || !TrySurvivorAtStation(playerId, info, out _)) return;
            IsSabotaged = false;
            SabotagedChamberIndex = -1;
        }
    }
}
