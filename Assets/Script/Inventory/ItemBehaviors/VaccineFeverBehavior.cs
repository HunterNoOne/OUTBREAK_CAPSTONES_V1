using UnityEngine;
using OUTBREAK.Game;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    /// <summary>
    /// Hành vi sử dụng Ống Tiêm Hạ Sốt (item_vaccine_fever).
    /// Xóa ngay lập tức mọi cấp độ Cơn Sốt (Fever), đưa thể lực và tiêu hao Stamina về bình thường.
    /// </summary>
    public class VaccineFeverBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_vaccine_fever";
        public string ItemId => ItemIdValue;

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            var playerState = user.GetComponent<PlayerState>() ?? user.GetComponentInChildren<PlayerState>();
            if (playerState == null) return false;

            // Kiểm tra trạng thái sốt
            bool isFeverish = playerState.HasTemporaryStatus(TemporaryStatusEffect.Fever) 
                              || playerState.GetTemporaryLevel(TemporaryStatusEffect.Fever) > 0;

            // Xóa sạch toàn bộ cấp độ Cơn Sốt nếu đang bị sốt
            if (isFeverish)
            {
                playerState.ClearTemporaryStatus(TemporaryStatusEffect.Fever);
            }

            var statusMgr = user.GetComponent<PlayerStatusManager>() ?? user.GetComponentInChildren<PlayerStatusManager>();
            if (statusMgr != null)
            {
                statusMgr.ClearNegativeStatuses();
            }

            // Hồi phục 25 điểm Thể lực (Stamina)
            var stamina = user.GetComponent<PlayerStamina>() ?? user.GetComponentInChildren<PlayerStamina>();
            if (stamina != null) stamina.RestoreStamina(25f);

            // Kích hoạt dải Status Buff HUD đếm ngược 60s
            StatusBuffHUD.TriggerFeverReliefBuff(60f);

            PlayInjectionSFX(user);

            string toastMsg = isFeverish 
                ? "+ Đã tiêm Ống Tiêm Hạ Sốt! (Xóa sạch Cơn Sốt, Ổn định thân nhiệt 60s, +25 Thể Lực)"
                : "+ Đã tiêm Ống Tiêm Hạ Sốt! (Ổn định thân nhiệt & phòng ngừa sốt 60s, +25 Thể Lực)";

            ItemToastNotificationUI.ShowNotification(toastMsg, Color.green);
            ItemToastNotificationUI.ShowToast(toastMsg, itemData != null ? itemData.icon : null);

            return true;
        }

        private void PlayInjectionSFX(GameObject user)
        {
            var audioSource = user.GetComponent<AudioSource>();
            if (audioSource == null) audioSource = user.AddComponent<AudioSource>();

            var clip = Resources.Load<AudioClip>("Audio/Injection") ?? Resources.Load<AudioClip>("Dùng Băng Gạc");
            if (clip != null) audioSource.PlayOneShot(clip);
        }
    }
}
