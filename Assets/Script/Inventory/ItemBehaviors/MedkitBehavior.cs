using UnityEngine;
using OUTBREAK.Game;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    public class MedkitBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_medkit";
        public string ItemId => ItemIdValue;

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            var playerState = user.GetComponent<PlayerState>() ?? user.GetComponentInChildren<PlayerState>();
            if (playerState == null) return false;

            bool isBleeding = playerState.CurrentDisease == DiseaseType.Bleeding;
            bool isInjured = playerState.DamagePercentage > 0.01f;

            if (!isInjured && !isBleeding)
            {
                ItemToastNotificationUI.ShowNotification("Health is full (100%) and not bleeding!");
                return false;
            }

            playerState.HealWithMedkit(40f);

            var stamina = user.GetComponent<PlayerStamina>() ?? user.GetComponentInChildren<PlayerStamina>();
            if (stamina != null) stamina.RestoreStamina(20f);

            PlayHealSFX(user);

            string toastMsg = "Used First Aid Kit! (-40% Damage, +20 Stamina, Bleeding stopped)";
            ItemToastNotificationUI.ShowNotification(toastMsg);
            ItemToastNotificationUI.ShowToast(toastMsg, itemData != null ? itemData.icon : null);

            return true;
        }

        private void PlayHealSFX(GameObject user)
        {
            var audioSource = user.GetComponent<AudioSource>();
            if (audioSource == null) audioSource = user.AddComponent<AudioSource>();

            var clip = Resources.Load<AudioClip>("Dùng Băng Gạc") ?? Resources.Load<AudioClip>("Audio/Medkit");
            if (clip != null) audioSource.PlayOneShot(clip);
        }
    }
}
