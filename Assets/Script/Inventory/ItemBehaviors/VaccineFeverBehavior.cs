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

            // Kiểm tra điều kiện: chỉ dùng khi người chơi đang bị Cơn Sốt (Fever)
            bool isFeverish = playerState.HasTemporaryStatus(TemporaryStatusEffect.Fever) 
                              || playerState.GetTemporaryLevel(TemporaryStatusEffect.Fever) > 0;

            if (!isFeverish)
            {
                ItemToastNotificationUI.ShowNotification("Thân nhiệt bình thường, không cần tiêm hạ sốt!");
                return false;
            }

            // Xóa sạch toàn bộ cấp độ Cơn Sốt
            playerState.ClearTemporaryStatus(TemporaryStatusEffect.Fever);

            // Hồi phục 20 điểm Thể lực (Stamina)
            var stamina = user.GetComponent<PlayerStamina>() ?? user.GetComponentInChildren<PlayerStamina>();
            if (stamina != null) stamina.RestoreStamina(20f);

            PlayInjectionSFX(user);

            string toastMsg = "Đã tiêm Ống Tiêm Hạ Sốt! (Xóa sạch Cơn Sốt, +20 Thể Lực)";
            ItemToastNotificationUI.ShowNotification(toastMsg);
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
