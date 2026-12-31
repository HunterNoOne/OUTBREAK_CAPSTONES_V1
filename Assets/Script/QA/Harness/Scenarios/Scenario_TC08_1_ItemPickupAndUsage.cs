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
    public class Scenario_TC08_1_ItemPickupAndUsage : ITestScenario
    {
        public string TcId => "TC-08.1";
        public string ScenarioName => "Inventory Pickup and Consumable Usage (Real NetworkArray & UseItem)";
        public string ExpectedResult => "Survivor picks up 2x item_medkit into real NetworkArray<InventoryItem>, and UseItem(slot) heals DamagePercentage by 40% while decrementing stack 2 -> 1 -> 0.";
        public float TimeoutSeconds => 10.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            if (!Application.isPlaying)
            {
                context.Block("InventoryManager NetworkArray requires PlayMode Fusion runner.");
                yield break;
            }

            var fixtureGo = new GameObject("QA_Fixture_TC08_1");
            var fixture = fixtureGo.AddComponent<FusionMultiplayerTestFixture>();
            yield return fixture.SetupSingleHostSession("TC08_1_PICKUP");

            if (!fixture.IsReady)
            {
                fixture.Cleanup();
                Object.Destroy(fixtureGo);
                context.Fail("Failed to start Fusion GameMode.Single runner for TC-08.1.");
                yield break;
            }

            var db = ScriptableObject.CreateInstance<ItemDatabase>();
            var medkitData = ScriptableObject.CreateInstance<ItemData>();
            medkitData.itemId = "item_medkit";
            medkitData.itemName = "Medical Bandage";
            medkitData.maxStack = 5;
            medkitData.itemType = ItemType.Consumable;
            medkitData.actionType = ItemActionType.Consumable;
            db.AddItem(medkitData);

            var playerGo = new GameObject("Test_TC08_1_Survivor");
            var playerNet = playerGo.AddComponent<NetworkObject>();
            playerGo.AddComponent<PlayerStats>();
            playerGo.AddComponent<PlayerStamina>();
            var inv = playerGo.AddComponent<InventoryManager>();
            inv.itemDatabase = db;
            var ps = playerGo.AddComponent<PlayerState>();
            var pc = playerGo.AddComponent<PlayerController>();

            var itemGo = new GameObject("Test_TC08_1_MedkitPickup");
            var itemNet = itemGo.AddComponent<NetworkObject>();
            var pickup = itemGo.AddComponent<ItemPickupInteractable>();
            pickup.InitFromInventory("item_medkit", 2, medkitData, 100f);

            fixture.AttachRuntimeNetworkObjects(playerNet, itemNet);
            yield return null;

            ps.CurrentRole = PlayerRole.Survivor;
            ps.ApplyDamageAndDisease(60f, DiseaseType.None); // Damaged to 60%

            bool canInteract = pickup.CanInteract(pc);
            pickup.OnInteract(pc);
            yield return null;

            int countAfterPickup = inv.CountItem("item_medkit");
            inv.HasItem("item_medkit", out int slotIdx);
            bool usedFirst = slotIdx >= 0 && inv.UseItem(slotIdx);
            int countAfterFirstUse = inv.CountItem("item_medkit");
            float dmgAfterHeal = ps.DamagePercentage;

            bool usedSecond = slotIdx >= 0 && inv.UseItem(slotIdx);
            int countAfterSecondUse = inv.CountItem("item_medkit");

            fixture.Cleanup();
            if (itemGo != null) Object.Destroy(itemGo);
            Object.Destroy(playerGo);
            Object.Destroy(fixtureGo);
            Object.Destroy(medkitData);
            Object.Destroy(db);

            if (!canInteract || countAfterPickup != 2 || !usedFirst || countAfterFirstUse != 1 || dmgAfterHeal > 20.5f || !usedSecond || countAfterSecondUse != 0)
            {
                context.Fail($"Pickup/consumption failed: canInteract={canInteract}, picked={countAfterPickup}, used1={usedFirst} (left={countAfterFirstUse}, dmg={dmgAfterHeal:F1}), used2={usedSecond} (left={countAfterSecondUse})");
                yield break;
            }

            context.Pass("Real ItemPickupInteractable -> InventoryManager NetworkArray (x2) -> UseItem() healed 60%->20% and decremented stack 2->1->0.");
        }
    }
}
#endif
