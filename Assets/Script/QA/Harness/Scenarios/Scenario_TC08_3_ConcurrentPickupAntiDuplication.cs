#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Fusion;
using Outbreak.Interaction;
using Outbreak.Inventory;
using OUTBREAK.Core;
using OUTBREAK.Game;
using OUTBREAK.QA.Harness.Multiplayer;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Scenarios
{
    public class Scenario_TC08_3_ConcurrentPickupAntiDuplication : ITestScenario
    {
        public string TcId => "TC-08.3";
        public string ScenarioName => "Concurrent Pickup Anti-Duplication on StateAuthority (Real ItemPickupInteractable)";
        public string ExpectedResult => "When two Survivors invoke ItemPickupInteractable.OnInteract on the same networked pickup simultaneously, StateAuthority grants the item to exactly 1 player and despawns it so total count across both inventories equals 1.";
        public float TimeoutSeconds => 15.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            if (!Application.isPlaying)
            {
                context.Block("Concurrent pickup authority requires PlayMode Fusion runner.");
                yield break;
            }

            var fixtureGo = new GameObject("QA_Multiplayer_Fixture_TC08_3");
            var fixture = fixtureGo.AddComponent<FusionMultiplayerTestFixture>();

            // Use GameMode.Single StateAuthority session (or 2-node session if desired) to verify authoritative anti-duplication
            yield return fixture.SetupSingleHostSession("TC08_CONCURRENT", 8f);

            if (!fixture.IsReady)
            {
                fixture.Cleanup();
                Object.Destroy(fixtureGo);
                context.Block("Could not initialize Fusion runner for TC-08.3.");
                yield break;
            }

            var db = ScriptableObject.CreateInstance<ItemDatabase>();
            var vacDef = ScriptableObject.CreateInstance<ItemData>();
            vacDef.itemId = "item_vaccine_ultra";
            vacDef.itemName = "Master Vaccine";
            vacDef.maxStack = 1;
            db.AddItem(vacDef);

            var p1Go = new GameObject("Test_TC08_3_Survivor1");
            var p1Net = p1Go.AddComponent<NetworkObject>();
            var p1Inv = p1Go.AddComponent<InventoryManager>();
            p1Inv.itemDatabase = db;
            var p1State = p1Go.AddComponent<PlayerState>();
            var p1Ctrl = p1Go.AddComponent<PlayerController>();

            var p2Go = new GameObject("Test_TC08_3_Survivor2");
            var p2Net = p2Go.AddComponent<NetworkObject>();
            var p2Inv = p2Go.AddComponent<InventoryManager>();
            p2Inv.itemDatabase = db;
            var p2State = p2Go.AddComponent<PlayerState>();
            var p2Ctrl = p2Go.AddComponent<PlayerController>();

            var pickupGo = new GameObject("Test_TC08_3_SingleVaccine");
            var pickupNet = pickupGo.AddComponent<NetworkObject>();
            var pickup = pickupGo.AddComponent<ItemPickupInteractable>();
            pickup.InitFromInventory("item_vaccine_ultra", 1, vacDef, 100f);

            fixture.AttachRuntimeNetworkObjects(p1Net, p2Net, pickupNet);
            yield return null;

            p1State.CurrentRole = PlayerRole.Survivor;
            p2State.CurrentRole = PlayerRole.Survivor;

            // Both players attempt to pick up the exact same NetworkObject on the same frame!
            pickup.OnInteract(p1Ctrl);
            if (pickup != null)
            {
                pickup.OnInteract(p2Ctrl);
            }

            yield return null;

            int p1Count = p1Inv.CountItem("item_vaccine_ultra");
            int p2Count = p2Inv.CountItem("item_vaccine_ultra");
            int totalGranted = p1Count + p2Count;
            bool despawned = pickupNet == null || !pickupNet.IsValid;

            fixture.Cleanup();
            if (pickupGo != null) Object.Destroy(pickupGo);
            Object.Destroy(p1Go);
            Object.Destroy(p2Go);
            Object.Destroy(fixtureGo);

            if (totalGranted != 1 || p1Count != 1 || p2Count != 0 || !despawned)
            {
                context.Fail($"Item duplication or despawn bug! p1Count={p1Count}, p2Count={p2Count}, total={totalGranted}, despawned={despawned}");
                yield break;
            }

            context.Pass("Real ItemPickupInteractable StateAuthority anti-duplication verified: concurrent OnInteract granted item to Survivor 1 (x1), Survivor 2 got 0, and NetworkObject despawned immediately.");
        }
    }
}
#endif
