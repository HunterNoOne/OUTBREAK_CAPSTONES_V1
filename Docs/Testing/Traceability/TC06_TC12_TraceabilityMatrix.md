# OUTBREAK – MA TRẬN TRUY VẾT KIỂM THỬ (REVIEW 2 TRACEABILITY MATRIX)

| TC-ID | Tên Test Case | Feature ID | Workflow ID | State Transition / NFR | Owner | Triển khai chính thức (Review 2) | Trạng thái thực tế | Bằng chứng kiểm thử |
| :--- | :--- | :--- | :--- | :--- | :---: | :--- | :---: | :--- |
| **TC-06.1** | Đồng bộ nạp cảnh mạng | F-06 | WF-01 | Lobby $\to$ InGame | Owner A | Manual Multi-client E2E | **BLOCKED** | Cần 2 PC kết nối Relay Photon Fusion |
| **TC-06.2** | Quy tắc phân vai 4-6 người | F-06 | WF-01 | Role Assignment | Owner A | **Runtime Harness** | **PASSED** | `Scenario_TC06_2_RoleAssignmentLogic.cs` |
| **TC-06.3** | Khởi tạo vị trí spawn | F-06 | WF-01 | Physics Bounds | Owner A | **Runtime Harness** | **PARTIAL** | `Scenario_TC06_3_PlayerSpawnValidation.cs` |
| **TC-06.4** | Đo kiểm FPS khung hình | F-06 | WF-01 | NFR-01 (FPS $\ge 60$) | Owner A | Performance Profiler | **NOT RUN** | Cần phần cứng mục tiêu GPU GTX 1050 Ti |
| **TC-07.1** | Tiến trình máy phát điện Act 1 | F-07A | WF-01 | Act1 $\to$ Act2 | Owner A | **Runtime Harness** | **PASSED** | `Scenario_TC07_1_GeneratorProgression.cs` & `Scenario_TC07_1_CircuitPuzzleLogic.cs` |
| **TC-07.2** | Khóa tương tác phòng Lab | F-07A | WF-01 | State Guard | Owner A | PlayMode Guard | **BLOCKED** | Bị chặn do lỗi DEF-01 trong PlayMode |
| **TC-07.3** | Bảo toàn thể tích rót chất lỏng | F-07B | WF-01 | Algorithm Unit | Owner A | **Runtime Harness** | **PASSED** | `Scenario_TC07_3_VaccineSynthesisLogic.cs` |
| **TC-07.4** | Giải thuật BFS đong chất lỏng | F-07B | WF-01 | Algorithm Unit | Owner A | **Runtime Harness** | **PASSED** | `Scenario_TC07_3_VaccineSynthesisLogic.cs` |
| **TC-07.5** | Biên nhiệt độ lò phản ứng [0,80]| F-07B | WF-01 | Algorithm Unit | Owner A | **Runtime Harness** | **PASSED** | `Scenario_TC07_3_VaccineSynthesisLogic.cs` |
| **TC-07.6** | Xác thực mã Vaccine Gốc | F-07B | WF-01 | Item Match | Owner A | **Runtime Harness** | **PASSED** | `Scenario_TC07_3_VaccineSynthesisLogic.cs` |
| **TC-07.7** | Đơn nhất Mẫu Vaccine Gốc | F-07B | WF-01 | Act3 $\to$ Evacuation | Owner A | PlayMode Host Guard | **BLOCKED** | Bị chặn do lỗi DEF-01 trong PlayMode |
| **TC-08.1** | Nhặt & Dùng vật phẩm tiêu hao | F-08A | WF-01 | World $\to$ Inventory | Owner A | **Runtime Harness** | **PARTIAL** | `Scenario_TC08_1_ItemPickupAndUsage.cs` |
| **TC-08.2** | Chặn nhặt khi túi đầy hoặc Infected | F-08A | WF-01 | Inventory Guard | Owner A | PlayMode Guard | **BLOCKED** | Cần PlayMode NetworkObject; Chặn bởi DEF-01 |
| **TC-08.3** | Nhặt đồng thời (Anti-duplication) | F-08B | WF-01 | Network Concurrency | Owner A | **Runtime Harness** | **BLOCKED** | `Scenario_TC08_3_ConcurrentPickupAntiDuplication.cs` |
| **TC-08.4** | Chống spam click dùng vật phẩm | F-08A | WF-01 | Debounce Guard | Owner A | PlayMode Guard | **BLOCKED** | Cần PlayMode debounce; Chặn bởi DEF-01 |
| **TC-09.1** | ContainmentWin (Survivor thắng) | F-09 | WF-01 | Extraction $\to$ Ended | Owner A | **Runtime Harness** | **BLOCKED** | `Scenario_TC09_1_ContainmentWinCondition.cs` |
| **TC-09.2** | OutbreakWin (Infected thắng) | F-09 | WF-01 | Playing $\to$ Ended | Owner A | PlayMode Host Guard | **BLOCKED** | Cần môi trường PlayMode Host Mode |
| **TC-09.3** | Hết giờ trận đấu & Overtime | F-09 | WF-01 | Timing Rules | Owner A | PlayMode Timing | **BLOCKED** | Bị chặn do lỗi DEF-01 và DEF-04 |
| **TC-09.4** | EndMatch Idempotency | F-09 | WF-01 | Idempotent Transition | Owner A | **Runtime Harness** | **PASSED** | `Scenario_TC09_4_MatchFlowIdempotency.cs` |
| **TC-10.1** | Client ngắt kết nối an toàn | F-10 | WF-01 | Session Recovery | Owner A | **Runtime Harness** | **BLOCKED** | `Scenario_TC10_1_ClientDisconnectHandling.cs` |
| **TC-10.2** | Host ngắt kết nối hủy phòng | F-10 | WF-01 | Session Recovery | Owner A | Manual Multi-client E2E | **BLOCKED** | Cần ngắt tiến trình Host máy chủ vật lý |
| **TC-10.3** | Dọn sạch Runner khi mở phiên mới | F-10 | WF-01 | Memory & Callbacks | Owner A | PlayMode Clean | **BLOCKED** | Bị chặn do lỗi DEF-01 |
| **TC-11.1** | Validation cấu hình tạo vật phẩm | F-11B | WF-02 | Input Validation | Owner B | **Backend xUnit** | **PASSED** | `AdminControllerTests.cs` (Release .NET 8) |
| **TC-11.2** | Phân quyền RBAC trên API Items | F-11B | WF-02 | NFR-04 (Role Check) | Owner B | **Backend xUnit** | **PASSED** | `AdminControllerTests.cs` (Release .NET 8) |
| **TC-11.3** | Giám sát lỗ hổng Backdoor/Ban | F-11A | WF-02 | Security Defect | Owner B | **Backend xUnit** | **FAILED** | `AdminControllerTests.cs` (Xác nhận DEF-05) |
| **TC-11.4** | Truyền cấu hình spawn sang Client | F-11B | WF-02 | NFR-03 (Configurability) | Owner B | System Sync | **NOT RUN** | Cần live Google Firestore Service Account |
| **TC-12.1** | Gameplay E2E Workflow | - | WF-01 | Full Game Loop | Owner A | Manual Multi-client E2E | **NOT RUN** | Chuỗi Login $\to$ Lobby $\to$ Map $\to$ Helipad |
| **TC-12.2** | LiveOps E2E Workflow | - | WF-02 | Full Config Loop | Owner B | Manual Admin E2E | **NOT RUN** | Web Admin $\to$ Firestore $\to$ API $\to$ Unity |

---

### Kịch bản Hồi quy Bổ trợ (Regression Scenarios - Không tính vào 28 TC-IDs)
- **REG-FOOTPRINT**: [`Scenario_Regression_FootprintPlacementPhysics.cs`](file:///c:/Users/TRIEU/OneDrive/Desktop/Marterial%20Game/OUTBREAK_CAPSTONES_V1/Assets/Script/QA/Harness/Scenarios/Scenario_Regression_FootprintPlacementPhysics.cs) $\to$ **PASSED** (Kiểm tra hình học raycast mặt phẳng, dốc 25 độ).
- **REG-INFECTED**: [`Scenario_Regression_InfectedStaminaAndMovement.cs`](file:///c:/Users/TRIEU/OneDrive/Desktop/Marterial%20Game/OUTBREAK_CAPSTONES_V1/Assets/Script/QA/Harness/Scenarios/Scenario_Regression_InfectedStaminaAndMovement.cs) $\to$ **PASSED** (Kiểm tra thể lực quái vật, tiêu hao 20/s và kích hoạt Exhausted).
