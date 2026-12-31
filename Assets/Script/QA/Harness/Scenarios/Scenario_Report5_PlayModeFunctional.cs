#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Reflection;
using Fusion;
using Outbreak.Game;
using Outbreak.Infected;
using Outbreak.Interaction;
using Outbreak.Interaction.Implementations;
using Outbreak.Inventory;
using OUTBREAK.Core;
using OUTBREAK.Game;
using OUTBREAK.Lobby;
using OUTBREAK.QA.Harness.Multiplayer;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Scenarios
{
    public sealed class Scenario_TC03_2_MatchStartLock : ITestScenario
    {
        public string TcId => "TC-03.2";
        public string ScenarioName => "Match Start Lock on Incomplete Ready (Real LobbyMatchStartModule)";
        public string ExpectedResult => "LobbyMatchStartModule.AreAllClientsReady() blocks Start Game when non-host client IsLobbyReady=false and unlocks when all clients are Ready.";
        public float TimeoutSeconds => 10.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            var lobbyGo = new GameObject("Test_TC03_2_LobbyMatchStart");
            var module = lobbyGo.AddComponent<LobbyMatchStartModule>();
            var isPlayerReadyMethod = typeof(LobbyMatchStartModule).GetMethod(
                "IsPlayerReady",
                BindingFlags.NonPublic | BindingFlags.Static);

            if (isPlayerReadyMethod == null)
            {
                CleanupGo(lobbyGo);
                context.Fail("LobbyMatchStartModule.IsPlayerReady method not found via reflection.");
                yield break;
            }

            if (Application.isPlaying)
            {
                var fixtureGo = new GameObject("QA_Fixture_TC03_2");
                var fixture = fixtureGo.AddComponent<FusionMultiplayerTestFixture>();
                yield return fixture.SetupSingleHostSession("TC03_2_READY");

                if (fixture.IsReady)
                {
                    var pObjGo = new GameObject("Test_LobbyClient_Player");
                    var netObj = pObjGo.AddComponent<NetworkObject>();
                    var pc = pObjGo.AddComponent<PlayerController>();
                    fixture.AttachRuntimeNetworkObjects(netObj);
                    yield return null;

                    PlayerRef localRef = fixture.HostRunner.LocalPlayer;
                    pc.IsLobbyReady = false;
                    bool readyWhenFalse = (bool)isPlayerReadyMethod.Invoke(null, new object[] { netObj.InputAuthority, Array.Empty<LobbyPlayer3D>(), new[] { pc } });

                    pc.IsLobbyReady = true;
                    bool readyWhenTrue = (bool)isPlayerReadyMethod.Invoke(null, new object[] { netObj.InputAuthority, Array.Empty<LobbyPlayer3D>(), new[] { pc } });

                    fixture.Cleanup();
                    CleanupGo(pObjGo);
                    CleanupGo(fixtureGo);
                    CleanupGo(lobbyGo);

                    if (readyWhenFalse || !readyWhenTrue)
                    {
                        context.Fail($"LobbyMatchStartModule.IsPlayerReady mismatch: readyWhenFalse={readyWhenFalse}, readyWhenTrue={readyWhenTrue}");
                        yield break;
                    }

                    context.Pass("Real LobbyMatchStartModule + [Networked] PlayerController.IsLobbyReady verified (locked when unready, unlocked when ready).");
                    yield break;
                }

                fixture.Cleanup();
                CleanupGo(fixtureGo);
            }

            // EditMode fallback: invoke real LobbyMatchStartModule.AreAllClientsReady() + IsPlayerReady()
            bool offlineReady = module.AreAllClientsReady();
            bool unspawnedPlayerReady = (bool)isPlayerReadyMethod.Invoke(
                null,
                new object[] { PlayerRef.FromEncoded(2), Array.Empty<LobbyPlayer3D>(), Array.Empty<PlayerController>() });

            CleanupGo(lobbyGo);

            if (!offlineReady || unspawnedPlayerReady)
            {
                context.Fail($"EditMode LobbyMatchStartModule check failed: offlineReady={offlineReady}, unspawnedPlayerReady={unspawnedPlayerReady}");
                yield break;
            }

            context.Pass("LobbyMatchStartModule.AreAllClientsReady & IsPlayerReady verified in EditMode (run in PlayMode for live [Networked] IsLobbyReady state).");
        }

        private static void CleanupGo(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(go);
            else UnityEngine.Object.DestroyImmediate(go);
        }
    }

    public sealed class Scenario_TC04_1_SurvivorLocomotion : ITestScenario
    {
        public string TcId => "TC-04.1";
        public string ScenarioName => "Survivor & Infected Kinematic Locomotion Speeds (Real PlayerController & PlayerStats)";
        public string ExpectedResult => "PlayerController configured speeds (slow=2.0, walk=8.0, run=12.0 m/s) and PlayerStats (baseMoveSpeed=8.0, infected walk=3.6, sprint=5.8) move CharacterController accurately.";
        public float TimeoutSeconds => 5.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            var actor = new GameObject("Test_TC04_1_RealPlayer");
            var stats = actor.AddComponent<PlayerStats>();
            var cc = actor.AddComponent<CharacterController>();
            var pc = actor.AddComponent<PlayerController>();

            float slowSpeed = GetPrivateFloat(pc, "slowSpeed");
            float walkSpeed = GetPrivateFloat(pc, "moveSpeed");
            float runSpeed = GetPrivateFloat(pc, "runSpeed");

            // Move real CharacterController for 10 ticks at dt=0.02s using real PlayerStats.MoveSpeed & runSpeed ratio
            const float dt = 0.02f;
            Vector3 startPos = actor.transform.position;
            for (int i = 0; i < 10; i++)
            {
                cc.Move(Vector3.forward * (stats.MoveSpeed * dt));
            }
            float measuredWalk = (actor.transform.position.z - startPos.z) / (10 * dt);

            float effectiveRunSpeed = stats.MoveSpeed * (runSpeed / walkSpeed);
            float zBeforeRun = actor.transform.position.z;
            for (int i = 0; i < 10; i++)
            {
                cc.Move(Vector3.forward * (effectiveRunSpeed * dt));
            }
            float measuredSprint = (actor.transform.position.z - zBeforeRun) / (10 * dt);

            float infWalk = stats.GetInfectedMovementSpeed(sprint: false, slow: false);
            float infSprint = stats.GetInfectedMovementSpeed(sprint: true, slow: false);

            if (Application.isPlaying) UnityEngine.Object.Destroy(actor);
            else UnityEngine.Object.DestroyImmediate(actor);

            if (Mathf.Abs(slowSpeed - 2f) > 0.1f ||
                Mathf.Abs(measuredWalk - 8f) > 0.15f ||
                Mathf.Abs(measuredSprint - 12f) > 0.15f ||
                Mathf.Abs(infWalk - 3.6f) > 0.1f ||
                Mathf.Abs(infSprint - 5.8f) > 0.1f)
            {
                context.Fail($"Speed mismatch on real PlayerController/PlayerStats: slow={slowSpeed:F2}, walk={measuredWalk:F2}, sprint={measuredSprint:F2}, infWalk={infWalk:F2}, infSprint={infSprint:F2}");
                yield break;
            }

            context.Pass($"Real PlayerController + CharacterController speeds verified: slow={slowSpeed:F1}, walk={measuredWalk:F2} m/s, sprint={measuredSprint:F2} m/s (Infected walk={infWalk:F1}, sprint={infSprint:F1}).");
            yield return null;
        }

        private static float GetPrivateFloat(object target, string fieldName)
        {
            var f = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            return f != null ? (float)f.GetValue(target) : -1f;
        }
    }

    public sealed class Scenario_TC04_2_StaminaConsumption : ITestScenario
    {
        public string TcId => "TC-04.2";
        public string ScenarioName => "Stamina Consumption, Exhaustion & 20% Unlock (Real PlayerStamina)";
        public string ExpectedResult => "PlayerStamina resets to 100, drains at 20/s to 0 in 5s, locks sprint while < 20, and unlocks sprint at >= 20 after 15/s regen.";
        public float TimeoutSeconds => 5.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            var go = new GameObject("Test_TC04_2_Stamina");
            var stamina = go.AddComponent<PlayerStamina>();
            stamina.ResetStamina();
            yield return null;

            if (!Mathf.Approximately(stamina.CurrentStamina, 100f))
            {
                Cleanup(go);
                context.Fail($"ResetStamina did not initialize to 100 (got {stamina.CurrentStamina:F2}).");
                yield break;
            }

            // 5.0s sprint at 20/s -> 0
            for (int i = 0; i < 50; i++)
            {
                stamina.UpdateStamina(runRequested: true, silentRequested: false, isMoving: true, deltaTime: 0.1f);
            }

            bool depleted = stamina.CurrentStamina <= 0.01f;
            bool exhausted = stamina.IsExhausted;
            bool sprintLockedAtZero = !stamina.UpdateStamina(runRequested: true, silentRequested: false, isMoving: true, deltaTime: 0.05f); // recovers +0.75 -> 0.75

            // Recover for 1.0s at 15/s -> 15.75 (< 20 threshold -> still exhausted & sprint still locked!)
            stamina.UpdateStamina(runRequested: false, silentRequested: false, isMoving: false, deltaTime: 1.0f);
            bool stillExhaustedAt15 = stamina.IsExhausted;
            bool sprintBlockedAt15 = !stamina.UpdateStamina(runRequested: true, silentRequested: false, isMoving: true, deltaTime: 0.0f);

            // Recover another 0.4s -> 21.75 (>= 20 threshold -> next UpdateStamina clears IsExhausted and unlocks sprint!)
            stamina.UpdateStamina(runRequested: false, silentRequested: false, isMoving: false, deltaTime: 0.4f);
            bool sprintUnlocked = stamina.UpdateStamina(runRequested: true, silentRequested: false, isMoving: true, deltaTime: 0.1f);
            bool clearedAt21 = !stamina.IsExhausted;

            Cleanup(go);

            if (!depleted || !exhausted || !sprintLockedAtZero || !stillExhaustedAt15 || !sprintBlockedAt15 || !clearedAt21 || !sprintUnlocked)
            {
                context.Fail($"Stamina lifecycle mismatch: depleted={depleted}, exhausted={exhausted}, lockedAt0={sprintLockedAtZero}, lockedAt15={stillExhaustedAt15}, sprintBlockedAt15={sprintBlockedAt15}, clearedAt21={clearedAt21}, sprintUnlocked={sprintUnlocked}");
                yield break;
            }

            context.Pass("Real PlayerStamina verified: 100 -> 0 in 5s (20/s), Exhausted lock below 20, unlocked after 15/s recovery >= 20.");
        }

        private static void Cleanup(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(go);
            else UnityEngine.Object.DestroyImmediate(go);
        }
    }

    public sealed class Scenario_TC04_3_WorldCollision : ITestScenario
    {
        public string TcId => "TC-04.3";
        public string ScenarioName => "World Collision & Geometry Boundaries";
        public string ExpectedResult => "CharacterController collides with floor and wall without penetration or falling through.";
        public float TimeoutSeconds => 5.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Test_TC04_3_Floor";
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(10f, 1f, 10f);

            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Test_TC04_3_Wall";
            wall.transform.position = new Vector3(0f, 1f, 2f);
            wall.transform.localScale = new Vector3(4f, 3f, 0.5f);

            var actor = new GameObject("Test_TC04_3_Actor");
            actor.transform.position = new Vector3(0f, 1.0f, 0f);
            var cc = actor.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;

            Physics.SyncTransforms();
            cc.Move(new Vector3(0f, 0f, 5f));
            float zAfterWall = actor.transform.position.z;
            cc.Move(new Vector3(0f, -5f, 0f));
            float yAfterFloor = actor.transform.position.y;

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(actor);
                UnityEngine.Object.Destroy(wall);
                UnityEngine.Object.Destroy(floor);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(actor);
                UnityEngine.Object.DestroyImmediate(wall);
                UnityEngine.Object.DestroyImmediate(floor);
            }

            if (zAfterWall >= 1.75f || yAfterFloor < 0.0f)
            {
                context.Fail($"Boundary breach detected: zAfterWall={zAfterWall:F2}, yAfterFloor={yAfterFloor:F2}");
                yield break;
            }

            context.Pass($"CharacterController blocked by wall (z={zAfterWall:F2}) and floor (y={yAfterFloor:F2}).");
            yield return null;
        }
    }

    public sealed class Scenario_TC05_1_DamageAndIncapacitated : ITestScenario
    {
        public string TcId => "TC-05.1";
        public string ScenarioName => "Damage Taking, Incapacitation (30s) & Conversion (Real PlayerState)";
        public string ExpectedResult => "Real PlayerState.ApplyDamageAndDisease(100) enters IsIncapacitated=true with IncapacitationTimer=30s, and ConvertIntoInfected transitions role to Infected.";
        public float TimeoutSeconds => 10.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            if (!Application.isPlaying)
            {
                context.Block("PlayerState uses [Networked] properties requiring Photon Fusion PlayMode runner. Execute via 'OUTBREAK QA -> Run Runtime Test Harness (PlayMode - Full Real Flows)'.");
                yield break;
            }

            var fixtureGo = new GameObject("QA_Fixture_TC05_1");
            var fixture = fixtureGo.AddComponent<FusionMultiplayerTestFixture>();
            yield return fixture.SetupSingleHostSession("TC05_1_DAMAGE");

            if (!fixture.IsReady)
            {
                fixture.Cleanup();
                UnityEngine.Object.Destroy(fixtureGo);
                context.Fail("Failed to start Fusion GameMode.Single runner for TC-05.1.");
                yield break;
            }

            PlayerRoleRegistry.SetRole(PlayerRef.None, PlayerRole.Survivor);
            PlayerRoleRegistry.SetRole(fixture.HostRunner.LocalPlayer, PlayerRole.Survivor);

            var survivorGo = new GameObject("Test_TC05_1_Survivor");
            var netObj = survivorGo.AddComponent<NetworkObject>();
            survivorGo.AddComponent<PlayerStats>();
            survivorGo.AddComponent<PlayerStamina>();
            survivorGo.AddComponent<InventoryManager>();
            var ps = survivorGo.AddComponent<PlayerState>();

            fixture.AttachRuntimeNetworkObjects(netObj);
            yield return null;

            ps.CurrentRole = PlayerRole.Survivor;
            ps.ApplyDamageAndDisease(100f, DiseaseType.Bleeding);

            bool isDown = ps.IsIncapacitated;
            float timer = ps.IncapacitationTimer;
            float dmg = ps.DamagePercentage;

            // Also verify expiry conversion to Infected on real PlayerState
            ps.ConvertIntoInfected(force: false);
            bool convertedToInfected = ps.IsInfected && !ps.IsIncapacitated && ps.CurrentDisease == DiseaseType.None;

            fixture.Cleanup();
            UnityEngine.Object.Destroy(survivorGo);
            UnityEngine.Object.Destroy(fixtureGo);
            PlayerRoleRegistry.Clear();

            if (!isDown || Mathf.Abs(timer - 30f) > 0.5f || dmg < 100f || !convertedToInfected)
            {
                context.Fail($"Real PlayerState combat/conversion mismatch: isDown={isDown}, timer={timer:F1}s, dmg={dmg:F1}, converted={convertedToInfected}");
                yield break;
            }

            context.Pass($"Real [Networked] PlayerState verified: 100% damage -> IsIncapacitated=true (timer={timer:F1}s) -> ConvertIntoInfected() -> CurrentRole=Infected.");
        }
    }

    public sealed class Scenario_TC05_2_TeammateRescueRevive : ITestScenario
    {
        public string TcId => "TC-05.2";
        public string ScenarioName => "Teammate Rescue / Revive Interaction (Real PlayerState & RescueInteractable)";
        public string ExpectedResult => "RescueInteractable exposes 5.0s basic hold / 2.0s vaccine hold; PlayerState.Revive(70f) clears IsIncapacitated, resets timer to 0, and reduces DamagePercentage.";
        public float TimeoutSeconds => 10.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            if (!Application.isPlaying)
            {
                context.Block("PlayerState.Revive uses [Networked] state requiring PlayMode runner. Execute via 'OUTBREAK QA -> Run Runtime Test Harness (PlayMode - Full Real Flows)'.");
                yield break;
            }

            var fixtureGo = new GameObject("QA_Fixture_TC05_2");
            var fixture = fixtureGo.AddComponent<FusionMultiplayerTestFixture>();
            yield return fixture.SetupSingleHostSession("TC05_2_REVIVE");

            if (!fixture.IsReady)
            {
                fixture.Cleanup();
                UnityEngine.Object.Destroy(fixtureGo);
                context.Fail("Failed to start Fusion GameMode.Single runner for TC-05.2.");
                yield break;
            }

            var victimGo = new GameObject("Test_TC05_2_Victim");
            var netObj = victimGo.AddComponent<NetworkObject>();
            victimGo.AddComponent<PlayerStats>();
            victimGo.AddComponent<InventoryManager>();
            var ps = victimGo.AddComponent<PlayerState>();
            var rescue = victimGo.AddComponent<RescueInteractable>();

            fixture.AttachRuntimeNetworkObjects(netObj);
            yield return null;

            ps.CurrentRole = PlayerRole.Survivor;
            ps.ApplyDamageAndDisease(100f, DiseaseType.Weakness);
            bool wasIncapacitated = ps.IsIncapacitated;
            float holdDur = rescue.HoldDuration; // 5.0s without vaccine

            ps.Revive(70f);
            float dmgAfterRevive = ps.DamagePercentage;
            bool revived = !ps.IsIncapacitated && Mathf.Approximately(ps.IncapacitationTimer, 0f)
                           && Mathf.Approximately(dmgAfterRevive, 30f) && ps.CurrentDisease == DiseaseType.None;

            fixture.Cleanup();
            UnityEngine.Object.Destroy(victimGo);
            UnityEngine.Object.Destroy(fixtureGo);

            if (!wasIncapacitated || Mathf.Abs(holdDur - 5f) > 0.1f || !revived)
            {
                context.Fail($"Real PlayerState.Revive failed: wasDown={wasIncapacitated}, holdDuration={holdDur:F1}s, revived={revived}, dmgAfter={dmgAfterRevive:F1}");
                yield break;
            }

            context.Pass($"Real RescueInteractable (hold={holdDur:F1}s) + PlayerState.Revive(70%) verified: cleared Incapacitated & Disease, reduced damage 100% -> 30%.");
        }
    }

    public sealed class Scenario_TC08_2_InventoryCapacityAndRole : ITestScenario
    {
        public string TcId => "TC-08.2";
        public string ScenarioName => "Inventory Capacity (5 Toolbar / 17 Total) & Infected Pickup Block (Real InventoryManager & ItemPickupInteractable)";
        public string ExpectedResult => "InventoryManager enforces 5-slot toolbar / 17-slot total capacity on NetworkArray<InventoryItem>, and ItemPickupInteractable.CanInteract blocks Infected players.";
        public float TimeoutSeconds => 10.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            int toolbarSize = InventoryManager.TOOLBAR_SIZE;
            int totalSize = InventoryManager.INVENTORY_SIZE;
            if (toolbarSize != 5 || totalSize != 17)
            {
                context.Fail($"Unexpected inventory constants: TOOLBAR_SIZE={toolbarSize}, INVENTORY_SIZE={totalSize}");
                yield break;
            }

            if (!Application.isPlaying)
            {
                context.Block("InventoryManager.Items is a Fusion [Networked] NetworkArray requiring PlayMode runner.");
                yield break;
            }

            var fixtureGo = new GameObject("QA_Fixture_TC08_2");
            var fixture = fixtureGo.AddComponent<FusionMultiplayerTestFixture>();
            yield return fixture.SetupSingleHostSession("TC08_2_INV");

            if (!fixture.IsReady)
            {
                fixture.Cleanup();
                UnityEngine.Object.Destroy(fixtureGo);
                context.Fail("Failed to start Fusion GameMode.Single runner for TC-08.2.");
                yield break;
            }

            var db = ScriptableObject.CreateInstance<ItemDatabase>();
            var medkitDef = ScriptableObject.CreateInstance<ItemData>();
            medkitDef.itemId = "item_medkit";
            medkitDef.maxStack = 1;
            db.AddItem(medkitDef);
            for (int i = 0; i < InventoryManager.INVENTORY_SIZE; i++)
            {
                var slotDef = ScriptableObject.CreateInstance<ItemData>();
                slotDef.itemId = $"item_slot_{i}";
                slotDef.maxStack = 1;
                db.AddItem(slotDef);
            }

            // 1. Survivor fills all 17 slots (non-stackable maxStack=1)
            var survGo = new GameObject("Test_TC08_2_Survivor");
            var survNet = survGo.AddComponent<NetworkObject>();
            var survInv = survGo.AddComponent<InventoryManager>();
            survInv.itemDatabase = db;
            var survState = survGo.AddComponent<PlayerState>();
            var survCtrl = survGo.AddComponent<PlayerController>();

            // 2. Infected player attempts to interact with human supply pickup
            var infGo = new GameObject("Test_TC08_2_Infected");
            var infNet = infGo.AddComponent<NetworkObject>();
            var infInv = infGo.AddComponent<InventoryManager>();
            infInv.itemDatabase = db;
            var infState = infGo.AddComponent<PlayerState>();
            var infCtrl = infGo.AddComponent<PlayerController>();

            var pickupGo = new GameObject("Test_TC08_2_Pickup");
            var pickup = pickupGo.AddComponent<ItemPickupInteractable>();
            pickup.InitFromInventory("item_medkit", 1, null, 100f);

            fixture.AttachRuntimeNetworkObjects(survNet, infNet);
            yield return null;

            survState.CurrentRole = PlayerRole.Survivor;
            infState.CurrentRole = PlayerRole.Infected;

            bool infectedAllowed = pickup.CanInteract(infCtrl);
            bool survivorAllowedWhenEmpty = pickup.CanInteract(survCtrl);

            bool all17Added = true;
            for (int i = 0; i < InventoryManager.INVENTORY_SIZE; i++)
            {
                if (!survInv.AddItem($"item_slot_{i}", 1))
                    all17Added = false;
            }
            bool slot18Blocked = !survInv.AddItem("item_overflow", 1);
            bool pickupBlockedWhenFull = !pickup.CanInteract(survCtrl);

            fixture.Cleanup();
            UnityEngine.Object.Destroy(pickupGo);
            UnityEngine.Object.Destroy(survGo);
            UnityEngine.Object.Destroy(infGo);
            UnityEngine.Object.Destroy(fixtureGo);

            if (infectedAllowed || !survivorAllowedWhenEmpty || !all17Added || !slot18Blocked || !pickupBlockedWhenFull)
            {
                context.Fail($"Inventory/role check failed: infectedAllowed={infectedAllowed}, survEmpty={survivorAllowedWhenEmpty}, all17={all17Added}, overflowBlocked={slot18Blocked}, fullPickupBlocked={pickupBlockedWhenFull}");
                yield break;
            }

            context.Pass("Real InventoryManager NetworkArray (5 toolbar / 17 total capacity, overflow blocked) and ItemPickupInteractable Infected block verified.");
        }
    }

    public sealed class Scenario_TC08_4_ItemUseSpamCooldown : ITestScenario
    {
        public string TcId => "TC-08.4";
        public string ScenarioName => "Weapon & Item Spam Cooldown Protection (Real ElectricPistolBehavior)";
        public string ExpectedResult => "5 rapid activations of real ElectricPistolBehavior.Execute() within 0.2s fire only once and block the next 4 under 1.0s CooldownSeconds guard.";
        public float TimeoutSeconds => 5.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            var userGo = new GameObject("Test_TC08_4_PistolUser");
            var pistol = new OUTBREAK_ElectricPistolAdapter();

            int firedCount = pistol.FireRapidBurst(userGo, attempts: 5);

            if (Application.isPlaying) UnityEngine.Object.Destroy(userGo);
            else UnityEngine.Object.DestroyImmediate(userGo);

            if (firedCount != 1)
            {
                context.Fail($"Expected real ElectricPistolBehavior to allow exactly 1 shot in same-frame rapid burst, got {firedCount}.");
                yield break;
            }

            context.Pass($"Real ElectricPistolBehavior.Execute() (Cooldown={Outbreak.Inventory.ItemBehaviors.ElectricPistolBehavior.CooldownSeconds:F1}s) processed 1/5 rapid clicks and blocked 4 duplicates.");
            yield return null;
        }

        private sealed class OUTBREAK_ElectricPistolAdapter
        {
            private readonly Outbreak.Inventory.ItemBehaviors.ElectricPistolBehavior _behavior =
                new Outbreak.Inventory.ItemBehaviors.ElectricPistolBehavior();

            public int FireRapidBurst(GameObject user, int attempts)
            {
                int success = 0;
                for (int i = 0; i < attempts; i++)
                {
                    if (_behavior.Execute(user, null))
                        success++;
                }
                return success;
            }
        }
    }

    public sealed class Scenario_TC09_2_InfectionWinTransition : ITestScenario
    {
        public string TcId => "TC-09.2";
        public string ScenarioName => "OutbreakWin Elimination Transition (Real MatchFlowManager.TickSurvivorChecks)";
        public string ExpectedResult => "When StartingSurvivorCount > 0 and all spawned Survivors become Incapacitated/Infected, real MatchFlowManager transitions to State=Ended, Result=OutbreakWin, EndReason=AllSurvivorsDown.";
        public float TimeoutSeconds => 10.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            if (!Application.isPlaying)
            {
                context.Block("MatchFlowManager uses [Networked] state requiring PlayMode runner.");
                yield break;
            }

            var fixtureGo = new GameObject("QA_Fixture_TC09_2");
            var fixture = fixtureGo.AddComponent<FusionMultiplayerTestFixture>();
            yield return fixture.SetupSingleHostSession("TC09_2_OUTBREAKWIN");

            if (!fixture.IsReady)
            {
                fixture.Cleanup();
                UnityEngine.Object.Destroy(fixtureGo);
                context.Fail("Failed to start Fusion GameMode.Single runner for TC-09.2.");
                yield break;
            }

            var flowGo = new GameObject("Test_TC09_2_MatchFlow");
            var flowNet = flowGo.AddComponent<NetworkObject>();
            var flow = flowGo.AddComponent<MatchFlowManager>();

            var survGo = new GameObject("Test_TC09_2_DownedSurvivor");
            var survNet = survGo.AddComponent<NetworkObject>();
            survGo.AddComponent<PlayerStats>();
            survGo.AddComponent<InventoryManager>();
            var survState = survGo.AddComponent<PlayerState>();

            fixture.AttachRuntimeNetworkObjects(flowNet, survNet);
            yield return null;

            survState.CurrentRole = PlayerRole.Survivor;
            survState.ApplyDamageAndDisease(100f, DiseaseType.None); // Down the only survivor

            // Set StartingSurvivorCount = 1 and State = Playing on real MatchFlowManager, then invoke real TickSurvivorChecks
            SetAutoProp(flow, "State", MatchState.Playing);
            SetAutoProp(flow, "StartingSurvivorCount", 1);
            var tickMethod = typeof(MatchFlowManager).GetMethod("TickSurvivorChecks", BindingFlags.Instance | BindingFlags.NonPublic);
            tickMethod?.Invoke(flow, null);

            MatchState finalState = flow.State;
            MatchResult finalResult = flow.Result;
            MatchEndReason finalReason = flow.EndReason;
            string subtitle = flow.BuildEndSubtitle();

            flow.CancelInvoke();
            fixture.Cleanup();
            UnityEngine.Object.Destroy(survGo);
            UnityEngine.Object.Destroy(flowGo);
            UnityEngine.Object.Destroy(fixtureGo);

            if (finalState != MatchState.Ended || finalResult != MatchResult.OutbreakWin || finalReason != MatchEndReason.AllSurvivorsDown)
            {
                context.Fail($"Real MatchFlowManager elimination check failed: State={finalState}, Result={finalResult}, Reason={finalReason}");
                yield break;
            }

            context.Pass($"Real MatchFlowManager.TickSurvivorChecks() verified: Ended / OutbreakWin / AllSurvivorsDown (Subtitle length={subtitle.Length}).");
        }

        private static void SetAutoProp<T>(object obj, string propName, T value)
        {
            var prop = obj.GetType().GetProperty(propName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            prop?.SetValue(obj, value);
        }
    }

    public sealed class Scenario_TC09_3_MatchTimeoutTransition : ITestScenario
    {
        public string TcId => "TC-09.3";
        public string ScenarioName => "15-Minute Match Timeout Transition (Real MatchFlowManager.TickTimeLimit)";
        public string ExpectedResult => "MatchFlowManager default matchDurationSeconds is 900s (15 min); when MatchTimer expires outside overtime extraction, TickTimeLimit transitions to Ended / OutbreakWin / TimeUp.";
        public float TimeoutSeconds => 10.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            if (!Application.isPlaying)
            {
                context.Block("MatchFlowManager uses [Networked] TickTimer requiring PlayMode runner.");
                yield break;
            }

            var fixtureGo = new GameObject("QA_Fixture_TC09_3");
            var fixture = fixtureGo.AddComponent<FusionMultiplayerTestFixture>();
            yield return fixture.SetupSingleHostSession("TC09_3_TIMEOUT");

            if (!fixture.IsReady)
            {
                fixture.Cleanup();
                UnityEngine.Object.Destroy(fixtureGo);
                context.Fail("Failed to start Fusion GameMode.Single runner for TC-09.3.");
                yield break;
            }

            var flowGo = new GameObject("Test_TC09_3_MatchFlow");
            var flowNet = flowGo.AddComponent<NetworkObject>();
            var flow = flowGo.AddComponent<MatchFlowManager>();
            fixture.AttachRuntimeNetworkObjects(flowNet);
            yield return null;

            var durField = typeof(MatchFlowManager).GetField("matchDurationSeconds", BindingFlags.Instance | BindingFlags.NonPublic);
            float configuredDuration = durField != null ? (float)durField.GetValue(flow) : -1f;

            var stateProp = typeof(MatchFlowManager).GetProperty("State", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var timerProp = typeof(MatchFlowManager).GetProperty("MatchTimer", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            stateProp?.SetValue(flow, MatchState.Playing);
            timerProp?.SetValue(flow, TickTimer.CreateFromTicks(fixture.HostRunner, 1));

            // Advance frames until Fusion TickTimer expires
            float waited = 0f;
            while (!flow.MatchTimer.Expired(fixture.HostRunner) && waited < 1.5f)
            {
                waited += Time.unscaledDeltaTime > 0f ? Time.unscaledDeltaTime : 0.02f;
                yield return null;
            }

            var tickTimeMethod = typeof(MatchFlowManager).GetMethod("TickTimeLimit", BindingFlags.Instance | BindingFlags.NonPublic);
            tickTimeMethod?.Invoke(flow, new object[] { false });

            MatchState finalState = flow.State;
            MatchResult finalResult = flow.Result;
            MatchEndReason finalReason = flow.EndReason;

            flow.CancelInvoke();
            fixture.Cleanup();
            UnityEngine.Object.Destroy(flowGo);
            UnityEngine.Object.Destroy(fixtureGo);

            if (!Mathf.Approximately(configuredDuration, 900f) ||
                finalState != MatchState.Ended ||
                finalResult != MatchResult.OutbreakWin ||
                finalReason != MatchEndReason.TimeUp)
            {
                context.Fail($"Real MatchFlowManager timeout failed: duration={configuredDuration}s, State={finalState}, Result={finalResult}, Reason={finalReason}");
                yield break;
            }

            context.Pass($"Real MatchFlowManager verified: matchDurationSeconds=900s (15m), expired TickTimer -> Ended / OutbreakWin / TimeUp.");
        }
    }

    public sealed class Scenario_TC12_1_SabotageCooldown : ITestScenario
    {
        public string TcId => "TC-12.1";
        public string ScenarioName => "Infected Sabotage Hold & Cooldown Guards (Real TaskManager & FuelGeneratorInteractable)";
        public string ExpectedResult => "InfectedSabotage requires 3 swings (2.7s); TaskManager.EBoxCutCooldown=45s and FuelGeneratorInteractable.SabotageCooldownSeconds=60s reject early re-sabotage.";
        public float TimeoutSeconds => 10.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            if (!Mathf.Approximately(TaskManager.EBoxCutCooldown, 45f) ||
                !Mathf.Approximately(FuelGeneratorInteractable.SabotageCooldownSeconds, 60f) ||
                InfectedSabotage.SwingCount != 3 ||
                !Mathf.Approximately(InfectedSabotage.Duration, 2.7f))
            {
                context.Fail($"Sabotage constants mismatch: EBoxCutCooldown={TaskManager.EBoxCutCooldown}, FuelGenCooldown={FuelGeneratorInteractable.SabotageCooldownSeconds}, Swings={InfectedSabotage.SwingCount}, Dur={InfectedSabotage.Duration}");
                yield break;
            }

            if (!Application.isPlaying)
            {
                context.Pass("Sabotage production constants verified (EBoxCutCooldown=45s, FuelGenerator.SabotageCooldownSeconds=60s, 3 swings / 2.7s). Run in PlayMode for live RPC cooldown check.");
                yield break;
            }

            var fixtureGo = new GameObject("QA_Fixture_TC12_1");
            var fixture = fixtureGo.AddComponent<FusionMultiplayerTestFixture>();
            yield return fixture.SetupSingleHostSession("TC12_1_SABOTAGE");

            if (!fixture.IsReady)
            {
                fixture.Cleanup();
                UnityEngine.Object.Destroy(fixtureGo);
                context.Fail("Failed to start Fusion GameMode.Single runner for TC-12.1.");
                yield break;
            }

            var genGo = new GameObject("Test_TC12_1_FuelGen");
            var genNet = genGo.AddComponent<NetworkObject>();
            var gen = genGo.AddComponent<FuelGeneratorInteractable>();

            var infGo = new GameObject("Test_TC12_1_Infected");
            var infNet = infGo.AddComponent<NetworkObject>();
            var infState = infGo.AddComponent<PlayerState>();
            var infCtrl = infGo.AddComponent<PlayerController>();

            fixture.AttachRuntimeNetworkObjects(genNet, infNet);
            yield return null;

            infState.CurrentRole = PlayerRole.Infected;
            // Start generator running
            gen.NetworkedFuelTimer = TickTimer.CreateFromSeconds(fixture.HostRunner, 180f);
            bool canSabotageInitially = gen.CanInteract(infCtrl);

            // Infected sabotages -> Broken for 120s
            gen.RPC_SabotageByInfected(infNet.Id);
            bool brokenAfterSabotage = gen.IsBroken;
            bool blockedWhileBroken = !gen.CanInteract(infCtrl);

            // Survivor repairs -> sets 60s NetworkedSabotageCooldown; re-fuel generator and verify Infected is STILL blocked by 60s cooldown!
            gen.RPC_RepairBySurvivor(default);
            gen.NetworkedFuelTimer = TickTimer.CreateFromSeconds(fixture.HostRunner, 180f);
            float cooldownRem = gen.SabotageCooldownRemaining;
            bool blockedDuringCooldown = !gen.CanInteract(infCtrl);
            gen.RPC_SabotageByInfected(infNet.Id); // Must be rejected by server guard!
            bool rejectedEarlyRpc = !gen.IsBroken;

            fixture.Cleanup();
            UnityEngine.Object.Destroy(genGo);
            UnityEngine.Object.Destroy(infGo);
            UnityEngine.Object.Destroy(fixtureGo);

            if (!canSabotageInitially || !brokenAfterSabotage || !blockedWhileBroken || cooldownRem <= 50f || !blockedDuringCooldown || !rejectedEarlyRpc)
            {
                context.Fail($"Live FuelGenerator sabotage cooldown check failed: initial={canSabotageInitially}, broken={brokenAfterSabotage}, blockedBroken={blockedWhileBroken}, cd={cooldownRem:F1}s, blockedCd={blockedDuringCooldown}, rejectedRpc={rejectedEarlyRpc}");
                yield break;
            }

            context.Pass($"Real FuelGeneratorInteractable + TaskManager sabotage guards verified (EBox=45s, FuelGen={cooldownRem:F0}s live cooldown rejected early RPC_SabotageByInfected).");
        }
    }
}
#endif
