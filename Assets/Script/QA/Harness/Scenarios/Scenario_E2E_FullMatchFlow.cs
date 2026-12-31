#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Fusion;
using OUTBREAK.Core;
using OUTBREAK.Game;
using OUTBREAK.QA.Harness.Multiplayer;
using Outbreak.Game;
using Outbreak.Infected;
using Outbreak.Interaction;
using Outbreak.Interaction.GeneratorPuzzle;
using Outbreak.Inventory;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Scenarios
{
    public class Scenario_E2E_FullMatchFlow : ITestScenario
    {
        public string TcId => "TC-E2E.01";
        public string ScenarioName => "End-to-End Full Match Lifecycle (Role Assignment -> Puzzles/Sabotage -> Real Networked Extraction & Win)";
        public string ExpectedResult => "Executes complete WF-01 & WF-02 match lifecycle across real production classes: PlayerRoleRegistry -> GeneratorPuzzleManager + VaccineSynthesisPuzzle -> InventoryManager Vaccine Pickup -> MatchFlowManager/TaskManager ContainmentWin + EndMatch idempotency.";
        public float TimeoutSeconds => 12.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            var spawnedObjects = new List<GameObject>();

            context.LogAssertion("--- PHASE 1: Role Assignment (1 Infected, 1 DCA, 2 Survivors) ---");
            PlayerRoleRegistry.Clear();
            var p1 = PlayerRef.FromEncoded(1);
            var p2 = PlayerRef.FromEncoded(2);
            var p3 = PlayerRef.FromEncoded(3);
            var p4 = PlayerRef.FromEncoded(4);

            PlayerRoleRegistry.SetRole(p1, PlayerRole.Infected);
            PlayerRoleRegistry.SetRole(p2, PlayerRole.DCA);
            PlayerRoleRegistry.SetRole(p3, PlayerRole.Survivor);
            PlayerRoleRegistry.SetRole(p4, PlayerRole.Survivor);

            if (PlayerRoleRegistry.GetRole(p1) != PlayerRole.Infected ||
                PlayerRoleRegistry.GetRole(p2) != PlayerRole.DCA ||
                PlayerRoleRegistry.GetRole(p3) != PlayerRole.Survivor ||
                PlayerRoleRegistry.GetRole(p4) != PlayerRole.Survivor)
            {
                context.Fail("Phase 1 Failed: PlayerRoleRegistry stored/read inaccurate roles.");
                yield break;
            }

            yield return null;

            context.LogAssertion("--- PHASE 2 & 3: Generator 3-Stage Repair, Infected Sabotage & Vaccine Synthesis ---");
            var genGo = new GameObject("E2E_Generator");
            spawnedObjects.Add(genGo);
            var genManager = genGo.AddComponent<GeneratorPuzzleManager>();
            genManager.currentStage = PuzzleStage.Routing;
            genManager.CompleteCurrentStage(); // Routing -> Voltage

            var thermalConfig = VaccineSynthesisPuzzle.GenerateThermalPuzzle(new System.Random(42));
            bool sabotageApplied = VaccineSynthesisPuzzle.TryComputeSabotagedThermalState(
                thermalConfig.StartTemp, thermalConfig.HighVec, thermalConfig.MidVec, thermalConfig.LowVec, new System.Random(42),
                out Vector3Int sabotagedTemp, out _, out string sabotageDesc);

            if (!sabotageApplied || sabotagedTemp == thermalConfig.StartTemp)
            {
                Cleanup(spawnedObjects);
                context.Fail("Phase 3.2 Failed: Thermal sabotage did not shift temperature vector.");
                yield break;
            }
            context.LogAssertion($"Phase 3.2: Thermal station sabotaged ({sabotageDesc}).");

            genManager.CompleteCurrentStage(); // Voltage -> Frequency
            genManager.CompleteCurrentStage(); // Frequency -> Completed
            bool bfsSolved = VaccineSynthesisPuzzle.SolveVial(8, 5, 3, 8, 0, 0, 2, out var vialSteps);

            if (genManager.currentStage != PuzzleStage.Completed || !bfsSolved || vialSteps == null || vialSteps.Count == 0)
            {
                Cleanup(spawnedObjects);
                context.Fail("Phase 3 Failed: Generator or Vial BFS synthesis did not complete.");
                yield break;
            }

            // =========================================================================
            // PHASE 4: REAL NETWORKED EXTRACTION & WIN CONDITION (PlayMode Fusion Runner)
            // =========================================================================
            if (Application.isPlaying)
            {
                context.LogAssertion("--- PHASE 4: Live Photon Fusion Single-Runner Vaccine Pickup, Extraction & Win ---");
                var fixtureGo = new GameObject("E2E_FusionFixture");
                var fixture = fixtureGo.AddComponent<FusionMultiplayerTestFixture>();
                yield return fixture.SetupSingleHostSession("TC_E2E_01");

                if (!fixture.IsReady)
                {
                    fixture.Cleanup();
                    Object.Destroy(fixtureGo);
                    Cleanup(spawnedObjects);
                    context.Fail("Phase 4 Failed: Could not start Fusion GameMode.Single session.");
                    yield break;
                }

                var zoneGo = new GameObject("E2E_ExtractionZone");
                zoneGo.transform.position = Vector3.zero;
                var box = zoneGo.AddComponent<BoxCollider>();
                box.size = new Vector3(12f, 4f, 12f);
                var zone = zoneGo.AddComponent<ExtractionZone>();

                var flowGo = new GameObject("E2E_MatchFlowManager");
                var flowNet = flowGo.AddComponent<NetworkObject>();
                var flow = flowGo.AddComponent<MatchFlowManager>();

                var db = ScriptableObject.CreateInstance<ItemDatabase>();
                var vacDef = ScriptableObject.CreateInstance<ItemData>();
                vacDef.itemId = "item_vaccine_ultra";
                vacDef.itemName = "Master Vaccine";
                vacDef.maxStack = 1;
                db.AddItem(vacDef);

                var survGo = new GameObject("E2E_SurvivorCarrier");
                survGo.transform.position = Vector3.zero;
                var survNet = survGo.AddComponent<NetworkObject>();
                survGo.AddComponent<PlayerStats>();
                var inv = survGo.AddComponent<InventoryManager>();
                inv.itemDatabase = db;
                var ps = survGo.AddComponent<PlayerState>();
                var pc = survGo.AddComponent<PlayerController>();

                var pickupGo = new GameObject("E2E_VaccinePickup");
                var pickupNet = pickupGo.AddComponent<NetworkObject>();
                var pickup = pickupGo.AddComponent<ItemPickupInteractable>();
                pickup.InitFromInventory("item_vaccine_ultra", 1, vacDef, 100f);

                fixture.AttachRuntimeNetworkObjects(flowNet, survNet, pickupNet);
                yield return null;

                ps.CurrentRole = PlayerRole.Survivor;
                pickup.OnInteract(pc); // Real pickup into NetworkArray & despawn!
                yield return null;

                bool hasVaccine = inv.HasItem("item_vaccine_ultra");

                typeof(MatchFlowManager).GetField("extractionZone", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(flow, zone);
                typeof(MatchFlowManager).GetField("extractionHoldSeconds", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(flow, 0.2f);
                typeof(MatchFlowManager).GetMethod("StartExtraction", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(flow, null);

                var tickExtraction = typeof(MatchFlowManager).GetMethod("TickExtraction", BindingFlags.Instance | BindingFlags.NonPublic);
                for (int i = 0; i < 25 && flow.State != MatchState.Ended; i++)
                {
                    tickExtraction?.Invoke(flow, null);
                }

                // Attempt late OutbreakWin call on real MatchFlowManager -> must remain ContainmentWin (Idempotency)
                typeof(MatchFlowManager).GetMethod("EndMatch", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.Invoke(flow, new object[] { MatchResult.OutbreakWin, MatchEndReason.AllSurvivorsDown });

                MatchState finalState = flow.State;
                MatchResult finalResult = flow.Result;
                MatchEndReason finalReason = flow.EndReason;
                bool ok = hasVaccine
                          && finalState == MatchState.Ended
                          && finalResult == MatchResult.ContainmentWin
                          && finalReason == MatchEndReason.VaccineDelivered;

                flow.CancelInvoke();
                fixture.Cleanup();
                if (pickupGo != null) Object.Destroy(pickupGo);
                Object.Destroy(survGo);
                Object.Destroy(flowGo);
                Object.Destroy(zoneGo);
                Object.Destroy(fixtureGo);
                Object.Destroy(vacDef);
                Object.Destroy(db);
                Cleanup(spawnedObjects);
                PlayerRoleRegistry.Clear();

                if (!ok)
                {
                    context.Fail($"Phase 4 Failed: hasVaccine={hasVaccine}, State={finalState}, Result={finalResult}, Reason={finalReason}");
                    yield break;
                }

                context.Pass("Full E2E Match Lifecycle verified on real networked components: Role Assignment -> 3-Stage Generator + Sabotage -> Vial BFS -> Network Vaccine Pickup -> ExtractionZone Hold -> ContainmentWin (Idempotent).");
                yield break;
            }

            Cleanup(spawnedObjects);
            PlayerRoleRegistry.Clear();
            context.Block("Phases 1-3 passed in EditMode; run in PlayMode ('OUTBREAK QA -> Run Runtime Test Harness (PlayMode - Full Real Flows)') to execute Phase 4 live Fusion Extraction & Win.");
        }

        private static void Cleanup(List<GameObject> objects)
        {
            foreach (var go in objects)
            {
                if (go == null) continue;
                if (Application.isPlaying) Object.Destroy(go);
                else Object.DestroyImmediate(go);
            }
            objects.Clear();
        }
    }
}
#endif
