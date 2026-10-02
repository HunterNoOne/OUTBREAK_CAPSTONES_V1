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
