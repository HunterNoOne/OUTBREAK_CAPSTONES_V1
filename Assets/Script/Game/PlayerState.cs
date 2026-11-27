// ═══════════════════════════════════════════════════════════════════════════
// PlayerState.cs — Networked variables, Events, Helpers, Lifecycle
// ═══════════════════════════════════════════════════════════════════════════
using Fusion;
using UnityEngine;
using System;
using OUTBREAK.Core;
using Outbreak.Inventory;

namespace OUTBREAK.Game
{
    public partial class PlayerState : NetworkBehaviour
    {
        // ── Networked Variables ──────────────────────────────────────────
        [Networked] public float        DamagePercentage  { get; set; }
        [Networked] public DiseaseType  CurrentDisease    { get; set; }
        [Networked] public NetworkBool  IsIncapacitated   { get; set; }
        [Networked] public float        IncapacitationTimer { get; set; }
        [Networked] public float        InfectedHealth      { get; private set; }

        /// <summary>
        /// Thanh đo Kích động (0-100), tự tăng khi DamagePercentage vượt <see cref="staminaStressThreshold2"/>
        /// và tự giảm khi tụt xuống dưới — KHÔNG thay thế CurrentDisease, chỉ là hiệu ứng phụ trực quan
        /// cho biết người chơi đang trong tình trạng nguy kịch bao lâu. Xem PlayerState.Combat.cs.
        /// </summary>
        [Networked] public float FrenzyMeter { get; set; }

        /// <summary>
        /// Role hiện tại trong trận — nguồn dữ liệu duy nhất (networked).
        /// Thay đổi khi Survivor bị biến thành Infected.
        /// Lắng nghe thay đổi qua event <see cref="OnRoleChanged"/>.
        /// </summary>
        [Networked] public PlayerRole CurrentRole { get; set; }

        [Networked] public NetworkString<_64> PlayerUid { get; private set; }
        [Networked] public NetworkString<_32> PlayerUsername { get; private set; }

        [Networked] private float NetworkStamina { get; set; }
        [Networked] private MovementState NetworkMovementState { get; set; }
        [Networked] private NetworkBool NetworkExhausted { get; set; }
        private PlayerStamina _stamina;
        [Networked] public NetworkBool IsGrounded { get; private set; }
        public void ReportGroundContact(bool grounded) { if (HasStateAuthority) IsGrounded = grounded; }
        public bool IsSlowWalking => _stamina != null ? _stamina.State == MovementState.SlowWalking : NetworkMovementState == MovementState.SlowWalking;

        /// <summary>
        /// Danh sách toàn bộ PlayerState đang active trong scene (Zero-GC registry cho AI/Radar/HUD).
        /// </summary>
        public static readonly System.Collections.Generic.List<PlayerState> AllPlayers = new System.Collections.Generic.List<PlayerState>();

        private void OnEnable()
        {
            if (!AllPlayers.Contains(this))
                AllPlayers.Add(this);
        }

        private void OnDisable()
        {
            AllPlayers.Remove(this);
        }

        public static PlayerState FindLocalPlayer(NetworkRunner runner = null)
        {
            for (int i = 0; i < AllPlayers.Count; i++)
            {
                var player = AllPlayers[i];
                if (player != null && player.Object != null && player.Object.IsValid && player.HasInputAuthority
                    && (runner == null || player.Runner == runner))
                    return player;
            }
            return null;
        }

        public void PublishStamina()
        {
            if (!HasStateAuthority || _stamina == null) return;
            NetworkStamina = _stamina.CurrentStamina;
            NetworkMovementState = _stamina.State;
            NetworkExhausted = _stamina.IsExhausted;
        }

        // ── Events (kích hoạt trên local client, dùng cho HUD/UI) ───────
        public Action<float, DiseaseType> OnStatusUpdated;
        public Action<bool>               OnIncapacitatedChanged;
        public Action<PlayerRole>         OnRoleChanged;

        /// <summary>Bắn 1 lần khi IncapacitationTimer tụt xuống dưới <see cref="conversionWarningTime"/> — HUD có thể lắng nghe để cảnh báo "sắp biến đổi".</summary>
        public Action OnConversionWarning;

        /// <summary>
        /// Bắn khi tầng bệnh (Status Tier) hiện tại thay đổi — dùng cho HUD cập nhật icon/tên/VFX.
        /// tierIndex = -1 nghĩa là không mắc bệnh / chưa đạt tầng nào.
        /// </summary>
        public Action<DiseaseType, int, StatusTier> OnTierChanged;

        /// <summary>Bắn khi FrenzyMeter thay đổi — HUD dùng để cập nhật thanh Kích động.</summary>
        public Action<float> OnFrenzyMeterChanged;
        public Action<TemporaryStatusEffect> OnTemporaryStatusesChanged;
        /// <summary>Bắn sau khi Spawned() hoàn tất để UI có thể đọc snapshot ban đầu an toàn.</summary>
        public Action OnNetworkReady;

        // ── Helpers ──────────────────────────────────────────────────────
        // Phải kiểm tra _isNetworkReady trước — Fusion ném InvalidOperationException
        // nếu đọc [Networked] CurrentRole trước khi Spawned() chạy.
        public bool IsInfected => _isNetworkReady && CurrentRole == PlayerRole.Infected;
        public bool IsSurvivor => _isNetworkReady && CurrentRole == PlayerRole.Survivor;
        public bool IsDCA      => _isNetworkReady && CurrentRole == PlayerRole.DCA;
        public float InfectedMaxHealth => infectedMaxHealth;
        public float InfectedNormalizedHealth => infectedMaxHealth > 0f
            ? Mathf.Clamp01(InfectedHealth / infectedMaxHealth)
            : 0f;

        // ── Config ───────────────────────────────────────────────────────
        [SerializeField] private float maxIncapacitationTime = 30f;
        [SerializeField] private float baseResistance        = 100f;
        [Header("Infected Health")]
        [SerializeField, Min(1f)] private float infectedMaxHealth = 100f;
        [SerializeField, Min(0.1f)] private float infectedRecoveryDelay = 6f;
        [Tooltip("Còn bao nhiêu giây trước khi biến đổi thì bắn cảnh báo OnConversionWarning.")]
        [SerializeField] private float conversionWarningTime = 5f;

        [Tooltip("Bảng cấu hình hệ thống status build-up phân tầng (Assets → Create → OUTBREAK → Disease Tier Profile). " +
                 "Nếu để trống, hệ thống fallback về hành vi cũ (không phân tầng).")]
        [SerializeField] private DiseaseTierProfile tierProfile;

        // ── Global Stamina Stress (theo TỔNG DamagePercentage, bất kể đang mắc bệnh gì) ──────
        [Header("Thể lực theo % tổn thương (áp dụng bất kể đang mắc bệnh gì)")]
        [Tooltip("Từ ngưỡng này (%): vẫn chạy Sprint được, nhưng hao thể lực nhanh hơn + hồi chậm hơn.")]
        [SerializeField] private float staminaStressThreshold1 = 50f;
        [SerializeField] private float staminaDrainMultiplierStage1 = 1.5f;
        [SerializeField] private float staminaRegenMultiplierStage1 = 0.6f;

        [Tooltip("Từ ngưỡng này (%): Sprint tuột thể lực rất nhanh + hồi rất chậm, kèm FrenzyMeter tăng dần.")]
        [SerializeField] private float staminaStressThreshold2 = 75f;
        [SerializeField] private float staminaDrainMultiplierStage2 = 3f;
        [SerializeField] private float staminaRegenMultiplierStage2 = 0.3f;

        [Header("Frenzy Meter (kích động dần khi ở ngưỡng nguy kịch)")]
        [Tooltip("Tốc độ tăng FrenzyMeter (%/s) khi DamagePercentage >= staminaStressThreshold2.")]
        [SerializeField] private float frenzyGainPerSecond = 6f;
        [Tooltip("Tốc độ giảm FrenzyMeter (%/s) khi DamagePercentage tụt xuống dưới staminaStressThreshold2.")]
        [SerializeField] private float frenzyDecayPerSecond = 10f;

        // ── References (internal, shared across partial files) ───────────
        private ChangeDetector _changeDetector;
        // Object có thể đã được tạo nhưng Fusion chưa gọi Spawned() cho component này.
        // Không được đọc bất kỳ [Networked] property nào trong khoảng thời gian đó.
        private bool _isNetworkReady;
        public bool IsNetworkReady => _isNetworkReady;
        internal PlayerStats   _stats;  // internal = accessible to other partial files
        private bool _hasFiredConversionWarning; // dùng trong PlayerState.Combat.cs
        private int  _lastAppliedTierIndex = -1;  // Tier đã áp modifier lần gần nhất (HasStateAuthority side) — dùng trong PlayerState.Combat.cs
        private DiseaseType _lastRenderedTierDisease = DiseaseType.None;
        private DiseaseType _lastAppliedTierDisease = DiseaseType.None;
        private int _lastPresentedHit = -1;
        private int  _lastRenderedTierIndex = -1; // Tier đã bắn OnTierChanged lần gần nhất (mọi client) — dùng trong Render()

        // ── Lifecycle ────────────────────────────────────────────────────
        public override void Spawned()
        {
            _isNetworkReady = true;
            _changeDetector = GetChangeDetector(ChangeDetector.Source.SimulationState);
            _stats          = GetComponent<PlayerStats>();
            _stamina        = GetComponent<PlayerStamina>();

            if (HasStateAuthority)
            {
                CurrentRole = PlayerRoleRegistry.GetRole(Object.InputAuthority);
                NoteMatchStart();
                if (IsInfected)
                {
                    InfectedHealth = infectedMaxHealth;
                    BeginOriginalInfected();
                }

                InventoryManager inventory = GetComponent<InventoryManager>();
                if (inventory != null)
                {
                    inventory.GrantStartingItems(CurrentRole);
                }
                else
                {
                    Debug.LogError($"[PlayerState] Không tìm thấy InventoryManager để cấp vật phẩm khởi đầu cho {Object.InputAuthority}.", this);
                }
                PublishStamina();
                Debug.Log($"[PlayerState] {Object.InputAuthority} spawned as {CurrentRole}");
            }

            if (IsRepairingMachine)
                SurvivorRepairXRayOutline.SetShown(gameObject, true);

            if (HasInputAuthority)
                RPC_RegisterIdentity(GameSession.CurrentUser?.uid ?? string.Empty, PlayerProfileManager.GetNickname() ?? string.Empty);

            OnNetworkReady?.Invoke();
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RegisterIdentity(string uid, string username)
        {
            uid = Truncate(uid, 62);
            username = Truncate(username, 30);
            PlayerUid = uid;
            PlayerUsername = username;
            Outbreak.Game.MatchStatsTracker.Instance?.SyncPlayerIdentity(Object.InputAuthority, uid, username);
        }

        private static string Truncate(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value.Length <= maxLength ? value : value.Substring(0, maxLength);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _isNetworkReady = false;
            SurvivorRepairXRayOutline.SetShown(gameObject, false);
        }

        public override void Render()
        {
            if (!HasStateAuthority && _stamina != null)
                _stamina.ApplySnapshot(NetworkStamina, NetworkMovementState, NetworkExhausted);

            foreach (var change in _changeDetector.DetectChanges(this))
            {
                switch (change)
                {
                    case nameof(DamagePercentage):
                    case nameof(CurrentDisease):
                        OnStatusUpdated?.Invoke(DamagePercentage, CurrentDisease);
                        break;
                    case nameof(IsIncapacitated):
                        OnIncapacitatedChanged?.Invoke(IsIncapacitated);
                        break;
                    case nameof(CurrentRole):
                        OnRoleChanged?.Invoke(CurrentRole);
                        break;
                    case nameof(FrenzyMeter):
                        OnFrenzyMeterChanged?.Invoke(FrenzyMeter);
                        break;
                    case nameof(TemporaryStatuses):
                        OnTemporaryStatusesChanged?.Invoke(TemporaryStatuses);
                        break;
                    case nameof(IsRepairingMachine):
                        SurvivorRepairXRayOutline.SetShown(gameObject, IsRepairingMachine);
                        OnRepairingMachineStateChanged?.Invoke(IsRepairingMachine);
                        break;
                }
            }

            // Kiểm tra Tier mỗi Render (rẻ: chỉ 1 lần lookup trong asset) — chạy trên MỌI client
            // (không chỉ StateAuthority) để HUD/VFX local luôn khớp đúng tầng bệnh hiện tại.
            if (_lastPresentedHit >= 0 && _lastPresentedHit != StatusHitSequence)
            {
                StatusTier hitTier = GetCurrentTierData(out _);
                if (LastStatusHit == TemporaryStatusEffect.None && hitTier.vfxPrefab != null)
                {
                    GameObject effect = Instantiate(hitTier.vfxPrefab, transform.position + Vector3.up, Quaternion.identity);
                    Destroy(effect, 2f);
                }
                else InfectedAbilityVisuals.CreatePulse(transform.position + Vector3.up * 0.8f,
                    StatusEffectCatalog.Accent(LastStatusHit), 0.45f, 0.9f);
            }
            _lastPresentedHit = StatusHitSequence;
            StatusTier renderedTier = GetCurrentTierData(out int renderedTierIndex);
            if (renderedTierIndex != _lastRenderedTierIndex || CurrentDisease != _lastRenderedTierDisease)
            {
                _lastRenderedTierIndex = renderedTierIndex;
                _lastRenderedTierDisease = CurrentDisease;
                OnTierChanged?.Invoke(CurrentDisease, renderedTierIndex, renderedTier);
            }
        }

        // ── Status Tier Helpers (dùng chung cho PlayerState.Combat.cs, PlayerController, HUD...) ──

        /// <summary>
        /// Tầng bệnh hiện tại dựa theo số lần áp dụng riêng của CurrentDisease, tra từ <see cref="tierProfile"/>.
        /// tierIndex = -1 nếu không mắc bệnh hoặc chưa gán tierProfile.
        /// </summary>
        public StatusTier GetCurrentTierData(out int tierIndex)
        {
            if (tierProfile == null)
            {
                tierIndex = -1;
                return StatusTier.Neutral;
            }

            return tierProfile.GetTierForLevel(CurrentDisease, GetDiseaseLevel(CurrentDisease), out tierIndex);
        }

        /// <summary>Đã gán DiseaseTierProfile chưa — HUD dùng để quyết định dùng icon Tier thật hay fallback logic % cũ.</summary>
        public bool HasTierProfile => tierProfile != null;

        public bool CurrentTierBlocksSprint => GetCurrentTierData(out _).blocksSprint;
        public bool CurrentTierBlocksJump => GetCurrentTierData(out _).blocksJump;
        public bool CurrentTierBlocksCrawlWhenIncapacitated => GetCurrentTierData(out _).blocksCrawlWhenIncapacitated;

        // ── Global Stamina Stress Helper ──────────────────────────────────
        /// <summary>
        /// Hệ số hao/hồi thể lực dựa theo TỔNG DamagePercentage (không quan tâm đang mắc bệnh gì) —
        /// dùng để truyền vào PlayerStamina.UpdateStamina() ở PlayerController.
        /// </summary>
        public void GetStaminaMultipliers(out float drainMultiplier, out float regenMultiplier)
        {
            if (DamagePercentage >= staminaStressThreshold2)
            {
                drainMultiplier = staminaDrainMultiplierStage2;
                regenMultiplier = staminaRegenMultiplierStage2;
            }
            else if (DamagePercentage >= staminaStressThreshold1)
            {
                drainMultiplier = staminaDrainMultiplierStage1;
                regenMultiplier = staminaRegenMultiplierStage1;
            }
            else
            {
                drainMultiplier = 1f;
                regenMultiplier = 1f;
            }

            if (HasTemporaryStatus(TemporaryStatusEffect.Fever))
            {
                int fever = Mathf.Clamp(GetTemporaryLevel(TemporaryStatusEffect.Fever), 1, 4);
                regenMultiplier *= fever switch { 1 => 0.90f, 2 => 0.80f, 3 => 0.70f, _ => 0.60f };
                drainMultiplier *= fever switch { 1 => 1f, 2 => 1.10f, 3 => 1.15f, _ => 1.25f };
            }

            if (InfectionLevel >= 2)
                regenMultiplier *= InfectionLevel switch { 2 => 0.95f, 3 => 0.85f, _ => 0.80f };

            regenMultiplier = Mathf.Max(0.50f, regenMultiplier);
            drainMultiplier = Mathf.Min(1.35f, drainMultiplier);

            // --- TÍCH HỢP HỆ THỐNG MỚI (ADRENALINE) ---
            var statusManager = GetComponent<PlayerStatusManager>();
            if (statusManager != null && statusManager.HasStatusId("adrenaline"))
            {
                drainMultiplier *= 0.1f; // Giảm tiêu hao 90%
                regenMultiplier *= 3.0f; // Tăng tốc độ hồi 300%
            }

            InfectedAbilityController outbreak = GetComponent<InfectedAbilityController>();
            if (outbreak != null && outbreak.IsOutbreakActive)
                drainMultiplier = 0f;
        }

        /// <summary>Ngưỡng % để kích hoạt FrenzyMeter tăng dần — dùng lại trong PlayerState.Combat.cs.</summary>
        internal float StaminaStressThreshold2 => staminaStressThreshold2;
        internal float FrenzyGainPerSecond => frenzyGainPerSecond;
        internal float FrenzyDecayPerSecond => frenzyDecayPerSecond;
    }
}
