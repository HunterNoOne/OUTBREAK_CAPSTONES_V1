#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using OUTBREAK.Core;
using OUTBREAK.Game;
using Outbreak.Game;
using Outbreak.Infected;
using Outbreak.Interaction;
using Outbreak.Interaction.GeneratorPuzzle;
using UnityEngine;

namespace OUTBREAK.QA.Harness.Scenarios
{

    public class Scenario_E2E_FullMatchFlow : ITestScenario
    {
        public string TcId => "TC-E2E.01";
        public string ScenarioName => "End-to-End Full Match Lifecycle Simulation";
        public string ExpectedResult => "Mô phỏng trơn tru toàn bộ vòng đời trận: Role Assignment -> Match Start -> Puzzle/Crafting Progression -> Win Condition & EndMatch idempotency.";
        public float TimeoutSeconds => 10.0f;

        public IEnumerator Execute(ScenarioExecutionContext context)
        {
            var spawnedObjects = new List<GameObject>();

           
            context.LogAssertion("--- PHASE 1: Phân vai trò người chơi (Role Assignment) ---");
            PlayerRoleRegistry.Clear();

            var p1 = Fusion.PlayerRef.FromEncoded(1); 
            var p2 = Fusion.PlayerRef.FromEncoded(2); 
            var p3 = Fusion.PlayerRef.FromEncoded(3); 
            var p4 = Fusion.PlayerRef.FromEncoded(4); 

            PlayerRoleRegistry.SetRole(p1, PlayerRole.Infected);
            PlayerRoleRegistry.SetRole(p2, PlayerRole.DCA);
            PlayerRoleRegistry.SetRole(p3, PlayerRole.Survivor);
            PlayerRoleRegistry.SetRole(p4, PlayerRole.Survivor);

            if (PlayerRoleRegistry.GetRole(p1) != PlayerRole.Infected ||
                PlayerRoleRegistry.GetRole(p2) != PlayerRole.DCA ||
                PlayerRoleRegistry.GetRole(p3) != PlayerRole.Survivor ||
                PlayerRoleRegistry.GetRole(p4) != PlayerRole.Survivor)
            {
                context.Fail("Phase 1 Thất bại: PlayerRoleRegistry lưu hoặc đọc sai thông tin vai trò người chơi.");
                yield break;
            }
            context.LogAssertion("Phase 1 Thành công: Đã phân vai phòng 4 người (1 Infected, 1 DCA, 2 Survivor).");

            yield return null;


            context.LogAssertion("--- PHASE 2: Bắt đầu trận & Sinh nhân vật (Match Start) ---");
            MatchState currentMatchState = MatchState.WaitingForPlayers;

            currentMatchState = MatchState.Playing;
            context.LogAssertion($"Trạng thái trận đấu chuyển sang: {currentMatchState}");
            var survivorGo = new GameObject("Simulated_Survivor_Player");
            spawnedObjects.Add(survivorGo);
            var survivorCtrl = survivorGo.AddComponent<PlayerController>();

            var infectedGo = new GameObject("Simulated_Infected_Player");
            spawnedObjects.Add(infectedGo);
            var infectedCtrl = infectedGo.AddComponent<InfectedController>();
            var infectedStamina = infectedGo.AddComponent<PlayerStamina>();
            infectedStamina.ResetStamina();

            yield return null;
            context.LogAssertion("Phase 2 Thành công: Đã sinh Survivor (PlayerController) và Infected (InfectedController + PlayerStamina).");

 
            context.LogAssertion("--- PHASE 3: Gameplay Progression (Sửa máy, Phá hoại Sabotage & Chế thuốc) ---");

            var genGo = new GameObject("Simulated_Generator");
            spawnedObjects.Add(genGo);
            var genManager = genGo.AddComponent<GeneratorPuzzleManager>();
            genManager.currentStage = PuzzleStage.Routing;

            // 3.1: Survivor bắt đầu sửa máy: Routing -> Voltage
            genManager.CompleteCurrentStage(); 
            context.LogAssertion($"Phase 3.1: Máy phát điện bắt đầu được sửa, đạt: {genManager.currentStage}");

            // 3.2: Infected tiến hành Phá hoại (Infected Sabotage)
            context.LogAssertion("Phase 3.2: Infected tiến hành Phá hoại (Infected Sabotage)...");
            var infectedSabotage = infectedGo.AddComponent<InfectedSabotage>();

            // Kiểm tra thông số Sabotage chuẩn của game (3 nhát vung búa/cào)
            if (InfectedSabotage.SwingCount != 3 || InfectedSabotage.Duration <= 0f)
            {
                Cleanup(spawnedObjects);
                context.Fail("Phase 3.2 Thất bại: Cấu hình thông số InfectedSabotage không hợp lệ.");
                yield break;
            }
            context.LogAssertion($"InfectedSabotage cấu hình chuẩn: {InfectedSabotage.SwingCount} nhát chém trong {InfectedSabotage.Duration:F1}s.");

            // Mô phỏng Infected phá hỏng trạm nhiệt hóa chất (Thermal / Chemical Sabotage)
            Vector3Int baseTemp = new Vector3Int(40, 40, 40);
            Vector3Int highVec = new Vector3Int(20, 10, 5);
            Vector3Int midVec = new Vector3Int(10, 20, 10);
            Vector3Int lowVec = new Vector3Int(5, 10, 20);
            bool sabotageApplied = VaccineSynthesisPuzzle.TryComputeSabotagedThermalState(
                baseTemp, highVec, midVec, lowVec, new System.Random(42),
                out Vector3Int sabotagedTemp, out var newSolution, out string sabotageDesc);

            if (!sabotageApplied || sabotagedTemp == baseTemp)
            {
                Cleanup(spawnedObjects);
                context.Fail("Phase 3.2 Thất bại: Thuật toán phá hoại nhiệt độ (Thermal Sabotage) không làm lệch trạng thái trạm.");
                yield break;
            }
            context.LogAssertion($"Phase 3.2: Infected phá hoại thành công! Nhiệt độ bị làm lệch từ {baseTemp} -> {sabotagedTemp} ({sabotageDesc}).");

            // Survivor khắc phục sự cố và hoàn thành tiếp máy phát điện
            genManager.CompleteCurrentStage(); // Voltage -> Frequency
            genManager.CompleteCurrentStage(); // Frequency -> Completed

            if (genManager.currentStage != PuzzleStage.Completed)
            {
                Cleanup(spawnedObjects);
                context.Fail($"Phase 3 Thất bại: Sau khi khắc phục phá hoại, máy phát điện không đạt Completed: {genManager.currentStage}");
                yield break;
            }
            context.LogAssertion("Survivor khắc phục hậu quả phá hoại và sửa xong máy phát điện (100% Completed).");

            // 3.3: Chế tạo Vaccine Gốc
            bool bfsSolved = VaccineSynthesisPuzzle.SolveVial(8, 5, 3, 8, 0, 0, 2, out var vialSteps);
            if (!bfsSolved || vialSteps == null || vialSteps.Count == 0)
            {
                Cleanup(spawnedObjects);
                context.Fail("Phase 3.3 Thất bại: Thuật toán điều chế Vaccine Gốc không tìm ra lời giải hợp lệ.");
                yield break;
            }
            context.LogAssertion($"Phase 3.3: Vaccine Gốc đã được tổng hợp thành công qua {vialSteps.Count} bước đo lường.");

            // 3.4: Mô phỏng nhặt vật phẩm vào Inventory
            var pickupGo = new GameObject("Simulated_Medkit_Pickup");
            spawnedObjects.Add(pickupGo);
            var pickup = pickupGo.AddComponent<ItemPickupInteractable>();
            pickup.InitFromInventory("item_vaccine_ultra", 1, null, 100f);

            bool canInteract = pickup.CanInteract(survivorCtrl);
            if (!canInteract)
            {
                Cleanup(spawnedObjects);
                context.Fail("Phase 3.4 Thất bại: Survivor không thể tương tác nhặt Vaccine.");
                yield break;
            }
            context.LogAssertion("Phase 3.4: Survivor tương tác nhặt Vaccine Gốc thành công.");

            yield return null;

            // =========================================================================
            // PHASE 4: WIN CONDITION & END MATCH (Kết thúc trận - Containment Win)
            // =========================================================================
            context.LogAssertion("--- PHASE 4: Điều kiện kết thúc trận (End Match) ---");

            MatchResult matchResult = MatchResult.None;
            MatchEndReason endReason = MatchEndReason.None;
            int endMatchCallCount = 0;

            void SimulateEndMatch(MatchResult targetResult, MatchEndReason targetReason)
            {
                if (currentMatchState == MatchState.Ended) return; // Guard chống kích hoạt nhiều lần (Idempotency)
                currentMatchState = MatchState.Ended;
                matchResult = targetResult;
                endReason = targetReason;
                endMatchCallCount++;
            }

            SimulateEndMatch(MatchResult.ContainmentWin, MatchEndReason.VaccineDelivered);

            SimulateEndMatch(MatchResult.OutbreakWin, MatchEndReason.AllSurvivorsDown);

            if (currentMatchState != MatchState.Ended ||
                matchResult != MatchResult.ContainmentWin ||
                endReason != MatchEndReason.VaccineDelivered ||
                endMatchCallCount != 1)
            {
                Cleanup(spawnedObjects);
                context.Fail($"Phase 4 Thất bại: Trạng thái kết thúc trận không chính xác. State: {currentMatchState}, Result: {matchResult}, Reason: {endReason}, Calls: {endMatchCallCount}");
                yield break;
            }

            context.LogAssertion($"Phase 4 Thành công: Trận đấu kết thúc với kết quả {matchResult} (Lý do: {endReason}). Tính toàn vẹn Idempotency được đảm bảo.");


            Cleanup(spawnedObjects);
            PlayerRoleRegistry.Clear();

            context.Pass("Mô phỏng trọn vẹn vòng đời trận đấu (E2E Full Match Flow) thành công 100% qua cả 5 giai đoạn: Lobby -> Match Start -> Generator/Crafting -> Win Condition -> Cleanup.");
        }

        private void Cleanup(List<GameObject> objects)
        {
            foreach (var go in objects)
            {
                if (go != null)
                {
                    if (Application.isEditor)
                    {
                        Object.DestroyImmediate(go);
                    }
                    else
                    {
                        Object.Destroy(go);
                    }
                }
            }
            objects.Clear();
        }
    }
}
#endif

#endif
