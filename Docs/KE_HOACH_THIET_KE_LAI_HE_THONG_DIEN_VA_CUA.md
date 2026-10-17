# ⚡ KẾ HOẠCH THIẾT KẾ LẠI HỆ THỐNG ĐIỆN, E-BOX, MÁY BIẾN ÁP VÀ KHÓA CỬA (OUTBREAK)

> [!IMPORTANT]
> **Mục tiêu cốt lõi:**
> 1. Thiết lập **kiến trúc cây phụ thuộc 4 tầng rõ ràng**: Máy cấp nhiên liệu $\rightarrow$ Máy chỉnh điện áp chính $\rightarrow$ Điện tổng $\rightarrow$ Tủ E-Box phân phối $\rightarrow$ Từng phòng & Thiết bị.
> 2. **Cơ chế dự phòng song song E-Box**: Mỗi phòng thường có 2 E-Box, chỉ cần **1 trong 2 E-Box hoạt động** là phòng có điện. Quái vật muốn cắt điện phòng phải phá **cả 2 E-Box**.
> 3. **Ngoại lệ TechRoom**: Yêu cầu đồng thời Điện tổng + ít nhất 1 E-Box + Máy biến áp TechRoom hoạt động bình thường + Điện áp đầu ra đạt chuẩn.
> 4. **Hệ thống Cửa & Bảng mật mã (Keypad)**: Keypad chỉ hoạt động khi phòng có điện; nhập đúng mật mã sẽ mở **tất cả các cửa được đăng ký thuộc phòng đó**; mất điện giữa chừng phải đóng/khóa UI ngay lập tức; cửa tuân thủ quy tắc **Freeze State** (không tự sập khi mất điện).
> 5. **Multiplayer State Authority**: 100% logic quyết định trạng thái do Host/StateAuthority phê duyệt qua Photon Fusion, đồng bộ cho late-joiners, không race condition.

---

## 1. Kiến Trúc Hệ Thống Điện 4 Tầng & Ngoại Lệ TechRoom

```
┌─────────────────────────────────────────────────────────────────────────────────┐
│ TẦNG 1: MÁY CẤP NGUYÊN LIỆU ĐIỆN (Fuel Generator / Power Supply)                 │
│ - Người chơi thu thập item_energy (Canister) và nạp vào máy                      │
│ - Có nguyên liệu là điều kiện cần nhưng CHƯA CÓ ĐIỆN TỔNG                        │
└──────────────────────────────────────┬──────────────────────────────────────────┘
                                       │ (Đã cấp đủ nguyên liệu & đang chạy)
                                       ▼
┌─────────────────────────────────────────────────────────────────────────────────┐
│ TẦNG 2: MÁY CHỈNH ĐIỆN ÁP CHÍNH (Main Voltage Controller / Main Transformer)    │
│ - Cần có nguyên liệu đầu vào mới cho phép khởi động / vận hành                  │
│ - Người chơi hoàn thành căn chỉnh điện áp (Minigame / Calibration)               │
│ - Có trạng thái hư hỏng riêng (bị Infected phá hoại)                            │
└──────────────────────────────────────┬──────────────────────────────────────────┘
                                       │ (Đang chạy hợp lệ)
                                       ▼
┌─────────────────────────────────────────────────────────────────────────────────┐
│ TẦNG 3: NGUỒN ĐIỆN TỔNG KHU VỰC (Main Power System - IsMainPowerOnline)         │
│ - Công thức: MainPower = FuelSupplied AND MainVoltageOperational                 │
│ - Nếu mất điện tổng: TOÀN BỘ CĂN CỨ MẤT ĐIỆN!                                   │
│ - Không phòng nào được tự bật điện độc lập khi điện tổng mất                     │
└───────────────────┬─────────────────────────────────────────┬───────────────────┘
                    │                                         │
                    ▼ (Cấp nguồn chung)                       ▼ (Đường cao thế)
┌──────────────────────────────────────┐  ┌───────────────────────────────────────┐
│ TẦNG 4A: CÁC PHÒNG TIÊU CHUẨN        │  │ TẦNG 4B: PHÒNG KỸ THUẬT (TECHROOM)    │
│ (Cold Storage, Vaccine Lab...)       │  │ (Phòng đặc thù công suất cao)         │
│                                      │  │                                       │
│ 2 E-Box Song Song (Dự Phòng):        │  │ 2 E-Box Song Song + MÁY BIẾN ÁP PHỤ:  │
│ - E-Box A: Sống / Hỏng               │  │ - E-Box A: Sống / Hỏng                │
│ - E-Box B: Sống / Hỏng               │  │ - E-Box B: Sống / Hỏng                │
│ - Đường cấp điện: EBoxA OR EBoxB     │  │ - Máy biến áp Tech: Sống / Hỏng       │
│                                      │  │ - Chuẩn điện áp: Đạt / Chưa đạt       │
│ RoomPowered = MainPower AND          │  │                                       │
│               (EBoxA OR EBoxB)       │  │ TechRoomPowered = MainPower AND       │
│                                      │  │                   (EBoxA OR EBoxB) AND│
│                                      │  │                   TransformerGood AND │
│                                      │  │                   VoltageSatisfied    │
└───────────────────┬──────────────────┘  └───────────────────┬───────────────────┘
                    │                                         │
                    ▼                                         ▼
┌─────────────────────────────────────────────────────────────────────────────────┐
│ TẦNG 5: HỆ THỐNG THIẾT BỊ, CỬA VÀ BẢNG MẬT KHẨU (Per-Room Scope)                │
│ - Đèn phòng: Sáng bình thường khi có điện, Chớp/Tối khi mất điện                │
│ - Keypad: Chỉ mở nguồn khi phòng có điện (IsRoomPowered == true)                │
│ - Nhập đúng Pass: Mở ĐỒNG LOẠT TẤT CẢ CỬA thuộc danh sách của phòng             │
│ - Khi mất điện: Freeze State (Cửa mở giữ nguyên mở, cửa đóng giữ nguyên đóng)   │
└─────────────────────────────────────────────────────────────────────────────────┘
```

---

## 2. Sơ Đồ Luồng Điện Chi Tiết (Mermaid Diagram)

```mermaid
graph TD
    classDef source fill:#1e3a5f,stroke:#3b82f6,stroke-width:2px,color:#fff;
    classDef grid fill:#14532d,stroke:#22c55e,stroke-width:2px,color:#fff;
    classDef ebox fill:#713f12,stroke:#eab308,stroke-width:2px,color:#fff;
    classDef logic fill:#4c1d95,stroke:#a855f7,stroke-width:2px,color:#fff;
    classDef room fill:#312e81,stroke:#6366f1,stroke-width:2px,color:#fff;
    classDef tech fill:#831843,stroke:#ec4899,stroke-width:2px,color:#fff;
    classDef door fill:#0f766e,stroke:#14b8a6,stroke-width:2px,color:#fff;
    classDef off fill:#450a0a,stroke:#ef4444,stroke-width:2px,color:#fff;

    subgraph L1 ["Tầng 1: Cấp Nhiên Liệu"]
        FUEL["⛽ Máy Cấp Nguyên Liệu<br/>(Nạp Canister Xăng)"]:::source
        FUEL_STATE{"Có Nhiên Liệu?<br/>(FuelTimer.IsRunning)"}:::logic
        FUEL --> FUEL_STATE
    end

    subgraph L2 ["Tầng 2: Điều Chỉnh Điện Áp Chính"]
        VOLT_CTRL["🎛️ Máy Chỉnh Điện Áp Chính<br/>(Minigame Calibration)"]:::source
        VOLT_STATE{"Điện Áp Chuẩn?<br/>(IsRepaired & !Sabotaged)"}:::logic
        FUEL_STATE -->|Đã có nhiên liệu| VOLT_CTRL
        VOLT_CTRL --> VOLT_STATE
    end

    subgraph L3 ["Tầng 3: Lưới Điện Tổng"]
        MAIN_POWER{"⚡ NGUỒN ĐIỆN TỔNG<br/>(IsMainPowerOnline)"}:::grid
        VOLT_STATE -->|ĐẠT CẢ 2: Xăng + Áp| MAIN_POWER
    end

    subgraph L4A ["Tầng 4A: Phòng Tiêu Chuẩn (Vaccine Lab, Cold Storage...)"]
        MAIN_POWER -->|Nhánh cấp điện| EBOX_N1["🔌 E-Box A"]:::ebox
        MAIN_POWER -->|Nhánh cấp điện| EBOX_N2["🔌 E-Box B"]:::ebox
        EBOX_N1 --> OR_NORM{"🔀 Cổng OR<br/>EBoxA || EBoxB"}:::logic
        EBOX_N2 --> OR_NORM
        OR_NORM --> ROOM_NORM{"💡 Phòng Thường CÓ ĐIỆN"}:::room
        ROOM_NORM --> KEYPAD_NORM["🔢 Keypad Phòng Thường<br/>(Sáng đèn cho phép nhập)"]:::door
        KEYPAD_NORM -->|Nhập đúng mã phòng| DOORS_NORM["🚪 MỞ TOÀN BỘ CỬA PHÒNG<br/>(Danh sách roomDoors)"]:::door
    end

    subgraph L4B ["Tầng 4B: Ngoại Lệ Phòng Kỹ Thuật (TechRoom)"]
        direction TB

        subgraph S_TECH_EBOX ["🔌 Hệ Thống 2 E-Box Riêng Của TechRoom (Song Song Dự Phòng)"]
            EBOX_T1["🔌 E-Box 1 TechRoom<br/>(Hộp điện riêng trong phòng)"]:::ebox
            EBOX_T2["🔌 E-Box 2 TechRoom<br/>(Hộp điện riêng trong phòng)"]:::ebox
            OR_TECH{"🔀 CỔNG OR DỰ PHÒNG TECH<br/>E-Box 1 || E-Box 2<br/>(Chỉ cần 1 hộp sống)"}:::logic
            EBOX_T1 --> OR_TECH
            EBOX_T2 --> OR_TECH
        end

        subgraph S_TECH_TRANS ["⚙️ Thiết Bị Bổ Trợ Đặc Thù TechRoom"]
            TECH_TRANS["⚙️ Máy Biến Áp TechRoom<br/>(Secondary Regulator)"]:::tech
            TRANS_CHECK{"Biến Áp Tốt &<br/>Điện Áp Đạt Yêu Cầu 220V?"}:::tech
            TECH_TRANS --> TRANS_CHECK
        end

        MAIN_POWER ==>|Đường cấp nguồn| EBOX_T1
        MAIN_POWER ==>|Đường cấp nguồn| EBOX_T2
        MAIN_POWER ==>|Đường cao thế| TECH_TRANS

        AND_TECH{"⚡ ĐỦ CẢ 3 YẾU TỐ?<br/>1. Điện tổng Online<br/>2. Ít nhất 1 E-Box Tech tốt<br/>3. Biến áp Tech tốt (220V)"}:::logic

        OR_TECH -->|Ít nhất 1 E-Box Tech tốt| AND_TECH
        TRANS_CHECK -->|Biến áp Tech đạt 220V| AND_TECH

        AND_TECH -->|THỎA MÃN TẤT CẢ| TECH_POWERED["💡 TECHROOM CÓ ĐIỆN<br/>(Đèn phòng bật, Keypad nhận điện)"]:::room
        AND_TECH -->|THIẾU 1 TRONG 3 (hoặc hỏng cả 2 E-Box)| TECH_OFF["❌ TECHROOM MẤT ĐIỆN"]:::off

        TECH_POWERED --> KEYPAD_TECH["🔢 Keypad Kho Mật Tech<br/>(Bật nguồn cho bấm [E])"]:::door
        KEYPAD_TECH -->|Nhập đúng mã Morse| DOORS_TECH["🚪 MỞ TẤT CẢ CỬA TECHROOM<br/>(Cả Door_04 và Door_06 cùng mở!)"]:::door
    end
```

> [!IMPORTANT]
> **LƯU Ý CỐT LÕI: TechRoom cũng có 2 E-Box riêng biệt hoạt động song song!**
> * TechRoom **KHÔNG** bị bỏ qua E-Box; phòng này có **2 E-Box riêng (E-Box 1 & E-Box 2)** nằm ngay trong khuôn viên phòng (đã cấu hình sẵn trong `Map_bio_1_V2.unity`: `eBox1` ID `600156464`, `eBox2` ID `228132497`).
> * Máy biến áp TechRoom là **thiết bị bổ sung bắt buộc thứ 3**, **KHÔNG THAY THẾ** 2 E-Box của TechRoom.
> * Nếu Infected vào TechRoom giật đứt dây cả 2 E-Box này $\rightarrow$ TechRoom mất điện lập tức dù máy biến áp còn tốt!
> * Nếu 1 E-Box bị phá nhưng E-Box còn lại còn tốt VÀ máy biến áp còn tốt $\rightarrow$ TechRoom vẫn có điện bình thường!

---

## 3. Bảng Trạng Thái Hoạt Động & Hư Hỏng Của Từng Thiết Bị

| Thiết Bị | Trạng Thái Hoạt Động (Normal) | Trạng Thái Hư Hỏng / Hết Nhiên Liệu (Failed) | Tác Động Khi Hỏng Lên Hệ Thống | Cách Sửa Chữa (Survivor) / Phá Hoại (Infected) |
| :--- | :--- | :--- | :--- | :--- |
| **Máy Cấp Nguyên Liệu** (`FuelGenerator`) | Đã nạp Canister, bộ đếm `FuelTimer` đang chạy (> 0s). | Hết thời gian nhiên liệu hoặc bị Infected giữ [E] cắt nguồn. | **Toàn khu vực mất điện tổng lập tức**. Toàn bộ các phòng mất điện. | **Survivor**: Cầm `item_energy` bấm [E] nạp.<br/>**Infected**: Giữ [E] 2.7s rút 90s nhiên liệu. |
| **Máy Chỉnh Điện Áp Chính** (`MainVoltageController`) | Đã hoàn thành cân chỉnh điện áp, không bị chập/phá. | Bị Infected đập phá hoặc chưa qua thao tác điều chỉnh điện áp. | **Mất điện tổng lập tức**. E-Box các phòng dù tốt cũng không có điện. | **Survivor**: Bấm [E] làm minigame cân chỉnh điện áp.<br/>**Infected**: Giữ [E] đập 3 nhát làm hỏng máy. |
| **E-Box A (Phòng Thường / Tech)** | Đã nối xong dây (`IsFixed == true`), không bị giật dây. | Bị Infected giật đứt dây (`IsSabotaged == true`). | **Phòng vẫn CÓ ĐIỆN** nếu E-Box B còn tốt (Cơ chế dự phòng). | **Survivor**: Bấm [E] nối lại dây điện.<br/>**Infected**: Giữ [E] 2.7s (3 nhát đập) giật dây. |
| **E-Box B (Phòng Thường / Tech)** | Đã nối xong dây (`IsFixed == true`), không bị giật dây. | Bị Infected giật đứt dây (`IsSabotaged == true`). | **Phòng vẫn CÓ ĐIỆN** nếu E-Box A còn tốt. Chỉ sập điện khi **cả 2 E-Box đều hỏng**. | Tương tự E-Box A. |
| **Máy Biến Áp TechRoom** (`TechTransformer`) | Hoạt động bình thường, điện áp đầu ra đạt chuẩn yêu cầu. | Bị Infected phá hoại hoặc chập mạch điện áp. | **Chỉ riêng TechRoom mất điện**. Các phòng khác không bị ảnh hưởng. | **Survivor**: Bấm [E] sửa chữa / căn chỉnh lại biến áp.<br/>**Infected**: Giữ [E] đập phá biến áp. |
| **Keypad Bảng Mật Mã** (`DoorPasswordBoard`) | Được cấp nguồn từ phòng (`IsRoomPowered == true`), đèn sáng. | Phòng mất điện $\rightarrow$ Keypad ngắt nguồn, tắt đèn. | **Không thể bấm [E]**, không mở được cửa kho mật. Mất điện khi đang gõ sẽ tự đóng UI. | Phục hồi điện phòng (sửa E-Box hoặc điện tổng) để bật lại Keypad. |

---

## 4. Công Thức Logic Xác Định Phòng Có Điện

### 4.1. Nguồn Điện Tổng (Main Power Grid)
$$\text{MainPowerAvailable} = \text{FuelSupplied} \land \text{MainVoltageOperational}$$

Trong đó:
* $\text{FuelSupplied}$: Máy phát điện chính có nhiên liệu (`FuelTimer.IsRunning && !FuelTimer.Expired`).
* $\text{MainVoltageOperational}$: Máy chỉnh điện áp chính hoạt động bình thường (`IsRepaired && !IsSabotaged`).

### 4.2. Đường Cấp Điện E-Box Dự Phòng Song Song (E-Box Redundancy)
Đối với phòng có 2 E-Box (A và B):
$$\text{EBoxPathwayOperational} = \text{EBoxA.IsOperational} \lor \text{EBoxB.IsOperational}$$

* Không dùng điều kiện AND ($\land$).
* Nếu phòng chỉ có 1 E-Box duy nhất: $\text{EBoxPathwayOperational} = \text{EBoxA.IsOperational}$.
* Nếu phòng không có E-Box nào (phòng hở/hành lang): $\text{EBoxPathwayOperational} = \text{True}$.

### 4.3. Phòng Tiêu Chuẩn (Standard Rooms: Cold Storage, Vaccine Lab...)
$$\text{StandardRoomPowered} = \text{MainPowerAvailable} \land \text{EBoxPathwayOperational}$$

### 4.4. Phòng Kỹ Thuật (TechRoom - Ngoại Lệ Đặc Biệt)
$$\text{TechRoomPowered} = \text{MainPowerAvailable} \land \text{EBoxPathwayOperational} \land \text{TransformerOperational} \land \text{VoltageRequirementSatisfied}$$

> [!NOTE]
> * **Không tạo nguồn điện độc lập:** Máy biến áp TechRoom không thể tự cấp điện nếu $\text{MainPowerAvailable} = \text{False}$ hoặc cả 2 E-Box TechRoom đều hỏng.
> * **Tự động đánh giá lại:** Khi bất kỳ thành phần nào (Máy phát, Biến áp chính, Biến áp Tech, E-Box A, E-Box B) thay đổi trạng thái, sự kiện đánh giá sẽ chạy lại ngay lập tức để cập nhật $\text{TechRoomPowered}$.

---

## 5. Ngoại Lệ & Yêu Cầu Điện Áp Của TechRoom

### 5.1. Cơ Chế Điện Áp Đầu Ra Tối Giản & Phù Hợp Gameplay
Theo yêu cầu không thêm hệ thống mô phỏng điện vật lý phức tạp, điều kiện điện áp của TechRoom được mô hình hóa tinh gọn như sau:

1. **Thông Số Điện Áp (`OutputVoltage`)**:
   * Chuẩn vận hành TechRoom: `RequiredVoltage = 220V` (ngưỡng dung sai $\pm 5\%$, tức $209\text{V} - 231\text{V}$).
   * Khi máy biến áp ở trạng thái bình thường (Operational): `OutputVoltage = 220V` $\rightarrow$ `VoltageRequirementSatisfied = True`.
   * Khi máy biến áp bị phá hoại hoặc quá tải: `OutputVoltage = 0V` (hoặc điện áp chập chờn) $\rightarrow$ `VoltageRequirementSatisfied = False`.
2. **Tương thích Minigame hiện có**:
   * Tái sử dụng `Stage2_Voltage.cs` hoặc `GeneratorPuzzleInteractable` (vòng 2 chỉnh áp) để người chơi gạt cầu dao/công tắc đưa điện áp về mốc chuẩn.
   * Khi minigame hoàn thành, cờ `IsVoltageCalibrated = true` được lưu vào trạng thái của máy biến áp.
3. **Phụ thuộc Nguồn Vào**:
   * Nếu điện tổng bị ngắt, điện áp đầu vào của biến áp bằng 0 $\rightarrow$ Biến áp tự động ngắt đầu ra dù bên trong không hỏng.

---

## 6. Luồng Nhập Mật Khẩu Và Mở Cửa (Door & Keypad Flow)

### 6.1. Quy Tắc Phạm Vi Cửa (Room-Scope Doors)
Mỗi phòng `RoomPowerZone` quản lý một danh sách đăng ký các cánh cửa thuộc quyền quản lý của phòng: `List<BioAutoDoorController> roomDoors`.

* **Nhập đúng mật mã**: Bảng Keypad gửi lệnh mở khóa lên phòng $\rightarrow$ Phòng gọi `UnlockAndOpenAllRoomDoors()`:
  * **Mở đồng loạt tất cả các cánh cửa được gán cho phòng đó** (ví dụ TechRoom mở cả 2 cửa: `Door_04` và `Door_06`).
  * Tuyệt đối không mở các cửa của phòng khác (Cold Storage, Vaccine Lab...).
  * Trạng thái mở khóa mật mã được lưu vĩnh viễn cho phòng đó trong ván (`IsPasswordUnlocked = true`).

### 6.2. Luồng Kiểm Tra Điện & Xử Lý Sự Cố Khi Đang Nhập Mã

```mermaid
sequenceDiagram
    autonumber
    actor Player as Survivor / Player
    participant KP as Keypad (DoorPasswordBoard)
    participant UI as PasswordDoorUI
    participant Room as RoomPowerZone
    participant Grid as PowerGridManager
    participant Doors as Room Doors (BioAutoDoorController)

    Note over Player,KP: 1. TIẾP CẬN & KIỂM TRA ĐIỆN
    Player->>KP: Đến gần và nhìn vào bảng Keypad
    KP->>Room: Kiểm tra IsRoomPowered?
    alt Phòng không có điện (!IsRoomPowered)
        Room-->>KP: Mất điện (False)
        KP-->>Player: Prompt: "⚠️ Bảng mật khẩu chưa có điện!" (Không cho bấm E)
    else Phòng có điện (IsRoomPowered == true)
        Room-->>KP: Có điện (True)
        KP-->>Player: Prompt: "[E] Nhập Mật Khẩu Cửa"
        Player->>KP: Bấm [E]
        KP->>UI: Open(Player, Board)
        UI-->>Player: Mở giao diện Numpad nhập mã
    end

    Note over Player,UI: 2. ĐANG NHẬP MẬT MÃ MÀ BỊ CÚP ĐIỆN
    opt Quái vật phá E-Box / Cắt điện tổng
        Grid->>Room: Điện sập!
        Room->>KP: SetPowered(false)
        Room->>UI: Phát tín hiệu PowerLost / UI tự phát hiện
        UI->>UI: Vô hiệu hóa nút số & Enter ngay lập tức!
        UI->>Player: Hiện thông báo: "⚠️ MẤT ĐIỆN! BÀN PHÍM BỊ NGẮT NGUỒN"
        UI->>UI: Tự động đóng UI sau 1.0s, hoàn trả chuột & camera
    end

    Note over Player,Doors: 3. XÁC THỰC MẬT KHẨU & MỞ CỬA PHÒNG
    Player->>UI: Nhập đủ 4 số & bấm ENTER
    UI->>KP: SubmitPassword(inputCode)
    KP->>Room: Kiểm tra IsRoomPowered lần cuối
    alt Phòng vẫn có điện & Mã đúng
        KP->>Room: UnlockAndOpenAllRoomDoors()
        Room->>Doors: Mở đồng loạt tất cả cửa thuộc phòng!
        Doors-->>Player: Cửa phòng trượt mở hoàn toàn
    else Mã sai
        KP->>Doors: Báo động sai mã (tăng WrongAttempts)
        UI-->>Player: Báo sai mã đỏ / còi báo động vang lên
    end
```

### 6.3. Quy Tắc Trạng Thái Cửa Khi Mất Điện (Freeze State Rule)
Tuyệt đối tuân thủ nguyên tắc **Đóng băng trạng thái hiện tại (Freeze State)**:
1. **Cửa đang MỞ mà bị mất điện**: Giữ nguyên trạng thái **MỞ**! Không được tự ý sập xuống kẹt người chơi.
2. **Cửa đang ĐÓNG mà bị mất điện**: Giữ nguyên trạng thái **ĐÓNG**! Không tự bung mở trong bóng tối.
3. **Timer DCA Lockdown (45s)**: Nếu đang đếm ngược thời gian đóng cửa mà bị cúp điện, bộ đếm **tạm dừng đếm** (`FixedUpdateNetwork` đóng băng timer). Khi có điện trở lại, bộ đếm chạy nốt số giây còn lại rồi mới mở lại.
4. **Bảng điều khiển DCA Tablet**: Vô hiệu hóa nút tương tác (`interactable = false`), hiển thị nhãn nguyên nhân mất điện cụ thể:
   * `⚠️ HẾT NHIÊN LIỆU PHÁT ĐIỆN`
   * `⚠️ HỎNG BIẾN ÁP CHÍNH`
   * `⚠️ HỎNG BIẾN ÁP PHỤ (TECH)`
   * `⚠️ HỎNG HỘP E-BOX PHÒNG`

---

## 7. Danh Sách File / Class Hiện Có Cần Thay Đổi

| STT | File & Class | Vị Trí Trong Dự Án | Trách Nhiệm Hiện Tại | Các Điểm Cần Thay Đổi / Bổ Sung |
| :---: | :--- | :--- | :--- | :--- |
| **1** | [PowerGridManager.cs](file:///c:/Users/TRIEU/OneDrive/Desktop/Marterial%20Game/OUTBREAK_CAPSTONES_V1/Assets/Script/Game/PowerGridManager.cs) | `Assets/Script/Game/` | Quản lý cây nguồn điện tổng và thứ cấp | - Loại bỏ polling dư thừa trong `Update()`, chuyển sang hướng sự kiện.<br/>- Đảm bảo logic: `IsMainPowerOnline = IsMainGeneratorOnline && IsMainTransformerOnline`.<br/>- Cập nhật hàm đánh giá chuẩn xác cho `IsTechRoomPowerAvailable`. |
| **2** | [FuelGeneratorInteractable.cs](file:///c:/Users/TRIEU/OneDrive/Desktop/Marterial%20Game/OUTBREAK_CAPSTONES_V1/Assets/Script/Interaction/Implementations/FuelGeneratorInteractable.cs) | `Assets/Script/Interaction/Implementations/` | Máy phát điện cần nạp nhiên liệu | - **Gỡ bỏ lời gọi tắt** `PowerZoneController.Instance?.SetPower(running)` vi phạm tầng điện áp.<br/>- Báo trạng thái nhiên liệu lên `PowerGridManager`.<br/>- Rõ ràng hóa thuộc tính `IsFuelSupplied`. |
| **3** | [GeneratorPuzzleInteractable.cs](file:///c:/Users/TRIEU/OneDrive/Desktop/Marterial%20Game/OUTBREAK_CAPSTONES_V1/Assets/Script/GeneratorPuzzle/GeneratorPuzzleInteractable.cs) | `Assets/Script/GeneratorPuzzle/` | Tương tác máy chỉnh điện áp chính & biến áp | - Thêm kiểm tra điều kiện đầu vào: Chưa cấp nhiên liệu thì không cho phép tương tác/vận hành.<br/>- Bổ sung cơ chế hư hỏng / bị phá hoại cho Infected (`Sabotage`). |
| **4** | [RoomPowerZone.cs](file:///c:/Users/TRIEU/OneDrive/Desktop/Marterial%20Game/OUTBREAK_CAPSTONES_V1/Assets/Script/Game/RoomPowerZone.cs) | `Assets/Script/Game/` | Quản lý điện độc lập từng phòng | - Hỗ trợ danh sách E-Box linh hoạt (`List<EBoxInteraction>` hoặc 2 E-Box `eBox1, eBox2`).<br/>- Bổ sung hàm `UnlockAndOpenAllRoomDoors()` mở toàn bộ cửa phòng khi giải đúng mật mã.<br/>- Thêm cờ `[Networked] public NetworkBool NetworkedIsPasswordUnlocked`.<br/>- Kiểm tra chuẩn xác điều kiện TechRoom bao gồm cả Máy biến áp Tech & Điện áp yêu cầu. |
| **5** | [EBoxInteraction.cs](file:///c:/Users/TRIEU/OneDrive/Desktop/Marterial%20Game/OUTBREAK_CAPSTONES_V1/Assets/Script/WireTask/EBoxInteraction.cs) | `Assets/Script/WireTask/` | Hộp điện E-Box nối dây & bị phá | - Giữ nguyên logic nối dây và đập phá hiện có.<br/>- Đảm bảo phát sự kiện `OnEBoxFixedStateChanged` chuẩn xác khi đổi trạng thái sống/hỏng. |
| **6** | [BioAutoDoorController.cs](file:///c:/Users/TRIEU/OneDrive/Desktop/Marterial%20Game/OUTBREAK_CAPSTONES_V1/Assets/Script/DCA/BioAutoDoorController.cs) | `Assets/Script/DCA/` | Điều khiển cửa tự động trượt Bio Door | - **Sửa lỗi tự đóng sập khi mất điện**: Sửa `SetPowerState(false)` tuân thủ Freeze State (cửa đang mở giữ nguyên mở).<br/>- Đóng băng bộ đếm `lockdownDuration` trong `FixedUpdateNetwork` khi `!IsPowered`. |
| **7** | [DoorPasswordBoard.cs](file:///c:/Users/TRIEU/OneDrive/Desktop/Marterial%20Game/OUTBREAK_CAPSTONES_V1/Assets/Script/PasswordDoor/DoorPasswordBoard.cs) | `Assets/Script/PasswordDoor/` | Bảng Keypad nhập mã Morse | - Thay vì chỉ mở 1 cửa `targetDoorController`, khi giải đúng mật mã sẽ gọi qua `Zone.UnlockAndOpenAllRoomDoors()`.<br/>- Chặn triệt để tương tác khi `!IsPowered`. |
| **8** | [PasswordDoorUI.cs](file:///c:/Users/TRIEU/OneDrive/Desktop/Marterial%20Game/OUTBREAK_CAPSTONES_V1/Assets/Script/PasswordDoor/PasswordDoorUI.cs) | `Assets/Script/PasswordDoor/` | Giao diện Numpad nhập mật khẩu | - Bổ sung kiểm tra mất điện trong lúc đang mở UI: Vô hiệu hóa nút bấm ngay lập tức và tự đóng UI sau thông báo cảnh báo. |
| **9** | [BioAutoDoorButton.cs](file:///c:/Users/TRIEU/OneDrive/Desktop/Marterial%20Game/OUTBREAK_CAPSTONES_V1/Assets/Script/DCA/BioAutoDoorButton.cs) | `Assets/Script/DCA/` | Nút bấm điều khiển cửa trên DCA Dashboard / Tablet | - Cập nhật nhãn trạng thái hiển thị chuẩn xác nguyên nhân mất điện theo cây phụ thuộc mới. |
| **10** | [GameCheatTool.cs](file:///c:/Users/TRIEU/OneDrive/Desktop/Marterial%20Game/OUTBREAK_CAPSTONES_V1/Assets/Script/Dev/GameCheatTool.cs) | `Assets/Script/Dev/` | Menu phím tắt kiểm thử nhanh (F1 / ~) | - Bổ sung các nút test độc lập cho từng tình huống: Test mất nhiên liệu, test hỏng biến áp chính, test hỏng biến áp Tech, test E-Box song song, test mở cửa phòng theo nhóm. |

---

## 8. Những Class Cần Tạo Mới Hoặc Refactor

> [!TIP]
> **Nguyên tắc thiết kế:** Không tạo tràn lan các class mới gây phân mảnh dự án. Ưu tiên mở rộng các class hiện có.

1. **`TechRoomTransformer.cs` (Khuyến nghị tạo mới tinh gọn)**:
   * **Mục đích**: Gắn lên máy biến áp của phòng TechRoom để quản lý trạng thái hoạt động riêng (`IsOperational`), yêu cầu điện áp (`OutputVoltage = 220f`, `IsVoltageSatisfied = true`), và cho phép Infected đập phá (Sabotage).
   * **Tương thích**: Kế thừa hoặc kết hợp với `GameTaskObject` để đồng bộ mạng Photon Fusion và điều hướng nhiệm vụ.
   * *Nếu không tạo class mới*: Có thể mở rộng `GeneratorPuzzleInteractable.cs` thêm cờ phân loại `isTechRoomTransformer` và thông số điện áp.

2. **Dữ liệu cấu hình phòng `RoomPowerZone` (Refactor nội bộ)**:
   * Mở rộng trường danh sách cửa: `List<BioAutoDoorController> roomDoors` (đã có sẵn trong class, bổ sung logic mở đồng loạt).
   * Thêm tham chiếu rõ ràng tới máy biến áp của phòng: `TechRoomTransformer techTransformer`.

---

## 9. Kế Hoạch Triển Khai Theo Từng Giai Đoạn Nhỏ (Phased Roadmap)

```mermaid
gantt
    title Kế Hoạch Triển Khai Nâng Cấp Hệ Thống Điện & Cửa
    dateFormat  X
    axisFormat %s

    section Giai Đoạn 1: Tầng 1 & 2 (Nguồn Tổng)
    FuelGenerator gỡ bypass & đồng bộ nhiên liệu       :p1_1, 0, 1
    Ràng buộc máy điện áp chính phụ thuộc nhiên liệu   :p1_2, 1, 2
    Cơ chế hư hỏng / Sabotage cho máy điện áp chính    :p1_3, 2, 3

    section Giai Đoạn 2: Tầng 4 & E-Box Song Song
    Chuẩn hóa công thức E-Box OR trong RoomPowerZone  :p2_1, 3, 4
    Đồng bộ mạng StateAuthority cho 2 E-Box           :p2_2, 4, 5

    section Giai Đoạn 3: Ngoại Lệ TechRoom
    Cấu hình máy biến áp & yêu cầu điện áp TechRoom    :p3_1, 5, 6
    Tích hợp điều kiện 3 thành phần cho TechRoom      :p3_2, 6, 7

    section Giai Đoạn 4: Cửa & Bảng Mật Mã
    RoomPowerZone mở đồng loạt toàn bộ cửa phòng      :p4_1, 7, 8
    Sửa Freeze State cho BioAutoDoorController        :p4_2, 8, 9
    PasswordDoorUI ngắt khẩn cấp khi mất điện         :p4_3, 9, 10

    section Giai Đoạn 5: Kiểm Thử & Cheat Tool
    Cập nhật GameCheatTool hỗ trợ test kịch bản mới    :p5_1, 10, 11
    Chạy bộ 15 Test Cases & nghiệm thu multiplayer    :p5_2, 11, 12
```

---

## 10. Rủi Ro Về Multiplayer, Race Condition, UI & Tương Thích Scene

| Hạng Mục | Rủi Ro Tiềm Ẩn | Biện Pháp Phòng Ngừa & Giải Pháp Kiến Trúc |
| :--- | :--- | :--- |
| **Race Condition** | Hai client cùng sửa hoặc phá 2 E-Box cùng 1 tick mạng gây lệch trạng thái điện phòng. | **Host-Authoritative duy nhất**: Mọi thao tác đều gửi RPC lên `StateAuthority`. Chỉ StateAuthority mới có quyền gán `NetworkedEBoxFixed` và gọi `EvaluatePower()`. |
| **Vòng lặp cập nhật (Infinite Update Loop)** | Grid thay đổi $\rightarrow$ gọi Room $\rightarrow$ Room gọi Door $\rightarrow$ Door gọi lại Grid/Room gây đơ game. | **Luồng dữ liệu 1 chiều (Top-Down)**: Grid chỉ phát tín hiệu xuống Room; Room phát tín hiệu xuống Door và Keypad. Door và Keypad không bao giờ gọi ngược lại để đổi trạng thái của Room hay Grid. |
| **Late-Joiner Desync** | Người chơi vào sau khi trận đấu đã diễn ra thấy cửa mở nhưng phòng tối hoặc ngược lại. | Tất cả trạng thái cốt lõi đều dùng thuộc tính `[Networked]`. Trong `Spawned()`, Client đọc trực tiếp `NetworkedIsRoomPowered`, `NetworkedIsClosed`, `NetworkedIsMorseUnlocked` để dựng visual ngay lập tức. |
| **UI Freeze / Lockout** | Người chơi đang mở UI gõ mật mã mà bị cúp điện, UI không đóng được khiến chuột bị khóa vĩnh viễn. | `PasswordDoorUI` kiểm tra `_activeBoard.IsPowered` mỗi frame trong `Update()`. Nếu mất điện, tự động gọi `Close()`, trả lại `Cursor.lockState = Locked` và mở lại camera. |
| **Tương thích Scene/Prefab** | Các Scene cũ chưa kéo thả đầy đủ references trong Inspector. | Áp dụng cơ chế **Auto-Find thông minh** trong `Awake()` / `Start()`: Tự tìm theo hierarchy cha/con và theo RoomID, không để null reference gây crash. |

---

## 11. Danh Sách 15 Test Case Toàn Diện (Acceptance Test Suite)

| Mã Test | Kịch Bản Kiểm Thử | Các Bước Thực Hiện | Kết Quả Kỳ Vọng (Pass Criteria) |
| :---: | :--- | :--- | :--- |
| **TC-01** | Chưa cấp nguyên liệu | Vào ván, chưa nạp Canister xăng vào máy phát. Đến máy điện áp chính. | Máy điện áp báo chưa có nguyên liệu đầu vào; không thể tạo điện tổng; toàn map tối. |
| **TC-02** | Có nguyên liệu nhưng chưa chỉnh điện áp | Nạp đủ 3 Canister xăng vào máy phát, không tương tác với máy chỉnh áp. | Máy phát báo đang có nhiên liệu; điện tổng **vẫn TẮT**; các phòng vẫn mất điện. |
| **TC-03** | Đủ nguyên liệu và chỉnh điện áp | Nạp xăng $\rightarrow$ Cân chỉnh xong điện áp trên máy biến áp chính. | Nguồn điện tổng bật (`IsMainPowerOnline = true`); đèn hành lang sáng. |
| **TC-04** | Máy điện áp chính bị phá | Điện tổng đang bật, Infected đến phá máy điện áp chính. | Điện tổng sập ngay lập tức; toàn bộ các phòng và thiết bị mất điện. |
| **TC-05** | Phòng thường: Cả 2 E-Box tốt | Điện tổng có, E-Box A và E-Box B của phòng Vaccine Lab đều hoạt động. | Phòng Vaccine Lab sáng đèn, máy móc hoạt động bình thường. |
| **TC-06** | Phòng thường: E-Box A hỏng, B tốt | Infected giật đứt dây E-Box A của Vaccine Lab. | **Phòng Vaccine Lab VẪN CÓ ĐIỆN** (E-Box B gánh dự phòng); đèn không tắt. |
| **TC-07** | Phòng thường: E-Box B hỏng, A tốt | Sửa lại E-Box A, sau đó Infected giật dây E-Box B. | **Phòng Vaccine Lab VẪN CÓ ĐIỆN** (E-Box A gánh dự phòng). |
| **TC-08** | Phòng thường: Cả 2 E-Box đều hỏng | Infected giật đứt dây cả 2 E-Box của Vaccine Lab. | **Phòng Vaccine Lab MẤT ĐIỆN HOÀN TOÀN**; đèn chuyển chớp/tối. |
| **TC-09** | Khôi phục 1 E-Box | Phòng đang mất điện do hỏng cả 2 E-Box, Survivor nối dây xong E-Box A. | **Phòng lập tức có điện trở lại** mà không cần đợi sửa E-Box B. |
| **TC-10** | TechRoom: Biến áp Tech hỏng | Điện tổng có, 2 E-Box TechRoom tốt, nhưng Máy biến áp Tech bị hỏng. | **TechRoom MẤT ĐIỆN**; các phòng khác vẫn sáng bình thường. |
| **TC-11** | TechRoom: Đủ cả 3 điều kiện | Điện tổng có + ít nhất 1 E-Box tốt + Máy biến áp Tech tốt & đạt 220V. | **TechRoom CÓ ĐIỆN**; Keypad Tech sáng đèn cho phép tương tác. |
| **TC-12** | Keypad khi phòng mất điện | Phòng TechRoom mất điện, Survivor đến gần Keypad bấm [E]. | Keypad không mở UI, hiện thông báo `"Bảng mật khẩu chưa có điện"`. |
| **TC-13** | Mở đồng loạt tất cả cửa phòng | TechRoom có điện, Survivor nhập đúng mật mã 4 số. | **Cả 2 cửa của TechRoom (`Door_04` và `Door_06`) cùng trượt mở đồng loạt**! Các cửa phòng khác không mở. |
| **TC-14** | Mất điện trong lúc đang gõ mã | Survivor đang mở UI Numpad gõ số, Infected phá E-Box làm phòng mất điện. | UI Numpad lập tức khóa nút, hiện cảnh báo đỏ và tự đóng; chuột và camera hoàn trả bình thường. |
| **TC-15** | Đồng bộ Multiplayer (Host & Client) | Host và 2 Client cùng trong phòng, Host tắt điện / sửa E-Box / mở cửa. | Cả Host và Client nhìn thấy cùng trạng thái đèn, cửa và E-Box trong cùng 1 tick mạng. |

---

## 12. Các Điểm Cần Lưu Ý & Ghi Nhận Hiện Trạng Thực Tế

1. **Về file plan (`ANTIFACT.md`)**:
   * Kiểm tra trong repository: Không có file tên `ANTIFACT.md`.
   * Thực tế: "Antifact" là cách gọi/gõ của **Artifact** trong hệ thống Antigravity IDE (được lưu tại `brain/<conversation-id>/`).
   * Tài liệu quy hoạch chuẩn đã được tạo thành Artifact này để hiển thị trên giao diện IDE và quản lý phiên bản theo quy chuẩn.
2. **Về tên gọi thiết bị trong code thực tế**:
   * "Máy cấp nguyên liệu điện": Class thực tế là `FuelGeneratorInteractable.cs` (nạp item `item_energy`).
   * "Máy chỉnh điện áp chính": Class thực tế là `GeneratorPuzzleInteractable.cs` kết hợp `PowerGridManager.cs`.
   * "Máy biến áp TechRoom": Được khai báo là `secondaryRegulator` trong `PowerGridManager.cs`.
   * "Hệ thống cửa & Keypad": `BioAutoDoorController.cs` và `DoorPasswordBoard.cs`.
3. **Về Scene hiện tại**:
   * Scene đang phát triển chính: `Assets/Scenes/Trieu/V3/Map_bio_1_V2.unity`.
   * Scene đã cấu hình sẵn 3 phòng: `ColdStorage` (2 E-Box, 2 Cửa), `TechRoom` (2 E-Box, 2 Cửa, 1 Keypad, `requiresSecondaryRegulator = 1`), `VaccineLab` (2 E-Box, 3 Cửa).
   * Cần bảo toàn 100% các GUID và reference hiện có, không làm gãy liên kết prefab/scene khi bước sang giai đoạn triển khai code.
