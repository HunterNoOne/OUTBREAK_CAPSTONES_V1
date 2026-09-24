# Nâng cấp phản hồi trạng thái và HUD — 23/09/2026

## Những thay đổi trong game

### Dấu chân

Dấu giày phẳng được đặt tại điểm raycast sát đáy CharacterController, lệch mặt sàn 0,006 đơn vị để tránh nhấp nháy bề mặt. Hướng dấu theo hướng di chuyển và pháp tuyến của sàn. Hai chân luân phiên mỗi khoảng 0,75 đơn vị di chuyển; không sinh dấu khi đứng yên, nhảy/rơi, gục hoặc dịch chuyển tức thời. Raycast ngắn tránh chiếu xuống tầng thấp hơn. Dấu bám theo collider nền nếu nền di chuyển, mờ dần trong 8 giây và chỉ hiển thị cho Infected đang theo dấu.

### Kỹ năng Infected

Khung hình 148 × 148, icon 136 × 136; tên đặt dưới khung. Ảnh gốc trong `Assets/Prefab/InfectedSkills` được giữ nguyên. Bản trình bày được cắt nền thừa, tách nền tối, tăng độ rõ và lưu ở `Assets/Resources/UI/InfectedIcons`.

Chọn kỹ năng giữ viền sáng. Khi dùng thành công, khung lóe ngắn; icon mờ bằng một lớp che duy nhất và CD trắng hiện giữa khung. Viền và phím luôn rõ. Bùng Phát vẫn có thanh thời lượng riêng dù icon đang hồi.

### Stamina theo role

- Chưa vào trận / chưa có role: giao diện chung với thông báo chờ vào trận.
- Survivor: giữ giao diện hiện có.
- Infected: dùng prefab `Assets/Resources/UI/InfectedStaminaSkin.prefab`, nền than đen, viền góc cạnh, thanh cam đỏ.
- Khi đổi role chỉ đổi giao diện; không khởi tạo lại dữ liệu stamina. Cùng dữ liệu do Host mô phỏng, không có hai hệ thống stamina riêng.

### Gục ngã

Camera của local Survivor có hiệu ứng chuyển vào/ra trong 0,3 giây: viền đỏ, giảm bão hòa và Depth of Field nhẹ cho khung cảnh. HUD vẫn rõ. Banner hiện “GỤC NGÃ” và thời gian chờ cứu. Khi hồi sinh, đổi thành Infected hoặc despawn, hiệu ứng được gỡ. Không chỉnh VolumeProfile của bản đồ; một Volume cục bộ nhỏ đi theo anchor của camera người chơi. Nhãn ROLE debug trong prefab Survivor được tắt; có thể bật lại bằng Inspector khi debug.

## Tích lũy trạng thái

Bệnh dài hạn vẫn dùng `CurrentDisease`, nhưng cấp I–IV dựa vào số lần áp dụng riêng của loại bệnh thay vì tổng DamagePercentage. Mỗi lần trúng tăng một cấp, tối đa IV. Sát thương theo thời gian vẫn tăng DamagePercentage nhưng không tự tăng cấp bệnh. Các icon sẵn có trong `DefaultDiseaseTierProfile` được dùng theo thứ tự I–IV. `thresholdPercent` được giữ cho API GetTier cũ.

Cơn Sốt, Ủ Bệnh, Kiệt Sức và Tê Liệt tạm thời có bộ đếm riêng. Cơn Sốt không tăng cấp Tê Liệt hoặc bệnh do đòn cắn. Khung icon hiển thị cấp, thời gian hiệu lực và phát sáng khi trúng/tăng cấp.

Sau khi hết hiệu lực, bộ đếm còn được nhớ tối đa **30 giây kể từ lần áp dụng gần nhất**. Icon xám với chữ **TÍCH LŨY** thể hiện phần này: debuff đã hết, chỉ còn khả năng tăng cấp nếu bị trúng lại. Điều này cho phép cộng dồn cả khi cooldown dài hơn thời gian debuff. Hết cửa sổ tích lũy thì icon biến mất.

| Hiệu ứng | Cấp I → IV |
|---|---|
| Cơn Sốt | Hao stamina ×1,2 → ×1,5; hồi ×0,75 → ×0,60 |
| Tê Liệt tạm thời | Tốc độ ×0,65 → ×0,50; vẫn chặn nhảy |
| Kiệt Sức | Hao stamina ×1,4 → ×1,85; hồi ×0,70 → ×0,55 |
| Ủ Bệnh | Cộng dồn riêng; kết thúc ủ bệnh áp Kiệt Sức. Mỗi vùng chỉ áp một lần cho mỗi người. |

Tê Liệt liên tục bị giới hạn 4,5 giây, sau đó có 1,5 giây không nhận thêm Tê Liệt. Các hiệu ứng tạm thời khác có giới hạn thời lượng liên tục; tái áp dụng không cộng thời gian vô hạn.

Vaccine xóa cả hiệu ứng đang tác dụng và phần tích lũy còn lại. Medkit chữa chảy máu và hồi tổn thương. Hồi sinh/biến đổi xóa trạng thái phù hợp. Đổi bệnh khi vẫn ở cùng cấp cập nhật lại đúng icon và modifier.

## Tài nguyên chỉnh trong Unity

- `Assets/Resources/UI/InfectedAbilityHUD.prefab`
- `Assets/Resources/UI/InfectedStaminaSkin.prefab`
- `Assets/Resources/UI/PlayerConditionHUD.prefab`
- `Assets/Resources/UI/StatusEffectCatalog.asset`
- `Assets/Resources/UI/ScentFootprint.mat`

Menu **OUTBREAK > Setup > Rebuild Player Feedback Assets** tạo lại các tài nguyên trên và ghi đè thiết kế mặc định của chúng. Không cần chạy menu này để chơi; tài nguyên đã được tạo sẵn.

## Kiểm tra

Ba bài kiểm tra trong Unity 6000.3.22f1 đã qua trên bản sao kiểm thử:

- `FootprintsFollowGroundAndRejectAirAndLowerFloors`: sàn phẳng, mặt nghiêng, bậc, nhảy và tầng thấp hơn.
- `StaminaMovementAndMeleeGeometry`: hao/hồi/cạn stamina, snapshot, buff tốc độ, vùng cắn và vật cản.
- `AuthorityCombatAbilitiesAndRoleHud`: Fusion Single offline với prefab thật; combat, đạn, Bùng Phát, tăng cấp riêng/tối đa IV, cửa sổ tích lũy, giới hạn Tê Liệt, chữa bệnh, thay loại bệnh cùng cấp, hiệu ứng gục/hồi sinh, chuyển skin và giữ stamina khi biến đổi.

Kết quả: `Logs/FeedbackUpgradeTests.xml`. Chưa kiểm tra kết nối Host/Client trên hai máy hoặc toàn bộ địa hình map thật. Cần bắt đầu lại trận từ Lobby để nạp schema mạng và prefab mới.
