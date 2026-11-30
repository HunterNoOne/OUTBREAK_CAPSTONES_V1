using System;
using System.Collections.Generic;
using Fusion;
using OUTBREAK.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OUTBREAK.Game
{
    public sealed partial class InfectedAbilityController
    {

        private void UpdateTrailVisuals()
        {
            UpdatePassiveScent();
        }

        private ParalysisHandGlow _paralysisHandGlow;

        private void UpdateParalysisHandGlow()
        {
            if (VfxLibrary != null)
            {
                ClearParalysisHandGlow();
                return;
            }
            bool empowered = _state != null && _state.IsNetworkReady && _state.IsInfected
                && !_state.IsIncapacitated && ParalysisArmed;
            if (!empowered)
            {
                _paralysisHandGlow?.SetVisible(false);
                return;
            }

            PlayerController playerController = GetComponent<PlayerController>();
            Animator animator = playerController != null
                ? playerController.InfectedVisualAnimator
                : Outbreak.Infected.InfectedAnimatorResolver.Find(gameObject, true);
            if (animator == null) return;

            if (_paralysisHandGlow == null || _paralysisHandGlow.Animator != animator)
            {
                ClearParalysisHandGlow();
                _paralysisHandGlow = new ParalysisHandGlow(animator);
            }
            _paralysisHandGlow.SetVisible(true);
            _paralysisHandGlow.Refresh();
        }

        private void ClearParalysisHandGlow()
        {
            _paralysisHandGlow?.Dispose();
            _paralysisHandGlow = null;
        }
        private void EnsureHud()
        {
            if (_hud == null)
                _hud = InfectedAbilityHUD.Create(this, abilityHudPrefab);
        }

        private void EnsureEvolutionHud()
        {
            if (_evolutionHud != null || evolutionHudPrefab == null || _state == null)
                return;
            _evolutionHud = Instantiate(evolutionHudPrefab);
            _evolutionHud.name = "[Infected Evolution HUD]";
            _evolutionHud.Bind(_state);
        }

        private void EnsureSkillPickHud()
        {
            if (_skillPickHud != null || skillPickHudPrefab == null || _state == null)
                return;
            _skillPickHud = Instantiate(skillPickHudPrefab);
            _skillPickHud.name = "[Infected Skill Pick HUD]";
            _skillPickHud.Bind(_state);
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
                PlayRoleAnimation("FeverCast");
            else if (animationId == 3)
            {
                PlayRoleAnimation("Paralysis");
                if (VfxLibrary != null)
                    PlayVfxBurst(VfxLibrary.paralysisScream, transform.position + Vector3.up * 1.3f);
            }
            else if (animationId == 4)
                PlayRoleAnimation("Trail");
            else
                PlayRoleAnimation("Howl");
        }

        private void PlayRoleAnimation(string triggerName)
        {
            PlayerController controller = GetComponent<PlayerController>();
            if (controller != null)
            {
                if (triggerName == "Attack") controller.PlayRoleAttackAnimation();
                else if (triggerName == "FeverCast") controller.PlayRoleFeverCastAnimation();
                else if (triggerName == "Sniff") controller.PlayRoleSniffAnimation();
                else if (triggerName == "Paralysis") controller.PlayRoleParalysisAnimation();
                else if (triggerName == "Trail") controller.PlayRoleTrailAnimation();
                else controller.PlayRoleOutbreakAnimation();
                return;
            }

            Animator animator = Outbreak.Infected.InfectedAnimatorResolver.Find(gameObject, true);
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
                int zoneMask = MeleeAttackQuery.IncludeLocalPlayerLayer(1 << 3);
                int count = scene.OverlapSphere(transform.position, _radius, hits, zoneMask, QueryTriggerInteraction.Ignore);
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

        private sealed class ParalysisHandGlow
        {
            private readonly Material _material;
            private readonly List<GameObject> _roots = new();
            private readonly List<(Transform hand, Transform middle, Transform palm)> _palms = new();
            private readonly List<(LineRenderer line, Transform[] joints)> _fingers = new();

            public Animator Animator { get; }

            public ParalysisHandGlow(Animator animator)
            {
                Animator = animator;
                _material = InfectedAbilityVisuals.CreateMaterial(new Color(0.04f, 0.42f, 1f, 0.78f));
                AddHand("LeftHand");
                AddHand("RightHand");
            }

            private void AddHand(string side)
            {
                Transform hand = FindBone(Animator.transform, side);
                if (hand == null) return;

                GameObject root = new GameObject(side + " Paralysis Glow");
                root.layer = 2;
                root.transform.SetParent(hand, false);
                _roots.Add(root);

                GameObject palm = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                palm.name = "Blue Palm";
                palm.layer = 2;
                palm.transform.SetParent(root.transform, false);
                Vector3 scale = hand.lossyScale;
                palm.transform.localScale = new Vector3(
                    0.19f / Mathf.Max(0.001f, Mathf.Abs(scale.x)),
                    0.14f / Mathf.Max(0.001f, Mathf.Abs(scale.y)),
                    0.25f / Mathf.Max(0.001f, Mathf.Abs(scale.z)));
                Collider collider = palm.GetComponent<Collider>();
                if (collider != null)
                {
                    collider.enabled = false;
                    UnityEngine.Object.Destroy(collider);
                }
                Renderer renderer = palm.GetComponent<Renderer>();
                renderer.sharedMaterial = _material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;

                Transform middle = FindBone(hand, side + "Middle1");
                _palms.Add((hand, middle, palm.transform));
                foreach (string finger in new[] { "Thumb", "Index", "Middle", "Ring", "Pinky" })
                {
                    Transform first = FindBone(hand, side + finger + "1");
                    Transform second = FindBone(hand, side + finger + "2");
                    Transform third = FindBone(hand, side + finger + "3");
                    if (first == null || second == null || third == null) continue;

                    GameObject stroke = new GameObject(finger + " Blue Claw");
                    stroke.layer = 2;
                    stroke.transform.SetParent(root.transform, false);
                    LineRenderer line = stroke.AddComponent<LineRenderer>();
                    line.useWorldSpace = true;
                    line.positionCount = 4;
                    line.widthMultiplier = 0.035f;
                    line.sharedMaterial = _material;
                    line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    line.receiveShadows = false;
                    _fingers.Add((line, new[] { hand, first, second, third }));
                }
            }

            private static Transform FindBone(Transform root, string suffix)
            {
                foreach (Transform bone in root.GetComponentsInChildren<Transform>(true))
                    if (bone.name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) return bone;
                return null;
            }

            public void SetVisible(bool visible)
            {
                foreach (GameObject root in _roots)
                    if (root != null) root.SetActive(visible);
            }

            public void Refresh()
            {
                foreach (var (hand, middle, palm) in _palms)
                {
                    if (palm != null)
                        palm.position = middle != null
                            ? Vector3.Lerp(hand.position, middle.position, 0.5f)
                            : hand.position;
                }
                foreach (var (line, joints) in _fingers)
                {
                    if (line == null) continue;
                    for (int i = 0; i < joints.Length; i++)
                        line.SetPosition(i, joints[i].position);
                }
                float pulse = 0.7f + 0.15f * Mathf.Sin(Time.time * 8f);
                InfectedAbilityVisuals.SetColor(_material, new Color(0.05f, 0.4f, 1f, pulse));
            }

            public void Dispose()
            {
                foreach (GameObject root in _roots)
                    if (root != null) UnityEngine.Object.Destroy(root);
                if (_material != null) UnityEngine.Object.Destroy(_material);
            }
        }
    }
}
