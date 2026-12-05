using UnityEngine;
using OUTBREAK.Game;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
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

            if (playerState.DamagePercentage > 0f)
            {
                playerState.DamagePercentage = Mathf.Max(0f, playerState.DamagePercentage - 20f);
            }
            playerState.ReduceInfectionExposure(30f);

            var statusManager = user.GetComponent<PlayerStatusManager>() ?? user.GetComponentInChildren<PlayerStatusManager>();
            if (statusManager != null && statusManager.allStatuses != null)
            {
                var immData = statusManager.allStatuses.Find(x => x.statusId.ToLower().Contains("immunity"));
                if (immData != null)
                {
                    statusManager.AddStatus(immData);
                }
            }

            StatusBuffHUD.TriggerImmunityBuff(180f);

            PlayPillSFX(user);

            string toastMsg = "+ Used Vitamin C! (+50% Immunity, Infection resistance 3m)";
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
