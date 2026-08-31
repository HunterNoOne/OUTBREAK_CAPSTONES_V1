# BẢN ĐẶC TẢ CHI TIẾT TỪNG PHÒNG & NHIỆM VỤ GAMEPLAY 2 BẢN ĐỒ (OUTBREAK)
**Mã dự án**: SU26SE490 — Game Multiplayer Bất Đối Xứng 3 Phe  
**Người thực hiện**: Nguyễn Tiến Đạt (Task: `MAP-1.1` đến `MAP-2.3`)  
**Đồng bộ 100% với Scene Unity**: `Assets/Scenes/Map1_MedicalFacility.unity` & `Assets/Scenes/Map2_BioResearch.unity`

---

# 🏥 BẢN ĐỒ 1: CƠ SỞ Y TẾ CÁCH LY (Map1_MedicalFacility)
* **Kích thước**: `60m x 70m` | **Số phòng**: 12 phòng | **Số máy phát điện**: 6 máy | **Cửa thoát**: 2 cổng (Nam & Bắc).

### 📋 Bảng Chi Tiết Tác Dụng & Nhiệm Vụ Từng Phòng (Map 1)

| Tên GameObject trong Unity | Tên & Loại Phòng | Tác Dụng Của Phòng | Nhiệm Vụ Survivor | Chiến Thuật Infected | Chức Năng DCA |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **`Room_MainHall`** | **Sảnh Tiếp Đón Chính** (Khu Nam - Gần Main Gate) | Sảnh trung tâm rộng lớn, nơi tập kết đầu tiên khi vào từ cổng chính. | Sửa **Máy phát điện 1 (Gen 1)**; là đường rút lui chính khi mở Cổng Nam. | Phục kích Survivor khi họ cố chạy về phía Cổng Nam. | Bật camera an ninh sảnh chính để phát hiện dấu vết di chuyển. |
| **`Room_LabA`** | **Phòng Xét Nghiệm A** (Cánh Tây - Giữa) | Phòng xét nghiệm mẫu bệnh phẩm, có cửa sổ trèo kiting (`Window Vault`) sang hành lang Bắc. | Sửa **Máy phát điện 2 (Gen 2)**; nhảy cửa sổ kiting khi bị truy đuổi. | Chặn đầu Survivor bên ngoài cửa sổ trèo. | Điều AI Guard tuần tra lối đi phía Tây. |
| **`Room_Lab1`** | **Phòng Mẫu Virus 1** (Cánh Tây - Bắc) | Khu lưu trữ ống nghiệm virus và tài liệu y khoa. | Thu thập tài liệu **Knowledge Archive**; nhặt Bộ Dụng Cụ Sửa Chữa (Toolbox). | Phục kích góc khuất khi Survivor mải nhặt đồ. | Theo dõi chuỗi tiếp xúc lây nhiễm (Contact Tracing). |
| **`Room_ServerRoom`** | **Phòng Máy Chủ** (Khu Trung Tâm) | Phòng điều khiển dữ liệu mạng và hệ thống liên lạc của cơ sở. | Sửa **Máy phát điện 3 (Gen 3)**; ẩn nấp sau các tủ server. | Tấn công bất ngờ vì phòng có góc nhìn hẹp. | Sử dụng dữ liệu server để phát lệnh phong tỏa khẩn cấp (**Lockdown**). |
| **`Room_DataCenter`** | **Trung Tâm Dữ Liệu** (Khu Trung Tâm Nam) | Trung tâm xử lý thông tin y tế công cộng. | Tương tác **Terminal Educational Quiz** (trả lời đúng nhận Buff tốc độ sửa máy). | Canh chừng người chơi đang giải câu hỏi quiz. | Quan sát màn hình giám sát để định vị người chơi. |
| **`Room_Armory`** | **Kho Vật Cụ Y Tế** (Góc Tây-Nam) | Kho chứa trang thiết bị cứu hộ và vật phẩm phòng hộ. | Nhặt **Đèn pin (Flashlight)** và **Đá đánh lạc hướng (Distraction Rocks)**. | Tránh bị Survivor dùng đèn pin chiếu làm choáng. | Khóa cửa kho từ xa (`RPC_GM_ToggleDoor`) nếu nghi có Infected ẩn nấp. |
| **`Room_MainCellB`** | **Khu Cách Ly Lớn** (Góc Đông-Bắc) | Khu buồng bệnh nhân cách ly nghiêm ngặt. | Sửa **Máy phát điện 4 (Gen 4)**; giải cứu đồng đội bị bất tỉnh trong buồng. | Chuyển hóa các Survivor bị bất tỉnh thành Infected. | Điều động AI Guard bắt giữ người nghi nhiễm đưa vào buồng cách ly. |
| **`Room_MainControl`**| **Phòng Điều Hành Tổng** (Cánh Đông - Giữa) | Phòng chỉ huy an ninh toàn trạm y tế. | Sửa **Máy phát điện 5 (Gen 5)**; theo dõi đèn báo trạng thái các máy khác. | Phục kích người sửa máy; chặn lối thoát phía Đông. | Trung tâm chỉ huy: Ra lệnh điều động AI Guard tuần tra toàn map. |
| **`Room_Storage_North`**| **Kho Vật Tư Phía Bắc** (Góc Tây-Bắc) | Kho thuốc và vật tư tiếp tế gần Cửa Phụ. | Sửa **Máy phát điện 6 (Gen 6)**; chuẩn bị thoát qua Cửa Phụ (Side Gate). | Chặn đường thoát của Survivor ra Cửa Phụ. | Kích hoạt chuông báo động khu vực kho Bắc. |
| **`Room_MechBay`** | **Gian Kỹ Thuật Cơ Khí** (Cánh Nam) | Phòng bảo trì máy bơm và máy nén khí. | Nhặt linh kiện phụ tùng sửa máy; ẩn nấp. | Tuần tra quét tiếng động phát ra từ máy móc. | Bật/tắt nguồn điện chiếu sáng khu Nam. |
| **`Room_Office_1` & `Room_Office_2`** | **Phòng Làm Việc 1 & 2** (Cánh Đông - Nam) | Dãy phòng làm việc của y bác sĩ. | Trốn vào góc khuất / tủ locker để cắt đuôi Infected. | Dùng cơ chế Noise Alert để dò tìm Survivor đang nấp. | Quét camera hành lang phía Đông. |
| **`Gate_MainGate_South`**| **Cổng Thoát Chính (Nam)** | Cửa sắt lớn dẫn ra đường chính thoát khỏi cơ sở. | Chạy tới gạt cần mở cửa khi đã sửa xong 4 máy phát điện để **THẮNG TRẬN**. | Cố thủ chặn cửa, không cho Survivor mở cửa thoát. | Đánh giá tỉ lệ ngăn chặn dịch bệnh (Containment Rate) cuối trận. |
| **`Gate_SideGate_North`**| **Cổng Thoát Phụ (Bắc)** | Lối thoát hiểm khẩn cấp phía sau cơ sở. | Lối thoát phụ bí mật nếu Cổng Chính bị Infected canh giữ. | Phân tán lực lượng canh giữ cả 2 cổng. | Quan sát camera cổng phụ. |

---
---

# 🏭 BẢN ĐỒ 2: VIỆN NGHIÊN CỨU & TRẠM ĐIỆN (Map2_BioResearch)
* **Kích thước**: `60m x 70m` | **Cấu trúc**: Đối xứng 2 Cánh (Tây & Đông) thông nhau qua Hành lang xuyên tâm | **Cửa thoát**: Cổng Tây & Cổng Đông.

### 📋 Bảng Chi Tiết Tác Dụng & Nhiệm Vụ Từng Phòng (Map 2)

| Tên GameObject trong Unity | Tên & Loại Phòng | Tác Dụng Của Phòng | Nhiệm Vụ Survivor | Chiến Thuật Infected | Chức Năng DCA |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **`Room_LabAlpha`** | **Phòng Thí Nghiệm Alpha** (Góc Tây-Bắc) | Phòng nghiên cứu biến chủng virus hàng đầu. | Sửa **Máy phát điện 1 (Gen 1)**; nhặt tài liệu Knowledge Archive. | Canh giữ máy phát điện; truy đuổi qua cửa sổ kiting. | Giám sát camera mẫu bệnh phẩm Alpha. |
| **`Room_Containment`**| **Khu Chứa Mẫu Vật** (Cánh Tây - Giữa) | Phòng chứa các bồn nuôi cấy sinh học kín. | Sửa **Máy phát điện 2 (Gen 2)**; lợi dụng bồn mẫu vật làm vật che chắn. | Phục kích bất ngờ khi Survivor vòng qua bồn mẫu. | Bật hệ thống khóa áp suất phòng cách ly. |
| **`Room_Decon`** | **Buồng Tắm Khử Trùng** (Cánh Tây - Nam) | Hệ thống buồng khử khuẩn áp lực âm. | Sửa **Máy phát điện 3 (Gen 3)**; kích hoạt vòi xịt khử khuẩn để làm chậm Infected. | Tránh đi vào luồng xịt khử trùng làm chậm tốc độ chạy. | Ban hành lệnh khử trùng toàn khu vực Tây (`Decontamination Protocol`). |
| **`Room_RU1`** | **Khu Nghiên Cứu Phụ R-U1** (Góc Tây-Nam) | Khu thí nghiệm phụ trợ. | Trả lời **Educational Quiz** tại bàn máy tính; nhặt vật phẩm hỗ trợ. | Dò tìm tiếng động do Survivor tạo ra khi nhặt đồ. | Kiểm tra dấu vết tiếp xúc qua camera giám sát. |
| **`Room_Control`** | **Trạm Điều Phối Lưới Điện** (Góc Đông-Bắc) | Trung tâm đóng/ngắt điện của toàn viện nghiên cứu. | Sửa **Máy phát điện 4 (Gen 4)**; mở rộng tầm nhìn khu Đông. | Phục kích Survivor khi họ sửa trạm điện. | Kích hoạt tính năng ngắt điện khu vực (`RPC_GM_TogglePower`) để gây nhiễu. |
| **`Room_Transformer`**| **Phòng Máy Biến Áp** (Cánh Đông - Giữa) | Dãy máy biến thế công suất lớn. | Sửa **Máy phát điện 5 (Gen 5)**; kiting quanh các khối máy biến thế góc hẹp. | Lợi dụng tiếng ồn máy biến áp để áp sát Survivor. | Bật đèn cao áp thắp sáng khu vực biến áp. |
| **`Room_Cooling`** | **Trạm Làm Mát Năng Lượng** (Cánh Đông - Nam) | Hệ thống quạt thông gió và bể làm mát. | Nhặt **Bình xịt làm chậm (Slow Spray)**; ẩn nấp. | Tận dụng luồng gió để che giấu bước chân. | Điều AI Guard chặn lối ra trạm làm mát. |
| **`Room_Distribution`**| **Phòng Phân Phối Tổng** (Góc Đông-Nam) | Phòng cấp nguồn cho Cửa Thoát Đông. | Sửa **Máy phát điện 6 (Gen 6)**; chuẩn bị mở Cổng Đông. | Bảo vệ máy phát điện số 6 bằng mọi giá. | Theo dõi chỉ số lây lan dịch bệnh tại khu vực Đông. |
| **`Gate_WestGate`** | **Cổng Thoát Tây** (Mép Tây bản đồ) | Lối thoát chính phía Tây sau khi sửa đủ 4 máy phát điện. | Chạy tới tương tác bảng điều khiển để mở cửa và **THOÁT HIỂM**. | Chặn cổng Tây nếu nhận thấy Survivor tập trung ở cánh Tây. | Ghi nhận số lượng Survivor thoát hiểm thành công. |
| **`Gate_EastGate`** | **Cổng Thoát Đông** (Mép Đông bản đồ) | Lối thoát phụ phía Đông nối ra khu cảng xuất hàng. | Lối thoát dự phòng nếu Cổng Tây bị phong tỏa. | Phục kích người mở cổng Đông. | Giám sát camera cổng Đông. |

---

# 🎯 QUY TRÌNH GAMEPLAY TỔNG THỂ TRÊN BẢN ĐỒ (GAMEPLAY LOOP)

```
[BẮT ĐẦU TRẬN ĐẤU]
       │
       ▼
1. Survivor xuất phát tại các góc phòng ──► Đi tìm phòng chứa Máy Phát Điện (Gen 1-6)
2. Infected xuất phát ở trung tâm ────────► Dò theo tiếng động (Noise Alert) để đi săn
3. DCA mở Tactical Dashboard ─────────────► Xem Camera, điều AI Guard đi tuần
       │
       ▼
[GIAI ĐOẠN GIỮA TRẬN]
Survivor sửa máy phát điện ──► Trả lời Educational Quiz ──► Nhặt vắc-xin giải cứu đồng đội
Infected lây nhiễm Survivor ─► Đưa Survivor vào trạng thái Bất Tỉnh 30s ──► Chuyển hóa
DCA ban hành Chính sách khẩn cấp (Lockdown / Ngắt điện) ──► Điều phối AI bắt giữ
       │
       ▼
[GIAI ĐOẠN CUỐI TRẬN (ENDGAME)]
Sửa đủ 4/6 Máy Phát Điện ──► 2 Cổng Thoát (Main Gate & Side Gate / West & East) MỞ KHÓA
       │
       ├─► SURVIVOR THẮNG: Thoát qua 1 trong 2 Cổng Thoát thành công.
       ├─► INFECTED THẮNG: Lây nhiễm toàn bộ Survivor trước khi họ kịp thoát.
       └─► DCA: Đạt tỉ lệ kiểm soát dịch bệnh (Containment Rate) tối ưu.
```
