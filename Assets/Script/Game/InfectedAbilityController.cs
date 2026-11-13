using System;
using System.Collections.Generic;
using Fusion;
using OUTBREAK.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OUTBREAK.Game
{
#pragma warning disable CS0414
    public enum InfectedAbilitySelection : byte
    {
        None = 0,
        FeverShot = 1,
        ParalysisStrike = 3
    }

    public sealed partial class InfectedAbilityController : NetworkBehaviour
    {
        private const string OutbreakMoveId = "Infected_Outbreak_Move";
        private const string OutbreakAttackSpeedId = "Infected_Outbreak_AttackSpeed";
        private const string OutbreakDamageId = "Infected_Outbreak_Damage";
        private const string OutbreakKnockbackId = "Infected_Outbreak_Knockback";
        private const string OutbreakSlowResistId = "Infected_Outbreak_SlowResist";

        [Header("Predator Scent")]
        [SerializeField, Min(1f)] private float scentScanInterval = 12f;
        [SerializeField, Min(1f)] private float scentRadius = 35f;
        [SerializeField, Min(0.1f)] private float scentRevealDuration = 3f;
        [SerializeField, Min(0.1f)] private float scentTrackDuration = 8f;
#pragma warning disable CS0414
        [SerializeField, Min(0.1f)] private float trailSampleInterval = 0.08f;
#pragma warning restore CS0414
        [SerializeField, Min(0.1f)] private float trailMarkerLifetime = 8f;

        [Header("Temporary HUD Icons")]
        [SerializeField] private Sprite feverIcon;
        [SerializeField] private Sprite respiratoryBurstIcon;
        [SerializeField] private Sprite exhaustionLungeIcon;
        [SerializeField] private Sprite incubationIcon;
        [SerializeField] private Sprite paralysisIcon;
        [SerializeField] private Sprite outbreakIcon;

        [Header("Fever Shot - Key 1, then Left Click")]
        [SerializeField, Min(0f)] private float feverDamage = 10f;
#pragma warning disable CS0414
        [SerializeField, Min(0.1f)] private float feverDuration = 6f;
#pragma warning restore CS0414
        [SerializeField, Min(0.1f)] private float feverCooldown = 7f;
        [SerializeField, Min(1f)] private float feverProjectileSpeed = 22f;
        [SerializeField, Min(1f)] private float feverProjectileRange = 28f;
        [SerializeField, Min(0.01f)] private float feverProjectileRadius = 0.25f;
        [SerializeField, Min(0.01f)] private float feverReleaseDelay = 0.75f;

        [Header("Incubation Zone - Passive")]
        [SerializeField, Min(1f)] private float incubationInterval = 20f;
        [SerializeField, Min(0.5f)] private float incubationZoneDuration = 10f;
        [SerializeField, Min(0.5f)] private float incubationZoneRadius = 3f;
        [SerializeField, Min(0.1f)] private float incubationContactTime = 1f;
        [SerializeField, Min(0.1f)] private float incubationDuration = 3f;
        [SerializeField, Min(0.1f)] private float exhaustionDuration = 8f;

        [Header("Paralysis Strike - Key 3, then Left Click")]
        [SerializeField, Min(0f)] private float paralysisBonusDamage = 5f;
        [SerializeField, Min(0.1f)] private float paralysisDuration = 3f;
        [SerializeField, Min(0.1f)] private float paralysisCooldown = 12f;

        [Header("Outbreak - Key 4")]
        [SerializeField, Min(0.1f)] private float outbreakWindupSeconds = 2.1f;
        [SerializeField, Min(0.1f)] private float outbreakDuration = 8f;
        [SerializeField, Min(0.1f)] private float outbreakCooldown = 45f;
        [SerializeField, Range(0f, 1f)] private float outbreakMoveBonus = 0.25f;
        [SerializeField, Range(0f, 1f)] private float outbreakAttackCooldownReduction = 0.15f;
        [SerializeField, Range(0f, 1f)] private float outbreakDamageBonus = 0.15f;
        [SerializeField] private InfectedAbilityHUD abilityHudPrefab;
        [SerializeField] private InfectedEvolutionHUD evolutionHudPrefab;
        [SerializeField] private InfectedSkillPickHUD skillPickHudPrefab;
        private InfectedEvolutionHUD _evolutionHud;
        private InfectedSkillPickHUD _skillPickHud;
        private float _baseFeverDamage = -1f;
        private float _baseFeverCooldown;
        private byte _appliedFeverForm = 255;
        private float _baseIncubationInterval;
        private float _baseIncubationRadius;
        private float _baseParalysisDuration;
        private float _baseOutbreakDuration;
        private float _baseOutbreakDamage;
        private float _slowResistApplied = -1f;

        public void ApplyLoadout(PlayerState state)
        {
            if (state == null)
                return;
            CacheLoadoutBases();
            feverDamage = 0f;
            feverCooldown = 12f;
            paralysisCooldown = 16f;
            paralysisBonusDamage = 6f;
            outbreakDuration = 10f;
            outbreakCooldown = 45f;
            outbreakMoveBonus = 0.15f;
            outbreakAttackCooldownReduction = 0.13f;
            outbreakDamageBonus = 0f;
            scentRadius = 35f;
            trailMarkerLifetime = 8f;
            trailSampleInterval = 0.6f;
        }
        private void ApplyFeverBranchNumbers(byte form)
        {
            _appliedFeverForm = form;
            if (form == 1)
            {
                feverDamage = 5f;
                feverCooldown = 15f;
                feverReleaseDelay = 0.8f;
            }
            else if (form == 2)
            {
                feverDamage = 12f;
                feverCooldown = 16f;
                feverReleaseDelay = 0.35f;
            }
            else
            {
                feverDamage = 0f;
                feverCooldown = 12f;
                feverReleaseDelay = 0.75f;
            }
        }


        private static byte BranchOf(PlayerState state, InfectedSkillId skill)
        {
            if (state.PrimarySkill == skill)
                return state.PrimaryBranch;
            if (state.SecondarySkill == skill)
                return state.SecondaryBranch;
            return 0;
        }

        private void CacheLoadoutBases()
        {
            if (_baseFeverDamage >= 0f)
                return;
            _baseFeverDamage = feverDamage;
            _baseFeverCooldown = feverCooldown;
            _baseIncubationInterval = incubationInterval;
            _baseIncubationRadius = incubationZoneRadius;
            _baseParalysisDuration = paralysisDuration;
            _baseOutbreakDuration = outbreakDuration;
            _baseOutbreakDamage = outbreakDamageBonus;
        }

        public void SetScentRadius(float radius)
        {
            scentRadius = Mathf.Max(1f, radius);
        }

        [Networked] public InfectedAbilitySelection SelectedAbility { get; private set; }
        [Networked] public PlayerRef TrackedTarget { get; private set; }
        [Networked] private TickTimer ScentCooldownTimer { get; set; }
        [Networked] private TickTimer ScentRevealTimer { get; set; }
        [Networked] private TickTimer TrackTimer { get; set; }
        [Networked] private TickTimer FeverCooldownTimer { get; set; }
        [Networked] private TickTimer FeverCastTimer { get; set; }
        [Networked] private NetworkBool FeverCasting { get; set; }
        [Networked] private NetworkBool FeverAttackHeld { get; set; }
        [Networked] private float FeverCastYaw { get; set; }
        [Networked] private float FeverCastPitch { get; set; }
        [Networked] private TickTimer IncubationTimer { get; set; }
        [Networked] private TickTimer ParalysisCooldownTimer { get; set; }
        [Networked] private TickTimer OutbreakCooldownTimer { get; set; }
        [Networked] private TickTimer OutbreakWindupTimer { get; set; }
        [Networked] private TickTimer OutbreakDurationTimer { get; set; }
        [Networked] private NetworkBool FeverFlying { get; set; }
        [Networked] private Vector3 FeverPosition { get; set; }
        [Networked] private Vector3 FeverDirection { get; set; }
        [Networked] private float FeverDistanceLeft { get; set; }
        private GameObject _feverVisual;
        private GameObject _outbreakVisual;
        private readonly List<GameObject> _localTrails = new();
        private readonly RaycastHit[] _projectileHits = new RaycastHit[64];
        private readonly Collider[] _projectileOverlaps = new Collider[32];

        private PlayerState _state;
        private PlayerStats _stats;
        private InfectedAbilityHUD _hud;
        private bool _wasInfected;
        private bool _outbreakModifiersApplied;
        private InfectionZoneRuntime _activeZone;
        private float _nextTrailSampleTime;
        private Vector3 _pendingTrailPosition;
#pragma warning disable CS0414
        private bool _hasPendingTrailPosition;
#pragma warning restore CS0414
        private bool _nextFootLeft;
        private PlayerRef _lastRenderedTarget = PlayerRef.None;
        private int _lastConsumedPrimaryAttackTick = int.MinValue;

        public float ScentScanInterval => scentScanInterval;
        public float FeverCooldown => feverCooldown;
        public float IncubationInterval => incubationInterval;
        public float ParalysisCooldown => paralysisCooldown;
        public float OutbreakCooldown => outbreakCooldown;
        public float OutbreakDuration => outbreakDuration;
        public Sprite FeverIcon => FeverForm switch
        {
            1 when respiratoryBurstIcon != null => respiratoryBurstIcon,
            2 when exhaustionLungeIcon != null => exhaustionLungeIcon,
            _ => feverIcon
        };
        public string FeverDisplayName => FeverForm switch
        {
            1 => "Xung Hô Hấp",
            2 => "Lao Suy Nhược",
            _ => "Cơn Sốt"
        };
        public byte FeverForm => _state == null ? (byte)0 : BranchOf(_state, InfectedSkillId.Fever);
        public bool IsFeverCasting => FeverCasting;
        public Sprite IncubationIcon => incubationIcon;
        public Sprite ParalysisIcon => paralysisIcon;
        public Sprite OutbreakIcon => outbreakIcon;

        public float ScentCooldownRemaining => Remaining(ScentCooldownTimer);
        public float ScentRevealRemaining => Remaining(ScentRevealTimer);
        public float TrackRemaining => Remaining(TrackTimer);
        public float FeverCooldownRemaining => Remaining(FeverCooldownTimer);
        public float IncubationRemaining => Remaining(IncubationTimer);
        public float ParalysisCooldownRemaining => Remaining(ParalysisCooldownTimer);
        public float OutbreakCooldownRemaining => Remaining(OutbreakCooldownTimer);
        public float OutbreakActiveRemaining => Remaining(OutbreakDurationTimer);
        public bool IsOutbreakActive => OutbreakDurationTimer.IsRunning && !OutbreakDurationTimer.Expired(Runner);
        public bool IsOutbreakWindingUp => OutbreakWindupTimer.IsRunning && !OutbreakWindupTimer.Expired(Runner);

        public float ResistSlow(float multiplier)
        {
            if (!IsOutbreakActive || multiplier >= 1f)
                return multiplier;
            return Mathf.Lerp(multiplier, 1f, 0.5f);
        }
        public bool HasArmedAbility => SelectedAbility != InfectedAbilitySelection.None;
        public bool ShowFever => _state != null && _state.OwnsSkill(InfectedSkillId.Fever);
        public bool ShowIncubation => _state != null && _state.OwnsSkill(InfectedSkillId.Incubation);
        public bool ShowParalysis => _state != null && _state.OwnsSkill(InfectedSkillId.Paralysis);
        public bool ShowOutbreak => _state != null && _state.OutbreakForm != 0;

        public override void Spawned()
        {
            _state = GetComponent<PlayerState>();
            _stats = GetComponent<PlayerStats>();

            if (HasInputAuthority)
            {
                ApplyKitIcons();
                EnsureHud();
                EnsureEvolutionHud();
                EnsureSkillPickHud();
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            ClearLocalVisuals();
            RemoveOutbreakModifiers();
            if (_activeZone != null)
                Destroy(_activeZone.gameObject);
            if (_hud != null)
                Destroy(_hud.gameObject);
            if (_evolutionHud != null)
                Destroy(_evolutionHud.gameObject);
            if (_skillPickHud != null)
                Destroy(_skillPickHud.gameObject);
        }

        public override void FixedUpdateNetwork()
        {
            if (_state == null || !_state.IsNetworkReady) return;

            bool infected = _state.IsInfected;
            if (HasStateAuthority && infected != _wasInfected)
            {
                _wasInfected = infected;
                if (infected)
                    InitializeInfectedTimers();
                else
                    ResetInfectedState();
            }

            if (!HasStateAuthority || !infected) return;

            // A released projectile keeps flying even if its caster is downed.
            UpdateFeverProjectile();
            bool stunned = GetComponent<PlayerController>() is PlayerController player && player.IsStunned
                || GetComponent<Outbreak.Infected.InfectedController>() is Outbreak.Infected.InfectedController infectedController
                    && infectedController.IsStunned;
            if (_state.IsIncapacitated)
            {
                StopFeverLunge();
                CancelFeverCast();
                CancelOutbreakWindup();
                return;
            }
            if (stunned)
            {
                CancelFeverCast();
                StopFeverLunge();
            }
            if (stunned) CancelFeverCast();
            else TickFeverCast();
            TickOutbreakWindup(stunned);

            UpdateAutomaticAbilities();
            TickArmedStrikes();
            TickInfectiousTrail();
            TickOutbreakRecovery();

            if (stunned) return;
            // Đang đập E-Box → khoá kỹ năng
            if (GetComponent<Outbreak.Infected.InfectedSabotage>() is Outbreak.Infected.InfectedSabotage sabotage
                && sabotage.IsSwinging) return;

            if (!GetInput(out NetworkInputData input)) return;

            if (input.CancelAbility)
            {
                if (SelectedAbility == InfectedAbilitySelection.FeverShot)
                    FeverReadyTimer = default;
                if (SelectedAbility == InfectedAbilitySelection.ParalysisStrike)
                    ConsumeParalysisCharge();
                SelectedAbility = InfectedAbilitySelection.None;
            }

            bool inLobby = SceneManager.GetActiveScene().name.Contains("Lobby");
            if (!inLobby && input.UpgradeFever && FeverForm == 0)
                _state.TryOpenFeverBranchPick();
            else if (_state.OwnsSkill(InfectedSkillId.Fever) && input.Ability1)
            {
                if (FeverForm != 0)
                    TryBeginMutationCast(input.Yaw);
                else
                    ArmFever();
            }
            if (_state.OwnsSkill(InfectedSkillId.Incubation) && input.Ability2)
                ArmContaminate();
            if (_state.OwnsSkill(InfectedSkillId.Paralysis) && input.Ability3)
                ArmParalysis();
            if (OutbreakCooldownTimer.IsRunning && OutbreakCooldownTimer.Expired(Runner))
            {
                OutbreakCooldownTimer = default;
                OutbreakGauge = 100f;
            }

            if (_state.OutbreakForm != 0 && input.Ability4 && OutbreakGauge >= 100f
                && OutbreakCooldownTimer.ExpiredOrNotRunning(Runner)
                && !IsOutbreakActive && !IsOutbreakWindingUp)
                BeginOutbreakWindup();
        }

        public override void Render()
        {
            if (_state != null && _appliedFeverForm != FeverForm)
                ApplyFeverBranchNumbers(FeverForm);
            UpdateReplicatedVisuals();
            UpdateSkillVfx();
            UpdateParalysisHandGlow();
            if (!HasInputAuthority || _state == null || !_state.IsNetworkReady) return;

            EnsureHud();
            if (_hud == null) return;
            bool infected = _state.IsInfected
                && !UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.Contains("Lobby");
            _hud.SetVisible(infected);
            if (!infected)
            {
                ClearTrails();
                return;
            }

            _hud.Refresh(this);
            UpdateTrailVisuals();
        }

        public void RequestFeverUpgrade()
        {
            if (_state == null || FeverForm != 0)
                return;
            _state.RequestFeverUpgrade();
        }

        public bool ShouldConsumePrimaryAttack(NetworkInputData input)
        {
            if (!HasStateAuthority || _state == null || !_state.IsInfected) return false;
            if (FeverAttackHeld)
            {
                if (!input.Attack) FeverAttackHeld = false;
                return true;
            }
            if (FeverCasting || _lastConsumedPrimaryAttackTick == Runner.Tick.Raw) return true;
            if (!input.Attack || SelectedAbility != InfectedAbilitySelection.FeverShot || !FeverArmed)
                return false;

            BeginFeverCast(input.Yaw, input.Pitch);
            _lastConsumedPrimaryAttackTick = Runner.Tick.Raw;
            return true;
        }

        public bool TryApplyParalysisStrike(PlayerState target)
        {
            if (!HasStateAuthority || target == null) return false;
            if (SelectedAbility != InfectedAbilitySelection.ParalysisStrike) return false;
            if (!ParalysisCooldownTimer.ExpiredOrNotRunning(Runner) || !IsValidTarget(target)) return false;

            target.ApplyDamageAndDisease(paralysisBonusDamage, DiseaseType.None);
            target.ApplyTemporaryStatus(TemporaryStatusEffect.Paralysis, paralysisDuration);
            RPC_PlayAbilityAnimation(3);
            ConsumeParalysisCharge();
            return true;
        }

        public void NotifyMeleeAttackResolved(bool hitValidTarget)
        {
            if (hitValidTarget)
                return;
        }

        public string GetTrackedTargetLabel()
        {
            return TrackedTarget == PlayerRef.None ? "Không có mục tiêu" : $"Player {TrackedTarget.PlayerId}";
        }

        public bool TryGetTrackedTargetPosition(out Vector3 position)
        {
            position = default;
            if (TrackRemaining <= 0f) return false;

            PlayerState target = FindPlayerState(TrackedTarget);
            if (!IsScentTarget(target)) return false;

            position = target.transform.position;
            return true;
        }

        private void InitializeInfectedTimers()
        {
            SelectedAbility = InfectedAbilitySelection.None;
            TrackedTarget = PlayerRef.None;
            ScentCooldownTimer = TickTimer.CreateFromSeconds(Runner, scentScanInterval);
            IncubationTimer = default;
            _state?.RefreshPendingPick();
            OutbreakGauge = 0f;
        }

        private void ResetInfectedState()
        {
            FeverFlying = false;
            StopFeverLunge();
            CancelFeverCast();
            FeverAttackHeld = false;
            SelectedAbility = InfectedAbilitySelection.None;
            TrackedTarget = PlayerRef.None;
            ScentCooldownTimer = default;
            ScentRevealTimer = default;
            TrackTimer = default;
            FeverCooldownTimer = default;
            IncubationTimer = default;
            ParalysisCooldownTimer = default;
            OutbreakCooldownTimer = default;
            OutbreakWindupTimer = default;
            OutbreakDurationTimer = default;
            RemoveOutbreakModifiers();

            if (_activeZone != null)
                Destroy(_activeZone.gameObject);
        }

        private void UpdateAutomaticAbilities()
        {
            if (_activeZone != null) _activeZone.Tick(Runner.DeltaTime);
            if (ScentCooldownTimer.ExpiredOrNotRunning(Runner))
                ScentCooldownTimer = TickTimer.CreateFromSeconds(Runner, scentScanInterval);

            if (TrackedTarget != PlayerRef.None
                && (TrackTimer.ExpiredOrNotRunning(Runner) || !IsTrackedTargetValid()))
            {
                TrackedTarget = PlayerRef.None;
                TrackTimer = default;
            }

            if (_outbreakModifiersApplied && OutbreakDurationTimer.ExpiredOrNotRunning(Runner))
                RemoveOutbreakModifiers();
            else if (_outbreakModifiersApplied)
                RefreshOutbreakSlowResist();
        }

        private void ScanForScentTarget()
        {
            RPC_PlayAbilityAnimation(0);

            PlayerState nearest = null;
            float nearestSqrDistance = scentRadius * scentRadius;
            foreach (PlayerState candidate in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
            {
                if (!IsScentTarget(candidate)) continue;

                float sqrDistance = (candidate.transform.position - transform.position).sqrMagnitude;
                if (sqrDistance > nearestSqrDistance) continue;

                nearest = candidate;
                nearestSqrDistance = sqrDistance;
            }

            if (nearest == null || nearest.Object == null)
            {
                TrackedTarget = PlayerRef.None;
                TrackTimer = default;
                ScentRevealTimer = default;
                RPC_NotifyScentMiss();
                return;
            }

            ScentRevealTimer = TickTimer.CreateFromSeconds(Runner, scentRevealDuration);
            TrackedTarget = nearest.Object.InputAuthority;
            TrackTimer = TickTimer.CreateFromSeconds(Runner, scentTrackDuration);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.InputAuthority)]
        private void RPC_NotifyScentMiss()
        {
            if (_hud == null)
                EnsureHud();
            if (_hud != null)
                _hud.ShowNotice("Không phát hiện mục tiêu");
        }

    }
}
