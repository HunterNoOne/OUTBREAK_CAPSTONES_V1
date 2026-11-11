# Kế Hoạch & Kịch Bản Kiểm Thử: Cooldown Phá Hoại Của Infected (60s)
**Dự án:** OUTBREAK Capstone  
**Đối tượng áp dụng:** Toàn bộ máy móc & thiết bị mà quái vật Infected có thể phá hoại  
**Giá trị Cooldown chuẩn:** **60 Giây**  

---

## 1. Mục Tiêu Kiểm Thử
Đảm bảo quái vật Infected không thể phá hoại liên tục một máy móc / thiết bị sau khi Survivor hoặc DCA đã khắc phục hoặc sửa chữa thành công.  
Mọi hành động phá hoại của Infected phải tuân thủ đúng chu kỳ Cooldown 60s trên cả Host và Client thông qua đồng bộ Fusion Network.

---

## 2. Danh Sách Đối Tượng Áp Dụng

| STT | Thiết bị / Mục tiêu | Cơ chế phá hoại của Infected | Script quản lý |
|:---:|:---|:---|:---|
| 1 | **Máy phát điện than chính** | Giữ phím `[E]` đập phá trong 2.7s (+15 EXP, cắt điện toàn map) | `FuelGeneratorInteractable.cs` |
| 2 | **Máy biến áp 1 (Xoay 3 vòng)** | Nhấn phím `[Q]` gây quá áp & rò rỉ sinh học (+15 EXP) | `GeneratorPuzzleInteractable.cs` |
| 3 | **Máy biến áp 2 / Điều hòa phụ** | Nhấn phím `[Q]` làm rò rỉ & mất cân bằng mạch điện (+15 EXP) | `SecondaryRegulatorCircuitInteractable.cs` |
| 4 | **Hộp điện E-Box (Wire Task)** | Giữ phím `[E]` đập đứt dây điện (+15 EXP) | `TaskManager.Sabotage.cs` & `EBoxInteraction.cs` |
| 5 | **Camera giám sát** | Nhấn phím `[Q]` chọi chất nhờn làm mù camera | `TaskManager.CameraSlime.cs` & `CameraRepairInteraction.cs` |

---

## 3. Chi Tiết Kịch Bản Kiểm Thử (Test Cases)

### TC-01: Kiểm tra Cooldown 60s trên Máy Phát Điện Than Chính
* **Mã Test:** `TC_SABOTAGE_CD_01`
* **Mục tiêu:** Kiểm tra máy phát than không bị đập phá liên tục sau khi sửa xong.
* **Các bước thực hiện:**
  1. Cho máy phát hoạt động bình thường (đã nạp than).
  2. Đăng nhập Role Infected, tiếp cận máy phát điện và giữ phím `[E]` đập phá thành công (máy hỏng, chuông báo kêu).
  3. Đăng nhập Role Survivor, tiếp cận máy đang hỏng và giữ phím `[P]` trong 10s để hoàn tất sửa chữa, sau đó nạp lại than để máy phát điện.
  4. Infected tiếp cận ngay lập tức máy phát điện.
* **Kết quả mong đợi:**
  * Prompt tương tác của Infected hiển thị: `⏳ Máy đang bảo hộ (đợi ...s)`.
  * Bộ đếm thời gian đếm ngược chính xác từ 60s về 0s.
  * Infected giữ `[E]` không có tác dụng, thanh tiến trình không chạy.
  * Sau khi hết 60s, prompt chuyển lại thành `Giữ [E] Phá hoại máy cấp điện (+15 EXP)`.

---

### TC-02: Kiểm tra Cooldown 60s trên Máy Biến Áp 1 (Generator Puzzle)
* **Mã Test:** `TC_SABOTAGE_CD_02`
* **Mục tiêu:** Kiểm tra máy biến áp 1 (xoay 3 vòng) không thể bị kích hoạt phím `[Q]` làm rò rỉ liên tục.
* **Các bước thực hiện:**
  1. Survivor giải xong 3 vòng căn chỉnh máy biến áp (máy đạt 100% hoạt động).
  2. Infected đến gần nhấn phím `[Q]` để làm rò rỉ sinh học (cảnh báo Toast đỏ, còi rú).
  3. Survivor đến gần giữ `[E]` 8 giây để vá rò rỉ, sau đó giải xong 3 vòng puzzle reset để khôi phục máy.
  4. Infected tiếp cận ngay khi máy vừa hoàn thành 3 vòng.
* **Kết quả mong đợi:**
  * Prompt hiển thị: `⏳ [Tên máy] đang bảo hộ (đợi ...s)`.
  * Infected nhấn phím `[Q]` hoàn toàn không kích hoạt rò rỉ, không gửi RPC `RPC_SabotageBioLeak`.
  * Hết 60s, prompt mở lại `Bấm [Q] Làm Rò Rỉ [Tên máy] (+15 EXP)`.

---

### TC-03: Kiểm tra Cooldown 60s trên Máy Biến Áp 2 / Điều Hòa Phụ (Secondary Regulator)
* **Mã Test:** `TC_SABOTAGE_CD_03`
* **Mục tiêu:** Kiểm tra máy điều hòa phụ mạch điện không thể bị phá hoại liên tục bằng `[Q]`.
* **Các bước thực hiện:**
  1. Survivor xoay nối thành công bảng mạch điện 100% (cấp điện Phòng Kỹ Thuật).
  2. Infected nhấn phím `[Q]` gây quá áp & rò rỉ sinh học.
  3. Survivor giữ `[E]` trong 8 giây vá rò rỉ và xoay hoàn thành lại các vòng mạch điện.
  4. Infected tiến lại gần ngay khi mạch vừa đóng điện.
* **Kết quả mong đợi:**
  * Kích hoạt `NetworkedSabotageCooldown` 60 giây.
  * Phím `[Q]` của Infected bị khóa, hiển thị đếm ngược thời gian bảo hộ còn lại.
  * Khi hết 60 giây, Infected mới có thể thực hiện lại hành động làm rò rỉ.

---

### TC-04: Kiểm tra Cooldown 60s trên Hộp Điện E-Box
* **Mã Test:** `TC_SABOTAGE_CD_04`
* **Mục tiêu:** Đảm bảo E-Box Cut Cooldown đạt chuẩn 60s (nâng cấp từ 45s cũ).
* **Các bước thực hiện:**
  1. Survivor nối dây hoàn tất cho một hộp điện E-Box.
  2. Infected tiếp cận đập đứt dây (Infected Sabotage).
  3. Survivor lập tức nối lại dây điện thành công.
  4. Infected thử đập tiếp cùng chiếc E-Box đó.
* **Kết quả mong đợi:**
  * E-Box đó từ chối cho phép đập tiếp cho đến khi trôi qua đủ 60 giây kể từ nhát đứt dây trước đó.

---

### TC-05: Kiểm tra Cooldown 60s Ném Chất Nhờn Vào Camera
* **Mã Test:** `TC_SABOTAGE_CD_05`
* **Mục tiêu:** Đảm bảo Cooldown chất nhờn camera đạt chuẩn 60s (nâng cấp từ 35s cũ).
* **Các bước thực hiện:**
  1. Infected ngắm vào 1 camera bất kỳ trong map và bấm `[Q]` chọi chất nhờn.
  2. Quan sát HUD kỹ năng và Marker camera.
  3. Infected ngắm sang camera khác và thử bấm `[Q]`.
* **Kết quả mong đợi:**
  * HUD kỹ năng hiển thị hồi chiêu bắt đầu từ 60s.
  * Không thể ném tiếp chất nhờn vào camera khác khi cooldown chưa về 0s.

---

### TC-06: Kiểm tra Đồng Bộ Mạng & Chống Gian Lận (Host - Client)
* **Mã Test:** `TC_SABOTAGE_CD_06`
* **Mục tiêu:** Xác minh tính đồng bộ của Cooldown qua mạng Fusion.
* **Các bước thực hiện:**
  1. Máy A là Host (Survivor), Máy B là Client (Infected).
  2. Host hoàn thành sửa máy phát điện hoặc biến áp.
  3. Kiểm tra hiển thị và kiểm tra logic trên Client Infected.
  4. Thử cố tình dùng code/cheat gửi RPC phá hoại từ Client khi đang trong thời gian Cooldown.
* **Kết quả mong đợi:**
  * Client hiển thị đếm ngược đồng bộ với Host qua `TickTimer`.
  * Host kiểm tra `SabotageCooldownRemaining > 0f` tại StateAuthority và hủy bỏ mọi RPC phá hoại không hợp lệ.
