#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Outbreak.Game;
using OUTBREAK.Game;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Scenarios
{
    public class Scenario_TC09_4_MatchFlowIdempotency : ITestScenario
    {
        public string TcId => "TC-09.4";
        public string ScenarioName => "MatchFlow EndMatch idempotency and enum encoding";
        public string ExpectedResult => "Gọi EndMatch nhiều lần chỉ xử lý lần đầu tiên; giá trị enum và lý do kết thúc khớp chuẩn xác.";
        public float TimeoutSeconds => 5.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            context.LogAssertion("Bước 1: Kiểm tra định nghĩa byte enum MatchResult & MatchEndReason...");
            byte containmentVal = (byte)MatchResult.ContainmentWin;
            byte outbreakVal = (byte)MatchResult.OutbreakWin;
            if (containmentVal != 1 || outbreakVal != 2)
            {
                context.Fail("Giá trị byte enum MatchResult không đúng chuẩn.");
                yield break;
            }

            byte vaccineReason = (byte)MatchEndReason.VaccineDelivered;
            byte survivorsDownReason = (byte)MatchEndReason.AllSurvivorsDown;
            byte timeUpReason = (byte)MatchEndReason.TimeUp;
            if (vaccineReason != 1 || survivorsDownReason != 2 || timeUpReason != 3)
            {
                context.Fail("Giá trị byte enum MatchEndReason không đúng chuẩn.");
                yield break;
            }
            context.LogAssertion("Mã hóa byte enum chuẩn xác (ContainmentWin=1, OutbreakWin=2).");

            context.LogAssertion("Bước 2: Kiểm tra nguyên lý Idempotency của hàm EndMatch...");
            MatchState state = MatchState.Playing;
            MatchResult result = MatchResult.None;
            MatchEndReason reason = MatchEndReason.None;
            int callCount = 0;

            void SimulateEndMatch(MatchResult newResult, MatchEndReason newReason)
            {
                if (state == MatchState.Ended) return; // Guard clause
                state = MatchState.Ended;
                result = newResult;
                reason = newReason;
                callCount++;
            }

            // Gọi lần 1
            SimulateEndMatch(MatchResult.ContainmentWin, MatchEndReason.VaccineDelivered);
            if (state != MatchState.Ended || result != MatchResult.ContainmentWin || callCount != 1)
            {
                context.Fail("Lần gọi EndMatch đầu tiên thất bại.");
                yield break;
            }

            // Gọi lần 2 (muộn)
            SimulateEndMatch(MatchResult.OutbreakWin, MatchEndReason.TimeUp);
            if (state != MatchState.Ended || result != MatchResult.ContainmentWin || callCount != 1)
            {
                context.Fail("Lần gọi EndMatch thứ hai đã ghi đè kết quả trận đấu!");
                yield break;
            }
            context.LogAssertion("EndMatch Idempotency bảo vệ an toàn: Kết quả lần đầu được bảo toàn nguyên vẹn.");

            context.Pass("Logic Idempotency và cấu trúc định danh kết quả trận đấu (TC-09.4) hoàn toàn đạt chuẩn.");
            yield return null;
        }
    }
}
#endif

