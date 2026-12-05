using UnityEngine;
using OUTBREAK.Game;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    public class SterileGlovesBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_gloves";
        public string ItemId => ItemIdValue;

        public const float RepairSpeedBonus = 0.30f;

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            var playerState = user.GetComponent<PlayerState>() ?? user.GetComponentInChildren<PlayerState>();
            if (playerState == null)
            {
                Debug.LogWarning("[SterileGlovesBehavior] Không tìm thấy PlayerState trên Player!");
                return false;
            }

            if (playerState.HasGlovesEquipped)
            {
                ItemToastNotificationUI.ShowNotification("Sterile Gloves are already equipped!");
                return false;
            }

            bool equipped = playerState.EquipGloves();
            if (!equipped) return false;

            PlayEquipSFX(user);
            StatusBuffHUD.TriggerGlovesBuff();

            string toastMsg = "Equipped Sterile Gloves! (+30% Repair Speed)";
            ItemToastNotificationUI.ShowNotification(toastMsg);
            ItemToastNotificationUI.ShowToast(toastMsg, itemData != null ? itemData.icon : null);

            Debug.Log($"[SterileGlovesBehavior] {user.name} đã đeo Găng Tay Tiệt Trùng thành công!");
            return true;
        }

        public static bool HasGloves(PlayerState state)
        {
            return state != null && (bool)state.HasGlovesEquipped;
        }

        public static bool HasGloves(PlayerController player)
        {
            if (player == null) return false;
            var state = player.GetComponent<PlayerState>();
            return HasGloves(state);
        }

        public static bool ShouldMuteRepairNoise(bool anyRepairerHasGloves)
        {
            return anyRepairerHasGloves;
        }

        public static void ConsumeGloves(PlayerState state)
        {
            if (state != null && state.HasGlovesEquipped)
            {
                state.ConsumeGloves();
            }
        }

        private void PlayEquipSFX(GameObject user)
        {
            var audioSource = user.GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = user.AddComponent<AudioSource>();
                audioSource.spatialBlend = 1f;
                audioSource.maxDistance = 15f;
            }

            var clip = Resources.Load<AudioClip>("Audio/EquipGloves")
                       ?? Resources.Load<AudioClip>("Dùng Băng Gạc");
            if (clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
