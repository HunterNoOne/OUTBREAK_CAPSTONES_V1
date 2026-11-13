# OUTBREAK – BÁO CÁO TOÀN DIỆN VỀ THỰC THI KIỂM THỬ VÀ CHUẨN BỊ REVIEW 2 (TC-06 ĐẾN TC-12)

**Dự án:** OUTBREAK – Asymmetric Multiplayer Game (SWP490 Capstone Project Review 2)  
**Ngày thực hiện:** 04/11/2026  
**Nguyên tắc triển khai:** Loại bỏ hoàn toàn tầng EditMode tĩnh, chuyển giao toàn bộ độ phủ sang Runtime Test Harness, đối soát trung thực với yêu cầu Review 2 (BM01–BM04, Report 5). Đính chính chính xác mã TC-ID (tách riêng bài test hình học vết chân và thể lực Infected sang kịch bản hồi quy `REG-FOOTPRINT`, `REG-INFECTED`).

---

## 1. ĐỐI SOÁT CHUẨN HÓA SỐ LIỆU KIỂM THỬ (RECONCILIATION)

### 1.1. Thống kê số lượng Test Methods & Scenarios
- **Unity NUnit EditMode:** **0 test** (Đã xóa bỏ hoàn toàn 38 tests tĩnh cũ sau khi chuyển giao toàn bộ assertions quan trọng sang Runtime Harness).
- **Unity Runtime Test Harness:** **12 Scenarios** được thực thi tự động qua Batchmode Runner:
  - **7 PASSED:** 
    - `TC-06.2` (Phân vai 4 & 6 người chơi, lưu trữ `PlayerRoleRegistry`)
    - `TC-07.1` (Máy phát điện 4 bước `Routing` $\to$ `Voltage` $\to$ `Frequency` $\to$ `Completed`)
    - `TC-07.1` (Thuật toán mạch điện `CircuitConnectivitySolver`, Bitmask, đối xứng)
    - `TC-07.3` (Giải đố chế thuốc BFS, bảo toàn rót 8L, nhiệt độ, mã `item_vaccine_ultra`)
    - `TC-09.4` (MatchFlow Idempotency và mã hóa byte enum kết quả trận đấu)
    - `REG-FOOTPRINT` (Chiếu raycast vết chân vật lý trên sàn phẳng và dốc 25 độ)
    - `REG-INFECTED` (Hồi quy tiêu hao thể lực quái vật 20/s và kích hoạt cờ Exhausted)
  - **2 PARTIAL:** 
    - `TC-06.3` (Spawn phân tán 0.80m; chưa kiểm tra CharacterController collider trên mesh map)
    - `TC-08.1` (Prompt nhặt đồ `[E]` & `CanInteract()` offline; chưa kiểm tra biến đổi NetworkArray trên mạng)
  - **3 BLOCKED:** 
    - `TC-08.3` (Nhặt đồ 2 client đồng thời trên 2 socket Relay độc lập)
    - `TC-09.1` (ContainmentWin cần StateAuthority live trong session)
    - `TC-10.1` (Ngắt kết nối Client trên relay)
- **Backend .NET 8 xUnit:** **18 Tests** (18 Passed / 18 Total, 0 Failed, 0 Skipped).
- **Bằng chứng artifact chính thức Review 2 được bảo lưu:**
  - Runtime Harness: [`TestResults/Evidence/runtime_harness_report_r2_final.json`](file:///c:/Users/TRIEU/OneDrive/Desktop/Marterial%20Game/OUTBREAK_CAPSTONES_V1/TestResults/Evidence/runtime_harness_report_r2_final.json).
  - Backend xUnit: [`TestResults/Evidence/backend_test_results_r2_final.trx`](file:///c:/Users/TRIEU/OneDrive/Desktop/Marterial%20Game/OUTBREAK_CAPSTONES_V1/TestResults/Evidence/backend_test_results_r2_final.trx).
  - Lịch sử EditMode cũ: [`TestResults/Evidence/unity_editmode_historical_final.xml`](file:///c:/Users/TRIEU/OneDrive/Desktop/Marterial%20Game/OUTBREAK_CAPSTONES_V1/TestResults/Evidence/unity_editmode_historical_final.xml).

### 1.2. Phân bổ chuẩn xác 28 Test Cases Cam kết (TC-IDs)
$$\text{Passed (8)} + \text{Failed (1)} + \text{Partial (2)} + \text{Blocked (13)} + \text{Not Run (4)} = \mathbf{28\text{ TC-IDs}}$$

*(Lưu ý: `TC-08.2` chặn nhặt khi túi đầy / role Infected và `TC-08.4` chống spam dùng item là tính năng gameplay mạng, hiện ghi nhận `BLOCKED` do phụ thuộc vào PlayMode runner và DEF-01; các bài test Footprint và Stamina được tách riêng thành kịch bản Regression để không đánh tráo độ phủ).*

---

## 2. BẢNG TRUY VẾT CHI TIẾT 28 TC-IDS

| TC-ID | Yêu cầu (SRS) | Kịch bản / Test triển khai chính | Kỳ vọng | Thực tế | Trạng thái | Bằng chứng thực tế | Owner | Ghi chú Defect |
|:---|:---|:---|:---|:---|:---:|:---|:---:|:---:|
| **TC-06.1** | F-06 / WF-01 | Đồng bộ nạp cảnh mạng | Host chuyển cảnh, Client tải xong map và vào session | Cần 2 client chạy Relay Fusion | **BLOCKED** | Manual Guide (2 PCs) | Owner A | - |
| **TC-06.2** | F-06 / WF-01 | Phân vai 4-6 người | 4 người: 1 DCA/1 Inf/2 Surv. 6 người: 1 DCA/1 Inf/4 Surv. | Tỷ lệ và registry đạt chuẩn 100% | **PASSED** | `Scenario_TC06_2_RoleAssignmentLogic` | Owner A | - |
| **TC-06.3** | F-06 / WF-01 | Khởi tạo vị trí spawn | Người chơi spawn cách nhau bán kính spread 0.8m | Phân tán 0.80m đạt; chưa check physics collider mesh | **PARTIAL** | `Scenario_TC06_3_PlayerSpawnValidation` | Owner A | - |
| **TC-06.4** | NFR-01 | Đo FPS khung hình ($\ge 60$) | Khung hình $\ge 60\text{ FPS}$ trên GPU GTX 1050 Ti | Chưa đo trên máy có card đồ họa mục tiêu | **NOT RUN** | Unity Profiler | Owner A | - |
| **TC-07.1** | F-07A / WF-01 | Tiến trình máy phát điện | Routing $\to$ Voltage $\to$ Frequency $\to$ Mở cổng Lab | Chuyển đổi tuần tự 4 trạng thái và giải thuật mạch điện đạt | **PASSED** | `Scenario_TC07_1_GeneratorProgression` & `CircuitPuzzleLogic` | Owner A | - |
| **TC-07.2** | F-07A / WF-01 | Khóa tương tác phòng Lab | Trạm điện chưa đóng, phòng Lab khóa không cho chế thuốc | Chặn tương tác bởi PowerZoneController | **BLOCKED** | PlayMode Guard (Chặn bởi DEF-01) | Owner A | DEF-01 |
| **TC-07.3** | F-07B / WF-01 | Bảo toàn thể tích rót chất lỏng | Rót qua lại giữa các bình không mất thể tích | Rót chính xác thể tích, từ chối khi đầy | **PASSED** | `Scenario_TC07_3_VaccineSynthesisLogic` | Owner A | - |
| **TC-07.4** | F-07B / WF-01 | BFS giải đố đong chất lỏng | Tìm đường rót tối ưu đạt thể tích mục tiêu 2L | BFS giải ra chuỗi thao tác đúng | **PASSED** | `Scenario_TC07_3_VaccineSynthesisLogic` | Owner A | - |
| **TC-07.5** | F-07B / WF-01 | Biên nhiệt độ lò phản ứng [0, 80] | Nhiệt độ chỉ trong khoảng [0, 80]°C | Giới hạn chuẩn xác, từ chối giá trị ngoài | **PASSED** | `Scenario_TC07_3_VaccineSynthesisLogic` | Owner A | - |
| **TC-07.6** | F-07B / WF-01 | Khớp mã định danh Vaccine Gốc | Định danh sản phẩm phải là `item_vaccine_ultra` | Khớp chuẩn xác hoa thường | **PASSED** | `Scenario_TC07_3_VaccineSynthesisLogic` | Owner A | - |
| **TC-07.7** | F-07B / WF-01 | Đơn nhất Mẫu Vaccine Gốc | Chỉ tạo duy nhất 1 mẫu Vaccine trên StateAuthority | Cần NetworkRunner Host Mode | **BLOCKED** | PlayMode Guard (Chặn bởi DEF-01) | Owner A | DEF-01 |
| **TC-08.1** | F-08A / WF-01 | Nhặt và Dùng vật phẩm tiêu hao | Nhặt vào toolbar, dùng trừ số lượng | Prompt `[E]` & `CanInteract` offline đạt; chưa đồng bộ mạng | **PARTIAL** | `Scenario_TC08_1_ItemPickupAndUsage` | Owner A | - |
| **TC-08.2** | F-08A / WF-01 | Chặn nhặt khi túi đầy / Infected | Trả về thông báo túi đầy; Infected không nhặt đồ | Cần PlayMode với NetworkObject | **BLOCKED** | PlayMode Guard (Chặn bởi DEF-01) | Owner A | DEF-01 |
| **TC-08.3** | F-08B / WF-01 | Nhặt đồng thời (Anti-duplicate)| 2 người cùng nhặt: chỉ 1 người nhận, despawn ngay | Cần 2 instance client kết nối đồng thời | **BLOCKED** | `Scenario_TC08_3_ConcurrentPickupAntiDuplication` | Owner A | - |
| **TC-08.4** | F-08A / WF-01 | Chống spam click dùng item | Spam phím dùng không gây trừ trùng lặp | Cần PlayMode debounce debounce guard | **BLOCKED** | PlayMode Guard (Chặn bởi DEF-01) | Owner A | DEF-01 |
| **TC-09.1** | F-09 / WF-01 | ContainmentWin (Survivor thắng) | Kết thúc trận với `MatchResult.ContainmentWin` (byte 1) | Cần MatchFlowManager nắm StateAuthority live trong cảnh | **BLOCKED** | `Scenario_TC09_1_ContainmentWinCondition` | Owner A | DEF-01 |
| **TC-09.2** | F-09 / WF-01 | OutbreakWin (Infected thắng) | Kết thúc trận với `MatchResult.OutbreakWin` (byte 2) | Cần PlayMode Host Mode hoàn chỉnh | **BLOCKED** | PlayMode Guard (Chặn bởi DEF-01) | Owner A | DEF-01 |
| **TC-09.3** | F-09 / WF-01 | Hết giờ trận đấu & Overtime | Hết giờ OutbreakWin; giữ vùng thoát kích hoạt Overtime | Cần chạy TickTimer trong PlayMode | **BLOCKED** | PlayMode Guard (Chặn bởi DEF-01 & DEF-04) | Owner A | DEF-01 |
| **TC-09.4** | F-09 / WF-01 | EndMatch Idempotency | Gọi `EndMatch()` nhiều lần chỉ xử lý lần đầu tiên | Kết quả lần đầu được bảo vệ, chặn cuộc gọi trùng | **PASSED** | `Scenario_TC09_4_MatchFlowIdempotency` | Owner A | - |
| **TC-10.1** | F-10 / WF-01 | Client ngắt kết nối an toàn | Host phát hiện `OnPlayerLeft`, despawn an toàn | Cần 2 client kết nối mạng relay | **BLOCKED** | `Scenario_TC10_1_ClientDisconnectHandling` | Owner A | - |
| **TC-10.2** | F-10 / WF-01 | Host ngắt kết nối hủy phòng | Client nhận `OnShutdown`, trở về Login | Cần ngắt tiến trình Host trên máy chủ | **BLOCKED** | Manual Guide (2 PCs) | Owner A | - |
| **TC-10.3** | F-10 / WF-01 | Dọn sạch Runner khi mở phiên | `ClearRunnerReference` dọn sạch runner cũ | Cần test PlayMode chu kỳ kết nối lại | **BLOCKED** | PlayMode Clean (Chặn bởi DEF-01) | Owner A | DEF-01 |
| **TC-11.1** | F-11B / WF-02 | Validation cấu hình tạo item | Bắt buộc `ItemId`, `MaxCount > 0`, từ chối rác | Bắt đúng validation: ID rỗng/Count âm bị từ chối | **PASSED** | `AdminControllerTests.cs` (xUnit) | Owner B | - |
| **TC-11.2** | F-11B / WF-02 | Phân quyền RBAC trên API Items | Endpoint Items chỉ cho Admin/Manager | Thuộc tính `[Authorize(Roles = "...")]` đạt | **PASSED** | `AdminControllerTests.cs` (xUnit) | Owner B | - |
| **TC-11.3** | F-11A / WF-02 | Kiểm tra phân quyền Ban/Debug | User thường không được tự unban hoặc gọi debug set admin | **PHÁT HIỆN LỖ HỔNG:** Thiếu `[Authorize]` trên ban & debug | **FAILED** | `AdminControllerTests.cs` (Xác nhận DEF-05) | Owner B | DEF-05 |
| **TC-11.4** | F-11B / WF-02 | Truyền cấu hình spawn sang Client| Sửa trên API, Client lấy về và áp dụng spawn mới | Cần kết nối live Google Firestore | **NOT RUN** | Cần live service account | Owner B | - |
| **TC-12.1** | Gameplay E2E Workflow | - / WF-01 | Full Game Loop (Login $\to$ Lobby $\to$ Map $\to$ Helipad) | Đòi hỏi 2 người chơi thực hiện trên 2 PC | **NOT RUN** | Manual Guide (2 PCs) | Owner A | - |
| **TC-12.2** | LiveOps E2E Workflow | - / WF-02 | Full Config Loop (Web Admin $\to$ DB $\to$ Game) | Đòi hỏi thao tác Web Admin sang staging | **NOT RUN** | Manual Guide (Web Admin) | Owner B | - |

---

## 3. CHECKLIST ĐÁP ỨNG TIÊU CHUẨN REVIEW 2 (BM01–BM04)

- [x] **BM01 - Design Brief (Phụ lục A - Defense 1.1 Targets):** Phạm vi kiểm thử bao phủ toàn bộ 2 Workflow cam kết (WF-01: Gameplay sinh tồn bất đối xứng, WF-02: Vận hành cấu hình LiveOps).
- [x] **BM02 - Self Review Report:** Minh bạch toàn bộ rủi ro kỹ thuật, ghi nhận trung thực 4 defect chính (DEF-01, DEF-02, DEF-04, DEF-05).
- [x] **BM03 - Record of Changes:** Ghi nhận sự chuyển dịch kiến trúc kiểm thử: Chuyển toàn bộ Unit/Integration kiểm thử Unity từ EditMode sang Runtime Test Harness để phản ánh thực tế runtime.
- [x] **Mục 9.3 (Test case chức năng):** 28 Test Cases phân bổ đầy đủ trên các tính năng bắt buộc ($\ge 3$ tests/feature), 2 main workflows ($\ge 1$ E2E/workflow), các chuyển trạng thái thực thể chính (Lobby $\to$ InGame $\to$ Ended) và NFR-01/04.
- [x] **Sẵn sàng Demo Review 2:** Nhóm đã cấu hình sẵn kịch bản chạy Runtime Harness tự động 1-click cho Giảng viên phản biện kiểm tra trực tiếp trên máy.
