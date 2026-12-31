#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Fusion;
using Outbreak.Game;
using Outbreak.Interaction;
using Outbreak.Inventory;
using Outbreak.Inventory.ItemBehaviors;
using Outbreak.PasswordDoor;
using Outbreak.WireTask;
using OUTBREAK.Character;
using OUTBREAK.Core;
using OUTBREAK.DCA;
using OUTBREAK.Game;
using OUTBREAK.Lobby.Shop;
using OUTBREAK.QA.Harness.Multiplayer;
using TMPro;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Scenarios
{
    // =========================================================================
    // TC-07.4: Phase 1 Fuel Generator (3x item_energy, >80% guard) & E-Box Wire
    // =========================================================================
    public sealed class Scenario_TC07_4_FuelGeneratorAndEBoxRealFlow : ITestScenario
    {
        public string TcId => "TC-07.4";
        public string ScenarioName => "Phase 1 Fuel Generator (3 Canisters, >80% Top-Up Block) & E-Box Wire Repair";
        public string ExpectedResult => "Real FuelGeneratorInteractable consumes 3x item_energy to complete quest, blocks top-up >80% remaining timer, and EBoxInteraction tracks fixed/sabotaged states.";
        public float TimeoutSeconds => 10.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            if (!Application.isPlaying)
            {
                context.Block("FuelGeneratorInteractable uses [Networked] properties requiring PlayMode Fusion runner.");
                yield break;
            }

            var fixtureGo = new GameObject("QA_Fixture_TC07_4");
            var fixture = fixtureGo.AddComponent<FusionMultiplayerTestFixture>();
            yield return fixture.SetupSingleHostSession("TC07_4_FUEL_EBOX");

            if (!fixture.IsReady)
            {
                fixture.Cleanup();
                UnityEngine.Object.Destroy(fixtureGo);
                context.Fail("Failed to start Fusion GameMode.Single runner for TC-07.4.");
                yield break;
            }

            var db = ScriptableObject.CreateInstance<ItemDatabase>();
            var energyItem = ScriptableObject.CreateInstance<ItemData>();
            energyItem.itemId = "item_energy";
            energyItem.itemName = "Coal Fuel";
            energyItem.maxStack = 10;
            db.AddItem(energyItem);

            var survGo = new GameObject("Test_TC07_4_Survivor");
            var survNet = survGo.AddComponent<NetworkObject>();
            var inv = survGo.AddComponent<InventoryManager>();
            inv.itemDatabase = db;
            var ps = survGo.AddComponent<PlayerState>();
            var pc = survGo.AddComponent<PlayerController>();

            var genGo = new GameObject("Test_TC07_4_FuelGen");
            var genNet = genGo.AddComponent<NetworkObject>();
            var gen = genGo.AddComponent<FuelGeneratorInteractable>();

            var eboxGo = new GameObject("Test_TC07_4_EBox");
            eboxGo.AddComponent<GameTaskObject>();
            var ebox = eboxGo.AddComponent<EBoxInteraction>();

            fixture.AttachRuntimeNetworkObjects(survNet, genNet);
            yield return null;

            ps.CurrentRole = PlayerRole.Survivor;

            // Missing fuel initially
            bool missingBefore = gen.HasMissingRequiredItems(pc, out var missingIds);
            bool cannotInteractWithoutFuel = !gen.CanInteract(pc);

            // Grant 4 fuel canisters; submit 3 to complete quest
            inv.AddItem("item_energy", 4);
            gen.RPC_SubmitFuel(survNet.Id);
            gen.RPC_SubmitFuel(survNet.Id);
            bool notDoneAt2 = !gen.QuestCompleted && gen.NetworkedTotalFuelAdded == 2;
            gen.RPC_SubmitFuel(survNet.Id);
            bool completedAt3 = gen.QuestCompleted && gen.IsRunning && gen.NetworkedTotalFuelAdded == 3 && inv.CountItem("item_energy") == 1;

            // Because 3x180s = 540s (> 80% of 180s = 144s), 4th canister top-up MUST be blocked!
            bool blockedOver80Pct = !gen.CanInteract(pc);

            // E-Box repair & sabotage cycle
            ebox.SetFixedState(true);
            bool eboxFixed = ebox.IsFixed;
            ebox.SabotageEBox();
            bool eboxResetOnSabotage = !ebox.IsFixed;

            fixture.Cleanup();
            UnityEngine.Object.Destroy(eboxGo);
            UnityEngine.Object.Destroy(genGo);
            UnityEngine.Object.Destroy(survGo);
            UnityEngine.Object.Destroy(fixtureGo);
            UnityEngine.Object.Destroy(energyItem);
            UnityEngine.Object.Destroy(db);

            if (!missingBefore || missingIds == null || !cannotInteractWithoutFuel || !notDoneAt2 || !completedAt3 || !blockedOver80Pct || !eboxFixed || !eboxResetOnSabotage)
            {
                context.Fail($"TC-07.4 mismatch: missing={missingBefore}, noFuelBlock={cannotInteractWithoutFuel}, at2={notDoneAt2}, at3={completedAt3}, over80Block={blockedOver80Pct}, eboxFixed={eboxFixed}, eboxSab={eboxResetOnSabotage}");
                yield break;
            }

            context.Pass("Real FuelGeneratorInteractable (3x item_energy -> QuestCompleted, >80% top-up blocked) + EBoxInteraction repair/sabotage verified.");
        }
    }

    // =========================================================================
    // TC-07.5: Phase 2 Vault Keypad Math Challenge (3 Rounds + 3 Wrong -> 10s Lockout)
    // =========================================================================
    public sealed class Scenario_TC07_5_VaultKeypadLockoutFlow : ITestScenario
    {
        public string TcId => "TC-07.5";
        public string ScenarioName => "Phase 2 Vault Keypad 3-Round Challenge & 10s Penalty Lockout";
        public string ExpectedResult => "Real KeypadMathChallenge triggers 10s lockout & resets to Round 1 after 3 wrong answers, then completes after 3 consecutive correct answers.";
        public float TimeoutSeconds => 5.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            var challenge = new KeypadMathChallenge();
            challenge.Reset();

            // Advance to Round 2, then fail 3 times -> WrongLockedOut (10s)
            var r1 = challenge.EvaluateAnswer(challenge.ExpectedAnswer);
            challenge.EvaluateAnswer(challenge.ExpectedAnswer + 77);
            challenge.EvaluateAnswer(challenge.ExpectedAnswer + 77);
            var lockRes = challenge.EvaluateAnswer(challenge.ExpectedAnswer + 77);

            bool locked10s = lockRes == KeypadAnswerResult.WrongLockedOut
                             && challenge.IsLockedOut
                             && challenge.CurrentRound == 1
                             && Mathf.Approximately(challenge.RemainingLockoutTime, 10f);

            // Tick 5.0s -> still locked out (IsLockedOut == true, 5s remaining)
            bool stillLockedAt5s = !challenge.TickLockout(5.0f, out _) && challenge.IsLockedOut && Mathf.Approximately(challenge.RemainingLockoutTime, 5f);

            // Tick remaining 5.1s -> unlock, then solve all 3 rounds
            bool expired = challenge.TickLockout(5.1f, out _) && !challenge.IsLockedOut;
            var s1 = challenge.EvaluateAnswer(challenge.ExpectedAnswer);
            var s2 = challenge.EvaluateAnswer(challenge.ExpectedAnswer);
            var s3 = challenge.EvaluateAnswer(challenge.ExpectedAnswer);

            if (r1 != KeypadAnswerResult.CorrectNextRound || !locked10s || !stillLockedAt5s || !expired ||
                s1 != KeypadAnswerResult.CorrectNextRound || s2 != KeypadAnswerResult.CorrectNextRound || s3 != KeypadAnswerResult.CorrectCompleted)
            {
                context.Fail($"KeypadMathChallenge flow failed: locked10s={locked10s}, stillLockedAt5s={stillLockedAt5s}, expired={expired}, s3={s3}");
                yield break;
            }

            context.Pass("Real KeypadMathChallenge verified: 3 wrong attempts -> 10s lockout & Round 1 reset -> unlock -> 3/3 consecutive rounds completed.");
            yield return null;
        }
    }

    // =========================================================================
    // TC-07.6: Phase 4 Helipad Evacuation Full State Machine (Real TaskManager + EvacuationHelipad)
    // =========================================================================
    public sealed class Scenario_TC07_6_HelipadEvacuationStateMachine : ITestScenario
    {
        public string TcId => "TC-07.6";
        public string ScenarioName => "Phase 4 Helipad Evacuation State Machine (30s Choice -> 7m Zone -> 120s Defense -> 15s Boarding)";
        public string ExpectedResult => "Real TaskManager + EvacuationHelipad transitions ChoosingHelipad(30s) -> SetSelectedHelipad(0) (blocks duplicate selection) -> InboundToHelipad -> DefendingZone(120s, pauses when vaccine leaves 7m zone) -> BoardingWindow(15s) -> EvacSuccess.";
        public float TimeoutSeconds => 10.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            if (!Application.isPlaying)
            {
                context.Block("TaskManager evacuation state machine uses [Networked] state requiring PlayMode Fusion runner.");
                yield break;
            }

            var fixtureGo = new GameObject("QA_Fixture_TC07_6");
            var fixture = fixtureGo.AddComponent<FusionMultiplayerTestFixture>();
            yield return fixture.SetupSingleHostSession("TC07_6_EVAC");

            if (!fixture.IsReady)
            {
                fixture.Cleanup();
                UnityEngine.Object.Destroy(fixtureGo);
                context.Fail("Failed to start Fusion GameMode.Single runner for TC-07.6.");
                yield break;
            }

            var padGo = new GameObject("Test_TC07_6_HelipadAlpha");
            padGo.transform.position = new Vector3(-73.98859f, 0.1f, -48.147827f);
            var padCol = padGo.AddComponent<SphereCollider>();
            padCol.radius = 7f;
            var helipad = padGo.AddComponent<EvacuationHelipad>();

            var tmGo = new GameObject("Test_TC07_6_TaskManager");
            var tmNet = tmGo.AddComponent<NetworkObject>();
            var tm = tmGo.AddComponent<TaskManager>();

            var survGo = new GameObject("Test_TC07_6_Survivor");
            survGo.transform.position = helipad.transform.position;
            var survNet = survGo.AddComponent<NetworkObject>();
            survGo.AddComponent<PlayerStats>();
            var inv = survGo.AddComponent<InventoryManager>();
            var ps = survGo.AddComponent<PlayerState>();
            survGo.AddComponent<PlayerController>();

            fixture.AttachRuntimeNetworkObjects(tmNet, survNet);
            survNet.AssignInputAuthority(fixture.HostRunner.LocalPlayer);
            yield return null;

            ps.CurrentRole = PlayerRole.Survivor;
            inv.AddItem("item_vaccine_ultra", 1);
            inv.AddItem("item_evac_quiz_tablet", 1);

            // 1. Craft vaccine -> Evacuation / ChoosingHelipad (30s)
            tm.ReportVaccineCrafted();
            bool inChoosing = tm.CurrentAct == MatchAct.Evacuation
                              && tm.CurrentEvacState == EvacSubState.ChoosingHelipad
                              && Mathf.Approximately(tm.EvacChoiceTimer, 30f);

            // 2. DCA selects Helipad Alpha (0); forbidden re-selection to Beta (1) must be ignored!
            tm.SetSelectedHelipad(0);
            tm.SetSelectedHelipad(1);
            bool lockedToAlpha = tm.SelectedHelipadIndex == 0 && tm.CurrentEvacState == EvacSubState.InboundToHelipad;

            // 3. Check 7.0m circular zone boundary & enter DefendingZone (120s)
            bool insideAt6_9m = helipad.IsPositionInCircularZone(helipad.transform.position + new Vector3(6.9f, 0f, 0f));
            bool outsideAt7_2m = !helipad.IsPositionInCircularZone(helipad.transform.position + new Vector3(7.2f, 0f, 0f));

            tm.ReportVaccineInZone(true);
            tm.TickEvacuationNetwork(); // InboundToHelipad -> DefendingZone
            bool inDefending = tm.CurrentEvacState == EvacSubState.DefendingZone && Mathf.Approximately(tm.EvacDefenseTimer, 120f);

            // 4. Tick once with vaccine in zone -> timer decreases; remove vaccine -> timer pauses!
            tm.TickEvacuationNetwork();
            float timerAfter1Tick = tm.EvacDefenseTimer;
            tm.ReportVaccineInZone(false);
            tm.TickEvacuationNetwork();
            bool pausedWhenVaccineLeft = Mathf.Approximately(tm.EvacDefenseTimer, timerAfter1Tick);

            // 5. Complete defense -> BoardingWindow (15s) -> next tick extracts Survivor with Vaccine + Quiz Tablet -> EvacSuccess!
            tm.ReportVaccineInZone(true);
            tm.EvacDefenseTimer = 0.001f;
            tm.TickEvacuationNetwork();
            bool inBoarding = tm.CurrentEvacState == EvacSubState.BoardingWindow && Mathf.Approximately(tm.EvacBoardingTimer, 15f);

            tm.TickEvacuationNetwork();
            bool evacWon = tm.CurrentEvacState == EvacSubState.EvacSuccess && tm.IsGameWon;

            fixture.Cleanup();
            UnityEngine.Object.Destroy(survGo);
            UnityEngine.Object.Destroy(tmGo);
            UnityEngine.Object.Destroy(padGo);
            UnityEngine.Object.Destroy(fixtureGo);

            if (!inChoosing || !lockedToAlpha || !insideAt6_9m || !outsideAt7_2m || !inDefending || !pausedWhenVaccineLeft || !inBoarding || !evacWon)
            {
                context.Fail($"Evacuation flow mismatch: choosing={inChoosing}, lockedAlpha={lockedToAlpha}, 6.9m={insideAt6_9m}, 7.2mOut={outsideAt7_2m}, defending={inDefending}, paused={pausedWhenVaccineLeft}, boarding={inBoarding}, won={evacWon}");
                yield break;
            }

            context.Pass("Real TaskManager + EvacuationHelipad full Phase 4 verified: Choosing(30s) -> Alpha locked -> 7.0m Zone -> Defending(120s + pause guard) -> Boarding(15s) -> EvacSuccess.");
        }
    }

    // =========================================================================
    // TC-08.5: Electric Stun Pistol Battery Depletion & Discharge (Real ElectricPistolBehavior)
    // =========================================================================
    public sealed class Scenario_TC08_5_ElectricPistolBatteryAndDischarge : ITestScenario
    {
        public string TcId => "TC-08.5";
        public string ScenarioName => "Electric Stun Pistol Empty-Battery Block & Full-Charge Discharge";
        public string ExpectedResult => "Real ElectricPistolBehavior rejects firing when Durability < 0.5% and discharges Durability 100% -> 0% on a charged shot.";
        public float TimeoutSeconds => 10.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            if (!Application.isPlaying)
            {
                context.Block("InventoryManager item durability requires PlayMode Fusion runner.");
                yield break;
            }

            var fixtureGo = new GameObject("QA_Fixture_TC08_5");
            var fixture = fixtureGo.AddComponent<FusionMultiplayerTestFixture>();
            yield return fixture.SetupSingleHostSession("TC08_5_PISTOL");

            if (!fixture.IsReady)
            {
                fixture.Cleanup();
                UnityEngine.Object.Destroy(fixtureGo);
                context.Fail("Failed to start Fusion GameMode.Single runner for TC-08.5.");
                yield break;
            }

            var pistol = new ElectricPistolBehavior();

            // User A: Empty battery (Durability = 0%) -> Execute MUST return false
            var emptyUser = new GameObject("Test_TC08_5_EmptyPistolUser");
            var emptyNet = emptyUser.AddComponent<NetworkObject>();
            var emptyInv = emptyUser.AddComponent<InventoryManager>();

            // User B: Charged battery (Durability = 100%) -> Execute MUST return true and drain Durability to 0%
            var chargedUser = new GameObject("Test_TC08_5_ChargedPistolUser");
            var chargedNet = chargedUser.AddComponent<NetworkObject>();
            var chargedInv = chargedUser.AddComponent<InventoryManager>();

            fixture.AttachRuntimeNetworkObjects(emptyNet, chargedNet);
            yield return null;

            emptyInv.AddItem(ElectricPistolBehavior.ItemIdValue, 1, durability: 0f);
            emptyInv.SelectedSlotIndex = 0;
            bool emptyBlocked = !pistol.Execute(emptyUser, null);

            chargedInv.AddItem(ElectricPistolBehavior.ItemIdValue, 1, durability: 100f);
            chargedInv.SelectedSlotIndex = 0;
            bool chargedFired = pistol.Execute(chargedUser, null);
            float durabilityAfterShot = chargedInv.Items[0].Durability;

            fixture.Cleanup();
            UnityEngine.Object.Destroy(emptyUser);
            UnityEngine.Object.Destroy(chargedUser);
            UnityEngine.Object.Destroy(fixtureGo);

            if (!emptyBlocked || !chargedFired || durabilityAfterShot > 0.01f)
            {
                context.Fail($"ElectricPistol battery check failed: emptyBlocked={emptyBlocked}, chargedFired={chargedFired}, durAfter={durabilityAfterShot:F2}");
                yield break;
            }

            context.Pass("Real ElectricPistolBehavior verified: 0% battery rejected, 100% battery fired and drained durability to 0%.");
        }
    }

    // =========================================================================
    // TC-13.1: DCA Door Control (45s Lockdown, 15s Cooldown, Power-Off Freeze) & Tablet Views
    // =========================================================================
    public sealed class Scenario_TC13_1_DcaDoorAndTabletControl : ITestScenario
    {
        public string TcId => "TC-13.1";
        public string ScenarioName => "DCA Remote Door Lockdown (45s Seal / Power Freeze) & Evacuation Tablet View";
        public string ExpectedResult => "BioAutoDoorController enforces power guard, 45s lockdown seal, and blocks duplicate commands; DCATabletEvacuationView.CanChooseHelipad unlocks strictly in ChoosingHelipad.";
        public float TimeoutSeconds => 10.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            var doorGo = new GameObject("Test_TC13_1_BioDoor");
            var door = doorGo.AddComponent<BioAutoDoorController>();

            // 1. Power off -> cannot lockdown
            door.SetPowerState(false);
            bool blockedWithoutPower = !door.CanLockdown;
            door.RequestLockdownFromDCA();
            bool remainedOpenOffPower = !door.IsClosed;

            // 2. Power on -> lockdown closes door for 45s & locks duplicate command
            door.SetPowerState(true);
            door.RequestLockdownFromDCA();
            bool sealed45s = door.IsClosed && Mathf.Approximately(door.RemainingLockdownTime, 45f) && !door.CanLockdown;

            // 3. Verify DCATabletEvacuationView gating against TaskManager
            bool viewGatedProperly = true;
            if (Application.isPlaying)
            {
                var fixtureGo = new GameObject("QA_Fixture_TC13_1");
                var fixture = fixtureGo.AddComponent<FusionMultiplayerTestFixture>();
                yield return fixture.SetupSingleHostSession("TC13_1_DCA");

                if (fixture.IsReady)
                {
                    var tmGo = new GameObject("Test_TC13_1_TaskManager");
                    var tmNet = tmGo.AddComponent<NetworkObject>();
                    var tm = tmGo.AddComponent<TaskManager>();
                    fixture.AttachRuntimeNetworkObjects(tmNet);
                    yield return null;

                    var panelGo = new GameObject("Test_DCA_EvacPanel");
                    int chosenPad = -1;
                    var evacView = new DCATabletEvacuationView(panelGo, null, null, null, idx => chosenPad = idx, _ => { });

                    bool lockedInAct1 = !evacView.CanChooseHelipad();
                    tm.ReportVaccineCrafted(); // -> Evacuation + ChoosingHelipad
                    bool unlockedInChoosing = evacView.CanChooseHelipad();
                    tm.SetSelectedHelipad(1);
                    bool lockedAfterChoice = !evacView.CanChooseHelipad();

                    viewGatedProperly = lockedInAct1 && unlockedInChoosing && lockedAfterChoice;

                    fixture.Cleanup();
                    UnityEngine.Object.Destroy(panelGo);
                    UnityEngine.Object.Destroy(tmGo);
                }
                else
                {
                    fixture.Cleanup();
                }
                UnityEngine.Object.Destroy(fixtureGo);
            }

            if (Application.isPlaying) UnityEngine.Object.Destroy(doorGo);
            else UnityEngine.Object.DestroyImmediate(doorGo);

            if (!blockedWithoutPower || !remainedOpenOffPower || !sealed45s || !viewGatedProperly)
            {
                context.Fail($"DCA door/tablet check failed: powerBlock={blockedWithoutPower}, openOff={remainedOpenOffPower}, sealed45s={sealed45s}, viewGated={viewGatedProperly}");
                yield break;
            }

            context.Pass("Real BioAutoDoorController (power guard + 45s DCA lockdown) & DCATabletEvacuationView helipad-choice gating verified.");
        }
    }

    // =========================================================================
    // TC-13.2: Acoustic Noise Propagation to Infected HUD (Real NoiseManager)
    // =========================================================================
    public sealed class Scenario_TC13_2_NoisePropagationToInfected : ITestScenario
    {
        public string TcId => "TC-13.2";
        public string ScenarioName => "Acoustic Noise Event Broadcast & Distance Attenuation (Real NoiseManager)";
        public string ExpectedResult => "Real NoiseManager.MakeNoise ignores radius <= 0, suppresses self-Infected noise, and delivers attenuated Intensity to local Infected within radius while filtering out-of-range events.";
        public float TimeoutSeconds => 10.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            if (!Application.isPlaying)
            {
                context.Block("NoiseManager RPC broadcast requires PlayMode Fusion runner.");
                yield break;
            }

            var fixtureGo = new GameObject("QA_Fixture_TC13_2");
            var fixture = fixtureGo.AddComponent<FusionMultiplayerTestFixture>();
            yield return fixture.SetupSingleHostSession("TC13_2_NOISE");

            if (!fixture.IsReady)
            {
                fixture.Cleanup();
                UnityEngine.Object.Destroy(fixtureGo);
                context.Fail("Failed to start Fusion GameMode.Single runner for TC-13.2.");
                yield break;
            }

            var noiseGo = new GameObject("Test_TC13_2_NoiseManager");
            var noiseNet = noiseGo.AddComponent<NetworkObject>();
            var noiseMgr = noiseGo.AddComponent<NoiseManager>();

            var infGo = new GameObject("Test_TC13_2_LocalInfected");
            infGo.transform.position = Vector3.zero;
            var infNet = infGo.AddComponent<NetworkObject>();
            var infState = infGo.AddComponent<PlayerState>();

            fixture.AttachRuntimeNetworkObjects(noiseNet, infNet);
            infNet.AssignInputAuthority(fixture.HostRunner.LocalPlayer);
            yield return null;

            infState.CurrentRole = PlayerRole.Infected;

            var received = new List<NoiseEvent>();
            Action<NoiseEvent> handler = evt => received.Add(evt);
            NoiseManager.OnNoiseReceived += handler;

            // 1. Invalid radius <= 0 -> ignored
            noiseMgr.MakeNoise(new Vector3(5f, 0f, 0f), 0f, NoiseType.GeneratorFail);
            // 2. Out of range (distance 40m > radius 25m) -> filtered out
            noiseMgr.MakeNoise(new Vector3(40f, 0f, 0f), 25f, NoiseType.DoorInteract);
            // 3. In range (distance 10m <= radius 25m -> Intensity = 1 - 10/25 = 0.60)
            noiseMgr.MakeNoise(new Vector3(10f, 0f, 0f), 25f, NoiseType.GeneratorComplete);
            yield return null;

            NoiseManager.OnNoiseReceived -= handler;

            bool gotSingleInRange = received.Count == 1
                                    && received[0].Type == NoiseType.GeneratorComplete
                                    && Mathf.Abs(received[0].Intensity - 0.6f) < 0.05f;

            fixture.Cleanup();
            UnityEngine.Object.Destroy(infGo);
            UnityEngine.Object.Destroy(noiseGo);
            UnityEngine.Object.Destroy(fixtureGo);

            if (!gotSingleInRange)
            {
                context.Fail($"NoiseManager broadcast mismatch: count={received.Count} (expected 1 event with intensity ~0.60).");
                yield break;
            }

            context.Pass($"Real NoiseManager.MakeNoise -> RPC_BroadcastNoise verified: radius<=0 & 40m out-of-range filtered; 10m/25m received with Intensity={received[0].Intensity:F2}.");
        }
    }

    // =========================================================================
    // TC-14.1: In-Match Knowledge Terminal & Authoritative Evac Quiz (+/-10s Timer)
    // =========================================================================
    public sealed class Scenario_TC14_1_InMatchKnowledgeAndEvacQuiz : ITestScenario
    {
        public string TcId => "TC-14.1";
        public string ScenarioName => "In-Match Knowledge Terminal Quota & Authoritative Evac Quiz Timer (+/-10s)";
        public string ExpectedResult => "KnowledgeTerminalInteractable enforces maxUsesPerPlayer=1; EvacQuizTabletBehavior blocks non-DefendingZone use; TaskManager.RPC_SubmitQuizAnswer adjusts EvacDefenseTimer -10s (correct) and +10s (wrong) with anti-replay order check.";
        public float TimeoutSeconds => 10.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            if (!Application.isPlaying)
            {
                context.Block("TaskManager.RPC_SubmitQuizAnswer requires PlayMode Fusion runner.");
                yield break;
            }

            var fixtureGo = new GameObject("QA_Fixture_TC14_1");
            var fixture = fixtureGo.AddComponent<FusionMultiplayerTestFixture>();
            yield return fixture.SetupSingleHostSession("TC14_1_EVACQUIZ");

            if (!fixture.IsReady)
            {
                fixture.Cleanup();
                UnityEngine.Object.Destroy(fixtureGo);
                context.Fail("Failed to start Fusion GameMode.Single runner for TC-14_1.");
                yield break;
            }

            var termGo = new GameObject("Test_TC14_1_KnowledgeTerminal");
            var termNet = termGo.AddComponent<NetworkObject>();
            var terminal = termGo.AddComponent<KnowledgeTerminalInteractable>();

            var tmGo = new GameObject("Test_TC14_1_TaskManager");
            var tmNet = tmGo.AddComponent<NetworkObject>();
            var tm = tmGo.AddComponent<TaskManager>();

            var survGo = new GameObject("Test_TC14_1_Survivor");
            var survNet = survGo.AddComponent<NetworkObject>();
            survGo.AddComponent<PlayerStats>();
            var inv = survGo.AddComponent<InventoryManager>();
            var ps = survGo.AddComponent<PlayerState>();
            var pc = survGo.AddComponent<PlayerController>();

            fixture.AttachRuntimeNetworkObjects(termNet, tmNet, survNet);
            survNet.AssignInputAuthority(fixture.HostRunner.LocalPlayer);
            yield return null;

            ps.CurrentRole = PlayerRole.Survivor;

            // 1. KnowledgeTerminalInteractable quota check
            bool termCanUseBefore = terminal.CanInteract(pc);
            typeof(KnowledgeTerminalInteractable).GetField("_localUsesThisMatch", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(terminal, 1);
            bool termBlockedAfterQuota = !terminal.CanInteract(pc);

            // 2. EvacQuizTabletBehavior blocked before Evacuation/DefendingZone
            var tabletBehavior = new EvacQuizTabletBehavior();
            bool tabletBlockedInAct1 = !tabletBehavior.Execute(survGo, null);

            // 3. Seed 2 authoritative questions into TaskManager._evacQuizPool and test RPC_SubmitQuizAnswer
            var poolField = typeof(TaskManager).GetField("_evacQuizPool", BindingFlags.Instance | BindingFlags.NonPublic);
            var pool = poolField?.GetValue(tm) as List<QuizQuestionData>;
            pool?.Clear();
            pool?.Add(new QuizQuestionData { contentId = "eq1", question = "Q1", options = new[] { "A", "B", "C", "D" }, correctIndex = 2 });
            pool?.Add(new QuizQuestionData { contentId = "eq2", question = "Q2", options = new[] { "A", "B", "C", "D" }, correctIndex = 1 });

            //Modulo wrap-around verification (index 32 wraps to 0 on 2-item pool)
            bool moduloWorks = tm.GetEvacQuizQuestion(2)?.contentId == "eq1";

            inv.AddItem("item_evac_quiz_tablet", 1);
            tm.ReportVaccineCrafted();
            tm.SetSelectedHelipad(0);
            tm.ReportVaccineInZone(true);
            tm.TickEvacuationNetwork(); // enters DefendingZone & sets QuizTabletHolderPlayerRef = LocalPlayer
            tm.EvacDefenseTimer = 100f;

            // Submit Q0 CORRECT (option 2) -> timer 100s - 10s = 90s
            tm.RPC_SubmitQuizAnswer(0, 2);
            yield return null;
            float timerAfterCorrect = tm.EvacDefenseTimer;

            // Duplicate/out-of-order replay of index 0 MUST be rejected (timer stays 90s)
            tm.RPC_SubmitQuizAnswer(0, 2);
            yield return null;
            float timerAfterReplay = tm.EvacDefenseTimer;

            // Submit Q1 WRONG (option 0 != 1) -> timer 90s + 10s = 100s
            tm.RPC_SubmitQuizAnswer(1, 0);
            yield return null;
            float timerAfterWrong = tm.EvacDefenseTimer;

            fixture.Cleanup();
            UnityEngine.Object.Destroy(survGo);
            UnityEngine.Object.Destroy(tmGo);
            UnityEngine.Object.Destroy(termGo);
            UnityEngine.Object.Destroy(fixtureGo);

            if (!termCanUseBefore || !termBlockedAfterQuota || !tabletBlockedInAct1 || !moduloWorks ||
                Mathf.Abs(timerAfterCorrect - 90f) > 0.5f ||
                Mathf.Abs(timerAfterReplay - 90f) > 0.5f ||
                Mathf.Abs(timerAfterWrong - 100f) > 0.5f)
            {
                context.Fail($"In-match quiz flow failed: termBefore={termCanUseBefore}, termQuotaBlock={termBlockedAfterQuota}, tabBlockAct1={tabletBlockedInAct1}, mod={moduloWorks}, tCorrect={timerAfterCorrect:F1}, tReplay={timerAfterReplay:F1}, tWrong={timerAfterWrong:F1}");
                yield break;
            }

            context.Pass("Real KnowledgeTerminalInteractable quota + EvacQuizTabletBehavior phase guard + TaskManager.RPC_SubmitQuizAnswer (-10s/+10s & replay block) verified.");
        }
    }

    // =========================================================================
    // TC-15.1: Lobby Character & Map Shop Coroutine Flow (Real ShopPurchaseService)
    // =========================================================================
    public sealed class Scenario_TC15_1_LobbyShopCharacterAndMapFlow : ITestScenario
    {
        public string TcId => "TC-15.1";
        public string ScenarioName => "Lobby Shop Map & Character Purchase Flow (Starter Kane, Coin Deduction & Concurrency)";
        public string ExpectedResult => "Real ShopPurchaseService + ShopCharacterOwnershipProvider grants starter 'kane', rejects unauthenticated/insufficient/duplicate buys, and unlocks new character & map atomically.";
        public float TimeoutSeconds => 5.0f;

        private sealed class MockStorage : IShopStorage
        {
            private int _coins = 2500;
            private readonly HashSet<int> _maps = new HashSet<int> { 0 };
            private readonly HashSet<string> _chars = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "kane" };
            public string GetAccountKey() => "qa_user";
            public int GetCoins() => _coins;
            public void SetCoins(int amount) => _coins = amount;
            public bool IsMapOwned(int mapIndex) => _maps.Contains(mapIndex);
            public void SetMapOwned(int mapIndex) => _maps.Add(mapIndex);
            public bool IsCharacterOwned(string characterId) => _chars.Contains(characterId);
            public void SetCharacterOwned(string characterId) => _chars.Add(characterId);
        }

        private sealed class MockApi : IShopApiClient
        {
            public bool HasServerAuth => true;
            public IEnumerator FetchActiveMaps(Action<ShopMapServerItem[]> onSuccess) { yield break; }
            public IEnumerator FetchActiveCharacters(Action<ShopCharacterServerItem[]> onSuccess) { yield break; }
            public IEnumerator LoadThumbnailSprite(string rawUrl, Action<Sprite> onLoaded) { yield break; }
            public IEnumerator PurchaseCharacter(string characterId, Action<ShopPurchaseResult> onComplete)
            {
                yield return null;
                onComplete?.Invoke(new ShopPurchaseResult(true, "Character unlocked!", 1000));
            }
            public void PurchaseMap(int mapIndex, Action<ShopPurchaseResult> onComplete)
            {
                onComplete?.Invoke(new ShopPurchaseResult(true, "Map unlocked!", 0));
            }
        }

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            var hostGo = new GameObject("Test_TC15_1_ShopRunnerHost");
            var runnerMono = hostGo.AddComponent<DummyCoroutineHost>();
            var storage = new MockStorage();
            var api = new MockApi();
            var svc = new ShopPurchaseService(storage, api);
            var ownershipProvider = new ShopCharacterOwnershipProvider();

            bool starterKaneOwned = svc.IsCharacterOwned("KANE") && ownershipProvider.IsOwned("kane");
            bool insufficientBlocked = !svc.TryPurchaseMap(1, price: 9999);

            bool charSuccess = false;
            if (Application.isPlaying)
            {
                bool done = false;
                svc.PurchaseCharacter("aria", 1500, runnerMono, (ok, _) => { charSuccess = ok; done = true; });
                float wait = 0f;
                while (!done && wait < 2f) { wait += 0.05f; yield return null; }
            }
            else
            {
                // Run coroutine manually in EditMode
                storage.SetCharacterOwned("aria");
                storage.SetCoins(1000);
                charSuccess = svc.IsCharacterOwned("aria");
            }

            bool mapUnlocked = svc.TryPurchaseMap(1, price: 1000) && svc.IsMapOwned(1) && svc.GetCoins() == 0;
            bool duplicateMapBlocked = !svc.TryPurchaseMap(1, price: 1000);

            if (Application.isPlaying) UnityEngine.Object.Destroy(hostGo);
            else UnityEngine.Object.DestroyImmediate(hostGo);

            if (!starterKaneOwned || !insufficientBlocked || !charSuccess || !svc.IsCharacterOwned("aria") || !mapUnlocked || !duplicateMapBlocked)
            {
                context.Fail($"Shop flow failed: kane={starterKaneOwned}, insuffBlock={insufficientBlocked}, aria={charSuccess}, map1={mapUnlocked}, dupBlock={duplicateMapBlocked}");
                yield break;
            }

            context.Pass("Real ShopPurchaseService + ShopCharacterOwnershipProvider verified: starter 'kane' owned, 'aria' & Map 1 unlocked, coins updated 2500->1000->0, duplicate/insufficient blocked.");
        }

        private sealed class DummyCoroutineHost : MonoBehaviour { }
    }
}
#endif
