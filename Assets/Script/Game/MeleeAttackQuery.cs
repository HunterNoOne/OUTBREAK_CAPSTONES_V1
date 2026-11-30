using System.Collections.Generic;
using OUTBREAK.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OUTBREAK.Game
{
    /// <summary>World-space reach measured from the front of the body, shared by both infected prefabs.</summary>
    public static class MeleeAttackQuery
    {
        public static Vector3 GetOrigin(Transform attacker, Vector3 forward, Transform attackPoint = null)
        {
            if (attackPoint != null) return attackPoint.position;
            CharacterController body = attacker.GetComponent<CharacterController>();
            if (body == null) return attacker.position + Vector3.up;
            Vector3 scale = attacker.lossyScale;
            float radius = body.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            return attacker.TransformPoint(body.center) + forward * radius;
        }

        public static bool IsWithinCone(Vector3 attacker, Vector3 forward, Vector3 target, float angle)
        {
            Vector3 direction = target - attacker;
            direction.y = 0f;
            forward.y = 0f;
            return direction.sqrMagnitude < 0.001f
                || Vector3.Angle(forward, direction) <= angle * 0.5f;
        }

        public static bool HasLineOfSight(PhysicsScene scene, Vector3 origin, Vector3 point, int playerMask,
            Transform attackerRoot = null, Transform targetRoot = null)
        {
            Vector3 delta = point - origin;
            float distance = delta.magnitude;
            if (distance < 0.001f) return true;

            int blockers = Physics.DefaultRaycastLayers & ~playerMask & ~(1 << 5);
            RaycastHit[] hits = new RaycastHit[16];
            int hitCount = scene.Raycast(origin, delta / distance, hits, distance, blockers, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hitCount; i++)
            {
                Transform hitTransform = hits[i].transform;
                if (hitTransform == null) continue;
                if (attackerRoot != null && (hitTransform == attackerRoot || hitTransform.IsChildOf(attackerRoot))) continue;
                if (targetRoot != null && (hitTransform == targetRoot || hitTransform.IsChildOf(targetRoot))) continue;
                return false;
            }

            return true;
        }

        public static int IncludeLocalPlayerLayer(int playerMask)
        {
            int mask = playerMask != 0 ? playerMask : ~0;
            int localPlayerLayer = LayerMask.NameToLayer("LocalPlayer");
            if (localPlayerLayer >= 0)
            {
                mask |= 1 << localPlayerLayer;
            }
            return mask;
        }

        public static bool Resolve(PlayerState attacker, PlayerStats stats, CombatProfile profile,
            Vector3 origin, Vector3 forward, float reach, int playerMask,
            InfectedAbilityController abilities, float fallbackDamage = 20f)
        {
            if (attacker == null || !attacker.HasStateAuthority || attacker.IsIncapacitated) return false;
            PhysicsScene scene = attacker.gameObject.scene.GetPhysicsScene();
            Collider[] colliders = new Collider[128];
            int queryMask = IncludeLocalPlayerLayer(playerMask);
            int count = scene.OverlapSphere(origin, reach, colliders, queryMask, QueryTriggerInteraction.Ignore);
            var processed = new HashSet<PlayerState>();
            bool hitAny = false;
            float angle = profile != null ? profile.attackAngle : 120f;
            Vector3 bodyCenter = attacker.GetComponent<CharacterController>() is CharacterController body
                ? attacker.transform.TransformPoint(body.center) : attacker.transform.position + Vector3.up;

            for (int i = 0; i < count; i++)
            {
                Collider collider = colliders[i];
                PlayerState target = collider.GetComponentInParent<PlayerState>();
                if (target == null || target == attacker || target.Object == null || !target.Object.IsValid
                    || target.Runner != attacker.Runner || processed.Contains(target)) continue;
                bool canHit = profile != null ? profile.CanHitRole(target.CurrentRole)
                    : target.IsSurvivor || target.IsDCA;
                bool inCone = IsWithinCone(attacker.transform.position, forward, target.transform.position, angle);
                bool hasLos = HasLineOfSight(scene, bodyCenter, collider.ClosestPoint(origin), queryMask, attacker.transform, target.transform);
                if (target.IsIncapacitated || !canHit || !inCone || !hasLos) continue;

                processed.Add(target);
                hitAny = true;
                bool lethal = profile == null || profile.isLethal;
                float damage = profile != null ? profile.damagePerHit : fallbackDamage;
                if (target.IsInfected && !attacker.IsInfected)
                {
                    float infectedDamage = profile != null ? profile.damageToInfected : fallbackDamage;
                    if (infectedDamage > 0f)
                        target.ApplyInfectedDamage(infectedDamage * (stats != null ? stats.DamageMultiplier : 1f));
                }
                else if (lethal && damage > 0f)
                {
                    bool wasDown = target.IsIncapacitated;
                    float hitDamage = damage;
                    if (attacker.IsInfected && abilities != null)
                        hitDamage = abilities.PrepareStrikeDamage(hitDamage);
                    DiseaseType disease = DiseaseType.None;
                    if (attacker.IsInfected)
                    {
                        float bleedChance = InfectedEvolutionTable.BleedChance(attacker.EvolutionStage);
                        if (UnityEngine.Random.value < bleedChance)
                            disease = DiseaseType.Bleeding;
                    }
                    else if (profile != null)
                    {
                        disease = profile.diseaseToApply;
                    }
                    target.ApplyDamageAndDisease(hitDamage * (stats != null ? stats.DamageMultiplier : 1f), disease, attacker.Object.InputAuthority);
                    if (attacker.IsInfected)
                    {
                        abilities?.ResolveStrike(target);
                        if (!wasDown && target.IsIncapacitated)
                            abilities?.NotifyTargetDowned(target);
                    }
                }
                if (attacker.IsInfected)
                {
                    attacker.AddEvolutionPoints(InfectedEvolutionTable.BitePoints);
                    target.ShowBiteHit();
                }
                else
                {
                    float force = profile != null ? profile.knockbackBaseForce : 5f;
                    if (lethal) force += target.DamagePercentage * 0.1f;
                    PlayerStats targetStats = target.GetComponent<PlayerStats>();
                    force *= targetStats != null ? targetStats.KnockbackReceived
                        : target.GetCurrentTierData(out _).knockbackReceivedMultiplier;
                    Vector3 direction = target.transform.position - attacker.transform.position;
                    direction.y = 0f;
                    direction = direction.sqrMagnitude > 0.001f ? direction.normalized : forward;
                    float stun = profile != null ? profile.stunDuration : 0.25f;
                    PlayerController survivorController = target.GetComponent<PlayerController>();
                    if (survivorController != null) survivorController.ApplyKnockback(direction * force, stun);
                    else target.GetComponent<Outbreak.Infected.InfectedController>()?.ApplyKnockback(direction * force, stun);
                }
            }
            abilities?.NotifyMeleeAttackResolved(hitAny);
            return hitAny;
        }
    }
}
