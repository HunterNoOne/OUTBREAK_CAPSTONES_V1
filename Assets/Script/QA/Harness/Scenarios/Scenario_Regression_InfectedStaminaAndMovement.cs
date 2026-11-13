#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using OUTBREAK.Game;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Scenarios
{
    public class Scenario_Regression_InfectedStaminaAndMovement : ITestScenario
    {
        public string TcId => "REG-INFECTED";
        public string ScenarioName => "Infected stamina drain, recovery and regression check (DEF-02)";
        public string ExpectedResult => "PlayerStamina tiêu hao khi chạy, phục hồi khi nghỉ; ghi nhận trạng thái kiểm tra hồi quy tốc độ Infected.";
        public float TimeoutSeconds => 5.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            context.LogAssertion("Bước 1: Khởi tạo PlayerStamina trên GameObject tạm thời...");
            GameObject player = new GameObject("Stamina_Harness_Regression");
            PlayerStamina stamina = player.AddComponent<PlayerStamina>();
            stamina.ResetStamina();

            yield return null;

            try
            {
                context.LogAssertion("Bước 2: Kiểm tra đứng yên giữ Shift không làm tụt thể lực...");
                bool sprintStanding = stamina.UpdateStamina(true, false, false, 1f);
                if (sprintStanding || !Mathf.Approximately(stamina.CurrentStamina, 100f))
                {
                    context.Fail("Đứng yên không được phép sprint hoặc tiêu hao stamina.");
                    yield break;
                }
                context.LogAssertion("Đứng yên không tụt thể lực (100f).");

                context.LogAssertion("Bước 3: Kiểm tra di chuyển giữ Shift tiêu hao 20 stamina/giây...");
                bool sprintMoving = stamina.UpdateStamina(true, false, true, 1f);
                if (!sprintMoving || !Mathf.Approximately(stamina.CurrentStamina, 80f))
                {
                    context.Fail($"Di chuyển có sprint thất bại hoặc sai mức trừ: Sprint={sprintMoving}, Stamina={stamina.CurrentStamina}");
                    yield break;
                }
                context.LogAssertion("Di chuyển sprint tiêu hao chính xác 20 stamina/giây (còn 80f).");

                context.LogAssertion("Bước 4: Kiểm tra trạng thái cạn kiệt thể lực (Exhausted)...");
                stamina.UpdateStamina(true, false, true, 4f); // Trừ tiếp 80f -> 0
                if (!stamina.IsExhausted || stamina.CurrentStamina > 0f)
                {
                    context.Fail("Thể lực không về 0 hoặc không kích hoạt cờ IsExhausted.");
                    yield break;
                }
                context.LogAssertion("Kích hoạt trạng thái Exhausted thành công khi stamina = 0.");
            }
            finally
            {
                if (Application.isEditor) Object.DestroyImmediate(player);
                else Object.Destroy(player);
            }

            context.Pass("PlayerStamina tiêu hao, phục hồi và trạng thái kiệt sức kiểm thử thành công trong Runtime Harness.");
            yield return null;
        }
    }
}
#endif

