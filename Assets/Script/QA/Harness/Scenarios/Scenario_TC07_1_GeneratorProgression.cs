#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Outbreak.Interaction.GeneratorPuzzle;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Scenarios
{
    public class Scenario_TC07_1_GeneratorProgression : ITestScenario
    {
        public string TcId => "TC-07.1";
        public string ScenarioName => "Generator progression (Routing -> Voltage -> Frequency -> Completed)";
        public string ExpectedResult => "GeneratorPuzzleManager tuần tự chuyển trạng thái từ Routing sang Voltage, Frequency và Completed thông qua CompleteCurrentStage().";
        public float TimeoutSeconds => 5.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            context.LogAssertion("Bước 1: Khởi tạo GeneratorPuzzleManager...");
            var go = new GameObject("Test_GeneratorPuzzleManager");
            var manager = go.AddComponent<GeneratorPuzzleManager>();

            context.LogAssertion("Bước 2: Đặt stage ban đầu về Routing...");
            manager.currentStage = PuzzleStage.Routing;

            yield return null;

            context.LogAssertion("Bước 3: Gọi CompleteCurrentStage() lần 1...");
            manager.CompleteCurrentStage();
            if (manager.currentStage != PuzzleStage.Voltage)
            {
                Object.Destroy(go);
                context.Fail($"Sau lần 1 kỳ vọng Voltage nhưng thực tế là: {manager.currentStage}");
                yield break;
            }
            context.LogAssertion($"Stage hiện tại: {manager.currentStage} (Chính xác)");

            context.LogAssertion("Bước 4: Gọi CompleteCurrentStage() lần 2...");
            manager.CompleteCurrentStage();
            if (manager.currentStage != PuzzleStage.Frequency)
            {
                Object.Destroy(go);
                context.Fail($"Sau lần 2 kỳ vọng Frequency nhưng thực tế là: {manager.currentStage}");
                yield break;
            }
            context.LogAssertion($"Stage hiện tại: {manager.currentStage} (Chính xác)");

            context.LogAssertion("Bước 5: Gọi CompleteCurrentStage() lần 3...");
            manager.CompleteCurrentStage();
            if (manager.currentStage != PuzzleStage.Completed)
            {
                Object.Destroy(go);
                context.Fail($"Sau lần 3 kỳ vọng Completed nhưng thực tế là: {manager.currentStage}");
                yield break;
            }
            context.LogAssertion($"Stage hiện tại: {manager.currentStage} (Chính xác)");

            Object.Destroy(go);
            context.Pass("GeneratorPuzzleManager tuần tự hoàn thành Routing -> Voltage -> Frequency -> Completed chính xác theo quy trình.");
        }
    }
}
#endif

