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
        private void BeginFeverCast(float yaw, float pitch)
        {
            SelectedAbility = InfectedAbilitySelection.None;
            FeverReadyTimer = default;
            FeverCooldownTimer = TickTimer.CreateFromSeconds(Runner, feverCooldown);
            FeverCastYaw = yaw;
            FeverCastPitch = pitch;
            FeverCasting = true;
            FeverAttackHeld = true;
            FeverCastTimer = TickTimer.CreateFromSeconds(Runner, feverReleaseDelay);
            RPC_PlayAbilityAnimation(2);
        }

        private void TickFeverCast()
        {
            if (!FeverCasting || !FeverCastTimer.ExpiredOrNotRunning(Runner)) return;
            FeverCasting = false;
            FeverCastTimer = default;
            FireFeverProjectile(FeverCastYaw, FeverCastPitch);
        }

        private void CancelFeverCast()
        {
            FeverCasting = false;
            FeverCastTimer = default;
        }

        private void FireFeverProjectile(float yaw, float pitch)
        {
            CharacterController body = GetComponent<CharacterController>();
            Vector3 facing = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            float bodyRadius = body != null
                ? body.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z))
                : 0.45f;
            Vector3 bodyCenter = body != null ? transform.TransformPoint(body.center) : transform.position + Vector3.up * 0.55f;
            FeverPosition = bodyCenter + Vector3.up * 0.35f
                + facing * (bodyRadius + feverProjectileRadius + 0.08f)
                + Quaternion.Euler(0f, yaw, 0f) * Vector3.right * 0.18f;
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
                if (feverDamage > 0f)
                    target.ApplyDamageAndDisease(feverDamage, DiseaseType.None);
                target.ApplyFeverStrike();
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
            RenderInfectiousTrail();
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
            OutbreakDurationTimer = TickTimer.CreateFromSeconds(Runner, outbreakDuration);
            RPC_PlayAbilityAnimation(1);
            scentRadius = 45f;
            trailMarkerLifetime = 12f;
            _outbreakModifiersApplied = true;
            if (_stats == null) return;

            _stats.AddModifier(new StatModifier(OutbreakMoveId, StatType.MoveSpeed, outbreakMoveBonus));
            _stats.AddModifier(new StatModifier(OutbreakAttackSpeedId, StatType.AttackCooldown, -outbreakAttackCooldownReduction));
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
            scentRadius = 35f;
            trailMarkerLifetime = 8f;
            _outbreakModifiersApplied = false;
            OutbreakGauge = 0f;
            GaugeFarmTarget = -1;
            GaugeFarmPoints = 0;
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
                && target.Object != null && target.Object.IsValid && target.Runner == Runner
                && !target.IsIncapacitated
                && (target.CurrentRole == PlayerRole.Survivor || target.CurrentRole == PlayerRole.DCA);
        }

        private bool IsScentTarget(PlayerState target)
        {
            return target != null
                && target != _state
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
    }
}
