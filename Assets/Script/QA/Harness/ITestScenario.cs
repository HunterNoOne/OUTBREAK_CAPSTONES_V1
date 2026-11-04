#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;

namespace OUTBREAK.QA.Harness
{
    public interface ITestScenario
    {
        string TcId { get; }
        string ScenarioName { get; }
        string ExpectedResult { get; }
        float TimeoutSeconds { get; }

        IEnumerator Execute(ScenarioExecutionContext context);
    }

    public class ScenarioExecutionContext
    {
        public ScenarioExecutionResult Result { get; }
        public bool IsFinished { get; set; }

        public ScenarioExecutionContext(string tcId, string name, string expected)
        {
            Result = new ScenarioExecutionResult
            {
                tcId = tcId,
                scenarioName = name,
                expectedResult = expected,
                timestamp = System.DateTime.UtcNow.ToString("o"),
                buildVersion = UnityEngine.Application.version,
                nodeRole = "Standalone",
                status = TestScenarioStatus.INCONCLUSIVE.ToString()
            };
        }

        public void Pass(string actualMessage)
        {
            Result.status = TestScenarioStatus.PASSED.ToString();
            Result.actualResult = actualMessage;
            Result.assertionLogs.Add($"[PASS] {actualMessage}");
            IsFinished = true;
        }

        public void Fail(string errorMessage)
        {
            Result.status = TestScenarioStatus.FAILED.ToString();
            Result.actualResult = errorMessage;
            Result.errorMessage = errorMessage;
            Result.assertionLogs.Add($"[FAIL] {errorMessage}");
            IsFinished = true;
        }

        public void Block(string blockReason)
        {
            Result.status = TestScenarioStatus.BLOCKED.ToString();
            Result.actualResult = blockReason;
            Result.errorMessage = blockReason;
            Result.assertionLogs.Add($"[BLOCKED] {blockReason}");
            IsFinished = true;
        }

        public void Partial(string partialMessage)
        {
            Result.status = TestScenarioStatus.PARTIAL.ToString();
            Result.actualResult = partialMessage;
            Result.assertionLogs.Add($"[PARTIAL] {partialMessage}");
            IsFinished = true;
        }

        public void LogAssertion(string log)
        {
            Result.assertionLogs.Add(log);
        }
    }
}
#endif

