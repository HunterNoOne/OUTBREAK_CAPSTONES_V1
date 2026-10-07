using UnityEngine;
using Outbreak.Inventory;
using OUTBREAK.Game;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    /// <summary>
    /// Hành vi kích hoạt của Ống Tiêm Adrenaline (item_adrenaline).
    /// Hồi 100% Stamina ngay lập tức, xóa trạng thái kiệt sức và phát âm thanh tiêm thuốc.
    /// Hiển thị Toast thông báo nổi và kích hoạt dải Status Buff HUD.
    /// </summary>
    public class AdrenalineBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_adrenaline";
        public string ItemId => ItemIdValue;

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            // 1. Kiểm tra tham chiếu quản lý thể lực
            var stamina = user.GetComponent<PlayerStamina>();
            var playerState = user.GetComponent<PlayerState>();

            if (stamina == null && playerState == null)
            {
                Debug.LogWarning("[AdrenalineBehavior] Không tìm thấy component thể lực trên Player!");
                return false;
            }

            // 2. Hồi phục ngay lập tức 100% thanh Stamina
            // 3. Xóa bỏ hoàn toàn trạng thái Kiệt Sức (IsExhausted = false)
            if (stamina != null)
            {
                stamina.ResetStamina();
            }

            if (playerState != null)
            {
                if (stamina != null)
                {
                    playerState.PublishStamina();
                }

                // Dọn dẹp trạng thái kiệt sức tạm thời nếu có
                if (playerState.HasTemporaryStatus(TemporaryStatusEffect.Exhaustion))
                {
                    playerState.ClearTemporaryStatus(TemporaryStatusEffect.Exhaustion);
                }
            }

            // Kích hoạt buff Adrenaline Rush nếu có trong cấu hình item
            var statusManager = user.GetComponent<PlayerStatusManager>();
            if (statusManager != null && itemData != null && itemData.effects != null)
            {
                for (int i = 0; i < itemData.effects.Count; i++)
                {
                    itemData.effects[i]?.ApplyEffect(user);
                }
            }

            // 4. Phát SFX tiêm thuốc
            PlayInjectionSFX(user);

            // 5. Kích hoạt Status Buff HUD ngay lập tức
            StatusBuffHUD.TriggerAdrenalineBuff(10f);

            // 6. Hiển thị Toast thông báo nổi tức thì
            string toastMsg = "Đã tiêm Ống Tiêm Adrenaline! (+100% Thể Lực)";
            ItemToastNotificationUI.ShowNotification(toastMsg);
            ItemToastNotificationUI.ShowToast(toastMsg, itemData != null ? itemData.icon : null);

            Debug.Log($"[AdrenalineBehavior] {user.name} đã dùng Adrenaline: Đầy 100% Stamina, xóa kiệt sức!");
            return true;
        }

        private void PlayInjectionSFX(GameObject user)
        {
            var audioSource = user.GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = user.AddComponent<AudioSource>();
                audioSource.spatialBlend = 1f;
                audioSource.maxDistance = 15f;
            }

            var clip = Resources.Load<AudioClip>("Audio/Injection")
                       ?? Resources.Load<AudioClip>("Dùng Băng Gạc");
            if (clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
