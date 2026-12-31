#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using OUTBREAK.QA.Harness.Scenarios;
using UnityEngine;

namespace OUTBREAK.QA.Harness
{
    /// <summary>
    /// Runtime Test Harness: Điều phối việc nạp, thực thi các kịch bản kiểm thử
    /// và ghi nhận kết quả JSON độc lập, không xâm lấn logic gameplay gốc.
    /// </summary>
    public class RuntimeTestHarness : MonoBehaviour
    {
        public static RuntimeTestHarness Instance { get; private set; }

        [SerializeField] private bool _autoRunOnStart = false;
        private TestCaseRunner _runner;
        private readonly List<ITestScenario> _scenarios = new List<ITestScenario>();

        public RuntimeHarnessReport LatestReport { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureRunnerInitialized();
            RegisterDefaultScenarios();
        }

        private void EnsureRunnerInitialized()
        {
            if (_runner == null)
            {
                _runner = GetComponent<TestCaseRunner>();
                if (_runner == null)
                {
                    _runner = gameObject.AddComponent<TestCaseRunner>();
                }
            }
        }

        private void Start()
        {
            // Kiểm tra tham số dòng lệnh nếu chạy từ batchmode: -runHarness
            string[] args = Environment.GetCommandLineArgs();
            bool runHarnessCli = Array.Exists(args, a => a.Equals("-runHarness", StringComparison.OrdinalIgnoreCase));

            if (_autoRunOnStart || runHarnessCli)
            {
                StartCoroutine(RunAllRegisteredScenariosRoutine(quitAfter: runHarnessCli));
            }
        }

        public void RegisterDefaultScenarios()
        {
            _scenarios.Clear();
            _scenarios.Add(new Scenario_TC01_1_HostRoomInit());
            _scenarios.Add(new Scenario_TC01_2_RelayPingLatency());
            _scenarios.Add(new Scenario_TC02_1_ClientJoinByCode());
            _scenarios.Add(new Scenario_TC02_2_InvalidRoomCode());
            _scenarios.Add(new Scenario_TC03_1_PlayerReadySync());
            _scenarios.Add(new Scenario_TC03_2_MatchStartLock());
            _scenarios.Add(new Scenario_TC04_1_SurvivorLocomotion());
            _scenarios.Add(new Scenario_TC04_2_StaminaConsumption());
            _scenarios.Add(new Scenario_TC04_3_WorldCollision());
            _scenarios.Add(new Scenario_TC05_1_DamageAndIncapacitated());
            _scenarios.Add(new Scenario_TC05_2_TeammateRescueRevive());
            _scenarios.Add(new Scenario_TC06_1_NetworkSceneSync());
            _scenarios.Add(new Scenario_TC06_2_RoleAssignmentLogic());
            _scenarios.Add(new Scenario_TC06_3_PlayerSpawnValidation());
            _scenarios.Add(new Scenario_TC06_4_BaselinePerformance());
            _scenarios.Add(new Scenario_TC07_1_GeneratorProgression());
            _scenarios.Add(new Scenario_TC07_1_CircuitPuzzleLogic());
            _scenarios.Add(new Scenario_TC07_3_VaccineSynthesisLogic());
            _scenarios.Add(new Scenario_TC07_4_FuelGeneratorAndEBoxRealFlow());
            _scenarios.Add(new Scenario_TC07_5_VaultKeypadLockoutFlow());
            _scenarios.Add(new Scenario_TC07_6_HelipadEvacuationStateMachine());
            _scenarios.Add(new Scenario_TC08_1_ItemPickupAndUsage());
            _scenarios.Add(new Scenario_TC08_2_InventoryCapacityAndRole());
            _scenarios.Add(new Scenario_TC08_3_ConcurrentPickupAntiDuplication());
            _scenarios.Add(new Scenario_TC08_4_ItemUseSpamCooldown());
            _scenarios.Add(new Scenario_TC08_5_ElectricPistolBatteryAndDischarge());
            _scenarios.Add(new Scenario_TC09_1_ContainmentWinCondition());
            _scenarios.Add(new Scenario_TC09_2_InfectionWinTransition());
            _scenarios.Add(new Scenario_TC09_3_MatchTimeoutTransition());
            _scenarios.Add(new Scenario_TC09_4_MatchFlowIdempotency());
            _scenarios.Add(new Scenario_TC10_1_ClientDisconnectHandling());
            _scenarios.Add(new Scenario_TC10_2_HostMigrationSessionClose());
            _scenarios.Add(new Scenario_TC12_1_SabotageCooldown());
            _scenarios.Add(new Scenario_TC13_1_DcaDoorAndTabletControl());
            _scenarios.Add(new Scenario_TC13_2_NoisePropagationToInfected());
            _scenarios.Add(new Scenario_TC14_1_InMatchKnowledgeAndEvacQuiz());
            _scenarios.Add(new Scenario_TC15_1_LobbyShopCharacterAndMapFlow());
            _scenarios.Add(new Scenario_E2E_FullMatchFlow());
            _scenarios.Add(new Scenario_Regression_FootprintPlacementPhysics());
            _scenarios.Add(new Scenario_Regression_InfectedStaminaAndMovement());
        }

        public void AddScenario(ITestScenario scenario)
        {
            _scenarios.Add(scenario);
        }

        public void ExecuteAllScenarios(Action<RuntimeHarnessReport> onCompleted = null)
        {
            StartCoroutine(RunAllRegisteredScenariosRoutine(onCompleted: onCompleted));
        }

        public IEnumerator RunDirectSyncRoutine(Action<RuntimeHarnessReport> onCompleted = null)
        {
            return RunAllRegisteredScenariosRoutine(onCompleted: onCompleted, quitAfter: false);
        }

        private IEnumerator RunAllRegisteredScenariosRoutine(Action<RuntimeHarnessReport> onCompleted = null, bool quitAfter = false)
        {
            EnsureRunnerInitialized();
            Debug.Log($"[RuntimeTestHarness] Bắt đầu thực thi {_scenarios.Count} kịch bản...");

            var report = new RuntimeHarnessReport
            {
                testRunId = Guid.NewGuid().ToString("N"),
                timestamp = DateTime.UtcNow.ToString("o"),
                unityVersion = Application.unityVersion,
                environment = Application.isEditor ? "UnityEditor" : "StandalonePlayer",
                totalScenarios = _scenarios.Count
            };

            foreach (var scenario in _scenarios)
            {
                Debug.Log($"[RuntimeTestHarness] Chạy kịch bản: {scenario.TcId} - {scenario.ScenarioName}");
                ScenarioExecutionResult scenarioRes = null;

                IEnumerator runRoutine = _runner.RunScenario(scenario, res => scenarioRes = res);
                while (runRoutine.MoveNext())
                {
                    yield return runRoutine.Current;
                }

                if (scenarioRes != null)
                {
                    report.scenarios.Add(scenarioRes);
                    if (scenarioRes.status == TestScenarioStatus.PASSED.ToString()) report.passed++;
                    else if (scenarioRes.status == TestScenarioStatus.FAILED.ToString()) report.failed++;
                    else if (scenarioRes.status == TestScenarioStatus.BLOCKED.ToString()) report.blocked++;
                    else if (scenarioRes.status == TestScenarioStatus.PARTIAL.ToString()) report.partial++;
                    else report.inconclusive++;

                    Debug.Log($"[RuntimeTestHarness] Kịch bản {scenario.TcId} -> {scenarioRes.status} ({scenarioRes.durationMs:F1}ms)");
                }
            }

            LatestReport = report;
            string savedPath = TestResultRecorder.SaveReport(report);
            Debug.Log($"[RuntimeTestHarness] Hoàn thành test run. Passed: {report.passed}/{report.totalScenarios}. File: {savedPath}");

            onCompleted?.Invoke(report);

            if (quitAfter)
            {
                Debug.Log("[RuntimeTestHarness] Thoát ứng dụng theo cờ -runHarness...");
                Application.Quit(report.failed > 0 ? 1 : 0);
            }
        }
    }
}
#endif

