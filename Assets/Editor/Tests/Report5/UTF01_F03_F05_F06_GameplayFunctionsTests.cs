using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Outbreak.Game;
using Outbreak.Interaction;
using Outbreak.Interaction.GeneratorPuzzle;
using Outbreak.WireTask;

namespace OUTBREAK.Tests.Report5
{
    /// <summary>
    /// Component-level EditMode unit tests invoking REAL production Unity components
    /// (FuelGeneratorInteractable, EBoxInteraction, GeneratorPuzzleManager, EvacuationHelipad,
    /// ExtractionZone, and PlayerStamina) without synthetic simulator classes.
    /// </summary>
    [TestFixture]
    public class UTF01_F03_F05_F06_GameplayFunctionsTests
    {
        private readonly List<GameObject> _cleanup = new List<GameObject>();

        private GameObject Track(GameObject go)
        {
            _cleanup.Add(go);
            return go;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _cleanup.Count - 1; i >= 0; i--)
            {
                if (_cleanup[i] != null)
                    Object.DestroyImmediate(_cleanup[i]);
            }
            _cleanup.Clear();
            EvacuationHelipad.AllHelipads.RemoveAll(h => h == null);
        }

        // =====================================================================
        // UT-F01: Real FuelGeneratorInteractable component inspection & guards
        // =====================================================================
        [Test]
        public void UTF01_UTCID01_RealFuelGenerator_DefaultSerializedRulesAndConstantsMatchSpec()
        {
            var go = Track(new GameObject("Real_FuelGenerator"));
            var gen = go.AddComponent<FuelGeneratorInteractable>();

            var reqField = typeof(FuelGeneratorInteractable).GetField("requiredItemId", BindingFlags.NonPublic | BindingFlags.Instance);
            var maxField = typeof(FuelGeneratorInteractable).GetField("maxFuelNeeded", BindingFlags.NonPublic | BindingFlags.Instance);
            var durField = typeof(FuelGeneratorInteractable).GetField("fuelDurationSeconds", BindingFlags.NonPublic | BindingFlags.Instance);

            Assert.AreEqual("item_energy", reqField?.GetValue(gen));
            Assert.AreEqual(3, maxField?.GetValue(gen));
            Assert.AreEqual(180f, (float)durField!.GetValue(gen), 0.01f);
            Assert.AreEqual(60f, FuelGeneratorInteractable.SabotageCooldownSeconds, 0.01f);
            Assert.AreEqual(120f, FuelGeneratorInteractable.BrokenDurationSeconds, 0.01f);
            Assert.AreEqual(10f, FuelGeneratorInteractable.RepairHoldSeconds, 0.01f);
        }

        [Test]
        public void UTF01_UTCID02_RealFuelGenerator_HasMissingRequiredItems_DetectsMissingEnergyCanister()
        {
            var genGo = Track(new GameObject("Real_FuelGenerator_Check"));
            var gen = genGo.AddComponent<FuelGeneratorInteractable>();

            var playerGo = Track(new GameObject("Real_Survivor_NoFuel"));
            var pc = playerGo.AddComponent<PlayerController>();

            bool missing = gen.HasMissingRequiredItems(pc, out IReadOnlyList<string> missingIds);

            Assert.IsTrue(missing);
            Assert.IsNotNull(missingIds);
            Assert.Contains("item_energy", (System.Collections.ICollection)missingIds);
        }

        [Test]
        public void UTF01_UTCID03_RealEBoxInteraction_SetFixedStateAndSabotage_TransitionsAndFiresEvent()
        {
            var go = Track(new GameObject("Real_EBox"));
            go.AddComponent<GameTaskObject>();
            var ebox = go.AddComponent<EBoxInteraction>();

            int stateChangeEvents = 0;
            bool latestFixed = false;
            ebox.OnEBoxFixedStateChanged += (_, fixedNow) =>
            {
                stateChangeEvents++;
                latestFixed = fixedNow;
            };

            Assert.IsFalse(ebox.IsFixed);

            ebox.SetFixedState(true);
            Assert.IsTrue(ebox.IsFixed);
            Assert.IsTrue(latestFixed);
            Assert.AreEqual(1, stateChangeEvents);

            // Idempotent repeat call must not re-fire
            ebox.SetFixedState(true);
            Assert.AreEqual(1, stateChangeEvents);

            // Infected sabotage resets _taskDone back to false
            ebox.SabotageEBox();
            Assert.IsFalse(ebox.IsFixed);
            Assert.IsFalse(latestFixed);
            Assert.AreEqual(2, stateChangeEvents);
        }

        // =====================================================================
        // UT-F03: Real GeneratorPuzzleManager 3-stage calibration FSM
        // =====================================================================
        private GeneratorPuzzleManager CreateRealPuzzleManager()
        {
            var host = Track(new GameObject("Real_GeneratorPuzzleManager"));
            var mgr = host.AddComponent<GeneratorPuzzleManager>();
            mgr.OnPuzzleCompleted = new UnityEngine.Events.UnityEvent();
            mgr.OnPuzzleFailed = new UnityEngine.Events.UnityEvent();
            mgr.OnPuzzleClosed = new UnityEngine.Events.UnityEvent();
            mgr.OnStageChanged = new UnityEngine.Events.UnityEvent<PuzzleStage>();
            mgr.OnEmergencyAborted = new UnityEngine.Events.UnityEvent<string>();
            return mgr;
        }

        [Test]
        public void UTF03_UTCID01_RealPuzzleManager_CompleteStage1And2_AdvancesRoutingToVoltageToFrequency()
        {
            var mgr = CreateRealPuzzleManager();
            mgr.currentStage = PuzzleStage.Routing;

            mgr.CompleteCurrentStage();
            Assert.AreEqual(PuzzleStage.Voltage, mgr.currentStage);

            mgr.CompleteCurrentStage();
            Assert.AreEqual(PuzzleStage.Frequency, mgr.currentStage);
        }

        [Test]
        public void UTF03_UTCID02_RealPuzzleManager_CompleteStage3_BoundaryReachesCompletedAndFiresEvent()
        {
            var mgr = CreateRealPuzzleManager();
            bool completedFired = false;
            mgr.OnPuzzleCompleted.AddListener(() => completedFired = true);
            mgr.currentStage = PuzzleStage.Frequency;

            mgr.CompleteCurrentStage();

            Assert.AreEqual(PuzzleStage.Completed, mgr.currentStage);
            Assert.IsTrue(completedFired);
        }

        [Test]
        public void UTF03_UTCID03_RealPuzzleManager_EmergencyAbortAndFailPuzzle_ResetStageAndFireEvents()
        {
            var mgr = CreateRealPuzzleManager();
            Assert.AreEqual(7.0f, mgr.infectedDangerRadius, 0.01f);

            string emergencyReason = null;
            bool failedFired = false;
            mgr.OnEmergencyAborted.AddListener(r => emergencyReason = r);
            mgr.OnPuzzleFailed.AddListener(() => failedFired = true);

            mgr.currentStage = PuzzleStage.Voltage;
            mgr.ClosePuzzle(forceAbort: true, reason: "INFECTED_7M");
            Assert.AreEqual(PuzzleStage.None, mgr.currentStage);
            Assert.AreEqual("INFECTED_7M", emergencyReason);

            mgr.currentStage = PuzzleStage.Frequency;
            mgr.FailPuzzle();
            Assert.AreEqual(PuzzleStage.None, mgr.currentStage);
            Assert.IsTrue(failedFired);
        }

        [Test]
        public void UTF03_UTCID04_RealPuzzleManager_CompleteWhenAlreadyCompleted_DoesNotRefireCompletion()
        {
            var mgr = CreateRealPuzzleManager();
            int count = 0;
            mgr.OnPuzzleCompleted.AddListener(() => count++);
            mgr.currentStage = PuzzleStage.Completed;

            mgr.CompleteCurrentStage();

            Assert.AreEqual(PuzzleStage.Completed, mgr.currentStage);
            Assert.AreEqual(0, count);
        }

        // =====================================================================
        // UT-F05: Real EvacuationHelipad (7.0m circular perimeter) & ExtractionZone
        // =====================================================================
        [Test]
        public void UTF05_UTCID01_RealEvacuationHelipad_Circular7mRadiusAndHeightToleranceBoundaries()
        {
            var go = Track(new GameObject("Real_EvacuationHelipad"));
            go.AddComponent<BoxCollider>();
            var helipad = go.AddComponent<EvacuationHelipad>();
            go.transform.position = new Vector3(-73.98859f, 0.1f, -48.147827f);
            Vector3 center = go.transform.position;

            // Normal inside (3m away)
            Assert.IsTrue(helipad.IsPositionInCircularZone(center + new Vector3(3f, 0f, 0f)));
            // Exact 7.0m XZ boundary
            Assert.IsTrue(helipad.IsPositionInCircularZone(center + new Vector3(7.0f, 0f, 0f)));
            // Just outside 7.0m XZ boundary (7.05m)
            Assert.IsFalse(helipad.IsPositionInCircularZone(center + new Vector3(7.05f, 0f, 0f)));
            // Vertical height tolerance boundary (3.5m allowed, 3.6m rejected)
            Assert.IsTrue(helipad.IsPositionInCircularZone(center + new Vector3(0f, 3.5f, 0f)));
            Assert.IsFalse(helipad.IsPositionInCircularZone(center + new Vector3(0f, 3.6f, 0f)));
        }

        [Test]
        public void UTF05_UTCID02_RealExtractionZoneCollider_ContainsWorldPointInsideTrigger()
        {
            var go = Track(new GameObject("Real_ExtractionZone"));
            var box = go.AddComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = new Vector3(10f, 4f, 10f);
            var zone = go.AddComponent<ExtractionZone>();

            Assert.IsTrue(zone.Contains(new Vector3(4.9f, 1.5f, -4.9f)));
            Assert.IsFalse(zone.Contains(new Vector3(5.2f, 1.5f, 0f)));
        }

        // =====================================================================
        // UT-F06: Real PlayerStamina drain (20/s), exhaustion, 20% lock & Outbreak override
        // =====================================================================
        [Test]
        public void UTF06_UTCID01_RealPlayerStamina_StandingStillDoesNotDrainAndSprintDrains20PerSecond()
        {
            var go = Track(new GameObject("Real_PlayerStamina"));
            var stamina = go.AddComponent<PlayerStamina>();
            stamina.ResetStamina();

            // Standing still while holding Shift -> no drain
            Assert.IsFalse(stamina.UpdateStamina(runRequested: true, silentRequested: false, isMoving: false, deltaTime: 1.0f));
            Assert.AreEqual(100f, stamina.CurrentStamina, 0.01f);

            // Moving + sprinting 2.0s -> drains 40 units (20/s)
            Assert.IsTrue(stamina.UpdateStamina(runRequested: true, silentRequested: false, isMoving: true, deltaTime: 2.0f));
            Assert.AreEqual(60f, stamina.CurrentStamina, 0.01f);
            Assert.AreEqual(MovementState.Running, stamina.State);
        }

        [Test]
        public void UTF06_UTCID02_RealPlayerStamina_DepletionTriggersExhaustedLocksSprintUntil20AndSupportsOutbreakOverride()
        {
            var go = Track(new GameObject("Real_PlayerStamina_Exhaustion"));
            var stamina = go.AddComponent<PlayerStamina>();
            stamina.ResetStamina();

            // Drain full 100 stamina over 5.0s -> 0, IsExhausted = true
            stamina.UpdateStamina(runRequested: true, silentRequested: false, isMoving: true, deltaTime: 5.0f);
            Assert.AreEqual(0f, stamina.CurrentStamina, 0.01f);
            Assert.IsTrue(stamina.IsExhausted);

            // Recover for 1.0s (+15 stamina, still < 20 threshold) -> sprint remains locked!
            stamina.UpdateStamina(runRequested: false, silentRequested: false, isMoving: false, deltaTime: 1.0f);
            Assert.AreEqual(15f, stamina.CurrentStamina, 0.01f);
            Assert.IsTrue(stamina.IsExhausted);
            Assert.IsFalse(stamina.UpdateStamina(runRequested: true, silentRequested: false, isMoving: true, deltaTime: 0.01f));

            // Infected Outbreak override (ignoreExhaustion: true) clears exhaustion early when stamina > 0
            var goInf = Track(new GameObject("Real_InfectedStamina"));
            var infStamina = goInf.AddComponent<PlayerStamina>();
            infStamina.ResetStamina();
            infStamina.UpdateStamina(true, false, true, 5.0f);
            infStamina.UpdateStamina(false, false, false, 0.5f); // 7.5 stamina (< 20)
            Assert.IsTrue(infStamina.UpdateStamina(true, false, true, 0.1f, ignoreExhaustion: true));
            Assert.IsFalse(infStamina.IsExhausted);

            // Recover past 20 threshold on normal Survivor -> unlocks sprint
            stamina.UpdateStamina(runRequested: false, silentRequested: false, isMoving: false, deltaTime: 0.5f); // >= 22.5
            Assert.IsTrue(stamina.UpdateStamina(runRequested: true, silentRequested: false, isMoving: true, deltaTime: 0.1f));
            Assert.IsFalse(stamina.IsExhausted);
        }
    }
}
