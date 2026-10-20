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

            if (IsComplete) return $"{Mg4EmptyPhialItems.FinalDisplayName} đã hoàn thành";

            if (PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out _)
                && state != null && state.IsInfected)
            {
                if (_task != null && !_task.IsTaskActive) return string.Empty;
                if (stunned) return string.Empty;
                if (IsSabotageCoolingDown)
                {
                    float left = SabotageTimer.RemainingTime(Runner) ?? 0f;
                    return $"Phá máy đang hồi ({Mathf.CeilToInt(left)}s)";
                }
                return "Giữ [E] Phá máy tổng hợp (+15 EXP)";
            }

            if (state != null && state.IsDCA)
                return "[E] Quan sát máy tổng hợp vaccine (DCA)";

            // NV8 chỉ được TaskManager kích hoạt ở Hồi 3 — báo rõ thay vì chỉ hiện X.
            if (_task != null && !_task.IsTaskActive)
                return "Bàn pha chế — Chưa tới Hồi 3 (Điều chế Vaccine), chưa dùng được";

            if (AreEmptyPhialsPendingLoad() && SynthesisStage == StageVialMeasuring)
            {
                int have = CountEmptyPhialsInInventory(player);
                return have >= Mg4EmptyPhialItems.RequiredCount
                    ? "[E] Bàn pha chế — Đưa 3 lọ rỗng vào để bắt đầu đong"
                    : $"[E] Bàn pha chế — Cần nhặt 3 lọ rỗng ({have}/{Mg4EmptyPhialItems.RequiredCount})";
            }

            return SynthesisStage switch
            {
                StageVialMeasuring => $"[E] Bàn pha chế — Bước 1: Đong dung dịch ({CurC}/{TargetC} ml)",
                StageVialReadyToInsert => PreparedVialExported
                    ? $"[E] Bàn pha chế — Đã lấy {Mg4EmptyPhialItems.NearStableDisplayName} (mang sang picpod2)"
                    : $"[E] Bàn pha chế — Lấy {Mg4EmptyPhialItems.NearStableDisplayName} (mang sang picpod2)",
                StageThermalControl => "[E] Bàn pha chế (Đã xuất ống — dùng máy picpod2 để điều nhiệt)",
                _ => $"[E] Bàn pha chế — Pha Chế {Mg4EmptyPhialItems.FinalDisplayName}"
            };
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
