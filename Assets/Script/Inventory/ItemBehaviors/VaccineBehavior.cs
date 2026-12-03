using UnityEngine;
using OUTBREAK.Game;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    public class VaccineBehavior : IItemBehavior
    {
        private readonly string _targetItemId;
        public string ItemId => _targetItemId;

        public VaccineBehavior(string itemId = "item_vaccine_fever")
        {
            _targetItemId = itemId;
        }

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            var playerState = user.GetComponent<PlayerState>() ?? user.GetComponentInChildren<PlayerState>();
            if (playerState == null) return false;

            bool hasInfection = playerState.CurrentDisease != DiseaseType.None 
                             || playerState.InfectionExposure > 0.01f 
                             || playerState.InfectionLevel > 0 
                             || playerState.DamagePercentage > 0.01f;

            if (!hasInfection)
            {
                ItemToastNotificationUI.ShowNotification("Subject is completely healthy, vaccine injection not needed!");
                return false;
            }

            playerState.CureDisease(25f);
            playerState.ReduceInfectionExposure(40f);

            var statusMgr = user.GetComponent<PlayerStatusManager>() ?? user.GetComponentInChildren<PlayerStatusManager>();
            if (statusMgr != null) statusMgr.ClearNegativeStatuses();

            var stamina = user.GetComponent<PlayerStamina>() ?? user.GetComponentInChildren<PlayerStamina>();
            if (stamina != null) stamina.RestoreStamina(20f);

            PlayInjectionSFX(user);

            string toastMsg = "Injected Vaccine! (Virus suppressed, detoxified, restored stamina)";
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
