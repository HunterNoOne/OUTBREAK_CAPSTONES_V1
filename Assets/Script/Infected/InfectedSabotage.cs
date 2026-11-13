using System.Collections;
using Fusion;
using UnityEngine;
using OUTBREAK.Core;
using OUTBREAK.Game;
using Outbreak.Game;
using Outbreak.WireTask;

namespace Outbreak.Infected
{
    /// <summary>
    /// Infected giữ E để đập phá E-Box: Host đếm 3 nhát, mỗi nhát gây ồn.
    /// Trong lúc phá: đứng yên, thân quay vào hộp, camera xoay tự do để canh Survivor.
    /// Bị choáng / rời xa / thả E → huỷ, tiến độ về 0.
    /// </summary>
    public class InfectedSabotage : NetworkBehaviour
    {
        public const int SwingCount = 3;
        public const float SwingSeconds = 0.9f; // Khớp với speed của state "Sabotage" trong InfectedV2.controller
        public const float Duration = SwingCount * SwingSeconds;

        [SerializeField, Min(0f)] private float swingNoiseRadius = 20f;

        [Networked] public int TargetTaskIndex { get; set; } = -1;
        [Networked] private TickTimer SabotageTimer { get; set; }
        [Networked] private int SwingsDone { get; set; }

        // Đập theo thanh giữ E của vật khác (VD máy phát điện): chỉ là hình ảnh, vật đó tự xử lý kết quả
        [Networked] private NetworkId HoldTargetId { get; set; }
        [Networked] private TickTimer HoldSwingTimer { get; set; }
        private const float HoldSwingMaxSeconds = 6f;
        private const float HoldSwingMaxDistance = 5f;

        private static readonly int AnimSabotagingHash = Animator.StringToHash("Sabotaging");

        private Animator _animator;
        private PlayerState _state;
        private int _cachedIndex = -1;
        private Transform _cachedTarget;
        private bool _holdSwingRequested;

        public bool IsSabotaging => Object != null && Object.IsValid && TargetTaskIndex >= 0;

        public bool IsHoldSwinging => Object != null && Object.IsValid && HoldTargetId.IsValid;

        /// <summary>Đang vung đập bất kỳ thứ gì → đứng yên, quay thân vào mục tiêu, không đánh thường.</summary>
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

        /// <summary>Sải tay dự phòng khi rig chưa sẵn sàng, tính từ mép thân ở scale 1.</summary>
        public const float SabotageReach = 0.7f;

        private Animator _reachAnimator;
        private float _reachScale = -1f;
        private float _cachedArmReach;

        public static float GetReach(GameObject infected)
        {
            InfectedSabotage sabotage = infected != null ? infected.GetComponent<InfectedSabotage>() : null;
            return sabotage != null ? sabotage.MeasureArmReach() : SabotageReach;
        }

        private float MeasureArmReach()
        {
            Animator active = InfectedAnimatorResolver.Find(gameObject, true);
            // Root scale là giá trị đồng bộ qua mạng; đừng để tầm vươn đổi khi rig tải xong.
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

        /// <summary>Khoảng cách từ mép thân tới E-Box; hướng nhìn được kiểm tra ở detector.</summary>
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

        public int CurrentSwing => Mathf.Clamp(Mathf.FloorToInt(Progress * SwingCount) + 1, 1, SwingCount);

        /// <summary>Vật đang đập (để InfectedController quay thân vào).</summary>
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

        /// <summary>Chạy trên mọi client khi Host chấp nhận cú chọi vào camera.</summary>
        public void PlayCameraSlimeThrow(Vector3 targetPosition)
        {
            Animator active = InfectedAnimatorResolver.Find(gameObject, true);
            if (active != null)
                active.SetTrigger("ThrowSlime");
            StartCoroutine(AnimateCameraSlimeProjectile(active, targetPosition));
        }

        private IEnumerator AnimateCameraSlimeProjectile(Animator active, Vector3 targetPosition)
        {
            // Speed của state "Throw Slime" được InfectedV2AnimationSetup chỉnh để tay vung mạnh nhất ở 0.55s.
            yield return new WaitForSeconds(0.55f);

            Transform hand = FindRightHand(active);
            Vector3 start = hand != null ? hand.position
                : transform.position + Vector3.up * 1.5f + transform.forward * 0.4f;

            Material material = InfectedAbilityVisuals.CreateMaterial(new Color(0.28f, 0.62f, 0.12f));
            GameObject blob = CreateSlimeSphere("Camera slime projectile", material, 0.18f);

            // Bay vòng cung; tổng 0.55s + 0.25s khớp CameraSlimeImpactSeconds (0.8s) bên Host.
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
                // Kéo dài theo hướng bay cho ra dáng chất lỏng
                blob.transform.localScale = new Vector3(0.16f, 0.16f, Mathf.Lerp(0.18f, 0.3f, Mathf.Sin(t * Mathf.PI)));
                blob.transform.position = position;
                previous = position;
                yield return null;
            }
            Vector3 impactDirection = (targetPosition - previous).sqrMagnitude > 0.000001f
                ? (targetPosition - previous).normalized : transform.forward;
            Destroy(blob);

            // Văng vài giọt nhỏ ngược ra khỏi ống kính rồi rơi xuống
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

        /// <summary>Rig Infected V2 là Generic (Mixamo) nên không có GetBoneTransform; tìm theo tên xương.</summary>
        private static Transform FindRightHand(Animator animator)
        {
            if (animator == null) return null;
            if (animator.avatar != null && animator.avatar.isHuman)
                return animator.GetBoneTransform(HumanBodyBones.RightHand);
            foreach (Transform bone in animator.GetComponentsInChildren<Transform>())
                if (bone.name.EndsWith(":RightHand", System.StringComparison.Ordinal))
                    return bone;
            return null;
        }

        private static GameObject CreateSlimeSphere(string name, Material material, float size)
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = name;
            sphere.layer = 2;
            Collider collider = sphere.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            sphere.transform.localScale = Vector3.one * size;
            Renderer renderer = sphere.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.sharedMaterial = material;
            return sphere;
        }

        // ── Local (InputAuthority) ────────────────────────────────────────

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
            // Thả E sớm trước khi Host xác nhận vẫn phải báo dừng
            if (!_holdSwingRequested && !IsHoldSwinging) return;
            _holdSwingRequested = false;
            if (Object != null && Object.IsValid)
                RPC_StopHoldSwing();
        }

        public bool IsSabotagingTask(GameTaskObject task)
        {
            return IsSabotaging && task != null && TaskManager.SortedTaskIndex(task) == TargetTaskIndex;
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
        private void RPC_Cancel()
        {
            Stop();
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_BeginHoldSwing(NetworkId targetId)
        {
            if (IsSabotaging || !CanHoldSwingAt(targetId)) return;
            HoldTargetId = targetId;
            HoldSwingTimer = TickTimer.CreateFromSeconds(Runner, HoldSwingMaxSeconds);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_StopHoldSwing()
        {
            StopHoldSwing();
        }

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

        // ── Host ──────────────────────────────────────────────────────────

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            // Mất tín hiệu thả E (đổi mục tiêu, rớt mạng...) → tự dừng sau tối đa vài giây
            if (IsHoldSwinging && (HoldSwingTimer.ExpiredOrNotRunning(Runner) || !CanHoldSwingAt(HoldTargetId)))
                StopHoldSwing();

            if (!IsSabotaging) return;

            TaskManager tasks = TaskManager.Instance;
            if (tasks == null || !tasks.CanInfectedCutEBox(TargetTaskIndex, Object))
            {
                Stop();
                return;
            }

            // Mỗi nhát đập gây ồn → Survivor nghe thấy mà chạy tới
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

        private void Stop()
        {
            TargetTaskIndex = -1;
            SwingsDone = 0;
            SabotageTimer = default;
        }

        // ── All clients ───────────────────────────────────────────────────

        public override void Render()
        {
            if (_animator != null)
                _animator.SetBool(AnimSabotagingHash, IsSwinging);
            // Góc nhìn lúc đập do PlayerCamera giữ suốt thời gian IsSwinging
        }
    }
}
