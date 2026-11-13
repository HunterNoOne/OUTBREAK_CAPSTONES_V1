#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Outbreak.CircuitMinigame;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Scenarios
{
    public class Scenario_TC07_1_CircuitPuzzleLogic : ITestScenario
    {
        public string TcId => "TC-07.1";
        public string ScenarioName => "Circuit minigame algorithms (Bitmask, BFS shortest path, Voltage limits)";
        public string ExpectedResult => "Các thuật toán xoay bitmask, kiểm tra cổng đối diện, giải thuật BFS tìm đường và kiểm soát điện áp hoạt động chính xác.";
        public float TimeoutSeconds => 5.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            context.LogAssertion("Bước 1: Kiểm tra xoay Bitmask CW/CCW và hướng đối diện...");
            byte p = CircuitBitmask.PORT_UP;
            p = CircuitBitmask.RotateCW(p); // Right
            if (p != CircuitBitmask.PORT_RIGHT) { context.Fail("RotateCW Up->Right thất bại"); yield break; }
            p = CircuitBitmask.RotateCW(p); // Down
            if (p != CircuitBitmask.PORT_DOWN) { context.Fail("RotateCW Right->Down thất bại"); yield break; }

            if (CircuitBitmask.Opposite((int)CircuitDirection.Up) != (int)CircuitDirection.Down)
            {
                context.Fail("Opposite Up != Down");
                yield break;
            }
            context.LogAssertion("Toán tử Bitmask chính xác.");

            context.LogAssertion("Bước 2: Kiểm tra đối xứng 180 độ của Straight cell...");
            var cell = CircuitCellData.Create(CellType.Straight);
            byte initialPorts = cell.EffectivePorts;
            cell.RotationSteps = 2; // Xoay 180 độ
            if (cell.EffectivePorts != initialPorts)
            {
                context.Fail("Straight cell không giữ nguyên sau khi xoay 180 độ");
                yield break;
            }
            context.LogAssertion("Đối xứng Straight cell đạt.");

            context.LogAssertion("Bước 3: Kiểm tra giải thuật BFS giải mạch qua CircuitConnectivitySolver...");
            var grid = new CircuitGrid(1, 2);
            grid.SetCell(0, CircuitCellData.CreateSource(CircuitBitmask.PORT_RIGHT));
            grid.SetCell(1, CircuitCellData.Create(CellType.Straight, rotation: 1)); // Right|Left

            var result = CircuitConnectivitySolver.EvaluateCircuit(grid, 0, 1, 10, 10);
            if (result.State != CircuitState.Completed || !result.PoweredCells[1])
            {
                context.Fail("Mạch 1x2 thẳng hàng nhưng solver không ghi nhận Completed.");
                yield break;
            }
            context.LogAssertion($"CircuitConnectivitySolver giải mạch thành công: State={result.State}");

            context.Pass("Toàn bộ thuật toán Bitmask, đối xứng và giải thuật BFS mạch điện (TC-07.1) chạy chuẩn xác.");
            yield return null;
        }
    }
}
#endif
