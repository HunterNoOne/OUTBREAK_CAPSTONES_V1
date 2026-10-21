## DANH SÁCH ĐỀ ÁN TỐT NGHIỆP

Khóa học : Thời gian học : từ tháng 9 năm 2026 đến tháng 3 năm 2027

(*) Nghề nghiệp: Kỹ sư phần mềm Chuyên ngành : Kỹ sư phần mềm

(*) Các loại người lập sổ đăng ký:

Giảng viên

Sinh viên

## 1. Đăng ký thông tin người giám sát (nếu có)

| KHÔNG. | Họ và tên đầy đủ | Điện thoại | E-mail | Tiêu đề |
| --- | --- | --- | --- | --- |
| Người giám sát | Đào Quốc Tuấn |   | tuandq19@fpt.edu.vn |   |

## 2. Thông tin đăng ký dành cho sinh viên (nếu có)

|   | Mã số sinh |   |   | Vai trò |
| --- | --- | --- | --- | --- |
| KHÔNG. Họ và tên đầy đủ | viên | Điện thoại | E-mail | trong |
|   |   |   |   | nhóm |
| 1 Lê Đức Triệu |   | SE171222 0866104676 | TrieuLDSE171222@fpt.edu.vn | Trưởng |
|   |   |   |   | nhóm |
| 2 Nguyễn Tiến Đạt |   | SE181928 0949989214 | Datntse181928@fpt.edu.vn | Thành |
|   |   |   |   | viên |
| 3 Nguyễn Đình Phúc |   | SE181962 0337244845 | Phucndse181962@fpt.edu.vn | Thành |
|   |   |   |   | viên |
| Nguyễn Anh Khoa 4 |   | SE182748 0335962641 | KhoaNASE182748@fpt.edu.vn | Thành |
|   |   |   |   | viên |

## 3. Đăng ký nội dung dự án tốt nghiệp

## (*) 3.1. Tên dự án cuối khóa:

- 3.1.1. Tiếng Anh: OUTBREAK – Trò chơi nhiều người chơi bất đối xứng (Kết hợp giải đố sinh tồn và ngăn chặn dịch bệnh)

- 3.1.2. Vietnamese: OUTBREAK – Trò chơi Nhiều người chơi Bất đối xứng (Kết hợp Giải đố Sinh tồn và Ngăn chặn Dịch bệnh).


## (*) 3.2. Nội dung chính của đề xuất (bao gồm kết quả và sản phẩm bàn giao)

## a) Bối cảnh:

Các trò chơi kinh dị sinh tồn nhiều người chơi bất đối xứng và trò chơi giải đố chiến thuật đã thu hút được sự phổ biến đáng kể trên toàn cầu (ví dụ: Dead by Daylight, Among Us, Pandemic). OUTBREAK được thiết kế dựa trên cấu trúc đa vai trò, trong đó phe Con người (bao gồm những người sống sót trên chiến trường và một đặc nhiệm chiến thuật của Cơ quan Kiểm soát Dịch bệnh (DCA) ngoài chiến trường) và phe Nhiễm bệnh theo đuổi các mục tiêu trái ngược nhau bên trong một cơ sở nghiên cứu sinh học bị cách ly. Những người sống sót phải giải các câu đố môi trường, khôi phục nguồn điện phụ trợ, khử trùng các khu vực nguy hiểm sinh học, thu thập các công thức nghiên cứu bị phân mảnh, tổng hợp vắc-xin chủ lực và thực hiện sơ tán khẩn cấp. Phe Nhiễm bệnh nhằm mục đích lan truyền các chủng virus gây bệnh, làm suy yếu sức chịu đựng của con người và vô hiệu hóa đối thủ. Không có chiến đấu gây chết người—tất cả các cuộc đối đầu đều dẫn đến phơi nhiễm sinh học, vô hiệu hóa tạm thời, cách ly sinh học không gây chết người hoặc sơ tán y tế.

## b) Các giải pháp đề xuất:

Được thiết kế với Unity 6 và Photon Fusion 2 (Chế độ Máy chủ / Chế độ Chia sẻ) để cung cấp mạng đa người chơi thời gian thực có tính xác định, tích hợp với hệ thống phụ trợ API Web ASP.NET Core 8 và Firebase Authentication / Firestore. Dự án giải quyết các thách thức cốt lõi về khoa học máy tính và kỹ thuật phần mềm: đồng bộ hóa trạng thái đa tác nhân độ trễ thấp thông qua các thuộc tính [Mạng] và các cuộc gọi thủ tục từ xa [RPC], dự đoán phía máy khách với bù độ trễ và hoàn tác máy chủ, AI chứa NavMesh có thẩm quyền máy chủ động, kiến trúc phân phối vật phẩm do máy chủ điều khiển từ xa và bộ điều phối hành vi vật phẩm theo Nguyên tắc Trách nhiệm Đơn lẻ (SRP) dạng mô-đun.

## c) Yêu cầu chức năng:

## FR-01: Quản lý sảnh và mạng (Photon Fusion 2)

- FR-01.1: Người chơi tạo hoặc tham gia các phiên chơi bằng cách sử dụng Mã Phòng duy nhất thông qua runner.StartGame(GameMode.Host) hoặc runner.StartGame(GameMode.Client).

- FR-01.2: Trạng thái sẵn sàng của người chơi được đồng bộ hóa trên tất cả các thiết bị được kết nối bằng cách sử dụng [Networked] PlayerNetworkState.IsReady.

- FR-01.3: Máy chủ (StateAuthority) thực hiện việc phân công vai trò theo quy trình (Người sống sót, Người bị nhiễm bệnh, DCA), khởi tạo các đối tượng mạng của người chơi với các socket được chỉ định và đồng bộ hóa quá trình chuyển cảnh thông qua runner.LoadScene().


## FR-02.1: Di chuyÃn và thÃ ch¥t

Hệ thống hỗ trợ người chơi đi bộ, chạy nước rút (Sprint), nhảy vượt chướng ngại vật, tiêu hao thể lực và tự vệ cận chiến. Trạng thái di chuyển, hoạt ảnh và các thông số liên quan được đồng bộ hóa giữa các người chơi thông qua Photon Fusion 2, sử dụng các thành phần mạng phù hợp như `NetworkTransform` và `NetworkAnimator` theo kiến trúc hiện có của dự án.

## FR-02.2: HÇ thÑng qu£n lý kho -Ó, v­t ph©m và c¡ ch¿ t°¡ng tác

1\. Hệ thống quản lý kho đồ (Inventory System)

Hệ thống quản lý vật phẩm theo ô chứa (Slot-based Inventory), với thanh vật phẩm nhanh (Hotbar) gồm 5 ô. Các thao tác nhặt, thả và sử dụng vật phẩm được xử lý thông qua `NetworkInventoryController`, bảo đảm quyền kiểm soát trạng thái mạng theo cơ chế `StateAuthority` của Photon Fusion 2. Mỗi vật phẩm có thể triển khai hành vi riêng thông qua giao diện `IItemBehavior`, tuân thủ nguyên lý trách nhiệm đơn lẻ (Single Responsibility Principle – SRP).

- 2\. Danh mục vật phẩm và chức năng

- 2.1. Trang bị mặc định và thiết bị chiến thuật

- \- Đèn pin (`item_flashlight`): Thiết bị chiếu sáng định hướng, hỗ trợ khám phá khu vực thiếu ánh sáng. Nguồn năng lượng không giới hạn và được cấp cho phe Survivor khi bắt đầu trận đấu.

- \- Máy tính bảng chiến thuật DCA (`item_dca_tablet`): Thiết bị đầu cuối dành riêng cho DCA Operator, hỗ trợ giám sát camera an ninh (CCTV), điều khiển cửa từ xa và quan sát sơ đồ cơ sở.

- \- Radar quét sinh học (`item_radar`): Thiết bị quét phát hiện chuyển động của Survivor và Infected trong phạm vi 20 mét.

- \- Thẻ từ an ninh (`Key`): Vật phẩm hỗ trợ mở các cửa phụ hoặc tủ khóa y tế được trang bị hệ thống xác thực bằng thẻ từ.

## 2.2. Dược phẩm và vật tư y tế tiêu hao

- \- Hộp dụng cụ sơ cứu (`item_medkit`): Hồi phục tức thời 40 HP và 20 điểm thể lực.

- \- Băng cứu thương (`resource_bandage`): Hồi phục 30 HP và 40 điểm thể lực; có thể sử dụng trực tiếp hoặc làm nguyên liệu chế tạo.

- \- Ống tiêm Adrenaline (`item_adrenaline`): Phục hồi toàn bộ thể lực, tăng 35% tốc độ chạy nước rút và duy trì thể lực vô hạn trong 10 giây.

- \- Vỉ thuốc Paracetamol (`item_paracetamol`): Giảm mức độ sốt lâm sàng xuống 2 bậc, ổn định nhịp tim và giảm tốc độ tiêu hao thể lực.

- \- Thuốc an thần (`item_sedative`): Giảm 60 điểm cuồng nộ hoặc hoảng loạn, ổn định tinh thần và tăng 40% vùng thao tác thành công trong mini-game QTE.

- \- Viên tăng cường miễn dịch (`item_vitamin_c`): Giảm 50% tác động của độc tố và mầm bệnh từ môi trường trong 180 giây.

- \- Huyết thanh hồi phục mạnh (`item_strong_heal`): Hồi phục tức thời 70 HP và kích hoạt hiệu ứng tái tạo 2 HP/giây trong 15 giây.


- \- Ống tiêm hạ sốt (`item_vaccine_fever`): Chữa khỏi các cấp độ sốt và hồi phục HP theo cơ chế được thiết kế; đồng thời có thể được sử dụng để sơ cứu đồng đội đang ở trạng thái bất tỉnh (Incapacitated).

- 2.3. Vũ khí tự vệ và trang bị bảo hộ

- \- Súng điện tự vệ (`item_electric_pistol`): Vũ khí tầm xa sử dụng pin năng lượng, tiêu hao 1 đơn vị pin mỗi lần bắn và làm Infected bất động trong 4 giây. - Gậy gỗ cận chiến (`item_walking_stick`): Vũ khí cận chiến có thể tái sử dụng, gây choáng trong 0,5 giây và đẩy lùi Infected trong phạm vi tác động được thiết kế. Mỗi lần sử dụng tiêu hao 35 điểm thể lực và có thời gian hồi chiêu 1 giây. - Khẩu trang phòng độc (`Mask`): Giảm 60% tốc độ tích tụ mầm bệnh lây truyền qua đường hô hấp khi di chuyển trong khu vực ô nhiễm sinh học. - Găng tay y tế (`item_gloves`): Hạn chế nguy cơ phơi nhiễm virus khi tiếp xúc với bề mặt ô nhiễm và thao tác với mẫu bệnh phẩm.

- 2.4. Vật liệu kỹ thuật, năng lượng và công cụ sửa chữa

- \- Nhiên liệu hoặc than năng lượng (`item_energy`): Nguồn năng lượng cần thu thập để vận hành máy phát điện phụ trợ trong giai đoạn 1. - Pin năng lượng (`item_battery`): Nguồn điện cung cấp cho súng điện tự vệ. - Pin phế liệu (`item_scrap_battery`): Pin công nghiệp đã qua sử dụng, dùng làm nguyên liệu tái chế linh kiện điện tử. - Cuộn dây điện cũ (`item_scrap_wires`): Vật liệu đấu nối phục vụ sửa chữa hộp cầu chì và bảng mạch điện. - Bộ tua vít sửa chữa (`item_repair_tool`): Công cụ cơ khí hỗ trợ thao tác sửa chữa máy phát điện và tủ điện. - Dung dịch sát khuẩn (`resource_antiseptic`): Dung môi khử khuẩn bề mặt và nguyên liệu phục vụ tổng hợp vắc-xin. - Hộp dụng cụ y tế rỗng (`resource_medical_case`): Vật liệu đóng gói dùng để chế tạo hộp sơ cứu. - Thấu kính camera (`item_camera_glass`): Linh kiện thay thế phục vụ nhiệm vụ sửa chữa camera an ninh. - Đồng tiền vàng cổ (`item_gold_coin`): Đơn vị trao đổi hiếm dùng để kích hoạt các trạm trao đổi tài nguyên tự động. - Lõi năng lượng (`Core`): Thiết bị cung cấp điện dự phòng cho các khu vực bị mất nguồn điện.

2.5. Vật phẩm nhiệm vụ và mục tiêu chiến thắng

- \- Tài liệu mật mã (`item_document`): Chứa tín hiệu và ký tự mã hóa phục vụ giải đố mở Cửa Kho Mật trong giai đoạn 2. - Các mảnh công thức vắc-xin (`item_mg4_formula_frag_1`, `item_mg4_formula_frag_2`, `item_mg4_formula_frag_3`): Ba mảnh tài liệu nghiên cứu được phân bố trong cơ sở. Người chơi phải thu thập đủ các mảnh để mở khóa công thức tổng

- hợp. - Ống nghiệm rỗng (`item_mg4_empty_phial`) và lọ hóa chất tiền chất (`item_mg4_prepared_vial`): Dụng cụ và hóa chất trung gian phục vụ quá trình pha chế tại trạm thí nghiệm. - Vắc-xin đặc hiệu hoặc siêu cấp (`item_vaccine_ultra`): Vật phẩm mục tiêu được tạo ra tại trạm pha chế trong giai đoạn 3. Vật phẩm không có hành vi tiêu thụ thông thường. Người chơi có thể mang vắc-xin đến vùng sơ tán (`ExtractionZone`)

- và duy trì tiến độ chiếm giữ trong 20 giây để hoàn thành điều kiện chiến thắng, hoặc sử dụng trực tiếp lên Infected trong phạm vi 1,8 mét để thanh lọc mầm bệnh và kết thúc trận đấu, theo luật chiến thắng của trò chơi.

- 2.6. Nguyên liệu sinh học mở rộng


- \- Hạt giống (`item_seed`, `item_seed_aloe`, `item_seed_herb`, `item_seed_mint`): Nguyên liệu đầu vào phục vụ hệ thống trồng trọt hoặc chế tạo.

- \- Mẫu cây thảo dược (`item_plant_aloe`, `item_plant_herb`, `item_plant_mint`): Nguyên liệu sinh học dùng trong các công thức chiết xuất dược liệu.

- \- Mẫu tế bào đột biến (`item_plant_sample`): Mẫu nghiên cứu phục vụ các công thức bào chế nâng cao.

- 3\. Cơ chế sinh vật phẩm và phân bố trong môi trường

- \- Cơ chế sinh vật phẩm: Vật phẩm được bố trí tại các vị trí phù hợp với ngữ cảnh môi trường, chẳng hạn như kệ chứa đồ, tủ y tế và bàn làm việc trong phòng thí nghiệm. Cấu hình sinh vật phẩm được truy xuất thông qua API backend `GET /api/items/spawn-config`.

- \- Phân bố vật phẩm theo độ hiếm:

- \- Phổ thông (60%–70%): Nhiên liệu than, dây điện cũ, pin phế liệu và băng cứu thương.

- \- Trung bình (25%–35%): Pin năng lượng, Paracetamol, dung dịch sát khuẩn và hộp dụng cụ y tế rỗng.

- \- Hiếm (8%–15%): Hộp sơ cứu, khẩu trang, găng tay, thuốc an thần, huyết thanh hồi phục mạnh, gậy gỗ và các mảnh công thức vắc-xin.

- \- Cực hiếm (2%–5%): Súng điện tự vệ, ống tiêm Adrenaline và ống tiêm hạ sốt.

- \- Không sinh ngẫu nhiên: Đèn pin và máy tính bảng DCA được cấp theo vai trò khi bắt đầu trận đấu; vắc-xin đặc hiệu (`item_vaccine_ultra`) chỉ được tạo ra sau khi hoàn thành mini-game pha chế.

Tỷ lệ trên là tỷ lệ phân bố dự kiến theo nhóm độ hiếm; việc triển khai thực tế phụ thuộc vào cấu hình sinh vật phẩm và cơ chế cân bằng của trò chơi.

## FR-02.3: HÇ thÑng mini-game và gi£i ‒Ñ môi tr°Ýng

Trò chơi cung cấp ba giai đoạn nhiệm vụ cốt lõi, yêu cầu người chơi thu thập tài nguyên, tương tác với môi trường và phối hợp giữa các vai trò.

- \- Giai đoạn 1 – Sửa chữa máy phát điện và hộp cầu chì: Người chơi thu thập và nạp đủ nhiên liệu (`item_energy`), thực hiện nối dây đúng cực và điều chỉnh thông số điện áp hoặc tần số theo yêu cầu của mini-game để khôi phục nguồn điện cho cơ sở.

- \- Giai đoạn 2 – Giải mã Cửa Kho Mật: DCA Operator sử dụng hệ thống camera để quan sát tín hiệu hoặc mã Morse. Survivor tại hiện trường tiếp nhận thông tin và nhập mã vào bàn phím để mở cửa khu nghiên cứu chuyên sâu.

- \- Giai đoạn 3 – Pha chế hóa chất: Survivor thu thập các mảnh công thức, đối chiếu manh mối và phối trộn ba mẫu dung dịch A, B, C theo đúng thứ tự để tổng hợp vắc-xin đặc hiệu (`item_vaccine_ultra`).

Các mini-game phải có điều kiện bắt đầu, trạng thái hoàn thành hoặc thất bại và cơ chế phản hồi rõ ràng. Trạng thái nhiệm vụ cần được quản lý nhất quán để tránh lỗi kẹt tiến trình (softlock), đồng thời cho phép người chơi tiếp tục nhiệm vụ khi có đủ điều kiện và tài nguyên cần thiết.

## FR-02.4: C¡ ch¿ b¥t tÉnh và hÓi sinh (Incapacitation & Revive)

- \- Khi HP của Survivor giảm về 0, nhân vật chuyển sang trạng thái bất tỉnh và bắt đầu bộ đếm ngược 30 giây.

- \- Trong thời gian này, đồng đội có thể tiếp cận để thực hiện thao tác sơ cứu hoặc sử dụng ống tiêm hạ sốt (`item_vaccine_fever`) để hồi sinh, nếu đáp ứng điều kiện sử dụng của vật phẩm.


- \- Nếu thời gian đếm ngược kết thúc mà không được hồi sinh, Survivor bị virus chuyển hóa thành Infected và chuyển sang phe Dịch Bệnh.

- \- Hệ thống phải bảo đảm trạng thái bất tỉnh, hồi sinh và chuyển phe được đồng bộ hóa giữa các người chơi, tránh kích hoạt nhiều lần hoặc tạo trạng thái nhân vật không hợp lệ.FR-03: Cơ chế lây nhiễm và lan truyền mầm bệnh

- FR-03.1: Khả năng di chuyển được nâng cao: Sinh vật bị nhiễm bệnh sở hữu vận tốc di chuyển cơ bản cao hơn và khả năng nhảy thẳng đứng cao được cấu hình thông qua ScriptableObjects.

- FR-03.2: Lây truyền mầm bệnh: Các cuộc tấn công tiếp xúc kích hoạt RPC_Infected_SpreadVirus. Máy chủ xác thực ngưỡng khoảng cách, áp dụng các điểm phơi nhiễm hoặc kích hoạt Tình trạng Vô hiệu hóa mà không gây ra cảnh máu me chết người.

- FR-03.3: HUD phát hiện tiếng ồn: Chuyển động nhanh của người sống sót hoặc kiểm tra kỹ năng QTE thất bại sẽ phát tín hiệu RPC_Infected_NoiseAlert, chiếu các vòng tròn trực quan âm thanh lên khung nhìn của người chơi bị nhiễm bệnh.

- FR-04: Hoạt động của Đặc nhiệm Giám sát Chiến thuật (DCA Operator)

- FR-04.1 (Giám sát Camera të xa): DCA sí dång Máy tính b£ng chi¿n thu­t (Tactical Tablet) -Ã quan sát toàn bộ cơ sở thông qua hệ thống camera CCTV thời gian thực, hỗ trợ định vị đồng minh và phát hiện Kẻ nhiễm bệnh.

- FR-04.2 (-iÁu khiÃn C¡ sß h¡ t§ng An ninh): Khóa ho·c mß khóa các cía ng n cách khu vñc të xa thông các lệnh mạng RPC (RPC_GM_ToggleDoor), hỗ trợ mở đường thoát hiểm cho Survivor hoặc cô lập tạm thời Kẻ nhiễm bệnh.

## FR-05: Hệ thống Thực thể Môi trường &Mô-đun AI Hỗ trợ (Environmental NPC / Auxiliary System)

- FR-05.1: Vòng lặp gameplay chính của OUTBREAK tập trung tuyệt đối vào cơ chế đối kháng bất đối xứng thời gian thực giữa 3 vai do người chơi điều khiển: Survivor (Người sống sót) – DCA Operator (Đặc nhiệm điều khiển) – Infected (Thể lây nhiễm).

- FR-05.2: Hệ thống NPC tự hành (dựa trên Unity NavMesh) được định vị là mô-đun bổ trợ môi trường (Auxiliary Environmental System) nhằm phục vụ mục tiêu nghiên cứu và mở rộng sau khi hoàn thiện vòng lặp đối kháng cốt lõi.

- FR-05.3: Phạm vi thử nghiệm của NPC môi trường bao gồm: Khả năng tìm đường tuần tra tự động (Patrol Pathfinding), phát hiện chướng ngại vật động, được đóng gói độc lập để không làm ảnh hưởng đến độ trễ đồng bộ mạng 60-tick của Photon Fusion 2 trong phiên chơi 4–6 người.

## FR-06: Hệ thống tạo vật phẩm do máy chủ điều khiển

- FR-06.1: Khi trận đấu bắt đầu, người chủ trì gọi GET /api/items/spawn-config để truy xuất loại vật phẩm, khu vực phòng được chỉ định và phân bố xác suất từ máy chủ.

- FR-06.2: Máy chủ khởi tạo các đối tượng mạng Item được neo trực tiếp lên các kệ lưu trữ, giá đỡ y tế và bàn trong phòng đã đăng ký trên toàn bản đồ theo cấu hình; Item.IsPickedUp [Networked] đồng bộ hóa trạng thái và loại bỏ lưới hiển thị trên tất cả các máy khách khi nhặt được vật phẩm.

## FR-07: Phối hợp nhóm và phân tích kết quả trận đấu

- FR-07.1: Thỏa thuận và Giải quyết Trận đấu: Xác nhận kết quả trận đấu sau khi sơ tán hoàn toàn, tiêm vắc-xin chính hoặc nhiễm bệnh hoàn toàn trong toàn bộ phe người.

- FR-07.2 (Lưu trữ và Hiển thị thống kê): Khi trận đấu kết thúc, máy chủ gửi dữ liệu thống kê qua POST /api/match/result lên Backend; Client hiển thị màn hình tổng kết trận đấu (Match Summary) gồm các chỉ số phiên chơi, kết hợp hiển thị thông điệp khuyến cáo phòng dịch sinh học.

## d) Các yêu cầu phi chức năng:

- NFR-01: Hiệu năng: Duy trì ≥60 FPS trên cấu hình tiêu chuẩn (Intel Core i5 thế hệ thứ 8, RAM 8 GB, NVIDIA GTX 1050 Ti).

- NFR-02: Đồng bộ hóa xác định: Tốc độ mô phỏng cố định 60 tick thông qua Fusion 2 với tối ưu hóa băng thông dưới 80 KB/s cho mỗi máy khách.


- NFR-03: Tách rời cấu hình: Việc cân bằng vật phẩm và phân phối vật phẩm rơi ra nằm trong các bộ sưu tập Firestore từ xa và Unity ScriptableObjects mà không cần xây dựng lại ứng dụng phía máy khách.

• NFR-04: Bảo mật & Quyền hạn: Kiến trúc quyền hạn máy chủ ngăn chặn việc giả mạo vị trí hoặc kho hàng phía máy khách. Các yêu cầu API yêu cầu xác minh mã thông báo Firebase Bearer.

- NFR-05: Khả năng chịu lỗi: Các giao thức chụp nhanh di chuyển máy chủ hỗ trợ chuyển đổi dự phòng liền mạch khi máy chủ bị ngắt kết nối.

## e) Lý thuyết và thực hành:

- Unity Engine 6 (C#): Kiến trúc cốt lõi của trò chơi, các mô-đun vật phẩm SRP, vật lý, xử lý hậu kỳ và UI Toolkit / UGUI.

- Photon Fusion 2 (Chế độ máy chủ): Mã mạng do máy chủ quản lý 60 tick, các biến trạng thái [Đã kết nối mạng], đường dẫn RPC, dự đoán phía máy khách và Di chuyển máy chủ.

- API REST ASP.NET Core 8: Máy chủ quản lý cấu hình tạo mục, lược đồ và các điểm cuối báo cáo kết quả khớp.

- Firebase Authentication & Cloud Firestore: Xác thực người chơi an toàn và lưu trữ dữ liệu NoSQL lâu dài cho số dư vật phẩm và dữ liệu trò chơi.

- Hệ thống Unity NavMesh: Tìm đường đi cho nhiều tác nhân, tránh chướng ngại vật động, theo dõi dấu vết bước chân và thuật toán FSM cảm biến dành cho AI Guards.

- Các mẫu thiết kế kiến trúc: Nguyên tắc trách nhiệm đơn lẻ (SRP) cho hành vi của các thành phần mô-đun, Máy trạng thái hữu hạn (FSM), Mẫu quan sát viên và Mẫu kho lưu trữ.

## f) Sản phẩm (Kết quả dự kiến):

- Phiên bản game Windows x64 hoàn chỉnh: OUTBREAK với lối chơi bất đối xứng hoàn toàn giữa các phe Survivor, Infected và DCA.

- Lớp mạng tích hợp: Sảnh chờ mã phòng Fusion 2, chuyển động nhân vật qua mạng và đồng bộ hóa tương tác thời gian thực.

- Hệ thống sinh tồn hoàn chỉnh: Các vật phẩm trong kho được tiêu chuẩn hóa, 3 câu đố/trò chơi nhỏ tương tác cốt lõi, công cụ tổng hợp chế tạo và khung trạng thái bệnh lý lâm sàng.

- Bảng điều khiển chiến thuật DCA: Bản đồ tổng quan khu vực, chuyển đổi camera an ninh trực tiếp, điều khiển cửa/nguồn điện từ xa và điều phối bảo vệ.

- Mô-đun bảo vệ AI tự động: Hệ thống bảo vệ ngăn chặn sinh học điều khiển bằng NavMesh với trường nhìn cảm biến, theo dõi dấu chân bằng âm thanh và bắt giữ không gây chết người.

- Dịch vụ Backend ASP.NET Core 8 & Cơ sở dữ liệu Firestore: Các dịch vụ API trực tiếp hỗ trợ cấu hình mặt hàng và báo cáo kết quả khớp.

- Bộ tài liệu kỹ thuật toàn diện: Kiến trúc hệ thống, GDD/SRS, Thông số kỹ thuật giao thức mạng, Hợp đồng API Swagger và Báo cáo thực thi kiểm thử.

## g) Các nhiệm vụ được đề xuất:

- Nhiệm vụ 1: Phân tích yêu cầu hệ thống, thiết kế cân bằng trò chơi, lập đặc tả kiến trúc mạng và thiết lập Firebase/Fusion.

- Nhiệm vụ 2: Hệ thống sảnh chờ Photon Fusion 2, ghép mã phòng, quy trình phân công vai trò và tích hợp Firebase Auth.

- Nhiệm vụ 3: Cơ chế sinh tồn: Di chuyển, sức bền, hệ thống kho đồ, trò chơi nhỏ sửa chữa máy phát điện và vòng lặp hồi phục-bất tỉnh.

- Nhiệm vụ 4: Cơ chế gây bệnh: Tăng cường chuyển động, RPC truyền nhiễm, HUD vòng tiếng ồn âm thanh và diễn tiến tình trạng lâm sàng.

- Nhiệm vụ 5: Bảng điều khiển chiến thuật DCA: Giám sát camera, điều khiển cửa/điện của cơ sở và tích hợp lệnh điều khiển AI Guard.

- Nhiệm vụ 6: Hệ thống bảo vệ AI tự động: Thiết lập tác nhân NavMesh, FSM (Tuần tra, Điều tra, Bắt giữ, Giới hạn), trường nhìn cảm biến, theo dõi dấu vết bước chân và logic súng điện không gây chết người.


- Nhiệm vụ 7: Triển khai hệ thống phụ trợ ASP.NET Core 8: API cấu hình tạo mục, nhập kết quả khớp, tích hợp tài sản bản đồ và tối ưu hóa phía máy khách.

- Nhiệm vụ 8: Kiểm thử tích hợp, phân tích độ trễ mạng, cân bằng trò chơi thông qua ScriptableObjects và tạo bản dựng phát hành.

- Nhiệm vụ 9: Biên soạn tài liệu dự án: Tài liệu kiến trúc, GDD/SRS, đặc tả API Swagger và hướng dẫn sử dụng.

4. Các ý kiến khác (đề xuất tất cả những điều liên quan nếu có):

............................................................................................................................................................

............................................................................................................................................................

............................................................................................................................................................

TP.HCM, ngày 17/08/2026

Người giám sát (nếu có)

Thay mặt cho Cơ quan đăng ký

(Ký tên và họ tên đầy đủ)

(Ký tên và họ tên đầy đủ)
