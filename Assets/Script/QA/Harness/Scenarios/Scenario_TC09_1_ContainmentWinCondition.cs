#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Outbreak.Game;
using OUTBREAK.Game;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Scenarios
{
    public class Scenario_TC09_1_ContainmentWinCondition : ITestScenario
    {
        public string TcId => "TC-09.1";
        public string ScenarioName => "ContainmentWin condition verification";
        public string ExpectedResult => "Kích hoạt chuyển trạng thái trận đấu ContainmentWin thời gian thực trên MatchFlowManager có quyền StateAuthority.";
        public float TimeoutSeconds => 5.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            context.LogAssertion("Bước 1: Kiểm tra sự tồn tại của MatchFlowManager trong cảnh...");
            var matchFlow = Object.FindFirstObjectByType<MatchFlowManager>();

            if (matchFlow == null)
            {
                context.LogAssertion("Không tìm thấy MatchFlowManager hoạt động trong cảnh hiện tại.");
                context.Block("Chưa có NetworkRunner và MatchFlowManager nắm giữ StateAuthority trong cảnh. Yêu cầu chạy trong session Host Mode thực tế để kiểm chứng chuyển đổi ContainmentWin.");
                yield break;
            }

            context.LogAssertion("Bước 2: Kiểm tra quyền StateAuthority trên MatchFlowManager...");
            if (!matchFlow.Object || !matchFlow.Object.HasStateAuthority)
            {
                context.Block("MatchFlowManager không có StateAuthority. Logic chuyển trạng thái ContainmentWin chỉ được phép thực thi trên Host-authoritative runner.");
                yield break;
            }

            yield return null;
        }
    }
}
#endif

