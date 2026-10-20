using Outbreak.Interaction;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Game
{
    /// <summary>
    /// Máy picpod2: gắn Vaccine gần hoàn thiện (Bước 2) rồi mở UI điều nhiệt (Bước 3).
    /// State puzzle vẫn nằm trên <see cref="ChemicalMixingStation"/>.
    /// </summary>
    public sealed class VaccineSynthesisPod : MonoBehaviour, IInteractable
    {
        [SerializeField] private ChemicalMixingStation station;
        [SerializeField] private float interactionDistance = 3.5f;

        public InteractType InteractionType
        {
            get
            {
                PlayerState local = PlayerState.FindLocalPlayer();
                return local != null && local.IsInfected
                    ? InteractType.Hold
                    : InteractType.Instant;
            }
        }

        public float HoldDuration => ChemicalMixingStation.InfectedSabotageHoldSeconds;

        public void SetStation(ChemicalMixingStation mixingStation) => station = mixingStation;

        public string GetInteractionPrompt(PlayerController player)
        {
            if (station == null) return string.Empty;
            station.EnsureOfflineInitPublic();

            if (PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out _)
                && state != null && state.IsInfected)
            {
                if (stunned || station.IsSabotageCoolingDown) return string.Empty;
                return "Giữ [E] Phá máy điều nhiệt (+15 EXP)";
            }

            if (station.IsComplete) return $"{Mg4EmptyPhialItems.FinalDisplayName} đã hoàn thành";

            if (station.AreEmptyPhialsPendingLoad())
                return "[E] Máy picpod2 — Cần lắp 3 lọ rỗng & đong tại bàn pha chế trước";

            return station.SynthesisStage switch
            {
                ChemicalMixingStation.StageVialMeasuring =>
                    $"[E] Máy picpod2 — Cần đong & lấy {Mg4EmptyPhialItems.NearStableDisplayName} tại bàn trước",
                ChemicalMixingStation.StageVialReadyToInsert =>
                    station.PlayerHasPreparedVial(player)
                        ? $"[E] Gắn {Mg4EmptyPhialItems.NearStableDisplayName} vào máy"
                        : $"[E] Máy picpod2 — Cần mang {Mg4EmptyPhialItems.NearStableDisplayName} từ bàn lab",
                ChemicalMixingStation.StageThermalControl =>
                    station.HasFormulaUnlocked
                        ? "[E] Máy picpod2 — Bước 3: Điều nhiệt 3 khoang → 50"
                        : "[E] Máy picpod2 (Cần kết hợp 3 mảnh phiếu trong túi)",
                _ => $"[E] Máy picpod2 — Pha Chế {Mg4EmptyPhialItems.FinalDisplayName}"
            };
        }

        public bool CanInteract(PlayerController player)
        {
            if (station == null || station.IsComplete) return false;

            if (PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out Vector3 actorPos)
                && state != null && state.IsInfected)
            {
                if (state.IsIncapacitated || stunned || station.IsSabotageCoolingDown) return false;
                return Vector3.Distance(actorPos, transform.position) <= interactionDistance + 0.5f;
            }

            if (player == null) return false;
            PlayerState survivorState = player.GetComponent<PlayerState>();
            if (survivorState != null && survivorState.IsNetworkReady
                && ((!survivorState.IsSurvivor && !survivorState.IsDCA) || survivorState.IsIncapacitated))
                return false;

            return Vector3.Distance(player.transform.position, transform.position) <= interactionDistance;
        }

        public void OnInteract(PlayerController player)
        {
            if (station == null || player == null) return;

            if (PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out Vector3 actorPos)
                && state != null && state.IsInfected)
            {
                station.ExecuteInfectedSabotageFromPod(state, stunned, actorPos);
                return;
            }

            if (!player.HasInputAuthority) return;
            if (!CanInteract(player)) return;

            if (station.AreEmptyPhialsPendingLoad())
            {
                Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                    "Hãy nhặt 3 lọ rỗng, lắp vào bàn pha chế và đong dung dịch trước.");
                return;
            }

            int stage = station.SynthesisStage;
            if (stage == ChemicalMixingStation.StageVialMeasuring)
            {
                Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                    $"Hãy đong dung dịch và lấy {Mg4EmptyPhialItems.NearStableDisplayName} tại bàn pha chế trước.");
                return;
            }

            if (stage == ChemicalMixingStation.StageVialReadyToInsert)
            {
                if (!station.PlayerHasPreparedVial(player))
                {
                    Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                        $"Bạn chưa cầm {Mg4EmptyPhialItems.NearStableDisplayName}. Lấy ở bàn pha chế rồi quay lại.");
                    return;
                }

                if (!station.TryInsertPreparedVial(player))
                {
                    Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                        $"Không gắn được {Mg4EmptyPhialItems.NearStableDisplayName}. Thử lại.");
                    return;
                }

                station.RefreshWorldVialVisuals();
            }

            station.OpenThermalLocal(player);
        }

        public void OnHoldProgress(PlayerController player, float progress) { }
        public void OnCancelInteract(PlayerController player) { }
    }
}
