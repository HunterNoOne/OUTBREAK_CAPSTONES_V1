# BỘ NGUYÊN TẮC BẤT BIẾN CHO LEVEL DESIGN (OUTBREAK)
> **Tài liệu chuẩn hóa kiến trúc bản đồ dành riêng cho Developer Nguyễn Tiến Đạt**  
> **Áp dụng cho mọi lần tạo mới, chỉnh sửa, scale hoặc tích hợp bản đồ trong dự án OUTBREAK.**

---

## 🎯 MỤC TIÊU CỐT LÕI
Loại bỏ hoàn toàn các lỗi:
1. Bản đồ bị chia ô hộp vuông rời rạc ("như bàn cờ máy móc").
2. Lối đi, hành lang bị lệch hoặc đâm xuyên qua sàn/tường của phòng khác.
3. Phòng ốc trôi nổi giữa khoảng trống đen không có đường nối tiếp giáp.
4. Tên bản đồ một đằng, công năng kiến trúc bên trong một nẻo.

---

## 🏛️ 5 NGUYÊN TẮC BẤT BIẾN (THE 5 IMMUTABLE LAWS)

### 1. NGUYÊN TẮC CÔNG NĂNG THỰC TẾ (Real-World Functional Coherence)
- **Tên map phải định hình toàn bộ luồng kiến trúc**:
  - **`Map 1: Medical Facility` (Bệnh Viện Cách Ly Y Tế)**: Phải là một **Khối nhà bệnh viện liên hoàn khép kín** (Sảnh tiếp đón $\rightarrow$ Hành lang nội bộ y tế $\rightarrow$ Phòng Cấp cứu, Đại phẫu thuật, Hồi sức ICU, Buồng áp lực âm) kết hợp với **Khuôn viên ngoài trời** (Bãi xe cấp cứu đâm va, trạm khử trùng, căn nhà kiting shack độc lập).
  - **`Map 2: Bio-Research` (Viện Nghiên Cứu Lõi Sinh Học & Năng Lượng)**: Phải tuân theo **Quy chuẩn an toàn sinh học cấp cao (BSL-4)**: Khu Sạch tiếp đón $\rightarrow$ **Buồng Đệm Khử Trùng Áp Suất Kép (Airlock)** $\rightarrow$ **Vùng Lõi Nguy Hiểm Chứa Mẫu Virus (Hot Zone)** $\rightarrow$ Khu Kỹ Thuật Lò Phản Ứng & Tháp Làm Mát. Nhân vật không thể bước vào buồng virus mà không đi qua buồng khử trùng!

### 2. NGUYÊN TẮC TIẾP GIÁP KHÔNG KHE HỞ (Zero-Gap Math Grid Snapping)
- **Sai số tiếp giáp = $0.0\text{m}$**:
  - Tọa độ mép ngoài của ngưỡng cửa (Doorway Threshold) phải **trùng khớp hoàn toàn** với mép bắt đầu của hành lang nối tiếp.
  - Người chơi bước qua cửa là đặt chân ngay lên sàn hành lang, **tuyệt đối không có khe hở màu đen** khiến nhân vật bị hụt chân.
  - Không bao giờ để sàn hành lang đâm xuyên vào bên trong lòng sàn của phòng khác.

### 3. NGUYÊN TẮC 2 LỐI THOÁT CHO MỌI PHÒNG (Double-Exit Safety Rule)
- Trong game kinh dị bất đối xứng (Identity V / Dead by Daylight), **không bao giờ dồn Survivor vào ngõ cụt chết chắc**:
  - Mỗi phòng chức năng phải có **tối thiểu 2 lối thoát**:
    - **Lối 1**: Cửa đi chính rộng $3.6\text{m}$ nối ra hành lang hoặc sảnh.
    - **Lối 2**: Cửa sổ nhảy bệ thấp cao $0.8\text{m}$ (Window Vault) thoát hiểm ra sân ngoài trời hoặc hành lang phụ.
  - Vật cản (cáng bệnh nhân, xe cấp cứu, bồn hóa chất) phải cách tường tối thiểu $2.5\text{m}$ để tạo thành **Vòng lặp Kiting (Mindgame Loop)** mượt mà, không bị kẹt Collider.

### 4. NGUYÊN TẮC PHÂN BỔ MÁY PHÁT ĐIỆN & CỔNG THOÁT (Objective Geometry)
- **6 Máy phát điện (GEN 1 - 6)**: Phải đặt ở các vị trí có nhận diện đặc thù (Inside OR, Inside ICU, Ambulance Yard, Decon Chamber, Shack, Bio-Core). Khoảng cách giữa 2 máy gần nhất phải $\ge 35\text{m}$ để tránh hiện tượng quái cắm trại (3-Gen Camp).
- **2 Cổng thoát hiểm (Exit Gates)**: Luôn đặt ở 2 rìa đối diện của bản đồ, có lối tiếp cận thẳng từ hành lang chính và có không gian mở $15\text{m}$ phía trước cổng để giao tranh cuối trận.

### 5. NGUYÊN TẮC QUY MÔ & TỰ ĐỘNG HÓA (Native 160x160m & NavMesh Automation)
- **Quy mô chuẩn thi đấu mở rộng**: Bản đồ được thiết kế trực tiếp theo tỷ lệ thực tế **Native $160\text{m} \times 160\text{m}$ (Tổng diện tích $25,600\,\text{m}^2$)**. Thiết kế Native giúp bảo toàn tỷ lệ vật lý cho CharacterController, loại bỏ hoàn toàn các lỗi méo mó va chạm khi dùng `localScale`.
- **Mê cung rượt đuổi (Jungle Gyms & Looping Maze)**: Bố trí các cụm tường chữ L, chữ T xen kẽ, bãi xe cấp cứu đâm va, giàn ống dẫn khí, khối biến áp so le và các pallet gỗ/gờ cửa sổ $0.8\text{m}$ (Window Vault) để tạo ra các điểm mindgame kiting phong phú.
- Mọi script sinh map phải tự động tạo `NavMeshSurface` và gọi `surface.BuildNavMesh()` để AI quái vật và NPC di chuyển được ngay lập tức mà không cần thao tác thủ công.

---

## 📐 BẢNG ĐỐI CHIẾU THÔNG SỐ TỌA ĐỘ VÀ KẾT NỐI CHUẨN NATIVE 160m x 160m (14 PHÒNG MỖI MAP)

### Map 1: Sacred Quarantine Hospital (Quy mô Native 160m x 160m - 14 Phòng)
| Khu Vực | Kích Thước (X x Z) | Tọa Độ Tâm | Điểm Nối Tiếp Giáp (Flush Connect) | Chức Năng |
| :--- | :--- | :--- | :--- | :--- |
| **Sàn Toàn Khuôn Viên** | $160\text{m} \times 160\text{m}$ | `(80, 0, 80)` | Toàn bộ khuôn viên bệnh viện dã chiến | Ground |
| **1. Sảnh Đón Tiếp & Phân Loại** | $35\text{m} \times 30\text{m}$ | `(62.5, 0, 45)` | Cửa Nam ($Z=30$) nối Tuyến Cổng Nam; Cửa Bắc ($Z=60$) nối Trục Xương Sống. | **GEN 1** |
| **2. Khu Hồi Sức ICU** | $30\text{m} \times 32\text{m}$ | `(45, 0, 84)` | Cửa Nam ($Z=68$) thông vào Hành Lang; Cửa Sổ Bắc ($Z=100$) nhảy ra Mê Cung Tây Bắc. | **GEN 2** |
| **3. Phòng Đại Phẫu Thuật** | $30\text{m} \times 32\text{m}$ | `(80, 0, 84)` | Cửa Nam ($Z=68$) thông vào Hành Lang; Cửa Đông ($X=95$) mở ra Đại Lộ Cánh Đông. | Educational Quiz |
| **4. Buồng Áp Lực Âm** | $15\text{m} \times 30\text{m}$ | `(37.5, 0, 45)` | Cửa Bắc ($Z=60$) thông vào Hành Lang; Cửa Đông ($X=45$) thông sang Sảnh Đón Tiếp. | **GEN 5** |
| **5. Phòng Khám Đa Khoa** | $18\text{m} \times 20\text{m}$ | `(19, 0, 45)` | Cửa Đông ($X=28$) nối Buồng Áp Lực Âm bằng hành lang $2\text{m} \times 6\text{m}$. | Địa hình kiting |
| **6. Phòng Nghỉ & Trực Bác Sĩ** | $18\text{m} \times 18\text{m}$ | `(19, 0, 75)` | Cửa Đông ($X=28$) nối Khu Hồi Sức ICU bằng hành lang $2\text{m} \times 6\text{m}$. | Địa hình kiting |
| **7. Kiting Shack Tây Bắc** | $16\text{m} \times 16\text{m}$ | `(18, 0, 138)` | Cửa Đông ($X=26$) nhận lối đi từ phế tích; Cửa Sổ Nam ($Z=130$) nhảy ra sân mê cung. | **GEN 3** (Shack) |
| **8. Phòng Lưu Trữ Hồ Sơ & Mẫu**| $20\text{m} \times 18\text{m}$ | `(45, 0, 135)` | Cửa Nam ($Z=126$) nối đường dạo phế tích; Cửa Sổ Tây ($X=35$) nhìn ra sân Shack. | Địa hình kiting |
| **9. Trung Tâm Dữ Liệu Máy Chủ** | $24\text{m} \times 20\text{m}$ | `(80, 0, 125)` | Cửa Nam ($Z=115$) nối Phòng Phẫu Thuật; Cửa Sổ Đông nối Đại Lộ Đông. | Địa hình kiting |
| **10. Viện Di Truyền & Kho Mẫu** | $35\text{m} \times 35\text{m}$ | `(132.5, 0, 127.5)`| Cửa Tây ($X=115$) nối Đại Lộ Trục Bắc Cánh Đông. | **GEN 4** |
| **11. Kho Thiết Bị Vật Tư Y Tế** | $22\text{m} \times 20\text{m}$ | `(105, 0, 35)` | Cửa Tây ($X=94$) nối Tuyến vào Cổng Nam; Cửa Sổ Bắc hướng ra Đại Lộ Đông. | Địa hình kiting |
| **12. Trạm Điện Biến Áp Phụ** | $30\text{m} \times 30\text{m}$ | `(130, 0, 30)` | Cửa Tây ($X=115$) nối Đại Lộ Đông; Cửa Bắc ($Z=45$) hướng về Bãi Xe Cấp Cứu. | Trạm Điện |
| **13. Nhà Xác & Bảo Quản Lạnh** | $24\text{m} \times 20\text{m}$ | `(80, 0, 12)` | Cửa Bắc ($Z=22$) nối Tuyến vào Cổng Nam; Cửa Sổ Tây ra sân Nam. | Địa hình kiting |
| **14. Trạm Bảo Vệ Cổng Nam** | $16\text{m} \times 14\text{m}$ | `(18, 0, 15)` | Cửa Bắc ($Z=22$) nối Tuyến Cổng Nam; Cửa Sổ Đông hướng ra đại lộ. | Trạm Bảo Vệ |
| **Bãi Xe Cấp Cứu Đông** | Bãi xe đâm va + Rào | `(115, 0, 65)` | 2 xe cứu thương lật, pallet gỗ lật rơi và rào chắn chữ L. | **GEN 6** |
| **Cụm Mê Cung Jungle Gym** | 3 cụm chữ L ($16\text{m}, 18\text{m}, 14\text{m}$) | `(20, 0, 98)` | Vùng phế tích tường chữ L, gờ nhảy vault kiting kết nối giữa ICU và Shack. | Kiting Loop |
| **Cổng Thoát Nam (South Gate)** | Rộng $8\text{m}$, cao $5.5\text{m}$ | `(60, 2.75, 0)` | Lệch tại $X=60$, nối thẳng vào Sảnh Tiếp Đón bằng đại lộ $8\text{m} \times 30\text{m}$. | Cổng Thoát 1 |
| **Cổng Thoát Bắc (North Gate)** | Rộng $8\text{m}$, cao $5.5\text{m}$ | `(110, 2.75, 160)` | Lệch tại $X=110$, nối thẳng trục Đại lộ Cánh Đông $8\text{m} \times 92\text{m}$. | Cổng Thoát 2 |

---

### Map 2: Bio-Research Containment Complex (Quy mô Native 160m x 160m - 14 Phòng)
| Khu Vực | Kích Thước (X x Z) | Tọa Độ Tâm | Điểm Nối Tiếp Giáp (Flush Connect) | Chức Năng |
| :--- | :--- | :--- | :--- | :--- |
| **Sàn Toàn Khu Tổ Hợp** | $160\text{m} \times 160\text{m}$ | `(80, 0, 80)` | Toàn bộ cơ sở nghiên cứu và kiểm soát dịch bệnh | Ground |
| **1. Sảnh An Ninh Tây** | $30\text{m} \times 30\text{m}$ | `(25, 0, 80)` | Cửa Tây ($X=10$) nối Cổng Tây; Cửa Đông ($X=40$) nối Buồng Airlock. | Sảnh Kiểm Soát |
| **2. Khu Nghiên Cứu Phụ R-U1** | $22\text{m} \times 20\text{m}$ | `(25, 0, 35)` | Cửa Bắc ($Z=45$) nối Sảnh An Ninh bằng hành lang $6\text{m} \times 20\text{m}$. | Tái hiện R-U1 map cũ |
| **3. Kho Lưu Trữ Mẫu Đông Lạnh**| $20\text{m} \times 16\text{m}$ | `(22, 0, 12)` | Cửa Bắc ($Z=20$) nối Khu R-U1 bằng hành lang $6\text{m} \times 5\text{m}$. | Địa hình kiting |
| **4. Kho Quân Trang & Hazmat** | $18\text{m} \times 18\text{m}$ | `(18, 0, 138)` | Cửa Nam ($Z=129$) nối Mê cung ống dẫn công nghiệp bằng lối đi $6\text{m} \times 14\text{m}$. | Kho Hazmat Armory |
| **5. Buồng Khử Trùng Airlock** | $16\text{m} \times 16\text{m}$ | `(48, 0, 80)` | Cửa Tây ($X=40$) nhận từ Sảnh; Cửa Đông ($X=56$) mở ra Vùng Lõi BSL-4. | Vòi xịt làm chậm |
| **6. Trạm Xử Lý Khí & Áp Lực Âm**| $20\text{m} \times 18\text{m}$ | `(44, 0, 140)` | Cửa Nam ($Z=131$) ra Mê cung; Cửa Đông ($X=54$) nối sang Lab Đột Biến Gen. | Địa hình kiting |
| **7. Vùng Lõi Mẫu Vật BSL-4** | $40\text{m} \times 40\text{m}$ | `(80, 0, 80)` | Buồng lõi vòm tròn chứa bồn mẫu vật đường kính $8\text{m}$ và 4 cột chịu lực $3\text{m} \times 3\text{m}$. | **GEN 1** (Core Loop) |
| **8. Lab Đột Biến Gen Bắc** | $35\text{m} \times 35\text{m}$ | `(77.5, 0, 127.5)`| Cửa Nam ($Z=110$) nối Hành lang Bắc của Lõi ($8\text{m} \times 10\text{m}$). | **GEN 2** |
| **9. Kho Hóa Chất Độc Hại Nam** | $35\text{m} \times 35\text{m}$ | `(77.5, 0, 32.5)` | Cửa Bắc ($Z=50$) nối Hành lang Nam của Lõi ($8\text{m} \times 10\text{m}$). | **GEN 5** |
| **10. Phòng Máy Chủ Trung Tâm** | $20\text{m} \times 18\text{m}$ | `(105, 0, 135)` | Cửa Nam ($Z=126$) nối Đại Lộ Đông bằng hành lang $6\text{m} \times 32\text{m}$. | Máy Chủ Dữ Liệu |
| **11. Điều Hành Lò Phản Ứng** | $30\text{m} \times 30\text{m}$ | `(130, 0, 80)` | Cửa Tây ($X=115$) nhận đường từ Lõi; Cửa Đông ($X=145$) đâm thẳng Cổng Đông ($X=160$). | Quiz & Điều Hành |
| **12. Tháp Làm Mát Khổng Lồ** | $35\text{m} \times 40\text{m}$ | `(132.5, 0, 125)`| Cửa South ($Z=105$) nối Hành lang Điều Hành ($8\text{m} \times 10\text{m}$). | **GEN 3** |
| **13. Mê Cung Biến Áp Cao Thế** | $35\text{m} \times 40\text{m}$ | `(132.5, 0, 35)` | Cửa North ($Z=55$) nối Hành lang Điều Hành; Chứa 2 khối biến áp so le $4\text{m} \times 12\text{m}$. | **GEN 6** |
| **14. Trạm Phân Phối Lưới Điện**| $22\text{m} \times 18\text{m}$ | `(132.5, 0, 10)` | Cửa North ($Z=19$) nối Trạm Biến Áp bằng hành lang $6\text{m} \times 6\text{m}$. | Tái hiện Distribution |
| **Mê Cung Ống Dẫn Tây Bắc** | 2 cụm chữ L ($18\text{m}, 16\text{m}$) + Hazmat | `(25, 0, 115)` | Mê cung đường ống công nghiệp, gờ vượt rào và thùng hóa chất rò rỉ. | **GEN 4** (Pipe Maze) |
| **Cổng Thoát Tây (West Gate)** | Rộng $8\text{m}$, cao $5.5\text{m}$ | `(0, 2.75, 80)` | Đặt tại $Z=80$, mở thẳng vào trục đại lộ dẫn tới Sảnh An Ninh Tây. | Cổng Thoát 1 |
| **Cổng Thoát Đông (East Gate)** | Rộng $8\text{m}$, cao $5.5\text{m}$ | `(160, 2.75, 80)` | Đặt tại $Z=80$, mở thẳng ra từ Trung Tâm Điều Hành Năng Lượng. | Cổng Thoát 2 |


