# OUTBREAK — Gameplay 5.0: “Chiến Dịch Vaccine 15 Phút”

> ⚠️ **ĐÃ ĐƯỢC THAY THẾ** bởi [GAMEPLAY_V6_CHIEN_DICH_VACCINE.md](GAMEPLAY_V6_CHIEN_DICH_VACCINE.md). Giữ lại để tham khảo lịch sử.

> **Mục đích tài liệu:** chốt MỘT lối chơi cụ thể, chơi được từ đầu đến cuối, vừa sức 4 người làm.
> Thay thế “Kế hoạch Gameplay 4.0 – Generator Puzzle”. Ưu tiên tái sử dụng hệ thống đã có trong code.
>
> Áp dụng cho map: **`Map_bio_1` (Viện Nghiên Cứu BSL-4)**. Số người chơi: **4–6**.

---

## 0. Một câu để nói với thầy

> **OUTBREAK là một trận đấu 15 phút, 2 đội, 3 vai.** Survivor và DCA phải cùng nhau
> **khôi phục điện → truy mật mã Kho Mật → điều chế Vaccine → sơ tán**. Infected thì săn đuổi,
> phá hoại và mạnh dần qua từng giai đoạn. Mỗi tiến bộ của phe này đều tạo áp lực cho phe kia.
> Trận luôn kết thúc rõ ràng: **Vaccine được sơ tán** (Ngăn Dịch thắng) hoặc **toàn bộ Survivor gục hay hết giờ** (Dịch Bệnh thắng).

---

## 1. Vì sao bản trước “chưa chơi được”

| Vấn đề | Trong code hiện tại | Hướng sửa ở 5.0 |
|---|---|---|
| Không có đồng hồ trận, không có điều kiện thua | `TaskManager` chỉ random 3 task, xong là thắng. Infected **không bao giờ thắng**. | `MatchFlowManager`: có đồng hồ 15 phút và luật thắng/thua cho cả 2 phe (**đã code**). |
| Task rời rạc, không có câu chuyện | Random 3 task bất kỳ | 3 giai đoạn có thứ tự và có cốt truyện. Mỗi giai đoạn mở ra giai đoạn sau. |
| Chuỗi tuyến tính 1→6 khiến người chơi đứng chờ | Bản 4.0 | Trong mỗi giai đoạn, task chạy **song song** và **ngẫu nhiên** mỗi trận. |
| Infected không có lối chơi theo nhịp | Có skill, có tiến hoá, nhưng không gắn với tiến trình trận | Hết mỗi giai đoạn, Infected **nhận EXP** và được **báo vị trí**. Họ có thêm mục tiêu phá hoại. |
| DCA không biết làm gì, điều kiện thắng mơ hồ (Containment Rate) | Có dashboard, camera và khoá cửa | DCA **thắng cùng Survivor**. Đây là vai “mắt và tai” của đội: đọc mật mã, cảnh báo, khoá cửa. |
| Minigame mới tốn công (Generator 3 bước, Drain Clean, Camera Repair) | Chưa có code | **Cắt hoặc hoãn.** Dùng các task đã có: Fuel, EBox, Clean Wall, Quiz, Password Door, Chemical. |
| “Càn quét Infected bằng vũ khí” | Trái với GDD (non-lethal) | Thay bằng **sơ tán Vaccine**. Cao trào là chạy đua giữ vùng. |

---

## 2. Năm nguyên tắc thiết kế

1. **Một trận là một câu chuyện ba hồi:** Mất điện → Truy vết → Vaccine, rồi tới phần Sơ tán.
2. **Không ai đứng chờ:** mỗi giai đoạn có 2–3 việc làm song song, và mỗi vai luôn có việc riêng.
3. **Mỗi tiến bộ là một con dao hai lưỡi:** Survivor xong một giai đoạn thì Infected mạnh lên và được báo vị trí.
4. **Thông tin là vũ khí:** DCA thấy được thứ Survivor không thấy, và ngược lại. Hai bên buộc phải nói chuyện qua voice.
5. **Dùng lại trước, làm mới sau:** mọi thứ trong Sprint 1–2 đều xây trên code đã có.

---

## 3. Phe và điều kiện thắng

| Đội | Vai | Số lượng | Thắng khi |
|---|---|---|---|
| **Ngăn Dịch** | Survivor | còn lại (2–3) | Một Survivor **cầm Vaccine** đứng trong **Vùng Sơ Tán** đủ **20 giây** |
|  | DCA | 1 | Thắng cùng Survivor |
| **Dịch Bệnh** | Infected | 1–2 | **Mọi Survivor cùng gục hoặc bị chuyển hoá**, **hoặc hết 15:00** |

- Nếu hết giờ đúng lúc có người đang giữ vùng sơ tán, trận sang **HIỆP PHỤ** và kéo dài tới khi vùng trống.
- Survivor bị chuyển hoá sẽ chơi tiếp trong vai Infected (hiệu ứng quả cầu tuyết, đã có trong `PlayerState.Role`).

**Bảng số người** (theo `RoleAssigner` hiện tại):

| Người chơi | DCA | Infected | Survivor |
|---|---|---|---|
| 4 | 1 | 1 | 2 |
| 5 | 1 | 2 | 2 |
| 6 | 1 | 2 | 3 |

> Với 4 người, nên tăng `extractionHoldSeconds` lên khoảng 15s và giảm `activeCount` của EBox. Xem phần cân bằng ở Mục 9.

---

## 4. Vòng lặp ba tầng của từng vai

### Survivor
- **30 giây:** đi tìm đồ hoặc task → làm task (gây tiếng ồn) → nghe tim đập hoặc nghe DCA cảnh báo → chạy, vượt cửa sổ, trốn → cứu đồng đội đang gục.
- **Mỗi giai đoạn:** chia nhau làm các task song song, dồn tiến độ giai đoạn.
- **Cả trận:** mang Vaccine ra ngoài.

### DCA (ngồi ở phòng điều khiển, bấm F mở Dashboard)
- **30 giây:** xem camera và minimap → báo cho đội qua voice (“Infected ở hành lang B!”) → khoá hoặc mở cửa.
- **Mỗi giai đoạn:** GĐ1 chỉ có minimap (camera mất điện). GĐ2 camera hoạt động, **đọc mật mã Morse**. GĐ3 khoá cửa bảo vệ phòng pha chế.
- **Đánh đổi:** cửa bị khoá chặn Infected, **nhưng cũng chặn Survivor**. Sai thời điểm thì đội mắc kẹt.

### Infected
- **30 giây:** nghe tiếng ồn (Noise HUD) → lần theo dấu chân → phục kích → đánh và gây bệnh → hạ gục.
- **Mỗi giai đoạn:** nhận EXP thưởng, tiến hoá và chọn skill mới (hệ Evolution đã có). Phá trạm pha chế (sabotage đã có trong `ChemicalMixingStation`).
- **Cả trận:** yếu ở đầu, mạnh ở cuối. Cao trào là chặn người mang Vaccine.

---

## 5. Màn chơi: dòng thời gian một trận

```
00:00 ─ BRIEFING (12s)  Hiện vai + mục tiêu. Chưa ai làm được gì.
  │
  ├─ GĐ1 · MẤT ĐIỆN          (mục tiêu ~3–4 phút)   Đèn tắt, camera DCA tắt
  │     Nạp 3 Nhiên Liệu vào Máy Phát  +  Nối dây 2 trong 3 Tủ EBox (random)
  │     ⇒ Đèn sáng, camera DCA bật, cửa tự động hoạt động
  │     ⇒ Infected +EXP · tiếng nổ máy báo vị trí cho Infected (bán kính 40m)
  │
  ├─ GĐ2 · TRUY VẾT          (~4 phút)
  │     Lau cảm biến (Clean Wall) 1 trong 2  +  Mở Cửa Kho Mật (mật khẩu Morse)
  │     (Phụ: Terminal Quiz → buff tốc độ sửa)
  │     ⇒ Kho Mật mở: bên trong có TRANG CÔNG THỨC CÒN THIẾU
  │     ⇒ Infected +EXP (lên dạng mạnh)
  │
  ├─ GĐ3 · VACCINE           (~3–4 phút)
  │     Đọc 2 phiếu công thức rải trong map + trang thứ 3 trong Kho
  │     Pha đúng thứ tự tại Trạm Pha Chế (3 lần thử, sai = nổ + choáng)
  │     Infected có thể PHÁ TRẠM (sabotage)
  │     ⇒ Vaccine vào túi người pha
  │
  └─ SƠ TÁN                  (tới khi hết giờ)
        Người cầm Vaccine chạy ra Cổng, giữ vùng 20s (rời vùng thì tiến độ tụt dần)
        Đồng đội hộ tống · DCA khoá cửa chặn Infected · Infected dồn hết lực chặn

15:00 ─ HẾT GIỜ → Infected thắng (trừ khi đang hiệp phụ)
```

### Chi tiết từng giai đoạn (cấu hình trong `MatchFlowManager`)

| GĐ | Title | Task pool (`GameTaskObject`) | activeCount / requiredCount | Thưởng Infected | Noise | Hệ thống có sẵn dùng lại |
|---|---|---|---|---|---|---|
| 1 | MẤT ĐIỆN | `FuelGenerator` (**tick isMandatory**) + 3× `EBox` | `activeCount 3` (Fuel + 2 EBox ngẫu nhiên), `requiredCount 0` (= tất cả) | +EXP Tier 1→2 | 40m | `FuelGeneratorInteractable`, `EBoxInteraction`, `WireTask`, `PowerZoneController` |
| 2 | TRUY VẾT | `Cửa Kho Mật` (**isMandatory**) + 2× `DirtArea` (Clean Wall) | `activeCount 2` (Cửa + 1 Clean ngẫu nhiên), `requiredCount 0` | +EXP Tier 2→3 | 30m | `DirtAreaInteraction`, `DoorPasswordBoard`, `BioAutoDoorController` |
| 3 | VACCINE | `ChemicalMixingStation` | 1 / 1 | — | — | `ChemicalMixingStation`, `ChemicalFormulaSheet`, `ChemicalFormulaPage` |
| — | SƠ TÁN | `ExtractionZone` cạnh Cổng | giữ 20s | — | — | `ExtractionZone` (**mới**), `InventoryManager.HasItem` |

> **Cách chọn task ngẫu nhiên:** task có tick `isMandatory` (trên `GameTaskObject`) luôn được bật. Các task còn lại trong pool được random cho đủ `activeCount`. Nhờ vậy mỗi trận rơi vào một tổ hợp EBox và Clean Wall khác nhau.
>
> **Terminal Quiz là việc phụ, không nằm trong giai đoạn nào:** **gỡ `GameTaskObject`** khỏi các `KnowledgeTerminal`. Ở chế độ giai đoạn, task không thuộc giai đoạn hiện tại sẽ bị tắt tương tác.
>
> **Chống kẹt trận:** Trạm Pha Chế và Cửa Kho Mật **chỉ tương tác được khi tới đúng giai đoạn** (đã code). Người chơi không thể làm sớm rồi khiến task không bao giờ được tính.

### Bố trí map (cho người làm level)
- **Máy phát** đặt ở trung tâm. **3 EBox** ở 3 cánh khác nhau, cách nhau ít nhất 35m (theo quy tắc 3-Gen-Camp trong `QUY_TAC_THIET_KE_BAN_DO.md`).
- **Phòng DCA** gần trung tâm, có cửa tự động mà DCA tự khoá được.
- **Kho Mật** ở một góc map, cửa `BioAutoDoorController` bật `startLockedForPassword` (**mới**). Bên trong đặt `missingPage` của Trạm Pha Chế.
- **Trạm Pha Chế** ở phòng thí nghiệm, có **2 lối ra** (để kiting).
- **Vùng Sơ Tán** ở mép map, **ngược phía** với Kho Mật để buộc phải chạy xuyên map ở cuối trận, kèm khoảng trống 15m phía trước.
- **Nhiên liệu (`item_energy`)** spawn ngẫu nhiên khoảng 5–6 điểm qua `ItemSpawnerSystem` (cần 3).

---

## 6. Infected: leo thang theo nhịp trận

| Thời điểm | Infected | Cảm giác mong muốn |
|---|---|---|
| GĐ1 (tối, chưa có điện) | Tier 1, nhanh, Noise HUD | Survivor sợ bóng tối, Infected săn bằng âm thanh |
| Hết GĐ1 | +EXP · được báo vị trí máy phát | “Họ vừa bật điện ở đâu đó, đi săn thôi!” |
| GĐ2 | Tier 2, có skill mới | Canh cửa Kho Mật vì biết Survivor sẽ phải đến đó |
| Hết GĐ2 | +EXP lớn | Dạng mạnh nhất trước cao trào |
| GĐ3 | Phá Trạm Pha Chế (sabotage đã có) | Tạo hồi hộp “pha kịp không?” |
| Sơ tán | Dồn mọi lực chặn cổng | Cao trào 2 phe |

**Phá hoại (sabotage) nên làm thêm nếu còn thời gian (Sprint 3):** Infected giữ E vào EBox đã sửa trong 4 giây để làm khu đó mất điện 30 giây. Chỉ làm khi thật sự còn thời gian.

---

## 7. DCA: vai “chỉ huy”

| GĐ | DCA làm gì | Cần code |
|---|---|---|
| 1 | Chỉ có minimap + radar vật phẩm. Hướng dẫn Survivor tìm nhiên liệu | **Tắt camera khi chưa có điện** (`SecurityCameraManager` kiểm tra `PowerZoneController.IsPowered`) |
| 2 | Camera bật. **Mã Morse của Kho Mật chỉ hiện trên Dashboard DCA**. DCA đọc và giải mã cho Survivor qua voice | Chuyển phần hiển thị Morse từ `PasswordDoorUI` sang Dashboard. Survivor chỉ thấy bàn phím số |
| 3 | Khoá cửa bảo vệ phòng pha chế (đánh đổi: Survivor cũng bị chặn) | Đã có (`RequestLockdownFromDCA`) |
| Sơ tán | Theo dõi camera cổng, cảnh báo, khoá đường tắt của Infected | Đã có |

> Nếu phòng không có ai làm DCA (test 2–3 người): cho Morse hiện lại trên `PasswordDoorUI` (fallback). Kiểm tra bằng `PlayerRoleRegistry`.

---

## 8. Thay đổi so với bản 4.0: giữ, cắt hay hoãn

| Hạng mục 4.0 | Quyết định | Lý do |
|---|---|---|
| Generator Puzzle 3 bước (đường dẫn, 220V, sóng sin) | **Hoãn sang stretch.** Dùng Fuel + QTE có sẵn | 3 minigame mới tốn khoảng 2 tuần công. Nếu làm, chỉ làm **1 bước** (220V, giá trị random) |
| Wire Task / EBox | **Giữ** (GĐ1) | Đã có |
| Clean Wall | **Giữ** (GĐ2) | Đã có |
| Camera Repair | **Cắt.** Camera tự bật khi có điện | Chưa có code, trùng ý với EBox |
| Mật khẩu xem qua camera | **Giữ, nâng cấp:** DCA đọc Morse | Tạo phối hợp thật giữa 2 vai |
| Drain Clean (gỡ kẹt cửa) | **Cắt** | Chưa có code. Thêm 1 bước nữa không thêm quyết định nào |
| Lấy vũ khí, càn quét Infected | **Cắt** | Trái non-lethal GDD. Thay bằng Sơ tán |
| Công thức Vaccine | **Giữ:** dùng `ChemicalMixingStation` | Đã có, có sẵn cả sabotage |

---

## 9. Cân bằng: số khởi điểm (chỉnh trong Inspector)

| Tham số | Giá trị đầu | Ghi chú |
|---|---|---|
| `briefingSeconds` | 12 | |
| `matchDurationSeconds` | 900 (15 phút) | Demo cho thầy có thể đặt 600 |
| `extractionHoldSeconds` | 20 (15 nếu 4 người) | |
| `extractionDecayPerSecond` | 0.5 | Rời vùng thì tiến độ tụt chậm, không mất hết |
| GĐ1 `infectedEvolutionBonus` | 30–40% số điểm cần để lên tier kế | Xem `InfectedEvolutionTable` |
| GĐ1 `completionNoiseRadius` | 40 | |
| GĐ2 `completionNoiseRadius` | 30 | |
| `FuelGenerator.maxFuelNeeded` | 3 | |

**Chỉ số playtest mục tiêu:**
- Trận dài 11–15 phút. Nếu thường xong trước 9 phút thì tăng requiredCount; nếu thường hết giờ thì giảm.
- Tỉ lệ thắng Infected khoảng 40–60% sau 10 trận.
- Mọi người chơi tương tác với một mục tiêu trong 60 giây đầu.
- Ít nhất 1 lần cứu đồng đội mỗi trận.

---

## 10. Phân công 4 người và kế hoạch 4 sprint

> **Đề xuất theo mảng mỗi người đang làm.** Nhóm tự đổi tên nếu cần. Mỗi sprint khoảng 1 tuần.

| Người | Mảng chính |
|---|---|
| **Phúc** | Match Flow (core) + Infected: leo thang, sabotage, cân bằng |
| **Đạt** | Level `Map_bio_1`: bố trí theo Mục 5, spawn item, Kho Mật, Vùng Sơ Tán |
| **Khoa** | Task và minigame: Clean Wall, EBox, Cửa Kho Mật, random công thức Vaccine, (stretch) Generator 220V |
| **Triệu** | UI/UX và DCA: Morse trên Dashboard, camera theo điện, màn kết thúc, briefing, âm thanh |

### Sprint 1: “Chơi được từ đầu đến cuối” (quan trọng nhất)
| Mã | Việc | Ai | Phụ thuộc |
|---|---|---|---|
| MF-1 | Đặt `MatchFlowManager` + `MatchObjectiveHUD` vào `Map_bio_1`, cấu hình 3 GĐ (Mục 11) | Phúc | — |
| LV-1 | Greybox: đặt Máy phát, 3 EBox, 2 Clean Wall, Kho Mật, Trạm Pha Chế, Vùng Sơ Tán | Đạt | — |
| LV-2 | Thêm `GameTaskObject` cho `DoorPasswordBoard` của Kho Mật, bật `startLockedForPassword` | Đạt / Khoa | LV-1 |
| TK-1 | Kiểm tra mỗi task gọi `ReportComplete` đúng **1 lần** khi chơi mạng (host + 1 client) | Khoa | MF-1 |
| UI-1 | Gán font Việt cho HUD, kiểm tra WinScreen hiện đúng góc nhìn từng vai | Triệu | MF-1 |
| QA-1 | **Chơi thử 1 trận đầy đủ 3 người** (Survivor, Infected, DCA), ghi lại lỗi | Cả nhóm | Tất cả |

**Definition of Done:** 3 người chơi một trận, có kết thúc thắng hoặc thua, không kẹt ở giai đoạn nào.

### Sprint 2: “Mỗi vai đều có việc”
| Mã | Việc | Ai |
|---|---|---|
| DCA-1 | Morse của Kho Mật chỉ hiện trên DCA Dashboard (fallback khi không có DCA) | Triệu |
| DCA-2 | Camera tắt khi chưa có điện | Triệu |
| INF-1 | Chỉnh `infectedEvolutionBonus` và noise theo bảng Mục 9, kiểm tra skill pick sau mỗi GĐ | Phúc |
| TK-2 | Random thứ tự công thức Vaccine mỗi trận (hiện đang cứng `0-2-1`), đồng bộ với 3 phiếu | Khoa |
| LV-3 | Spawn `item_energy` ngẫu nhiên 5–6 điểm, đặt 2 phiếu công thức | Đạt |

### Sprint 3: “Cảm giác và phản hồi” (juice)
- Âm thanh: còi khi chuyển giai đoạn, nhạc nền đổi theo GĐ, tiếng nổ máy phát. Gắn vào `onStarted` của từng phase (Triệu).
- VFX: cột sáng ở Vùng Sơ Tán (`ExtractionZone.activeVisual`), đèn đỏ khi còn dưới 60s (Đạt).
- Waypoint hoặc marker task trên minimap (Triệu).
- Infected sabotage EBox nếu còn thời gian (Phúc).
- Màn kết thúc: thống kê + Educational Insight (đã có bản đầu trong `MatchFlowManager.BuildEndSubtitle`) (Triệu).

### Sprint 4: “Cân bằng, playtest, stretch”
- Ít nhất 10 trận playtest, ghi chỉ số Mục 9, chỉnh số (cả nhóm).
- Stretch: Generator Puzzle **1 bước** (220V, giá trị random) thay cho QTE ở máy phát (Khoa).
- Stretch: Auto-DCA fallback (GDD FR-04.6) chỉ ở mức tự khoá cửa ngẫu nhiên (Phúc).

**Không làm trong học kỳ này:** map 2, AI Guard do DCA điều khiển, Contact Tracing minigame, gacha/economy.

---

## 11. Hướng dẫn setup trong Unity (MF-1)

1. Mở `Map_bio_1`. Tạo GameObject **`MatchFlow`**, thêm **`NetworkObject`** và **`MatchFlowManager`**.
2. Trong `Phases`, thêm 3 phần tử:
   - **[0] MẤT ĐIỆN**
     - survivorObjective: `Nạp nhiên liệu Máy Phát & nối dây Tủ Điện`
     - infectedObjective: `Săn Survivor trong bóng tối`
     - storyLine: `Lưới điện sập. Virus đã thoát khỏi phòng cách ly.`
     - taskPool: kéo `GameTaskObject` của Máy Phát (tick `isMandatory`) + 3 EBox. `activeCount 3`, `requiredCount 0`.
     - infectedEvolutionBonus (xem Mục 9) và completionNoiseRadius `40`.
     - onStarted / onCompleted: gắn âm thanh nếu có.
   - **[1] TRUY VẾT**
     - survivorObjective: `Lau cảm biến & mở Kho Mật (hỏi DCA mật mã)`
     - infectedObjective: `Canh giữ Kho Mật`
     - taskPool: Cửa Kho Mật (tick `isMandatory`) + 2 Clean Wall. `activeCount 2`, `requiredCount 0`.
     - completionNoiseRadius `30`.
   - **[2] VACCINE**
     - survivorObjective: `Tìm 3 trang công thức & pha Vaccine`
     - infectedObjective: `Phá Trạm Pha Chế`
     - taskPool: `ChemicalMixingStation`.
3. Tạo GameObject **`ExtractionZone`** cạnh Cổng: thêm `BoxCollider` (khoảng 6×3×6) + `ExtractionZone`, kéo vào ô `Extraction Zone` của MatchFlowManager.
4. Tạo GameObject **`MatchHUD`**, thêm `MatchObjectiveHUD`, gán font `SVN-Avo Bold SDF`.
5. Kiểm tra trong scene có **`WinScreenUI`**.
6. Cửa Kho Mật: trên `BioAutoDoorController` tick **`Start Locked For Password`**. Trên `DoorPasswordBoard` thêm **`GameTaskObject`** (displayName: `Mở Kho Mật`).
7. `TaskManager` tự chuyển sang chế độ giai đoạn khi thấy `MatchFlowManager`. Scene nào không có component này vẫn chạy kiểu cũ (random 3 task).

> **Mẹo test 1 mình:** dùng `RoleTestOverride`. Không có Survivor thì luật “hết Survivor” tự tắt, nên trận không kết thúc ngay.

---

## 12. Lớp giáo dục gắn với lối chơi (Pillar 3)

| Khoảnh khắc trong trận | Khái niệm y tế công cộng |
|---|---|
| GĐ1: khôi phục hạ tầng | Hạ tầng y tế là điều kiện tiên quyết khi ứng phó dịch |
| GĐ2: DCA đọc camera, giải mã | Giám sát dịch tễ, chia sẻ thông tin |
| Quiz Terminal → buff | Kiến thức đúng giúp hành động nhanh hơn |
| GĐ3: pha công thức từ nhiều nguồn | Phát triển vaccine cần dữ liệu từ nhiều nhóm nghiên cứu |
| Cứu đồng đội | Điều trị sớm giúp hồi phục |
| Màn kết thúc | Educational Insight theo lý do thắng/thua (**đã code**) |

---

## 13. Đã làm sẵn trong code (nhánh `Phuc-Infected-Version2`)

| File | Nội dung |
|---|---|
| `Assets/Script/Game/MatchFlow/MatchFlowManager.cs` | **Mới.** Briefing → Phase 1..N → Sơ tán → Kết thúc. Đồng hồ trận, hiệp phụ, Infected thắng khi mọi Survivor gục hoặc hết giờ, EXP và noise khi xong phase, WinScreen theo góc nhìn người xem, Educational Insight |
| `Assets/Script/Game/MatchFlow/ExtractionZone.cs` | **Mới.** Vùng sơ tán + visual bật ở giai đoạn cuối |
| `Assets/Script/UI/MatchObjectiveHUD.cs` | **Mới.** HUD tự dựng: đồng hồ, giai đoạn, mục tiêu theo vai, tiến độ, thanh sơ tán, banner |
| `Assets/Script/Game/TaskManager.cs` | Chế độ giai đoạn (`SetPhaseTasks`, `TasksIndexed`). Chống cộng trùng task. Sửa lỗi `RequiredTotalTasks` sai khi số task mandatory lớn hơn `tasksToActivate` |
| `Assets/Script/UI/WinScreenUI.cs` | Thêm `Show(bool, string subtitle)` |
| `Assets/Script/PasswordDoor/DoorPasswordBoard.cs` | Mở cửa đúng mã thì báo `GameTaskObject` (nếu có). Chưa tới giai đoạn thì không cho nhập mã |
| `Assets/Script/Game/ChemicalMixingStation.cs` | Chưa tới giai đoạn thì không cho pha (chặn cả phía host) |
| `Assets/Script/DCA/BioAutoDoorController.cs` | Thêm `startLockedForPassword` |
