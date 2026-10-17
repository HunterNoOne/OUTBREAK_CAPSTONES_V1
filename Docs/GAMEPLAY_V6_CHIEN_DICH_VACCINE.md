# OUTBREAK — Gameplay 6.0: “Chiến Dịch Vaccine”

> **Bản chốt.** Tài liệu này gộp: bản PDF *Gameplay Loop 5.0* của nhóm, tài liệu `GAMEPLAY_V5_CHIEN_DICH_VACCINE.md`, GDD v2, tài liệu Bổ Sung Thiết Kế v3, và **đối chiếu từng mục với code hiện tại** trên nhánh `Phuc-Infected-Version2`.
> Khi tài liệu này mâu thuẫn với bản cũ, **lấy bản này**.
>
> Map: `Map_bio_1` (Viện Nghiên Cứu BSL-4) · Người chơi: 4–6 · Thời lượng: 15 phút · 2 đội, 3 vai.

---

## 0. Thay đổi so với 5.0 (đọc trước)

| # | Bản 5.0 (PDF) ghi | 6.0 sửa thành | Lý do |
|---|---|---|---|
| 1 | Infected Tier 1 “tốc độ cao”, săn theo **Noise HUD** | Infected **khởi đầu yếu**. Nội tại là **Khứu Giác: theo dấu chân**. Noise chỉ là **tín hiệu sự kiện** (máy phát, báo động) | Đúng với hệ Infected nhóm đang xây (`InfectedEvolutionTable`, dấu chân trong `Player_Feedback_Upgrade.md`) |
| 2 | “Tier 1/2/3” | Dùng đúng **4 cấp trong code**: Mới Thức Tỉnh → Thích Nghi → Biến Dị → Chủng Trội | Tránh lệch tên giữa tài liệu và game |
| 3 | Lên tier theo “nhận EXP” chung chung | **Kinh tế EXP cụ thể** + **mở khoá cấp theo Giai đoạn** thay cho mốc phút 7/13 | Mốc phút 13 có thể rơi **sau** khi trận đã kết thúc, nên Chủng Trội không bao giờ xuất hiện |
| 4 | Infected “phá trạm pha chế” | Đúng ý, nhưng **code hiện tại cho DCA phá trạm**, Infected không tương tác được với trạm | Phải sửa code (xem Mục 10, lỗi C3) |
| 5 | Sơ tán: “giữ vùng 20s để trực thăng đón” | Giữ, và **làm rõ ý nghĩa**: *khử khuẩn trước khi rời vùng dịch + chuyển mẫu ra cộng đồng*. Thêm luật **mức phơi nhiễm làm chậm khử khuẩn** | Thầy hỏi “sơ tán để làm gì”, giờ có câu trả lời gắn với y tế công cộng (Mục 8) |
| 6 | Vaccine = vật phẩm “Ống Tiêm Vaccine Hạ Sốt” | Tách thành **Mẫu Vaccine Gốc**: không dùng được, chỉ mang và chuyền | Item hiện tại *dùng được*. Người cầm lỡ tiêm là mất Vaccine và trận bị kẹt |
| 7 | DCA “hỗ trợ định vị bãi đáp” (mơ hồ) | DCA **chọn 1 trong 2 bãi đáp** khi bắt đầu Sơ tán | Biến dòng mô tả thành một **quyết định chiến thuật** thật |
| 8 | Generator Puzzle 2 bước | **Giữ** (nhóm đã chốt), thêm **đặc tả** để làm vừa sức | Đây là minigame mới duy nhất của 6.0 |
| 9 | GDD: DCA là phe thứ 3, thắng theo Containment Rate | DCA **thắng cùng Survivor** | Đã thống nhất. **Phải cập nhật lại GDD/SRS** để hội đồng không thấy 2 tài liệu nói ngược nhau |

---

## 1. Một đoạn để nói với thầy cô

> **OUTBREAK** mô phỏng 15 phút đầu tiên của một vụ rò rỉ virus tại viện nghiên cứu sinh học cấp 4 đã bị phong toả.
> **Đội Ngăn Dịch** gồm Survivor (nhân viên chưa nhiễm) và DCA (chỉ huy kiểm soát dịch). Họ phải **khôi phục chuỗi lạnh, truy vết hồ sơ dịch tễ, điều chế Mẫu Vaccine Gốc, khử khuẩn và chuyển mẫu ra ngoài** để cộng đồng bên ngoài được bảo vệ.
> **Đội Dịch Bệnh** (Infected) là hiện thân của virus. Họ lần theo dấu vết, gây bệnh, lây lan và **mạnh dần** khi đội Ngăn Dịch chậm trễ.
> Mọi hành động trong game ứng với một hành động phòng dịch có thật: bảo hộ, khử khuẩn, truy vết, cách ly, điều trị sớm, phát triển vaccine. Người chơi **học bằng cách làm**, và hệ thống **đo được** mức hiểu biết trước và sau trận.

---

## 2. Bối cảnh & cốt truyện tối giản

- **Viện BSL-4** đang nghiên cứu chủng virus mới. Một sự cố làm **lưới điện sập**: tủ lạnh bảo quản mẫu, cửa áp lực âm và camera đều ngưng hoạt động. Virus thoát ra ngoài.
- Chính quyền **phong toả cả khu (cordon sanitaire)**. Không ai được ra ngoài trừ khi đã khử khuẩn.
- Viện từng có **công thức vaccine** nhưng tài liệu bị **chia ra 3 phiếu**. Phiếu thứ 3 nằm trong **Kho Mật**, cửa khoá bằng mã trong **hồ sơ dịch tễ**.
- Một trực thăng y tế sẽ chờ ở **bãi đáp** để đưa **Mẫu Vaccine Gốc** tới nhà máy sản xuất hàng loạt.
- **Thắng = cộng đồng bên ngoài có vaccine.** Survivor không cần ai cũng thoát. Chỉ cần mẫu đến được bãi đáp. Đây là thông điệp **hy sinh vì cộng đồng**.

---

## 3. Phe, vai, thắng/thua

| Đội | Vai | Số lượng | Thắng khi |
|---|---|---|---|
| **Ngăn Dịch** | Survivor | còn lại (2–3) | Một Survivor **cầm Mẫu Vaccine Gốc** **khử khuẩn xong** tại bãi đáp (tiến độ đạt 100%) |
|  | DCA | 1 | Thắng cùng Survivor |
| **Dịch Bệnh** | Infected | 1–2 | (a) **Không còn Survivor nào đứng được** (tất cả gục hoặc đã chuyển hoá), **hoặc** (b) **hết 15:00** |

- **Hiệp phụ:** hết giờ mà vẫn có người đang khử khuẩn thì trận kéo dài tới khi vùng trống (đã code).
- **Chuyển hoá:** Survivor gục quá thời gian thì thành Infected và chơi tiếp (đã code trong `PlayerState.Role`).
- **Số vai** theo `RoleAssigner`: 4 người = 1 DCA, 1 Infected, 2 Survivor · 5 người = 1, 2, 2 · 6 người = 1, 2, 3.

**Vì sao DCA thắng cùng Survivor (chốt):** chủ đề là *kiểm soát dịch* và *ý thức cộng đồng*. Cơ quan y tế và người dân **cùng một phía** chống lại dịch bệnh. Vì thế các mâu thuẫn kiểu “DCA phá trạm vaccine” hay “AI Guard bắt cả Survivor” **phải được sửa** (Mục 10). DCA vẫn có quyết định khó, nhưng dưới dạng **đánh đổi** chứ không phải phản bội: khoá cửa chặn được Infected nhưng cũng chặn Survivor, còn cách ly người phơi nhiễm thì giảm lây lan nhưng mất một người làm task.

---

## 4. Infected: theo đúng hệ nhóm đang xây

### 4.1 Nội tại & kỹ năng (đã có trong code)

| Loại | Tên | Cơ chế | Ý nghĩa y tế |
|---|---|---|---|
| **Nội tại** | **Khứu Giác** | Thấy **dấu chân mờ dần** của Survivor (8 giây). Có thể **khoá theo dấu một mục tiêu**. Bán kính phụ thuộc loadout (35–45m) | Virus “bám” theo **dấu vết tiếp xúc** |
| Nội tại | **Đánh hơi (E)** | Viền sáng người chơi trong bán kính trong vài giây, có hồi chiêu | — |
| Đòn | **Cắn** (chuột trái) | Gây sát thương + bệnh. Mỗi phát cắn trúng +8 EXP | Lây qua tiếp xúc gần |
| Skill | **Cơn Sốt** | Bắn đạn, gây Sốt (hao stamina) | Triệu chứng sốt |
| Skill | **Ủ Bệnh** | Để lại **vệt lây nhiễm** trên đường đi. Survivor đứng lên thì **tăng mức phơi nhiễm** | **Bề mặt nhiễm khuẩn**, thời gian ủ bệnh |
| Skill | **Tê Liệt** | Cú cắn kế tiếp gây chậm | — |
| Tối thượng | **Bùng Phát** | 8 giây: +25% tốc độ, +15% sát thương, kháng đẩy | **Bùng phát dịch** |

> **Thống nhất cách gọi:** nội tại săn mồi là **Khứu Giác (dấu chân)**. Vòng sóng âm thanh (`NoiseManager`) **không phải nội tại**. Đó là **tín hiệu sự kiện** khi Survivor gây tiếng động lớn (máy phát nổ máy, sai Generator Puzzle, xong giai đoạn).

### 4.2 Bốn cấp tiến hoá (`InfectedEvolutionTable`)

| Cấp | Tên | EXP cần | Điều kiện mở (**6.0**) | Nhận gì | Cảm giác |
|---|---|---|---|---|---|
| 1 | **MỚI THỨC TỈNH** | 0 | Đầu trận | Cắn, Khứu Giác, Đánh hơi | Yếu, phải **lén theo dấu**, cắn rồi rút |
| 2 | **THÍCH NGHI** | 60 | Bất kỳ lúc nào | **Chọn skill chính** (Sốt / Ủ Bệnh / Tê Liệt) | Bắt đầu có cách săn riêng |
| 3 | **BIẾN DỊ** | 150 | **Từ GĐ2 trở đi** (thay mốc phút 7) | Nhánh nâng cấp skill chính + **skill phụ** | Kiểm soát nhịp giữa trận |
| 4 | **CHỦNG TRỘI** | 260 | **Khi bắt đầu GĐ3** (thay mốc phút 13) | Nhánh skill phụ + **dạng Bùng Phát** | Mối đe doạ cuối trận |

- Lên cấp phải **giữ phím tiến hoá 4 giây** (đã code). Đây là khoảnh khắc dễ bị tấn công, Survivor có thể tận dụng.
- **Đổi mốc phút thành mốc Giai đoạn:** nhịp mạnh lên của Infected luôn **khớp với tiến độ của Survivor**. Survivor làm nhanh thì Infected cũng được mở cấp sớm. Survivor làm chậm thì trận kéo dài và Infected có thêm thời gian cắn.

### 4.3 Kinh tế EXP (6.0)

Hiện tại **chỉ có cắn (+8) là ra EXP**. Muốn lên Chủng Trội cần khoảng 33 phát cắn, không thực tế. Bản 6.0 đề xuất:

| Nguồn | EXP | Trạng thái |
|---|---|---|
| Cắn trúng | +8 | **Đã có** |
| Hạ gục một Survivor | +20 | Mới |
| Một Survivor bị chuyển hoá | +30 (cho mọi Infected) | Mới |
| Phá hoại thành công (trạm pha chế / EBox) | +15 | Mới |
| Survivor hoàn thành GĐ1 | +40 | **Đã có** (`infectedEvolutionBonus` trong MatchFlowManager) |
| Survivor hoàn thành GĐ2 | +60 | **Đã có** (cấu hình) |
| Bắt đầu Sơ tán | +40 | Mới (một dòng code) |

**Mô phỏng một trận trung bình** (1 Infected):

| Mốc | Cách có EXP | Tổng | Cấp |
|---|---|---|---|
| Hết GĐ1 (~4 phút) | 3 lần cắn (24) + 1 lần hạ gục (20) + thưởng GĐ1 (40) | ~84 | Thích Nghi ✓ |
| Hết GĐ2 (~8 phút) | thêm 4 lần cắn (32) + 1 lần hạ gục (20) + thưởng GĐ2 (60) | ~196 | Biến Dị ✓ |
| Bắt đầu Sơ tán (~11–12 phút) | thêm 3 lần cắn (24) + phá hoại (15) + thưởng (40) | ~275 | Chủng Trội ✓ |

Một Infected chơi kém (gần như không cắn trúng) vẫn có khoảng 140 EXP từ thưởng giai đoạn, nên vẫn tới được Thích Nghi. Infected không bị “bỏ rơi”, và cũng không thắng nếu không chơi.

### 4.4 Infected làm gì ở từng giai đoạn

| GĐ | Mục tiêu Infected | Công cụ |
|---|---|---|
| 1 · Mất điện (tối) | Theo dấu chân, bắt Survivor đi lẻ khi đi tìm nhiên liệu | Khứu Giác + bóng tối |
| 1 → 2 | Nghe **tiếng nổ máy** (tín hiệu sự kiện 40m) để biết khu máy phát | Noise |
| 2 · Truy vết | **Đón lõng ở hành lang Kho Mật**, vì Survivor bắt buộc phải tới đó | Skill chính, Ủ Bệnh rải vệt trước cửa |
| 3 · Vaccine | **Phá Trạm Pha Chế**, rình người đọc phiếu công thức | Phá hoại (sau khi sửa code) |
| Sơ tán | **Chặn bãi đáp, hất văng người khử khuẩn** ra khỏi vùng (Weakness tăng knockback) | Bùng Phát |

---

## 5. Survivor

- **Vòng lặp 30 giây:** đi tìm vật phẩm hoặc task → làm task (có thể gây tiếng động) → nghe DCA cảnh báo → chạy, vượt cửa sổ, trốn → **cứu đồng đội đang gục**.
- **Phơi nhiễm (đã code):** đứng trong vệt Ủ Bệnh của Infected thì thanh `InfectionExposure` tăng. Đầy thanh thì **InfectionLevel +1**, tối đa 4. Mỗi cấp làm **tương tác chậm hơn** và **hồi máu kém hơn**.
  - 6.0: **hiện thanh phơi nhiễm trên HUD Survivor** để người chơi *thấy* nguy cơ lây và tự biết tránh. Đây là bài học về tránh tiếp xúc, rút ra từ trải nghiệm.
  - Có thêm hệ quả ở cuối trận: phơi nhiễm cao thì **khử khuẩn lâu hơn** (Mục 8).
- **Găng Tay Vô Trùng (PPE, đã có item):** 6.0 đề xuất **bắt buộc đeo khi lau cảm biến nhiễm bẩn** (Clean Wall), hoặc ít nhất giảm phơi nhiễm khi đeo.
- **Cứu đồng đội:** dùng Vaccine cứu (`item_vaccine`, nhanh) hoặc sơ cứu (chậm), đã code. Ý nghĩa: *điều trị sớm cứu được người bệnh*.

---

## 6. DCA: chỉ huy kiểm soát dịch

| GĐ | Công cụ | Trạng thái |
|---|---|---|
| 1 (mất điện) | **Radar Vật Phẩm:** ping vị trí nhiên liệu cho đội | Có `ItemRadarScanner` (hiện là item của Survivor). Cần bản dành cho DCA |
| 1 | **Bio-Radar 40m** (đặc tả bên dưới) | **Mới** |
| 2 (có điện) | **Camera an ninh** bật. **Mã Morse của Kho Mật chỉ hiện trên Dashboard DCA**. DCA tra bảng Morse và đọc mã qua voice | Camera đã có. **Cần:** tắt camera khi chưa có điện, chuyển Morse từ cửa sang Dashboard |
| 3 | **Khoá cửa điện tử** từ xa, cô lập Infected và mở đường cho người cầm Mẫu | Đã có (`RequestLockdownFromDCA`) |
| Sơ tán | **Chọn bãi đáp** (Cổng Tây / Cổng Đông) trong 10 giây đầu. Infected **không được báo** bãi nào cho tới khi có người bước vào vùng | **Mới** (2 `ExtractionZone`) |
| Cả trận | **Robot cách ly (AI Guard):** chỉ bắt **Infected** và **Survivor có InfectionLevel ≥ 3** (cách ly người phơi nhiễm nặng 20 giây) | Có NPC, **cần sửa mục tiêu** (lỗi C8) |

**Đặc tả Bio-Radar 40m:**
- DCA bấm nút trên Dashboard để quét một vòng **40m quanh tâm đã chọn** (máy phát hoặc phòng DCA).
- Infected trong vùng hiện **chấm đỏ 3 giây** trên minimap DCA. Hồi chiêu 25 giây.
- **Phản đòn cho Infected:** Infected đang **đi chậm** (slow walk) thì *không bị phát hiện*. Như vậy Infected có lựa chọn: tới nhanh và lộ, hay lén chậm.
- Không có DCA trong phòng thì tính năng không hoạt động.

**Fallback khi không có người chơi DCA** (test 2–3 người, GDD FR-04.6): Morse hiện lại trên bảng nhập mã, bãi đáp chọn ngẫu nhiên, robot cách ly tuần tra mặc định.

---

## 7. Màn chơi: tiến trình 3 hồi + Sơ tán

```
00:00 ─ BRIEFING 12s ─ Hiện vai trò, mục tiêu, một câu cốt truyện
  │
  ├─ HỒI 1 · KHÔI PHỤC CHUỖI LẠNH (~3–4')   Tối, camera tắt
  │    Survivor: tìm & nạp 3 nhiên liệu → Bảng Điều Khiển Máy Phát (220V + Sóng)
  │              + nối dây 2 trong 3 tủ EBox (random mỗi trận)
  │    DCA:      Radar vật phẩm, Bio-Radar 40m, dẫn đường qua voice
  │    Infected: MỚI THỨC TỈNH, theo dấu chân trong bóng tối
  │    ✔ Đèn sáng · camera bật · cửa tự động chạy · Infected +40 EXP · nổ máy báo vị trí 40m
  │
  ├─ HỒI 2 · TRUY VẾT DỊCH TỄ (~4')
  │    Survivor: khử khuẩn 1 trong 2 cảm biến (Clean Wall, cần găng tay)
  │              → tới Cửa Kho Mật, nhập mã do DCA đọc → lấy PHIẾU CÔNG THỨC 3
  │    DCA:      đọc Morse trên Dashboard, cảnh báo qua camera
  │    Infected: được lên BIẾN DỊ, đón lõng hành lang Kho Mật
  │    (Phụ, không bắt buộc: Terminal Quiz / Phòng học → buff tốc độ tương tác)
  │    ✔ Kho Mật mở · Infected +60 EXP · báo vị trí 30m
  │
  ├─ HỒI 3 · ĐIỀU CHẾ VACCINE (~3–4')
  │    Survivor: đọc đủ 3 phiếu (2 phiếu rải trong map + 1 trong Kho) → pha đúng thứ tự
  │              (3 lần thử; sai 3 lần = nổ + choáng + chờ 25s)
  │    DCA:      khoá cửa bảo vệ phòng pha chế (đánh đổi: Survivor cũng bị chặn)
  │    Infected: được lên CHỦNG TRỘI, phá trạm (khôi phục mất vài giây)
  │    ✔ Người pha nhận MẪU VACCINE GỐC
  │
  └─ SƠ TÁN · KHỬ KHUẨN & CHUYỂN MẪU (tới hết giờ)
       DCA chọn bãi đáp → người cầm Mẫu chạy tới → đứng trong Vùng Khử Khuẩn tới 100%
       Đồng đội đứng cùng: +25% tốc độ mỗi người (tối đa +50%)
       Người cầm Mẫu phơi nhiễm cao: khử khuẩn chậm hơn
       Infected: Bùng Phát, hất văng khỏi vùng

15:00 ─ Hết giờ → Dịch Bệnh thắng (trừ hiệp phụ)
```

### 7.1 Cấu hình `MatchFlowManager` (khớp code đã viết)

| Phase | title | taskPool | activeCount / requiredCount | infectedEvolutionBonus | completionNoiseRadius |
|---|---|---|---|---|---|
| 0 | KHÔI PHỤC CHUỖI LẠNH | Máy Phát (**isMandatory**) + 3 EBox | 3 / 0 (= tất cả) | 40 | 40 |
| 1 | TRUY VẾT DỊCH TỄ | Cửa Kho Mật (**isMandatory**) + 2 Clean Wall | 2 / 0 | 60 | 30 |
| 2 | ĐIỀU CHẾ VACCINE | Trạm Pha Chế | 1 / 1 | 0 | 0 |

> - **Máy Phát** là một task, hoàn thành khi **nạp đủ 3 nhiên liệu và giải xong Bảng Điều Khiển**. Gộp lại để Survivor có 3 việc rõ ràng ở Hồi 1: nhiên liệu, EBox A, EBox B.
> - **Terminal Quiz và Phòng học:** **không gắn `GameTaskObject`**. Đây là nội dung phụ, nếu gắn thì sẽ bị tắt ở chế độ giai đoạn.

### 7.2 Đặc tả Bảng Điều Khiển Máy Phát (minigame mới duy nhất)

- **Chỉ mở sau khi đủ 3 nhiên liệu.** Mỗi lần chỉ một người dùng.
- **Bước 1 · Cân bằng 220V:** có 5 cầu dao. Giá trị **sinh ngẫu nhiên mỗi trận** theo cách: chọn trước một tổ hợp đúng có tổng bằng 220, rồi sinh các giá trị gây nhiễu. Như vậy luôn có lời giải và không học thuộc được.
- **Bước 2 · Đồng bộ sóng:** 2 thanh trượt (biên độ, tần số), **sai số cho phép ±10%**, giữ khớp 1,5 giây là đạt.
- **Thời gian mục tiêu:** 20–30 giây cho cả hai bước.
- **Bị đánh hoặc bấm thoát giữa chừng thì giữ tiến độ** của bước đã xong.
- **Sai ở bước 1** thì phát `NoiseType.GeneratorFail` (đã có): tia lửa và âm thanh báo vị trí cho Infected. Đây là cái giá của việc đoán bừa.
- Ý nghĩa: *ổn định nguồn điện cho tủ bảo quản lạnh*. Trang bìa của bảng ghi: “Vaccine cần bảo quản 2–8°C”.

### 7.3 Bố trí map (Đạt)

- **Máy phát** ở trung tâm. **3 EBox** ở 3 cánh, cách nhau ít nhất 35m.
- **Phòng DCA** gần trung tâm, có cửa riêng.
- **Kho Mật** ở một góc, cửa `BioAutoDoorController` bật `startLockedForPassword` (đã code). Hành lang dẫn vào **hẹp** để tạo điểm đón lõng có chủ đích. Bên trong có Phiếu 3.
- **Phòng pha chế** có 2 lối ra. 2 phiếu công thức rải ở 2 khu khác nhau.
- **2 bãi đáp** ở 2 mép đối diện (Cổng Tây, Cổng Đông), mỗi bãi có khoảng trống 15m.
- **Nhiên liệu** spawn ngẫu nhiên tại 5–6 điểm (`ItemSpawnerSystem`). Cần 3.

---

## 8. Sơ tán: nó có ý nghĩa gì? (trả lời câu hỏi của nhóm)

**Ý nghĩa trong cốt truyện:** pha xong Vaccine **chưa phải là thắng**. Mẫu chỉ có giá trị khi tới được **nhà máy sản xuất bên ngoài**. Và không ai được rời vùng phong toả **khi chưa khử khuẩn**, nếu không chính người mang mẫu sẽ mang virus ra cộng đồng.

**Ý nghĩa giáo dục:**
- **Khử khuẩn trước khi rời vùng dịch** là quy trình thật của y tế (decontamination).
- **Phơi nhiễm càng cao thì khử khuẩn càng lâu.** Người chơi nhận ra việc giữ an toàn trong suốt trận có hậu quả ở cuối trận.
- **Vaccine phải đến được cộng đồng mới có tác dụng.** Đây là khái niệm chuỗi cung ứng vaccine và chuỗi lạnh, nối với Hồi 1.

**Ý nghĩa gameplay:**
- Tạo **cao trào**: cả hai phe dồn về một điểm, Infected ở cấp mạnh nhất.
- Tạo **vai trò mới** cho mọi người: *người mang Mẫu* (chậm hơn 10%, mục tiêu số 1), *người hộ tống*, *DCA chọn bãi và khoá cửa*.
- Cho Infected **cơ hội lật kèo** sau khi Survivor làm xong mọi task.

**Luật Sơ tán:**

| Luật | Giá trị | Trạng thái |
|---|---|---|
| Thời gian khử khuẩn chuẩn | 20s (15s nếu chỉ có 2 Survivor) | Đã code |
| Rời vùng | tiến độ tụt 0,5s mỗi giây, không mất trắng | Đã code |
| Đồng đội đứng cùng | +25% tốc độ mỗi người, tối đa +50% | Mới |
| Người cầm Mẫu phơi nhiễm cao | tốc độ × (1 − 0,15 × InfectionLevel). Cấp 4 = chậm 60% | Mới |
| Người cầm Mẫu bị gục hoặc chuyển hoá | **Mẫu rơi tại chỗ** · Survivor khác nhặt được · Infected **không nhặt được** | Mới (**bắt buộc**, nếu không trận bị kẹt) |
| Chuyền Mẫu | **Ném cho đồng đội** (item đã có `dropPrefab` và lực ném) | Có sẵn cơ chế ném |
| Hết giờ khi đang khử khuẩn | hiệp phụ | Đã code |
| Người cầm Mẫu | chạy chậm hơn 10%, Infected thấy dấu chân **đậm hơn** | Mới (tuỳ chọn) |

---

## 9. Lớp giáo dục: gắn vào cơ chế, không tách rời

| Khoảnh khắc trong trận | Hành động trong game | Khái niệm y tế công cộng |
|---|---|---|
| Hồi 1 | Khôi phục điện cho tủ bảo quản | **Chuỗi lạnh vaccine (2–8°C)**, hạ tầng y tế |
| Hồi 2 | Đeo găng tay, lau cảm biến nhiễm bẩn | **Đồ bảo hộ (PPE), khử khuẩn bề mặt** |
| Hồi 2 | DCA dùng camera đọc hồ sơ dịch tễ | **Giám sát dịch tễ, truy vết tiếp xúc** |
| Cả trận | Thanh phơi nhiễm khi đứng trong vệt Ủ Bệnh | **Đường lây truyền, thời gian ủ bệnh** |
| Cả trận | Robot cách ly bắt người phơi nhiễm nặng | **Cách ly y tế** (có đánh đổi) |
| Cả trận | Cứu đồng đội đang gục | **Điều trị sớm** |
| Hồi 3 | Ghép 3 phiếu công thức từ 3 nơi | **Hợp tác nghiên cứu vaccine** |
| Sơ tán | Khử khuẩn trước khi rời vùng | **Quy trình khử khuẩn, phong toả** |
| Phụ | Terminal Quiz, Phòng học | Kiến thức phòng dịch → buff |
| Kết thúc | Màn kết thúc có Educational Insight theo lý do thắng/thua | Đã code |

**Đo mức “nâng cao ý thức” (chứng minh cho hội đồng):**
1. **Quiz trước trận:** 5 câu, hiện trong lúc loading hoặc briefing. Câu hỏi lấy từ ngân hàng `educational_content` (Gemini đã sinh sẵn).
2. **Quiz sau trận:** 5 câu tương ứng, hiện trên màn kết thúc.
3. Gửi kết quả lên API. **Admin Web** hiển thị **% trả lời đúng trước và sau**, các câu hay sai nhất, và tiến bộ của từng người qua nhiều trận.

---

## 10. Vấn đề tồn đọng & hướng giải quyết

### 10.1 Lỗi và lệch trong code (phát hiện khi đối chiếu)

| Mã | Vấn đề | Ảnh hưởng | Hướng giải quyết | Ai |
|---|---|---|---|---|
| **C1** | `PlayerState.Evolution`: `_matchStartTime` là biến **static**, không bao giờ reset | Từ trận thứ 2 trong cùng phiên chơi, mốc phút 7/13 tính sai, Biến Dị và Chủng Trội có thể không mở | Bỏ mốc phút, dùng **mốc Giai đoạn** từ `MatchFlowManager.PhaseIndex` (Mục 4.2) | Phúc |
| **C2** | `ApplyEvolutionBody()` gọi `SetEvolutionModifiers(0, 0)`. Các cột tốc độ, sát thương, hồi chiêu, khứu giác, stamina của bảng tiến hoá **không được áp dụng** | Lên cấp chỉ mở skill, chỉ số **không mạnh lên**. “Ban đầu yếu, mạnh dần” chưa thể hiện bằng số | **Phúc xác nhận** là cố ý tắt hay chưa nối. Nếu chưa nối thì áp `DamageMultiplier` và `AttackCooldownMultiplier` theo cấp trước (an toàn nhất), tốc độ chỉnh sau khi playtest | Phúc |
| **C3** | `ChemicalMixingStation`: **DCA** có nút “GÂY NHIỄU THIẾT BỊ”. **Infected không tương tác được** với trạm | Trái với phe DCA đồng minh. Infected thiếu mục tiêu ở Hồi 3 | Chuyển hành động phá hoại sang **Infected** (giữ E 3 giây, +15 EXP). Survivor hoặc DCA khôi phục | Khoa + Phúc |
| **C4** | Mẫu Vaccine hiện là `item_vaccine_fever` “Ống Tiêm Vaccine Hạ Sốt” và **dùng được** (actionType = dùng) | Người cầm lỡ tiêm thì mất Mẫu, trạm đã hoàn thành nên không pha lại được, **trận kẹt** | Tạo item mới **`item_vaccine_sample` “Mẫu Vaccine Gốc”**: không dùng, ném được. Đổi `vaccineItemId` ở Trạm và ở MatchFlowManager | Khoa |
| **C5** | Không có cơ chế **rơi đồ khi gục hoặc chuyển hoá** | Người cầm Mẫu bị chuyển hoá thì Mẫu kẹt trong túi Infected, **trận kẹt** | Khi `IsIncapacitated` chuyển true (host): spawn pickup của Mẫu tại chỗ, chặn Infected nhặt | Phúc |
| **C6** | Thứ tự công thức **cố định `0-2-1`** | Chơi lần 2 là biết đáp án, phiếu công thức mất ý nghĩa | Random thứ tự mỗi trận ([Networked]), 3 phiếu hiển thị theo đáp án | Khoa |
| **C7** | Mã Morse hiện trên bảng nhập của cửa cho mọi người | DCA không có việc ở Hồi 2 | Chỉ hiện trên Dashboard DCA, có fallback khi không có DCA | Triệu |
| **C8** | `NPCCubeAttack.InitializeForDCASpawn`: robot tấn công **cả Survivor và DCA** | Robot “của DCA” đánh chính đồng đội | Chỉ nhắm **Infected** + **Survivor InfectionLevel ≥ 3** (cách ly) | Triệu / Đạt |
| **C9** | Terminal Quiz có `GameTaskObject` sẽ bị tắt ở chế độ giai đoạn | Mất nội dung giáo dục phụ | Gỡ `GameTaskObject` khỏi Terminal, buff vẫn hoạt động | Đạt |
| **C10** | Trận đấu **không ghi** `match_history`, ELO không cập nhật. Admin Web đọc collection này | Dashboard web trống, game và web tách rời | API `POST /api/matches` + ghi từ host khi trận kết thúc (Mục 12) | Triệu + Phúc |
| C11 | Bảng tốc độ chưa thống nhất: `PlayerStats` (Infected 3,6/5,8) khác `InfectedController` (9/14) và `Infected_Gameplay_HUD.md` | Không biết số nào đang chạy | Chạy thử, đo, ghi lại **một bảng chuẩn** | Phúc |

> Lỗi **C4 và C5 có thể làm kẹt trận**, cần sửa trước khi demo.

### 10.2 Vấn đề thiết kế còn mở và cách chốt

| Vấn đề | Chốt ở 6.0 |
|---|---|
| “Pha xong Vaccine ra sơ tán để làm gì?” | Mục 8: khử khuẩn trước khi rời vùng dịch và đưa mẫu tới cộng đồng. Có luật phơi nhiễm và hộ tống |
| DCA nhàn rỗi ở Hồi 1 | Radar vật phẩm + Bio-Radar 40m (Mục 6) |
| Infected yếu đầu trận dễ chán | Khứu Giác + bóng tối là lợi thế riêng. Thưởng EXP theo giai đoạn đảm bảo tới Thích Nghi |
| Survivor làm quá nhanh, Infected không kịp mạnh | Mở cấp theo Giai đoạn, thưởng EXP khi Survivor tiến bộ |
| Survivor quá chậm | Hết giờ là thua. Đồng hồ đỏ dưới 60 giây |
| 2 Infected thì quá mạnh? | Thưởng giai đoạn chia đều cho mỗi Infected. Theo dõi khi playtest, có thể giảm thưởng 30% khi có 2 Infected |
| Survivor bỏ đồng đội gục để làm task | Không có Survivor đứng thì thua ngay. Cứu người là bắt buộc về chiến thuật |
| Không có người chơi DCA | Fallback (Mục 6) |
| “Càn quét Infected bằng vũ khí” (bản 4.0) | **Bỏ**, vì GDD chọn non-lethal. Thay bằng Sơ tán |
| GDD/SRS còn ghi DCA là phe riêng | **Cập nhật** GDD mục 3.2, 4.3 và SRS cho khớp 6.0 trước buổi bảo vệ |

---

## 11. Thông số cân bằng khởi điểm

| Tham số | Giá trị | Ở đâu | Ý nghĩa |
|---|---|---|---|
| `briefingSeconds` | 12 | MatchFlowManager | |
| `matchDurationSeconds` | 900 (demo: 600) | MatchFlowManager | Hết giờ thì Dịch Bệnh thắng |
| `extractionHoldSeconds` | 20 (15 nếu 2 Survivor) | MatchFlowManager | Thời gian khử khuẩn |
| `extractionDecayPerSecond` | 0,5 | MatchFlowManager | Rời vùng không mất trắng |
| `teammateExtractionBuff` | +25% mỗi người, tối đa +50% | **Mới** | Hộ tống |
| `exposureExtractionPenalty` | −15% mỗi InfectionLevel | **Mới** | Phơi nhiễm cao khử khuẩn chậm |
| `dcaRadarRange` | 40m · hiện 3s · hồi 25s | **Mới** | Infected đi chậm thì không bị lộ |
| Noise GĐ1 / GĐ2 | 40m / 30m | MatchFlowManager | Tín hiệu sự kiện |
| Thưởng EXP GĐ1 / GĐ2 / Sơ tán | 40 / 60 / 40 | MatchFlowManager (+1 dòng cho Sơ tán) | |
| EXP cắn / hạ gục / chuyển hoá / phá hoại | 8 / 20 / 30 / 15 | `InfectedEvolutionTable` | |
| Mốc cấp | 60 / 150 / 260 | `InfectedEvolutionTable` | Giữ nguyên |
| Nhiên liệu cần | 3 | FuelGenerator | |
| Generator Puzzle | sai số sóng ±10%, giữ 1,5s | **Mới** | |
| Trạm pha chế | 3 lần thử, chờ 25s | Đã có | |

**Chỉ số playtest mục tiêu:** trận dài 11–15 phút · Dịch Bệnh thắng 40–60% sau ít nhất 10 trận · mọi người chơi có việc trong 60 giây đầu · ít nhất 1 lần cứu đồng đội mỗi trận · Infected đạt Chủng Trội trong ít nhất 50% số trận.

---

## 12. Kỹ thuật & Web: để hội đồng thấy độ phức tạp

```
Unity Client (Fusion host-authoritative, Vivox voice)
   │  hết trận: host gửi MatchReport (đã ký token phiên)
   ▼
ASP.NET Core 8 API (Docker) ── xác thực Firebase token, kiểm tra hợp lệ, tính ELO phía server
   │
   ▼
Firestore: match_history · users(elo) · quiz_attempts(pre/post) · educational_content
   │
   ├──► Admin/Teacher Web (React, Vercel): Matches, Leaderboard, Phân tích học tập
   └──► Gemini: sinh ngân hàng câu hỏi (đã có) · nhận xét sau trận cá nhân hoá (tuỳ chọn)
```

| Hạng mục | Mô tả | Ưu tiên |
|---|---|---|
| **W1 · Match Report API** | `POST /api/matches`: vai, kết quả, lý do, thời lượng, số lần cứu, số người bị chuyển hoá, EXP và cấp của Infected, thời gian từng giai đoạn. Dữ liệu đã có trong `MatchFlowManager` | **Cao** (sửa lỗi C10) |
| **W2 · ELO phía server** | Tính theo kết quả đội, chống client tự sửa | Cao |
| **W3 · Quiz trước/sau + Phân tích học tập** | `quiz_attempts` + trang web biểu đồ trước/sau, câu hay sai, tiến bộ theo người chơi | **Cao** (đúng chủ đề) |
| W4 · Nhận xét AI sau trận | Gemini đọc MatchReport, đưa 2–3 lời khuyên phòng dịch cá nhân hoá | Trung bình |
| W5 · Unit test API | Test ELO, test kiểm tra hợp lệ MatchReport (đã có project `Outbreak.Api.Tests`) | Trung bình |

---

## 13. Phân công & kế hoạch 4 sprint

| Người | Mảng chính |
|---|---|
| **Phúc** | MatchFlow, Infected (C1, C2, C5, C11, kinh tế EXP, phá hoại phía Infected), Match Report phía Unity |
| **Đạt** | Level `Map_bio_1` (Mục 7.3), spawn, 2 bãi đáp, C9 |
| **Khoa** | Task và minigame: Generator Puzzle, C3 (UI phía trạm), C4, C6, Clean Wall + găng tay |
| **Triệu** | DCA (Bio-Radar, Morse trên Dashboard, camera theo điện, chọn bãi đáp, C7, C8), API và Web (W1–W3) |

**Sprint 1 · Chơi trọn một trận** — 3 người chơi một trận có thắng hoặc thua, không kẹt.
MatchFlow trong scene · bố trí greybox · **C4 + C5** (chống kẹt) · Cửa Kho Mật + `GameTaskObject` · font HUD.

**Sprint 2 · Mỗi vai có việc**
C1, C2, kinh tế EXP · C3 (Infected phá trạm) · C6 · C7 · camera theo điện · Bio-Radar · luật Sơ tán mới (hộ tống, phơi nhiễm) · **W1**.

**Sprint 3 · Ý nghĩa & cảm giác**
Generator Puzzle · 2 bãi đáp + DCA chọn · C8 robot cách ly · thanh phơi nhiễm trên HUD · găng tay khi Clean Wall · âm thanh và banner theo giai đoạn · **W2, W3**.

**Sprint 4 · Cân bằng & bảo vệ**
10 trận playtest, chỉnh theo Mục 11 · cập nhật GDD/SRS theo 6.0 · W4/W5 nếu còn thời gian · quay video demo.

**Không làm trong học kỳ này:** map 2, Contact Tracing kéo-thả, Emergency Policy đầy đủ, gacha và economy.

---

## 14. Quyết định cần cả nhóm chốt trong buổi họp tới

1. **C2:** chỉ số theo cấp đang tắt là cố ý hay chưa nối?
2. **Robot cách ly (C8):** có bắt Survivor phơi nhiễm nặng không, hay chỉ bắt Infected? (Khuyến nghị: có, vì đây là đánh đổi giáo dục “cách ly”.)
3. **Găng tay khi Clean Wall:** bắt buộc đeo hay chỉ giảm phơi nhiễm? (Khuyến nghị: bắt buộc, đặt một hộp găng tay gần mỗi cảm biến.)
4. **2 Infected:** giữ thưởng EXP đầy đủ hay giảm 30%? Quyết sau playtest.
5. **Ai cập nhật GDD/SRS** và hạn hoàn thành.
