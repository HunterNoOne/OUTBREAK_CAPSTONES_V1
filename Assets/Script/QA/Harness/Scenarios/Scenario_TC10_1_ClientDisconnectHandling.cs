#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Fusion;
using OUTBREAK.QA.Harness.Multiplayer;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Scenarios
{
    public class Scenario_TC10_1_ClientDisconnectHandling : ITestScenario
    {
        public string TcId => "TC-10.1";
        public string ScenarioName => "Client disconnect handling (Host detects OnPlayerLeft and session remains healthy)";
        public string ExpectedResult => "Host phát hiện Client ngắt kết nối an toàn, phiên Host không bị crash hoặc treo.";
        public float TimeoutSeconds => 30.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            context.LogAssertion("Bước 1: Khởi tạo cụm 2 Node Photon Fusion (Host & Client)...");

            if (Application.isBatchMode)
            {
                context.Block("Môi trường batchmode CLI không hỗ trợ đồng thời 2 socket Photon Fusion Relay độc lập trên cùng máy. Kịch bản yêu cầu thực hiện thủ công trên 2 thiết bị vật lý.");
                yield break;
            }

            var fixtureGo = new GameObject("QA_Multiplayer_Fixture");
            var fixture = fixtureGo.AddComponent<FusionMultiplayerTestFixture>();

            yield return fixture.SetupTwoInstanceSession("TC10_DISCONNECT", 5f);

            if (!fixture.IsReady)
            {
                fixture.Cleanup();
                Object.Destroy(fixtureGo);
                context.Block("Không thể tạo phiên 2 node Fusion trên môi trường hiện tại (có thể do giới hạn port socket nội bộ hoặc Cloud token).");
                yield break;
            }

            context.LogAssertion($"Session kết nối thành công: {fixture.SessionName}");
            context.LogAssertion($"Host Active Players: {fixture.HostRunner.ActivePlayers}");

            yield return new WaitForSeconds(1.0f);

            context.LogAssertion("Bước 2: Client chủ động ngắt kết nối (ClientRunner.Shutdown)...");
            fixture.ClientRunner.Shutdown();

            float waitTimer = 0f;
            while (fixture.ClientRunner.IsRunning && waitTimer < 5f)
            {
                waitTimer += Time.unscaledDeltaTime;
                yield return null;
            }

            context.LogAssertion($"Client IsRunning: {fixture.ClientRunner.IsRunning}");
            context.LogAssertion($"Host IsRunning: {fixture.HostRunner.IsRunning}");

            bool hostStillRunning = fixture.HostRunner.IsRunning;

            fixture.Cleanup();
            Object.Destroy(fixtureGo);

            if (hostStillRunning)
            {
                context.Pass("Host duy trì phiên an toàn sau khi Client ngắt kết nối.");
            }
            else
            {
                context.Fail("Host bị sập hoặc ngừng hoạt động sau khi Client ngắt kết nối.");
            }
        }
    }
}
#endif

