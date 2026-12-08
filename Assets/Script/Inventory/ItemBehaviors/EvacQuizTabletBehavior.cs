using UnityEngine;
using OUTBREAK.Game;

namespace Outbreak.Inventory.ItemBehaviors
{
    public class EvacQuizTabletBehavior : IItemBehavior
    {
        public const string DefaultItemId = "item_evac_quiz_tablet";

        private readonly string _targetItemId;
        public string ItemId => _targetItemId;

        public EvacQuizTabletBehavior(string itemId = DefaultItemId)
        {
            _targetItemId = itemId;
        }

        public bool Execute(GameObject user, ItemData itemData)
        {
            if (user == null) return false;

            var playerState = user.GetComponent<PlayerState>();
            if (playerState == null) playerState = user.GetComponentInChildren<PlayerState>();
            if (playerState == null) return false;

            if (playerState.IsInfected || playerState.IsIncapacitated)
            {
                Debug.LogWarning("[EvacQuizTabletBehavior] Infected hoặc người chơi đang gục không thể sử dụng Quiz Tablet!");
                return false;
            }

            if (playerState.IsNetworkReady && !playerState.IsSurvivor && !playerState.IsDCA)
            {
                return false;
            }

            var tm = Outbreak.Game.TaskManager.Instance;
            if (tm == null || tm.CurrentAct != Outbreak.Game.MatchAct.Evacuation ||
                tm.CurrentEvacState != Outbreak.Game.EvacSubState.DefendingZone)
            {
                Outbreak.UI.ItemToastNotificationUI.ShowNotification("Deliver Vaccine to helipad to activate Evacuation Quiz!");
                return false;
            }

            if (!tm.IsVaccineInZone)
            {
                Outbreak.UI.ItemToastNotificationUI.ShowNotification("Keep Vaccine and a Survivor inside the helipad zone to use Quiz Tablet!");
                return false;
            }

            var playerController = user.GetComponent<global::PlayerController>();
            if (playerController == null) playerController = user.GetComponentInChildren<global::PlayerController>();
            if (playerController == null) return false;

            if (QuizUIController.IsQuizOpen) return true;

            QuizUIController quizUI = QuizUIController.EnsureInstance();
            if (quizUI != null)
            {
                quizUI.OpenQuizFromTablet(playerController);
                return true;
            }

            Debug.LogWarning("[EvacQuizTabletBehavior] Không tìm thấy QuizUIController trong Scene hoặc Resources/UI/QuizCanvas!");
            return false;
        }
    }
}
