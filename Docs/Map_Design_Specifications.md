# TÀI LIỆU TOÀN DIỆN THIẾT KẾ BẢN ĐỒ, THÔNG SỐ TỌA ĐỘ, PIXEL & CƠ CHẾ HOẠT ĐỘNG TỪNG PHÒNG (OUTBREAK)
**Mã dự án**: SU26SE490 — Game Multiplayer Bất Đối Xứng 3 Phe (Survivor vs Infected vs DCA)  
**Người thực hiện**: Nguyễn Tiến Đạt (Bộ Task: `MAP-1.1`, `MAP-1.2`, `MAP-1.3`, `MAP-2.1`, `MAP-2.2`, `MAP-2.3`)  
**Tỉ lệ quy đổi Pixel**: `1 mét (m) = 10 pixels (px)` trên bản vẽ 2D / Minimap UI.  
**Đồng bộ 100% với Scene Unity**: `Assets/Scenes/Map1_MedicalFacility.unity` & `Assets/Scenes/Map2_BioResearch.unity`.

---

# 🎨 BẢNG MÃ MÀU CHUẨN UNITY (HDRP PALETTE)

| Thành phần | Mã Màu Hex | Màu Hiển Thị Trong Unity | Ý Nghĩa Nhận Diện |
| :--- | :---: | :--- | :--- |
| **Sàn Địa Hình (Ground)** | `#1A202C` | ⬛ **Xám Đen Carbon** | Mặt sàn phẳng toàn bộ khu vực. |
| **Tường Biên Bao Quanh (Perimeter)** | `#2D3748` | ⬛ **Xám Thép Đậm** | Tường biên 5m chặn rơi khỏi map. |
| **Phòng Chức Năng Loại 1 (Rooms)** | `#DD6B20` / `#ED8936` | 🟧 **Cam Đất / Cam Đậm** | Các phòng điều hành, xét nghiệm, sảnh chính. |
| **Phòng Kỹ Thuật Sinh Hóa (Bio Labs)**| `#D69E2E` | 🟨 **Vàng Ocher Đậm** | Phòng mẫu bệnh phẩm, buồng khử trùng. |
| **Phòng Phụ Trợ / Kiểm Soát (Aux)** | `#A0AEC0` | ⬜ **Xám Bạc Kim Loại** | Trạm biến áp, phòng R-U1. |
| **Hành Lang Nối (Corridors)** | `#3182CE` | 🟦 **Xanh Dương Rực Rỡ** | Lối đi kết nối xuyên suốt các phòng. |
| **Thân Máy Phát Điện (Gen Body)** | `#ECC94B` | 🟨 **Vàng Rực Sáng** | Trụ máy phát điện hình trụ dễ nhìn từ xa. |
| **Đèn Báo Đỉnh Máy (Warning Light)**| `#E53E3E` | 🔴 **Đỏ Cảnh Báo** | Đèn nhấp nháy trên đầu máy phát điện. |
| **Cửa Thoát Hiểm (Exit Gates)** | `#38A169` | 🟩 **Xanh Lá Cây Sáng** | Cổng thoát lớn dẫn ra ngoài. |
| **Cửa Sổ Trèo Kiting (Window Vault)**| `#ECC94B` | 🟨 **Gờ Vàng Kiting** | Bệ cửa sổ thấp 0.8m để nhảy qua. |

---
---

# 🏥 1. BẢN ĐỒ 1: CƠ SỞ Y TẾ CÁCH LY (`Map1_MedicalFacility`)

### 1.1 Thông số tổng thể
* **Kích thước mặt bằng**: `60.0m x 70.0m` $\longleftrightarrow$ **`600px x 700px`** (Diện tích: $4,200\,\text{m}^2$).
* **Tọa độ tâm sàn**: `X = 30.0, Y = 0.0, Z = 35.0`
* **Chiều cao phòng**: `3.5m` (`35px`) | **Chiều cao tường biên**: `5.0m` (`50px`).
* **Số máy phát điện**: 6 máy (Survivor sửa 4/6 máy để kích hoạt 2 Cổng Thoát).
* **Số cổng thoát hiểm**: 2 cổng (`Main Gate` phía Nam và `Side Gate` phía Bắc).

### 1.2 Sơ đồ phác thảo 2D Top-Down Minimap
![Sơ đồ chi tiết Map 1](/C:/Users/Dattien/.gemini/antigravity/brain/28f694bb-3c62-47d4-b9ad-ac3085b9cdf0/map1_detailed_floorplan_exact_1787905698475.jpg)

### 1.3 Bảng thông số tọa độ, kích thước (Mét & Pixel) & màu sắc
| Tên GameObject Unity | Tọa Độ `(X, Y, Z)` (m) | Kích Thước Unity `(D x R x C)` | Kích Thước Pixel `(W x H x D)` | Mã Màu Hex & Màu Sắc | Vị Trí Trên Sơ Đồ |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **`Ground_Floor`** | `(30.0, 0.0, 35.0)` | `60m x 70m x 0.1m` | `600px x 700px x 1px` | `#1A202C` (Xám Đen) | Toàn bộ mặt bằng |
| **`Room_MainHall`** | `(45.0, 0.0, 15.0)` | `14m x 16m x 3.5m` | `140px x 160px x 35px` | `#DD6B20` (Cam Đất) | Chính Giữa - Phía Nam |
| **`Room_LabA`** | `(16.0, 0.0, 40.0)` | `10m x 12m x 3.5m` | `100px x 120px x 35px` | `#ED8936` (Cam Sáng) | Cánh Tây - Giữa |
| **`Room_ServerRoom`** | `(34.0, 0.0, 45.0)` | `10m x 16m x 3.5m` | `100px x 160px x 35px` | `#DD6B20` (Cam Đất) | Khu Trung Tâm - Đông |
| **`Room_MainCellB`** | `(50.0, 0.0, 65.0)` | `14m x 8m x 3.5m` | `140px x 80px x 35px` | `#ED8936` (Cam Sáng) | Phía Nam - Giữa |
| **`Room_MainControl`**| `(50.0, 0.0, 50.0)` | `12m x 10m x 3.5m` | `120px x 100px x 35px` | `#ED8936` (Cam Sáng) | Cánh Đông - Nam |
| **`Room_Storage_North`**| `(18.0, 0.0, 65.0)`| `12m x 8m x 3.5m` | `120px x 80px x 35px` | `#DD6B20` (Cam Đất) | Góc Đông - Bắc |
| **`Room_Lab1`** | `(16.0, 0.0, 54.0)` | `10m x 10m x 3.5m` | `100px x 100px x 35px` | `#DD6B20` (Cam Đất) | Cánh Tây - Nam |
| **`Room_DataCenter`** | `(32.0, 0.0, 26.0)` | `8m x 12m x 3.5m` | `80px x 120px x 35px` | `#ED8936` (Cam Sáng) | Phía Đông |
| **`Room_Armory`** | `(15.0, 0.0, 22.0)` | `8m x 12m x 3.5m` | `80px x 120px x 35px` | `#DD6B20` (Cam Đất) | Góc Đông - Đáy |
| **`Room_MechBay`** | `(30.0, 0.0, 10.0)` | `10m x 8m x 3.5m` | `100px x 80px x 35px` | `#DD6B20` (Cam Đất) | Phía Bắc - Giữa |
| **`Room_Office_1`** | `(55.0, 0.0, 10.0)` | `8m x 8m x 3.5m` | `80px x 80px x 35px` | `#ED8936` (Cam Sáng) | Góc Tây - Bắc |
| **`Room_Office_2`** | `(55.0, 0.0, 20.0)` | `8m x 8m x 3.5m` | `80px x 80px x 35px` | `#ED8936` (Cam Sáng) | Góc Tây - Bắc |
| **`Gate_MainGate_South`**| `(45.0, 2.0, 0.0)` | `3m x 5m x 4.0m` | `30px x 50px x 40px` | `#38A169` (Xanh Lá) | Mép Đáy Nam Bản Đồ |
| **`Gate_SideGate_North`**| `(12.0, 2.0, 70.0)` | `3m x 5m x 4.0m` | `30px x 50px x 40px` | `#38A169` (Xanh Lá) | Mép Đỉnh Bắc Bản Đồ |
| **`Corridor_Central`** | `(25.0, 0.02, 35.0)`| `4m x 50m x 0.04m` | `40px x 500px x 0.4px` | `#3182CE` (Xanh Dương) | Dọc trung tâm bản đồ |

### 1.4 Chi tiết Chức Năng, Cách Hoạt Động & Nhiệm Vụ Từng Phòng (Map 1)
1. **`Room_MainHall` (Sảnh Tiếp Đón Chính)**:
   - **Cách hoạt động & Tác dụng**: Không gian mở kết nối trực tiếp với Cổng Chính Nam (`Main Gate`). Là nơi tập kết đầu trận và là điểm rút lui cuối cùng.
   - **Nhiệm vụ Survivor**: Giữ phím tương tác để sửa **Máy phát điện 1 (GEN 1)** (hoàn thành QTE kiểm tra kỹ năng). Khi cửa mở, đây là đường chạy chính ra Cổng Nam.
   - **Chiến thuật Infected**: Canh gác máy phát điện số 1; phục kích chặn đầu Survivor khi họ dồn về mở Cổng Nam.
   - **Chức năng DCA**: Bật camera an ninh sảnh chính để quét dấu vết di chuyển của cả 2 phe.

2. **`Room_LabA` (Phòng Xét Nghiệm A)**:
   - **Cách hoạt động & Tác dụng**: Phòng nghiên cứu mẫu bệnh có **Cửa sổ trèo Kiting (`Window Vault` bệ cao 0.8m)** mở ra hành lang Bắc.
   - **Nhiệm vụ Survivor**: Sửa **Máy phát điện 2 (GEN 2)**; khi bị Infected rượt đuổi, bấm phím nhảy qua cửa sổ kiting để tạo khoảng cách cắt đuôi.
   - **Chiến thuật Infected**: Dự đoán hướng nhảy qua cửa sổ kiting của Survivor để đi vòng chặn đầu bên ngoài.
   - **Chức năng DCA**: Điều AI Guard tuần tra hành lang phía Tây khép góc đối tượng nghi nhiễm.

3. **`Room_ServerRoom` (Phòng Máy Chủ)**:
   - **Cách hoạt động & Tác dụng**: Trung tâm chứa dàn máy chủ mạng nội bộ. Phòng nhiều góc khuất và âm thanh quạt tản nhiệt lớn.
   - **Nhiệm vụ Survivor**: Sửa **Máy phát điện 3 (GEN 3)**; ẩn nấp sau các tủ server khi nghe tiếng nhịp tim cảnh báo.
   - **Chiến thuật Infected**: Tấn công bất ngờ từ các góc khuất hẹp trong phòng server.
   - **Chức năng DCA**: Truy cập dữ liệu server để phát lệnh phong tỏa khẩn cấp (**Lockdown Protocol**).

4. **`Room_MainCellB` (Khu Cách Ly Lớn)**:
   - **Cách hoạt động & Tác dụng**: Khu buồng bệnh nhân áp lực âm, có giường bệnh và buồng kính cách ly.
   - **Nhiệm vụ Survivor**: Sửa **Máy phát điện 4 (GEN 4)**; giải cứu đồng đội đang bị bất tỉnh (Downed 30s) bằng bộ cấp cứu.
   - **Chiến thuật Infected**: Lây nhiễm Survivor và canh giữ xác đồng đội đang bất tỉnh để biến họ thành Infected mới.
   - **Chức năng DCA**: Điều AI Guard áp giải người nghi nhiễm vào buồng cách ly.

5. **`Room_MainControl` (Phòng Điều Hành Tổng)**:
   - **Cách hoạt động & Tác dụng**: Trung tâm chỉ huy an ninh toàn trạm với hệ thống bảng điện tử báo trạng thái 6 máy phát điện.
   - **Nhiệm vụ Survivor**: Sửa **Máy phát điện 5 (GEN 5)**; quan sát đèn tín hiệu để biết các máy khác đã sửa xong chưa.
   - **Chiến thuật Infected**: Phục kích Survivor đang tập trung sửa máy; chặn lối thoát hiểm phía Đông.
   - **Chức năng DCA**: Bàn điều khiển trung tâm: Ra lệnh điều động AI Guard đi tuần toàn bộ bản đồ.

6. **`Room_Storage_North` (Kho Vật Tư Phía Bắc)**:
   - **Cách hoạt động & Tác dụng**: Kho dự trữ thuốc men và thiết bị y tế nằm sát Cổng Phụ Bắc (`Side Gate`).
   - **Nhiệm vụ Survivor**: Sửa **Máy phát điện 6 (GEN 6)**; chuẩn bị sẵn sàng mở Cổng Phụ nếu Cổng Chính bị Infected bao vây.
   - **Chiến thuật Infected**: Cố thủ khu vực kho Bắc để bít hoàn toàn lối thoát thứ 2 của Survivor.
   - **Chức năng DCA**: Kích hoạt chuông báo động khu vực kho Bắc khi phát hiện có tiếng động bất thường.

7. **`Room_Lab1` (Phòng Mẫu Virus 1)**:
   - **Cách hoạt động & Tác dụng**: Phòng lưu trữ mẫu phẩm virus gốc.
   - **Nhiệm vụ Survivor**: Thu thập tài liệu **Knowledge Archive** (tăng điểm kinh nghiệm dịch tễ) và nhặt Hộp Dụng Cụ Sửa Chữa (Toolbox).
   - **Chiến thuật Infected**: Phục kích khi Survivor đang dừng lại đọc tài liệu hoặc nhặt đồ.
   - **Chức năng DCA**: Theo dõi chuỗi tiếp xúc lây nhiễm (**Contact Tracing**) của đối tượng đã vào phòng này.

8. **`Room_DataCenter` (Trung Tâm Dữ Liệu Dịch Tễ)**:
   - **Cách hoạt động & Tác dụng**: Khu vực đặt máy tính xử lý số liệu y tế công cộng.
   - **Nhiệm vụ Survivor**: Tương tác với **Terminal Educational Quiz** (trả lời đúng 1 câu hỏi y tế công cộng nhận ngay Buff +20% tốc độ sửa máy phát điện trong 60 giây).
   - **Chiến thuật Infected**: Canh chừng người chơi đang đứng yên giải câu hỏi quiz để áp sát tấn công.
   - **Chức năng DCA**: Quan sát màn hình giám sát DCA để định vị vị trí người giải quiz.

9. **`Room_Armory` (Kho Y Cụ / Thiết Bị Cứu Hộ)**:
   - **Cách hoạt động & Tác dụng**: Kho chứa trang thiết bị bảo hộ và vật phẩm khẩn cấp.
   - **Nhiệm vụ Survivor**: Nhặt **Đèn Pin (Flashlight)** để rọi làm choáng Infected trong 2 giây khi bị rượt đuổi; nhặt **Đá Đánh Lạc Hướng (Distraction Rocks)** để ném tạo tiếng động giả.
   - **Chiến thuật Infected**: Tránh nhìn thẳng vào luồng sáng đèn pin của Survivor.
   - **Chức năng DCA**: Sử dụng lệnh khóa cửa kho từ xa (`RPC_GM_ToggleDoor`) để cô lập đối tượng bên trong.

10. **`Room_MechBay` (Gian Kỹ Thuật Cơ Khí)**:
    - **Cách hoạt động & Tác dụng**: Phòng bảo trì động cơ bơm và máy nén khí.
    - **Nhiệm vụ Survivor**: Nhặt phụ tùng bánh răng để tăng tốc độ sửa máy; ẩn nấp sau khối máy nén khí.
    - **Chiến thuật Infected**: Lắng nghe tiếng bước chân xen lẫn tiếng ồn động cơ để tìm Survivor.
    - **Chức năng DCA**: Bật/tắt nguồn điện chiếu sáng khu Nam để hỗ trợ tầm nhìn cho AI Guard.

11. **`Room_Office_1` & `Room_Office_2` (Dãy Phòng Làm Việc)**:
    - **Cách hoạt động & Tác dụng**: Dãy bàn làm việc và tủ đựng hồ sơ y bác sĩ.
    - **Nhiệm vụ Survivor**: Trốn vào tủ Locker hoặc ngồi cúi (Crouch) sau bàn làm việc để cắt đuôi tầm nhìn của Infected.
    - **Chiến thuật Infected**: Sử dụng cơ chế phát hiện tiếng thở / tiếng động (Noise Alert) để kiểm tra tủ Locker.
    - **Chức năng DCA**: Quét camera góc hành lang phía Tây.

12. **`Gate_MainGate_South` (Cổng Thoát Chính)** & **`Gate_SideGate_North` (Cổng Thoát Phụ)**:
    - **Cách hoạt động & Tác dụng**: 2 Cửa sắt lớn kết nối với nguồn điện chính. Cửa bị khóa trong suốt trận đấu và chỉ mở nguồn khi 4 máy phát điện được sửa xong.
    - **Nhiệm vụ Survivor**: Chạy tới bảng điều khiển của 1 trong 2 cổng, giữ nút gạt cần mở cửa (mất 15 giây) để **MỞ CỔNG VÀ THOÁT HIỂM GIÀNH CHIẾN THẮNG**.
    - **Chiến thuật Infected**: Canh gác 2 cổng thoát; áp sát bắt giữ Survivor đang đứng gạt cần mở cửa.
    - **Chức năng DCA**: Ghi nhận tỉ lệ khống chế dịch bệnh (**Containment Rate**) khi trận đấu kết thúc.

---
---

# 🏭 2. BẢN ĐỒ 2: VIỆN NGHIÊN CỨU & TRẠM ĐIỆN (`Map2_BioResearch`)

### 2.1 Thông số tổng thể
* **Kích thước mặt bằng**: `60.0m x 70.0m` $\longleftrightarrow$ **`600px x 700px`**
* **Tọa độ tâm sàn**: `X = 30.0, Y = 0.0, Z = 35.0`
* **Cấu trúc**: 2 Cánh đối xứng (Cánh Tây $X < 30$, Cánh Đông $X > 30$) nối thông nhau bằng **Hành Lang Xuyên Tâm `Central Crossway`**.
* **Số máy phát điện**: 6 máy (3 máy Cánh Tây, 3 máy Cánh Đông).
* **Số cổng thoát hiểm**: 2 cổng (`West Gate` ở Mép Tây và `East Gate` ở Mép Đông).

### 2.2 Sơ đồ phác thảo 2D Top-Down Minimap
![Sơ đồ chi tiết Map 2](/C:/Users/Dattien/.gemini/antigravity/brain/28f694bb-3c62-47d4-b9ad-ac3085b9cdf0/map2_detailed_floorplan_exact_1787905723214.jpg)

### 2.3 Bảng thông số tọa độ, kích thước (Mét & Pixel) & màu sắc
| Tên GameObject Unity | Tọa Độ `(X, Y, Z)` (m) | Kích Thước Unity `(D x R x C)` | Kích Thước Pixel `(W x H x D)` | Mã Màu Hex & Màu Sắc | Vị Trí Trên Sơ Đồ |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **`Ground_Floor`** | `(30.0, 0.0, 35.0)` | `60m x 70m x 0.1m` | `600px x 700px x 1px` | `#1A202C` (Xám Đen) | Toàn bộ viện nghiên cứu |
| **`Room_LabAlpha`** | `(18.0, 0.0, 55.0)` | `12m x 14m x 3.5m` | `120px x 140px x 35px` | `#D69E2E` (Vàng Ocher) | Cánh Tây - Đỉnh Bắc |
| **`Room_Containment`**| `(18.0, 0.0, 38.0)` | `10m x 10m x 3.5m` | `100px x 100px x 35px` | `#ED8936` (Cam Sáng) | Cánh Tây - Giữa |
| **`Room_Decon`** | `(18.0, 0.0, 22.0)` | `10m x 10m x 3.5m` | `100px x 100px x 35px` | `#D69E2E` (Vàng Ocher) | Cánh Tây - Nam |
| **`Room_RU1`** | `(18.0, 0.0, 10.0)` | `10m x 8m x 3.5m` | `100px x 80px x 35px` | `#A0AEC0` (Xám Bạc) | Cánh Tây - Đáy Nam |
| **`Room_Control`** | `(45.0, 0.0, 52.0)` | `12m x 12m x 3.5m` | `120px x 120px x 35px` | `#A0AEC0` (Xám Bạc) | Cánh Đông - Đỉnh Bắc |
| **`Room_Transformer`**| `(45.0, 0.0, 35.0)` | `12m x 12m x 3.5m` | `120px x 120px x 35px` | `#ED8936` (Cam Sáng) | Cánh Đông - Giữa |
| **`Room_Cooling`** | `(45.0, 0.0, 20.0)` | `10m x 8m x 3.5m` | `100px x 80px x 35px` | `#D69E2E` (Vàng Ocher) | Cánh Đông - Nam |
| **`Room_Distribution`**| `(45.0, 0.0, 10.0)` | `10m x 8m x 3.5m` | `100px x 80px x 35px` | `#ED8936` (Cam Sáng) | Cánh Đông - Đáy Nam |
| **`Gate_WestGate`** | `(0.0, 2.0, 35.0)` | `3m x 5m x 4.0m` | `30px x 50px x 40px` | `#38A169` (Xanh Lá) | Mép Trái (Tây) Bản Đồ |
| **`Gate_EastGate`** | `(60.0, 2.0, 35.0)` | `3m x 5m x 4.0m` | `30px x 50px x 40px` | `#38A169` (Xanh Lá) | Mép Phải (Đông) Bản Đồ |
| **`Corridor_MainCrossway`**| `(30.0, 0.02, 35.0)`| `58m x 4m x 0.04m`| `580px x 40px x 0.4px` | `#3182CE` (Xanh Dương) | Trục xuyên tâm nối 2 Cổng |

### 2.4 Chi tiết Chức Năng, Cách Hoạt Động & Nhiệm Vụ Từng Phòng (Map 2)
1. **`Room_LabAlpha` (Phòng Thí Nghiệm Alpha)**:
   - **Cách hoạt động & Tác dụng**: Trung tâm phân tích biến chủng virus nguy hiểm nhất. Có cửa sổ trèo kiting nhìn ra hành lang phía Tây.
   - **Nhiệm vụ Survivor**: Sửa **Máy phát điện 1 (GEN 1)**; thu thập tài liệu mẫu gen virus Knowledge Archive.
   - **Chiến thuật Infected**: Truy đuổi Survivor qua cửa sổ kiting; canh giữ máy phát điện số 1.
   - **Chức năng DCA**: Bật camera quan sát buồng nghiên cứu Alpha để theo dõi dấu hiệu lây nhiễm.

2. **`Room_Containment` (Khu Chứa Mẫu Vật Sinh Học)**:
   - **Cách hoạt động & Tác dụng**: Chứa các bồn nuôi cấy sinh học hình trụ lớn, tạo ra các góc khuất vòng tròn để kiting.
   - **Nhiệm vụ Survivor**: Sửa **Máy phát điện 2 (GEN 2)**; lợi dụng bồn mẫu vật để chạy vòng tròn (Looping) cắt góc Infected.
   - **Chiến thuật Infected**: Rút ngắn góc bo cua bồn mẫu để bắt kịp Survivor.
   - **Chức năng DCA**: Kích hoạt khóa áp suất phòng cách ly tạm thời để giữ chân mục tiêu.

3. **`Room_Decon` (Buồng Tắm Khử Trùng Khẩn Cấp)**:
   - **Cách hoạt động & Tác dụng**: Hệ thống buồng tắm khử khuẩn áp lực âm có gắn vòi xịt hóa chất diệt khuẩn.
   - **Nhiệm vụ Survivor**: Sửa **Máy phát điện 3 (GEN 3)**; khi bị Infected bám đuổi, nhấn nút kích hoạt vòi xịt khử khuẩn để làm chậm tốc độ chạy của Infected trong 4 giây.
   - **Chiến thuật Infected**: Tránh đi qua luồng sương xịt khử khuẩn để không bị dính hiệu ứng làm chậm.
   - **Chức năng DCA**: Kích hoạt giao thức khử trùng diện rộng (**Decontamination Protocol**).

4. **`Room_RU1` (Khu Nghiên Cứu Phụ R-U1)**:
   - **Cách hoạt động & Tác dụng**: Phòng làm việc và phân tích mẫu phụ trợ ở góc Tây Nam.
   - **Nhiệm vụ Survivor**: Tương tác máy tính để trả lời **Educational Quiz** nhận buff tăng tốc sửa máy; nhặt vật phẩm hỗ trợ.
   - **Chiến thuật Infected**: Phục kích khi nghe tiếng động do Survivor tương tác máy tính.
   - **Chức năng DCA**: Kiểm tra nhật ký ra vào phòng để truy vết tiếp xúc F0-F1.

5. **`Room_Control` (Trạm Điều Phối Lưới Điện)**:
   - **Cách hoạt động & Tác dụng**: Trung tâm điều hành cấp điện toàn bộ viện nghiên cứu ở Cánh Đông.
   - **Nhiệm vụ Survivor**: Sửa **Máy phát điện 4 (GEN 4)**; mở rộng tầm nhìn khu vực Cánh Đông.
   - **Chiến thuật Infected**: Phục kích người sửa máy; ngăn không cho Survivor mở rộng mạng lưới điện.
   - **Chức năng DCA**: Sử dụng lệnh ngắt điện tạm thời (`RPC_GM_TogglePower`) để làm tối khu vực Đông, giảm tầm nhìn của cả 2 phe.

6. **`Room_Transformer` (Phòng Máy Biến Áp)**:
   - **Cách hoạt động & Tác dụng**: Dãy máy biến thế công suất cao phát ra tiếng rè điện lớn và có nhiều góc hẹp phức tạp.
   - **Nhiệm vụ Survivor**: Sửa **Máy phát điện 5 (GEN 5)**; di chuyển zíc-zắc qua các khe máy biến áp để kiting.
   - **Chiến thuật Infected**: Tận dụng tiếng rè biến áp để che giấu tiếng bước chân áp sát Survivor.
   - **Chức năng DCA**: Bật đèn pha cao áp chiếu sáng khu vực máy biến áp.

7. **`Room_Cooling` (Trạm Làm Mát Năng Lượng)**:
   - **Cách hoạt động & Tác dụng**: Hệ thống quạt thông gió công nghiệp và bể làm mát máy móc.
   - **Nhiệm vụ Survivor**: Nhặt **Bình Xịt Làm Chậm (Slow Spray)**; tận dụng tiếng quạt gió để ẩn nấp an toàn.
   - **Chiến thuật Infected**: Kiểm tra kỹ các góc sau quạt thông gió.
   - **Chức năng DCA**: Điều AI Guard lập chốt chặn ngay lối ra của trạm làm mát.

8. **`Room_Distribution` (Phòng Phân Phối Tổng)**:
   - **Cách hoạt động & Tác dụng**: Phòng cấp nguồn trực tiếp cho Cổng Thoát Đông (`East Gate`).
   - **Nhiệm vụ Survivor**: Sửa **Máy phát điện 6 (GEN 6)**; chuẩn bị sẵn sàng mở Cổng Đông.
   - **Chiến thuật Infected**: Phòng thủ nghiêm ngặt máy số 6 để chặn hướng thoát hiểm phía Đông.
   - **Chức năng DCA**: Giám sát camera cổng phân phối điện.

9. **`Gate_WestGate` (Cổng Thoát Tây)** & **`Gate_EastGate` (Cổng Thoát Đông)**:
   - **Cách hoạt động & Tác dụng**: 2 Cổng thoát lớn nằm ở 2 đầu đối diện của trục hành lang chính `Central Crossway`.
   - **Nhiệm vụ Survivor**: Khi sửa đủ 4 máy phát điện, chạy về Cổng Tây hoặc Cổng Đông, giữ nút mở cửa 15 giây để **THOÁT HIỂM THÀNH CÔNG**.
   - **Chiến thuật Infected**: Phân chia vị trí kiểm soát cả 2 cổng Tây và Đông; bắt giữ người chơi đang đứng mở cửa.
   - **Chức năng DCA**: Đánh giá kết quả kiểm soát dịch bệnh và số lượng người thoát hiểm thành công.

---

# 🔄 VÒNG LẶP GAMEPLAY TOÀN DIỆN (FULL GAMEPLAY LOOP)

```
[1. BẮT ĐẦU TRẬN ĐẤU]
├── SURVIVOR: Xuất phát tại các phòng góc ──► Đi tìm phòng có Máy Phát Điện (GEN 1-6)
├── INFECTED: Xuất phát tại khu trung tâm ──► Dò theo tiếng động (Noise Alert) đi săn
└── DCA: Mở Tactical Dashboard ─────────────► Bật Camera, điều AI Guard đi tuần tra
       │
       ▼
[2. GIAI ĐOẠN ĐỐI ĐẦU GIỮA TRẬN]
├── SURVIVOR:
│   ├── Sửa Máy Phát Điện (Giữ nút tương tác + Bấm QTE chính xác)
│   ├── Giải Educational Quiz tại Terminal (Nhận Buff +20% tốc độ sửa máy)
│   ├── Kiting qua Cửa sổ Vault / Kích hoạt vòi xịt Decon làm chậm Infected
│   └── Nhặt Vắc-xin / Hộp cứu thương để cứu đồng đội bị Bất Tỉnh (Downed 30s)
├── INFECTED:
│   ├── Tấn công Survivor ──► Gây lây nhiễm ──► Đánh ngã vào trạng thái Bất Tỉnh
│   └── Canh xác 30s để chuyển hóa Survivor thành Infected mới
└── DCA:
    ├── Ban hành Chính sách khẩn cấp: Lockdown phong tỏa / Ngắt điện trạm
    └── Điều phối AI Guard áp giải đối tượng nghi nhiễm vào buồng cách ly
       │
       ▼
[3. GIAI ĐOẠN CUỐI TRẬN (ENDGAME)]
Sửa thành công 4/6 Máy Phát Điện ──► Nguồn điện 2 Cổng Thoát (Main/Side hoặc West/East) ĐƯỢC KÍCH HOẠT
       │
       ├─► SURVIVOR THẮNG: Gạt cần mở cổng 15s và chạy thoát ra ngoài thành công!
       ├─► INFECTED THẮNG: Lây nhiễm toàn bộ Survivor trước khi họ kịp mở cổng thoát!
       └─► DCA: Đạt chỉ số khống chế dịch bệnh (Containment Rate) tối ưu dựa trên số ca lây nhiễm/thoát hiểm.
```
