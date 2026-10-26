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
    public sealed class ChemicalMixingStation : NetworkBehaviour, IInteractable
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

        // ── Trạng thái tổng thể đồng bộ mạng ──────────────────────────────
        [Networked] public int SynthesisStage { get; private set; }
        [Networked] public NetworkBool HasMissingPage { get; private set; }
        /// <summary>True after someone took fragment 3 from SECRET LAB (world prop hides).</summary>
        [Networked] public NetworkBool FormulaPage3Taken { get; private set; }
        [Networked] public NetworkBool IsSabotaged { get; private set; }
        [Networked] public NetworkBool IsComplete { get; private set; }
        /// <summary>Đã đạt 50/50/50 — đang ổn định mẫu trước khi trao vaccine (tránh kết thúc giật).</summary>
        [Networked] public NetworkBool ThermalSettling { get; private set; }
        [Networked] private TickTimer ThermalSettleTimer { get; set; }
        [Networked] private NetworkId ThermalSettlePlayerId { get; set; }
        [Networked] public NetworkBool PreparedVialExported { get; private set; }
        /// <summary>Đã lắp đủ 3 lọ rỗng lên bàn — mới được đong.</summary>
        [Networked] public NetworkBool EmptyPhialsLoaded { get; private set; }
        /// <summary>Bit 0..2: lọ rỗng còn ngoài map để nhặt.</summary>
        [Networked] public int EmptyPhialsWorldMask { get; private set; }
        [Networked] private NetworkBool VaccineAddedToToolbar { get; set; }
        [Networked] public int AttemptsUsed { get; private set; }
        [Networked] private TickTimer RetryTimer { get; set; }
        [Networked] private TickTimer SabotageTimer { get; set; }

        // ── Bước 1: Đong dung dịch (3 lọ A, B, C) ─────────────────────────
        [Networked] public int CapA { get; private set; }
        [Networked] public int CapB { get; private set; }
        [Networked] public int CapC { get; private set; }
        [Networked] public int TargetC { get; private set; }
        [Networked] public int CurA { get; private set; }
        [Networked] public int CurB { get; private set; }
        [Networked] public int CurC { get; private set; }
        [Networked] public int PoursUsed { get; private set; }
        [Networked] public int MaxPours { get; private set; }
        [Networked] public int MinPours { get; private set; }
        [Networked] public int SpareVialsLeft { get; private set; }

        // ── Bước 3: Điều nhiệt 3 khoang (HIGH / MID / LOW) ────────────────
        [Networked] public Vector3Int HighVec { get; private set; }
        [Networked] public Vector3Int MidVec { get; private set; }
        [Networked] public Vector3Int LowVec { get; private set; }
        [Networked] public Vector3Int StartTemp { get; private set; }
        [Networked] public Vector3Int CurrentTemp { get; private set; }
        [Networked] public int ThermalMovesUsed { get; private set; }
        [Networked] public int MaxThermalMoves { get; private set; }
        [Networked] public int MinThermalMoves { get; private set; }
        [Networked] public int SabotagedChamberIndex { get; private set; }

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
        private bool _offlineFormulaPage3Taken;
        private string _feedback = string.Empty;
        private bool _offlineInitialized;
        private VaccineSynthesisUiContext _openUiContext = VaccineSynthesisUiContext.LabBench;
        private bool _offlineThermalSettling;
        private float _offlineThermalSettleEnd = -1f;
        private float _pendingCloseUiAt = -1f;

        public InteractType InteractionType
        {
            get
            {
                PlayerState local = PlayerState.FindLocalPlayer();
                return local != null && local.IsInfected ? InteractType.Hold : InteractType.Instant;
            }
        }

        public Transform ThermalPod => thermalPod;
        public VaccineSynthesisUiContext OpenUiContext => _openUiContext;

        public void SetThermalPod(Transform pod) => thermalPod = pod;

        public void SetMeasuringVialVisuals(Transform vialA, Transform vialB, Transform vialC)
        {
            measuringVialA = vialA;
            measuringVialB = vialB;
            measuringVialC = vialC;
            RefreshWorldVialVisuals();
        }

        public void SetWorldEmptyPhialVisuals(Transform phialA, Transform phialB, Transform phialC)
        {
            worldEmptyPhialA = phialA;
            worldEmptyPhialB = phialB;
            worldEmptyPhialC = phialC;
            RefreshWorldVialVisuals();
        }

        public void SetInsertedVialVisual(Transform visual)
        {
            insertedVialVisual = visual;
            RefreshWorldVialVisuals();
        }

        public bool IsWorldEmptyPhialAvailable(int index)
        {
            if (index < 0 || index > 2) return false;
            if (!CanReadNetworkedState()) return true;
            if (EmptyPhialsLoaded) return false;
            return (EmptyPhialsWorldMask & (1 << index)) != 0;
        }

        public int CountEmptyPhialsInInventory(PlayerController player)
        {
            InventoryManager inventory = player != null ? player.Inventory : null;
            return inventory != null ? inventory.CountItem(emptyPhialItemId) : 0;
        }

        public bool LocalPlayerHasEmptyPhialsReady()
            => CountEmptyPhialsInInventory(_localPlayer) >= Mg4EmptyPhialItems.RequiredCount;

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

        public void RefreshWorldVialVisuals()
        {
            // Editor installer / pre-Spawned: không đọc [Networked] (Fusion sẽ throw).
            bool exported;
            bool showInserted;
            bool loaded;
            int worldMask;
            if (CanReadNetworkedState())
            {
                exported = PreparedVialExported
                    || SynthesisStage >= StageThermalControl
                    || LocalPlayerHasPreparedVial();
                showInserted = SynthesisStage >= StageThermalControl;
                loaded = EmptyPhialsLoaded;
                worldMask = EmptyPhialsWorldMask;
            }
            else
            {
                exported = false;
                showInserted = false;
                loaded = false;
                worldMask = 0b111;
            }

            // Trên bàn: chỉ hiện sau khi đã lắp 3 lọ rỗng; lọ C ẩn khi đã lấy ống gần ổn định.
            if (measuringVialA != null) measuringVialA.gameObject.SetActive(loaded);
            if (measuringVialB != null) measuringVialB.gameObject.SetActive(loaded);
            if (measuringVialC != null) measuringVialC.gameObject.SetActive(loaded && !exported);

            SetWorldEmptyActive(worldEmptyPhialA, !loaded && (worldMask & 0b001) != 0);
            SetWorldEmptyActive(worldEmptyPhialB, !loaded && (worldMask & 0b010) != 0);
            SetWorldEmptyActive(worldEmptyPhialC, !loaded && (worldMask & 0b100) != 0);

            if (insertedVialVisual != null)
                insertedVialVisual.gameObject.SetActive(showInserted);
        }

        private static void SetWorldEmptyActive(Transform t, bool active)
        {
            if (t != null && t.gameObject.activeSelf != active)
                t.gameObject.SetActive(active);
        }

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

        public float HoldDuration => InfectedSabotageHoldSeconds;

        public bool IsCoolingDown => IsNetworkValid && Runner != null && RetryTimer.IsRunning && !RetryTimer.Expired(Runner);

        public bool IsSabotageCoolingDown => IsNetworkValid && Runner != null && SabotageTimer.IsRunning && !SabotageTimer.Expired(Runner);

        private bool IsNetworkValid => Object != null && Object.IsValid;

        /// <summary>
        /// True after fragment 3 was taken from the world (prop hides).
        /// Safe before NetworkObject spawn.
        /// </summary>
        public bool HasCollectedMissingPage
        {
            get
            {
                if (!IsNetworkValid) return _offlineFormulaPage3Taken || _offlineCollectedMissingPage;
                return FormulaPage3Taken || HasMissingPage;
            }
        }

        /// <summary>Thermal unlocked: assembled official document (team flag) or local player holds it.</summary>
        public bool HasFormulaUnlocked =>
            HasMissingPage || LocalPlayerHasAssembledFormula();

        public bool LocalPlayerHasAssembledFormula()
        {
            if (_localPlayer != null && _localPlayer.Inventory != null)
                return _localPlayer.Inventory.HasItem(Mg4FormulaItems.Complete);

            PlayerState local = PlayerState.FindLocalPlayer();
            if (local == null) return false;
            InventoryManager inv = local.GetComponent<InventoryManager>();
            return inv != null && inv.HasItem(Mg4FormulaItems.Complete);
        }

        public int SelectedSourceVial => _selectedSourceVial;
        public bool HasReadPage1 => _readFirstPage;
        public bool HasReadPage2 => _readSecondPage;
        public bool HasReadPage3 => _readThirdPage;

        private void Awake()
        {
            _task = GetComponent<GameTaskObject>();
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
            FormulaPage3Taken = false;
            PreparedVialExported = false;
            EmptyPhialsLoaded = false;
            EmptyPhialsWorldMask = 0b111;
            _offlineCollectedMissingPage = false;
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

        public string GetInteractionPrompt(PlayerController player)
        {
            EnsureOfflineInitialized();

            if (IsComplete) return "Ống Vaccine Gốc đã hoàn thành";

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
                _ => "[E] Bàn pha chế — Pha Chế Ống Vaccine Gốc"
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

        public void OpenLocal(PlayerController player)
        {
            OpenWithContext(player, VaccineSynthesisUiContext.LabBench);
        }

        public void OpenThermalLocal(PlayerController player)
        {
            OpenWithContext(player, VaccineSynthesisUiContext.ThermalPod);
        }

        private void OpenWithContext(PlayerController player, VaccineSynthesisUiContext context)
        {
            EnsureOfflineInitialized();
            if (player == null || !player.HasInputAuthority) return;
            if (context == VaccineSynthesisUiContext.LabBench && !CanInteract(player)) return;
            if (!BeginLocalUI(player)) return;

            _openUiContext = context;
            _selectedSourceVial = -1;
            _lastSeenAttempts = AttemptsUsed;
            _lastSeenStage = SynthesisStage;
            _lastSeenSpareVials = SpareVialsLeft;
            PlayerState state = player.GetComponent<PlayerState>();
            _playerDamageAtOpen = state != null ? state.DamagePercentage : 0f;
            _feedback = string.Empty;
            _isFormulaView = false;
            _chemicalTaskUI.ShowStation(this, context);
            InteractionUI.Instance?.Hide();
        }

        public void OpenFormulaLocal(PlayerController player, int pageNumber, Texture2D texture, bool canCollectPage)
        {
            EnsureOfflineInitialized();
            if (player == null || !player.HasInputAuthority || pageNumber < 1 || pageNumber > 3) return;
            if (!BeginLocalUI(player)) return;

            _isFormulaView = true;
            _openFormulaPage = pageNumber;
            _openFormulaTexture = texture != null ? texture : ResolvePageTexture(pageNumber);
            _openFormulaCanCollect = canCollectPage;
            MarkPageRead(pageNumber);

            RenderFormulaPageToUI();
            InteractionUI.Instance?.Hide();
        }

        /// <summary>Xem lại mảnh phiếu từ túi đồ (không nhặt).</summary>
        public void OpenFormulaFromInventory(PlayerController player, int pageNumber)
        {
            OpenFormulaLocal(player, pageNumber, ResolvePageTexture(pageNumber), canCollectPage: false);
        }

        /// <summary>Xem bản chính thức (3 phần ghép) từ túi — không tiêu hao.</summary>
        public bool OpenAssembledFormulaFromInventory(PlayerController player)
        {
            EnsureOfflineInitialized();
            if (player == null || !player.HasInputAuthority) return false;
            if (!BeginLocalUI(player)) return false;

            _isFormulaView = true;
            _openFormulaPage = 0; // assembled
            _openFormulaTexture = ResolvePageTexture(1);
            _openFormulaCanCollect = false;
            _readFirstPage = _readSecondPage = _readThirdPage = true;

            if (_chemicalTaskUI != null)
            {
                BuildAssembledFormulaTexts(out string title, out string subtitle, out string body, out string footer);
                _chemicalTaskUI.ShowFormula(this, _openFormulaTexture, title, subtitle, body, footer, false);
            }
            InteractionUI.Instance?.Hide();
            return true;
        }

        private void RenderFormulaPageToUI()
        {
            if (_chemicalTaskUI == null) return;
            if (_openFormulaPage == 0)
            {
                BuildAssembledFormulaTexts(out string title, out string subtitle, out string body, out string footer);
                _chemicalTaskUI.ShowFormula(this, _openFormulaTexture, title, subtitle, body, footer, false);
                return;
            }

            BuildFormulaSheetTexts(_openFormulaPage, out string title2, out string subtitle2, out string body2, out string footer2);
            _chemicalTaskUI.ShowFormula(this, _openFormulaTexture, title2, subtitle2, body2, footer2, _openFormulaCanCollect);
        }

        private Texture2D ResolvePageTexture(int pageNumber)
        {
            foreach (ChemicalFormulaSheet sheet in UnityEngine.Object.FindObjectsByType<ChemicalFormulaSheet>(FindObjectsSortMode.None))
            {
                if (sheet != null && sheet.PageNumber == pageNumber && sheet.PageTexture != null)
                    return sheet.PageTexture;
            }

            if (pageNumber == 3)
            {
                ChemicalFormulaPage page = UnityEngine.Object.FindFirstObjectByType<ChemicalFormulaPage>();
                if (page != null && page.PageTexture != null) return page.PageTexture;
            }

            return _openFormulaTexture;
        }

        public void BuildAssembledFormulaTexts(
            out string headerTitle,
            out string sectionHeading,
            out string mainBody,
            out string footerNote)
        {
            BuildFormulaSheetTexts(1, out _, out string s1, out string b1, out _);
            BuildFormulaSheetTexts(2, out _, out string s2, out string b2, out _);
            BuildFormulaSheetTexts(3, out _, out string s3, out string b3, out _);

            headerTitle = "PHIẾU CÔNG THỨC — BẢN CHÍNH THỨC";
            sectionHeading = "ĐÃ KẾT HỢP 3 MẢNH · XEM LẠI TỪ TÚI ĐỒ BẤT CỨ LÚC NÀO";
            mainBody =
                $"<b>═══ PHẦN 1 — ĐONG ═══</b>\n{s1}\n\n{b1}\n\n" +
                $"<b>═══ PHẦN 2 — VECTOR NHIỆT ═══</b>\n{s2}\n\n{b2}\n\n" +
                $"<b>═══ PHẦN 3 — PHÁC ĐỒ ═══</b>\n{s3}\n\n{b3}";
            footerNote = "Gợi ý chỉ có trên phiếu này. Chuột phải / [F] trong túi để xem lại — máy điều chế sẽ không hiện spoiler.";
        }

        /// <summary>
        /// Tạo nội dung động cho 3 mảnh giấy công thức (Guided Hint) khớp 100% với thông số máy của trận.
        /// </summary>
        public void BuildFormulaSheetTexts(
            int pageNumber,
            out string headerTitle,
            out string sectionHeading,
            out string mainBody,
            out string footerNote)
        {
            EnsureOfflineInitialized();

            if (pageNumber == 1)
            {
                headerTitle = "PHIẾU CÔNG THỨC 01/03 — ĐONG DUNG DỊCH";
                sectionHeading = $"MỤC TIÊU: LỌ C CHỨA ĐÚNG {TargetC} ML";

                string hintSteps = BuildVialGuidedHint(3);
                mainBody =
                    $"<b>• Thông số 3 lọ (không có vạch chia):</b>\n" +
                    $"   - <b>Lọ A:</b> {CapA}/{CapA} ml (Đầy ban đầu)\n" +
                    $"   - <b>Lọ B:</b> 0/{CapB} ml (Lọ trung gian)\n" +
                    $"   - <b>Lọ C:</b> 0/{CapC} ml (Cần đong đúng <b><color=#0E5A4A>{TargetC} ml</color></b>)\n\n" +
                    $"<b>• Luật rót:</b> Bấm lọ nguồn → bấm lọ đích. Rót tới khi nguồn cạn hoặc đích đầy.\n" +
                    $"<b>• Giới hạn lượt:</b> Tối đa <b>{MaxPours} lượt</b> (tối thiểu {MinPours} lần rót).\n\n" +
                    $"<b>💡 GỢI Ý 3 BƯỚC RÓT ĐẦU TIÊN:</b>\n{hintSteps}";

                footerNote = "CẢNH BÁO: Bị Infected cắn khi đang đong sẽ làm vỡ Lọ C (còn " + SpareVialsLeft + " lọ dự phòng trên giá).";
            }
            else if (pageNumber == 2)
            {
                headerTitle = "PHIẾU CÔNG THỨC 02/03 — VECTOR ĐIỀU NHIỆT";
                sectionHeading = "BẢNG HIỆU CHUẨN 3 KHOANG (ĐÍCH: 50 / 50 / 50)";

                mainBody =
                    $"<b>• Mỗi nút tác động đồng thời vào cả 3 khoang (Khoang 1 / Khoang 2 / Khoang 3):</b>\n\n" +
                    $"   <color=#B83227><b>[ HIGH ]</b></color>   :   <b>{VaccineSynthesisPuzzle.FormatVector(HighVec)}</b>\n" +
                    $"   <color=#C86D1E><b>[ MID  ]</b></color>   :   <b>{VaccineSynthesisPuzzle.FormatVector(MidVec)}</b>\n" +
                    $"   <color=#16796F><b>[ LOW  ]</b></color>   :   <b>{VaccineSynthesisPuzzle.FormatVector(LowVec)}</b>\n\n" +
                    $"<b>• Ngưỡng an toàn:</b> Mọi khoang phải nằm trong <b>[0 .. 80]</b> ở mọi bước.\n" +
                    $"   Nếu bất kỳ khoang nào <b>< 0</b> hoặc <b>> 80</b> → Hỏng mẫu, về nhiệt độ đầu, mất 1 lần thử (tối đa 3 lần).\n\n" +
                    $"<b>• Lưu ý:</b> Nhặt <b>3 lọ rỗng</b> → lắp vào bàn → đong xong lấy <b>{Mg4EmptyPhialItems.NearStableDisplayName}</b> mang sang <b>picpod2</b>. " +
                    $"Cần <b>kết hợp 3 mảnh phiếu trong túi</b> để mở khóa điều nhiệt.";

                footerNote = "LAB3 / MG4 — Bộ nút có định thức ≠ 0; gắn ống tại picpod2 rồi mới điều nhiệt.";
            }
            else
            {
                headerTitle = "PHIẾU CÔNG THỨC 03/03 — PHÁC ĐỒ TỔNG HỢP";
                sectionHeading = "CÔNG THỨC CÂN BẰNG NHIỆT (50 / 50 / 50)";

                VaccineSynthesisPuzzle.ThermalSolution sol = VaccineSynthesisPuzzle.SolveThermal(
                    CurrentTemp, HighVec, MidVec, LowVec);

                string solutionHint;
                if (sol.Solvable && sol.MinSteps > 0)
                {
                    string firstBtn = sol.ButtonSequence.Count > 0 ? ButtonName(sol.ButtonSequence[0]) : "HIGH";
                    solutionHint =
                        $"<b>• Nhiệt độ 3 khoang hiện tại:</b> <b>({CurrentTemp.x}  |  {CurrentTemp.y}  |  {CurrentTemp.z})</b>\n" +
                        $"<b>• Số nhịp cần bấm:</b> Đúng <b>{sol.MinSteps} nhịp</b> (Giới hạn cho phép: {MaxThermalMoves} lượt)\n\n" +
                        $"<b>💡 TỔ HỢP NÚT CẦN BẤM:</b>\n" +
                        $"   - Nút <color=#B83227><b>HIGH</b></color> :  <b>{sol.HighPresses} lần</b>   ({VaccineSynthesisPuzzle.FormatVector(HighVec)})\n" +
                        $"   - Nút <color=#C86D1E><b>MID</b></color>  :  <b>{sol.MidPresses} lần</b>   ({VaccineSynthesisPuzzle.FormatVector(MidVec)})\n" +
                        $"   - Nút <color=#16796F><b>LOW</b></color>  :  <b>{sol.LowPresses} lần</b>   ({VaccineSynthesisPuzzle.FormatVector(LowVec)})\n\n" +
                        $"<b>• Gợi ý nhịp đầu an toàn:</b> Hãy bấm <b>[{firstBtn}]</b> trước tiên để không vượt ngưỡng [0..80].";
                }
                else if (CurrentTemp == new Vector3Int(50, 50, 50))
                {
                    solutionHint = "<b>• Cả 3 khoang đã đạt chuẩn (50 / 50 / 50)!</b>";
                }
                else
                {
                    VaccineSynthesisPuzzle.ThermalSolution baseSol = VaccineSynthesisPuzzle.SolveThermal(
                        StartTemp, HighVec, MidVec, LowVec);
                    solutionHint =
                        $"<b>• Nhiệt độ gốc:</b> ({StartTemp.x} | {StartTemp.y} | {StartTemp.z})\n" +
                        $"<b>• Tổ hợp gốc ({baseSol.MinSteps} nhịp):</b> HIGH × {baseSol.HighPresses} · MID × {baseSol.MidPresses} · LOW × {baseSol.LowPresses}\n" +
                        $"<i>(Khoang hiện tại đã lệch khỏi quỹ đạo, hãy bấm Đặt Lại Nhiệt trên máy rồi áp dụng tổ hợp trên!)</i>";
                }

                mainBody = solutionHint + "\n\n" +
                    "<b>• Lưu ý:</b> Nếu Infected đập máy làm lệch nhiệt (+5°C), phác đồ này sẽ tự động cập nhật lại số nhịp tương ứng.";

                footerNote = HasFormulaUnlocked
                    ? "ĐÃ CÓ BẢN CHÍNH THỨC — Đã mở khóa Bước 3 (Điều nhiệt) tại picpod2."
                    : "Bấm [NHẶT MẢNH PHIẾU] → đủ 3 mảnh trong túi → Tab → KẾT HỢP thành bản chính thức.";
            }
        }

        private string BuildVialGuidedHint(int maxHintSteps)
        {
            if (!VaccineSynthesisPuzzle.SolveVial(CapA, CapB, CapC, CapA, 0, 0, TargetC,
                    out List<VaccineSynthesisPuzzle.VialStep> path) || path.Count == 0)
            {
                return "   Hãy rót từ Lọ A sang Lọ C, sau đó san qua Lọ B.";
            }

            int count = Mathf.Min(maxHintSteps, path.Count);
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < count; i++)
            {
                var step = path[i];
                sb.Append($"   {i + 1}) Rót <b>Lọ {VaccineSynthesisPuzzle.VialName(step.From)} → Lọ {VaccineSynthesisPuzzle.VialName(step.To)}</b> ");
                sb.Append($"<i>(thành {step.AfterA} / {step.AfterB} / {step.AfterC} ml)</i>");
                if (i < count - 1) sb.Append('\n');
            }
            if (path.Count > count)
                sb.Append($"\n   <i>... (còn {path.Count - count} bước nữa là Lọ C đạt đúng {TargetC} ml)</i>");
            return sb.ToString();
        }

        public string BuildCompactHintSummary()
        {
            // Sau khi có bản chính thức: KHÔNG spoil gợi ý trên máy — buộc xem lại trong túi.
            if (HasFormulaUnlocked)
            {
                return
                    "<b>Bản chính thức đã sẵn sàng.</b>\n" +
                    "Gợi ý đong / vector / nhịp bấm <b>chỉ nằm trên Phiếu Công Thức trong túi</b>.\n" +
                    "<i>Mở túi (Tab) → chuột phải Phiếu Công Thức để xem lại — hãy ghi nhớ rồi quay lại máy.</i>";
            }

            string hint1 = _readFirstPage
                ? $"<b>[Mảnh 1]:</b> Đã nhặt / đọc. Đích Lọ C = <b>{TargetC} ml</b> (xem chi tiết trên mảnh trong túi)."
                : "<b>[Mảnh 1]:</b> <i>Chưa nhặt phiếu đong trên bàn Lab.</i>";

            string hint2 = _readSecondPage
                ? "<b>[Mảnh 2]:</b> Đã nhặt / đọc. Vector HIGH/MID/LOW — xem lại trên mảnh trong túi."
                : "<b>[Mảnh 2]:</b> <i>Chưa nhặt phiếu vector trên bàn Lab.</i>";

            string hint3 = HasCollectedMissingPage
                ? "<b>[Mảnh 3]:</b> Đã nhặt. Mở túi (Tab) → <b>KẾT HỢP</b> 3 mảnh thành bản chính thức."
                : "<b>[Mảnh 3]:</b> <color=#B83227>Chưa nhặt tại SECRET LAB.</color>";

            return $"{hint1}\n{hint2}\n{hint3}";
        }

        private string BuildInlineVialHint()
        {
            if (!VaccineSynthesisPuzzle.SolveVial(CapA, CapB, CapC, CurA, CurB, CurC, TargetC,
                    out List<VaccineSynthesisPuzzle.VialStep> fromNow) || fromNow.Count == 0)
            {
                return CurC == TargetC ? "Đã đạt chuẩn!" : string.Empty;
            }

            int show = Mathf.Min(2, fromNow.Count);
            string steps = "";
            for (int i = 0; i < show; i++)
            {
                if (i > 0) steps += " → ";
                steps += $"{VaccineSynthesisPuzzle.VialName(fromNow[i].From)}→{VaccineSynthesisPuzzle.VialName(fromNow[i].To)}";
            }
            return $"Gợi ý tiếp: <b>{steps}</b> (còn {fromNow.Count} bước)";
        }

        private bool BeginLocalUI(PlayerController player)
        {
            if (_isOpen || !EnsureChemicalTaskUI()) return false;
            _localPlayer = player;
            _localCamera = player.GetComponent<PlayerCamera>();
            _localDetector = player.GetComponent<PlayerInteractionDetector>();
            _previousCameraEnabled = _localCamera != null && _localCamera.enabled;
            _previousDetectorEnabled = _localDetector != null && _localDetector.enabled;
            _previousCursorLockState = Cursor.lockState;
            _previousCursorVisible = Cursor.visible;
            if (_localCamera != null) _localCamera.enabled = false;
            if (_localDetector != null) _localDetector.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _isOpen = true;
            _localPlayer?.GetComponent<OUTBREAK.Game.PlayerState>()?.SetRepairingMachine(true);
            _chemicalTaskUI.gameObject.SetActive(true);
            return true;
        }

        private bool EnsureChemicalTaskUI()
        {
            if (_chemicalTaskUI != null) return true;
            GameObject prefab = Resources.Load<GameObject>("UI/ChemicalTaskUI");
            if (prefab == null)
            {
                Debug.LogError("[ChemicalMixingStation] Missing Resources/UI/ChemicalTaskUI.prefab. Import the prefab before playing.", this);
                return false;
            }

            GameObject instance = Instantiate(prefab);
            _chemicalTaskUI = instance.GetComponent<ChemicalTaskUI>();
            if (_chemicalTaskUI == null)
            {
                Destroy(instance);
                Debug.LogError("[ChemicalMixingStation] ChemicalTaskUI.prefab has no ChemicalTaskUI component.", this);
                return false;
            }

            instance.SetActive(false);
            return true;
        }

        public void RefreshChemicalUI(ChemicalTaskUI ui)
        {
            EnsureOfflineInitialized();
            if (ui == null || _localPlayer == null) return;

            PlayerState state = _localPlayer.GetComponent<PlayerState>();
            bool isDca = state != null && state.IsDCA;
            bool isSurvivor = state == null || state.IsSurvivor;

            string status = BuildStatusLine(isDca);
            string compactHints = BuildCompactHintSummary();

            ui.RefreshSynthesisStation(
                this,
                SynthesisStage,
                isSurvivor && !IsCoolingDown && !IsComplete,
                HasFormulaUnlocked,
                IsSabotaged,
                compactHints,
                status,
                _openUiContext);
        }

        private string BuildStatusLine(bool isDca)
        {
            if (IsComplete)
            {
                return VaccineAddedToToolbar
                    ? "✅ Đã nhận Ống Vaccine Gốc vào thanh công cụ! Hãy tiến ra Điểm Sơ Tán."
                    : "✅ Ống Vaccine Gốc đã hoàn thành! Kiểm tra toolbar và ra Điểm Sơ Tán.";
            }

            if (isDca)
                return "Chế độ quan sát DCA: Hãy hỗ trợ đọc công thức và khóa cửa phòng đông lạnh bảo vệ Survivor.";

            if (IsCoolingDown)
            {
                float left = RetryTimer.RemainingTime(Runner) ?? 0f;
                return $"⚠ Quá nhiệt phát nổ! Chờ máy ổn định ({Mathf.CeilToInt(left)}s) để thử lại.";
            }

            if (IsSabotaged)
            {
                string chamberNote = SabotagedChamberIndex >= 0
                    ? $" (Khoang {SabotagedChamberIndex + 1} bị lệch nhiệt)"
                    : string.Empty;
                return $"⚠ CẢNH BÁO: Máy vừa bị Infected đập phá{chamberNote}! Hãy kiểm tra lại nhiệt độ hoặc bấm Khôi Phục.";
            }

            if (IsThermalSettling)
            {
                int left = Mathf.CeilToInt(ThermalSettleRemainingSeconds);
                return $"Nhiệt đạt 50/50/50 — đang ổn định mẫu vaccine… ({left}s)";
            }

            if (!string.IsNullOrEmpty(_feedback))
                return _feedback;

            if (!EmptyPhialsLoaded && SynthesisStage <= StageVialReadyToInsert)
            {
                int have = CountEmptyPhialsInInventory(_localPlayer);
                return have >= Mg4EmptyPhialItems.RequiredCount
                    ? "Bước 0: Đã có đủ 3 lọ rỗng — bấm [ĐƯA 3 LỌ RỖNG VÀO BÀN] để bắt đầu đong."
                    : $"Bước 0: Nhặt 3 lọ rỗng cạnh bàn ({have}/{Mg4EmptyPhialItems.RequiredCount}) rồi lắp vào bàn pha chế.";
            }

            return SynthesisStage switch
            {
                StageVialMeasuring =>
                    $"Bước 1/3 (Bàn lab): Đong Lọ C đúng {TargetC} ml rồi lấy {Mg4EmptyPhialItems.NearStableDisplayName}. (Lượt rót: {PoursUsed}/{MaxPours} · Lọ dự phòng: {SpareVialsLeft})",
                StageVialReadyToInsert =>
                    $"Đã đong đúng {TargetC} ml. Lấy {Mg4EmptyPhialItems.NearStableDisplayName} → mang sang picpod2 để gắn (Bước 2).",
                StageThermalControl => HasMissingPage
                    ? $"Bước 3/3 (picpod2): HIGH / MID / LOW → 50/50/50. (Lượt: {ThermalMovesUsed}/{MaxThermalMoves} · Còn {Mathf.Max(0, 3 - AttemptsUsed)}/3 lần thử)"
                    : $"Đã gắn {Mg4EmptyPhialItems.NearStableDisplayName} trên picpod2 — cần kết hợp 3 mảnh phiếu để mở khóa điều nhiệt!",
                _ => string.Empty
            };
        }

        // ── Thao tác UI Bước 1: Đong dung dịch ────────────────────────────

        public void OnVialClicked(int vialIndex)
        {
            if (!_isOpen || _isFormulaView || vialIndex < 0 || vialIndex > 2) return;
            if (!EmptyPhialsLoaded)
            {
                _feedback = $"Cần đưa đủ {Mg4EmptyPhialItems.RequiredCount} lọ rỗng vào bàn trước khi đong.";
                RefreshChemicalUI(_chemicalTaskUI);
                return;
            }
            if (SynthesisStage != StageVialMeasuring) return;

            PlayerState state = _localPlayer != null ? _localPlayer.GetComponent<PlayerState>() : null;
            if (state != null && !state.IsSurvivor) return;

            if (_selectedSourceVial < 0)
            {
                int amount = vialIndex == 0 ? CurA : vialIndex == 1 ? CurB : CurC;
                if (amount <= 0)
                {
                    _feedback = $"Lọ {VaccineSynthesisPuzzle.VialName(vialIndex)} đang rỗng, hãy chọn lọ có dung dịch làm lọ nguồn.";
                    RefreshChemicalUI(_chemicalTaskUI);
                    return;
                }
                _selectedSourceVial = vialIndex;
                _feedback = $"Đã chọn Lọ {VaccineSynthesisPuzzle.VialName(vialIndex)} làm nguồn. Hãy bấm vào lọ đích cần rót sang.";
                RefreshChemicalUI(_chemicalTaskUI);
                return;
            }

            if (_selectedSourceVial == vialIndex)
            {
                _selectedSourceVial = -1;
                _feedback = "Đã hủy chọn lọ nguồn.";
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

        public bool TryPickupWorldEmptyPhial(PlayerController player, int phialIndex)
        {
            EnsureOfflineInitialized();
            if (player == null || !player.HasInputAuthority) return false;
            if (EmptyPhialsLoaded || phialIndex < 0 || phialIndex > 2) return false;
            if ((EmptyPhialsWorldMask & (1 << phialIndex)) == 0) return false;

            PlayerState state = player.GetComponent<PlayerState>();
            if (state == null || !state.IsSurvivor || state.IsIncapacitated) return false;
            InventoryManager inventory = player.Inventory;
            if (inventory == null || !inventory.CanAddItem(emptyPhialItemId, 1))
            {
                Outbreak.UI.ItemToastNotificationUI.ShowNotification("Túi đầy — không nhặt thêm lọ rỗng.");
                return false;
            }

            if (!IsNetworkValid || HasStateAuthority)
                return TryPickupWorldEmptyPhialOnAuthority(player, phialIndex);
            if (player.Object == null) return false;
            RPC_RequestPickupWorldEmptyPhial(player.Object.Id, phialIndex);
            return true;
        }

        public bool TryLoadEmptyPhials(PlayerController player)
        {
            EnsureOfflineInitialized();
            if (player == null || !player.HasInputAuthority) return false;
            if (IsComplete || IsCoolingDown) return false;
            if (EmptyPhialsLoaded) return true;

            InventoryManager inventory = player.Inventory;
            if (inventory == null) return false;

            int have = inventory.CountItem(emptyPhialItemId);
            if (have < Mg4EmptyPhialItems.RequiredCount)
            {
                _feedback =
                    $"Cần {Mg4EmptyPhialItems.RequiredCount} lọ rỗng trên người (đang có {have}). " +
                    "Nhặt 3 lọ cạnh bàn rồi quay lại.";
                RefreshChemicalUI(_chemicalTaskUI);
                return false;
            }

            inventory.RequestRemoveItemById(emptyPhialItemId, Mg4EmptyPhialItems.RequiredCount);

            if (!IsNetworkValid)
            {
                ApplyLoadEmptyPhialsOnAuthority();
                RefreshWorldVialVisuals();
                RefreshChemicalUI(_chemicalTaskUI);
            }
            else if (player.Object != null)
            {
                RPC_RequestLoadEmptyPhials(player.Object.Id);
            }

            _feedback = "Đã lắp 3 lọ rỗng lên bàn. Bắt đầu đong dung dịch (Bước 1).";
            RefreshWorldVialVisuals();
            RefreshChemicalUI(_chemicalTaskUI);
            return true;
        }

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
                _feedback = $"Bạn đã có {Mg4EmptyPhialItems.NearStableDisplayName}. Mang sang máy picpod2 để gắn.";
                RefreshChemicalUI(_chemicalTaskUI);
                return true;
            }

            if (!inventory.AddItemToToolbarAndSelect(preparedVialItemId, 1))
            {
                _feedback = $"Túi/toolbar đầy — không thể lấy {Mg4EmptyPhialItems.NearStableDisplayName}. Hãy dọn chỗ rồi thử lại.";
                RefreshChemicalUI(_chemicalTaskUI);
                return false;
            }

            if (!IsNetworkValid)
            {
                ApplyExportPreparedVialOnAuthority();
                RefreshWorldVialVisuals();
                RefreshChemicalUI(_chemicalTaskUI);
            }
            else if (player.Object != null)
            {
                RPC_RequestExportPreparedVial(player.Object.Id);
            }

            _feedback = $"Đã lấy {Mg4EmptyPhialItems.NearStableDisplayName}. Mang sang máy picpod2 để gắn vào khoang.";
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

        // ── Tương thích ngược với các nút UI cũ ──────────────────────────

        public void SelectReagent(int symbol)
        {
            if (SynthesisStage == StageVialMeasuring)
                OnVialClicked(symbol);
            else if (SynthesisStage == StageThermalControl)
                PressThermalButton(symbol);
        }

        public void ClearSelection()
        {
            if (SynthesisStage == StageVialMeasuring || SynthesisStage == StageVialReadyToInsert)
                ResetVials();
            else if (SynthesisStage == StageThermalControl)
                ResetThermal();
        }

        public void SubmitMix()
        {
            if (SynthesisStage == StageVialReadyToInsert || (SynthesisStage == StageVialMeasuring && CurC == TargetC))
                ConfirmInsertVial();
        }

        public void UseRoleAction()
        {
            if (!_isOpen || _isFormulaView || _localPlayer == null) return;
            RequestClearSabotage(_localPlayer);
        }

        public void CollectMissingPage()
        {
            if (!_isOpen || !_isFormulaView || _localPlayer == null) return;
            if (_openFormulaPage != 3 || !_openFormulaCanCollect) return;
            if (!RequestCollectFormulaFragment(_localPlayer, 3)) return;
            _readThirdPage = true;
            CloseLocal();
        }

        public bool RequestCollectFormulaFragment(PlayerController player, int pageNumber)
        {
            if (player == null || !player.HasInputAuthority || pageNumber < 1 || pageNumber > 3)
                return false;
            InventoryManager inventory = player.Inventory;
            string itemId = Mg4FormulaItems.FragmentId(pageNumber);
            if (inventory == null || string.IsNullOrEmpty(itemId)) return false;
            if (inventory.HasItem(itemId) || inventory.HasItem(Mg4FormulaItems.Complete))
                return true;
            if (!inventory.CanAddItem(itemId, 1))
            {
                Outbreak.UI.ItemToastNotificationUI.ShowNotification("Túi đầy — không thể nhặt mảnh phiếu.");
                return false;
            }

            if (!IsNetworkValid || HasStateAuthority)
            {
                bool collected = TryCollectFormulaFragmentOnAuthority(player, pageNumber);
                if (!collected)
                    Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                        "Không nhặt được mảnh phiếu. Hãy kiểm tra túi và đứng gần tờ giấy.");
                return collected;
            }
            if (player.Object == null) return false;
            RPC_RequestCollectFormulaFragment(player.Object.Id, pageNumber);
            return true;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestCollectFormulaFragment(NetworkId playerId, int pageNumber, RpcInfo info = default)
        {
            if (!TryPlayer(playerId, info, out PlayerController player)) return;
            if (!TryCollectFormulaFragmentOnAuthority(player, pageNumber))
                RPC_NotifyFormulaFragmentCollectFailed(playerId);
        }

        private bool TryCollectFormulaFragmentOnAuthority(PlayerController player, int pageNumber)
        {
            if (player == null || pageNumber < 1 || pageNumber > 3) return false;
            PlayerState state = player.GetComponent<PlayerState>();
            if (state == null || state.IsIncapacitated || (!state.IsSurvivor && !state.IsDCA))
                return false;

            Transform pageTransform = null;
            if (pageNumber == 3)
            {
                if (HasCollectedMissingPage) return false;
                pageTransform = missingPage;
            }
            else
            {
                foreach (ChemicalFormulaSheet sheet in
                         UnityEngine.Object.FindObjectsByType<ChemicalFormulaSheet>(FindObjectsSortMode.None))
                {
                    if (sheet.PageNumber != pageNumber) continue;
                    pageTransform = sheet.transform;
                    break;
                }
            }
            if (pageTransform == null) return false;
            Collider pageCollider = pageTransform.GetComponent<Collider>();
            Vector3 nearest = pageCollider != null && pageCollider.enabled
                ? pageCollider.ClosestPoint(player.transform.position) : pageTransform.position;
            if (Vector3.Distance(player.transform.position, nearest) > (pageNumber == 3 ? 4f : 3.5f))
                return false;

            InventoryManager inventory = player.Inventory;
            string itemId = Mg4FormulaItems.FragmentId(pageNumber);
            if (inventory == null || inventory.HasItem(Mg4FormulaItems.Complete)) return false;
            if (inventory.HasItem(itemId)) return true;
            if (!inventory.CanAddItem(itemId, 1)) return false;
            if (!inventory.AddItemToToolbarAndSelect(itemId, 1)
                && !inventory.AddItem(itemId, 1)) return false;
            if (pageNumber == 3)
            {
                if (!IsNetworkValid) _offlineFormulaPage3Taken = true;
                else FormulaPage3Taken = true;

                var page3Task = missingPage != null
                    ? (missingPage.GetComponent<GameTaskObject>() ?? missingPage.GetComponentInParent<GameTaskObject>() ?? missingPage.GetComponentInChildren<GameTaskObject>())
                    : null;
                if (page3Task == null)
                {
                    var formulaPage = UnityEngine.Object.FindAnyObjectByType<ChemicalFormulaPage>();
                    page3Task = formulaPage != null
                        ? (formulaPage.GetComponent<GameTaskObject>() ?? formulaPage.GetComponentInParent<GameTaskObject>() ?? formulaPage.GetComponentInChildren<GameTaskObject>())
                        : null;
                }
                page3Task?.ReportComplete();
            }
            else if (pageNumber <= 2 && pageTransform != null)
            {
                var pageTask = pageTransform.GetComponent<GameTaskObject>() ?? pageTransform.GetComponentInParent<GameTaskObject>() ?? pageTransform.GetComponentInChildren<GameTaskObject>();
                pageTask?.ReportComplete();
            }

            if (IsNetworkValid)
                RPC_NotifyFormulaFragmentCollected(player.Object.Id, pageNumber);
            else
                Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                    $"Đã nhặt {Mg4FormulaItems.FragmentDisplayName(pageNumber)} vào túi.");
            if (player.HasInputAuthority)
            {
                if (pageNumber <= 2) MarkFormulaSheetCollectedLocally(pageNumber);
                else if (pageNumber == 3) MarkFormulaPageCollectedLocally();
            }
            return true;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyFormulaFragmentCollected(NetworkId playerId, int pageNumber)
        {
            if (Runner == null || !Runner.TryFindObject(playerId, out NetworkObject playerObject))
                return;
            PlayerController player = playerObject.GetComponent<PlayerController>();
            if (player == null || !player.HasInputAuthority) return;
            if (pageNumber <= 2) MarkFormulaSheetCollectedLocally(pageNumber);
            else if (pageNumber == 3) MarkFormulaPageCollectedLocally();
            Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                $"Đã nhặt {Mg4FormulaItems.FragmentDisplayName(pageNumber)} vào túi.");
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyFormulaFragmentCollectFailed(NetworkId playerId)
        {
            if (Runner == null || !Runner.TryFindObject(playerId, out NetworkObject playerObject))
                return;
            PlayerController player = playerObject.GetComponent<PlayerController>();
            if (player == null || !player.HasInputAuthority) return;
            Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                "Không nhặt được mảnh phiếu. Hãy kiểm tra túi và đứng gần tờ giấy.");
        }

        private static void MarkFormulaSheetCollectedLocally(int pageNumber)
        {
            foreach (ChemicalFormulaSheet sheet in
                     UnityEngine.Object.FindObjectsByType<ChemicalFormulaSheet>(FindObjectsSortMode.None))
            {
                if (sheet.PageNumber == pageNumber)
                    sheet.MarkCollectedLocally();
            }
        }

        private static void MarkFormulaPageCollectedLocally()
        {
            foreach (ChemicalFormulaPage page in
                     UnityEngine.Object.FindObjectsByType<ChemicalFormulaPage>(FindObjectsSortMode.None))
            {
                var taskObj = page.GetComponent<GameTaskObject>() ?? page.GetComponentInParent<GameTaskObject>() ?? page.GetComponentInChildren<GameTaskObject>();
                taskObj?.ReportComplete();
            }
        }

        /// <summary>Called after inventory combine succeeds — unlocks thermal for the match.</summary>
        public void UnlockFormulaThermalFromAssemble()
        {
            if (!IsNetworkValid)
            {
                _offlineCollectedMissingPage = true;
                HasMissingPage = true;
                FormulaPage3Taken = true;
                _offlineFormulaPage3Taken = true;
                return;
            }

            if (HasStateAuthority)
            {
                HasMissingPage = true;
                FormulaPage3Taken = true;
            }
            else if (_localPlayer != null && _localPlayer.Object != null)
            {
                RPC_RequestUnlockFormulaThermal(_localPlayer.Object.Id);
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestUnlockFormulaThermal(NetworkId playerId, RpcInfo info = default)
        {
            if (!TryPlayer(playerId, info, out PlayerController player)) return;
            InventoryManager inv = player.Inventory;
            if (inv == null || !inv.HasItem(Mg4FormulaItems.Complete)) return;
            HasMissingPage = true;
            FormulaPage3Taken = true;
        }

        private bool PlayerHasFormulaAccess(PlayerController player)
        {
            if (HasMissingPage) return true;
            InventoryManager inv = player != null ? player.Inventory : null;
            return inv != null && inv.HasItem(Mg4FormulaItems.Complete);
        }

        public void MarkPageRead(int number)
        {
            if (number == 1) _readFirstPage = true;
            if (number == 2) _readSecondPage = true;
            if (number == 3) _readThirdPage = true;
        }

        // ── Gửi yêu cầu qua mạng (Hỗ trợ cả Fusion & Offline) ────────────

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
                _feedback = "Đã đặt lại 3 lọ về trạng thái ban đầu.";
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

        public void RequestMissingPage(PlayerController player)
        {
            // Chỉ đánh dấu đã lấy mảnh 3 khỏi map — chưa mở khóa nhiệt (cần KẾT HỢP trong túi).
            if (!IsNetworkValid)
            {
                _offlineFormulaPage3Taken = true;
                FormulaPage3Taken = true;
                return;
            }
            if (player == null || player.Object == null) return;
            RPC_RequestMissingPage(player.Object.Id);
        }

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

        // ── RPC & Xử lý trên Host (StateAuthority) ────────────────────────

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestMissingPage(NetworkId playerId, RpcInfo info = default)
        {
            if (FormulaPage3Taken || !TryPlayer(playerId, info, out PlayerController player)) return;
            if (missingPage != null && Vector3.Distance(player.transform.position, missingPage.position) > 4.5f) return;
            FormulaPage3Taken = true;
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
                    $"Chính xác! Lọ C đã có đúng {TargetC} ml. Hãy bấm [LẤY {Mg4EmptyPhialItems.NearStableDisplayName.ToUpperInvariant()}].";
                return;
            }

            if (PoursUsed >= MaxPours)
            {
                // Hết lượt rót -> về ban đầu theo đúng luật MG4
                CurA = CapA;
                CurB = 0;
                CurC = 0;
                PoursUsed = 0;
                _feedback = "Đã hết lượt rót giới hạn! Dung dịch được trả về Lọ A để đong lại.";
            }
            else
            {
                _feedback = $"Đã rót {poured} ml từ Lọ {VaccineSynthesisPuzzle.VialName(sourceIndex)} sang Lọ {VaccineSynthesisPuzzle.VialName(targetIndex)}.";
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
        private void RPC_RequestPickupWorldEmptyPhial(NetworkId playerId, int phialIndex, RpcInfo info = default)
        {
            if (!TryPlayer(playerId, info, out PlayerController player)) return;
            TryPickupWorldEmptyPhialOnAuthority(player, phialIndex);
        }

        private bool TryPickupWorldEmptyPhialOnAuthority(PlayerController player, int phialIndex)
        {
            if (player == null || EmptyPhialsLoaded || phialIndex < 0 || phialIndex > 2)
                return false;
            if ((EmptyPhialsWorldMask & (1 << phialIndex)) == 0) return false;
            PlayerState state = player.GetComponent<PlayerState>();
            if (state == null || !state.IsSurvivor || state.IsIncapacitated) return false;
            Transform phial = phialIndex == 0 ? worldEmptyPhialA
                : phialIndex == 1 ? worldEmptyPhialB : worldEmptyPhialC;
            if (phial == null || Vector3.Distance(player.transform.position, phial.position) > 3.5f)
                return false;

            InventoryManager inventory = player.Inventory;
            if (inventory == null || !inventory.CanAddItem(emptyPhialItemId, 1))
                return false;
            if (!inventory.AddItemToToolbarAndSelect(emptyPhialItemId, 1)
                && !inventory.AddItem(emptyPhialItemId, 1))
                return false;

            ApplyPickupWorldEmptyPhialOnAuthority(phialIndex);
            int confirmedCount = inventory.CountItem(emptyPhialItemId);
            if (IsNetworkValid)
                RPC_NotifyEmptyPhialPickup(player.Object.Id, confirmedCount);
            else
                Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                    $"Đã nhặt {Mg4EmptyPhialItems.EmptyPhialDisplayName} " +
                    $"({confirmedCount}/{Mg4EmptyPhialItems.RequiredCount}).");
            return true;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyEmptyPhialPickup(NetworkId playerId, int confirmedCount)
        {
            if (Runner == null || !Runner.TryFindObject(playerId, out NetworkObject playerObject))
                return;
            PlayerController player = playerObject.GetComponent<PlayerController>();
            if (player == null || !player.HasInputAuthority) return;
            Outbreak.UI.ItemToastNotificationUI.ShowNotification(
                $"Đã nhặt {Mg4EmptyPhialItems.EmptyPhialDisplayName} " +
                $"({confirmedCount}/{Mg4EmptyPhialItems.RequiredCount}).");
        }

        private void ApplyPickupWorldEmptyPhialOnAuthority(int phialIndex)
        {
            if (EmptyPhialsLoaded || phialIndex < 0 || phialIndex > 2) return;
            EmptyPhialsWorldMask &= ~(1 << phialIndex);
            RefreshWorldVialVisuals();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestLoadEmptyPhials(NetworkId playerId, RpcInfo info = default)
        {
            if (IsComplete || IsCoolingDown || EmptyPhialsLoaded) return;
            if (!TrySurvivorAtStation(playerId, info, out _)) return;
            ApplyLoadEmptyPhialsOnAuthority();
        }

        private void ApplyLoadEmptyPhialsOnAuthority()
        {
            if (EmptyPhialsLoaded) return;
            EmptyPhialsLoaded = true;
            EmptyPhialsWorldMask = 0;
            SynthesisStage = StageVialMeasuring;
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
                $"Đã gắn {Mg4EmptyPhialItems.NearStableDisplayName} vào picpod2! " +
                "Điều nhiệt 3 khoang về đúng 50 (cần bản chính thức).";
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
            _feedback = "Đạt 50/50/50 — mẫu đang ổn định, chuẩn bị xuất Ống Vaccine Gốc…";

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
            _feedback = "Đạt 50/50/50 — mẫu đang ổn định, chuẩn bị xuất Ống Vaccine Gốc…";
            RefreshChemicalUI(_chemicalTaskUI);
        }

        private void FinishVaccineSynthesisOnAuthority(PlayerController player)
        {
            CompleteVaccineSynthesis(player);
            _feedback = "Hoàn thành! Ống Vaccine Gốc đã vào tay — mang đi cứu Survivor.";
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
            _feedback = "Hoàn thành! Ống Vaccine Gốc đã vào tay — mang đi cứu Survivor.";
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

        private bool TrySurvivorAtStation(NetworkId id, RpcInfo info, out PlayerController player)
            => TrySurvivorNearLabOrPod(id, info, out player);

        private bool TrySurvivorNearLabOrPod(NetworkId id, RpcInfo info, out PlayerController player)
        {
            if (!TryPlayer(id, info, out player) || !InStationRange(player)) return false;
            if (_task != null && !_task.IsTaskActive) return false;
            PlayerState state = player.GetComponent<PlayerState>();
            return state != null && state.IsSurvivor;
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

        private Vector3 GetStationTop()
        {
            Transform table = transform.Find("Lab table");
            if (table == null) return transform.position + Vector3.up * 1.5f;
            Renderer[] renderers = table.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return transform.position + Vector3.up * 1.5f;
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_Explosion()
        {
            var burst = new GameObject("NV8_ChemicalBurst");
            burst.transform.position = GetStationTop() + Vector3.up * 0.2f;
            ParticleSystem ps = burst.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.7f;
            main.startLifetime = 0.8f;
            main.startSpeed = 2.5f;
            main.startSize = 0.22f;
            main.startColor = new Color(0.3f, 1f, 0.55f, 0.8f);
            main.loop = false;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });
            ps.Play();
            Destroy(burst, 2f);
        }

        private void Update()
        {
            if (!_isOpen) return;

            // Offline: hết thời gian ổn định nhiệt → trao vaccine.
            if (!IsNetworkValid && _offlineThermalSettling && Time.time >= _offlineThermalSettleEnd)
            {
                _offlineThermalSettling = false;
                FinishVaccineSynthesisOnAuthority(_localPlayer);
            }

            if (_pendingCloseUiAt > 0f)
            {
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    _pendingCloseUiAt = -1f;
                    CloseLocal();
                    return;
                }
                if (Time.time >= _pendingCloseUiAt)
                {
                    _pendingCloseUiAt = -1f;
                    CloseLocal();
                }
                RefreshChemicalUI(_chemicalTaskUI);
                return;
            }

            PlayerState state = _localPlayer != null ? _localPlayer.GetComponent<PlayerState>() : null;

            // Luật MG4: Bị Infected cắn khi đang đong -> lọ C vỡ, lấy lọ khác ở giá
            if (!_isFormulaView && SynthesisStage == StageVialMeasuring && state != null)
            {
                if (state.IsIncapacitated || state.DamagePercentage > _playerDamageAtOpen + 0.5f)
                {
                    _playerDamageAtOpen = state.DamagePercentage;
                    if (IsNetworkValid && _localPlayer != null && _localPlayer.Object != null)
                        RPC_RequestBreakVialOnBite(_localPlayer.Object.Id);
                    else
                        ApplyResetVialsOnAuthority();

                    Outbreak.UI.ItemToastNotificationUI.ShowNotification("Bị tấn công khi đang đong! Lọ C bị vỡ — đã lấy lọ mới trên giá.");
                    CloseLocal();
                    return;
                }
            }

            // Đang ổn định mẫu: giữ UI mở, chỉ thoát bằng Esc / quá xa.
            if (IsThermalSettling)
            {
                if (_localPlayer == null || state == null || state.IsIncapacitated
                    || GetUiInteractionDistance(_localPlayer) > interactionDistance + 1.25f
                    || (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame))
                    CloseLocal();
                else
                    RefreshChemicalUI(_chemicalTaskUI);
                return;
            }

            if (_localPlayer == null || state == null || state.IsIncapacitated || IsComplete
                || GetUiInteractionDistance(_localPlayer) > interactionDistance + 1.25f
                || (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame))
            {
                CloseLocal();
            }
        }

        public override void Render()
        {
            RefreshWorldVialVisuals();
            if (!_isOpen) return;

            if (AttemptsUsed > _lastSeenAttempts)
            {
                _feedback = AttemptsUsed >= 3
                    ? "⚠ Quá nhiệt phát nổ! Survivor bị thương. Thiết bị cần ổn định trước khi thử lại."
                    : $"⚠ Điều nhiệt vượt ngưỡng [0..80]! Hỏng mẫu, còn {3 - AttemptsUsed} lần thử.";
            }
            _lastSeenAttempts = AttemptsUsed;

            if (SpareVialsLeft != _lastSeenSpareVials)
            {
                _lastSeenSpareVials = SpareVialsLeft;
                _feedback = $"Lọ C bị vỡ! Đã lấy lọ mới từ giá (còn {SpareVialsLeft} lọ).";
            }

            if (SynthesisStage != _lastSeenStage)
            {
                _lastSeenStage = SynthesisStage;
                _selectedSourceVial = -1;
            }

            if (_isFormulaView)
                RenderFormulaPageToUI();
            else
                RefreshChemicalUI(_chemicalTaskUI);
        }

        public void CloseLocal()
        {
            if (!_isOpen) return;
            _localPlayer?.GetComponent<OUTBREAK.Game.PlayerState>()?.SetRepairingMachine(false);
            _isOpen = false;
            _isFormulaView = false;
            _selectedSourceVial = -1;
            if (_localCamera != null) _localCamera.enabled = _previousCameraEnabled;
            if (_localDetector != null) _localDetector.enabled = _previousDetectorEnabled;
            Cursor.lockState = _previousCursorLockState;
            Cursor.visible = _previousCursorVisible;
            _localPlayer = null;
            if (_chemicalTaskUI != null) _chemicalTaskUI.gameObject.SetActive(false);
        }

        private void OnDisable() => CloseLocal();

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
