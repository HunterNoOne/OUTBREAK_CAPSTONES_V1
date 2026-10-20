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
    /// MG4 — prompt, CanInteract, OnInteract.
    /// </summary>
    public partial class ChemicalMixingStation
    {
        public InteractType InteractionType
        {
            get
            {
                PlayerState local = PlayerState.FindLocalPlayer();
                return local != null && local.IsInfected ? InteractType.Hold : InteractType.Instant;
            }
        }

        public float HoldDuration => InfectedSabotageHoldSeconds;

        public string GetInteractionPrompt(PlayerController player)
        {
            EnsureOfflineInitialized();

            bool resolved = PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out _);
            bool isInfected = resolved && state != null && state.IsInfected;
            int sabotageSeconds = 0;
            if (isInfected && IsSabotageCoolingDown)
                sabotageSeconds = Mathf.CeilToInt(SabotageTimer.RemainingTime(Runner) ?? 0f);

            bool showEmpty = AreEmptyPhialsPendingLoad() && SynthesisStage == StageVialMeasuring;
            return StationStatusBuilder.BuildPrompt(new StationStatusBuilder.PromptSnapshot
            {
                IsComplete = IsComplete,
                IsInfected = isInfected,
                IsDca = state != null && state.IsDCA,
                HasTask = _task != null,
                TaskActive = _task != null && _task.IsTaskActive,
                InfectedStunned = stunned,
                SabotageCoolingDown = IsSabotageCoolingDown,
                SabotageCooldownSeconds = sabotageSeconds,
                ShowEmptyPhialPrompt = showEmpty,
                EmptyPhialsInInventory = showEmpty ? CountEmptyPhialsInInventory(player) : 0,
                Stage = SynthesisStage,
                CurC = CurC,
                TargetC = TargetC,
                PreparedVialExported = PreparedVialExported
            });
        }

        public bool CanInteract(PlayerController player)
        {
            EnsureOfflineInitialized();
            if (IsComplete) return false;
            if (_task != null && !_task.IsTaskActive) return false;

            if (PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out Vector3 actorPos)
                && state != null && state.IsInfected)
            {
                if (state.IsIncapacitated || stunned || IsSabotageCoolingDown) return false;
                return GetDistanceToPoint(actorPos) <= interactionDistance + 0.5f;
            }

            if (player == null) return false;
            PlayerState survivorState = player.GetComponent<PlayerState>();
            if (survivorState != null && survivorState.IsNetworkReady
                && ((!survivorState.IsSurvivor && !survivorState.IsDCA) || survivorState.IsIncapacitated))
                return false;

            return GetStationDistance(player) <= interactionDistance;
        }

        public void OnInteract(PlayerController player)
        {
            if (PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out Vector3 actorPos)
                && state != null && state.IsInfected)
            {
                ExecuteInfectedSabotageOnHost(state, stunned, actorPos);
            }
        }

        public void OnHoldProgress(PlayerController player, float progress) { }
        public void OnCancelInteract(PlayerController player) { }
    }
}
