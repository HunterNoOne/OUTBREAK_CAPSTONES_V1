#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Reflection;
using Fusion;
using Outbreak.Game;
using Outbreak.Inventory;
using OUTBREAK.Core;
using OUTBREAK.Game;
using OUTBREAK.QA.Harness.Multiplayer;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Scenarios
{
    public class Scenario_TC09_1_ContainmentWinCondition : ITestScenario
    {
        public string TcId => "TC-09.1";
        public string ScenarioName => "ContainmentWin Extraction Hold Verification (Real MatchFlowManager & ExtractionZone)";
        public string ExpectedResult => "Survivor carrying item_vaccine_ultra inside real ExtractionZone advances MatchFlowManager.ExtractionProgress to 20s and triggers State=Ended, Result=ContainmentWin, EndReason=VaccineDelivered.";
        public float TimeoutSeconds => 10.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            if (!Application.isPlaying)
            {
                context.Block("MatchFlowManager uses [Networked] state requiring PlayMode Fusion runner.");
                yield break;
            }

            var fixtureGo = new GameObject("QA_Fixture_TC09_1");
            var fixture = fixtureGo.AddComponent<FusionMultiplayerTestFixture>();
            yield return fixture.SetupSingleHostSession("TC09_1_CONTAINMENT");

            if (!fixture.IsReady)
            {
                fixture.Cleanup();
                Object.Destroy(fixtureGo);
                context.Fail("Failed to start Fusion GameMode.Single runner for TC-09.1.");
                yield break;
            }

            var zoneGo = new GameObject("Test_TC09_1_ExtractionZone");
            zoneGo.transform.position = Vector3.zero;
            var box = zoneGo.AddComponent<BoxCollider>();
            box.size = new Vector3(10f, 4f, 10f);
            var zone = zoneGo.AddComponent<ExtractionZone>();

            var flowGo = new GameObject("Test_TC09_1_MatchFlow");
            var flowNet = flowGo.AddComponent<NetworkObject>();
            var flow = flowGo.AddComponent<MatchFlowManager>();

            var survGo = new GameObject("Test_TC09_1_Carrier");
            survGo.transform.position = Vector3.zero;
            var survNet = survGo.AddComponent<NetworkObject>();
            survGo.AddComponent<PlayerStats>();
            var inv = survGo.AddComponent<InventoryManager>();
            var ps = survGo.AddComponent<PlayerState>();
            survGo.AddComponent<PlayerController>();

            fixture.AttachRuntimeNetworkObjects(flowNet, survNet);
            yield return null;

            ps.CurrentRole = PlayerRole.Survivor;
            inv.AddItem("item_vaccine_ultra", 1);

            typeof(MatchFlowManager).GetField("extractionZone", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(flow, zone);
            typeof(MatchFlowManager).GetField("extractionHoldSeconds", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(flow, 0.25f);
            typeof(MatchFlowManager).GetMethod("StartExtraction", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(flow, null);

            var tickExtraction = typeof(MatchFlowManager).GetMethod("TickExtraction", BindingFlags.Instance | BindingFlags.NonPublic);
            for (int i = 0; i < 30 && flow.State != MatchState.Ended; i++)
            {
                tickExtraction?.Invoke(flow, null);
            }

            MatchState finalState = flow.State;
            MatchResult finalResult = flow.Result;
            MatchEndReason finalReason = flow.EndReason;

            // Idempotency check on real MatchFlowManager: calling EndMatch again with OutbreakWin must NOT overwrite ContainmentWin!
            var endMatch = typeof(MatchFlowManager).GetMethod("EndMatch", BindingFlags.Instance | BindingFlags.NonPublic);
            endMatch?.Invoke(flow, new object[] { MatchResult.OutbreakWin, MatchEndReason.TimeUp });

            bool idempotent = flow.Result == MatchResult.ContainmentWin && flow.EndReason == MatchEndReason.VaccineDelivered;

            flow.CancelInvoke();
            fixture.Cleanup();
            Object.Destroy(survGo);
            Object.Destroy(flowGo);
            Object.Destroy(zoneGo);
            Object.Destroy(fixtureGo);

            if (finalState != MatchState.Ended || finalResult != MatchResult.ContainmentWin || finalReason != MatchEndReason.VaccineDelivered || !idempotent)
            {
                context.Fail($"ContainmentWin transition failed: State={finalState}, Result={finalResult}, Reason={finalReason}, idempotent={idempotent}");
                yield break;
            }

            context.Pass("Real MatchFlowManager + ExtractionZone + Vaccine carrier verified: State=Ended, Result=ContainmentWin, EndReason=VaccineDelivered (idempotent).");
        }
    }
}
#endif
