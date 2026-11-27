using UnityEngine;
using OUTBREAK.Game;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    /// <summary>
    /// Hành vi sử dụng Hộp Cứu Thương (item_medkit).
    /// Hồi 40% thể trạng, hồi 20 stamina, cầm máu và xóa debuff Bleeding.
    /// </summary>
    public class MedkitBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_medkit";
        public string ItemId => ItemIdValue;

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            var playerState = user.GetComponent<PlayerState>() ?? user.GetComponentInChildren<PlayerState>();
            if (playerState == null) return false;

            // Điều kiện: Chỉ dùng khi có tổn thương (DamagePercentage > 0) hoặc đang bị Bleeding
            bool isBleeding = playerState.CurrentDisease == DiseaseType.Bleeding;
            bool isInjured = playerState.DamagePercentage > 0.01f;

            if (!isInjured && !isBleeding)
            {
                ItemToastNotificationUI.ShowNotification("Health is full (100%) and not bleeding!");
                return false;
            }

            // Hồi phục 40% sát thương nhận vào và tự động cầm máu qua HealWithMedkit
            playerState.HealWithMedkit(40f);

            // Hồi thêm 20 Thể Lực (Stamina)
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
