# Kế hoạch chế tạo vật phẩm trong trận

Ngày triển khai: 24/09/2026. Trạng thái: bản Medkit đầu tiên đã hoàn thành trên nhánh `codex/crafting-items`.

## Nhánh làm việc

- Nhánh mới: `codex/crafting-items`, tạo và checkout từ `Phuc-Trieu-Infected` tại `c366aba`.
- Đã fetch `origin/Trieu_Add_Task`; đầu nhánh là `f882487` và đã nằm trong lịch sử của nền hiện tại qua merge `84e4fc9`. Không có commit mới từ Trieu_Add_Task cần hợp nhất thêm.
- Các thay đổi HUD/combat/map đang có được giữ nguyên trong working tree. Chúng vẫn chưa commit; tạo nhánh không tự lưu các thay đổi này thành commit.
- Gameplay, UI, recipe, ba nguyên liệu và prefab bàn y tế đã được triển khai. Vaccine/Adrenaline vẫn là phạm vi mở rộng.

## Nền tảng có sẵn và phần còn thiếu

Đã có `ItemData`, `ItemDatabase`, `ItemType.Resource`, vật phẩm nhặt ngoài map qua `ItemPickupInteractable`, inventory đồng bộ Fusion, kéo/thả/chuyển ô và sử dụng consumable. Thành phẩm có thể dùng lại ngay:

| Thành phẩm | ID hiện có | Stack tối đa hiện tại |
|---|---|---:|
| Hộp cứu thương | `item_medkit` | 2 |
| Vaccine | `item_vaccine` | 2 |
| Adrenaline | `item_adrenaline` | 3 |

Chưa tìm thấy hệ thống recipe, giao dịch chế tạo hoặc bàn chế tạo hoàn chỉnh. Quiz đã thưởng SkillPoints và có `TryConsumeSkillPoint`, nhưng phần này chưa nối thành luồng craft.

Các điểm cần xử lý trước khi craft:

1. Inventory khai báo 16 ô nhưng `AddItem`, `CanAddItem`, `IsFull` đang chỉ xét 4 ô toolbar. Phải sử dụng đúng 4 ô nhanh + 12 ô túi.
2. AddItem có thể cộng một phần vào stack trước khi thất bại; ô trống cũng chưa tách lượng nhập theo maxStack. Cần thao tác toàn bộ hoặc không thay đổi gì để không mất/nhân nguyên liệu.
3. Chuẩn hóa cách so sánh itemId và bổ sung đếm/trừ số lượng qua nhiều stack. Một hàm HasItem kiểu bool chưa đủ để xác nhận công thức cần 2 băng gạc.
4. Core hiện được đánh dấu Consumable, cần kiểm tra lại vai trò vật phẩm nhiệm vụ khi sửa phân loại item để tránh dùng nhầm.
5. TaskManager.CompleteTask đang góp trực tiếp vào điều kiện thắng. Thành công chế tạo không tự tăng chỉ số này.

## Phạm vi đề xuất

Bản đầu hoàn thành trọn vòng lặp Medkit: nhặt nguyên liệu → mang đến bàn y tế → chế tạo → nhận đúng item_medkit → sử dụng như hiện tại. Sau khi vòng lặp này ổn mới thêm Vaccine và Adrenaline theo cùng hệ thống recipe.

Survivor và DCA có inventory được sử dụng bàn chế tạo. Infected không được chế tạo. Survivor biến đổi thành Infected trong lúc craft sẽ hủy thao tác và đóng giao diện.

## Công thức và nguyên liệu

Các số dưới đây là cấu hình khởi điểm để playtest, không phải giá trị đang chạy trong game.

| Giai đoạn | Thành phẩm | Nguyên liệu | Thời gian | SkillPoints |
|---|---|---|---:|---:|
| Bản đầu | 1 Medkit | 2 băng gạc + 1 dung dịch sát khuẩn + 1 hộp y tế rỗng | 5 giây | 0 |
| Mở rộng | 1 Vaccine | 1 ống tiêm vô trùng + 1 liều vaccine niêm phong | 8 giây | 1 |
| Mở rộng | 1 Adrenaline | 1 ống tiêm vô trùng + 1 ống thuốc kích thích | 5 giây | 0 |

Vaccine/Adrenaline là lắp bộ sử dụng từ vật tư đã đóng gói trong bối cảnh game.

| Nguyên liệu mới | ID dự kiến | Stack gợi ý | Khu vực nhặt |
|---|---|---:|---|
| Băng gạc | `resource_bandage` | 5 | Tủ y tế, phòng bệnh, điểm sơ cứu |
| Dung dịch sát khuẩn | `resource_antiseptic` | 3 | Phòng điều trị, khu khử trùng |
| Hộp y tế rỗng | `resource_medical_case` | 2 | Kho vật tư, xe đẩy y tế |
| Ống tiêm vô trùng | `resource_sterile_syringe` | 4 | Phòng điều trị, phòng xét nghiệm |
| Liều vaccine niêm phong | `resource_vaccine_dose` | 2 | Tủ bảo quản/phòng thí nghiệm; hiếm |
| Ống thuốc kích thích | `resource_stimulant_ampoule` | 2 | Tủ thuốc chuyên dụng; hiếm |

Bản đầu chỉ cần ba nguyên liệu Medkit. Mỗi nguyên liệu có ItemData, icon và prefab nhặt/thả hợp lệ; đăng ký đầy đủ trong ItemDatabase và Fusion.

Nguyên liệu ưu tiên vào 12 ô túi. Thành phẩm ưu tiên stack có sẵn/ô toolbar, rồi tới túi. Người chơi vẫn có thể kéo thả theo hệ thống hiện tại. Craft đọc đủ cả 16 ô.

## Trải nghiệm người chơi

1. Nhặt các gói nguyên liệu bằng E. Ví dụ: Băng gạc ×2, Sát khuẩn ×1, Hộp rỗng ×1.
2. Tab mở inventory để xem vật tư và xem trước công thức. Khi chưa ở gần bàn, công thức hiện yêu cầu “Cần bàn y tế”.
3. Đến gần bàn, nhấn E mở giao diện chế tạo.
4. Chọn Medkit. UI hiện icon/thành phẩm, công dụng, nguyên liệu đang có/cần có, 5 giây và vị trí nhận đồ dự kiến.
5. Nhấn Chế tạo để bắt đầu. Hiện tiến độ và nút Hủy; bàn báo đang được sử dụng.
6. Hoàn tất: Host trừ đúng nguyên liệu và thêm 1 item_medkit. Inventory cập nhật, hiện thông báo nhận vật phẩm. Dùng Medkit bằng luồng sử dụng đồ đã có.

Trạng thái UI phải rõ: thiếu nguyên liệu, túi không đủ chỗ, thiếu điểm kỹ năng, sai loại bàn, bàn đang bận, đang chế tạo, bị hủy, hoàn tất. Chế tạo mỗi lần một sản phẩm; không thêm hàng đợi hoặc chế tạo số lượng lớn ở bản đầu.

Khi mở bảng, khóa điều khiển camera để thao tác UI. Đóng bảng bằng Esc/nút đóng sẽ hủy craft đang diễn ra và trả lại điều khiển. Không để click nút chế tạo đồng thời thành đòn đánh của nhân vật.

## Quy tắc hoàn tất và hủy

- Mỗi bàn phục vụ một người tại một thời điểm; Host quản lý người sử dụng và tiến độ.
- Khoảng cách tương tác khởi điểm 3 mét, có kiểm tra vật cản.
- Chưa trừ nguyên liệu/điểm khi mới bắt đầu. Chỉ trừ lúc hoàn tất và cấp được thành phẩm.
- Hủy khi người chơi hủy chủ động, rời bàn, gục, chuyển thành Infected, mất kết nối, bàn biến mất hoặc trận kết thúc.
- Đòn đánh trực tiếp/choáng làm gián đoạn. Không dùng mọi thay đổi DamagePercentage làm tín hiệu hủy, vì DOT chảy máu sẽ khiến người cần Medkit không thể chế tạo.
- Nếu nguyên liệu bị dùng/thả trong lúc craft, kiểm tra lại trên Host và hủy khi không còn đủ. Không giữ niềm tin vào số lượng UI đã hiển thị lúc mở bảng.
- Kiểm tra sức chứa sau khi mô phỏng trừ nguyên liệu: một ô vừa được giải phóng có thể chứa thành phẩm.
- Không đủ chỗ sau phép tính trên thì từ chối toàn bộ. Không tự làm rơi thành phẩm xuống đất ở bản đầu.
- Kết thúc thành công chỉ phát một sự kiện, tránh nhân đồ khi nhận lại RPC hoặc nhấn nút nhiều lần.

## Cách tổ chức code dự kiến

| Thành phần | Trách nhiệm |
|---|---|
| CraftingRecipe / CraftingRecipeDatabase | Recipe ID, danh sách itemId + lượng cần, thành phẩm, số lượng, thời gian, loại bàn và điểm cần |
| InventoryManager | CountItem, kiểm tra sức chứa và TryCraft giao dịch nguyên liệu → thành phẩm trên một bản sao 16 ô trước khi áp dụng |
| PlayerCraftingController | Nhận yêu cầu của chủ nhân nhân vật, kiểm tra role/trạng thái, thời gian bằng Fusion TickTimer, hủy/hoàn tất |
| CraftingStationInteractable | Tương tác E, khoảng cách, loại bàn, trạng thái bận và người đang sử dụng |
| CraftingUI | Hiển thị dữ liệu, nguyên liệu còn thiếu và tiến độ; gửi yêu cầu, không tự trừ đồ/cấp đồ |
| Sự kiện ItemCrafted | Ghi nhận nhiệm vụ phụ/thống kê khi Host xác nhận giao dịch thành công |

Giao dịch craft: sao chép dữ liệu ô → đếm nguyên liệu → trừ trên bản sao → thử thêm thành phẩm đúng maxStack → kiểm tra điểm → áp dụng inventory và điểm cùng một lần trên Host. Không có yield/await giữa kiểm tra và commit giao dịch. Nếu một bước không đạt, inventory và điểm giữ nguyên.

RPC craft đặt trên nhân vật có InputAuthority; client chỉ gửi recipeId và bàn mong muốn. Host lấy chi phí/phần thưởng từ database và kiểm tra quyền của người gửi, khoảng cách, vật cản, role, trạng thái và số lượng thật.

## Kết hợp task và quiz

- Chuỗi nhiệm vụ phụ gợi ý: nhặt đủ vật tư → chế tạo Medkit → dùng/cứu đồng đội.
- Dùng sự kiện ItemCrafted để cập nhật mục tiêu này. Không gọi thẳng TaskManager.CompleteTask cho mỗi Medkit vì hiện hàm đó có thể kích hoạt thắng trận.
- Nhiệm vụ sửa máy/mở lối thoát vẫn theo luồng chính đã tích hợp từ Trieu_Add_Task.
- Medkit cơ bản không cần quiz. Vaccine có thể dùng thêm 1 SkillPoint để tận dụng phần quiz hiện có.
- Trước khi bật chi phí điểm cho recipe nâng cao, cần sửa cách cấp điểm: RPC_AddSkillPoint hiện nhận lượng điểm do client gửi. Host phải xác nhận phần thưởng từ kết quả quiz hợp lệ và tránh nhận thưởng lặp; không dùng điểm tự khai làm điều kiện craft.

## Bố trí map và cân bằng

Đặt bàn y tế đầu tiên tại khu dễ nhận diện gần tuyến di chuyển Survivor; vật tư rải qua tủ/phòng bệnh và kho để tạo lý do khám phá. Bắt đầu với tổng vật tư khoảng một Medkit chế tạo được cho mỗi Survivor, rồi đo lại với lượng Medkit nhặt sẵn và độ dài trận. Liều vaccine và ống thuốc kích thích hiếm hơn vật tư Medkit.

Giữ một phần thuốc thành phẩm nhặt sẵn để người chơi mới vẫn có đường cứu nguy. Nguyên liệu và bàn bổ sung lựa chọn chủ động. Chưa thêm respawn nguyên liệu vô hạn hoặc mua nguyên liệu bằng tiền ngoài trận. Tiếng động chế tạo cho Infected có thể bổ sung sau khi vòng lặp cơ bản được kiểm chứng.

## Thứ tự thực hiện sau khi duyệt

1. Sửa nền inventory: đủ 16 ô, đúng stack, đếm/trừ nhiều stack, nhập/giao dịch thất bại không thay đổi dữ liệu.
2. Tạo ba nguyên liệu Medkit, recipe Medkit và prefab bàn y tế; đặt một bộ thử nghiệm trên map.
3. Nối chế tạo do Host quyết định, thời gian, khóa bàn, hủy và cấp đúng thành phẩm đã có.
4. Hoàn thiện UI công thức trong inventory/bàn; kiểm tra input, thông báo lỗi và đồng bộ với client.
5. Nối nhiệm vụ phụ qua sự kiện; sau đó mở rộng Vaccine/Adrenaline và điểm quiz.

## Tiêu chí nghiệm thu

- Đủ công thức Medkit: mất đúng 2 + 1 + 1 vật tư, nhận đúng một item_medkit và dùng được như Medkit nhặt sẵn.
- Nguyên liệu ở nhiều stack hoặc trong bag vẫn được nhận diện đúng.
- Toolbar đầy nhưng bag còn chỗ vẫn nhặt được nguyên liệu. Không vượt maxStack.
- Túi đầy trước craft nhưng trừ vật tư giải phóng đủ chỗ thì craft được; thật sự hết chỗ thì không mất gì.
- Thiếu một nguyên liệu, hủy, bị đánh/gục, đổi role, rời bàn hoặc mất kết nối đều không mất đồ/điểm sai và bàn được giải phóng.
- Hai người tranh cùng bàn và yêu cầu craft lặp không nhân đôi thành phẩm.
- Kết quả đúng khi đảo vai Host/Client; một người chỉ yêu cầu craft cho inventory của mình.
- Thuốc đã craft giữ hành vi chữa bệnh/stamina hiện có; nhiệm vụ máy phát điện và điều kiện thắng không bị tăng bởi craft.

## Kết quả triển khai bản đầu

- Inventory dùng đủ 16 ô, nguyên liệu ưu tiên 12 ô bag; thêm/trừ nhiều stack và craft đều dùng giao dịch nguyên tử.
- Recipe đang chạy: `2 resource_bandage + 1 resource_antiseptic + 1 resource_medical_case -> 1 item_medkit`, thời gian 5 giây, không tốn SkillPoint.
- Chỉ `PlayerRole.Survivor` được mở và sử dụng bàn. DCA, Infected và Survivor đang gục đều bị chặn.
- Host kiểm tra lại role, khoảng cách, vật cản, nguyên liệu, sức chứa và SkillPoint. Yêu cầu lặp khi bàn bận không tạo thêm vật phẩm.
- Craft bị hủy khi rời bàn, gục, đổi role, bị choáng/trúng trạng thái mới, mất nguyên liệu hoặc người chơi biến mất. Nguyên liệu chỉ bị trừ ở tick hoàn tất.
- UI khóa camera/tương tác khi mở, đóng bằng nút × hoặc Escape; input di chuyển/tấn công không truyền vào gameplay trong lúc mở.
- Sự kiện `CraftingEvents.ItemCrafted` đã có để nối nhiệm vụ phụ sau này; chưa gọi `TaskManager.CompleteTask`.

Prefab và dữ liệu:

- `Assets/Prefab/Crafting/MedicalCraftingStation.prefab`
- `Assets/Prefab/Crafting/Resources/BandageBundle.prefab`
- `Assets/Prefab/Crafting/Resources/AntisepticBottle.prefab`
- `Assets/Prefab/Crafting/Resources/EmptyMedicalCase.prefab`
- `Assets/Resources/UI/CraftingUI.prefab`
- `Assets/Prefab/Crafting/Recipes/Recipe_Medkit.asset`
- `Assets/Prefab/Crafting/CraftingRecipeDatabase.asset`

Để thử trên map, kéo từng prefab vào scene hoặc dùng menu **OUTBREAK > Setup > Place Survivor Crafting Test Kit In Open Scene**. Menu đặt một bàn cùng đúng 2 băng gạc, 1 sát khuẩn và 1 hộp rỗng quanh vị trí object đang chọn/Scene View pivot. Sau đó lưu scene để Fusion bake các NetworkObject.

Kiểm thử `SurvivorCraftingIsAtomicAndNetworkAuthoritative` đã chạy qua bằng Fusion Single offline. Kết quả nằm ở `Logs/CraftingTests.xml`. Preview 1080p/720p và prefab 3D nằm trong `Artifacts/Crafting`. Chưa kiểm thử kết nối hai máy Host/Client; bước nghiệm thu cuối vẫn cần đổi bên Host/Client trên map thật.
