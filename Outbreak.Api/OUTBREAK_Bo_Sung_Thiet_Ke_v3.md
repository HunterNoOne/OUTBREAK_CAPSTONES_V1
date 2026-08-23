**SU26SE490 · TÀI LIỆU BỔ SUNG THIẾT KẾ**

**OUTBREAK**

_Đào sâu Gameplay · Phân tích Thị trường · Thiết kế Thử thách · Kế hoạch Milestone 1_

Tài liệu này tổng hợp và triển khai chi tiết các góp ý từ buổi họp với giảng viên hướng dẫn, tập trung vào 4 nội dung được nhóm ưu tiên xử lý trước:

- **Mục 2 —** Xác định rõ gameplay chủ đạo của OUTBREAK
- **Mục 3 —** Kiểm tra thị trường, phân tích đối thủ cạnh tranh và định vị sản phẩm
- **Mục 5 —** Giải quyết điểm yếu hình ảnh, làm rõ thử thách gameplay và xây dựng mini-game
- **Mục 9 (Milestone 1) —** Kế hoạch triển khai chi tiết cho giai đoạn nền tảng

Nhóm thực hiện: **Lê Đức Triệu · Nguyễn Đình Phúc · Nguyễn Tiến Đạt · Nguyễn Anh Khoa**

# Mục lục

- Phần 1 — Xác định Gameplay chủ đạo
- Phần 2 — Phân tích Thị trường & Đối thủ cạnh tranh
- Phần 3 — Từ ý tưởng đến lõi Gameplay: Thử thách, Vai trò & Mini-game
- Phần 4 — Milestone 1: Kế hoạch chi tiết
- Phần 5 — Tóm tắt & Bước tiếp theo
- Nguồn tham khảo

# Phần 1 — Xác định Gameplay chủ đạo

_Phản hồi gốc: “Gameplay, xác định rõ (chủ đạo là gì), ví dụ: sinh tồn, hành động, simulation.”_

## **1.1 Tuyên bố Genre**

**Genre chính thức**

OUTBREAK là **Multiplayer Bất đối xứng thể loại Survival-Action (Asymmetric Survival-Action)**, lấy cấu trúc lõi từ dòng game “run – hide – repair – hunt” đã được thị trường kiểm chứng (Dead by Daylight, Identity V), và mở rộng thêm một lớp Chiến lược nhẹ (Light-Strategy) dành riêng cho phe thứ ba — Disease Control Agency (DCA).

## **1.2 Ba lớp Gameplay (Gameplay Pillars)**

Để tránh việc "ý tưởng hay nhưng dàn trải", nhóm phân chia rõ trọng số của từng lớp gameplay — chỉ có MỘT lớp chủ đạo, các lớp còn lại đóng vai trò bổ trợ:

| **Lớp** | **Trọng số** | **Mô tả** | **Áp dụng** |
| --- | --- | --- | --- |
| Pillar 1 — Survival-Action | ~65% (chủ đạo) | Vòng lặp thời gian thực: né tránh, ẩn nấp, thao tác nhanh, phản xạ không gian. Kèm lớp Economy/Reward phụ trợ (Điểm Vắc-xin → gacha/craft vật phẩm tại Tablet & Bàn chế tạo) tái đầu tư ngược vào chính vòng lặp này, không tồn tại như một vòng kinh tế độc lập. | Survivor & Infected |
| Pillar 2 — Light Strategy / Observer | ~20% (bổ trợ) | Ra quyết định từ góc nhìn tổng quan: dashboard, chính sách, điều phối AI. Vận hành theo 2 chế độ: (a) Player-driven — có người chơi thật cầm DCA; (b) Auto-DCA — khi thiếu người, hệ thống rule-based/FSM tự ban hành chính sách theo chu kỳ và điều khiển AI Guard patrol mặc định. | DCA |
| Pillar 3 — Educational Layer | ~10% (xuyên suốt) | Lồng ghép kiến thức y tế công cộng vào chính vòng lặp Action/Strategy, không tách thành mini-mode riêng. | Cả 3 phe |

## **1.3 Điều KHÔNG làm (giới hạn phạm vi)**

Việc giới hạn rõ "không làm gì" quan trọng không kém việc xác định "làm gì" — giúp nhóm tránh lan man kỹ thuật trong thời gian đồ án có hạn:

- **Không phải RTS base-building toàn diện:** DCA chỉ điều phối AI Guard & ban hành chính sách, không xây dựng căn cứ hay quản lý kinh tế.
- **Không phải Visual Novel / Narrative Adventure nặng cốt truyện:** cốt truyện là bối cảnh dẫn dắt, không phải cơ chế chơi chính.
- **Không phải City-builder mô phỏng dịch bệnh:** khác với các game như Infection Free Zone, OUTBREAK không mô phỏng toàn thành phố mà tập trung 1 trận đấu quy mô nhỏ, thời gian thực.
- **Không phải Trivia/Quiz game thuần túy:** quiz chỉ là điểm chạm phụ trợ trong vòng lặp Action, không phải mục tiêu chính.
- **Không phải economy-sim/idle game:** hệ thống Điểm Vắc-xin chỉ là lớp thưởng nằm bên trong Pillar 1, không có vòng lặp cày-tiền tách biệt khỏi trận đấu chính. Gacha chỉ mở cosmetic và vật phẩm hỗ trợ nhẹ (non pay-to-win); vật phẩm ảnh hưởng combat trực tiếp phải kiếm được trong trận.

## **1.4 Vì sao chọn hướng này**

- **Giữ yếu tố “vui” làm gốc:** cấu trúc Action-chase đã được chứng minh gây nghiện qua các sản phẩm hàng đầu thị trường (xem Phần 2).
- **Khả thi kỹ thuật cho quy mô đồ án sinh viên:** không cần hệ thống AI/RTS phức tạp toàn diện, vẫn đảm bảo chiều sâu qua FSM + policy system có giới hạn.
- **Giáo dục không phá vỡ nhịp độ:** lớp giáo dục được thiết kế lồng ghép (embedded), không tạo “mini-game học tập” tách biệt làm gián đoạn trải nghiệm Action.

# Phần 2 — Phân tích Thị trường & Đối thủ cạnh tranh

_Phản hồi gốc: “Kiểm tra thị trường, game nào tương đương gameplay, liệt kê, phân tích điểm mạnh/yếu... chứng minh game có gì để thu hút người chơi.”_

## **2.1 Nhóm đối thủ trực tiếp — cùng thể loại Asymmetric Survival-Action**

| **Game** | **Mô hình** | **Điểm mạnh** | **Điểm yếu** |
| --- | --- | --- | --- |
| Dead by Daylight (2016, Behaviour Interactive) | 1 Killer vs 4 Survivor | Vòng lặp chase–repair gây nghiện; nội dung khổng lồ (killer/survivor đa dạng); cộng đồng & esport lớn. | Vai Killer bị stress cao, cộng đồng đánh giá toxic; không có giá trị giáo dục; DLC/MTX nặng; nội dung máu me không phù hợp môi trường học đường. |
| Identity V (2018, NetEase) | 1 Hunter vs 4 Survivor, nền tảng mobile | Đồ họa gothic đặc trưng, doanh thu gacha cao, cốt truyện phong phú. | Vẫn chỉ 2 phe; monetize gacha nặng; không có lớp giáo dục; hướng đến thẩm mỹ u ám, kém phù hợp lứa tuổi học đường. |
| Left 4 Dead 2 — chế độ Versus (2009, Valve) | 4 Survivor vs 4 Special Infected | Teamwork hai chiều thực sự cân bằng; class Infected đa dạng, sáng tạo. | Đã 15+ năm, ngừng cập nhật nội dung mới; không có phe điều phối thứ 3; bạo lực rõ rệt. |
| Deceit 2 (Automaton) | Innocents vs Infected (ẩn danh tính) | Yếu tố “ai là Infected” tạo social deduction kết hợp FPS action mượt. | Chỉ 2 phe; cộng đồng nhỏ hơn nhiều so với DBD; thiếu lớp nội dung dài hạn. |
| Killer Klowns from Outer Space: The Game (2024, IllFonic) | 3 Klown vs 7 Human | Tỉ lệ 3 vs 7 tạo cảm giác khác biệt; IP điện ảnh nhận diện tốt. | Vẫn là mô hình “nhiều thợ săn vs nhiều con mồi”, không có phe quan sát/điều phối; thiếu nội dung dài hạn sau ra mắt. |
| Propnight (2021 — đã ngừng vận hành) | Prop Hunt lai 4 vs 1 | Ý tưởng lai (hybrid) hấp dẫn ban đầu, thu hút cộng đồng nhanh khi ra mắt. | Bài học thất bại: thiếu chiều sâu hệ thống dài hạn → mất người chơi và đóng cửa chỉ sau khoảng 1–2 năm. |

## **2.2 Nhóm đối thủ gián tiếp — Serious Game / Giáo dục phòng dịch**

| **Sản phẩm** | **Điểm mạnh** | **Điểm yếu** |
| --- | --- | --- |
| “Flattening the Curve” (serious game nghiên cứu, JMIR) | Nội dung học thuật chính xác; được đánh giá tích cực về mức độ học hỏi và hứng thú. | Không phải game 3D; không multiplayer thời gian thực; thiếu yếu tố hồi hộp/giải trí liên tục. |
| Board game “Outbreak!” / “Pandemic” | Hỗ trợ học nhóm hợp tác hiệu quả trong lớp học. | Không phải video game; cần giáo viên điều phối trực tiếp; không chơi online quy mô lớn được. |
| Plague Inc. (mobile, single-player) | Rất nổi tiếng toàn cầu; mô phỏng lây lan dịch hấp dẫn, gây tò mò khoa học. | Người chơi vào vai virus/phản diện (gây tranh cãi định hướng giáo dục); chỉ chơi đơn, không có tương tác xã hội. |
| “COVID-19 – Did You Know?” (mobile quiz) | Tiếp cận hàng chục nghìn lượt truy cập miễn phí. | Hình thức quiz đơn thuần, thiếu vòng lặp gameplay hấp dẫn để giữ chân người chơi lâu dài. |

## **2.3 Khoảng trống thị trường (Market Gap)**

<div class="joplin-table-wrapper"><table><tbody><tr><td><p><strong>Cơ hội của OUTBREAK</strong></p><ul><li>Chưa có sản phẩm nào kết hợp cả ba yếu tố: (a) vòng lặp Action bất đối xứng đã được thị trường kiểm chứng, (b) một phe thứ ba mang tính điều phối/chiến lược thực thụ, và (c) nội dung giáo dục y tế công cộng lồng ghép tự nhiên — trong một sản phẩm 3D multiplayer thời gian thực.</li><li>Các game thương mại (DBD, Identity V) tối ưu cho “vui” nhưng bỏ hoàn toàn giá trị giáo dục, đồng thời nội dung bạo lực không phù hợp môi trường học đường.</li><li>Các serious game về dịch bệnh tối ưu cho “học” nhưng thiếu tính giải trí/hồi hộp thời gian thực, khiến tỉ lệ chơi lại ngoài giờ học bắt buộc rất thấp.</li><li>Mô hình 3 phe với vai trò quan sát/điều phối (như DCA) gần như không tồn tại ở quy mô thương mại — chỉ xuất hiện ở vài dự án indie/thử nghiệm quy mô nhỏ → đây là khoảng trống khác biệt hóa rõ rệt cho OUTBREAK.</li></ul></td></tr></tbody></table></div>

## **2.4 Vì sao người chơi sẽ chọn OUTBREAK**

- **Người chơi giải trí thông thường:** nhận được trải nghiệm chase/hide quen thuộc và đã được chứng minh gây nghiện (như DBD), nhưng nhẹ nhàng hơn — không máu me, phù hợp mọi lứa tuổi — cộng thêm phe thứ 3 tạo biến số chiến lược mới lạ mà các đối thủ chưa khai thác.
- **Giáo viên / nhà trường:** có công cụ giảng dạy phòng chống dịch trực quan và hấp dẫn hơn hẳn slide thuyết trình hay board game, dễ tích hợp vào giờ học Giáo dục Sức khỏe hoặc hoạt động ngoại khóa.
- **Tiềm năng thương mại:** mô hình non-lethal, phù hợp mọi lứa tuổi mở ra khả năng hợp tác B2B với trường học / tổ chức y tế (tương tự các “matrix game” mà chính phủ từng hợp tác phát triển để đào tạo ứng phó dịch bệnh), song song hướng B2C qua skin/cosmetic không phá vỡ cân bằng (non pay-to-win).

## **2.5 Đối tượng người chơi mục tiêu**

| **Nhóm** | **Mô tả** | **Vì sao phù hợp OUTBREAK** |
| --- | --- | --- |
| Chính | Học sinh THPT & sinh viên, 15–22 tuổi | Đã quen thuộc thể loại asymmetric horror-lite, nhưng mong muốn trải nghiệm nhẹ nhàng, mang tính cộng đồng, không bạo lực. |
| Phụ | Giáo viên / nhà trường | Cần công cụ giáo dục sức khỏe cộng đồng tương tác, trực quan hơn tài liệu truyền thống. |
| Mở rộng | Cộng đồng yêu thích social horror-lite | Muốn trải nghiệm hồi hộp nhưng ngại nội dung máu me; phù hợp streamer/gia đình chơi cùng. |

# Phần 3 — Từ ý tưởng đến lõi Gameplay: Thử thách, Vai trò & Mini-game

_Phản hồi gốc: “Điểm yếu về mặt hình ảnh... Yếu tố thử thách là gì, tại sao đi lây nhiễm để làm gì... Định nghĩa công việc cho các role. Xây dựng các mini-game.”_

## **3.1 Vấn đề hình ảnh & hướng khắc phục**

**Thực trạng:** đội hình nhỏ (4 thành viên sinh viên), không có họa sĩ 3D chuyên trách dài hạn → khó cạnh tranh về độ chi tiết đồ họa so với các studio hàng trăm người (Behaviour Interactive, NetEase).

**Hướng khắc phục — Art Direction “Stylized Low-Poly / Flat-Shaded”:**

- Không theo đuổi realism; chọn phong cách low-poly, khối hình đơn giản, bảng màu tương phản cao theo phe — dễ nhận diện (readability) hơn cả nhiều game AAA, đã được chứng minh hiệu quả qua Among Us, Goose Goose Duck, Fall Guys dù đồ họa đơn giản.
- Bù đắp bằng sound design (bước chân, báo động), UI/VFX “juice” (hiệu ứng khi bắt giữ / lây nhiễm / sửa xong máy phát điện), và motif hình ảnh “y tế – hazard” (băng cách ly vàng-đen, biển cảnh báo, dấu thập đỏ) để tạo bản sắc thị giác mạnh mà không cần chi tiết cao.
- Ưu tiên đầu tư silhouette nhân vật rõ ràng hơn là texture chi tiết — đảm bảo người chơi nhận diện phe/đối tượng tức thời từ xa.

## **3.2 Định nghĩa “thử thách vui” (Core Tension) cho từng phe**

**Vì sao Infected cần đi lây nhiễm?**

Về mặt thiết kế, hành động “lây nhiễm” đóng vai trò tương đương “hạ gục” trong các game asymmetric khác — là cột mốc tiến trình (progress marker) tạo áp lực thời gian lên Survivor. Khác biệt quan trọng: mỗi lượt lây nhiễm **không loại người chơi khỏi trận** mà **chuyển hóa họ thành đồng minh mới của Infected** → tạo hiệu ứng “quả cầu tuyết”: Infected yếu ở đầu trận nhưng mạnh dần lên, hình thành nhịp độ căng thẳng tăng dần thay vì tuyến tính — đây chính là nguồn tạo “vui” cốt lõi cho vai này.

| **Phe** | **Thử thách cốt lõi** | **Vì sao “vui”** |
| --- | --- | --- |
| Survivor | Quản lý rủi ro thời gian thực: đánh đổi giữa tốc độ sửa máy và giữ im lặng để tránh bị phát hiện. | Cảm giác adrenaline khi né tránh trong gang tấc; niềm vui hợp tác khi giải cứu đồng đội. |
| Infected | Truy tìm dựa trên giác quan gián tiếp (âm thanh, dấu vết) trong khi chạy đua với đồng hồ đếm ngược của máy phát điện. | Cảm giác “thợ săn”, chiến thuật phục kích, phần thưởng tức thời khi bắt được mục tiêu. |
| DCA | Ra quyết định dưới thông tin không đầy đủ (fog of information) — mỗi chính sách khẩn cấp đều có đánh đổi (VD: Lockdown giảm lây lan nhưng cản trở Survivor di chuyển hợp pháp). | Cảm giác “người chơi cờ” điều phối toàn cục, quyền quyết định thắng-thua từ xa. |

## **3.3 Ma trận công việc theo phe & giai đoạn trận đấu**

Bảng dưới đây định nghĩa rõ “công việc” (nhiệm vụ cụ thể) của từng phe ở mỗi giai đoạn, tránh tình trạng người chơi không biết phải làm gì:

| **Giai đoạn** | **Survivor** | **Infected** | **DCA** |
| --- | --- | --- | --- |
| Lobby | Chọn loadout khởi đầu | Quan sát tổng thể bản đồ | Mở Tactical Dashboard, nắm bố cục camera |
| Early Game | Khám phá bản đồ, nhặt vật phẩm | Do thám, xác định khu vực có Survivor | Quan sát camera, xác định điểm nóng nghi ngờ |
| Mid Game | Sửa máy phát điện (đồng thời kích hoạt trạm khử trùng khu vực), né tránh, hỗ trợ đồng đội | Truy đuổi, lây nhiễm, mở rộng phạm vi kiểm soát | Ban hành chính sách khẩn cấp, điều động AI Guard |
| End Game | Giải cứu đồng đội bất tỉnh; nếu đủ trạm khử trùng đã kích hoạt — chạy đến cửa thoát trước khi hết giờ hoặc bị bắt lại | Chuyển hóa nốt Survivor còn lại, chặn lối thoát | Tổng kết Containment Rate, đánh giá hiệu quả chính sách |

## **3.4 Danh sách Mini-game cụ thể**

| **Mini-game** | **Phe áp dụng** | **Mô tả cơ chế** |
| --- | --- | --- |
| Generator Repair | Survivor | QTE nối dây/canh nhịp (tương tự skill-check trong DBD nhưng đơn giản hoá), đồng bộ RepairProgress qua mạng theo thời gian thực. Mỗi máy sửa xong vừa cộng RepairProgress vừa kích hoạt 1 trạm khử trùng khu vực (giảm tốc Infected quanh đó); đủ số máy theo ngưỡng (3/4/5/6 tuỳ số Survivor) sẽ mở khoá cửa thoát — Survivor phải chạy đến và thoát qua cửa trong thời gian còn lại mới tính thắng. |
| Educational Quiz | Survivor / Infected (khi tương tác Knowledge Archive) | Câu hỏi trắc nghiệm nhanh xuất hiện tại điểm tương tác; trả lời đúng nhận buff tạm thời (VD: Repair Speed). |
| Contact Tracing | DCA | Ghép nối dấu vết di chuyển nghi nhiễm trên bảng dashboard bằng thao tác kéo-thả theo mốc thời gian. |
| Vaccine Synthesis (đề xuất mở rộng) | Survivor (hợp tác) | Thu thập nguyên liệu rải rác trên bản đồ + hoàn thành mini-game pha chế để tạo Vaccine Item, thay vì vật phẩm có sẵn — tăng chiều sâu hợp tác nhóm. |

# Phần 4 — Milestone 1: Kế hoạch chi tiết

_Phản hồi gốc: “Chia theo milestone, các task trong dự án, category, thời gian, ai làm, task lệ thuộc vào task nào; define art style cụ thể.”_

## **4.1 Mục tiêu Milestone 1**

**Milestone 1 — Tuần 1–2 (Giai đoạn 0: Nền tảng)**

Xây dựng xong khung kỹ thuật tối thiểu để 2+ người chơi có thể kết nối vào cùng một phòng, di chuyển đồng bộ và đăng nhập tài khoản — song song với việc chốt định hướng mỹ thuật và bản vẽ sơ bộ cho 3 phe và bản đồ.

## **4.2 Definition of Done**

- 2 client Windows kết nối thành công vào cùng 1 Room qua Photon Fusion 2 bằng Room Code.
- Player di chuyển được đồng bộ hoá real-time giữa các client (RPC / \[Networked\] hoạt động đúng).
- Đăng nhập / đăng ký qua Firebase Auth hoạt động, trả về xác thực hợp lệ tới endpoint /api/auth/verify.
- Art Style Guide hoàn chỉnh: bảng màu 3 phe, 3 concept silhouette nhân vật, 1 mood board bản đồ.
- Layout tổng thể bản đồ (wireframe) được cả nhóm thống nhất và duyệt.
- Nhân vật điều khiển được đầy đủ Walk/Run/Crouch/Jump + nhặt vật phẩm (local), đã đồng bộ qua mạng giữa 2 client (GP-1→8 hoàn tất).

## **4.3 Art Style Guide — định nghĩa phong cách mỹ thuật**

| **Hạng mục** | **Định nghĩa** |
| --- | --- |
| Phong cách tổng thể | Stylized Low-Poly, flat-shading; tỉ lệ nhân vật hơi cách điệu (chibi-lite, không tả thực hoàn toàn) để dễ tối ưu hiệu năng & rigging. |
| Bảng màu theo phe | Survivor = cam đất (#E08E45) · Infected = đỏ báo động (#D64550) · DCA = xanh teal y tế (#2A9D8F) · nền trung tính xám-xanh tối. |
| Motif xuyên suốt | Băng cảnh báo vàng-đen, biển hazard, dấu thập đỏ y tế — xuất hiện trên UI, vật phẩm, bảng chỉ dẫn trong bản đồ. |
| Tài liệu bàn giao | 1 file Style Guide (PDF/Figma) gồm bảng màu, 3 silhouette nhân vật, 3 bộ palette UI theo phe. |

## **4.4 Bảng Task chi tiết Milestone 1**

_Nguồn: bảng phân công Track thực tế của nhóm (file Phân công)._

| **Mã** | **Công việc** | **Track** | **Người phụ trách** | **Tuần** | **Phụ thuộc** |
| --- | --- | --- | --- | --- | --- |
| NET-1 | Thiết lập Photon Fusion 2 App ID, cấu hình project settings. | Network | Thành viên A | 1   | — (không phụ thuộc) |
| NET-2 | Dựng khung RPC & \[Networked\] properties cho PlayerNetworkState. | Network | Thành viên A | 1   | NET-1 |
| NET-3 | Lobby: tạo/tham gia phòng qua Room Code, đồng bộ Ready State. | Network | Thành viên A | 2   | NET-2 |
| NET-4 | Host phân vai (Survivor/Infected/DCA), spawn NetworkObject, LoadScene(). | Network | Thành viên A | 2   | NET-3 |
| NET-5 | Tích hợp Firebase Auth + endpoint /api/auth/verify. | Network | Thành viên A | 2   | NET-1 (song song NET-2/3) |
| ART-0.1 | Thu thập tham khảo (mood board phong cách sci-fi y tế). | Mỹ thuật | Thành viên B & C | 1   | —   |
| ART-0.2 | Chốt bảng màu 3 phe (mã hex cụ thể). | Mỹ thuật | Thành viên B & C | 1   | ART-0.1 |
| ART-0.3 | Vẽ silhouette concept 3 phe (rough shape, độ dễ nhận diện). | Mỹ thuật | Thành viên B & C | 1   | ART-0.1 |
| ART-0.4 | Đóng gói Style Guide (file bàn giao PDF/Figma). | Mỹ thuật | Thành viên B & C | 1   | ART-0.2, ART-0.3 |
| MAP-1.1 | Liệt kê danh sách khu vực bản đồ (lối vào, phòng máy phát điện, khu y tế, lối thoát) theo GDD. | Bản đồ | Thành viên B | 1   | ART-0.4 |
| MAP-1.2 | Vẽ bubble diagram nối các khu vực (layout 2D top-down). | Bản đồ | Thành viên B | 1   | MAP-1.1 |
| MAP-1.3 | Duyệt layout với cả nhóm, chốt kích thước tổng thể bản đồ. | Bản đồ | Thành viên B | 2   | MAP-1.2 |
| MAP-2.1 | Greybox block hành lang & phòng chính (ProBuilder placeholder). | Bản đồ | Thành viên B | 2   | MAP-1.3 |
| MAP-2.2 | Bake NavMesh thử nghiệm cho AI Guard. | Bản đồ | Thành viên B | 2   | MAP-2.1 |
| MAP-2.3 | Đặt Spawn Point (player, item, generator). | Bản đồ | Thành viên B | 2   | MAP-2.1 |
| CHAR-1.1 | Block hình khối Survivor (tỉ lệ, silhouette 3D hoá). | Nhân vật | Thành viên C | 1   | ART-0.3 |
| CHAR-1.2 | Rig cơ bản Survivor (bone đơn giản để test animation). | Nhân vật | Thành viên C | 2   | CHAR-1.1 |
| CHAR-2.1 | Block hình khối Infected. | Nhân vật | Thành viên C | 1   | ART-0.3 |
| CHAR-2.2 | Rig cơ bản Infected. | Nhân vật | Thành viên C | 2   | CHAR-2.1 |
| CHAR-3.1 | Block hình khối DCA & AI Guard. | Nhân vật | Thành viên C | 1   | ART-0.3 |
| CHAR-3.2 | Rig cơ bản DCA & AI Guard. | Nhân vật | Thành viên C | 2   | CHAR-3.1 |
| GP-1 | Base Character Controller: input WASD, CharacterController, ground detection, di chuyển local (chưa network). | Lập trình NV | Thành viên D | 1   | — (song song NET-1) |
| GP-2 | Walk/Run + Stamina: giữ Shift tăng tốc, thanh Stamina giảm/hồi, khoá Run khi hết Stamina. | Lập trình NV | Thành viên D | 1–2 | GP-1 |
| GP-3 | Crouch: đổi chiều cao Collider, giảm tốc độ, giảm bán kính bị Infected phát hiện. | Lập trình NV | Thành viên D | 2   | GP-1 |
| GP-4 | Jump / Enhanced Jump: nhảy cơ bản Survivor, nhảy cao hơn cho Infected (theo FR-03.1). | Lập trình NV | Thành viên D | 2   | GP-1 |
| GP-5 | Animator Blend Tree: nối Idle/Walk/Run/Crouch vào Animator, đồng bộ tham số tốc độ. | Lập trình NV | Thành viên D | 2   | GP-2, GP-3 |
| GP-6 | Network hoá di chuyển: gắn GP-1→5 vào NetworkTransform/NetworkAnimator, bật client-side prediction + rollback. | Lập trình NV | Thành viên D | 2   | GP-1→5, NET-2 |
| GP-7 | Item Pickup: vùng trigger phát hiện vật phẩm, prompt "Giữ E để nhặt", cộng vào Inventory0/1. | Lập trình NV | Thành viên D | 2   | GP-1, NET-2 |
| GP-8 | Interaction base: interface IInteractable dùng chung cho nhặt đồ / sửa máy / mở cửa (nền cho Milestone 2). | Lập trình NV | Thành viên D | 2   | GP-1 |

_\* Bảng đã chia nhỏ tới mức 1 hành vi/1-2 ngày công theo góp ý mentor. ART-0 là track khởi động sớm nhất (không phụ thuộc Network). Track GP (Lập trình Nhân vật) giao cho Thành viên D (trước đây chưa có track trong M1) và chỉ khoá cứng vào Network duy nhất ở bước GP-6. MAP-2.x/CHAR-x.2 tiếp tục kéo dài sang Milestone 2 (Tuần 3–4) nếu chưa xong._

## **4.5 Sơ đồ phụ thuộc Task (Dependency Flow)**

**Luồng phụ thuộc chính**

**Track Network:** NET-1 → NET-2 → NET-3 → NET-4

NET-1 → NET-5 (song song, không chặn NET-2/3/4)

**Track Mỹ thuật:** ART-0.4 → MAP-1.1 → MAP-1.2 → MAP-1.3 → MAP-2.1 → MAP-2.2 / MAP-2.3

ART-0.3 → CHAR-1.1→1.2 / CHAR-2.1→2.2 / CHAR-3.1→3.2 (chạy song song)

**Track Lập trình Nhân vật:** GP-1 → GP-2 / GP-3 / GP-4 (chạy song song) → GP-5

GP-1→5 + NET-2 → GP-6 (điểm nối chéo Network × Gameplay)

GP-1 + NET-2 → GP-7 → GP-8

## **4.6 Rủi ro & Ghi chú**

- **NET-1 là điểm nghẽn (single point of failure) của toàn track Network:** nếu chậm sẽ kéo lùi cả Module Coding ở Giai đoạn 1 → cần ưu tiên cao nhất trong tuần đầu tiên.
- **Track Bản đồ & Nhân vật không phụ thuộc Network:** có thể khởi động ngay từ ngày 1, tận dụng tối đa thời gian thay vì chờ hạ tầng mạng hoàn thiện.
- **Đề xuất bổ sung ART-0 vào đầu Tuần 1:** hiện chưa có trong bảng phân công gốc, nhưng cần thiết để tránh CHAR/MAP phát triển lệch hướng thẩm mỹ, phải làm lại ở giai đoạn sau.
- **Track Lập trình Nhân vật (GP) là track mới, giao cho Thành viên D:** GP-1→5 hoàn toàn độc lập với Network nên có thể bắt đầu ngay Ngày 1; chỉ riêng GP-6 (network hoá di chuyển) phải chờ NET-2 xong — nếu NET-2 trễ, cần ưu tiên Thành viên A hỗ trợ chốt NET-2 trước để không chặn GP-6.

# Phần 5 — Tóm tắt & Bước tiếp theo

## **5.1 Đã chốt trong tài liệu này**

- Genre chủ đạo: Asymmetric Survival-Action, với 3 lớp gameplay rõ trọng số (Action 70% – Strategy 20% – Educational 10%).
- Định vị thị trường: khoảng trống giữa game giải trí thương mại (thiếu giáo dục) và serious game giáo dục (thiếu giải trí) — OUTBREAK lấp đầy khoảng trống này.
- Thử thách cốt lõi & lý do “vui” cho từng phe, cùng ma trận công việc theo giai đoạn trận đấu.
- 4 mini-game cụ thể (Generator Repair, Educational Quiz, Contact Tracing, Vaccine Synthesis).
- Art Style Guide và bảng Task chi tiết cho Milestone 1, kèm sơ đồ phụ thuộc.

## **5.2 Còn lại — đề xuất xử lý ở tài liệu / buổi họp tiếp theo**

- **Mục 1 —** Cốt truyện dẫn dắt: xây dựng ngữ cảnh vì sao dịch bệnh bùng phát tại địa điểm trong game.
- **Mục 4 —** Chuyển từ ý tưởng (vỏ) sang lõi kỹ thuật sâu hơn: chi tiết hoá các hệ thống đã nêu ở Mục 5 thành pseudocode/flowchart kỹ thuật.
- **Mục 6–7 —** Trình bày kỹ thuật AI (truyền thống: FSM/NavMesh; hiện đại: khả năng tự điều chỉnh độ khó) cho giảng viên, kèm ứng dụng cụ thể vào mini-game và bản đồ. Auto-DCA (Pillar 2, chế độ b) là ví dụ minh hoạ cụ thể cho AI truyền thống (rule-based/FSM) sẽ trình bày ở Mục 6-7.
- **Mục 8 —** Thiết kế FE/BE quản lý user, item mặc định và item trả phí, cân nhắc cơ chế gacha cho vật phẩm cosmetic.

# Nguồn tham khảo

_Danh sách nguồn được sử dụng để phân tích thị trường ở Phần 2 (đã diễn giải lại theo ngôn ngữ của nhóm, không sao chép nguyên văn)._

- Wikipedia — Dead by Daylight, Identity V, Propnight, Killer Klowns from Outer Space: The Game.
- Digital Trends — “The best asymmetrical multiplayer games”.
- Gamepressure — “Asymmetrical Multiplayer Games” (Deceit 2 và các tựa game liên quan).
- JMIR Serious Games / PMC — “Serious Game Development for Public Health: Participatory Design Approach to COVID-19 Quarantine Policy Education” (Flattening the Curve).
- Journal of Microbiology & Biology Education — “Outbreak! an Online Board Game That Fosters Collaborative Learning of Viral Diseases”.
- PubMed — “A Mobile Serious Game About the Pandemic (COVID-19 – Did You Know?)”.