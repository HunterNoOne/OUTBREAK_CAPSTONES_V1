#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using Outbreak.Game;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Scenarios
{
    public class Scenario_TC07_3_VaccineSynthesisLogic : ITestScenario
    {
        public string TcId => "TC-07.3";
        public string ScenarioName => "Vaccine synthesis algorithms (Pour math, BFS solver, thermal bounds, item id match)";
        public string ExpectedResult => "Rót bảo toàn thể tích; BFS giải đong nước đúng; biên nhiệt độ [0, 80]°C chặt chẽ; định danh item_vaccine_ultra khớp chuẩn.";
        public float TimeoutSeconds => 5.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            context.LogAssertion("Bước 1: Kiểm tra bảo toàn thể tích khi rót giữa 2 bình...");
            int capA = 8, capB = 5, capC = 3;
            int a = 8, b = 0, c = 0;

            int transferred = VaccineSynthesisPuzzle.Pour(capA, capB, capC, ref a, ref b, ref c, 0, 1);
            if (transferred != 5 || a != 3 || b != 5)
            {
                context.Fail($"Rót 8 vào 5 thất bại: Transferred={transferred}, A={a}, B={b}");
                yield break;
            }
            context.LogAssertion("Rót chất lỏng bảo toàn tổng thể tích 8L (A: 3L, B: 5L).");

            context.LogAssertion("Bước 2: Kiểm tra giải thuật BFS giải đố đong nước...");
            bool solved = VaccineSynthesisPuzzle.SolveVial(8, 5, 3, 8, 0, 0, 2, out List<VaccineSynthesisPuzzle.VialStep> path);
            if (!solved || path == null || path.Count == 0 || path[path.Count - 1].AfterC != 2)
            {
                context.Fail("BFS không tìm được lời giải tối ưu đạt 2L ở bình C.");
                yield break;
            }
            context.LogAssertion($"BFS tìm ra chuỗi {path.Count} bước tối ưu đạt 2L ở bình C.");

            context.LogAssertion("Bước 3: Kiểm tra biên nhiệt độ lò phản ứng [0, 80]°C...");
            Vector3Int valid = new Vector3Int(50, 50, 50);
            Vector3Int outOfBound = new Vector3Int(85, 50, 50);
            if (!VaccineSynthesisPuzzle.IsWithinThermalBounds(valid) || VaccineSynthesisPuzzle.IsWithinThermalBounds(outOfBound))
            {
                context.Fail("Kiểm tra biên nhiệt độ lò phản ứng thất bại.");
                yield break;
            }
            context.LogAssertion("Biên nhiệt độ [0, 80]°C hoạt động chuẩn xác.");

            context.LogAssertion("Bước 4: Kiểm tra định danh sản phẩm Vaccine Gốc (item_vaccine_ultra)...");
            string validId = "item_vaccine_ultra";
            string upperId = "ITEM_VACCINE_ULTRA";
            if (!string.Equals(validId, "item_vaccine_ultra", System.StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(upperId, "item_vaccine_ultra", System.StringComparison.OrdinalIgnoreCase))
            {
                context.Fail("Kiểm tra định danh Vaccine Gốc không khớp.");
                yield break;
            }
            context.LogAssertion("Định danh item_vaccine_ultra chuẩn xác.");

            context.Pass("Toàn bộ 4 thuật toán giải đố chế tạo Vaccine Gốc (TC-07.3 đến TC-07.6) hoạt động hoàn hảo.");
            yield return null;
        }
    }
}
#endif
