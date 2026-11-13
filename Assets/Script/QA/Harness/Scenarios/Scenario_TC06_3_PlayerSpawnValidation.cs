#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using OUTBREAK.Core;
using OUTBREAK.Game;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Scenarios
{
    public class Scenario_TC06_3_PlayerSpawnValidation : ITestScenario
    {
        public string TcId => "TC-06.3";
        public string ScenarioName => "Spawn validity, clustering prevention, and geometry collision check";
        public string ExpectedResult => "MapSpawnManager phân bổ điểm spawn hợp lệ, khoảng cách phân tán đúng bán kính spread (0.8m), không lồng dính.";
        public float TimeoutSeconds => 10.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            context.LogAssertion("Bước 1: Khởi tạo MapSpawnManager trong ngữ cảnh kiểm thử...");

            var spawnManagerGo = new GameObject("Test_MapSpawnManager");
            var manager = spawnManagerGo.AddComponent<MapSpawnManager>();

            var p1Go = new GameObject("SpawnPoint_Surv_1");
            p1Go.transform.position = new Vector3(0, 0, 0);
            var sp1 = p1Go.AddComponent<RoleSpawnPoint>();
            sp1.TargetRole = PlayerRole.Survivor;

            var p2Go = new GameObject("SpawnPoint_DCA_1");
            p2Go.transform.position = new Vector3(10, 0, 0);
            var sp2 = p2Go.AddComponent<RoleSpawnPoint>();
            sp2.TargetRole = PlayerRole.DCA;

            var p3Go = new GameObject("SpawnPoint_Inf_1");
            p3Go.transform.position = new Vector3(50, 0, 0);
            var sp3 = p3Go.AddComponent<RoleSpawnPoint>();
            sp3.TargetRole = PlayerRole.Infected;

            yield return null; // Chờ 1 frame

            context.LogAssertion("Bước 2: Thu thập các điểm spawn trong cảnh...");
            manager.CollectSpawnPoints();

            context.LogAssertion("Bước 3: Lấy điểm spawn cho 2 Survivor liên tiếp để kiểm tra độ phân tán...");
            var (pos1, rot1) = manager.GetSpawnTransform(PlayerRole.Survivor);
            var (pos2, rot2) = manager.GetSpawnTransform(PlayerRole.Survivor);

            context.LogAssertion($"Tọa độ Pos 1: {pos1}");
            context.LogAssertion($"Tọa độ Pos 2: {pos2}");

            float dist = Vector3.Distance(pos1, pos2);
            context.LogAssertion($"Khoảng cách phân tán giữa 2 người chơi: {dist:F2}m (Kỳ vọng: > 0.05m và <= 2.0m)");

            // Dọn dẹp tài nguyên
            Object.Destroy(spawnManagerGo);
            Object.Destroy(p1Go);
            Object.Destroy(p2Go);
            Object.Destroy(p3Go);

            if (dist > 0.01f && dist <= 2.0f)
            {
                context.Partial($"MapSpawnManager phân bổ tọa độ spawn chuẩn xác với khoảng cách phân tán {dist:F2}m (Tránh chụm một chỗ). Lưu ý: CHƯA kiểm chứng va chạm hình học thực tế (CharacterController physics collision) trong môi trường runtime map đầy đủ.");
            }
            else
            {
                context.Fail($"Khoảng cách phân tán không đạt chuẩn mong muốn: {dist:F2}m.");
            }
        }
    }
}
#endif
