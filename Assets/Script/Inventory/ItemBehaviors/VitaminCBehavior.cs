using UnityEngine;
using OUTBREAK.Game;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    /// <summary>
    /// Hành vi sử dụng Lọ Thuốc Vitamin C (Status_ImmunityBoost / item_vitamin_c).
    /// - Hồi 20 HP và giảm 30 điểm phơi nhiễm vi-rút.
    /// - Kích hoạt Buff Tăng Đề Kháng (Immunity Boost - giảm 50% tỉ lệ lây nhiễm & giảm 60% sát thương DOT) kéo dài trong 3 phút (180s).
    /// - Hiển thị Toast thông báo nổi và kích hoạt dải Status Buff HUD đếm ngược 180s.
    /// </summary>
    public class VitaminCBehavior : IItemBehavior
    {
        public const string ItemIdValue = "Status_ImmunityBoost";
        private readonly string _customId;

        public VitaminCBehavior(string customId = ItemIdValue)
        {
            _customId = customId;
        }

        public string ItemId => _customId;

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            var playerState = user.GetComponent<PlayerState>() ?? user.GetComponentInChildren<PlayerState>();
            if (playerState == null) return false;

            // 1. Hồi phục nhẹ 20 HP và giảm 30 phơi nhiễm mầm bệnh
            if (playerState.DamagePercentage > 0f)
            {
                playerState.DamagePercentage = Mathf.Max(0f, playerState.DamagePercentage - 20f);
            }
            playerState.ReduceInfectionExposure(30f);

            // 2. Thêm Buff vào PlayerStatusManager
            var statusManager = user.GetComponent<PlayerStatusManager>() ?? user.GetComponentInChildren<PlayerStatusManager>();
            if (statusManager != null && statusManager.allStatuses != null)
            {
                var immData = statusManager.allStatuses.Find(x => x.statusId.ToLower().Contains("immunity"));
                if (immData != null)
                {
                    statusManager.AddStatus(immData);
                }
            }

            // 3. Kích hoạt dải Status Buff HUD đếm ngược 180s (3 phút)
            StatusBuffHUD.TriggerImmunityBuff(180f);

            PlayPillSFX(user);

            string toastMsg = "+ Đã dùng Vitamin C! (Tăng 50% đề kháng, chống lây nhiễm 3 phút)";
            ItemToastNotificationUI.ShowNotification(toastMsg, Color.green);
            ItemToastNotificationUI.ShowToast(toastMsg, itemData != null ? itemData.icon : null);

            return true;
        }

        private void PlayPillSFX(GameObject user)
        {
            var audioSource = user.GetComponent<AudioSource>();
            if (audioSource == null) audioSource = user.AddComponent<AudioSource>();

            var clip = Resources.Load<AudioClip>("Audio/Pills") 
                    ?? Resources.Load<AudioClip>("Audio/Medkit") 
                    ?? Resources.Load<AudioClip>("Dùng Băng Gạc");

            if (clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
