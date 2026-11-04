#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;

namespace OUTBREAK.QA.Harness
{
    public enum TestScenarioStatus
    {
        PASSED,
        FAILED,
        BLOCKED,
        INCONCLUSIVE,
        PARTIAL
    }

    [Serializable]
    public class ScenarioExecutionResult
    {
        public string tcId;
        public string scenarioName;
        public string timestamp;
        public string buildVersion;
        public string nodeRole; // Host, Client, Standalone
        public string expectedResult;
        public string actualResult;
        public string status; // PASSED, FAILED, BLOCKED, INCONCLUSIVE
        public double durationMs;
        public string errorMessage;
        public List<string> assertionLogs = new List<string>();
    }

    [Serializable]
    public class RuntimeHarnessReport
    {
        public string testRunId;
        public string timestamp;
        public string unityVersion;
        public string environment;
        public int totalScenarios;
        public int passed;
        public int failed;
        public int blocked;
        public int inconclusive;
        public int partial;
        public List<ScenarioExecutionResult> scenarios = new List<ScenarioExecutionResult>();
    }
}
#endif

