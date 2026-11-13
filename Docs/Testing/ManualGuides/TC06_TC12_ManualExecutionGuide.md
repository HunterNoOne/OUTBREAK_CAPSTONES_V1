# OUTBREAK – HƯỚNG DẪN THỰC THI KIỂM THỬ THỦ CÔNG (MANUAL EXECUTION GUIDE TC-06 ĐẾN TC-12)

Tài liệu này dành cho **Nhóm kiểm thử 2 thành viên (Owner A và Owner B)** để tiến hành kiểm chứng các kịch bản Multiplayer, Gameplay và E2E trong Unity Editor và môi trường thực tế.

---

## 1. MÔI TRƯỜNG VÀ THIẾT BỊ CẦN CHUẨN BỊ
- **Thiết bị**: Ít nhất 2 máy tính kết nối cùng mạng LAN hoặc cùng một cụm Photon Cloud Relay (Region Asia).
- **Phần mềm**: Unity Editor 6000.3.22f1, Visual Studio 2022 / Rider, Google Chrome (chạy Admin Web).
- **Backend**: Outbreak.Api đang chạy tại `http://localhost:5126`.
- **Database**: Firebase Authentication và Firestore project `outbreak-e4215`.

---

## 2. KỊCH BẢN THỰC HIỆN CHI TIẾT

### KỊCH BẢN 1: TC-06.1 & TC-06.3 – CHUYỂN MAP VÀ KIỂM TRA SPAWN
- **Người thực hiện**: Owner A (Máy 1: Host) và Owner B (Máy 2: Client).
- **Các bước**:
  1. Máy 1 mở Scene `Trieu_Lobby_V2`, nhấn "TẠO PHÒNG". Lấy Room Code (ví dụ: `ROOM01`).
  2. Máy 2 mở Scene `Trieu_Lobby_V2`, nhập `ROOM01` và bấm "VÀO PHÒNG".
  3. Cả 2 máy kiểm tra hiển thị danh sách người chơi trên Roster.
  4. Máy 2 nhấn "SẴN SÀNG" -> Máy 1 thấy icon Ready chuyển xanh.
  5. Máy 1 nhấn "BẮT ĐẦU".
- **Kiểm tra**:
  - Cả 2 máy chuyển sang Scene `Map_bio_1_V3` đồng bộ.
  - Kiểm tra vị trí spawn: Người chơi không bị kẹt dính model vào nhau; nhân vật không rơi xuyên sàn map.

---

### KỊCH BẢN 2: TC-07.1 & TC-07.2 – GIẢI PUZZLE MÁY PHÁT ĐIỆN VÀ CHUYỂN ACT 2
- **Người thực hiện**: Owner A.
- **Các bước**:
  1. Khi vừa vào map (Act 1), chạy thẳng tới phòng Lab -> Nhấn [E] vào cửa và trạm hóa chất.
  2. *Xác nhận*: Cửa không mở, prompt hiển thị "Mất nguồn điện lưới" (TC-07.2).
  3. Di chuyển tới Máy phát điện chính. Nhấn [E] mở giao diện giải đố.
  4. Thực hiện lần lượt: Nối đúng đường ống (Stage 1) $\to$ Gạt đúng công tắc điện áp (Stage 2) $\to$ Đồng pha tần số sóng (Stage 3).
- **Kiểm tra**:
  - Đèn chiếu sáng bật sáng; cửa tự động phòng Lab có điện.
  - HUD nhiệm vụ cập nhật chuyển sang Act 2: Labs (TC-07.1).

---

### KỊCH BẢN 3: TC-08.3 – NHẶT ĐỒ ĐỒNG THỜI (ANTI-DUPLICATION)
- **Người thực hiện**: Owner A và Owner B.
- **Các bước**:
  1. Tìm một vật phẩm trên sàn (ví dụ: `item_vaccine_ultra` hoặc `battery`).
  2. Cả 2 người chơi cùng tiếp cận vật phẩm trong cự ly <= 3m.
  3. Đếm nhịp "3 - 2 - 1" và cùng bấm phím [E] tại cùng một thời điểm.
- **Kiểm tra**:
  - Đúng duy nhất 1 người chơi có vật phẩm xuất hiện trong túi đồ.
  - Vật phẩm dưới sàn biến mất hoàn toàn trên cả 2 máy.
  - Không có trường hợp cả 2 cùng nhặt được 2 vật phẩm (chống bug duplicate item).

---

### KỊCH BẢN 4: TC-09.1 & TC-09.3 – SƠ TÁN HELIPAD VÀ KẾT THÚC TRẬN ĐẤU
- **Người thực hiện**: Owner A và Owner B.
- **Các bước**:
  1. Hoàn tất điều chế Vaccine Gốc `item_vaccine_ultra`.
  2. Mang Vaccine di chuyển ra bãi đáp trực thăng Helipad (Cổng Tây hoặc Cổng Đông).
  3. Người mang vaccine bước vào bên trong vòng tròn sơ tán.
  4. Giữ vị trí trong khi thanh tiến trình sơ tán đếm đủ thời gian.
- **Kiểm tra**:
  - Âm thanh trực thăng cất cánh; trận đấu dừng lại.
  - Màn hình Win Screen hiển thị kết quả phe Con người (ContainmentWin) chiến thắng trên tất cả các máy.

---

### KỊCH BẢN 5: TC-10.1 & TC-10.2 – MẤT KẾT NỐI VÀ HỦY PHÒNG
- **Người thực hiện**: Owner A và Owner B.
- **Các bước**:
  1. *Test Client Disconnect (TC-10.1)*: Đang trong trận, Máy 2 bấm Alt + F4.
     - *Xác nhận*: Máy 1 (Host) nhận thông báo Player Left; nhân vật của Máy 2 biến mất; Máy 1 chơi tiếp bình thường không bị đứng hình.
  2. *Test Host Disconnect (TC-10.2)*: Trong một trận khác, Máy 1 (Host) tắt ứng dụng.
     - *Xác nhận*: Máy 2 nhận thông báo mất kết nối từ máy chủ; con trỏ chuột được mở lại; tự động chuyển về sảnh `Trieu_Lobby_V2`.

---

### KỊCH BẢN 6: TC-12.2 – LIVEOPS E2E (ĐỔI CẤU HÌNH SPAWN VẬT PHẨM)
- **Người thực hiện**: Owner B.
- **Các bước**:
  1. Mở trình duyệt truy cập Admin Web Dashboard tại `http://localhost:5173`.
  2. Đăng nhập tài khoản Admin. Vào trang "Vật Phẩm & Spawn".
  3. Chọn vật phẩm `Item_ElectricPistol`, sửa `maxCount = 3`, `spawnRate = 0.5`. Bấm "Lưu".
  4. Mở Unity Client, tạo một ván chơi mới tại `Map_bio_1_V3`.
- **Kiểm tra**:
  - Console Unity hiển thị log `SpawnConfigFetcher` nạp thành công cấu hình spawn mới từ API.
  - Số lượng súng điện xuất hiện trong map tuân thủ giới hạn tối đa mới mà không cần biên dịch lại game.

