using UnityEngine;
using OUTBREAK.Game;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    /// <summary>
    /// Hành vi sử dụng Vỉ Thuốc Paracetamol (item_paracetamol).
    /// Thuốc hạ nhiệt nhanh: Uống vào giảm ngay lập tức 2 bậc Cơn Sốt (Fever).
    /// </summary>
    public class ParacetamolBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_paracetamol";
        public string ItemId => ItemIdValue;

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            var playerState = user.GetComponent<PlayerState>() ?? user.GetComponentInChildren<PlayerState>();
            if (playerState == null) return false;

            // Kiểm tra điều kiện: người chơi đang bị Cơn Sốt (Fever)
            int currentFeverLevel = playerState.GetTemporaryLevel(TemporaryStatusEffect.Fever);
            bool hasFever = playerState.HasTemporaryStatus(TemporaryStatusEffect.Fever) || currentFeverLevel > 0;

            if (!hasFever)
            {
                ItemToastNotificationUI.ShowNotification("Thân nhiệt bình thường, không cần uống Paracetamol!");
                return false;
            }

            // Giảm ngay lập tức 2 bậc Cơn Sốt
            playerState.ReduceFever(2);

            PlayPillSFX(user);

            string toastMsg = "Đã uống 1 viên Paracetamol! (-2 bậc Cơn Sốt, giảm tiêu hao thể lực)";
            ItemToastNotificationUI.ShowNotification(toastMsg);
            ItemToastNotificationUI.ShowToast(toastMsg, itemData != null ? itemData.icon : null);

            return true;
        }

        private void PlayPillSFX(GameObject user)
        {
            var audioSource = user.GetComponent<AudioSource>();
            if (audioSource == null) audioSource = user.AddComponent<AudioSource>();

            var clip = Resources.Load<AudioClip>("Audio/Pills") ?? Resources.Load<AudioClip>("Dùng Băng Gạc");
            if (clip != null) audioSource.PlayOneShot(clip);
        }
    }
}
