# SOFTWARE REQUIREMENTS SPECIFICATION (SRS)
## DỰ ÁN: OUTBREAK – ASYMMETRIC MULTIPLAYER HORROR-SURVIVAL GAME
**Học phần:** Đồ án tốt nghiệp Kỹ sư phần mềm (SU26SE490 / SWP490) – Trường Đại học FPT  
**Phiên bản:** 2.0 (Chuẩn hóa đồng bộ Đơn đăng ký Đề tài Review 2 & GDD v7.1)  
**Ngày phê duyệt:** 21/10/2026  
**Nhóm tác giả:** Lê Đức Triệu, Nguyễn Đình Phúc, Nguyễn Tiến Đạt, Nguyễn Anh Khoa  

---

## 1. Giới thiệu (Introduction)

### 1.1 Mục đích tài liệu (Purpose)
Tài liệu Đặc tả Yêu cầu Phần mềm (SRS) này định nghĩa toàn diện và chi tiết các yêu cầu chức năng (Functional Requirements - FR), yêu cầu phi chức năng (Non-Functional Requirements - NFR), mô hình dữ liệu và các giao diện hệ thống cho dự án trò chơi **OUTBREAK**. Tài liệu là căn cứ kỹ thuật chính thức để nghiệm thu, kiểm thử và chuyển giao sản phẩm cho Hội đồng Đồ án tốt nghiệp Kỹ sư phần mềm (Capstone Project Review 2).

### 1.2 Phạm vi sản phẩm (Scope)
**OUTBREAK** là tựa game multiplayer 3D góc nhìn thứ nhất (First-Person Asymmetrical Survival), xây dựng trên nền tảng **Unity 6** kết hợp mạng xác thực thời gian thực **Photon Fusion 2 (Host Mode)**, hệ thống dịch vụ phụ trợ **ASP.NET Core 8 Web API** và nền tảng cơ sở dữ liệu **Google Cloud Firestore / Firebase Authentication**.

- **Trọng tâm sản phẩm:** Vòng lặp đối kháng sinh tồn bất đối xứng thời gian thực giữa 3 vai trò: **Survivor (Người sống sót)**, **DCA Operator (Đặc nhiệm Kiểm soát Dịch bệnh)** và **Infected (Kẻ nhiễm bệnh)** trong một trận đấu kéo dài tối đa 15 phút tại cơ sở nghiên cứu sinh học bị phong tỏa.
- **Phân định phạm vi rõ ràng (Out-of-Scope Exclusion):**
  - *Không có hệ thống giáo dục lý thuyết độc lập (loại bỏ toàn bộ FR-08 cũ: ngân hàng câu hỏi quiz, knowledge archive, mẹo tải trận).*
  - *Không có cơ chế truy vết tiếp xúc (Contact Tracing) và chính sách quản lý xã hội (Emergency Policies) phức tạp của DCA (loại bỏ FR-04.4, FR-04.5 cũ).*
  - *Không có cơ chế trồng trọt/chăm sóc nông nghiệp dược liệu (loại bỏ hạt giống, tưới tiêu nha đam, bạc hà).*
  - *Không có hệ thống AI Guard vũ trang truy bắt (loại bỏ FSM 4 trạng thái và cảm biến thính giác của AI Guard; các thực thể NPC nếu có chỉ đóng vai trò chướng ngại vật/bổ trợ môi trường).*
  - *Không mô phỏng bạo lực đẫm máu; mọi xung đột kết thúc bằng vô hiệu hóa sinh học, gục ngã (Incapacitated), chuyển hóa phe hoặc sơ tán thành công.*

### 1.3 Thuật ngữ và Từ viết tắt (Definitions & Acronyms)
| Thuật ngữ / Viết tắt | Định nghĩa |
| :--- | :--- |
| **DCA** | Disease Control Agency – Đặc nhiệm hỗ trợ chiến thuật từ xa thông qua thiết bị máy tính bảng, camera quan sát và điều khiển cửa. |
| **Survivor** | Phe Người sống sót tại hiện trường, thực hiện chuỗi nhiệm vụ môi trường và sơ tán. |
| **Infected** | Kẻ mang virus lây nhiễm, săn đuổi và lây truyền mầm bệnh nhằm đồng hóa toàn bộ Survivor. |
| **Host Mode** | Kiến trúc mạng Photon Fusion 2 trong đó một máy đóng vai trò Server có thẩm quyền trạng thái (`StateAuthority`), đồng bộ hóa các biến `[Networked]` và xử lý RPC. |
| **RPC** | Remote Procedure Call – Lệnh gọi thủ tục từ xa giữa Client và Server trong Photon Fusion. |
| **Incapacitated** | Trạng thái bất tỉnh của Survivor khi lượng sát thương/máu cạn kiệt, đếm ngược 30 giây trước khi bị virus chuyển hóa. |
| **Mẫu Vaccine Gốc** | Tên mã `item_vaccine_ultra` (hoặc `item_master_vaccine`), vật phẩm nhiệm vụ duy nhất (non-consumable) tạo ra ở Giai đoạn 3 dùng để sơ tán chiến thắng. |
| **Vắc-xin Hạ Sốt** | Tên mã `item_vaccine_fever`, dược phẩm tiêu hao dùng tức thời để hồi sinh đồng đội gục hoặc hạ sốt lâm sàng. |
| **SRP** | Single Responsibility Principle – Nguyên tắc thiết kế kiến trúc hành vi vật phẩm độc lập qua interface `IItemBehavior`. |

---

## 2. Mô tả tổng quan hệ thống (Overall Description)

### 2.1 Bối cảnh và Mô hình vận hành
Trận đấu diễn ra trong một phiên chơi (Match) khép kín gồm **4 đến 6 người chơi**. Cấu trúc phân vai cố định gồm: **1 DCA Operator**, **1 Infected** và **2 đến 4 Survivor**.

```
                ┌────────────────────────────────────────────────────────┐
                │             Photon Cloud Relay (Asia Region)           │
                └───────────────▲────────────────────────▲───────────────┘
                                │                        │
                       UDP 60-Tick Sync         UDP 60-Tick Sync
                                │                        │
    ┌───────────────────────────▼──────────┐   ┌─────────▼──────────────────────────┐
    │   Host (Unity Client / Server)       │   │   Remote Clients (Unity)           │
    │   - StateAuthority: Physics, Tasks   │   │   - Input Prediction & Rollback    │
    │   - Inventory & Interaction Auth     │   │   - Local Camera & HUD Rendering   │
    │   - Match Flow & Timer FSM           │   │   - Hotbar & Tactical UI Views     │
    └─────────────────────┬────────────────┘   └────────────────────────────────────┘
                          │
                   HTTPS / JSON (REST)
                          │
    ┌─────────────────────▼─────────────────────────────────────────────────┐
    │   Backend ASP.NET Core 8 REST API                                     │
    │   - GET  /api/items/spawn-config (Tải cấu hình phân bố vật phẩm)      │
    │   - POST /api/match/result       (Ghi nhận kết quả trận đấu)         │
    └─────────────────────┬─────────────────────────────────────────────────┘
                          │
                   Firebase Admin SDK
                          │
    ┌─────────────────────▼─────────────────────────────────────────────────┐
    │   Google Cloud Firestore / Firebase Authentication                    │
    │   - Collections: users, match_history, items_config                   │
    └───────────────────────────────────────────────────────────────────────┘
```

### 2.2 Đặc điểm người dùng (User Roles)
- **Survivor:** Người chơi góc nhìn thứ nhất trực tiếp khám phá bản đồ, đối mặt Infected, thu thập tài nguyên, giải 3 cụm câu đố môi trường và mang Mẫu Vaccine Gốc đến Vùng sơ tán.
- **DCA Operator:** Người chơi tác chiến gián tiếp qua Máy tính bảng chiến thuật (`item_dca_tablet`), quan sát hệ thống camera CCTV, đọc thông tin mã hóa từ xa để dẫn đường cho Survivor, điều khiển đóng/mở cửa phân khu để chặn Infected.
- **Infected:** Người chơi đóng vai thể đột biến lây nhiễm, sở hữu tốc độ di chuyển cao, khả năng phát hiện nguồn âm thanh (HUD sóng âm) và sử dụng đòn đánh cận chiến lây nhiễm virus để vô hiệu hóa Survivor.

### 2.3 Giới hạn thiết kế và Công nghệ
- **Engine Client:** Unity 6 LTS (6000.x), Universal Render Pipeline (URP) / High Definition Render Pipeline (HDRP).
- **Mạng đa người chơi:** Photon Fusion 2 SDK, Fixed 60-tick simulation, Host Mode.
- **Backend:** C# .NET 8 Web API, Firebase Authentication JWT Bearer Token, Google Cloud Firestore SDK.
- **Độ phân giải và Nền tảng:** Windows 10/11 x64, bàn phím + chuột tiêu chuẩn.

---

## 3. Yêu cầu chức năng chi tiết (Functional Requirements - FR)

### FR-01: Quản lý sảnh chờ và Kết nối mạng (Lobby & Network Management)
- **Mô tả:** Hệ thống hỗ trợ khởi tạo, tham gia phòng chơi bằng Mã Phòng (Room Code), đồng bộ trạng thái sẵn sàng và thực hiện phân chia vai trò tự động theo quy tắc cố định.
- **Actor:** Người chơi (Host / Client).
- **Chi tiết yêu cầu:**
  - **FR-01.1:** Host tạo phòng thông qua `runner.StartGame(GameMode.Host, SessionName = roomCode)`. Client tham gia thông qua `runner.StartGame(GameMode.Client, SessionName = roomCode)`.
  - **FR-01.2:** Trạng thái sẵn sàng của mỗi người chơi được đồng bộ hóa tức thời qua biến `[Networked] PlayerNetworkState.IsReady`.
  - **FR-01.3:** Khi đủ 4–6 người và 100% người chơi đã Ready, Host (StateAuthority) thực hiện thuật toán phân vai cố định: Đúng 1 DCA Operator, Đúng 1 Infected, các vị trí còn lại (2–4 người) là Survivor.
  - **FR-01.4:** Host gọi `runner.LoadScene()` để chuyển đổi đồng bộ tất cả client vào scene trận đấu bản đồ phòng thí nghiệm.

```gherkin
Scenario: Khởi động trận đấu khi đủ điều kiện sảnh
  Given Sảnh chờ đã kết nối từ 4 đến 6 người chơi hợp lệ
  And Tất cả người chơi đã kích hoạt trạng thái "Sẵn sàng" (IsReady = true)
  When Host nhấn nút "Bắt đầu trận đấu"
  Then Hệ thống phân bổ chính xác 1 vai DCA, 1 vai Infected và phần còn lại là Survivor
  And Host kích hoạt tải scene trận đấu cho toàn bộ client trong vòng không quá 3 giây.
```

---

### FR-02: Cơ chế sinh tồn, Hệ thống kho đồ SRP & Chuỗi Mini-game Môi trường
- **Mô tả:** Cung cấp cơ chế vận động, thanh thể lực, kho đồ 5 ô tuân thủ SRP, quản lý 26 vật phẩm chuẩn và xử lý 3 cụm mini-game giải đố cơ sở vật chất.
- **Actor:** Survivor, Infected (chỉ vận động/tấn công), DCA (vận hành tablet).
- **Chi tiết yêu cầu:**
  - **FR-02.1 (Vận động & Thể lực):** Người chơi di chuyển (Đi bộ: 3.5 m/s, Chạy nước rút: 6.0 m/s, Nhảy). Chạy nước rút tiêu hao 15 Stamina/s; cạn thể lực rơi vào trạng thái Kiệt sức (`NetworkExhausted = true`) và không thể chạy cho đến khi hồi phục tối thiểu 20% thể lực.
  - **FR-02.2 (Kho đồ SRP Hotbar 5 ô):** Người chơi quản lý 5 slot vật phẩm. Các thao tác Nhặt (E), Thả (G), Sử dụng (Chuột trái) đều được ủy quyền và xác thực bởi Host (`NetworkInventoryController`). Mỗi vật phẩm gắn với một `IItemBehavior` độc lập.
  - **FR-02.3 (Danh mục 26 vật phẩm quy chuẩn theo 5 phân hệ):**
    1. *Phân hệ Mục tiêu & Nhiệm vụ:*
       - `item_vaccine_ultra` (Mẫu Vaccine Gốc / Master Vaccine): Vật phẩm mục tiêu duy nhất của trận đấu; **không thể tiêu thụ**; dùng để sơ tán hoặc thanh lọc Infected (≤1.8m).
       - item_document: Tài liệu nghiên cứu y tế phục vụ máy phân tích tài liệu và kích hoạt nhiệm vụ y tế.
       - `item_mg4_formula_frag_1`, `item_mg4_formula_frag_2`, `item_mg4_formula_frag_3`: 3 mảnh công thức nghiên cứu điều chế vắc-xin.
       - `item_mg4_empty_phial`: Ống nghiệm rỗng đặt tại Trạm pha chế.
       - `item_mg4_prepared_vial`: Lọ hóa chất tiền chất điều nhiệt.
    2. *Phân hệ Trang bị chiến thuật:*
       - `item_flashlight`: Đèn pin chiếu sáng định hướng (góc 60°, tầm 18m). Cấp mặc định cho Survivor.
       - `item_dca_tablet`: Máy tính bảng chiến thuật độc quyền cho DCA.
       - `item_radar`: Radar quét phát hiện vị trí sinh học trong bán kính 20m trong 5 giây (hồi chiêu 30s).
       - `item_keycard`: Thẻ từ an ninh mở tủ trang bị hoặc cửa phụ.
    3. *Phân hệ Dược phẩm & Y tế tiêu hao:*
       - `item_vaccine_fever`: Ống tiêm hạ sốt tiêu hao. Hồi sinh đồng đội đang gục tức thì hoặc hồi 30 HP và xóa sốt lâm sàng.
       - `item_medkit`: Hộp sơ cứu hồi 40 HP và 20 Stamina (dùng trong 3.5s).
       - `resource_bandage`: Băng gạc hồi 30 HP và 40 Stamina (dùng trong 1.5s).
       - `item_adrenaline`: Hồi phục toàn bộ Stamina và tăng 35% tốc độ chạy trong 10s.
       - `item_paracetamol`: Giảm 2 bậc sốt lâm sàng, giảm 50% tốc độ tiêu hao Stamina do phơi nhiễm.
       - `item_sedative`: Thuốc an thần giảm 60 điểm cuồng nộ/hoảng loạn, mở rộng 40% vùng QTE.
       - `item_vitamin_c`: Giảm 50% tốc độ tích tụ độc tố trong 180s.
       - `item_strong_heal`: Hồi ngay 70 HP và tái tạo 2 HP/s trong 15s.
    4. *Phân hệ Vũ khí tự vệ & Bảo hộ:*
       - `item_electric_pistol`: Súng điện làm tê liệt Infected trong 4.0 giây. Tiêu hao 1 viên `item_battery`.
       - `item_walking_stick`: Gậy gỗ cận chiến đẩy lùi Infected 3m và gây choáng 0.5s (tiêu hao 35 Stamina, hồi chiêu 1s).
       - `Mask`: Khẩu trang phòng độc giảm 60% tốc độ phơi nhiễm đường hô hấp.
       - `item_gloves`: Găng tay y tế hạn chế phơi nhiễm khi thao tác mẫu bệnh phẩm.
    5. *Phân hệ Vật liệu kỹ thuật & Năng lượng:*
       - `item_energy`: Bình nhiên liệu nạp cho Máy phát điện phụ trợ (cần tối thiểu 2 bình).
       - `item_battery`: Pin cấp năng lượng cho súng điện.
       - `item_scrap_battery`: Pin phế liệu dùng để tái chế linh kiện.
       - `item_scrap_wires`: Cuộn dây điện phục vụ mini-game nối dây EBox/Hộp cầu chì.
       - `item_repair_tool`: Bộ tua vít cơ khí tăng 50% tốc độ thao tác sửa máy phát.
       - `resource_antiseptic`: Dung dịch sát khuẩn bề mặt và nguyên liệu pha chế.
       - `resource_medical_case`: Vỏ hộp y tế rỗng dùng đóng gói Medkit.
       - `item_camera_glass`: Thấu kính sửa chữa camera CCTV bị phá hoại.
       - `item_gold_coin`: Đồng tiền kích hoạt trạm trao đổi tài nguyên tự động.
       - `Core`: Lõi năng lượng dự phòng cấp điện cục bộ cho phân khu.
  - **FR-02.4 (Ba cụm Mini-game giải đố môi trường):**
    - *Mini-game 1 (Máy phát điện & Tủ điện EBox):* Nạp đủ 2 bình `item_energy` và thực hiện mini-game nối 4 cặp dây đúng màu sắc/cực trong EBox để khôi phục nguồn điện cơ sở.
    - *Mini-game 2 (Bàn phím Cửa Kho Mật):* Bàn phím số giải phép tính toán học (cộng, trừ, nhân, chia) qua 3 lượt liên tiếp. Nhập sai bị phạt khóa tạm thời (lockout ngắn), không khóa vĩnh viễn; Survivor nhập đúng các đáp án để mở Cửa Kho Mật.
    - *Mini-game 3 (Trạm pha chế vắc-xin MG4):* Đòi hỏi thu thập đủ 3 mảnh công thức (`frag_1, frag_2, frag_3`), đặt ống nghiệm `item_mg4_empty_phial` và phối trộn đúng thứ tự dung dịch A, B, C để điều chế ra `item_vaccine_ultra`.
  - **FR-02.5 (Cơ chế Gục ngã & Hồi sinh):** Khi HP của Survivor giảm về 0, nhân vật chuyển sang trạng thái bất tỉnh (`IsIncapacitated = true`) và đếm ngược 30 giây. Đồng đội có thể sơ cứu trực tiếp trong 5s hoặc sử dụng ngay `item_vaccine_fever`. Nếu hết 30 giây không được cứu, Survivor bị chuyển hóa hoàn toàn sang phe Infected (`CurrentRole = PlayerRole.Infected`).

```gherkin
Scenario: Nhặt và sử dụng Mẫu Vaccine Gốc (Objective Item)
  Given Survivor đang đứng cách item_vaccine_ultra trong bán kính tương tác 2.0 mét
  And Kho đồ của Survivor còn ít nhất 1 ô trống
  When Survivor nhấn phím tương tác "E"
  Then Host xác nhận trạng thái nhặt thành công, biến item_vaccine_ultra vào Hotbar của người chơi
  And Vật phẩm này không có tùy chọn "Sử dụng để tiêu thụ" (Non-consumable)
  And Nếu Survivor này bị Infected đánh gục ngã, item_vaccine_ultra lập tức tự động rơi ra vị trí mặt đất lân cận.
```

---

### FR-03: Cơ chế Săn đuổi & Lan truyền dịch bệnh của Infected
- **Mô tả:** Cung cấp khả năng di chuyển vượt trội, năng lực tấn công lây nhiễm không gây chết người và hệ thống hiển thị sóng âm định vị con mồi.
- **Actor:** Infected.
- **Chi tiết yêu cầu:**
  - **FR-03.1:** Tốc độ di chuyển cơ bản của Infected cao hơn Survivor 20% (Đi bộ: 4.2 m/s, Chạy: 7.2 m/s), khả năng bật nhảy cao vượt rào chắn.
  - **FR-03.2:** Đòn tấn công cận chiến cự ly ≤ 2.0m kích hoạt `RPC_Infected_SpreadVirus`. Host xác thực khoảng cách, trừ máu của Survivor hoặc kích hoạt trạng thái gục ngã (Incapacitated) nếu máu về 0. Không có yếu tố máu me hay tiêu diệt vĩnh viễn người chơi.
  - **FR-03.3 (HUD Vòng sóng âm tiếng ồn):** Bất kỳ Survivor nào chạy nước rút hoặc thực hiện thao tác hỏng mini-game (QTE fail) trong bán kính 25m sẽ phát tín hiệu `RPC_Infected_NoiseAlert`. Màn hình của Infected sẽ hiển thị vòng tròn cảnh báo trực quan xác định hướng và vị trí phát ra âm thanh.

```gherkin
Scenario: Phát hiện âm thanh bước chạy của Survivor
  Given Người chơi Infected đang tuần tra trong khu vực
  When Một Survivor chạy nước rút (Sprint) cách Infected dưới 25 mét
  Then Màn hình HUD của Infected lập tức hiển thị vòng tròn sóng âm gợn sóng tại vị trí phát ra bước chạy
  And Hiệu ứng sóng âm tồn tại và mờ dần trong thời gian 2.5 giây.
```

---

### FR-04: Bảng điều khiển chiến thuật DCA (DCA Tactical Console)
- **Mô tả:** Cung cấp giao diện màn hình chiến thuật cho DCA Operator để giám sát an ninh cơ sở và điều khiển hạ tầng từ xa hỗ trợ đồng đội.
- **Actor:** DCA Operator.
- **Chi tiết yêu cầu:**
  - **FR-04.1 (Giám sát Camera CCTV):** DCA kích hoạt `item_dca_tablet` để mở giao diện quản sát camera đa điểm. DCA có thể chuyển đổi mượt mà giữa các camera an ninh gắn tại Hành lang, Phòng máy phát, Cửa Kho Mật và Trạm Lab.
  - **FR-04.2 (Điều khiển Cửa từ xa):** DCA có quyền gửi lệnh `RPC_GM_ToggleDoor(doorId)` lên Host để đóng hoặc mở các cánh cửa an ninh có trợ lực. Dùng để mở lối thoát cho Survivor hoặc cô lập tạm thời Infected trong một khoang phòng.
 

```gherkin
Scenario: Đóng cửa an ninh từ xa để cô lập Infected
  Given DCA Operator đang bật giao diện Tactical Tablet
  And Cửa an ninh Door_Lab_02 đang ở trạng thái Mở (IsOpen = true)
  When DCA nhấn nút đóng cửa tương ứng với Door_Lab_02 trên màn hình điều khiển
  Then Host nhận lệnh RPC_GM_ToggleDoor, xác thực quyền DCA và chuyển trạng thái cửa sang Đóng
  And Cửa Door_Lab_02 đóng lại hoàn toàn trong 1.0 giây, ngăn chặn lối di chuyển của Infected.
```

---

### FR-05: Máy trạng thái Tiến trình trận đấu 4 giai đoạn (Match Flow FSM)
- **Mô tả:** Toàn bộ trận đấu được điều khiển bởi một Finite State Machine (FSM) gồm 4 giai đoạn nối tiếp nhau, với tổng thời gian cố định là 15 phút (900 giây).
- **Actor:** Hệ thống Host (StateAuthority).
- **Chi tiết yêu cầu:**
  - **Giai đoạn 1 (Hồi phục Nguồn điện):** Nạp đủ 2 thùng `item_energy` vào Máy phát chính và hoàn tất sửa tủ EBox. Khi hoàn tất, hệ thống điện cơ sở kích hoạt, đèn sáng và mở khóa cửa phân khu cấp 2.
  - **Giai đoạn 2 (Mở Cửa Kho Mật):** Giải đúng các lượt phép tính toán học tại bàn phím số. Khi mở cửa thành công, cho phép tiếp cận 3 Mảnh công thức vắc-xin và nguyên liệu Lab.
  - **Giai đoạn 3 (Pha chế Mẫu Vaccine Gốc):** Đặt hóa chất tiền chất vào Trạm pha chế MG4 và phối trộn đúng tỷ lệ dung dịch A-B-C. Khi pha chế thành công, sinh ra vật phẩm mục tiêu duy nhất: `item_vaccine_ultra`.
  - **Giai đoạn 4 (Sơ tán Khẩn cấp):** Khi `item_vaccine_ultra` xuất hiện, Vùng sơ tán (`ExtractionZone`) tại sân đáp trực thăng được kích hoạt. Người chơi mang `item_vaccine_ultra` phải bước vào vùng sơ tán và duy trì sự hiện diện liên tục trong vòng **20 giây** để hoàn tất tiến độ chuyển giao mẫu.

```mermaid
stateDiagram-v2
    [*] --> Phase1_PowerRestore: Bắt đầu trận đấu (Timer 15:00)
    Phase1_PowerRestore --> Phase2_VaultUnlock: Máy phát nạp đủ nhiên liệu & EBox hoàn thành
    Phase2_VaultUnlock --> Phase3_VaccineSynthesis: Mở Cửa Kho Mật thành công bằng giải phép tính
    Phase3_VaccineSynthesis --> Phase4_Evacuation: Điều chế thành công item_vaccine_ultra
    Phase4_Evacuation --> SurvivorVictory: Giữ Vùng sơ tán đủ 20s cùng Vaccine Gốc
    Phase1_PowerRestore --> InfectedVictory: Toàn bộ Survivor bị chuyển hóa hoặc Hết giờ (15:00)
    Phase2_VaultUnlock --> InfectedVictory: Toàn bộ Survivor bị chuyển hóa hoặc Hết giờ (15:00)
    Phase3_VaccineSynthesis --> InfectedVictory: Toàn bộ Survivor bị chuyển hóa hoặc Hết giờ (15:00)
    Phase4_Evacuation --> InfectedVictory: Toàn bộ Survivor bị chuyển hóa hoặc Hết giờ (15:00)
```

```gherkin
Scenario: Hoàn thành tiến độ sơ tán mẫu vắc-xin
  Given Trận đấu đang ở Giai đoạn 4 (Phase 4 - Evacuation)
  And Một Survivor đang cầm vật phẩm item_vaccine_ultra trong Hotbar
  When Survivor này đứng bên trong Vùng sơ tán (ExtractionZone) liên tục 20 giây
  Then Máy chủ Host xác nhận tiến độ sơ tán đạt 100%
  And Hệ thống công bố kết quả trận đấu: Phe Ngăn Dịch (Survivor & DCA) Chiến Thắng.
```

---

### FR-06: Hệ thống phân phối vật phẩm điều khiển từ xa (Server-Driven Item Spawner)
- **Mô tả:** Cấu hình loại vật phẩm, tọa độ spawn và tỷ lệ rơi ngẫu nhiên được quản lý tập trung từ máy chủ API backend.
- **Actor:** Hệ thống Host (StateAuthority), Backend API.
- **Chi tiết yêu cầu:**
  - **FR-06.1:** Khi load scene trận đấu, Host gửi yêu cầu `GET /api/items/spawn-config` đến Backend API để lấy danh sách cấu hình vật phẩm và vị trí spawn point hợp lệ cho map hiện hành.
  - **FR-06.2:** Host khởi tạo (Spawn) các NetworkObject của vật phẩm tương ứng tại các điểm neo (SpawnPoint) cố định trên bản đồ (bàn thí nghiệm, tủ y tế, kệ kho).
  - **FR-06.3:** Trạng thái nhặt của vật phẩm được đồng bộ hóa tức thời qua thuộc tính `[Networked] Item.IsPickedUp`. Khi nhặt, Mesh Renderer và Collider của vật phẩm lập tức ẩn trên toàn bộ các client.

```gherkin
Scenario: Khởi tạo vật phẩm bản đồ từ cấu hình Backend
  Given Host bắt đầu tải scene bản đồ trận đấu
  When Host gọi thành công API GET /api/items/spawn-config
  Then Máy chủ nhận về danh sách các vật phẩm kèm tỷ lệ spawn tương ứng
  And Host thực hiện spawn các NetworkObject vật phẩm lên đúng tọa độ các SpawnPoint được đăng ký
  And Client khi kết nối vào sẽ nhìn thấy vật phẩm đồng bộ đúng vị trí.
```

---

### FR-07: Xác định kết quả trận đấu và Lưu trữ lịch sử (Match Result & Statistics)
- **Mô tả:** Hệ thống xác định điều kiện thắng/thua rõ ràng, dừng đồng hồ trận đấu, hiển thị màn hình tổng kết và đẩy dữ liệu thống kê lên Backend API lưu vào Firestore.
- **Actor:** Hệ thống Host (StateAuthority), Backend API.
- **Chi tiết yêu cầu:**
  - **FR-07.1 (Điều kiện thắng phe Ngăn Dịch - Survivor & DCA):** Hoàn thành giữ Vùng sơ tán 20 giây cùng `item_vaccine_ultra`, HOẶC sử dụng `item_vaccine_ultra` trực tiếp lên Infected ở cự ly ≤ 1.8m (luật thanh lọc).
  - **FR-07.2 (Điều kiện thắng phe Dịch Bệnh - Infected):** Toàn bộ Survivor bị lây nhiễm chuyển hóa thành Infected, HOẶC đồng hồ đếm ngược 15:00 kết thúc mà phe Ngăn Dịch chưa hoàn tất sơ tán mẫu vắc-xin.
  - **FR-07.3 (Lưu trữ kết quả):** Khi trận kết thúc, Host tự động gửi yêu cầu `POST /api/match/result` với payload JSON gồm: `matchId`, `duration`, `winningFaction`, danh sách người chơi kèm vai trò và trạng thái hoàn thành. Backend lưu thông tin này vào Firestore collection `match_history`.

```gherkin
Scenario: Gửi kết quả trận đấu lên cơ sở dữ liệu
  Given Trận đấu vừa kết thúc với chiến thắng thuộc về phe Survivor
  When Host tính toán tổng kết thông số trận đấu
  Then Host kích hoạt gửi yêu cầu POST /api/match/result lên Backend API
  And Backend xác thực và ghi bản ghi mới vào Firestore collection "match_history" thành công với mã phản hồi HTTP 200 OK.
```

---

## 4. Giao diện hệ thống và Yêu cầu dữ liệu (Interfaces & Data)

### 4.1 Giao diện người dùng (User Interfaces)
- **Lobby UI:** Màn hình tạo phòng, nhập mã phòng, danh sách phòng, nút Sẵn sàng (Ready) và bảng phân bổ vai trò trước khi vào trận.
- **Survivor HUD:** Thanh máu (HP), thanh thể lực (Stamina), Hotbar 5 ô vật phẩm kèm phím tắt 1–5, biểu tượng trạng thái bệnh lý và thanh tiến độ tương tác QTE/Mini-game.
- **DCA Tactical Screen:** Bản đồ mặt bằng cơ sở, danh sách camera CCTV kèm màn hình hiển thị trực tiếp, bảng nút bấm điều khiển trạng thái Cửa an ninh.
- **Infected HUD:** Tốc độ di chuyển, chỉ báo hồi chiêu vuốt cào lây nhiễm, chỉ báo vòng sóng âm tiếng ồn định vị vị trí Survivor.
- **Match Summary Screen:** Màn hình kết quả thông báo phe Thắng/Thua, thời gian thi đấu, danh sách người chơi và nút quay trở về Lobby.

### 4.2 Giao diện phần mềm & Hợp đồng API Backend (RESTful Endpoints)
Hệ thống Backend ASP.NET Core 8 cung cấp các API chuẩn sau, yêu cầu xác thực bằng Firebase ID Token (Bearer Token):

| Phương thức | Đường dẫn API | Mục đích | Dữ liệu đầu vào (Payload) | Mã phản hồi mong đợi |
| :--- | :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/verify` | Xác thực người dùng qua Firebase ID Token | `{"idToken": "string"}` | `200 OK` (thông tin user profile) |
| `GET` | `/api/items/spawn-config` | Truy xuất cấu hình tỷ lệ và vị trí sinh vật phẩm | `mapId` (query param) | `200 OK` (JSON danh sách vật phẩm & vị trí) |
| `POST` | `/api/match/result` | Ghi nhận kết quả trận đấu sau khi kết thúc | JSON `MatchResultDto` | `200 OK` (ghi nhận thành công) |
| `GET` | `/api/match/history` | Xem lịch sử 10 trận đấu gần nhất của người chơi | `uid` (query param) | `200 OK` (mảng lịch sử trận đấu) |

### 4.3 Cấu trúc Cơ sở dữ liệu Cloud Firestore (Data Schema)
Dự án sử dụng cơ sở dữ liệu NoSQL Google Cloud Firestore, cấu trúc gồm 3 collections nghiệp vụ chính:

1. **Collection `users`:**
   - `uid` (string, Primary Key): ID định danh người dùng từ Firebase Auth.
   - `email` (string): Địa chỉ email đăng ký.
   - `displayName` (string): Tên hiển thị của người chơi trong game.
   - `createdAt` (timestamp): Thời điểm tạo tài khoản.
2. **Collection `match_history`:**
   - `matchId` (string, Primary Key): Mã định danh duy nhất của phiên trận đấu.
   - `durationSeconds` (number): Tổng thời lượng trận đấu tính bằng giây.
   - `winningFaction` (string): Phe thắng cuộc (`"Survivor"` hoặc `"Infected"`).
   - `timestamp` (timestamp): Thời gian diễn ra trận đấu.
   - `players` (array of objects): Danh sách người chơi trong trận `[{ uid, role, isEscaped, infectionsCount }]`.
3. **Collection `items_config`:**
   - `itemId` (string, Primary Key): Tên mã định danh của vật phẩm (ví dụ: `item_vaccine_ultra`).
   - `itemType` (string): Phân loại (`"Objective"`, `"Consumable"`, `"Tactical"`, `"Gear"`).
   - `spawnRate` (number): Tỷ lệ xuất hiện ngẫu nhiên (phần trăm).
   - `maxSpawnCount` (number): Số lượng tối đa có thể xuất hiện trong một trận.

---

## 5. Yêu cầu phi chức năng chuẩn hóa (Non-Functional Requirements - NFR)

Mỗi yêu cầu phi chức năng được chuẩn hóa với đầy đủ **Chỉ số (Metric)**, **Ngưỡng dung sai (Threshold)** và **Phương pháp / Công cụ đo kiểm (Measurement Method)**:

### NFR-01: Hiệu năng khung hình Client (Frame Rate Stability)
- **Mô tả:** Đảm bảo trải nghiệm đồ họa 3D mượt mà, không bị giật lag khung hình làm gián đoạn các thao tác QTE và phản xạ trốn chạy.
- **Chỉ số đo lường (Metric):** Số khung hình hiển thị trên mỗi giây (FPS) và thời gian xử lý khung hình (Frame Time).
- **Ngưỡng chấp nhận (Threshold):**
  - Tốc độ khung hình trung bình: $\ge 60\text{ FPS}$ liên tục.
  - Tỷ lệ sụt giảm khung hình sâu ($1\%\text{ Low FPS}$): $\ge 45\text{ FPS}$.
  - Thời gian render khung hình (Frame Time): $\le 16.6\text{ ms}$.
  - *Áp dụng trên cấu hình phần cứng thử nghiệm chuẩn:* CPU Intel Core i5-8400 / AMD Ryzen 5 2600, RAM 8GB, GPU NVIDIA GeForce GTX 1050 Ti 4GB, độ phân giải Full HD (1920x1080).
- **Phương pháp đo kiểm (Measurement Method):** Sử dụng công cụ **Unity Profiler** và **RenderDoc** tích hợp trong Unity Editor/Standalone Build để ghi log FPS trong toàn bộ chu kỳ 15 phút của trận đấu.

### NFR-02: Độ trễ mạng & Đồng bộ hóa xác định (Network Latency & Bandwidth)
- **Mô tả:** Đảm bảo đồng bộ hóa vị trí nhân vật và trạng thái vật phẩm mượt mà trên môi trường Internet.
- **Chỉ số đo lường (Metric):** Tần số mô phỏng tick (`Tick Rate`), độ trễ khứ hồi (`Round Trip Time - RTT / Ping`), tỷ lệ mất gói (`Packet Loss`) và băng thông mạng tiêu thụ trung bình trên mỗi client.
- **Ngưỡng chấp nhận (Threshold):**
  - Tần số tick mạng cố định: Đạt chính xác $60\text{ Ticks/s}$ (Fixed Simulation).
  - Độ trễ mạng khứ hồi (RTT): $\le 100\text{ ms}$ khi kết nối qua cụm máy chủ Photon Cloud khu vực Châu Á (Region Asia - Singapore).
  - Băng thông tải lên / tải xuống: $\le 80\text{ KB/s}$ cho mỗi Client đang hoạt động trong phiên chơi đầy đủ 6 người.
  - Tỷ lệ mất gói tin chấp nhận được trước khi bù trừ độ trễ: $\le 2\%$.
- **Phương pháp đo kiểm (Measurement Method):** Giám sát trực tiếp thông qua công cụ **Photon Fusion Network Stats Monitor** (HUD hiển thị trực quan thông số Ping, In/Out Bandwidth, RTT) được tích hợp trong bản build thử nghiệm.

### NFR-03: Khả năng cấu hình độc lập (Configurability & Decoupling)
- **Mô tả:** Tách biệt toàn bộ dữ liệu cấu hình sinh vật phẩm và thông số cân bằng trò chơi khỏi mã nguồn thực thi, cho phép thay đổi dữ liệu mà không cần biên dịch lại bản build Unity Client.
- **Chỉ số đo lường (Metric):** Khả năng cập nhật thông số tỷ lệ rơi đồ và danh mục vật phẩm thành công từ Cloud Firestore.
- **Ngưỡng chấp nhận (Threshold):** $100\%$ các thông số tỷ lệ xuất hiện vật phẩm (`spawnRate`) và thời lượng hồi chiêu có thể thay đổi trên Firestore console hoặc qua file ScriptableObject bên ngoài mà không cần rebuild lại file thực thi `.exe` của game.
- **Phương pháp đo kiểm (Measurement Method):** Thực hiện thay đổi giá trị `spawnRate` của vật phẩm `item_medkit` từ 15% lên 30% trên Firestore, sau đó khởi động một trận đấu mới và kiểm tra dữ liệu trả về từ API `GET /api/items/spawn-config` để xác minh dữ liệu đã thay đổi chính xác.

### NFR-04: Bảo mật quyền hạn máy chủ & Xác thực API (Security & Authority)
- **Mô tả:** Bảo vệ tính toàn vẹn của trò chơi, ngăn chặn việc can thiệp gian lận vị trí, điểm máu hoặc số lượng vật phẩm từ phía client, đồng thời bảo vệ các điểm cuối API backend.
- **Chỉ số đo lường (Metric):** Tỷ lệ từ chối trạng thái không hợp lệ từ Client và tính hợp lệ của mã thông báo xác thực API.
- **Ngưỡng chấp nhận (Threshold):**
  - $100\%$ các hành động thay đổi kho đồ, nhặt đồ, trừ máu và cập nhật tiến độ giải đố phải do Host (`HasStateAuthority == true`) quyết định và kiểm duyệt. Mọi can thiệp sửa đổi biến trên Client đều bị rollback trong vòng 1 tick simulation.
  - $100\%$ các yêu cầu HTTP gọi đến Backend API (ngoại trừ tài liệu Swagger) phải mang kèm Firebase Bearer ID Token hợp lệ; từ chối và trả về mã lỗi `401 Unauthorized` đối với các request không có token hoặc token giả mạo.
- **Phương pháp đo kiểm (Measurement Method):** Sử dụng công cụ **Postman / OWASP ZAP** gửi các request không mang Bearer Token đến các endpoint backend, kiểm tra mã phản hồi `401 Unauthorized`. Sử dụng công cụ can thiệp bộ nhớ Cheat Engine trên máy Client để chỉnh sửa biến máu và xác minh máy chủ Host tự động hoàn tác (Rollback) lại giá trị hợp lệ.

### NFR-05: Độ tin cậy & Chuyển giao máy chủ (Reliability & Fault Tolerance)
- **Mô tả:** Giữ cho hệ thống ổn định khi gặp sự cố gián đoạn đường truyền hoặc máy chủ Host bị mất kết nối đột ngột giữa trận đấu.
- **Chỉ số đo lường (Metric):** Thời gian chuyển đổi quyền chủ phòng khi Host mất kết nối (`Host Migration Duration - RTO`) và tỷ lệ thành công của việc gửi dữ liệu kết quả trận đấu.
- **Ngưỡng chấp nhận (Threshold):**
  - Khi máy Host bị ngắt kết nối đột ngột, cơ chế Host Migration của Photon Fusion 2 phải chuyển giao quyền StateAuthority sang cho một Client còn lại trong phòng trong thời gian tối đa $\le 5.0\text{ giây}$ mà không làm sập tiến trình game của các người chơi khác.
  - Khi gửi kết quả trận đấu (`POST /api/match/result`), nếu mạng bị chập chờn, client/host phải tự động kích hoạt cơ chế thử lại (Retry) tối đa 3 lần với thuật toán giãn cách lũy thừa (Exponential Backoff: 1s, 2s, 4s) trước khi thông báo lỗi.
- **Phương pháp đo kiểm (Measurement Method):** Tiến hành ngắt kết nối cưỡng bức (Kill process) máy chủ Host trong khi 3 client khác đang chơi, bấm giờ đo thời gian một client được chỉ định làm Host mới tiếp nhận phiên chơi thông qua callback `OnHostMigration` của Photon Fusion.

---

## 6. Ma trận truy vết yêu cầu (Traceability Matrix)

| Mã FR | Nội dung yêu cầu | Tương ứng trong Đơn đăng ký Review 2 | Tương ứng trong GDD v7.1 | Thành phần mã nguồn thực thi |
| :--- | :--- | :--- | :--- | :--- |
| **FR-01** | Quản lý sảnh & kết nối Photon Fusion 2 | FR-01 (Mục 3.2.c) | Section 4.3 & Phụ lục B | `LobbyCoordinator.cs`, `NetworkManager.cs` |
| **FR-02** | Di chuyển, Kho đồ SRP & 3 Mini-game | FR-02.1, FR-02.2, FR-02.3 | Section 6.4 (Items) & Section 4.2 | `PlayerState.cs`, `NetworkInventoryController.cs`, `EBoxInteraction.cs`, `PasswordDoorUI.cs` |
| **FR-03** | Cơ chế săn đuổi & lây nhiễm của Infected | FR-03.1, FR-03.2, FR-03.3 | Section 6.3 (Infected) | `PlayerState.Exposure.cs`, `InfectedNoiseHUD.cs` |
| **FR-04** | Bảng điều khiển chiến thuật DCA | FR-04.1, FR-04.2 | Section 6.2 (DCA) | `DCATabletScreenController.cs`, `BioAutoDoorController.cs` |
| **FR-05** | Máy trạng thái trận đấu 4 giai đoạn | FR-02.3, FR-07.1 | Section 4.1, 4.2 (Match Flow) | `TaskManager.cs`, `TaskManager.Acts.cs` |
| **FR-06** | Phân phối vật phẩm qua Backend API | FR-06.1, FR-06.2 | Section 6.4.1 (Spawn Logic) | `SeedController.cs`, `DatLobbyItemSpawner.cs` |
| **FR-07** | Tổng kết trận & Lưu lịch sử Firestore | FR-07.1, FR-07.2 | Section 5.2 (Result Screen) | `WinScreenUI.cs`, `AdminController.cs` |

---
*Tài liệu Đặc tả Yêu cầu Phần mềm (SRS v2.0) này đã được rà soát và chuẩn hóa đồng bộ 100% với Đơn đăng ký đề tài Capstone Project và Game Design Document v7.1.*
