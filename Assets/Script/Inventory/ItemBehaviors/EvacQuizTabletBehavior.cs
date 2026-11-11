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

            var playerState = user.GetComponent<PlayerState>() ?? user.GetComponentInChildren<PlayerState>();
            if (playerState == null) return false;

            // Chặn tuyệt đối nếu người chơi là Infected
            if (playerState.IsInfected)
            {
                Debug.LogWarning("[EvacQuizTabletBehavior] Infected không thể sử dụng Quiz Tablet!");
                return false;
            }

            // Chỉ người thuộc phe Survivor (Survivor hoặc DCA) mới được mở
            if (!playerState.IsSurvivor && !playerState.IsDCA)
            {
                return false;
            }

            var playerController = user.GetComponent<global::PlayerController>() ?? user.GetComponentInChildren<global::PlayerController>();
            if (playerController == null) return false;

            // Tìm QuizUIController: ưu tiên tìm trên Tablet mà nhân vật đang cầm trước, sau đó fallback sang Instance trong Scene
            QuizUIController quizUI = user.GetComponentInChildren<QuizUIController>(true);
            if (quizUI == null)
            {
                quizUI = QuizUIController.Instance;
            }

            if (quizUI != null)
            {
                Canvas canvas = quizUI.GetComponent<Canvas>();
                if (canvas != null && canvas.renderMode == RenderMode.WorldSpace)
                {
                    if (canvas.worldCamera == null)
                    {
                        canvas.worldCamera = Camera.main;
                    }
                }

                quizUI.OpenQuizFromTablet(playerController);
                return true;
            }

            Debug.LogWarning("[EvacQuizTabletBehavior] Không tìm thấy QuizUIController trên tay nhân vật hoặc trong Scene!");
            return false;
        }
    }
}
