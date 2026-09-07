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

### 5. NGUYÊN TẮC QUY MÔ & TỰ ĐỘNG HÓA (Scale & NavMesh Automation)
- **Quy mô chuẩn thi đấu**: Mặt bằng gốc $100\text{m} \times 100\text{m}$ được nhân với hệ số **Scale $2\times$ (Tổng diện tích $200\text{m} \times 200\text{m} = 40,000\,\text{m}^2$)**.
- Mọi script sinh map phải tự động tạo `NavMeshSurface` và gọi `surface.BuildNavMesh()` để AI quái vật và NPC di chuyển được ngay lập tức mà không cần thao tác thủ công.

---

## 📐 BẢNG ĐỐI CHIẾU THÔNG SỐ TỌA ĐỘ VÀ KẾT NỐI

### Map 1: Sacred Quarantine Hospital (Tọa độ gốc trước scale 2x)
| Khu Vực | Kích Thước (X x Z) | Tọa Độ Tâm | Điểm Nối Tiếp Giáp (Flush Connect) | Chức Năng |
| :--- | :--- | :--- | :--- | :--- |
| **Sảnh Tiếp Đón** | $24\text{m} \times 20\text{m}$ | `(36, 0, 30)` | Cửa Nam ($Z=20$) nối Đường Cổng Nam; Cửa Bắc ($Z=40$) nối Hành Lang Nội Bộ; Cửa Đông ($X=48$) nối Bãi Xe Cấp Cứu. | **GEN 1** |
| **Khu Hồi Sức ICU** | $24\text{m} \times 24\text{m}$ | `(22, 0, 58)` | Cửa Nam ($Z=46$) mở vào Hành Lang Nội Bộ; Cửa Sổ Bắc ($Z=70$) nhảy ra Sân Tây Bắc. | **GEN 2** |
| **Đại Phẫu Thuật** | $24\text{m} \times 24\text{m}$ | `(48, 0, 58)` | Cửa Nam ($Z=46$) mở vào Hành Lang Nội Bộ; Cửa Sổ Đông ($X=60$) nhảy ra Bãi Xe. | Educational Quiz |
| **Buồng Áp Lực Âm** | $14\text{m} \times 20\text{m}$ | `(17, 0, 30)` | Cửa Đông ($X=24$) thông vào Sảnh; Cửa Bắc ($Z=40$) mở vào Hành Lang. | **GEN 5** |
| **Kiting Shack** | $14\text{m} \times 14\text{m}$ | `(13, 0, 87)` | Cửa Đông ($X=20$) ra Lối đi Bắc; Cửa Sổ Nam ($Z=80$) nhìn ra bãi phế tích. | **GEN 3** |
| **Viện Di Truyền** | $24\text{m} \times 22\text{m}$ | `(80, 0, 81)` | Cửa Tây ($X=68$) nối Đường Dạo Đông Bắc. | **GEN 4** |
| **Bãi Xe Cấp Cứu** | $24\text{m} \times 20\text{m}$ | `(78, 0, 46)` | Tiếp giáp trực tiếp vách Đông của khối nhà phẫu thuật. | **GEN 6** |

---

### Map 2: Bio-Research Containment Dome (Tọa độ gốc trước scale 2x)
| Khu Vực | Kích Thước (X x Z) | Tọa Độ Tâm | Điểm Nối Tiếp Giáp (Flush Connect) | Chức Năng |
| :--- | :--- | :--- | :--- | :--- |
| **Sảnh An Ninh Tây** | $20\text{m} \times 24\text{m}$ | `(16, 0, 50)` | Cửa Tây ($X=6$) nối Cổng Tây; Cửa Đông ($X=26$) nối Buồng Khử Trùng Airlock. | Trạm An Ninh |
| **Buồng Airlock** | $12\text{m} \times 12\text{m}$ | `(32, 0, 50)` | Cửa Tây ($X=26$) nối Sảnh An Ninh; Cửa Đông ($X=38$) nối Hành Lang Vùng Lõi. | Vòi xịt làm chậm |
| **Lồng Mẫu Lõi Tròn** | $20\text{m} \times 20\text{m}$ | `(50, 0, 50)` | 4 cửa thông: Tây ra Airlock, Đông sang Điều Hành, Bắc lên Lab, Nam xuống Kho. | **GEN 1** (Bồn kính tròn) |
| **Lab Đột Biến Gen** | $24\text{m} \times 22\text{m}$ | `(50, 0, 77)` | Cửa Nam ($Z=66$) nối Hành Lang Bắc của Lõi. | **GEN 2** |
| **Kho Tổng Hợp Hóa Chất**| $24\text{m} \times 22\text{m}$ | `(50, 0, 23)` | Cửa Bắc ($Z=34$) nối Hành Lang Nam của Lõi. | **GEN 5** |
| **Tháp Làm Mát** | $22\text{m} \times 22\text{m}$ | `(83, 0, 79)` | Cửa Nam ($Z=68$) nối Hành Lang Điều Hành. | **GEN 3** |
| **Trạm Biến Áp Cao Thế** | $22\text{m} \times 22\text{m}$ | `(83, 0, 21)` | Cửa Bắc ($Z=32$) nối Hành Lang Điều Hành. | **GEN 6** |
| **Điều Hành Lò Phản Ứng**| $20\text{m} \times 24\text{m}$ | `(84, 0, 50)` | Cửa Tây ($X=74$) nhận đường từ Lõi; Cửa Đông ($X=94$) mở ra Cổng Đông ($X=100$). | **GEN 4** & Quiz |
