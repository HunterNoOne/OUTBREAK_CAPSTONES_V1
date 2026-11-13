using Fusion;
using UnityEngine;

namespace OUTBREAK.Game
{
    public struct InfectionTrailMark : INetworkStruct
    {
        public Vector3 Position;
        public int SpawnTick;
        public NetworkBool Active;
    }

    public sealed partial class InfectedAbilityController
    {
        private const float TrailCooldownSeconds = 22f;
        private const float TrailWindupSeconds = 2.6f;
        private const float TrailActiveSeconds = 6f;
        private const float TrailLifeSeconds = 10f;
        private const float TrailWidth = 1.5f;
        private const float TrailDropInterval = 0.35f;
        private const string TrailMoveId = "Infected_Trail_Move";

        [Networked] private TickTimer TrailWindupTimer { get; set; }
        [Networked] private TickTimer TrailActiveTimer { get; set; }
        [Networked, Capacity(20)] private NetworkArray<InfectionTrailMark> TrailMarks { get; }
        private float _nextTrailDropTime;
        private Vector3 _lastTrailDrop;
        private bool _trailSpeedOn;
        private GameObject[] _trailVisuals;

        public bool TrailCasting => Ready(TrailWindupTimer) || Ready(TrailActiveTimer);

        public float TrailAnimationSpeed(float normalSpeed)
        {
            bool layingTrail = TrailActiveTimer.IsRunning && !TrailActiveTimer.Expired(Runner);
            return layingTrail && normalSpeed > 0.05f ? 1f : normalSpeed;
        }

        private void StartInfectiousTrail()
        {
            if (!HasStateAuthority || _state == null || !_state.OwnsSkill(InfectedSkillId.Incubation)) return;
            if (!ContaminateCooldownTimer.ExpiredOrNotRunning(Runner) || TrailCasting) return;
            TrailWindupTimer = TickTimer.CreateFromSeconds(Runner, TrailWindupSeconds);
            ContaminateCooldownTimer = TickTimer.CreateFromSeconds(Runner, TrailCooldownSeconds);
            RPC_PlayAbilityAnimation(4);
            _nextTrailDropTime = 0f;
        }

        private void TickInfectiousTrail()
        {
            if (!HasStateAuthority) return;
            if (TrailWindupTimer.IsRunning && TrailWindupTimer.Expired(Runner))
            {
                TrailWindupTimer = default;
                TrailActiveTimer = TickTimer.CreateFromSeconds(Runner, TrailActiveSeconds);
                _lastTrailDrop = transform.position;
                _nextTrailDropTime = 0f;
                SetTrailSpeed(true);
            }

            if (Ready(TrailActiveTimer))
            {
                Vector3 flat = transform.position - _lastTrailDrop;
                flat.y = 0f;
                if (Time.time >= _nextTrailDropTime && flat.sqrMagnitude >= 0.35f * 0.35f)
                {
                    DropTrailSegment(transform.position);
                    _lastTrailDrop = transform.position;
                    _nextTrailDropTime = Time.time + TrailDropInterval;
                }
            }
            else if (_trailSpeedOn)
            {
                SetTrailSpeed(false);
            }
        }

        private void SetTrailSpeed(bool enabled)
        {
            _trailSpeedOn = enabled;
            if (_stats == null) return;
            if (enabled)
                _stats.AddModifier(new StatModifier(TrailMoveId, StatType.MoveSpeed, 0.05f));
            else
                _stats.RemoveModifier(TrailMoveId);
        }

        private void DropTrailSegment(Vector3 position)
        {
            int slot = -1;
            for (int i = 0; i < TrailMarks.Length; i++)
            {
                InfectionTrailMark mark = TrailMarks[i];
                if (!mark.Active || TrailExpired(mark))
                {
                    slot = i;
                    break;
                }
            }
            if (slot < 0) return;
            TrailMarks.Set(slot, new InfectionTrailMark
            {
                Position = position,
                SpawnTick = Runner.Tick,
                Active = true
            });
        }

        public bool ContainsInfectiousTrail(Vector3 worldPosition)
        {
            if (Runner == null || Object == null || !Object.IsValid) return false;
            float radius = TrailWidth * 0.5f;
            float radiusSqr = radius * radius;
            for (int i = 0; i < TrailMarks.Length; i++)
            {
                InfectionTrailMark mark = TrailMarks[i];
                if (!mark.Active || TrailExpired(mark)) continue;
                Vector3 flat = worldPosition - mark.Position;
                flat.y = 0f;
                if (flat.sqrMagnitude <= radiusSqr && Mathf.Abs(worldPosition.y - mark.Position.y) < 1.6f)
                    return true;
            }
            return false;
        }

        private bool TrailExpired(InfectionTrailMark mark)
        {
            if (Runner == null) return true;
            int lifeTicks = Mathf.Max(1, Mathf.RoundToInt(TrailLifeSeconds / Runner.DeltaTime));
            return Runner.Tick >= mark.SpawnTick + lifeTicks;
        }

        private void RenderInfectiousTrail()
        {
            if (TrailMarks.Length == 0 && _trailVisuals == null) return;
            if (Object == null || !Object.IsValid || Runner == null) return;
            if (_trailVisuals == null || _trailVisuals.Length != TrailMarks.Length)
                _trailVisuals = new GameObject[TrailMarks.Length];
            for (int i = 0; i < TrailMarks.Length; i++)
            {
                InfectionTrailMark mark = TrailMarks[i];
                bool show = mark.Active && !TrailExpired(mark);
                if (!show)
                {
                    if (_trailVisuals[i] != null) Destroy(_trailVisuals[i]);
                    _trailVisuals[i] = null;
                    continue;
                }
                float age = (Runner.Tick - mark.SpawnTick) * Runner.DeltaTime;
                float fade = age < 6f ? 1f : age < 8f ? 0.65f : Mathf.Clamp01(1f - (age - 8f) / 2f);
                if (_trailVisuals[i] == null)
                {
                    _trailVisuals[i] = CreateTrailSegment(mark.Position + Vector3.up * 0.04f);
                    InfectedVfxInstance particles = _trailVisuals[i].GetComponent<InfectedVfxInstance>();
                    if (particles != null) particles.SimulateAge(age);
                }
                _trailVisuals[i].transform.position = mark.Position + Vector3.up * 0.04f;
                if (VfxLibrary != null) continue;
                foreach (Renderer renderer in _trailVisuals[i].GetComponentsInChildren<Renderer>())
                {
                    Color color = new Color(0.45f, 0.03f, 0.05f, 0.55f * fade);
                    InfectedAbilityVisuals.SetColor(renderer.material, color);
                }
            }
        }

        private GameObject CreateTrailSegment(Vector3 position)
        {
            if (VfxLibrary != null)
            {
                InfectedVfxInstance effect = InfectedVfxInstance.Spawn(VfxLibrary.trailSegment,
                    position, Quaternion.identity);
                if (effect != null) return effect.gameObject;
            }
            GameObject root = new GameObject("Infectious Trail");
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ground.name = "Decal";
            ground.transform.SetParent(root.transform, false);
            ground.transform.localRotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
            ground.transform.localScale = new Vector3(TrailWidth, 0.85f, 1f);
            Collider groundCollider = ground.GetComponent<Collider>();
            if (groundCollider != null) Destroy(groundCollider);
            GameObject fog = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            fog.name = "Fog";
            fog.transform.SetParent(root.transform, false);
            fog.transform.localPosition = Vector3.up * 0.16f;
            fog.transform.localScale = new Vector3(TrailWidth * 0.85f, 0.16f, 0.7f);
            Collider fogCollider = fog.GetComponent<Collider>();
            if (fogCollider != null) Destroy(fogCollider);
            ApplyTrailMaterial(ground.GetComponent<Renderer>(), new Color(0.55f, 0.02f, 0.04f, 0.72f));
            ApplyTrailMaterial(fog.GetComponent<Renderer>(), new Color(0.35f, 0.02f, 0.05f, 0.28f));
            return root;
        }

        private static void ApplyTrailMaterial(Renderer renderer, Color color)
        {
            if (renderer == null) return;
            renderer.sharedMaterial = InfectedAbilityVisuals.CreateMaterial(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
