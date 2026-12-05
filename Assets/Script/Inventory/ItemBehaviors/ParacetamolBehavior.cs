using UnityEngine;
using OUTBREAK.Game;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    public class ParacetamolBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_paracetamol";
        public string ItemId => ItemIdValue;

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            var playerState = user.GetComponent<PlayerState>() ?? user.GetComponentInChildren<PlayerState>();
            if (playerState == null) return false;

            int currentFeverLevel = playerState.GetTemporaryLevel(TemporaryStatusEffect.Fever);
            bool hasFever = playerState.HasTemporaryStatus(TemporaryStatusEffect.Fever) || currentFeverLevel > 0;

            if (!hasFever)
            {
                ItemToastNotificationUI.ShowNotification("Body temperature is normal, no Paracetamol needed!");
                return false;
            }

            playerState.ReduceFever(2);

            PlayPillSFX(user);

            string toastMsg = "Took Paracetamol! (-2 Fever stages, reduced stamina drain)";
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
