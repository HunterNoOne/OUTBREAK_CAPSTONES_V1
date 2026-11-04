# OUTBREAK – DANH MỤC TEST CASE TC-06 ĐẾN TC-12 (SWP490 REVIEW 2)

Tài liệu đặc tả chi tiết toàn bộ các Test Case thuộc phạm vi từ **TC-06 đến TC-12** của dự án trò chơi **OUTBREAK**, đối chiếu trực tiếp với mã nguồn hiện có, tài liệu GDD v7.1.1 và SRS v2.0.

---

## 1. PHÂN CÔNG TRÁCH NHIỆM KIỂM THỬ
- **Owner A (Unity / Gameplay / Photon Fusion)**: Chịu trách nhiệm triển khai và xác minh các kịch bản liên quan đến Unity EditMode, PlayMode, đồng bộ mạng Fusion 2, logic giải đố, cơ chế nhặt đồ và vòng lặp Gameplay E2E (TC-06, TC-07, TC-08, TC-09, TC-10, TC-12.1).
- **Owner B (.NET API / Admin Web / LiveOps)**: Chịu trách nhiệm triển khai và xác minh các kịch bản liên quan đến REST API, phân quyền bảo mật RBAC, validation cấu hình vật phẩm, giám sát phiên và vòng lặp LiveOps E2E (TC-11, TC-12.2).

---

## 2. DANH MỤC TEST CASE CHI TIẾT

### NHÓM TC-06: CHUYỂN MAP, PHÂN VAI VÀ SPAWN
- **TC-06.1 – Scene Synchronization (Đồng bộ chuyển cảnh mạng)**
  - **Mục tiêu**: Host bắt đầu trận đấu, toàn bộ Client kết nối nạp đúng Scene `Map_bio_1_V3`, phiên mạng giữ vững, không sinh trùng lặp `NetworkRunner`.
  - **Phương thức**: Integration Test (Multiplayer PlayMode).
  - **Điều kiện đầu**: 1 Host và ít nhất 1 Client trong phòng sảnh `Trieu_Lobby_V2`, đã nhấn Ready.
  - **Kỳ vọng**: `runner.SetActiveScene("Map_bio_1_V3")` thực thi thành công; camera sảnh giải phóng, camera nhân vật kích hoạt; `Runner.IsRunning == true`.
- **TC-06.2 – Role Assignment Rules (Quy tắc phân chia vai trò)**
  - **Mục tiêu**: Phân bổ đúng cơ cấu vai trò theo số lượng người chơi đã duyệt. Với phòng chuẩn 4–6 người: đúng 1 DCA, đúng 1 Infected ban đầu, còn lại là Survivor. Không gán trùng hoặc sót vai. Độc lập với vai trò Host/Client.
  - **Phương thức**: Unit Test (Unity EditMode - `RoleAssignmentLogicTests.cs`) & Integration Test.
  - **Kỳ vọng**: `PlayerRoleRegistry` lưu trữ và truy xuất đúng vai trò; không có 2 người cùng nhận vai Infected.
- **TC-06.3 – Spawn Location & Collider Integrity (Khởi tạo vị trí xuất hiện)**
  - **Mục tiêu**: Nhân vật xuất hiện tại tọa độ hợp lệ trong ranh giới map; không kẹt collider vào nhau; không rơi xuyên sàn map; InputAuthority được gán chính xác.
  - **Phương thức**: Integration Test (PlayMode).
  - **Kỳ vọng**: Tọa độ $Y \ge 0.1\text{m}$, khoảng cách giữa các collider nhân vật đạt chuẩn phân tán an toàn (`_sharedSpawnSpreadRadius = 0.8f`).
- **TC-06.4 – Performance Stability (Đo kiểm FPS khung hình)**
  - **Mục tiêu**: Đo FPS trong 60 giây đầu sau khi nạp map trên cấu hình chuẩn SRS (GTX 1050 Ti, RAM 8GB, Full HD).
  - **Phương thức**: Performance Test (Unity Profiler / Standalone Build).
  - **Kỳ vọng**: FPS trung bình $\ge 60\text{ FPS}$, Frame Time $\le 16.6\text{ ms}$, 1% Low $\ge 45\text{ FPS}$ (NFR-01).

---

### NHÓM TC-07: MÁY PHÁT ĐIỆN VÀ TỔNG HỢP VACCINE
- **TC-07.1 – Generator Puzzle Progression (Tiến trình máy phát điện Act 1)**
  - **Mục tiêu**: Giải hoàn tất 3 Stage (Nối ống, Điện áp, Tần số) để đóng mạch điện lưới và kích hoạt chuyển sang Act 2 (Labs).
  - **Phương thức**: System / Functional Test (PlayMode).
  - **Kỳ vọng**: `PowerGridManager` bật nguồn; `NetworkedCurrentAct` chuyển sang `MatchAct.Act2_Labs`.
- **TC-07.2 – Locked Lab Interaction (Khóa tương tác phòng Lab khi chưa có điện)**
  - **Mục tiêu**: Chặn tương tác với Cửa Kho Mật và Trạm điều chế khi máy phát chưa hoạt động.
  - **Phương thức**: Integration Test (PlayMode).
  - **Kỳ vọng**: Prompt hiển thị "Mất nguồn điện lưới"; cửa không mở; không thể kích hoạt giải đố pha chế.
- **TC-07.3 – Liquid Pouring Volume Conservation (Bảo toàn thể tích rót chất lỏng)**
  - **Mục tiêu**: Rót dung dịch giữa các bình không vạch chia (A, B, C) bảo toàn tổng thể tích chất lỏng, không vượt quá dung tích bình đích.
  - **Phương thức**: Unit Test (`VaccineSynthesisPuzzleLogicTests.cs`).
  - **Kỳ vọng**: `VaccineSynthesisPuzzle.Pour` chuyển đúng lượng chất lỏng; chặn rót từ bình rỗng hoặc vào bình đã đầy.
- **TC-07.4 – Water Jug Solver Termination (Giải thuật BFS đong chất lỏng)**
  - **Mục tiêu**: Thuật toán BFS tìm đường đi ngắn nhất với bài toán hợp lệ và từ chối ngay lập tức khi thể tích mục tiêu vượt quá sức chứa.
  - **Phương thức**: Unit Test (`VaccineSynthesisPuzzleLogicTests.cs`).
  - **Kỳ vọng**: `SolveVial` trả về `false` khi `TargetC > CapC`; tìm ra đường đi tối ưu khi bài toán giải được.
- **TC-07.5 – Thermal Bounds Verification (Biên độ nhiệt an toàn lò phản ứng)**
  - **Mục tiêu**: Kiểm tra nhiệt độ khoang ủ nhiệt nằm trong ngưỡng an toàn [0, 80].
  - **Phương thức**: Unit Test (`VaccineSynthesisPuzzleLogicTests.cs`).
  - **Kỳ vọng**: `IsWithinThermalBounds` trả về `true` trong [0, 80] và `false` khi $< 0$ hoặc $> 80$.
- **TC-07.6 – Exact Vaccine Identifier Matching (Xác thực mã định danh Vaccine Gốc)**
  - **Mục tiêu**: Nhận diện chính xác mã định danh `item_vaccine_ultra` (không phân biệt hoa thường); từ chối các item y tế thông thường.
  - **Phương thức**: Unit Test (`VaccineSynthesisPuzzleLogicTests.cs`).
  - **Kỳ vọng**: `IsVaccineItemId("item_vaccine_ultra") == true`; từ chối `item_medkit`, `item_vaccine_fever`.
- **TC-07.7 – Vaccine Creation Uniqueness & Authority (Đơn nhất Mẫu Vaccine Gốc)**
  - **Mục tiêu**: Hoàn tất chuỗi điều chế ủ nhiệt trên Host Authority chỉ tạo ra đúng 1 vật phẩm nhiệm vụ `item_vaccine_ultra`; trạm khóa hoàn thành không cho tạo thêm.
  - **Phương thức**: System / Functional Test (PlayMode).
  - **Kỳ vọng**: `FinishVaccineSynthesisOnAuthority` sinh đúng 1 item; `IsComplete == true`.

---

### NHÓM TC-08: TÚI ĐỒ VÀ NHẶT VẬT PHẨM
- **TC-08.1 – Pickup and Consumption (Nhặt và Sử dụng vật phẩm tiêu hao)**
  - **Mục tiêu**: Nhặt vật phẩm dưới đất vào Inventory; sử dụng từ Hotbar hồi phục chỉ số và giảm trừ số lượng chính xác trên Host Authority.
  - **Phương thức**: Integration Test (PlayMode).
  - **Kỳ vọng**: Item dưới sàn despawn; thêm vào túi x1; dùng xong số lượng về 0.
- **TC-08.2 – Inventory Restrictions (Chặn nhặt khi túi đầy hoặc vai trò Infected)**
  - **Mục tiêu**: Từ chối nhặt đồ khi toàn bộ slot đã đầy hoặc nhân vật mang vai trò Infected.
  - **Phương thức**: Integration Test (PlayMode).
  - **Kỳ vọng**: Prompt hiển thị "Túi đồ đầy"; Infected không hiện prompt; vật phẩm không bị mất.
- **TC-08.3 – Concurrent Pickup Race Condition (Nhặt vật phẩm đồng thời)**
  - **Mục tiêu**: Hai Client cùng bấm nhặt 1 vật phẩm trong cùng một tick mạng.
  - **Phương thức**: System / Integration Test (Multiplayer PlayMode 2 Clients).
  - **Kỳ vọng**: Đúng duy nhất 1 Client nhận được vật phẩm; Host gọi `Runner.Despawn`; Client thứ hai nhận thất bại; không bị nhân đôi item.
- **TC-08.4 – Repeated Interaction & Anti-Spam (Chống spam click dùng đồ)**
  - **Mục tiêu**: Spam click dùng vật phẩm liên tục không gây nhân đôi hiệu ứng hoặc trừ số lượng âm.
  - **Phương thức**: Integration Test (PlayMode).
  - **Kỳ vọng**: Thao tác được debounce; số lượng không bao giờ âm; hiệu ứng chỉ kích hoạt đúng 1 lần.

---

### NHÓM TC-09: KẾT THÚC TRẬN ĐẤU VÀ ĐIỀU KIỆN CHIẾN THẮNG
- **TC-09.1 – Containment Victory (Phe Người sống sót chiến thắng)**
  - **Mục tiêu**: Survivor cầm `item_vaccine_ultra` đứng trong vùng trực thăng Helipad đủ thời gian sơ tán.
  - **Phương thức**: System / E2E Test (PlayMode).
  - **Kỳ vọng**: Host gọi `EndMatch(MatchResult.ContainmentWin, MatchEndReason.VaccineDelivered)`; dừng trận; UI hiển thị chiến thắng cho Survivor.
- **TC-09.2 – Outbreak Victory (Phe Nhiễm bệnh chiến thắng)**
  - **Mục tiêu**: Toàn bộ Survivor bị hạ gục bất tỉnh (`IsIncapacitated`) hoặc chuyển hóa thành Infected.
  - **Phương thức**: Integration Test (PlayMode).
  - **Kỳ vọng**: Host gọi `EndMatch(MatchResult.OutbreakWin, MatchEndReason.AllSurvivorsDown)`.
- **TC-09.3 – Time Expiration & Overtime (Hết giờ trận đấu)**
  - **Mục tiêu**: Đồng hồ trận hết hạn; nếu không ai trong vùng thoát $\to$ Outbreak thắng; nếu đang có người giữ vùng thoát $\to$ kích hoạt Overtime.
  - **Phương thức**: System / Functional Test (PlayMode).
  - **Kỳ vọng**: `TickTimeLimit` xử lý chính xác `IsOvertime` hoặc `MatchEndReason.TimeUp`.
- **TC-09.4 – EndMatch Idempotency (Chỉ xử lý kết thúc 1 lần duy nhất)**
  - **Mục tiêu**: Gọi `EndMatch` nhiều lần không làm thay đổi kết quả lần đầu, không gửi lặp kết quả.
  - **Phương thức**: Unit Test (`MatchFlowLogicTests.cs`).
  - **Kỳ vọng**: Guard clause `if (State == MatchState.Ended) return;` chặn toàn bộ lệnh gọi sau.

---

### NHÓM TC-10: MẤT KẾT NỐI VÀ PHỤC HỒI
- **TC-10.1 – Client Disconnection Cleanup (Client ngắt kết nối an toàn)**
  - **Mục tiêu**: 1 Client ngắt kết nối hoặc crash ứng dụng giữa trận; Host thu hồi authority và dọn sạch GameObject nhân vật; những người chơi còn lại tiếp tục trận bình thường.
  - **Phương thức**: Integration / Recovery Test (PlayMode).
  - **Kỳ vọng**: Callback `OnPlayerLeft` dọn sạch dữ liệu; không báo lỗi NullReferenceException.
- **TC-10.2 – Host Disconnection Shutdown (Host ngắt kết nối)**
  - **Mục tiêu**: Host đóng ứng dụng; toàn bộ Client nhận được thông báo mất kết nối và được đưa về sảnh an toàn, mở lại con trỏ chuột.
  - **Phương thức**: System / Recovery Test (PlayMode).
  - **Kỳ vọng**: Callback `OnShutdown` / `OnDisconnectedFromServer` giải phóng camera, khôi phục `Cursor.lockState = None`, chuyển về Scene sảnh.
- **TC-10.3 – Network Session Cleanup (Dọn sạch Runner khi mở phiên mới)**
  - **Mục tiêu**: Kết thúc phiên chơi và mở phiên chơi mới không để sót tham chiếu Runner cũ hoặc sự kiện đăng ký lặp.
  - **Phương thức**: Integration Test (PlayMode).
  - **Kỳ vọng**: `ClearRunnerReference` hủy sạch runner cũ; phiên mới khởi tạo sạch sẽ.

---

### NHÓM TC-11: QUẢN TRỊ ADMIN VÀ CẤU HÌNH ĐỘNG
- **TC-11.1 – Item Configuration Payload Validation (Validation cấu hình spawn)**
  - **Mục tiêu**: Kiểm tra dữ liệu đầu vào của API tạo/sửa cấu hình spawn vật phẩm; chặn ID rỗng và số lượng âm.
  - **Phương thức**: Unit / Validation Test (`AdminControllerTests.cs`).
  - **Kỳ vọng**: Chặn `ItemId == ""` và `MaxCount < 0`; dữ liệu hợp lệ được chấp nhận.
- **TC-11.2 – Admin Role Authorization Verification (Phân quyền RBAC trên API Items)**
  - **Mục tiêu**: Xác minh các Action tạo, sửa, xóa cấu hình spawn vật phẩm bắt buộc có quyền Admin hoặc Manager.
  - **Phương thức**: Security Attribute Test (`AdminControllerTests.cs`).
  - **Kỳ vọng**: `CreateItem`, `UpdateItem`, `DeleteItem` đều có thuộc tính `[Authorize(Roles = "admin,Admin,manager,Manager")]`.
- **TC-11.3 – Security Defect Regression: Privilege Escalation & Unban Check**
  - **Mục tiêu**: Giám sát lỗi bảo mật thiếu `[Authorize]` trên `DebugSetAdmin` và `ToggleUserBan`.
  - **Phương thức**: Security Regression Test (`AdminControllerTests.cs`).
  - **Kỳ vọng**: Ghi nhận chính xác hiện trạng thiếu bộ lọc quyền để nhóm phát triển khắc phục trước nghiệm thu.
- **TC-11.4 – Dynamic Spawn Config Propagation (Truyền cấu hình spawn sang Game Client)**
  - **Mục tiêu**: API cập nhật cấu hình spawn mới lên database; Game Client gọi `GET /api/admin/spawn-config` nhận đúng giá trị mới mà không cần recompile game.
  - **Phương thức**: Integration Test (API & Unity Client).
  - **Kỳ vọng**: NFR-03 được thỏa mãn 100%.

---

### NHÓM TC-12: WORKFLOW TÍCH HỢP HOÀN CHỈNH (END-TO-END)
- **TC-12.1 – Gameplay E2E Workflow (Vòng lặp Sinh tồn và Sơ tán)**
  - **Mục tiêu**: Xác thực luồng trọn vẹn: Đăng nhập $\to$ Vào sảnh $\to$ Tạo phòng $\to$ Ready $\to$ Nạp Map $\to$ Phân vai $\to$ Hoàn thành máy phát $\to$ Điều chế Vaccine $\to$ Sơ tán Helipad $\to$ Màn hình chiến thắng.
  - **Phương thức**: System / E2E Test (Đa hệ thống: Owner A phụ trách).
  - **Kỳ vọng**: Cả 2 máy hoàn thành kịch bản không bị softlock; hiển thị Win Screen đồng bộ.
- **TC-12.2 – LiveOps E2E Workflow (Quản trị Vận hành và Cấu hình Động)**
  - **Mục tiêu**: Xác thực luồng: Admin đăng nhập Web Dashboard $\to$ Cập nhật thông số spawn $\to$ Lưu Database $\to$ Game Client mở ván mới tự động áp dụng tỷ lệ rơi đồ mới.
  - **Phương thức**: System / E2E Test (Đa hệ thống: Owner B phụ trách).
  - **Kỳ vọng**: Dữ liệu cấu hình truyền tải chính xác xuyên suốt Web $\to$ API $\to$ Unity.

