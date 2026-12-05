using System.Collections.Generic;
using UnityEngine;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    public class WalkingStickBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_walking_stick";
        public string ItemId => ItemIdValue;

        public const float AttackRange = 2.5f;
        public const float AttackRadius = 0.5f;
        public const float StaminaCost = 35f;
        public const float AttackCooldownSeconds = 1.0f;
        public const float StunDuration = 1.0f;
        public const float DamageToInfected = 25f;

        private static readonly Dictionary<int, float> _nextAttackTimes = new Dictionary<int, float>();

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            int userId = user.GetInstanceID();
            float now = Time.time;
            var playerCtrl = user.GetComponent<PlayerController>() ?? user.GetComponentInChildren<PlayerController>();

            bool isAuthoritative = playerCtrl == null || playerCtrl.Object == null || !playerCtrl.Object.IsValid || playerCtrl.HasStateAuthority;
            if (!isAuthoritative)
            {
                return true;
            }

            if (_nextAttackTimes.TryGetValue(userId, out float nextTime) && now < nextTime)
            {
                float remain = Mathf.Max(0.1f, nextTime - now);
                if (playerCtrl == null || playerCtrl.HasInputAuthority)
                    ItemToastNotificationUI.ShowNotification($"Swing on cooldown ({remain:F1}s)!");
                return false;
            }

            var stamina = user.GetComponent<PlayerStamina>() ?? user.GetComponentInChildren<PlayerStamina>();
            if (stamina != null)
            {
                if (stamina.CurrentStamina < StaminaCost)
                {
                    if (playerCtrl == null || playerCtrl.HasInputAuthority)
                        ItemToastNotificationUI.ShowNotification("Not enough Stamina to swing (Requires 35 Stamina)!");
                    return false;
                }
                stamina.ConsumeStamina(StaminaCost);
            }

            _nextAttackTimes[userId] = now + AttackCooldownSeconds;

            if (playerCtrl != null)
            {
                playerCtrl.RPC_PlayWeaponAttack();
            }

            PlaySwingSFX(user);

            Vector3 origin = user.transform.position + Vector3.up * 1.5f;
            Vector3 forward = user.transform.forward;

            var pCam = user.GetComponent<PlayerCamera>() ?? user.GetComponentInChildren<PlayerCamera>();
            if (pCam != null)
            {
                if (playerCtrl != null && playerCtrl.HasInputAuthority && pCam.Camera != null)
                {
                    origin = pCam.Camera.transform.position;
                    forward = pCam.Camera.transform.forward;
                }
                else if (playerCtrl != null && playerCtrl.GetInput(out NetworkInputData netInput))
                {
                    Ray aimRay = pCam.GetAimRay(netInput.Yaw, netInput.Pitch);
                    origin = aimRay.origin;
                    forward = aimRay.direction;
                }
                else if (pCam.Camera != null && pCam.Camera.gameObject.activeInHierarchy)
                {
                    origin = pCam.Camera.transform.position;
                    forward = pCam.Camera.transform.forward;
                }
            }

            PhysicsScene physicsScene = user.scene.GetPhysicsScene();
            List<Collider> detectedColliders = new List<Collider>();
            RaycastHit[] sphereHits = new RaycastHit[32];
            int castCount = physicsScene.SphereCast(origin, AttackRadius, forward, sphereHits, AttackRange, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < castCount; i++)
            {
                Collider col = sphereHits[i].collider;
                if (col != null && !detectedColliders.Contains(col))
                    detectedColliders.Add(col);
            }

            Collider[] overlapCols = new Collider[32];
            int overlapCount = physicsScene.OverlapSphere(origin + forward * 0.8f, AttackRadius + 0.35f, overlapCols, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < overlapCount; i++)
            {
                Collider col = overlapCols[i];
                if (col != null && !detectedColliders.Contains(col))
                    detectedColliders.Add(col);
            }

            bool hitInfected = false;

            foreach (var col in detectedColliders)
            {
                if (col == null || col.transform == user.transform || col.transform.IsChildOf(user.transform)) continue;

                var targetPlayer = col.GetComponentInParent<PlayerController>();
                var targetInfectedCtrl = col.GetComponentInParent<Outbreak.Infected.InfectedController>();
                var targetState = col.GetComponentInParent<OUTBREAK.Game.PlayerState>();

                Vector3 hitPoint = col.ClosestPoint(origin);
                Vector3 knockDir = (hitPoint - user.transform.position).normalized;
                if (knockDir.sqrMagnitude < 0.01f) knockDir = forward;
                knockDir.y = 0.25f;

                if (targetInfectedCtrl != null && targetInfectedCtrl.gameObject != user)
                {
                    targetInfectedCtrl.ApplyKnockback(knockDir * 4.5f, StunDuration);
                    targetState?.ApplyInfectedDamage(DamageToInfected);
                    hitInfected = true;
                }
                else if (targetPlayer != null && targetPlayer.gameObject != user && targetState != null && targetState.IsInfected)
                {
                    targetPlayer.ApplyKnockback(knockDir * 4.5f, StunDuration);
                    targetState.ApplyInfectedDamage(DamageToInfected);
                    hitInfected = true;
                }

                if (hitInfected)
                {
                    PlayHitWoodSFX(user);
                    break;
                }
            }

            if (playerCtrl != null)
            {
                playerCtrl.RPC_NotifyAttackerHit(hitInfected);
            }
            else
            {
                if (hitInfected)
                    ItemToastNotificationUI.ShowNotification("💥 Swung the Wooden Stick and hit the target! Causes STUN for 1.0s!");
                else
                    ItemToastNotificationUI.ShowNotification("Swung the wooden stick (-35 Stamina)");
            }

            return true;
        }

        private void PlaySwingSFX(GameObject user)
        {
            var audioSource = user.GetComponent<AudioSource>();
            if (audioSource == null) return;
            var clip = Resources.Load<AudioClip>("Audio/Swing") ?? Resources.Load<AudioClip>("Audio/Melee");
            if (clip != null) audioSource.PlayOneShot(clip);
        }

        private void PlayHitWoodSFX(GameObject user)
        {
            var audioSource = user.GetComponent<AudioSource>();
            if (audioSource == null) return;
            var clip = Resources.Load<AudioClip>("Audio/WoodHit") ?? Resources.Load<AudioClip>("Dùng Băng Gạc");
            if (clip != null) audioSource.PlayOneShot(clip);
        }
    }
}
