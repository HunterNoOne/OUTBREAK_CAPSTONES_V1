using System;
using System.Collections.Generic;
using Fusion;
using OUTBREAK.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OUTBREAK.Game
{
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

        [Header("Predator Scent")]
        [SerializeField, Min(1f)] private float scentScanInterval = 12f;
        [SerializeField, Min(1f)] private float scentRadius = 35f;
        [SerializeField, Min(0.1f)] private float scentRevealDuration = 3f;
        [SerializeField, Min(0.1f)] private float scentTrackDuration = 8f;
        [SerializeField, Min(0.1f)] private float trailSampleInterval = 0.08f;
        [SerializeField, Min(0.1f)] private float trailMarkerLifetime = 8f;

        [Header("Temporary HUD Icons")]
        [SerializeField] private Sprite feverIcon;
        [SerializeField] private Sprite incubationIcon;
        [SerializeField] private Sprite paralysisIcon;
        [SerializeField] private Sprite outbreakIcon;

        [Header("Fever Shot - Key 1, then Left Click")]
        [SerializeField, Min(0f)] private float feverDamage = 10f;
        [SerializeField, Min(0.1f)] private float feverDuration = 6f;
        [SerializeField, Min(0.1f)] private float feverCooldown = 7f;
        [SerializeField, Min(1f)] private float feverProjectileSpeed = 22f;
        [SerializeField, Min(1f)] private float feverProjectileRange = 28f;
        [SerializeField, Min(0.01f)] private float feverProjectileRadius = 0.25f;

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
        [SerializeField, Min(0.1f)] private float outbreakDuration = 8f;
        [SerializeField, Min(0.1f)] private float outbreakCooldown = 45f;
        [SerializeField, Range(0f, 1f)] private float outbreakMoveBonus = 0.25f;
        [SerializeField, Range(0f, 1f)] private float outbreakAttackCooldownReduction = 0.15f;
        [SerializeField, Range(0f, 1f)] private float outbreakDamageBonus = 0.15f;

        [Networked] public InfectedAbilitySelection SelectedAbility { get; private set; }
        [Networked] public PlayerRef TrackedTarget { get; private set; }
        [Networked] private TickTimer ScentCooldownTimer { get; set; }
        [Networked] private TickTimer ScentRevealTimer { get; set; }
        [Networked] private TickTimer TrackTimer { get; set; }
        [Networked] private TickTimer FeverCooldownTimer { get; set; }
        [Networked] private TickTimer IncubationTimer { get; set; }
        [Networked] private TickTimer ParalysisCooldownTimer { get; set; }
        [Networked] private TickTimer OutbreakCooldownTimer { get; set; }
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
        private bool _hasPendingTrailPosition;
        private bool _nextFootLeft;
        private PlayerRef _lastRenderedTarget = PlayerRef.None;
        private int _lastConsumedPrimaryAttackTick = int.MinValue;

        public float ScentScanInterval => scentScanInterval;
        public float FeverCooldown => feverCooldown;
        public float IncubationInterval => incubationInterval;
        public float ParalysisCooldown => paralysisCooldown;
        public float OutbreakCooldown => outbreakCooldown;
        public float OutbreakDuration => outbreakDuration;
        public Sprite FeverIcon => feverIcon;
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
        public bool HasArmedAbility => SelectedAbility != InfectedAbilitySelection.None;

        public override void Spawned()
        {
            _state = GetComponent<PlayerState>();
            _stats = GetComponent<PlayerStats>();

            if (HasInputAuthority)
                EnsureHud();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            ClearLocalVisuals();
            RemoveOutbreakModifiers();
            if (_activeZone != null)
                Destroy(_activeZone.gameObject);
            if (_hud != null)
                Destroy(_hud.gameObject);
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

            if (!HasStateAuthority || !infected || _state.IsIncapacitated) return;

            UpdateAutomaticAbilities();
            UpdateFeverProjectile();

            if (GetComponent<PlayerController>() is PlayerController player && player.IsStunned
                || GetComponent<Outbreak.Infected.InfectedController>() is Outbreak.Infected.InfectedController infectedController
                    && infectedController.IsStunned) return;

            if (!GetInput(out NetworkInputData input)) return;

            if (input.CancelAbility)
                SelectedAbility = InfectedAbilitySelection.None;

            if (input.Ability1 && FeverCooldownTimer.ExpiredOrNotRunning(Runner))
                SelectedAbility = InfectedAbilitySelection.FeverShot;

            if (input.Ability3 && ParalysisCooldownTimer.ExpiredOrNotRunning(Runner))
                SelectedAbility = InfectedAbilitySelection.ParalysisStrike;

            if (input.Ability4 && OutbreakCooldownTimer.ExpiredOrNotRunning(Runner))
                ActivateOutbreak();

            if (input.Attack && SelectedAbility == InfectedAbilitySelection.FeverShot)
            {
                _lastConsumedPrimaryAttackTick = Runner.Tick.Raw;
                FireFeverProjectile(input.Yaw, input.Pitch);
            }
        }

        public override void Render()
        {
            UpdateReplicatedVisuals();
            if (!HasInputAuthority || _state == null || !_state.IsNetworkReady) return;

            EnsureHud();
            if (_hud == null) return;
            bool infected = _state.IsInfected;
            _hud.SetVisible(infected);
            if (!infected)
            {
                ClearTrails();
                return;
            }

            _hud.Refresh(this);
            UpdateTrailVisuals();
        }

        public bool ShouldConsumePrimaryAttack(NetworkInputData input)
        {
            if (_state == null || !_state.IsInfected) return false;
            return _lastConsumedPrimaryAttackTick == Runner.Tick.Raw
                || SelectedAbility == InfectedAbilitySelection.FeverShot
                || (input.Ability1 && FeverCooldownTimer.ExpiredOrNotRunning(Runner));
        }

        public bool TryApplyParalysisStrike(PlayerState target)
        {
            if (!HasStateAuthority || target == null) return false;
            if (SelectedAbility != InfectedAbilitySelection.ParalysisStrike) return false;
            if (!ParalysisCooldownTimer.ExpiredOrNotRunning(Runner) || !IsValidTarget(target)) return false;

            target.ApplyDamageAndDisease(paralysisBonusDamage, DiseaseType.None);
            target.ApplyTemporaryStatus(TemporaryStatusEffect.Paralysis, paralysisDuration);

            SelectedAbility = InfectedAbilitySelection.None;
            ParalysisCooldownTimer = TickTimer.CreateFromSeconds(Runner, paralysisCooldown);
            return true;
        }

        public void NotifyMeleeAttackResolved(bool hitValidTarget)
        {
            if (!HasStateAuthority) return;
            if (SelectedAbility == InfectedAbilitySelection.ParalysisStrike && !hitValidTarget)
                SelectedAbility = InfectedAbilitySelection.None;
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
            IncubationTimer = TickTimer.CreateFromSeconds(Runner, incubationInterval);
        }

        private void ResetInfectedState()
        {
            FeverFlying = false;
            SelectedAbility = InfectedAbilitySelection.None;
            TrackedTarget = PlayerRef.None;
            ScentCooldownTimer = default;
            ScentRevealTimer = default;
            TrackTimer = default;
            FeverCooldownTimer = default;
            IncubationTimer = default;
            ParalysisCooldownTimer = default;
            OutbreakCooldownTimer = default;
            OutbreakDurationTimer = default;
            RemoveOutbreakModifiers();

            if (_activeZone != null)
                Destroy(_activeZone.gameObject);
        }

        private void UpdateAutomaticAbilities()
        {
            if (_activeZone != null) _activeZone.Tick(Runner.DeltaTime);
            if (ScentCooldownTimer.ExpiredOrNotRunning(Runner))
            {
                ScanForScentTarget();
                ScentCooldownTimer = TickTimer.CreateFromSeconds(Runner, scentScanInterval);
            }

            if (IncubationTimer.ExpiredOrNotRunning(Runner))
            {
                SpawnIncubationZone();
                IncubationTimer = TickTimer.CreateFromSeconds(Runner, incubationInterval);
            }

            if (TrackedTarget != PlayerRef.None
                && (TrackTimer.ExpiredOrNotRunning(Runner) || !IsTrackedTargetValid()))
            {
                TrackedTarget = PlayerRef.None;
                TrackTimer = default;
            }

            if (_outbreakModifiersApplied && OutbreakDurationTimer.ExpiredOrNotRunning(Runner))
                RemoveOutbreakModifiers();
        }

        private void ScanForScentTarget()
        {
            ScentRevealTimer = TickTimer.CreateFromSeconds(Runner, scentRevealDuration);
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
                return;
            }

            TrackedTarget = nearest.Object.InputAuthority;
            TrackTimer = TickTimer.CreateFromSeconds(Runner, scentTrackDuration);
        }

    }
}
