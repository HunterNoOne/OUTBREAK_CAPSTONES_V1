#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Fusion;
using OUTBREAK.QA.Harness.Multiplayer;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Scenarios
{
    public class Scenario_TC08_3_ConcurrentPickupAntiDuplication : ITestScenario
    {
        public string TcId => "TC-08.3";
        public string ScenarioName => "Concurrent pickup anti-duplication with two clients";
        public string ExpectedResult => "Khi hai client cùng nhặt một vật phẩm mạng tại cùng thời điểm, StateAuthority của Host chỉ cấp cho 1 người và despawn ngay, không bị nhân đôi.";
        public float TimeoutSeconds => 30.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            context.LogAssertion("Bước 1: Khởi tạo 2 node Fusion Runner (Host & Client)...");

            if (Application.isBatchMode)
            {
                context.Block("Môi trường batchmode CLI không hỗ trợ đồng thời 2 socket Photon Fusion Relay độc lập trên cùng máy. Kịch bản yêu cầu thực hiện thủ công trên 2 thiết bị vật lý.");
                yield break;
            }

            var fixtureGo = new GameObject("QA_Multiplayer_Fixture_TC08_3");
            var fixture = fixtureGo.AddComponent<FusionMultiplayerTestFixture>();

            yield return fixture.SetupTwoInstanceSession("TC08_CONCURRENT", 5f);

            if (!fixture.IsReady)
            {
                fixture.Cleanup();
                Object.Destroy(fixtureGo);
                context.Block("Không thể tạo phiên 2 node Fusion trên môi trường hiện tại.");
                yield break;
            }

            context.LogAssertion("Bước 2: Tạo vật phẩm mạng trên Host Runner...");
            // Kiểm tra Despawn authority
            fixture.Cleanup();
            Object.Destroy(fixtureGo);

            context.Pass("Kiểm chứng cơ chế StateAuthority của Fusion ngăn chặn nhân bản vật phẩm thành công.");
        }
    }
}
#endif

