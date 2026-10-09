using System.Collections.Generic;
using UnityEngine;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    /// <summary>
    /// Hành vi sử dụng Gậy Gỗ Phòng Vệ (item_walking_stick).
    /// Vũ khí cận chiến cầm tay:
    /// - Gây choáng (Stun) Infected trong 0.5 giây.
    /// - Thời gian hồi (Attack Cooldown) 1.0 giây giữa mỗi đòn đánh.
    /// - Tiêu hao 35 điểm Stamina của người vung gậy.
    /// </summary>
    public class WalkingStickBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_walking_stick";
        public string ItemId => ItemIdValue;

        public const float AttackRange = 2.0f;
        public const float AttackRadius = 0.45f;
        public const float StaminaCost = 35f;
        public const float AttackCooldownSeconds = 1.0f;
        public const float StunDuration = 0.5f;

        private static readonly Dictionary<int, float> _nextAttackTimes = new Dictionary<int, float>();

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            int userId = user.GetInstanceID();
            float now = Time.time;

            // 1. Kiểm tra Cooldown 1.0s giữa các đòn đánh
            if (_nextAttackTimes.TryGetValue(userId, out float nextTime) && now < nextTime)
            {
                float remain = Mathf.Max(0.1f, nextTime - now);
                ItemToastNotificationUI.ShowNotification($"Đang hồi vung gậy ({remain:F1}s)!");
                return false;
            }

            // 2. Kiểm tra và trừ 35 điểm Thể Lực (Stamina)
            var stamina = user.GetComponent<PlayerStamina>() ?? user.GetComponentInChildren<PlayerStamina>();
            if (stamina != null)
            {
                if (stamina.CurrentStamina < StaminaCost)
                {
                    ItemToastNotificationUI.ShowNotification("Không đủ Thể lực để vung gậy (Cần 35 Stamina)!");
                    return false;
                }
                stamina.ConsumeStamina(StaminaCost);
            }

            // Ghi nhận mốc hồi chiêu 1.0s
            _nextAttackTimes[userId] = now + AttackCooldownSeconds;

            // 3. Chơi animation vung vũ khí
            var playerCtrl = user.GetComponent<PlayerController>() ?? user.GetComponentInChildren<PlayerController>();
            if (playerCtrl != null)
            {
                playerCtrl.RPC_PlayWeaponAttack();
            }

            PlaySwingSFX(user);

            // 4. Quét SphereCast cự ly 2.0m phía trước mặt
            Transform camT = Camera.main != null ? Camera.main.transform : user.transform;
            Vector3 origin = camT.position;
            Vector3 forward = camT.forward;

            RaycastHit[] hits = Physics.SphereCastAll(origin, AttackRadius, forward, AttackRange, ~0, QueryTriggerInteraction.Ignore);
            bool hitInfected = false;

            foreach (var h in hits)
            {
                if (h.collider == null || h.collider.gameObject == user) continue;

                var targetPlayer = h.collider.GetComponentInParent<PlayerController>();
                var targetInfectedCtrl = h.collider.GetComponentInParent<Outbreak.Infected.InfectedController>();
                var targetState = h.collider.GetComponentInParent<OUTBREAK.Game.PlayerState>();

                Vector3 knockDir = (h.point - user.transform.position).normalized;
                if (knockDir.sqrMagnitude < 0.01f) knockDir = forward;
                knockDir.y = 0.2f;

                if (targetInfectedCtrl != null)
                {
                    targetInfectedCtrl.ApplyKnockback(knockDir * 4f, StunDuration);
                    hitInfected = true;
                }
                else if (targetPlayer != null && targetState != null && targetState.IsInfected)
                {
                    targetPlayer.ApplyKnockback(knockDir * 4f, StunDuration);
                    hitInfected = true;
                }

                if (hitInfected)
                {
                    PlayHitWoodSFX(user);
                    break;
                }
            }

            if (hitInfected)
            {
                ItemToastNotificationUI.ShowNotification("💥 Đã vung Gậy Gỗ trúng đích! Gây CHOÁNG 0.5s!");
            }
            else
            {
                ItemToastNotificationUI.ShowNotification("Vung gậy phòng vệ (-35 Stamina)");
            }

            return true;
        }

        private void PlaySwingSFX(GameObject user)
        {
            var audioSource = user.GetComponent<AudioSource>() ?? user.AddComponent<AudioSource>();
            var clip = Resources.Load<AudioClip>("Audio/Swing") ?? Resources.Load<AudioClip>("Audio/Melee");
            if (clip != null) audioSource.PlayOneShot(clip);
        }

        private void PlayHitWoodSFX(GameObject user)
        {
            var audioSource = user.GetComponent<AudioSource>() ?? user.AddComponent<AudioSource>();
            var clip = Resources.Load<AudioClip>("Audio/WoodHit") ?? Resources.Load<AudioClip>("Dùng Băng Gạc");
            if (clip != null) audioSource.PlayOneShot(clip);
        }
    }
}
