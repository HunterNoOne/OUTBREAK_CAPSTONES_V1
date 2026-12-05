using System;
using System.Collections;
using Fusion;
using Outbreak.Game;
using OUTBREAK.Game;
using Outbreak.WireTask;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace Outbreak.Infected
{
    public class InfectedSabotage : NetworkBehaviour
    {
        public const int SwingCount = 3;
        public const float SwingSeconds = 0.9f; // Matches Sabotage state speed in InfectedV2.controller
        public const float Duration = SwingCount * SwingSeconds;
        public const float SabotageReach = 0.7f;

        private const float HoldSwingMaxSeconds = 6f;
        private const float HoldSwingMaxDistance = 5f;

        private static readonly int AnimSabotagingHash = Animator.StringToHash("Sabotaging");
        private static readonly int AnimThrowSlimeHash = Animator.StringToHash("ThrowSlime");

        [SerializeField, Min(0f)] private float swingNoiseRadius = 20f;

        [Networked] public int TargetTaskIndex { get; set; } = -1;
        [Networked] private TickTimer SabotageTimer { get; set; }
        [Networked] private int SwingsDone { get; set; }
        [Networked] private NetworkId HoldTargetId { get; set; }
        [Networked] private TickTimer HoldSwingTimer { get; set; }

        private Animator _animator;
        private PlayerState _state;
        private int _cachedIndex = -1;
        private Transform _cachedTarget;
        private bool _holdSwingRequested;
        private Animator _reachAnimator;
        private float _reachScale = -1f;
        private float _cachedArmReach;

        public bool IsSabotaging => Object != null && Object.IsValid && TargetTaskIndex >= 0;
        public bool IsHoldSwinging => Object != null && Object.IsValid && HoldTargetId.IsValid;
        public bool IsSwinging => IsSabotaging || IsHoldSwinging;

        public float Progress
        {
            get
            {
                if (!IsSabotaging) return 0f;
                float remaining = SabotageTimer.RemainingTime(Runner) ?? 0f;
                return Mathf.Clamp01(1f - remaining / Duration);
            }
        }

        public int CurrentSwing => Mathf.Clamp(Mathf.FloorToInt(Progress * SwingCount) + 1, 1, SwingCount);

        public Transform Target
        {
            get
            {
                if (IsHoldSwinging)
                    return Runner.TryFindObject(HoldTargetId, out NetworkObject holdTarget) ? holdTarget.transform : null;
                if (!IsSabotaging) return null;
                if (_cachedIndex != TargetTaskIndex || _cachedTarget == null)
                {
                    _cachedIndex = TargetTaskIndex;
                    _cachedTarget = TaskManager.TaskAtSortedIndex(TargetTaskIndex)?.transform;
                }
                return _cachedTarget;
            }
        }

        private void Awake()
        {
            _animator = InfectedAnimatorResolver.Find(gameObject);
            _state = GetComponent<PlayerState>();
        }

        public static float GetReach(GameObject infected)
        {
            InfectedSabotage sabotage = infected != null ? infected.GetComponent<InfectedSabotage>() : null;
            return sabotage != null ? sabotage.MeasureArmReach() : SabotageReach;
        }

        public static bool IsWithinReach(Transform infected, EBoxInteraction box, float tolerance = 0f)
        {
            if (infected == null || box == null) return false;

            Vector3 bodyCenter = infected.position + Vector3.up;
            float bodyRadius = 0f;
            CharacterController body = infected.GetComponent<CharacterController>();
            if (body != null)
            {
                Vector3 scale = infected.lossyScale;
                bodyCenter = infected.TransformPoint(body.center);
                bodyRadius = body.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            }

            return box.IsWithinRange(bodyCenter, bodyRadius + GetReach(infected.gameObject) + tolerance);
        }

        public void PlayCameraSlimeThrow(Vector3 targetPosition)
        {
            Animator active = InfectedAnimatorResolver.Find(gameObject, true);
            if (active != null)
                active.SetTrigger(AnimThrowSlimeHash);
            StartCoroutine(AnimateCameraSlimeProjectile(active, targetPosition));
        }

        public void RequestBegin(GameTaskObject task)
        {
            int idx = TaskManager.SortedTaskIndex(task);
            if (idx < 0 || Object == null || !Object.IsValid) return;
            RPC_Begin(idx);
        }

        public void RequestCancel()
        {
            if (Object == null || !Object.IsValid) return;
            RPC_Cancel();
        }

        public void RequestHoldSwing(NetworkObject target)
        {
            if (target == null || !target.IsValid || Object == null || !Object.IsValid) return;
            _holdSwingRequested = true;
            RPC_BeginHoldSwing(target.Id);
        }

        public void RequestStopHoldSwing()
        {
            if (!_holdSwingRequested && !IsHoldSwinging) return;
            _holdSwingRequested = false;
            if (Object != null && Object.IsValid)
                RPC_StopHoldSwing();
        }

        public bool IsSabotagingTask(GameTaskObject task)
        {
            return IsSabotaging && task != null && TaskManager.SortedTaskIndex(task) == TargetTaskIndex;
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            if (IsHoldSwinging && (HoldSwingTimer.ExpiredOrNotRunning(Runner) || !CanHoldSwingAt(HoldTargetId)))
                StopHoldSwing();

            if (!IsSabotaging) return;

            TaskManager tasks = TaskManager.Instance;
            if (tasks == null || !tasks.CanInfectedCutEBox(TargetTaskIndex, Object))
            {
                Stop();
                return;
            }

            int swingsDue = Mathf.Min(SwingCount, Mathf.FloorToInt(Progress * SwingCount) + 1);
            while (SwingsDone < swingsDue)
            {
                SwingsDone++;
                Transform target = Target;
                if (target != null)
                    NoiseManager.Instance?.MakeNoise(target.position, swingNoiseRadius, NoiseType.GeneratorFail, Object.InputAuthority);
            }

            if (SabotageTimer.Expired(Runner))
            {
                int taskIndex = TargetTaskIndex;
                Stop();
                tasks.PerformEBoxCut(taskIndex, _state);
            }
        }

        public override void Render()
        {
            if (_animator != null)
                _animator.SetBool(AnimSabotagingHash, IsSwinging);
        }

        private float MeasureArmReach()
        {
            Animator active = InfectedAnimatorResolver.Find(gameObject, true);
            float scale = Mathf.Abs(transform.lossyScale.y);
            if (active == _reachAnimator && Mathf.Abs(scale - _reachScale) < 0.001f)
                return _cachedArmReach;

            _reachAnimator = active;
            _reachScale = scale;
            _cachedArmReach = SabotageReach * Mathf.Max(1f, scale);
            if (active == null || active.avatar == null || !active.avatar.isHuman)
                return _cachedArmReach;

            Transform upperArm = active.GetBoneTransform(HumanBodyBones.RightUpperArm);
            Transform forearm = active.GetBoneTransform(HumanBodyBones.RightLowerArm);
            Transform hand = active.GetBoneTransform(HumanBodyBones.RightHand);
            if (upperArm != null && forearm != null && hand != null)
            {
                float armLength = Vector3.Distance(upperArm.position, forearm.position)
                    + Vector3.Distance(forearm.position, hand.position);
                _cachedArmReach = Mathf.Max(_cachedArmReach, armLength + 0.1f * scale);
            }
            return _cachedArmReach;
        }

        private IEnumerator AnimateCameraSlimeProjectile(Animator active, Vector3 targetPosition)
        {
            // 0.55s windup + 0.25s flight matches Host CameraSlimeImpactSeconds (0.8s).
            yield return new WaitForSeconds(0.55f);

            Transform hand = FindRightHand(active);
            Vector3 start = hand != null ? hand.position
                : transform.position + Vector3.up * 1.5f + transform.forward * 0.4f;

            Material material = InfectedAbilityVisuals.CreateMaterial(new Color(0.28f, 0.62f, 0.12f));
            GameObject blob = CreateSlimeSphere("Camera slime projectile", material, 0.18f);

            const float flightSeconds = 0.25f;
            float arcHeight = Mathf.Clamp(Vector3.Distance(start, targetPosition) * 0.12f, 0.3f, 1f);
            Vector3 previous = start;
            float elapsed = 0f;
            while (elapsed < flightSeconds)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / flightSeconds);
                Vector3 position = Vector3.Lerp(start, targetPosition, t) + Vector3.up * (4f * arcHeight * t * (1f - t));
                Vector3 velocity = position - previous;
                if (velocity.sqrMagnitude > 0.000001f)
                    blob.transform.rotation = Quaternion.LookRotation(velocity);
                blob.transform.localScale = new Vector3(0.16f, 0.16f, Mathf.Lerp(0.18f, 0.3f, Mathf.Sin(t * Mathf.PI)));
                blob.transform.position = position;
                previous = position;
                yield return null;
            }

            Vector3 impactDirection = (targetPosition - previous).sqrMagnitude > 0.000001f
                ? (targetPosition - previous).normalized
                : transform.forward;
            Destroy(blob);

            const int dropletCount = 6;
            GameObject[] droplets = new GameObject[dropletCount];
            Vector3[] velocities = new Vector3[dropletCount];
            for (int i = 0; i < dropletCount; i++)
            {
                droplets[i] = CreateSlimeSphere("Camera slime droplet", material, Random.Range(0.03f, 0.06f));
                droplets[i].transform.position = targetPosition;
                velocities[i] = (-impactDirection + Random.insideUnitSphere * 0.9f).normalized * Random.Range(1.2f, 2.4f);
            }

            elapsed = 0f;
            const float splashSeconds = 0.45f;
            while (elapsed < splashSeconds)
            {
                elapsed += Time.deltaTime;
                for (int i = 0; i < dropletCount; i++)
                {
                    velocities[i] += Physics.gravity * Time.deltaTime;
                    droplets[i].transform.position += velocities[i] * Time.deltaTime;
                }
                yield return null;
            }

            for (int i = 0; i < dropletCount; i++) Destroy(droplets[i]);
            Destroy(material);
        }

        private static Transform FindRightHand(Animator animator)
        {
            if (animator == null) return null;
            if (animator.avatar != null && animator.avatar.isHuman)
                return animator.GetBoneTransform(HumanBodyBones.RightHand);
            // Generic Mixamo rigs lack HumanBodyBones, so fall back to bone name suffix.
            foreach (Transform bone in animator.GetComponentsInChildren<Transform>())
            {
                if (bone.name.EndsWith(":RightHand", StringComparison.Ordinal))
                    return bone;
            }
            return null;
        }

        private static GameObject CreateSlimeSphere(string name, Material material, float size)
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = name;
            sphere.layer = 2;
            Collider col = sphere.GetComponent<Collider>();
            if (col != null) Destroy(col);
            sphere.transform.localScale = Vector3.one * size;
            Renderer rend = sphere.GetComponent<Renderer>();
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.sharedMaterial = material;
            return sphere;
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_Begin(int taskIndex)
        {
            if (IsSabotaging || TaskManager.Instance == null) return;
            if (!TaskManager.Instance.CanInfectedCutEBox(taskIndex, Object)) return;

            TargetTaskIndex = taskIndex;
            SwingsDone = 0;
            SabotageTimer = TickTimer.CreateFromSeconds(Runner, Duration);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_Cancel() => Stop();

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_BeginHoldSwing(NetworkId targetId)
        {
            if (IsSabotaging || !CanHoldSwingAt(targetId)) return;
            HoldTargetId = targetId;
            HoldSwingTimer = TickTimer.CreateFromSeconds(Runner, HoldSwingMaxSeconds);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_StopHoldSwing() => StopHoldSwing();

        private bool CanHoldSwingAt(NetworkId targetId)
        {
            if (_state == null || !_state.IsInfected || _state.IsIncapacitated) return false;
            InfectedController controller = GetComponent<InfectedController>();
            if (controller != null && controller.IsStunned) return false;
            if (!Runner.TryFindObject(targetId, out NetworkObject target)) return false;
            return (target.transform.position - transform.position).sqrMagnitude
                <= HoldSwingMaxDistance * HoldSwingMaxDistance;
        }

        private void StopHoldSwing()
        {
            HoldTargetId = default;
            HoldSwingTimer = default;
        }

        private void Stop()
        {
            TargetTaskIndex = -1;
            SwingsDone = 0;
            SabotageTimer = default;
        }
    }
}
