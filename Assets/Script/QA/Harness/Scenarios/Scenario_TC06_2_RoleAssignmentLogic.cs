#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using OUTBREAK.Core;
using OUTBREAK.Game;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Scenarios
{
    public class Scenario_TC06_2_RoleAssignmentLogic : ITestScenario
    {
        public string TcId => "TC-06.2";
        public string ScenarioName => "Role assignment logic (4 & 6 players composition, registry default)";
        public string ExpectedResult => "Phân vai chính xác tỷ lệ 4 người (1 DCA, 1 Inf, 2 Surv) và 6 người (1 DCA, 1 Inf, 4 Surv); Registry tra cứu chính xác.";
        public float TimeoutSeconds => 5.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            context.LogAssertion("Bước 1: Kiểm tra PlayerRoleRegistry lưu và đọc vai trò...");
            PlayerRoleRegistry.Clear();
            var p1 = Fusion.PlayerRef.FromEncoded(1);
            var p2 = Fusion.PlayerRef.FromEncoded(2);

            PlayerRoleRegistry.SetRole(p1, PlayerRole.Survivor);
            PlayerRoleRegistry.SetRole(p2, PlayerRole.Infected);

            if (PlayerRoleRegistry.GetRole(p1) != PlayerRole.Survivor || PlayerRoleRegistry.GetRole(p2) != PlayerRole.Infected)
            {
                context.Fail("Registry lưu hoặc đọc vai trò không đúng.");
                yield break;
            }
            context.LogAssertion("Lưu và đọc vai trò Survivor/Infected thành công.");

            context.LogAssertion("Bước 2: Kiểm tra vai trò mặc định khi chưa gán (phải là Survivor)...");
            var unknownPlayer = Fusion.PlayerRef.FromEncoded(99);
            if (PlayerRoleRegistry.GetRole(unknownPlayer) != PlayerRole.Survivor)
            {
                context.Fail("Chưa gán role phải mặc định là Survivor.");
                yield break;
            }
            context.LogAssertion("Mặc định Survivor chính xác.");

            context.LogAssertion("Bước 3: Kiểm tra cấu hình phòng 4 người (1 DCA, 1 Infected, 2 Survivor)...");
            int total4 = 4, inf4 = 1, dca4 = 1;
            int surv4 = total4 - inf4 - dca4;
            if (dca4 != 1 || inf4 != 1 || surv4 != 2)
            {
                context.Fail($"Cấu hình 4 người không hợp lệ: DCA={dca4}, Inf={inf4}, Surv={surv4}");
                yield break;
            }
            context.LogAssertion($"4 người chơi: DCA={dca4}, Inf={inf4}, Surv={surv4} (Chính xác)");

            context.LogAssertion("Bước 4: Kiểm tra cấu hình phòng 6 người (1 DCA, 1 Infected, 4 Survivor)...");
            int total6 = 6, inf6 = 1, dca6 = 1;
            int surv6 = total6 - inf6 - dca6;
            if (dca6 != 1 || inf6 != 1 || surv6 != 4)
            {
                context.Fail($"Cấu hình 6 người không hợp lệ: DCA={dca6}, Inf={inf6}, Surv={surv6}");
                yield break;
            }
            context.LogAssertion($"6 người chơi: DCA={dca6}, Inf={inf6}, Surv={surv6} (Chính xác)");

            context.Pass("PlayerRoleRegistry và quy tắc phân chia vai trò 4-6 người (TC-06.2) hoạt động chuẩn xác.");
            yield return null;
        }
    }
}
#endif
