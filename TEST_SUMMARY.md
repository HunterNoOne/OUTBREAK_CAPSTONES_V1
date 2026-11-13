# TEST SUMMARY – OUTBREAK

Báo cáo tóm tắt kết quả kiểm thử chính thức của dự án **OUTBREAK** phục vụ Report 5 (Software Test Documentation) và chuẩn bị bảo vệ Review 2 / Defense 1.1 (Capstone Project).

---

## 1. Test Overview

| Metric | Result |
|---|---|
| **Total Test Cases (Commitment)** | **34** (TC-01 đến TC-05: Cooldown, TC-06 đến TC-12: Core, 2 Regression) |
| **Passed** | **15** |
| **Failed** | **1** (DEF-05: Lỗ hổng bảo mật thiếu `[Authorize]` trên API Quản trị) |
| **Partial** | **2** (TC-06.3, TC-08.1: Đạt logic offline, chờ full multi-instance) |
| **Blocked** | **13** (Giới hạn môi trường đa socket mạng hoặc lỗi DEF-01 trong PlayMode) |
| **Not Run** | **4** (TC-06.4, TC-11.4, TC-12.1, TC-12.2: Yêu cầu phần cứng/LiveOps thủ công) |
| **Pass Rate** | **44.1%** (15 / 34) |

> **Thống kê tự động theo bộ thực thi:**
> - **Backend .NET 8 xUnit (`Outbreak.Api.Tests`):** 18/18 test methods Passed (bao gồm 2 tests bắt defect DEF-05).
> - **Unity Runtime Test Harness (`OUTBREAK.QA.Harness`):** 12 kịch bản (7 Passed, 2 Partial, 3 Blocked).
> - **Unity NUnit EditMode:** Đã được loại bỏ và chuyển giao toàn bộ độ phủ sang Runtime Harness.

---

## 2. Test Case Summary

| ID | Test Name | Test Type | Description | Status |
|---|---|---|---|---|
| **TC-01** | Cooldown Máy Phát Điện Than | Functional / Network | Kiểm tra bộ đếm 60s bảo hộ máy phát than sau khi sửa chữa | **Passed** |
| **TC-02** | Cooldown Máy Biến Áp 1 | Functional / Network | Kiểm tra bộ đếm 60s trên máy biến áp (xoay 3 vòng) chống phá hoại liên tục | **Passed** |
| **TC-03** | Cooldown Máy Biến Áp 2 | Functional / Network | Kiểm tra bộ đếm 60s trên mạch điều hòa phụ chống rò rỉ liên tục | **Passed** |
| **TC-04** | Cooldown Hộp Điện E-Box | Functional / Network | Kiểm tra bộ đếm 60s trên hộp điện Wire Task chống phá hoại liên tục | **Passed** |
| **TC-05** | Cooldown Làm Mù Camera | Functional / Network | Kiểm tra bộ đếm 60s ném chất nhờn vào camera an ninh | **Passed** |
| **TC-06.1** | Đồng bộ nạp cảnh mạng | Integration / Network | Host chuyển Scene `Map_bio_1_V3`, mọi Client tải xong và kết nối phiên | **Blocked** |
| **TC-06.2** | Quy tắc phân chia vai trò | Unit / Integration | Phân vai ngẫu nhiên chuẩn 4-6 người (1 DCA, 1 Infected, còn lại Survivor) | **Passed** |
| **TC-06.3** | Khởi tạo vị trí xuất hiện (Spawn) | Integration / Physics | Người chơi spawn hợp lệ, giãn cách bán kính 0.8m, không kẹt dính | **Partial** |
| **TC-06.4** | Đo kiểm FPS khung hình | Performance | Tốc độ khung hình $\ge 60\text{ FPS}$ trên GPU mục tiêu GTX 1050 Ti | **Not Run** |
| **TC-07.1** | Tiến trình máy phát điện Act 1 | System / Functional | Hoàn tất tuần tự Routing $\to$ Voltage $\to$ Frequency $\to$ Mở cửa phòng Lab | **Passed** |
| **TC-07.2** | Khóa tương tác phòng Lab | Integration / State | Chặn tương tác pha chế và cửa mật khi máy phát chưa có điện | **Blocked** |
| **TC-07.3** | Bảo toàn thể tích rót chất lỏng | Unit / Algorithm | Rót dung dịch qua lại giữa các bình bảo toàn tổng thể tích chất lỏng | **Passed** |
| **TC-07.4** | Giải thuật BFS đong chất lỏng | Unit / Algorithm | BFS tìm chuỗi bước rót tối ưu đạt 2L, từ chối mục tiêu không giải được | **Passed** |
| **TC-07.5** | Biên nhiệt độ an toàn lò phản ứng | Unit / Algorithm | Giới hạn nhiệt độ 3 khoang ủ trong ngưỡng an toàn $[0, 80]^\circ\text{C}$ | **Passed** |
| **TC-07.6** | Xác thực mã định danh Vaccine Gốc | Unit / Functional | Nhận diện chính xác `item_vaccine_ultra` không phân biệt hoa thường | **Passed** |
| **TC-07.7** | Đơn nhất Mẫu Vaccine Gốc | System / Authority | Chỉ sinh đúng 1 mẫu Vaccine duy nhất trên Host StateAuthority | **Blocked** |
| **TC-08.1** | Nhặt và Dùng vật phẩm tiêu hao | Integration / Inventory | Nhặt đồ vào Hotbar/Balo; dùng trừ số lượng và hồi máu chính xác | **Partial** |
| **TC-08.2** | Giới hạn nhặt (Túi đầy / Infected) | Integration / Guard | Thông báo túi đầy; chặn Infected nhặt vật phẩm của Survivor | **Blocked** |
| **TC-08.3** | Nhặt vật phẩm đồng thời | System / Network | Hai Client cùng nhặt 1 vật phẩm: chỉ 1 người nhận, despawn ngay | **Blocked** |
| **TC-08.4** | Chống spam click dùng vật phẩm | Integration / Debounce | Spam phím dùng không gây trừ trùng lặp hoặc bug double use | **Blocked** |
| **TC-09.1** | ContainmentWin (Survivor thắng) | System / E2E | Survivor giao Vaccine tại trực thăng Helipad thành công | **Blocked** |
| **TC-09.2** | OutbreakWin (Infected thắng) | Integration / State | Toàn bộ Survivor bị hạ gục hoặc hết giờ trận đấu | **Blocked** |
| **TC-09.3** | Hết giờ trận đấu & Overtime | System / Timing | Hết giờ kích hoạt OutbreakWin; nếu đang giữ vùng thoát kích hoạt Overtime | **Blocked** |
| **TC-09.4** | EndMatch Idempotency | Unit / State | Gọi `EndMatch()` nhiều lần chỉ xử lý lần đầu, bảo vệ kết quả trận đấu | **Passed** |
| **TC-10.1** | Client ngắt kết nối an toàn | Integration / Network | Host phát hiện `OnPlayerLeft`, despawn nhân vật an toàn, phòng không crash | **Blocked** |
| **TC-10.2** | Host ngắt kết nối hủy phòng | System / Network | Client nhận `OnShutdown`, thông báo và trở về màn hình Login an toàn | **Blocked** |
| **TC-10.3** | Dọn sạch NetworkRunner | Integration / Clean | Giải phóng tài nguyên và runner cũ khi mở phiên chơi mới | **Blocked** |
| **TC-11.1** | Validation cấu hình tạo vật phẩm | Unit / Validation | Kiểm tra ràng buộc bắt buộc `ItemId`, `MaxCount > 0` trên API Quản trị | **Passed** |
| **TC-11.2** | Phân quyền RBAC trên API Items | Security / API | Endpoint quản trị vật phẩm chỉ cho phép role Admin/Manager truy cập | **Passed** |
| **TC-11.3** | Giám sát lỗ hổng Phân quyền/Ban | Security / API | Xác thực phân quyền trên endpoint khóa tài khoản và gán quyền quản trị | **Failed** |
| **TC-11.4** | Đồng bộ cấu hình spawn sang Client | Integration / LiveOps | Sửa cấu hình trên API/DB, Client lấy về và áp dụng spawn mới | **Not Run** |
| **TC-12.1** | Gameplay E2E Workflow (WF-01) | System / E2E | Chuỗi hoàn chỉnh: Login $\to$ Lobby $\to$ Map $\to$ Máy phát $\to$ Vaccine $\to$ Helipad | **Not Run** |
| **TC-12.2** | LiveOps E2E Workflow (WF-02) | System / E2E | Chuỗi hoàn chỉnh: Web Admin $\to$ Firestore $\to$ API $\to$ Game Client | **Not Run** |
| **REG-01** | Raycast Vết chân Vật lý | Regression / Physics | Chiếu raycast mặt phẳng, bậc thang, dốc 25 độ; từ chối khi nhảy trên không | **Passed** |
| **REG-02** | Thể lực Quái vật & Hồi quy tốc độ | Regression / Gameplay | Tiêu hao thể lực 20/s khi chạy, đứng yên không tụt, kích hoạt cờ Exhausted | **Passed** |

---

## 3. Failed Tests

| Test ID | Nguyên nhân lỗi | File / Script liên quan | Hướng khắc phục ngắn gọn |
|---|---|---|---|
| **TC-11.3** (DEF-05) | **Lỗ hổng bảo mật cấp cao (Missing Authorization):** Hai endpoint `PUT /api/admin/users/{uid}/ban` và `POST /api/admin/debug-set-admin` thiếu thuộc tính `[Authorize(Roles = "Admin")]`, cho phép client chưa xác thực có thể tự phong Admin hoặc ban bất kỳ tài khoản nào. | `Outbreak.Api/Controllers/AdminController.cs` (Dòng 58, 85) | Thêm thuộc tính `[Authorize(Roles = "admin,Admin")]` vào 2 action và xóa bỏ/đóng endpoint `debug-set-admin` trên production build. |

---

## 4. Recommendations

1. **Khắc phục ngay lỗ hổng bảo mật DEF-05 trên API Quản trị:** Thêm `[Authorize(Roles = "Admin")]` vào endpoint Ban và Debug trong `AdminController.cs` để bảo vệ hệ thống trước đợt kiểm thử xâm nhập (Penetration Test) của Hội đồng.
2. **Khắc phục lỗi Input System trong PlayMode (DEF-01):** Thay thế các lệnh gọi cũ `Input.GetKeyDown` trong `GameCheatTool.cs` bằng `Keyboard.current` để mở khóa toàn bộ các test PlayMode tương tác (`TC-07.2`, `TC-07.7`, `TC-08.2`, `TC-08.4`, `TC-09.2`, `TC-10.3`).
3. **Thực hiện nghiệm thu thủ công WF-01 trên 2 máy tính vật lý:** Sử dụng tài liệu [`TC06_TC12_ManualExecutionGuide.md`](file:///c:/Users/TRIEU/OneDrive/Desktop/Marterial%20Game/OUTBREAK_CAPSTONES_V1/Docs/Testing/ManualGuides/TC06_TC12_ManualExecutionGuide.md) để kiểm tra các kịch bản mạng đa client (`TC-06.1`, `TC-08.3`, `TC-10.1`, `TC-10.2`, `TC-12.1`) do Photon Fusion Relay không hỗ trợ 2 socket đồng thời trên 1 máy qua CLI.
4. **Nạp Firebase Service Account cho môi trường Staging (TC-11.4 & TC-12.2):** Cấu hình secret key trong file `firebase-service-account.json` để nghiệm thu luồng đồng bộ cấu hình vật phẩm tự động từ Web Admin về Game Client.
5. **Tiến hành đo kiểm FPS bằng Unity Profiler (TC-06.4):** Chạy Standalone Player trên thiết bị có cấu hình tối thiểu chuẩn SRS (GPU GTX 1050 Ti, RAM 8GB) để ghi nhận chỉ số khung hình $\ge 60\text{ FPS}$ cho NFR-01.

