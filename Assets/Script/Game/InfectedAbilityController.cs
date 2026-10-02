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

    public sealed class InfectedAbilityController : NetworkBehaviour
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

        private void FireFeverProjectile(float yaw, float pitch)
        {
            SelectedAbility = InfectedAbilitySelection.None;
            FeverCooldownTimer = TickTimer.CreateFromSeconds(Runner, feverCooldown);
            CharacterController body = GetComponent<CharacterController>();
            FeverPosition = body != null ? transform.TransformPoint(body.center) : transform.position + Vector3.up;
            Vector3 direction = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
            PlayerCamera cameraRig = GetComponent<PlayerCamera>();
            Ray aimRay = cameraRig != null ? cameraRig.GetAimRay(yaw, pitch) : new Ray(FeverPosition, direction);
            Vector3 aimPoint = aimRay.GetPoint(feverProjectileRange);
            PhysicsScene scene = gameObject.scene.GetPhysicsScene();
            int count = scene.Raycast(aimRay.origin, aimRay.direction, _projectileHits,
                feverProjectileRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _projectileHits[i];
                if (hit.collider.GetComponentInParent<PlayerState>() == _state || hit.distance >= nearest) continue;
                nearest = hit.distance;
                aimPoint = hit.point;
            }
            FeverDirection = (aimPoint - FeverPosition).normalized;
            FeverDistanceLeft = feverProjectileRange;
            FeverFlying = true;
            RPC_PlayAbilityAnimation(2);
        }

        private void UpdateFeverProjectile()
        {
            if (!FeverFlying) return;
            PhysicsScene scene = gameObject.scene.GetPhysicsScene();
            float distance = Mathf.Min(feverProjectileSpeed * Runner.DeltaTime, FeverDistanceLeft);
            // Sphere casts do not report colliders already overlapping the start position.
            int overlaps = scene.OverlapSphere(FeverPosition, feverProjectileRadius, _projectileOverlaps,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < overlaps; i++)
            {
                Collider collider = _projectileOverlaps[i];
                if (collider.GetComponentInParent<PlayerState>() == _state) continue;
                ResolveFeverImpact(collider, FeverPosition);
                return;
            }
            int count = scene.SphereCast(FeverPosition, feverProjectileRadius, FeverDirection,
                _projectileHits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            int nearestIndex = -1;
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _projectileHits[i];
                if (hit.collider.GetComponentInParent<PlayerState>() == _state || hit.distance >= nearest) continue;
                nearest = hit.distance;
                nearestIndex = i;
            }
            if (nearestIndex >= 0)
            {
                RaycastHit hit = _projectileHits[nearestIndex];
                ResolveFeverImpact(hit.collider, hit.point);
                return;
            }
            FeverPosition += FeverDirection * distance;
            FeverDistanceLeft -= distance;
            if (FeverDistanceLeft <= 0.001f) FeverFlying = false;
        }

        private void ResolveFeverImpact(Collider collider, Vector3 point)
        {
            FeverFlying = false;
            PlayerState target = collider.GetComponentInParent<PlayerState>();
            if (IsValidTarget(target))
            {
                target.ApplyDamageAndDisease(feverDamage, DiseaseType.None);
                target.ApplyTemporaryStatus(TemporaryStatusEffect.Fever, feverDuration);
            }
            RPC_PlayFeverImpact(point);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_PlayFeverImpact(Vector3 point)
        {
            InfectedAbilityVisuals.CreatePulse(point, new Color(1f, 0.25f, 0.1f), 0.35f, 0.7f);
        }

        private void UpdateReplicatedVisuals()
        {
            if (FeverFlying)
            {
                if (_feverVisual == null) _feverVisual = InfectedAbilityVisuals.CreateFeverProjectile(feverProjectileRadius);
                _feverVisual.transform.position = FeverPosition;
            }
            else if (_feverVisual != null) Destroy(_feverVisual);

            bool active = _state != null && _state.IsInfected && IsOutbreakActive;
            if (active)
            {
                if (_outbreakVisual == null) _outbreakVisual = InfectedAbilityVisuals.CreateOutbreakAura();
                _outbreakVisual.transform.position = transform.position + Vector3.up * 0.15f;
                CharacterController body = GetComponent<CharacterController>();
                float radius = body != null ? body.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z)) : 1f;
                _outbreakVisual.transform.localScale = Vector3.one * (radius + 0.25f + Mathf.Sin(Time.time * 6f) * 0.12f);
            }
            else if (_outbreakVisual != null) Destroy(_outbreakVisual);
        }

        private void ClearTrails()
        {
            foreach (GameObject marker in _localTrails)
                if (marker != null) Destroy(marker);
            _localTrails.Clear();
            _hasPendingTrailPosition = false;
        }

        private void ClearLocalVisuals()
        {
            ClearTrails();
            if (_feverVisual != null) Destroy(_feverVisual);
            if (_outbreakVisual != null) Destroy(_outbreakVisual);
        }
        private void SpawnIncubationZone()
        {
            if (_activeZone != null)
                Destroy(_activeZone.gameObject);

            GameObject zoneObject = new GameObject("[Infected Incubation Zone - Authority]");
            SceneManager.MoveGameObjectToScene(zoneObject, gameObject.scene);
            zoneObject.transform.position = transform.position;
            _activeZone = zoneObject.AddComponent<InfectionZoneRuntime>();
            _activeZone.Initialize(
                this,
                incubationZoneRadius,
                incubationZoneDuration,
                incubationContactTime,
                incubationDuration,
                exhaustionDuration);

            RPC_PlayIncubationZone(transform.position, incubationZoneRadius, incubationZoneDuration);
        }

        private void ActivateOutbreak()
        {
            OutbreakCooldownTimer = TickTimer.CreateFromSeconds(Runner, outbreakCooldown);
            OutbreakDurationTimer = TickTimer.CreateFromSeconds(Runner, outbreakDuration);
            RPC_PlayAbilityAnimation(1);

            if (_stats == null) return;

            _stats.AddModifier(new StatModifier(OutbreakMoveId, StatType.MoveSpeed, outbreakMoveBonus));
            _stats.AddModifier(new StatModifier(OutbreakAttackSpeedId, StatType.AttackCooldown, -outbreakAttackCooldownReduction));
            _stats.AddModifier(new StatModifier(OutbreakDamageId, StatType.DamageMultiplier, outbreakDamageBonus));
            _stats.AddModifier(new StatModifier(OutbreakKnockbackId, StatType.KnockbackReceived, -1f));
            _outbreakModifiersApplied = true;
        }

        private void RemoveOutbreakModifiers()
        {
            if (_stats != null)
            {
                _stats.RemoveModifier(OutbreakMoveId);
                _stats.RemoveModifier(OutbreakAttackSpeedId);
                _stats.RemoveModifier(OutbreakDamageId);
                _stats.RemoveModifier(OutbreakKnockbackId);
            }
            _outbreakModifiersApplied = false;
        }

        private bool IsTrackedTargetValid()
        {
            PlayerState target = FindPlayerState(TrackedTarget);
            return IsScentTarget(target);
        }

        private bool IsValidTarget(PlayerState target)
        {
            return target != null
                && target != _state
                && target.IsNetworkReady
                && target.Object != null && target.Object.IsValid && target.Runner == Runner
                && !target.IsIncapacitated
                && (target.CurrentRole == PlayerRole.Survivor || target.CurrentRole == PlayerRole.DCA);
        }

        private bool IsScentTarget(PlayerState target)
        {
            return target != null
                && target != _state
                && target.IsNetworkReady
                && target.Object != null && target.Object.IsValid && target.Runner == Runner
                && !target.IsIncapacitated
                && target.CurrentRole == PlayerRole.Survivor;
        }

        private PlayerState FindPlayerState(PlayerRef player)
        {
            if (player == PlayerRef.None) return null;

            foreach (PlayerState candidate in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
            {
                if (candidate.Object != null && candidate.Object.IsValid && candidate.Runner == Runner
                    && candidate.Object.InputAuthority == player)
                    return candidate;
            }
            return null;
        }

        private void UpdateTrailVisuals()
        {
            if (TrackedTarget != _lastRenderedTarget)
            {
                _lastRenderedTarget = TrackedTarget;
                _hasPendingTrailPosition = false;
                _nextFootLeft = false;
            }
            if (TrackedTarget == PlayerRef.None || TrackRemaining <= 0f) return;
            if (Time.time < _nextTrailSampleTime) return;
            _nextTrailSampleTime = Time.time + Mathf.Min(trailSampleInterval, 0.1f);
            PlayerState target = FindPlayerState(TrackedTarget);
            if (!IsScentTarget(target) || !target.IsGrounded || target.IsIncapacitated)
            {
                _hasPendingTrailPosition = false;
                return;
            }
            Vector3 current = target.transform.position;
            if (!_hasPendingTrailPosition)
            {
                _pendingTrailPosition = current;
                _hasPendingTrailPosition = true;
                return;
            }
            Vector3 direction = current - _pendingTrailPosition;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.75f * 0.75f) return;
            _pendingTrailPosition = current;
            if (direction.sqrMagnitude > 25f) return; // Teleports do not leave a path between floors.
            if (!FootprintPlacement.TryPlace(target.transform, direction.normalized, _nextFootLeft, out RaycastHit ground)) return;
            _localTrails.RemoveAll(marker => marker == null);
            _localTrails.Add(InfectedAbilityVisuals.CreateTrailMarker(ground, direction, _nextFootLeft, trailMarkerLifetime));
            _nextFootLeft = !_nextFootLeft;
        }
        private void EnsureHud()
        {
            if (_hud == null)
                _hud = InfectedAbilityHUD.Create(this);
        }

        private float Remaining(TickTimer timer)
        {
            return Runner != null && timer.IsRunning ? timer.RemainingTime(Runner) ?? 0f : 0f;
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_PlayAbilityAnimation(byte animationId)
        {
            if (animationId == 0)
                PlayRoleAnimation("Sniff");
            else if (animationId == 2)
                PlayRoleAnimation("Attack");
            else
                PlayRoleAnimation("Howl");
        }

        private void PlayRoleAnimation(string triggerName)
        {
            PlayerController controller = GetComponent<PlayerController>();
            if (controller != null)
            {
                if (triggerName == "Attack") controller.PlayRoleAttackAnimation();
                else if (triggerName == "Sniff") controller.PlayRoleSniffAnimation();
                else controller.PlayRoleOutbreakAnimation();
                return;
            }

            Animator animator = GetComponentInChildren<Animator>(true);
            if (animator == null) return;
            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.name == triggerName && parameter.type == AnimatorControllerParameterType.Trigger)
                {
                    animator.SetTrigger(triggerName);
                    return;
                }
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_PlayIncubationZone(Vector3 position, float radius, float duration)
        {
            InfectedAbilityVisuals.CreateIncubationZone(position, radius, duration);
        }

        private sealed class InfectionZoneRuntime : MonoBehaviour
        {
            private readonly Dictionary<PlayerState, float> _contactTimes = new();
            private readonly HashSet<PlayerState> _appliedTargets = new();
            private InfectedAbilityController _owner;
            private float _radius;
            private float _remaining;
            private float _requiredContact;
            private float _incubationDuration;
            private float _exhaustionDuration;

            public void Initialize(
                InfectedAbilityController owner,
                float radius,
                float duration,
                float requiredContact,
                float incubationDuration,
                float exhaustionDuration)
            {
                _owner = owner;
                _radius = radius;
                _remaining = duration;
                _requiredContact = requiredContact;
                _incubationDuration = incubationDuration;
                _exhaustionDuration = exhaustionDuration;
            }

            public void Tick(float deltaTime)
            {
                _remaining -= deltaTime;
                if (_remaining <= 0f || _owner == null)
                {
                    Destroy(gameObject);
                    return;
                }

                HashSet<PlayerState> contactsThisStep = new();
                Collider[] hits = new Collider[128];
                PhysicsScene scene = gameObject.scene.GetPhysicsScene();
                int count = scene.OverlapSphere(transform.position, _radius, hits, 1 << 3, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    Collider col = hits[i];
                    PlayerState target = col.GetComponentInParent<PlayerState>();
                    if (!_owner.IsValidTarget(target) || _appliedTargets.Contains(target)) continue;
                    if (!contactsThisStep.Add(target)) continue;

                    _contactTimes.TryGetValue(target, out float contactTime);
                    contactTime += deltaTime;
                    _contactTimes[target] = contactTime;

                    if (contactTime >= _requiredContact)
                    {
                        target.ApplyIncubation(_incubationDuration, _exhaustionDuration);
                        _appliedTargets.Add(target);
                        _contactTimes.Remove(target);
                    }
                }

                List<PlayerState> leftZone = null;
                foreach (PlayerState target in _contactTimes.Keys)
                {
                    if (contactsThisStep.Contains(target)) continue;
                    leftZone ??= new List<PlayerState>();
                    leftZone.Add(target);
                }

                if (leftZone == null) return;
                foreach (PlayerState target in leftZone)
                    _contactTimes.Remove(target);
            }
        }
    }

}
