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
        [SerializeField] private NetworkSessionMutex sessionMutex;

        private Fusion.PlayerRef _activeSessionPlayer = Fusion.PlayerRef.None;
        private bool _holdingPodSession;

        private void Awake()
        {
            if (sessionMutex == null) sessionMutex = GetComponent<NetworkSessionMutex>();
        }

        private void OnEnable()
        {
            if (sessionMutex != null)
                sessionMutex.OnLocalSessionLost += HandleLocalSessionLost;
        }

        private void OnDisable()
        {
            if (sessionMutex != null)
                sessionMutex.OnLocalSessionLost -= HandleLocalSessionLost;
            _holdingPodSession = false;
            ReleaseSessionMutex();
        }

        private void OnDestroy()
        {
            if (sessionMutex != null)
                sessionMutex.OnLocalSessionLost -= HandleLocalSessionLost;
            _holdingPodSession = false;
            ReleaseSessionMutex();
        }

        private void Update()
        {
            if (_holdingPodSession && (station == null || !station.IsLocalUIOpen))
            {
                _holdingPodSession = false;
                ReleaseSessionMutex();
            }
        }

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

            if (sessionMutex != null && sessionMutex.IsOccupiedByOther(ResolvePlayerRef(player)))
                return NetworkSessionMutex.BusyPromptText;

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
            if (sessionMutex != null && sessionMutex.IsOccupiedByOther(ResolvePlayerRef(player)))
                return false;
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
                sessionMutex?.ForceRelease();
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

            if (sessionMutex != null)
            {
                Fusion.PlayerRef localRef = ResolvePlayerRef(player);
                sessionMutex.RequestAcquire(localRef, granted =>
                {
                    if (!granted)
                    {
                        Outbreak.UI.ItemToastNotificationUI.ShowNotification(NetworkSessionMutex.BusyPromptText);
                        return;
                    }
                    if (!this || station == null || !CanInteract(player))
                    {
                        sessionMutex.Release(localRef);
                        return;
                    }
                    _activeSessionPlayer = localRef;
                    _holdingPodSession = true;
                    station.OpenThermalLocal(player);
                });
                return;
            }

            station.OpenThermalLocal(player);
        }

        private void HandleLocalSessionLost()
        {
            _activeSessionPlayer = Fusion.PlayerRef.None;
            _holdingPodSession = false;
            station?.CloseLocal();
        }

        private void ReleaseSessionMutex()
        {
            if (sessionMutex != null && _activeSessionPlayer != Fusion.PlayerRef.None)
            {
                Fusion.PlayerRef holder = _activeSessionPlayer;
                _activeSessionPlayer = Fusion.PlayerRef.None;
                sessionMutex.Release(holder);
            }
        }

        private static Fusion.PlayerRef ResolvePlayerRef(PlayerController player)
        {
            if (player == null) return Fusion.PlayerRef.None;
            if (player.Object != null && player.Object.IsValid && player.Object.InputAuthority != Fusion.PlayerRef.None)
                return player.Object.InputAuthority;
            if (player.Runner != null)
                return player.Runner.LocalPlayer;
            return Fusion.PlayerRef.None;
        }

        public void OnHoldProgress(PlayerController player, float progress) { }
        public void OnCancelInteract(PlayerController player) { }
    }
}
