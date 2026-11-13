using UnityEngine;
using Outbreak.Inventory;
using OUTBREAK.Game;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    /// <summary>
    /// Hành vi của Găng Tay Tiệt Trùng (item_gloves).
    /// - Khi dùng từ túi đồ: Đeo lên tay, đồng bộ visual và trạng thái trang bị.
    /// - Khi sửa máy phát điện: Tăng 30% tốc độ sửa, triệt tiêu tiếng ồn, tiêu hao sau 1 máy hoàn tất.
    /// - Hiển thị Toast thông báo nổi và kích hoạt dải Status Buff HUD.
    /// </summary>
    public class SterileGlovesBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_gloves";
        public string ItemId => ItemIdValue;

        /// <summary>Tỉ lệ tăng thêm tốc độ sửa máy phát điện (30%).</summary>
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

            // Nếu người chơi đã đeo găng tay rồi thì không cho dùng đè để tránh lãng phí
            if (playerState.HasGlovesEquipped)
            {
                ItemToastNotificationUI.ShowNotification("Bạn đã đang đeo Găng Tay Tiệt Trùng rồi!");
                return false;
            }

            // Tiến hành đeo găng tay
            bool equipped = playerState.EquipGloves();
            if (!equipped) return false;

            // Phát âm thanh đeo găng tay
            PlayEquipSFX(user);

            // Kích hoạt Status Buff HUD ngay lập tức
            StatusBuffHUD.TriggerGlovesBuff();

            // Hiển thị Toast thông báo nổi tức thì
            string toastMsg = "Đã đeo Găng Tay Tiệt Trùng! (+30% Sửa máy)";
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
