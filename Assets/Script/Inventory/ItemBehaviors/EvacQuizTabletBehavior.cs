using UnityEngine;
using OUTBREAK.Game;

namespace Outbreak.Inventory.ItemBehaviors
{
    /// <summary>
    /// Hành vi sử dụng Máy Tính Bảng Sơ Tán (item_evac_quiz_tablet).
    /// Khi Survivor hoặc DCA sử dụng, mở giao diện Quiz tiếp tục tiến trình.
    /// Infected bị chặn tuyệt đối không thể sử dụng.
    /// </summary>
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

            // Chặn tuyệt đối nếu người chơi là Infected hoặc đang gục
            if (playerState.IsInfected || playerState.IsIncapacitated)
            {
                Debug.LogWarning("[EvacQuizTabletBehavior] Infected hoặc người chơi đang gục không thể sử dụng Quiz Tablet!");
                return false;
            }

            // Chỉ người thuộc phe Survivor (Survivor hoặc DCA) mới được mở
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
