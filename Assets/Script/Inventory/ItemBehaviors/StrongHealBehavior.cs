using System.Collections;
using UnityEngine;
using OUTBREAK.Game;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    /// <summary>
    /// Hành vi sử dụng Thuốc Chữa Trị Mạnh (item_strong_heal).
    /// Dược phẩm cấp cao nhất của hệ thống y tế trong OUTBREAK:
    /// 1. Hồi máu vượt ngưỡng: Hồi ngay lập tức 70 HP, bảo đảm hồi tối thiểu 50-55 HP kể cả khi dính debuff Infection cấp IV.
    /// 2. Buff Tái Tạo Sinh Học: Hồi liên tục +2 HP/s trong 15s (tổng +30 HP), triệt tiêu hoàn toàn hiệu ứng vệt dịch Infectious Trail.
    /// 3. Cầm máu và giảm 1 bậc Cơn Sốt (Fever).
    /// 4. Phát âm thanh dùng thuốc, bắn Toast xanh lá và kích hoạt Icon Buff đếm ngược 15s trên StatusBuffHUD.
    /// </summary>
    public class StrongHealBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_strong_heal";
        public string ItemId => ItemIdValue;

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            var playerState = user.GetComponent<PlayerState>() ?? user.GetComponentInChildren<PlayerState>();
            if (playerState == null) return false;

            // Kiểm tra trạng thái: chỉ cần có tổn thương, chảy máu, sốt hoặc nhiễm bệnh là dùng được
            bool isInjured = playerState.DamagePercentage > 0.01f;
            bool isBleeding = playerState.CurrentDisease == DiseaseType.Bleeding;
            bool hasFever = playerState.HasTemporaryStatus(TemporaryStatusEffect.Fever) || playerState.GetTemporaryLevel(TemporaryStatusEffect.Fever) > 0;
            bool hasInfection = playerState.InfectionExposure > 0.01f || playerState.InfectionLevel > 0;

            if (!isInjured && !isBleeding && !hasFever && !hasInfection)
            {
                ItemToastNotificationUI.ShowNotification("Thể trạng đang ở trạng thái tối ưu, không cần dùng Thuốc Chữa Trị Mạnh!");
                return false;
            }

            // 1. HỒI MÁU VƯỢT NGƯỠNG (Instant Massive Heal - 70 HP)
            // Khắc chế Infection cấp IV (-30% hồi máu => bình thường nhận 0.70x).
            // Nâng ngưỡng sàn lên 0.78x để đảm bảo hồi tối thiểu ~55 HP kể cả khi nguy kịch nhất.
            float effectiveMultiplier = Mathf.Max(0.78f, playerState.HealingReceivedMultiplier);
            float instantHeal = 70f * effectiveMultiplier;
            playerState.DamagePercentage = Mathf.Max(0f, playerState.DamagePercentage - instantHeal);

            // 2. CẦM MÁU & ỔN ĐỊNH THÂN NHIỆT
            playerState.StopBleeding();
            playerState.ReduceFever(1);
            playerState.ReduceInfectionExposure(40f);

            // 3. BUFF TÁI TẠO SINH HỌC (Regeneration Buff - 15 giây, +2 HP/s)
            var coroutineHost = user.GetComponent<MonoBehaviour>();
            if (coroutineHost != null)
            {
                coroutineHost.StartCoroutine(RegenRoutine(playerState, 15f, 2f));
            }

            // 4. PHẢN HỒI ÂM THANH & UI
            PlayMedicineSFX(user);

            string toastText = "+ Đã dùng Thuốc Chữa Trị Mạnh (Hồi 70 HP & Tái tạo tế bào)";
            ItemToastNotificationUI.ShowNotification(toastText, Color.green);
            ItemToastNotificationUI.ShowToast(toastText, itemData != null ? itemData.icon : null);

            // Kích hoạt Icon Buff đếm ngược 15 giây trên HUD
            StatusBuffHUD.TriggerRegenBuff(15f);

            return true;
        }

        private static IEnumerator RegenRoutine(PlayerState playerState, float duration, float hpPerSecond)
        {
            float elapsed = 0f;
            float tickInterval = 0.5f;
            var wait = new WaitForSeconds(tickInterval);
            float healPerTick = hpPerSecond * tickInterval; // 1 HP mỗi 0.5s = 2 HP/s

            while (elapsed < duration)
            {
                yield return wait;
                elapsed += tickInterval;

                if (playerState == null || playerState.IsIncapacitated || playerState.IsInfected)
                    yield break;

                if (playerState.DamagePercentage > 0f)
                {
                    playerState.DamagePercentage = Mathf.Max(0f, playerState.DamagePercentage - healPerTick);
                }
            }
        }

        private void PlayMedicineSFX(GameObject user)
        {
            var audioSource = user.GetComponent<AudioSource>();
            if (audioSource == null) audioSource = user.AddComponent<AudioSource>();

            var clip = Resources.Load<AudioClip>("Audio/Pills") 
                    ?? Resources.Load<AudioClip>("Audio/Medkit") 
                    ?? Resources.Load<AudioClip>("Dùng Băng Gạc")
                    ?? Resources.Load<AudioClip>("Audio/Injection");

            if (clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
