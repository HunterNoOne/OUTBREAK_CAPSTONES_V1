# Infected gameplay và HUD

## Điều khiển

- Chuột trái: cắn theo hướng camera, xét trúng sau 0,2 giây.
- 1 rồi chuột trái: Cơn Sốt. Đạn bay và gây sát thương khi va chạm; bị chặn bởi vật cản.
- Ủ Bệnh: nội tại, tự tạo vùng mỗi 20 giây. Ô này không gán phím 2.
- 3 rồi chuột trái: Tê Liệt cho đòn cắn kế tiếp. Đánh hụt bỏ trạng thái chọn.
- 4: Bùng Phát trong 8 giây, hồi 45 giây.
- Chuột phải / Escape: bỏ kỹ năng đang chọn.
- Shift + di chuyển: chạy và tiêu hao thể lực. Cạn thể lực phải hồi tới ngưỡng mới chạy tiếp.

## HUD chỉnh được trong Unity

Prefab: `Assets/Resources/UI/InfectedAbilityHUD.prefab`.
Mở Prefab Mode để chỉnh vị trí, kích thước, màu và typography. Runtime tải prefab này từ Resources, gắn dữ liệu của người chơi local và cập nhật hiệu ứng; không dựng lại bố cục bằng code.

`OUTBREAK > Setup > Rebuild Infected HUD Prefab` tạo lại bố cục mặc định và **ghi đè chỉnh sửa thủ công trên prefab HUD này**. Không cần chạy menu khi chỉ muốn dùng HUD đã lưu.

- Bốn khung hình 148 × 148, icon 136 × 136; tên bên dưới, tại độ phân giải tham chiếu 1920 × 1080.
- Góc dưới phải, có safe area và CanvasScaler.
- Không có chữ “SẴN SÀNG”, “ĐÃ CHỌN”, “ĐÒN KẾ TIẾP”.
- Chọn kỹ năng: viền sáng theo nhịp. Thi triển / nội tại kích hoạt: lóe sáng ngắn.
- Đang hồi: phần che tối và số giây. Bùng Phát: thêm thanh thời lượng buff, aura và viền màn hình.
- Khứu giác dùng dấu chân mờ dần trên mặt đất; tiếng động dùng vòng sóng tại nguồn phát. Không còn mũi tên chỉ hướng.
- Inventory tự ẩn đối với Infected và tự nối lại khi nhân vật local thay đổi.
- Stamina lấy kết quả mô phỏng trên StateAuthority qua PlayerState; HUD tìm PlayerState thay vì phụ thuộc PlayerController.

## Chỉ số và combat

`PlayerStats` là nguồn cấu hình tốc độ cho cả Infected spawn riêng và Survivor biến đổi:

| Trạng thái | Đơn vị / giây |
|---|---:|
| Đi chậm | 3,5 |
| Đi thường | 9 |
| Chạy | 14 |
| Chạy khi Bùng Phát | 17,5 |

Bùng Phát tăng tốc di chuyển 25%; giữ tăng sát thương 15%, giảm thời gian giữa đòn 15%, kháng lực đẩy. Khi lực đẩy bằng 0 không áp choáng do đẩy. Hết buff khôi phục chỉ số.

`MeleeAttackQuery` đo tầm với từ phía trước collider theo kích thước thật, kiểm tra góc ngang, vật cản, role, authority và chỉ gây sát thương một lần cho mỗi mục tiêu dù có nhiều collider. Hai controller dùng chung truy vấn này. Kiểm tra vật lý dùng scene của nhân vật.

Cơn Sốt có vị trí đạn được đồng bộ qua Fusion; authority quét đường đi mỗi tick, có kiểm tra chồng lấn ở đầu đoạn. Hiệu ứng hình ảnh không có collider. Vùng Ủ Bệnh tính thời gian tiếp xúc theo tick Fusion.

## Kiểm tra

Menu: `OUTBREAK > Tests > Infected gameplay regression checks` kiểm tra thể lực, hết sức/hồi phục, snapshot client, tốc độ buff, tầm cắn với collider scale lớn, góc đánh và vật cản.

Unity Test Runner, EditMode: `OUTBREAK.Editor.Tests.InfectedNetworkTests` có bài chạy Fusion Single offline với prefab thật để kiểm tra cắn, đạn, Bùng Phát, HUD stamina và respawn/biến đổi role. Single offline không thay thế playtest hai máy Host/Client.

Trước khi phát hành cần thử trên map thực với hai máy: đảo bên Host/Client, Survivor đang chạy/nhảy, góc cửa và tường, latency thực, HUD 720p/1080p, hết stamina rồi hồi, và biến đổi Survivor thành Infected. Đối chiếu damage/status ở phía Survivor, không chỉ quan sát hoạt ảnh bên Infected.

## Kết quả kiểm tra bản sửa

- Unity 6000.3.22f1: biên dịch C# và Fusion IL weaving thành công.
- `StaminaMovementAndMeleeGeometry`: Passed (Logs/InfectedTests.xml).
- `AuthorityCombatAbilitiesAndRoleHud`: Passed (Logs/InfectedNetworkTests.xml).
- Bài Fusion offline sử dụng prefab thật, input theo tick; xác nhận damage cắn, Cơn Sốt chưa gây damage khi đang bay và gây damage/status khi đến mục tiêu, chạy tiêu hao stamina, Bùng Phát áp/gỡ đúng buff, inventory/stamina đổi nguồn khi respawn và biến đổi.
- Sửa thêm tham chiếu GameObject model trong prefab Survivor; tham chiếu cũ gây InvalidCastException khi biến đổi thành Infected.
- Preview HUD 1920×1080 và 1280×720: `Artifacts/InfectedHUD`. Ảnh dùng nền phẳng để kiểm tra bố cục, không phải ảnh playtest map.
- Chưa kiểm thử kết nối hai máy/độ trễ mạng thực.

Bản nâng cấp dấu chân, skin stamina, hiệu ứng gục và cấp trạng thái: xem `Docs/Player_Feedback_Upgrade.md`.
