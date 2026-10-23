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
    /// MG4 / NV8 – Máy Tổng Hợp Vaccine (lấy cảm hứng từ Resident Evil 3 Remake):
    /// - Bước 0: Nhặt 3 lọ rỗng → lắp vào bàn pha chế.
    /// - Bước 1 (bàn lab): Đong 3 lọ A/B/C → xuất "Vaccine gần ổn định" vào inventory.
    /// - Bước 2 (picpod2): Gắn ống gần ổn định vào máy điều nhiệt.
    /// - Bước 3 (picpod2): Điều nhiệt HIGH/MID/LOW → (50,50,50); cần bản chính thức (kết hợp 3 mảnh phiếu).
    /// - Infected: Giữ [E] phá máy (+15 EXP) trên bàn lab hoặc picpod2.
    /// </summary>
    [RequireComponent(typeof(NetworkObject), typeof(GameTaskObject))]
    public sealed partial class ChemicalMixingStation : NetworkBehaviour, IInteractable
    {
        public const int StageVialMeasuring = 0;
        public const int StageVialReadyToInsert = 1;
        public const int StageThermalControl = 2;
        public const int StageCompleted = 3;

        public const float InfectedSabotageHoldSeconds = Outbreak.Infected.InfectedSabotage.Duration;
        public const float InfectedSabotageCooldownSeconds = 35f;
        public const float InfectedSabotageExp = 15f;

        public const string PreparedVialItemId = "item_mg4_prepared_vial";

        [SerializeField] private Transform missingPage;
        [SerializeField] private Transform thermalPod;
        [SerializeField] private Transform measuringVialA;
        [SerializeField] private Transform measuringVialB;
        [SerializeField] private Transform measuringVialC;
        [SerializeField] private Transform worldEmptyPhialA;
        [SerializeField] private Transform worldEmptyPhialB;
        [SerializeField] private Transform worldEmptyPhialC;
        [SerializeField] private Transform insertedVialVisual;
        [SerializeField] private float interactionDistance = 3.5f;
        [SerializeField] private float explosionDamage = 25f;
        [SerializeField] private float retryDelay = 25f;
        [SerializeField, Min(0.5f)] private float thermalSettleSeconds = 2.8f;
        [SerializeField, Min(0.2f)] private float completeUiHoldSeconds = 1.4f;
        [SerializeField] private NetworkObject vaccinePickupPrefab;
        [SerializeField] private string vaccineItemId = "item_vaccine_fever";
        [SerializeField] private string preparedVialItemId = PreparedVialItemId;
        [SerializeField] private string emptyPhialItemId = Mg4EmptyPhialItems.EmptyPhial;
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
        /// <summary>Bit 0..2: lọ rỗng còn ngoài map để nhặt.</summary>
        [HideInInspector, Networked] public int EmptyPhialsWorldMask { get; private set; }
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
        private float _playerDamageAtOpen;
        private bool _readFirstPage;
        private bool _readSecondPage;
        private bool _readThirdPage;
        private bool _offlineCollectedMissingPage;
        private bool _offlineFormulaPage1Taken;
        private bool _offlineFormulaPage2Taken;
        private bool _offlineFormulaPage3Taken;
        private string _feedback = string.Empty;
        private bool _offlineInitialized;
        private VaccineSynthesisUiContext _openUiContext = VaccineSynthesisUiContext.LabBench;
        private bool _offlineThermalSettling;
        private float _offlineThermalSettleEnd = -1f;
        private float _pendingCloseUiAt = -1f;
        private float _openedAtTime;

        public Transform ThermalPod => thermalPod;
        public VaccineSynthesisUiContext OpenUiContext => _openUiContext;

        /// <summary>True only after Fusion Spawned — safe to read [Networked] properties.</summary>
        private bool CanReadNetworkedState()
        {
            if (!Application.isPlaying) return false;
            try
            {
                return Object != null && Object.IsValid && Object.IsInSimulation;
            }
            catch
            {
                return false;
            }
        }

        public bool IsCoolingDown => IsNetworkValid && Runner != null && RetryTimer.IsRunning && !RetryTimer.Expired(Runner);

        public bool IsSabotageCoolingDown => IsNetworkValid && Runner != null && SabotageTimer.IsRunning && !SabotageTimer.Expired(Runner);

        private bool IsNetworkValid => Object != null && Object.IsValid;

        private void Awake()
        {
            _task = GetComponent<GameTaskObject>();
            if (measuringVialA != null) measuringVialA.gameObject.SetActive(false);
            if (measuringVialB != null) measuringVialB.gameObject.SetActive(false);
            if (measuringVialC != null) measuringVialC.gameObject.SetActive(false);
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
            EmptyPhialsWorldMask = 0b111;
            _offlineCollectedMissingPage = false;
            _offlineFormulaPage1Taken = false;
            _offlineFormulaPage2Taken = false;
            _offlineFormulaPage3Taken = false;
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

    }
}
