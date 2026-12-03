using UnityEngine;
using OUTBREAK.Game;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    public class AdrenalineBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_adrenaline";
        public string ItemId => ItemIdValue;

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            var stamina = user.GetComponent<PlayerStamina>();
            var playerState = user.GetComponent<PlayerState>();

            if (stamina == null && playerState == null)
            {
                Debug.LogWarning("[AdrenalineBehavior] Không tìm thấy component thể lực trên Player!");
                return false;
            }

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

                if (playerState.HasTemporaryStatus(TemporaryStatusEffect.Exhaustion))
                {
                    playerState.ClearTemporaryStatus(TemporaryStatusEffect.Exhaustion);
                }
            }

            var statusManager = user.GetComponent<PlayerStatusManager>();
            if (statusManager != null && itemData != null && itemData.effects != null)
            {
                for (int i = 0; i < itemData.effects.Count; i++)
                {
                    itemData.effects[i]?.ApplyEffect(user);
                }
            }

            PlayInjectionSFX(user);
            StatusBuffHUD.TriggerAdrenalineBuff(10f);

            string toastMsg = "Injected Adrenaline Syringe! (+100% Stamina)";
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
