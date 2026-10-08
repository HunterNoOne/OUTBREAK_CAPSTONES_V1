using UnityEngine;
using OUTBREAK.Game;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    /// <summary>
    /// Hành vi sử dụng Thuốc An Thần Liều Cao (item_sedative).
    /// Giảm 60 điểm Hoảng loạn (Frenzy), cấp buff Bình Tĩnh 30s giúp ổn định tâm lý và dễ căn Skill Check.
    /// </summary>
    public class SedativeBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_sedative";
        public string ItemId => ItemIdValue;

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            var playerState = user.GetComponent<PlayerState>() ?? user.GetComponentInChildren<PlayerState>();
            if (playerState == null) return false;

            // Kích hoạt buff an thần: CalmTimer = 30s và giảm 60 điểm FrenzyMeter
            playerState.ApplySedative(30f);

            // Kích hoạt dải Status Buff HUD hiển thị đếm ngược 30s
            StatusBuffHUD.TriggerSedativeBuff(30f);

            PlaySedativeSFX(user);

            string toastMsg = "Đã uống Thuốc An Thần! (-60 Hoảng loạn, Ổn định tâm lý 30s)";
            ItemToastNotificationUI.ShowNotification(toastMsg);
            ItemToastNotificationUI.ShowToast(toastMsg, itemData != null ? itemData.icon : null);

            return true;
        }

        private void PlaySedativeSFX(GameObject user)
        {
            var audioSource = user.GetComponent<AudioSource>();
            if (audioSource == null) audioSource = user.AddComponent<AudioSource>();

            var clip = Resources.Load<AudioClip>("Audio/Pills") ?? Resources.Load<AudioClip>("Dùng Băng Gạc");
            if (clip != null) audioSource.PlayOneShot(clip);
        }
    }
}
