#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;

namespace OUTBREAK.QA.Harness.Scenarios
{
    public abstract class ManualHardwareScenarioBase : ITestScenario
    {
        public abstract string TcId { get; }
        public abstract string ScenarioName { get; }
        public abstract string ExpectedResult { get; }
        protected abstract string ManualExecutionNote { get; }
        public float TimeoutSeconds => 5.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            context.LogAssertion($"[Category(\"Manual/Hardware\")] {ManualExecutionNote}");
            context.Block($"[Manual/Hardware] {ManualExecutionNote}");
            yield return null;
        }
    }

    public sealed class Scenario_TC01_1_HostRoomInit : ManualHardwareScenarioBase
    {
        public override string TcId => "TC-01.1";
        public override string ScenarioName => "Host Room Initialization & Code Generation [Manual/Hardware]";
        public override string ExpectedResult => "Session starts in GameMode.Host; 5-char alphanumeric room code displayed on HUD; NetworkRunner Running.";
        protected override string ManualExecutionNote => "Requires live Photon Fusion Host session to verify GameMode.Host initialization and 5-char room code generation.";
    }

    public sealed class Scenario_TC01_2_RelayPingLatency : ManualHardwareScenarioBase
    {
        public override string TcId => "TC-01.2";
        public override string ScenarioName => "Relay Region Connection & Ping Latency [Manual/Hardware]";
        public override string ExpectedResult => "Connects to Photon Fusion Singapore (asia) relay within 3s; RTT ping <= 65 ms over 10s.";
        protected override string ManualExecutionNote => "Requires live Photon Fusion Cloud Relay (asia) network connection to measure 10s RTT latency.";
    }

    public sealed class Scenario_TC02_1_ClientJoinByCode : ManualHardwareScenarioBase
    {
        public override string TcId => "TC-02.1";
        public override string ScenarioName => "Client Join by Room Code [Manual/Hardware]";
        public override string ExpectedResult => "Remote client joins active 5-char room code; avatar and name appear in Host lobby roster.";
        protected override string ManualExecutionNote => "Requires 2-PC / multi-client Photon Fusion session (Host + remote Client).";
    }

    public sealed class Scenario_TC02_2_InvalidRoomCode : ManualHardwareScenarioBase
    {
        public override string TcId => "TC-02.2";
        public override string ScenarioName => "Invalid Room Code Handling [Manual/Hardware]";
        public override string ExpectedResult => "Connection rejected for invalid code ('XXXXX'); 'Room Not Found' popup shown; client stays in Main Menu.";
        protected override string ManualExecutionNote => "Requires live Photon Fusion client connection attempt against non-existent room code.";
    }

    public sealed class Scenario_TC03_1_PlayerReadySync : ManualHardwareScenarioBase
    {
        public override string TcId => "TC-03.1";
        public override string ScenarioName => "Player Ready Status Synchronization [Manual/Hardware]";
        public override string ExpectedResult => "[Networked] PlayerNetworkState.IsReady syncs across all peers; Host UI updates ready count in real time.";
        protected override string ManualExecutionNote => "Requires multi-client Photon Fusion lobby session to verify [Networked] IsReady replication.";
    }

    public sealed class Scenario_TC06_1_NetworkSceneSync : ManualHardwareScenarioBase
    {
        public override string TcId => "TC-06.1";
        public override string ScenarioName => "Network Scene Loading Synchronization [Manual/Hardware]";
        public override string ExpectedResult => "All 4 peers load Map_bio_1_V3 synchronously; lobby UI destroyed; character HUD activated.";
        protected override string ManualExecutionNote => "Requires 4-peer Photon Fusion session invoking SetActiveScene('Map_bio_1_V3').";
    }

    public sealed class Scenario_TC06_4_BaselinePerformance : ManualHardwareScenarioBase
    {
        public override string TcId => "TC-06.4";
        public override string ScenarioName => "Baseline Performance & Framerate Profile [Manual/Hardware]";
        public override string ExpectedResult => "Standalone Map_bio_1_V3 on GTX 1050 Ti: Avg FPS >= 60, 1% Low >= 45, FrameTime <= 16.6ms over 60s.";
        protected override string ManualExecutionNote => "Requires standalone build profiled for 60s on reference GTX 1050 Ti hardware rig (NFR-01).";
    }

    public sealed class Scenario_TC10_2_HostMigrationSessionClose : ManualHardwareScenarioBase
    {
        public override string TcId => "TC-10.2";
        public override string ScenarioName => "Host Migration Graceful Session Close [Manual/Hardware]";
        public override string ExpectedResult => "Abrupt Host termination causes clean client shutdown without crash and redirect to MainMenu.";
        protected override string ManualExecutionNote => "Requires 2-PC Photon Fusion session with abrupt Host process termination.";
    }
}
#endif
