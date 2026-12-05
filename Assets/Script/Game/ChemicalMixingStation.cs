using System;
using System.Collections.Generic;
using Fusion;
using Outbreak.Interaction;
using Outbreak.Inventory;
using Outbreak.Minimap;
using OUTBREAK.Game;
using UnityEngine;

namespace Outbreak.Game
{

    [RequireComponent(typeof(NetworkObject), typeof(GameTaskObject))]
    public sealed partial class ChemicalMixingStation : NetworkBehaviour, IInteractable, ITaskRequirementProvider
    {
        public const int StageVialMeasuring = 0;
        public const int StageVialReadyToInsert = 1;
        public const int StageThermalControl = 2;
        public const int StageCompleted = 3;

        public const float InfectedSabotageHoldSeconds = Outbreak.Infected.InfectedSabotage.Duration;
        public const float InfectedSabotageCooldownSeconds = 35f;
        public const float InfectedSabotageExp = 15f;

        public const string PreparedVialItemId = "item_mg4_prepared_vial";
        public const string DefaultEmptyPhialItemId = "item_mg4_empty_phial";
        public const int RequiredEmptyPhials = 3;
        public const string EmptyPhialDisplayName = "Empty Mixing Phial";
        public const string NearStableDisplayName = "Semi-Synthesized Vaccine";
        public const string FinalDisplayName = "Complete Vaccine";

        [SerializeField] private Transform missingPage;
        [SerializeField] private Transform thermalPod;
        [SerializeField] private Transform measuringVialA;
        [SerializeField] private Transform measuringVialB;
        [SerializeField] private Transform measuringVialC;
        [SerializeField] private Transform insertedVialVisual;
        [SerializeField] private float interactionDistance = 3.5f;
        [SerializeField] private float explosionDamage = 25f;
        [SerializeField] private float retryDelay = 25f;
        [SerializeField, Min(0.5f)] private float thermalSettleSeconds = 2.8f;
        [SerializeField, Min(0.2f)] private float completeUiHoldSeconds = 1.4f;
        [SerializeField] private NetworkObject vaccinePickupPrefab;
        [SerializeField] private string vaccineItemId = "item_vaccine_ultra";
        [SerializeField] private string preparedVialItemId = PreparedVialItemId;
        [SerializeField] private string emptyPhialItemId = DefaultEmptyPhialItemId;
        [SerializeField] private NetworkSessionMutex sessionMutex;
        [SerializeField] private SupplyCrateGuide emptyPhialGuide;
        public string EmptyPhialItemId => emptyPhialItemId;

        // ── Trạng thái tổng thể đồng bộ mạng ──────────────────────────────
        [HideInInspector, Networked] public int SynthesisStage { get; private set; }
        [HideInInspector, Networked] public NetworkBool HasMissingPage { get; private set; }
        /// <summary>Mỗi mảnh chỉ có một tờ trên map. Ai nhặt trước thì tờ đó biến mất với cả đội.</summary>
        [HideInInspector, Networked] public NetworkBool FormulaPage1Taken { get; private set; }
        [HideInInspector, Networked] public NetworkBool FormulaPage2Taken { get; private set; }
        [HideInInspector, Networked] public NetworkBool FormulaPage3Taken { get; private set; }
        [HideInInspector, Networked] public NetworkBool IsSabotaged { get; private set; }
        [HideInInspector, Networked] public NetworkBool IsComplete { get; private set; }
        /// <summary>Đã đạt 50/50/50 — đang ổn định mẫu trước khi trao vaccine (tránh kết thúc giật).</summary>
        [HideInInspector, Networked] public NetworkBool ThermalSettling { get; private set; }
        [Networked] private TickTimer ThermalSettleTimer { get; set; }
        [Networked] private NetworkId ThermalSettlePlayerId { get; set; }
        [HideInInspector, Networked] public NetworkBool PreparedVialExported { get; private set; }
        /// <summary>Đã lắp đủ 3 lọ rỗng lên bàn — mới được đong.</summary>
        [HideInInspector, Networked] public NetworkBool EmptyPhialsLoaded { get; private set; }
        /// <summary>Bit 0..2: lọ A/B/C đã đưa từ túi lên bàn.</summary>
        [HideInInspector, Networked] public int EmptyPhialsInsertedMask { get; private set; }
        [Networked] private NetworkBool VaccineAddedToToolbar { get; set; }
        [HideInInspector, Networked] public int AttemptsUsed { get; private set; }
        [Networked] private TickTimer RetryTimer { get; set; }
        [Networked] private TickTimer SabotageTimer { get; set; }

        // ── Bước 1: Đong dung dịch (3 lọ A, B, C) ─────────────────────────
        [HideInInspector, Networked] public int CapA { get; private set; }
        [HideInInspector, Networked] public int CapB { get; private set; }
        [HideInInspector, Networked] public int CapC { get; private set; }
        [HideInInspector, Networked] public int TargetC { get; private set; }
        [HideInInspector, Networked] public int CurA { get; private set; }
        [HideInInspector, Networked] public int CurB { get; private set; }
        [HideInInspector, Networked] public int CurC { get; private set; }
        [HideInInspector, Networked] public int PoursUsed { get; private set; }
        [HideInInspector, Networked] public int MaxPours { get; private set; }
        [HideInInspector, Networked] public int MinPours { get; private set; }
        [HideInInspector, Networked] public int SpareVialsLeft { get; private set; }

        // ── Bước 3: Điều nhiệt 3 khoang (HIGH / MID / LOW) ────────────────
        [HideInInspector, Networked] public Vector3Int HighVec { get; private set; }
        [HideInInspector, Networked] public Vector3Int MidVec { get; private set; }
        [HideInInspector, Networked] public Vector3Int LowVec { get; private set; }
        [HideInInspector, Networked] public Vector3Int StartTemp { get; private set; }
        [HideInInspector, Networked] public Vector3Int CurrentTemp { get; private set; }
        [HideInInspector, Networked] public int ThermalMovesUsed { get; private set; }
        [HideInInspector, Networked] public int MaxThermalMoves { get; private set; }
        [HideInInspector, Networked] public int MinThermalMoves { get; private set; }
        [HideInInspector, Networked] public int SabotagedChamberIndex { get; private set; }

        private GameTaskObject _task;
        private PlayerController _localPlayer;
        private PlayerCamera _localCamera;
        private PlayerInteractionDetector _localDetector;
        private ChemicalTaskUI _chemicalTaskUI;
        private bool _isOpen;
        private bool _isFormulaView;
        private int _openFormulaPage;
        private Texture2D _openFormulaTexture;
        private bool _openFormulaCanCollect;
        private bool _previousCameraEnabled;
        private bool _previousDetectorEnabled;
        private CursorLockMode _previousCursorLockState;
        private bool _previousCursorVisible;

        private int _selectedSourceVial = -1;
        private int _lastSeenAttempts;
        private int _lastSeenStage = -1;
        private int _lastSeenSpareVials = 3;
        private int _lastSeenEmptyPhialsMask;
        private bool _lastSeenEmptyPhialsLoaded;
        private int _offlineEmptyPhialsMask;
        private bool _offlineEmptyPhialsLoaded;
        private float _playerDamageAtOpen;
        private bool _readFirstPage;
        private bool _readSecondPage;
        private bool _readThirdPage;
        private string _feedback = string.Empty;
        private bool _offlineInitialized;
        private VaccineSynthesisUiContext _openUiContext = VaccineSynthesisUiContext.LabBench;
        private bool _offlineThermalSettling;
        private float _offlineThermalSettleEnd = -1f;
        private float _pendingCloseUiAt = -1f;
        private float _openedAtTime;
        private PlayerRef _activeSessionPlayer = PlayerRef.None;

        public bool IsLocalUIOpen => _isOpen;
        public Transform ThermalPod => thermalPod;
        public VaccineSynthesisUiContext OpenUiContext => _openUiContext;

        /// <summary>True only after Fusion Spawned — safe to read [Networked] properties on Host and Proxies.</summary>
        private bool CanReadNetworkedState()
        {
            if (!Application.isPlaying) return false;
            try
            {
                return Object != null && Object.IsValid;
            }
            catch
            {
                return false;
            }
        }

        public bool IsCoolingDown => IsNetworkValid && Runner != null && RetryTimer.IsRunning && !RetryTimer.Expired(Runner);

        public bool IsSabotageCoolingDown => IsNetworkValid && Runner != null && SabotageTimer.IsRunning && !SabotageTimer.Expired(Runner);

        private bool IsNetworkValid => Object != null && Object.IsValid;

        // ── Lifecycle & Puzzle Initialization ─────────────────────────────

        private void Awake()
        {
            _task = GetComponent<GameTaskObject>();
            if (sessionMutex == null) sessionMutex = GetComponent<NetworkSessionMutex>();
            if (emptyPhialGuide == null) emptyPhialGuide = GetComponent<SupplyCrateGuide>();
            if (measuringVialA != null) measuringVialA.gameObject.SetActive(false);
            if (measuringVialB != null) measuringVialB.gameObject.SetActive(false);
            if (measuringVialC != null) measuringVialC.gameObject.SetActive(false);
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
            CloseLocal();
            ReleaseSessionMutex();
        }

        private void OnDestroy()
        {
            if (sessionMutex != null)
                sessionMutex.OnLocalSessionLost -= HandleLocalSessionLost;
            ReleaseSessionMutex();
        }

        private void HandleLocalSessionLost()
        {
            _activeSessionPlayer = PlayerRef.None;
            if (_isOpen) CloseLocal();
        }

        private void ReleaseSessionMutex()
        {
            if (sessionMutex != null && _activeSessionPlayer != PlayerRef.None)
            {
                PlayerRef holder = _activeSessionPlayer;
                _activeSessionPlayer = PlayerRef.None;
                sessionMutex.Release(holder);
            }
        }

        private static PlayerRef ResolvePlayerRef(PlayerController player)
        {
            if (player == null) return PlayerRef.None;
            if (player.Object != null && player.Object.IsValid && player.Object.InputAuthority != PlayerRef.None)
                return player.Object.InputAuthority;
            if (player.Runner != null)
                return player.Runner.LocalPlayer;
            return PlayerRef.None;
        }

        public override void Spawned()
        {
            if (HasStateAuthority)
            {
                InitializePuzzleState(CreateMatchRng());
            }
            RefreshWorldVialVisuals();
        }

        public void EnsureOfflineInitPublic() => EnsureOfflineInitialized();

        private static System.Random CreateMatchRng()
        {
            // Seed mạnh mỗi trận: TickCount + GUID + instance — CapA/B/C/TargetC random thật.
            int seed = unchecked(
                Environment.TickCount
                ^ (Guid.NewGuid().GetHashCode() * 397)
                ^ (DateTime.UtcNow.Millisecond * 7919));
            return new System.Random(seed);
        }

        private void EnsureOfflineInitialized()
        {
            if (IsNetworkValid)
            {
                if (HasStateAuthority && CapA <= 0)
                    InitializePuzzleState(CreateMatchRng());
                return;
            }

            if (_offlineInitialized) return;
            _offlineInitialized = true;
            InitializePuzzleState(CreateMatchRng());
        }

        private void InitializePuzzleState(System.Random rng)
        {
            VaccineSynthesisPuzzle.VialPuzzleConfig vial = VaccineSynthesisPuzzle.GenerateVialPuzzle(rng);
            CapA = vial.CapA;
            CapB = vial.CapB;
            CapC = vial.CapC;
            TargetC = vial.TargetC;
            CurA = vial.CapA;
            CurB = 0;
            CurC = 0;
            PoursUsed = 0;
            MinPours = vial.MinSteps;
            MaxPours = vial.MaxMoves;
            SpareVialsLeft = 3;

            VaccineSynthesisPuzzle.ThermalPuzzleConfig thermal = VaccineSynthesisPuzzle.GenerateThermalPuzzle(rng);
            HighVec = thermal.HighVec;
            MidVec = thermal.MidVec;
            LowVec = thermal.LowVec;
            StartTemp = thermal.StartTemp;
            CurrentTemp = thermal.StartTemp;
            ThermalMovesUsed = 0;
            MinThermalMoves = thermal.MinSteps;
            MaxThermalMoves = thermal.MaxMoves;

            SynthesisStage = StageVialMeasuring;
            AttemptsUsed = 0;
            SabotagedChamberIndex = -1;
            IsSabotaged = false;
            IsComplete = false;
            ThermalSettling = false;
            ThermalSettleTimer = TickTimer.None;
            HasMissingPage = false;
            FormulaPage1Taken = false;
            FormulaPage2Taken = false;
            FormulaPage3Taken = false;
            PreparedVialExported = false;
            EmptyPhialsLoaded = false;
            EmptyPhialsInsertedMask = 0;
            _offlineEmptyPhialsLoaded = false;
            _offlineEmptyPhialsMask = 0;
            _offlineThermalSettling = false;
            _offlineThermalSettleEnd = -1f;
            _pendingCloseUiAt = -1f;
            RefreshWorldVialVisuals();
        }

        public bool IsThermalSettling =>
            IsNetworkValid ? ThermalSettling : _offlineThermalSettling;

        public float ThermalSettleRemainingSeconds
        {
            get
            {
                if (IsNetworkValid && ThermalSettling && Runner != null)
                    return Mathf.Max(0f, ThermalSettleTimer.RemainingTime(Runner) ?? 0f);
                if (_offlineThermalSettling && _offlineThermalSettleEnd > 0f)
                    return Mathf.Max(0f, _offlineThermalSettleEnd - Time.time);
                return 0f;
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            if (CapA <= 0)
                InitializePuzzleState(new System.Random(Runner.Tick));

            if (RetryTimer.Expired(Runner))
            {
                if (AttemptsUsed >= 3)
                {
                    AttemptsUsed = 0;
                    CurrentTemp = StartTemp;
                    ThermalMovesUsed = 0;
                }
                RetryTimer = TickTimer.None;
            }

            if (ThermalSettling && ThermalSettleTimer.Expired(Runner))
            {
                ThermalSettling = false;
                ThermalSettleTimer = TickTimer.None;
                PlayerController settler = null;
                if (Runner != null && Runner.TryFindObject(ThermalSettlePlayerId, out NetworkObject po))
                    settler = po.GetComponent<PlayerController>();
                FinishVaccineSynthesisOnAuthority(settler != null ? settler : _localPlayer);
            }
        }

        // ── IInteractable ─────────────────────────────────────────────────

        public InteractType InteractionType
        {
            get
            {
                PlayerState local = PlayerState.FindLocalPlayer();
                return local != null && local.IsInfected ? InteractType.Hold : InteractType.Instant;
            }
        }

        public float HoldDuration => InfectedSabotageHoldSeconds;

        private bool IsTaskEffectivelyActive =>
            (_task != null && _task.IsTaskActive)
            || (!IsComplete && TaskManager.Instance != null && TaskManager.Instance.CurrentAct == MatchAct.Act3_Vaccine);

        public string GetInteractionPrompt(PlayerController player)
        {
            EnsureOfflineInitialized();

            bool resolved = PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out _);
            bool isInfected = resolved && state != null && state.IsInfected;
            if (!isInfected && sessionMutex != null && sessionMutex.IsOccupiedByOther(ResolvePlayerRef(player)))
                return NetworkSessionMutex.BusyPromptText;
            int sabotageSeconds = 0;
            if (isInfected && IsSabotageCoolingDown)
                sabotageSeconds = Mathf.CeilToInt(SabotageTimer.RemainingTime(Runner) ?? 0f);

            bool showEmpty = AreEmptyPhialsPendingLoad() && SynthesisStage == StageVialMeasuring;
            if (!isInfected && showEmpty && CountEmptyPhialsInInventory(player) == 0 && emptyPhialGuide != null && emptyPhialGuide.HasCrates)
                return $"[E] Missing Empty Phials — Locate Supply ({CountInsertedEmptyPhials()}/{RequiredEmptyPhials})";
            return StationStatusBuilder.BuildPrompt(new StationStatusBuilder.PromptSnapshot
            {
                IsComplete = IsComplete,
                IsInfected = isInfected,
                IsDca = state != null && state.IsDCA,
                HasTask = _task != null,
                TaskActive = IsTaskEffectivelyActive,
                InfectedStunned = stunned,
                SabotageCoolingDown = IsSabotageCoolingDown,
                SabotageCooldownSeconds = sabotageSeconds,
                ShowEmptyPhialPrompt = showEmpty,
                EmptyPhialsInInventory = showEmpty ? CountEmptyPhialsInInventory(player) : 0,
                EmptyPhialsInserted = showEmpty ? CountInsertedEmptyPhials() : RequiredEmptyPhials,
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
            if (_task != null && !IsTaskEffectivelyActive) return false;

            if (PlayerInteractionDetector.TryResolveActor(player, out PlayerState state, out _, out bool stunned, out Vector3 actorPos)
                && state != null && state.IsInfected)
            {
                if (state.IsIncapacitated || stunned || IsSabotageCoolingDown) return false;
                return GetDistanceToPoint(actorPos) <= interactionDistance + 0.5f;
            }

            if (player == null) return false;
            if (sessionMutex != null && sessionMutex.IsOccupiedByOther(ResolvePlayerRef(player)))
                return false;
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

        public bool HasMissingRequiredItems(PlayerController player, out IReadOnlyList<string> missingItemIds)
        {
            bool networkReady = CanReadNetworkedState();
            bool isComplete = networkReady && IsComplete;
            int stage = networkReady ? SynthesisStage : StageVialMeasuring;

            if (isComplete || stage == StageCompleted)
            {
                missingItemIds = Array.Empty<string>();
                return false;
            }

            var missing = new List<string>();

            if (AreEmptyPhialsPendingLoad())
            {
                int totalPhials = CountInsertedEmptyPhials() + CountEmptyPhialsInInventory(player);
                if (totalPhials < RequiredEmptyPhials && !string.IsNullOrEmpty(emptyPhialItemId))
                    missing.Add(emptyPhialItemId);
            }
            else if (stage == StageVialReadyToInsert && networkReady && PreparedVialExported)
            {
                if (!PlayerHasPreparedVial(player) && !string.IsNullOrEmpty(preparedVialItemId))
                    missing.Add(preparedVialItemId);
            }
            else if (stage == StageThermalControl)
            {
                InventoryManager inventory = player != null ? player.Inventory : null;
                if (inventory == null || !inventory.HasItem(Mg4FormulaItems.Complete))
                {
                    missing.Add(Mg4FormulaItems.Complete);
                    for (int page = 1; page <= 3; page++)
                    {
                        string fragId = Mg4FormulaItems.FragmentId(page);
                        if (!string.IsNullOrEmpty(fragId) && (inventory == null || !inventory.HasItem(fragId)))
                            missing.Add(fragId);
                    }
                }
            }

            if (missing.Count == 0)
            {
                missingItemIds = Array.Empty<string>();
                return false;
            }

            missingItemIds = missing;
            return true;
        }

        // ── Xác thực RPC & Khoảng cách ────────────────────────────────────

        private bool TrySurvivorAtStation(NetworkId id, RpcInfo info, out PlayerController player)
            => TrySurvivorNearLabOrPod(id, info, out player);

        private bool TrySurvivorNearLabOrPod(NetworkId id, RpcInfo info, out PlayerController player)
        {
            if (!TryPlayer(id, info, out player) || !InStationRange(player)) return false;
            return _task == null || IsTaskEffectivelyActive;
        }

        private bool TryPlayer(NetworkId id, RpcInfo info, out PlayerController player)
        {
            player = null;
            if (Runner == null || !Runner.TryFindObject(id, out NetworkObject obj)) return false;
            if (obj.InputAuthority != info.Source && !(info.Source == PlayerRef.None && Runner.IsServer && obj.InputAuthority == Runner.LocalPlayer)) return false;
            player = obj.GetComponent<PlayerController>();
            PlayerState state = obj.GetComponent<PlayerState>();
            return player != null && state != null && state.IsNetworkReady && !state.IsIncapacitated && (state.IsSurvivor || state.IsDCA);
        }

        private bool InStationRange(PlayerController player) => GetStationDistance(player) <= interactionDistance + 0.5f;

        private float GetStationDistance(PlayerController player)
        {
            return player != null ? GetDistanceToPoint(player.transform.position) : float.MaxValue;
        }

        private float GetDistanceToPoint(Vector3 point)
        {
            float distance = Vector3.Distance(point, transform.position);
            foreach (BoxCollider collider in GetComponents<BoxCollider>())
                if (collider.enabled) distance = Mathf.Min(distance, Vector3.Distance(point, collider.ClosestPoint(point)));

            if (thermalPod != null)
            {
                distance = Mathf.Min(distance, Vector3.Distance(point, thermalPod.position));
                foreach (BoxCollider collider in thermalPod.GetComponents<BoxCollider>())
                    if (collider.enabled) distance = Mathf.Min(distance, Vector3.Distance(point, collider.ClosestPoint(point)));
            }

            return distance;
        }

        private float GetUiInteractionDistance(PlayerController player)
        {
            if (player == null) return float.MaxValue;
            if (_openUiContext == VaccineSynthesisUiContext.ThermalPod && thermalPod != null)
            {
                float d = Vector3.Distance(player.transform.position, thermalPod.position);
                foreach (BoxCollider collider in thermalPod.GetComponents<BoxCollider>())
                    if (collider.enabled) d = Mathf.Min(d, Vector3.Distance(player.transform.position, collider.ClosestPoint(player.transform.position)));
                return d;
            }

            return GetStationDistance(player);
        }

        // ── Infected Sabotage ─────────────────────────────────────────────

        public void RequestClearSabotage(PlayerController player)
        {
            if (!IsNetworkValid)
            {
                IsSabotaged = false;
                SabotagedChamberIndex = -1;
                _feedback = "Calibration warning on the device has been restored.";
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
            sessionMutex?.ForceRelease();
            if (thermalPod != null)
                thermalPod.GetComponent<NetworkSessionMutex>()?.ForceRelease();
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
