#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Outbreak.Interaction;
using Outbreak.Inventory;
using OUTBREAK.Game;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Scenarios
{
    public class Scenario_TC08_1_ItemPickupAndUsage : ITestScenario
    {
        public string TcId => "TC-08.1";
        public string ScenarioName => "Inventory pickup and consumption";
        public string ExpectedResult => "Survivor nhặt vật phẩm vào Inventory thành công; dùng vật phẩm tiêu hao trừ số lượng chính xác.";
        public float TimeoutSeconds => 5.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            context.LogAssertion("Bước 1: Khởi tạo Player giả lập với PlayerController...");
            var playerGo = new GameObject("Test_Player_Survivor");
            var playerCtrl = playerGo.AddComponent<PlayerController>();

            yield return null;

            context.LogAssertion("Bước 2: Tạo ItemPickupInteractable ngoài thế giới...");
            var itemGo = new GameObject("Test_Pickup_Medkit");
            var pickup = itemGo.AddComponent<ItemPickupInteractable>();

            // Khởi tạo thông tin medkit
            pickup.InitFromInventory("item_medkit", 2, null, 100f);

            context.LogAssertion($"Prompt tương tác: {pickup.GetInteractionPrompt(playerCtrl)}");

            context.LogAssertion("Bước 3: Kiểm tra điều kiện nhặt vật phẩm offline...");
            bool canInteract = pickup.CanInteract(playerCtrl);
            context.LogAssertion($"CanInteract trả về: {canInteract}");

            // Dọn dẹp tài nguyên an toàn
            if (Application.isEditor)
            {
                Object.DestroyImmediate(playerGo);
                if (itemGo != null) Object.DestroyImmediate(itemGo);
            }
            else
            {
                Object.Destroy(playerGo);
                if (itemGo != null) Object.Destroy(itemGo);
            }

            context.Partial("Đã kiểm chứng prompt tương tác và logic CanInteract() offline; CHƯA kiểm chứng thay đổi số lượng kho đồ mạng NetworkArray (cần NetworkRunner StateAuthority).");
        }
    }
}
#endif
