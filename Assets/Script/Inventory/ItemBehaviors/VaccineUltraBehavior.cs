using UnityEngine;
using OUTBREAK.Game;
using Outbreak.UI;

namespace Outbreak.Inventory.ItemBehaviors
{
    /// <summary>
    /// Hành vi sử dụng Vắc-xin Đặc Hiệu Cứu Viện (item_vaccine_ultra).
    /// Bơm/tiêm chính xác vào Infected ở khoảng cách gần (~1.8m).
    /// Biến Infected thành người / giải phóng quái. Nếu sạch bóng Infected -> Kích hoạt Thắng Trận (Win Game).
    /// </summary>
    public class VaccineUltraBehavior : IItemBehavior
    {
        public const string ItemIdValue = "item_vaccine_ultra";
        public string ItemId => ItemIdValue;

        public const float InjectionRange = 1.8f;

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            // Bắn Raycast cự ly gần 1.8m từ tâm camera hoặc từ mặt nhân vật
            Ray ray = Camera.main != null
                ? Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))
                : new Ray(user.transform.position + Vector3.up * 1.4f, user.transform.forward);

            if (!Physics.Raycast(ray, out RaycastHit hit, InjectionRange, ~0, QueryTriggerInteraction.Ignore))
            {
                ItemToastNotificationUI.ShowNotification("Không có mục tiêu nhiễm bệnh trong tầm tiêm (1.8m)!");
                return false;
            }

            // Tìm component Infected hoặc PlayerState bị nhiễm bệnh trên mục tiêu trúng đòn
            var targetState = hit.collider.GetComponentInParent<PlayerState>();
            var targetInfectedAbility = hit.collider.GetComponentInParent<InfectedAbilityController>();
            var targetInfectedCtrl = hit.collider.GetComponentInParent<Outbreak.Infected.InfectedController>();

            bool isInfectedTarget = (targetState != null && targetState.IsInfected)
                                 || (targetInfectedAbility != null)
                                 || (targetInfectedCtrl != null);

            if (!isInfectedTarget)
            {
                ItemToastNotificationUI.ShowNotification("Mục tiêu phía trước không phải sinh vật nhiễm bệnh!");
                return false;
            }

            // Thanh lọc và giải cứu mục tiêu
            if (targetState != null && targetState.IsInfected)
            {
                targetState.CureInfected();
            }

            if (targetInfectedCtrl != null)
            {
                targetInfectedCtrl.ApplyKnockback(Vector3.up * 2f, 5f);
            }

            PlayInjectionSFX(user);

            // Kiểm tra số lượng quái Infected còn lại trong trận đấu (cả người chơi biến thành Infected và quái AI)
            int activeInfectedCount = 0;
            var playerStates = Object.FindObjectsByType<PlayerState>(FindObjectsSortMode.None);
            foreach (var ps in playerStates)
            {
                if (ps != null && ps.gameObject.activeInHierarchy && ps.gameObject != hit.collider.gameObject && ps.IsInfected)
                {
                    activeInfectedCount++;
                }
            }

            var remainingInfectedList = Object.FindObjectsByType<InfectedAbilityController>(FindObjectsSortMode.None);
            foreach (var inf in remainingInfectedList)
            {
                if (inf != null && inf.gameObject.activeInHierarchy && inf.gameObject != hit.collider.gameObject && inf.GetComponent<PlayerState>() == null)
                {
                    activeInfectedCount++;
                }
            }

            // Nếu toàn bộ quái vật đã được thanh lọc -> SURVIVOR CHIẾN THẮNG
            if (activeInfectedCount <= 0)
            {
                var winUI = Object.FindFirstObjectByType<WinScreenUI>(FindObjectsInactive.Include);
                if (winUI != null) winUI.Show(true);

                var taskMgr = Outbreak.Game.TaskManager.Instance;
                if (taskMgr != null) taskMgr.TriggerGameWin();

                ItemToastNotificationUI.ShowNotification("🎉 ĐÃ TIÊM HẾT VẮC-XIN ĐẶC HIỆU: TOÀN BỘ CƠ SỞ ĐƯỢC GIẢI CỨU! CHIẾN THẮNG!");
            }
            else
            {
                ItemToastNotificationUI.ShowNotification($"💉 Đã thanh lọc 1 sinh vật nhiễm bệnh! Còn lại: {activeInfectedCount}");
            }

            ItemToastNotificationUI.ShowToast("Đã dùng Vắc-xin Đặc Hiệu!", itemData != null ? itemData.icon : null);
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
