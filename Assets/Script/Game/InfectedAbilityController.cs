using System;
using System.Collections.Generic;
using Fusion;
using OUTBREAK.Core;
using UnityEngine;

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
        [SerializeField, Min(0.1f)] private float trailSampleInterval = 0.65f;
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
        [SerializeField, Range(0f, 1f)] private float outbreakMoveBonus = 0.10f;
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

        private PlayerState _state;
        private PlayerStats _stats;
        private InfectedAbilityHUD _hud;
        private bool _wasInfected;
        private bool _outbreakModifiersApplied;
        private InfectionZoneRuntime _activeZone;
        private float _nextTrailSampleTime;
        private Vector3 _pendingTrailPosition;
        private bool _hasPendingTrailPosition;
        private PlayerRef _lastRenderedTarget = PlayerRef.None;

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
            RemoveOutbreakModifiers();
            if (_hud != null)
                Destroy(_hud.gameObject);
        }

        public override void FixedUpdateNetwork()
        {
            if (_state == null) return;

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
                FireFeverProjectile(input.Yaw, input.Pitch);
        }

        public override void Render()
        {
            if (!HasInputAuthority || _state == null) return;

            EnsureHud();
            bool infected = _state.IsInfected;
            _hud.SetVisible(infected);
            if (!infected) return;

            _hud.Refresh(this);
            UpdateTrailVisuals();
        }

        public bool ShouldConsumePrimaryAttack(NetworkInputData input)
        {
            if (_state == null || !_state.IsInfected) return false;
            return SelectedAbility == InfectedAbilitySelection.FeverShot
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

            Vector3 origin = transform.position + Vector3.up * 1.25f;
            Vector3 direction = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
            direction.Normalize();

            RaycastHit[] hits = Physics.SphereCastAll(
                origin,
                feverProjectileRadius,
                direction,
                feverProjectileRange,
                ~0,
                QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            float travelDistance = feverProjectileRange;
            foreach (RaycastHit hit in hits)
            {
                PlayerState target = hit.collider.GetComponentInParent<PlayerState>();
                if (target == _state) continue;

                travelDistance = Mathf.Max(0.5f, hit.distance);
                if (IsValidTarget(target))
                {
                    target.ApplyDamageAndDisease(feverDamage, DiseaseType.None);
                    target.ApplyTemporaryStatus(TemporaryStatusEffect.Fever, feverDuration);
                }
                break;
            }

            RPC_PlayFeverProjectile(origin, direction, travelDistance);
        }

        private void SpawnIncubationZone()
        {
            if (_activeZone != null)
                Destroy(_activeZone.gameObject);

            GameObject zoneObject = new GameObject("[Infected Incubation Zone - Authority]");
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
                && !target.IsIncapacitated
                && (target.CurrentRole == PlayerRole.Survivor || target.CurrentRole == PlayerRole.DCA);
        }

        private bool IsScentTarget(PlayerState target)
        {
            return target != null
                && target != _state
                && !target.IsIncapacitated
                && target.CurrentRole == PlayerRole.Survivor;
        }

        private PlayerState FindPlayerState(PlayerRef player)
        {
            if (player == PlayerRef.None) return null;

            foreach (PlayerState candidate in FindObjectsByType<PlayerState>(FindObjectsSortMode.None))
            {
                if (candidate.Object != null && candidate.Object.InputAuthority == player)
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
                _nextTrailSampleTime = Time.time;
            }

            if (TrackedTarget == PlayerRef.None || TrackRemaining <= 0f) return;
            PlayerState target = FindPlayerState(TrackedTarget);
            if (!IsScentTarget(target) || Time.time < _nextTrailSampleTime) return;

            if (_hasPendingTrailPosition)
                InfectedAbilityVisuals.CreateTrailMarker(_pendingTrailPosition, trailMarkerLifetime);

            _pendingTrailPosition = target.transform.position;
            _hasPendingTrailPosition = true;
            _nextTrailSampleTime = Time.time + trailSampleInterval;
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
        private void RPC_PlayFeverProjectile(Vector3 origin, Vector3 direction, float distance)
        {
            GetComponent<PlayerController>()?.PlayRoleAttackAnimation();
            InfectedAbilityVisuals.CreateFeverProjectile(origin, direction, distance, feverProjectileSpeed);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_PlayAbilityAnimation(byte animationId)
        {
            PlayerController controller = GetComponent<PlayerController>();
            if (controller == null) return;

            if (animationId == 0)
                controller.PlayRoleSniffAnimation();
            else
                controller.PlayRoleOutbreakAnimation();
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

            private void FixedUpdate()
            {
                _remaining -= Time.fixedDeltaTime;
                if (_remaining <= 0f || _owner == null)
                {
                    Destroy(gameObject);
                    return;
                }

                HashSet<PlayerState> contactsThisStep = new();
                foreach (Collider col in Physics.OverlapSphere(transform.position, _radius, 1 << 3, QueryTriggerInteraction.Ignore))
                {
                    PlayerState target = col.GetComponentInParent<PlayerState>();
                    if (!_owner.IsValidTarget(target) || _appliedTargets.Contains(target)) continue;
                    if (!contactsThisStep.Add(target)) continue;

                    _contactTimes.TryGetValue(target, out float contactTime);
                    contactTime += Time.fixedDeltaTime;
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

    internal static class InfectedAbilityVisuals
    {
        public static void CreateFeverProjectile(Vector3 origin, Vector3 direction, float distance, float speed)
        {
            GameObject projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            projectile.name = "[Fever Projectile VFX]";
            projectile.transform.position = origin;
            projectile.transform.localScale = Vector3.one * 0.35f;
            UnityEngine.Object.Destroy(projectile.GetComponent<Collider>());
            SetColor(projectile, new Color(0.95f, 0.25f, 0.16f, 1f));
            projectile.AddComponent<LinearAbilityVisual>().Initialize(direction, speed, distance / Mathf.Max(0.1f, speed));
        }

        public static void CreateIncubationZone(Vector3 position, float radius, float duration)
        {
            GameObject zone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            zone.name = "[Incubation Zone VFX]";
            zone.transform.position = position + Vector3.up * 0.03f;
            zone.transform.localScale = new Vector3(radius * 2f, 0.025f, radius * 2f);
            UnityEngine.Object.Destroy(zone.GetComponent<Collider>());
            SetColor(zone, new Color(0.36f, 0.75f, 0.22f, 0.72f));
            zone.AddComponent<TimedAbilityVisual>().Initialize(duration);
        }

        public static void CreateTrailMarker(Vector3 position, float duration)
        {
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.name = "[Scent Trail]";
            marker.transform.position = position + Vector3.up * 0.08f;
            marker.transform.localScale = new Vector3(0.35f, 0.08f, 0.35f);
            UnityEngine.Object.Destroy(marker.GetComponent<Collider>());
            SetColor(marker, new Color(0.25f, 0.9f, 0.72f, 1f));
            marker.AddComponent<TimedAbilityVisual>().Initialize(duration);
        }

        private static void SetColor(GameObject target, Color color)
        {
            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer == null) return;

            Shader shader = Shader.Find("HDRP/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default");
            if (shader == null) return;

            Material material = new Material(shader);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            renderer.material = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private sealed class LinearAbilityVisual : MonoBehaviour
        {
            private Vector3 _direction;
            private float _speed;
            private float _remaining;

            public void Initialize(Vector3 direction, float speed, float duration)
            {
                _direction = direction.normalized;
                _speed = speed;
                _remaining = duration;
            }

            private void Update()
            {
                transform.position += _direction * (_speed * Time.deltaTime);
                _remaining -= Time.deltaTime;
                if (_remaining <= 0f) Destroy(gameObject);
            }
        }

        private sealed class TimedAbilityVisual : MonoBehaviour
        {
            private float _remaining;

            public void Initialize(float duration) => _remaining = duration;

            private void Update()
            {
                _remaining -= Time.deltaTime;
                if (_remaining <= 0f) Destroy(gameObject);
            }
        }
    }
}
