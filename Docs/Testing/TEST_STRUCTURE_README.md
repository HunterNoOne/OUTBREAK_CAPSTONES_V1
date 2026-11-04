# OUTBREAK – KIẾN TRÚC VÀ QUY TRÌNH KIỂM THỬ DỰ ÁN (REVIEW 2 STANDARD)

**Dự án:** OUTBREAK – Asymmetric Multiplayer Survival Horror  
**Nhóm phát triển:** 2 thành viên (Owner A – Gameplay/Unity/Photon Fusion, Owner B – Backend/.NET/AdminWeb)  
**Tiêu chuẩn áp dụng:** SWP490 Capstone Project Review 2 (Mục 9.3 & 9.4)

---

## 1. TỔNG QUAN KIẾN TRÚC KIỂM THỬ CHÍNH THỨC (FINAL ARCHITECTURE)

Nhằm tối ưu hóa quy trình kiểm thử, loại bỏ sự cồng kềnh và phụ thuộc giả tạo của các bài test NUnit EditMode cũ (vốn chạy trong môi trường Editor tĩnh không phản ánh được vòng lặp game runtime), dự án **OUTBREAK** đã hoàn thành chuyển đổi toàn diện sang kiến trúc kiểm thử 3 trụ cột:

1. **Unity Runtime Test Harness (Automated Integration & System)**:
   - Nằm trực tiếp trong runtime assembly (`Assets/Script/QA/Harness/`).
   - Chạy các kịch bản thực tế của gameplay: Tiến trình máy phát điện, thuật toán giải đố minigame (Mạch điện, Rót hóa chất BFS, Nhiệt độ), phân vai người chơi, raycast vết chân vật lý, kiểm soát thể lực quái vật, nhặt đồ và kết quả trận đấu.
   - Hỗ trợ thực thi tự động cả trong Editor GUI và Unity Batchmode CLI không đồ họa.
2. **Backend .NET 8 API (Automated Unit & Security xUnit)**:
   - Nằm trong `Outbreak.Api.Tests/`.
   - Kiểm tra xác thực (JWT/OTP), phân quyền quản trị RBAC trên API Items, validation dữ liệu cấu hình, và phát hiện/giám sát lỗ hổng bảo mật DEF-05.
3. **Manual E2E Testing (System & LiveOps Workflows)**:
   - Hướng dẫn kiểm thử thủ công đa người chơi (WF-01) trên 2 máy tính vật lý và chuỗi vận hành LiveOps (WF-02) từ Web Admin sang Staging.

---

## 2. CÂY THƯ MỤC HỆ THỐNG KIỂM THỬ

```
OUTBREAK_CAPSTONES_V1/
├── Assets/
│   ├── Editor/
│   │   └── Tests/
│   │       ├── QA/                                  <-- Bridge Menu thực thi Batchmode CLI
│   │       │   ├── HarnessMenu.cs
│   │       │   └── HarnessMenu.cs.meta
│   │       ├── IconCaptureTest.cs                   <-- Tiện ích QA chụp icon vật phẩm
│   │       └── IconCaptureTest.cs.meta
│   └── Script/
│       └── QA/
│           └── Harness/                             <-- Trụ cột 1: Runtime Test Harness Framework
│               ├── ITestScenario.cs                 <-- Giao diện kịch bản chuẩn
│               ├── RuntimeTestHarness.cs            <-- Trình điều phối chạy đồng bộ/bất đồng bộ
│               ├── ScenarioExecutionResult.cs       <-- Cấu trúc kết quả & Context ghi log assertion
│               ├── TestCaseRunner.cs                <-- Quản lý coroutine và timeout
│               ├── TestResultRecorder.cs            <-- Xuất báo cáo JSON tự động
│               ├── Multiplayer/
│               │   └── FusionMultiplayerTestFixture.cs
│               └── Scenarios/                       <-- 12 Kịch bản kiểm thử Runtime
│                   ├── Scenario_TC06_2_RoleAssignmentLogic.cs
│                   ├── Scenario_TC06_3_PlayerSpawnValidation.cs
│                   ├── Scenario_TC07_1_GeneratorProgression.cs
│                   ├── Scenario_TC07_1_CircuitPuzzleLogic.cs
│                   ├── Scenario_TC07_3_VaccineSynthesisLogic.cs
│                   ├── Scenario_TC08_1_ItemPickupAndUsage.cs
│                   ├── Scenario_TC08_2_FootprintPlacementPhysics.cs
│                   ├── Scenario_TC08_3_ConcurrentPickupAntiDuplication.cs
│                   ├── Scenario_TC08_4_InfectedStaminaAndMovementRegression.cs
│                   ├── Scenario_TC09_1_ContainmentWinCondition.cs
│                   ├── Scenario_TC09_4_MatchFlowIdempotency.cs
│                   └── Scenario_TC10_1_ClientDisconnectHandling.cs
├── Outbreak.Api.Tests/                              <-- Trụ cột 2: Backend .NET 8 xUnit
│   ├── Admin/                                       <-- AdminControllerTests.cs (Items RBAC, Ban Defect)
│   ├── Authentication/                              <-- AuthControllerTests.cs (Login, OTP, Lockout)
│   └── Legacy/                                      <-- QuizLogicTests.cs (Logic minigame kế thừa)
├── Docs/
│   └── Testing/                                     <-- Trụ cột 3: Tài liệu & Ma trận truy vết
│       ├── ExecutionReports/
│       │   └── TC06_TC12_ExecutionReport.md         <-- Báo cáo thực thi & Bằng chứng artifact
│       ├── ManualGuides/
│       │   └── TC06_TC12_ManualExecutionGuide.md    <-- Kịch bản test thủ công E2E 2 PC
│       ├── TestCases/
│       │   └── TC06_TC12_TestCases.md               <-- Đặc tả 28 test cases cam kết
│       ├── Traceability/
│       │   └── TC06_TC12_TraceabilityMatrix.md      <-- Ma trận truy vết SRS/WF/Owner
│       └── TEST_STRUCTURE_README.md
└── TestResults/                                     <-- Kho lưu trữ bằng chứng kiểm thử
    ├── Backend/                                     <-- File TRX từ dotnet test
    ├── RuntimeHarness/                              <-- File JSON từ Runtime Harness
    └── Unity/                                       <-- File XML/Log lưu trữ lịch sử
```

---

## 3. LỆNH THỰC THI KIỂM THỬ TỰ ĐỘNG

### 3.1. Chạy Backend .NET 8 xUnit Tests
```powershell
dotnet test Outbreak.Api.Tests/Outbreak.Api.Tests.csproj --configuration Release --logger "trx;LogFileName=test_results_r2_final.trx"
```
*Kết quả:* **18 Passed / 18 Total (0 Failed)** trong 15ms.

### 3.2. Chạy Unity Runtime Test Harness (Batchmode CLI)
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.22f1\Editor\Unity.exe" `
  -batchmode `
  -nographics `
  -projectPath "C:\Users\TRIEU\OneDrive\Desktop\Marterial Game\OUTBREAK_CAPSTONES_V1" `
  -executeMethod OUTBREAK.QA.Editor.HarnessMenu.RunHarnessFromBatchmode `
  -logFile "TestResults\harness_exec_r2_final.log"
```
*Kết quả:* Tự động chạy tuần tự 12 kịch bản gameplay, xuất file JSON chi tiết tại `TestResults/RuntimeHarness/runtime_harness_report_<timestamp>.json`.
