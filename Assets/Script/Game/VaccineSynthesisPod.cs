using Outbreak.Interaction;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Game
{
    /// <summary>
    /// Máy picpod2: gắn Vaccine gần ổn định (Bước 2) rồi mở UI điều nhiệt (Bước 3).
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
                return "Hold [E] Sabotage Thermal Chamber (+15 EXP)";
            }

            if (station.IsComplete) return "Master Vaccine Complete";

            if (station.AreEmptyPhialsPendingLoad())
                return "[E] Thermal Chamber — Insert 3 empty phials & measure solution first";

            return station.SynthesisStage switch
            {
                ChemicalMixingStation.StageVialMeasuring =>
                    $"[E] Thermal Chamber — Measure & take {ChemicalMixingStation.NearStableDisplayName} first",
                ChemicalMixingStation.StageVialReadyToInsert =>
                    station.PlayerHasPreparedVial(player)
                        ? $"[E] Open Chamber — Insert {ChemicalMixingStation.NearStableDisplayName}"
                        : $"[E] Thermal Chamber — Retrieve {ChemicalMixingStation.NearStableDisplayName} from lab table",
                ChemicalMixingStation.StageThermalControl =>
                    $"[E] Thermal Chamber — Step 3: Calibrate 3 pods to 50°",
                _ => "[E] Thermal Chamber — Synthesize Master Vaccine"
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
                    "Collect 3 empty phials, place on lab bench, and measure solution first.");
                return;
            }

            int stage = station.SynthesisStage;
            if (stage == ChemicalMixingStation.StageVialMeasuring)
            {
                Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                    $"Measure solution and retrieve {ChemicalMixingStation.NearStableDisplayName} from lab bench first.");
                return;
            }

            station.OpenThermalLocal(player);
        }

        public void OnHoldProgress(PlayerController player, float progress) { }
        public void OnCancelInteract(PlayerController player) { }
    }
}
