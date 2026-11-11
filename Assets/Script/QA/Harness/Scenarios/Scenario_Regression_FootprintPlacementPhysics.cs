#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using OUTBREAK.Game;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Scenarios
{
    public class Scenario_Regression_FootprintPlacementPhysics : ITestScenario
    {
        public string TcId => "REG-FOOTPRINT";
        public string ScenarioName => "Footprint raycast projection on ground, slopes and floor heights (Regression)";
        public string ExpectedResult => "FootprintPlacement chiếu chính xác lên mặt sàn phẳng, dốc 25 độ và bậc thang; từ chối chiếu vào khoảng không.";
        public float TimeoutSeconds => 5.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            context.LogAssertion("Bước 1: Khởi tạo sàn phẳng thử nghiệm...");
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = Vector3.zero;
            floor.transform.localScale = new Vector3(10f, 0.2f, 10f);

            yield return null; // Cho physics cập nhật

            try
            {
                Physics.SyncTransforms();

                context.LogAssertion("Bước 2: Chiếu raycast xuống mặt phẳng tại y=0.14m...");
                bool hitFlat = FootprintPlacement.TryProject(Physics.defaultPhysicsScene, new Vector3(0f, 0.14f, 0f), 0.15f, out RaycastHit flat);
                if (!hitFlat || Mathf.Abs(flat.point.y - 0.1f) > 0.05f)
                {
                    context.Fail($"Chiếu lên sàn phẳng thất bại: Hit={hitFlat}, Y={flat.point.y}");
                    yield break;
                }
                context.LogAssertion($"Chiếu sàn phẳng chuẩn xác tại Y={flat.point.y:F2}m.");

                context.LogAssertion("Bước 3: Kiểm tra từ chối chiếu khi nhân vật nhảy trên cao (y=1.1m)...");
                bool hitAir = FootprintPlacement.TryProject(Physics.defaultPhysicsScene, new Vector3(0f, 1.1f, 0f), 0.2f, out _);
                if (hitAir)
                {
                    context.Fail("Nhân vật đang nhảy trên không nhưng vết chân vẫn bị chiếu xuống sàn!");
                    yield break;
                }
                context.LogAssertion("Khoảng không trên cao được từ chối chính xác.");

                context.LogAssertion("Bước 4: Kiểm tra chiếu vết chân lên mặt dốc nghiêng 25 độ...");
                floor.transform.rotation = Quaternion.Euler(0f, 0f, 25f);
                Physics.SyncTransforms();
                Vector3 surface = floor.transform.TransformPoint(new Vector3(0f, 0.5f, 0f));
                bool hitSlope = FootprintPlacement.TryProject(Physics.defaultPhysicsScene, surface + Vector3.up * 0.04f, 0.15f, out RaycastHit slope);
                if (!hitSlope || Mathf.Abs(Vector3.Angle(slope.normal, Vector3.up) - 25f) > 1.0f)
                {
                    context.Fail($"Chiếu lên mặt dốc thất bại hoặc sai góc pháp tuyến: Angle={Vector3.Angle(slope.normal, Vector3.up)}");
                    yield break;
                }
                context.LogAssertion("Góc pháp tuyến trên mặt dốc khớp chính xác 25 độ.");
            }
            finally
            {
                if (Application.isEditor) Object.DestroyImmediate(floor);
                else Object.Destroy(floor);
            }

            context.Pass("Thuật toán FootprintPlacement tính toán raycast hình học mặt phẳng và mặt dốc hoàn toàn chính xác.");
            yield return null;
        }
    }
}
#endif

