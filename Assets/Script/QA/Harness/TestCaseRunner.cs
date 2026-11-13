#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace OUTBREAK.QA.Harness
{
    public class TestCaseRunner : MonoBehaviour
    {
        public IEnumerator RunScenario(ITestScenario scenario, Action<ScenarioExecutionResult> onCompleted)
        {
            var context = new ScenarioExecutionContext(scenario.TcId, scenario.ScenarioName, scenario.ExpectedResult);
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            IEnumerator scenarioRoutine = null;
            try
            {
                scenarioRoutine = scenario.Execute(context);
            }
            catch (Exception ex)
            {
                context.Fail($"Exception khi khởi tạo kịch bản: {ex.Message}\n{ex.StackTrace}");
            }

            if (scenarioRoutine != null)
            {
                float elapsed = 0f;
                while (!context.IsFinished && elapsed < scenario.TimeoutSeconds)
                {
                    bool hasNext = false;
                    try
                    {
                        hasNext = scenarioRoutine.MoveNext();
                    }
                    catch (Exception ex)
                    {
                        context.Fail($"Exception trong lúc thực thi: {ex.Message}\n{ex.StackTrace}");
                        break;
                    }

                    if (!hasNext && !context.IsFinished)
                    {
                        // Routine kết thúc mà không gọi Pass/Fail/Block
                        context.Result.status = TestScenarioStatus.INCONCLUSIVE.ToString();
                        context.Result.actualResult = "Kịch bản kết thúc nhưng không có assertion nào kết luận.";
                        break;
                    }

                    yield return scenarioRoutine.Current;
                    elapsed += Time.unscaledDeltaTime;
                }

                if (!context.IsFinished && elapsed >= scenario.TimeoutSeconds)
                {
                    context.Fail($"Timeout sau {scenario.TimeoutSeconds}s mà không đạt kết quả.");
                }
            }

            stopwatch.Stop();
            context.Result.durationMs = stopwatch.Elapsed.TotalMilliseconds;

            onCompleted?.Invoke(context.Result);
        }
    }
}
#endif

