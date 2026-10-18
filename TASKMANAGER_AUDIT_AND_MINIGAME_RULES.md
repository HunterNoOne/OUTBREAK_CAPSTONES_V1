# BÁO CÁO AUDIT TASKMANAGER & BỘ QUY TẮC TẠO NHIỆM VỤ / MINIGAME — DỰ ÁN OUTBREAK

> **Dự án:** OUTBREAK (Unity 2022.3+ / 2023+ · Photon Fusion Multi-peer Networking)  
> **Tài liệu:** Báo cáo kiểm định kiến trúc nhiệm vụ & Quy tắc chuẩn hóa Minigame  
> **Trạng thái:** Audit hoàn tất · Không thay đổi code / asset trong giai đoạn này  
> **Tác giả:** Đội ngũ Kỹ thuật & Kiến trúc Hệ thống  

---

## 1. Tóm tắt điều hành (Executive Summary)

Sau khi kiểm tra toàn bộ mã nguồn của dự án OUTBREAK (các thư mục `Assets/Script/Game`, `Assets/Script/WireTask`, `Assets/Script/CircuitMinigame`, `Assets/Script/GeneratorPuzzle`, `Assets/Script/CleanWallTask`, `Assets/Script/DrainCleanTask`, `Assets/Script/CameraRepairTask`, `Assets/Script/PasswordDoor`, `Assets/Script/UI`), chúng tôi ghi nhận:

1. **TaskManager hiện tại vận hành theo mô hình Lai (Dual Architecture):**
   - **Chế độ Hồi cốt truyện (Narrative Act State Machine - GDD 7.0):** Đây là chế độ mặc định của `TaskManager` (`TaskManager.cs`, `TaskManager.Acts.cs`, `TaskManager.Tasks.cs`, `TaskManager.Sabotage.cs`, `TaskManager.CameraSlime.cs`). Trận đấu chia thành 4 Hồi (`Act1_Power` → `Act2_Labs` → `Act3_Vaccine` → `Evacuation` → `End`). Các Hồi diễn ra **TUẦN TỰ**, nhưng các nhiệm vụ trong cùng một Hồi có thể làm **SONG SONG**.
   - **Chế độ Giai đoạn (Phase Mode via `MatchFlowManager`):** Khi trong scene có `MatchFlowManager.Instance` đang hoạt động (`IsPhaseMode == true`), `TaskManager` nhường quyền điều phối nhóm task cho `MatchFlowManager.SetPhaseTasks()`.
2. **Nhiệm vụ được đăng ký và lưu trữ thế nào?**
   - Các nhiệm vụ trong game hiện là các `GameObject` được đặt tĩnh trong Scene hoặc Prefab, mang component `GameTaskObject`.
   - Khi game khởi động, `TaskManager` quét toàn bộ scene bằng `FindObjectsByType<GameTaskObject>`, sắp xếp theo tên và tọa độ X (`SortedTasks()`), gán chỉ số số nguyên (`taskIndex`) để đồng bộ qua Photon Fusion RPC (`int[] activeTaskIndices`, `int[] completedTaskIndices`).
   - Tiến trình chỉ lưu trong bộ nhớ RAM runtime của phiên chơi (Photon Fusion Networked Properties và HashSets cục bộ). Game **chưa có và không sử dụng hệ thống save/load dài hạn ra file disk**.
3. **Cơ chế Minigame hiện tại:**
   - Dự án hiện có **6 phân hệ Minigame / Nhiệm vụ tương tác độc lập** với 4 phong cách lập trình khác nhau, dẫn đến thiếu chuẩn hóa:
     - `WireTask` (Nối dây E-Box): Có quản lý session, hỗ trợ Infected phá hoại (`Sabotage`), văng người chơi khi bị phá (`AbortFromSabotage`).
     - `CircuitMinigame` (Mạch điện điều áp phụ): Đã có hệ thống quét nguy hiểm 7m (`Danger Scan`), hỗ trợ nhiều stage liên tiếp.
     - `GeneratorPuzzle` (Máy phát điện 3 vòng: Nối ống, Điện áp, Tần số): Quản lý lưu stage của từng máy phát (`SavedStage`), có Danger Scan.
     - `CleanWallTask` & `DrainCleanTask` (Lau tường & Dọn cống): Chưa có Session Mutex Lock trên mạng (2 người chơi cùng bấm [E] có thể mở 2 canvas cục bộ đè lên nhau).
     - `ChemicalMixingStation` (Tổng hợp Vaccine 4 bước): State Machine hoàn chỉnh đồng bộ mạng bằng Fusion Networked Properties.
     - `CameraRepairTask` & `PasswordDoor`: Tương tác hold/instant kích hoạt hành vi thế giới (bật TV feed, mở cửa).
4. **Vì sao các nhiệm vụ có thể đang phải chạy tuần tự?**
   - Cấp độ vĩ mô (Macro Progression): Cốt truyện GDD 7.0 quy định tuần tự theo Hồi (phải khôi phục điện Hồi 1 thì Hồi 2 mới mở khóa cửa phòng lab; phải có tài liệu và mẫu Hồi 2 mới chế được vaccine Hồi 3).
   - Cấp độ vi mô (Micro Tasks): Trong cùng 1 Hồi, các task (ví dụ: sửa Máy cấp điện, sửa Máy biến áp 1 & 2, nối các E-Box) **chạy hoàn toàn song song**. Tuy nhiên, nếu một nhiệm vụ có nhiều bước (như đong nước → đưa vào lò ấp của trạm Vaccine), logic bước sau đang bị hardcode lồng vào logic bước trước thay vì phân rã thành các Objective con độc lập.

---

## 2. Bằng chứng mã nguồn & Kiến trúc TaskManager hiện tại

### 2.1. Bảng thành phần và đường dẫn file

| Phân hệ | Đường dẫn file chính xác | Class & Interface chính | Trách nhiệm cốt lõi |
| :--- | :--- | :--- | :--- |
| **Core Manager** | `Assets/Script/Game/TaskManager.cs` | `TaskManager : NetworkBehaviour` | Quản lý vòng đời trận đấu, đồng hồ 25:00, kiểm tra thắng/thua, phạt trễ hạn EXP Infected. |
| **Task Registry & Sync** | `Assets/Script/Game/TaskManager.Tasks.cs` | `TaskManager` (partial)<br>`ActTaskMatcher` (static) | Quét danh sách task trong scene, phân loại task theo Hồi, gửi RPC đồng bộ task hoàn thành / active. |
| **Narrative Acts** | `Assets/Script/Game/TaskManager.Acts.cs` | `TaskManager` (partial)<br>`enum EvacSubState` | Tiến trình Hồi 2 (phân tích, tài liệu), Hồi 3 (vaccine), và toàn bộ FSM giai đoạn Sơ tán Helipad (Alpha/Beta). |
| **Sabotage System** | `Assets/Script/Game/TaskManager.Sabotage.cs` | `TaskManager` (partial) | Đồng bộ hành vi Infected giật đứt dây E-Box, mở lại task đã xong, phạt cúp điện 4s. |
| **Camera Slime** | `Assets/Script/Game/TaskManager.CameraSlime.cs` | `TaskManager` (partial) | Đồng bộ Infected ném slime che mờ CCTV và Survivor/DCA lau kính camera. |
| **Task Entity** | `Assets/Script/Game/GameTaskObject.cs` | `GameTaskObject : MonoBehaviour`<br>`enum TaskCategory` | Entity gắn lên GameObject thế giới đại diện cho 1 nhiệm vụ. Lưu trạng thái `IsTaskActive`, `IsCompleted`. |
| **Phase Director** | `Assets/Script/Game/MatchFlow/MatchFlowManager.cs` | `MatchFlowManager : NetworkBehaviour`<br>`MatchPhaseDefinition` | Bộ điều phối giai đoạn thay thế (nếu bật). Chọn pool task ngẫu nhiên + mandatory. |
| **UI Danh sách** | `Assets/Script/UI/TaskListUI.cs`<br>`Assets/Script/UI/TaskEntryUI.cs` | `TaskListUI : MonoBehaviour`<br>`TaskEntryUI : MonoBehaviour` | Lắng nghe sự kiện từ TaskManager, render danh sách task, gạch ngang khi xong, hiển thị timer và tiêu đề Hồi. |
| **Minigame: Wire** | `Assets/Script/WireTask/EBoxInteraction.cs`<br>`Assets/Script/WireTask/WireTaskUI.cs`<br>`Assets/Script/WireTask/WireTaskManager.cs` | `EBoxInteraction : IInteractable`<br>`WireTaskUI : MonoBehaviour`<br>`WireTaskManager : MonoBehaviour` | Tương tác hộp điện, mở WireCanvas, nối 4 dây, xử lý dây rối do bị phá hoại. |
| **Minigame: Circuit** | `Assets/Script/CircuitMinigame/SecondaryRegulatorCircuitInteractable.cs`<br>`Assets/Script/CircuitMinigame/CircuitMinigameManager.cs` | `SecondaryRegulatorCircuitInteractable`<br>`CircuitMinigameManager` | Sửa máy điều áp phụ, giải câu đố nối bảng mạch điện thế, Danger Scan tự thoát khi quái lại gần. |
| **Minigame: Generator** | `Assets/Script/GeneratorPuzzle/GeneratorPuzzleInteractable.cs`<br>`Assets/Script/GeneratorPuzzle/GeneratorPuzzleManager.cs` | `GeneratorPuzzleInteractable`<br>`GeneratorPuzzleManager` | Máy phát điện 3 Stage (Ống nối, Điện áp 220V, Khớp tần số sóng), lưu stage riêng từng máy. |
| **Minigame: Cleaning** | `Assets/Script/CleanWallTask/DirtAreaInteraction.cs`<br>`Assets/Script/CleanWallTask/CleanWallTaskUI.cs` | `DirtAreaInteraction : IInteractable`<br>`CleanWallTaskUI : MonoBehaviour` | Lau vết bẩn trên tường bằng chuột kéo, ẩn đối tượng DirtArea khi xong. |
| **Minigame: Drain** | `Assets/Script/DrainCleanTask/DrainInteraction.cs`<br>`Assets/Script/DrainCleanTask/DrainCleanTaskUI.cs` | `DrainInteraction : IInteractable`<br>`DrainCleanTaskUI : MonoBehaviour` | Dọn rác cống thoát khí, 1 cống được chọn ngẫu nhiên mỗi ván. |
| **Minigame: Chemical** | `Assets/Script/Game/ChemicalMixingStation.cs`<br>`Assets/Script/UI/ChemicalTaskUI.cs` | `ChemicalMixingStation : NetworkBehaviour`<br>`ChemicalTaskUI : MonoBehaviour` | Nhiệm vụ Hồi 3: Nhặt lọ rỗng, đong dung dịch A/B/C, điều nhiệt (50,50,50), xuất Vaccine. |

---

### 2.2. Luồng gọi hàm và truyền dữ liệu hiện tại

```mermaid
flowchart TD
    subgraph World_Interaction["Tương Tác Thế Giới (Client)"]
        A[Người chơi lại gần đối tượng] --> B{Kiểm tra CanInteract}
        B -- Hợp lệ --> C[Bấm E / Giữ E]
        C --> D[IInteractable.OnInteract]
    end

    subgraph Minigame_Execution["Thực Thi Minigame (Local UI)"]
        D --> E[Mở Minigame Canvas]
        E --> F[Khóa Camera & Di Chuyển\nMở Khóa Con Trỏ Chuột]
        F --> G[Người chơi thao tác Minigame]
        G --> H{Thắng hay Hủy?}
        H -- Hủy / ESC / Bị Quái Ép --> I[Đóng Minigame & Trả Lại Input]
        H -- Thành công --> J[Gọi Callback OnCompleted]
    end

    subgraph Task_Reporting["Báo Cáo & Xác Nhận (Network Authority)"]
        J --> K[GameTaskObject.ReportComplete]
        K --> L[TaskManager.CompleteTask]
        L -- Client --> M[RPC_ReportTaskCompleted]
        M --> N[Host: InternalCompleteTask]
        L -- Host --> N
        N --> O[Cập nhật _completedTaskIndices\nCompletedTasks += 1\nMarkComplete]
        N --> P[RPC_BroadcastTaskCompleted]
    end

    subgraph World_Reaction["Phản Ứng Gameplay & UI (All Clients)"]
        P --> Q[TaskListUI: Gạch tên nhiệm vụ\nCập nhật đếm số]
        N --> R{Kiểm tra Điều Kiện Chuyển Hồi}
        R -- Đủ Task Bắt Buộc --> S[AdvanceToAct / Next Phase]
        S --> T[Bật nhóm Task của Hồi mới\nThưởng +60 EXP cho Infected\nĐồng bộ RPC_SyncActiveTasks]
        N --> U[Tác động Gameplay:\nBật PowerGrid, Mở Cửa, v.v.]
    end
```

---

## 3. Xác định chính xác vòng đời và quy tắc nhiệm vụ

### 3.1. Các trạng thái nhiệm vụ: Hiện có vs Đề xuất

| Trạng thái | Hiện có trong code? | Vị trí thể hiện hiện tại | Đánh giá & Rủi ro |
| :--- | :---: | :--- | :--- |
| **`Locked`** | ⚠️ Một phần | Thể hiện gián tiếp bằng `!GameTaskObject.IsTaskActive`. Khi chưa đến Hồi, task bị `Deactivate()`. | Chưa có biến trạng thái tường minh. Không phân biệt được "chưa mở khóa do thiếu điều kiện" hay "không được chọn trong trận". |
| **`Available`** | ✅ Có | `GameTaskObject.IsTaskActive == true && !IsCompleted`. Task hiện trên `TaskListUI`, có prompt `[E]`. | Ổn định, đang vận hành tốt. |
| **`InProgress`** | ❌ Thiếu ở cấp TaskManager | Chỉ tồn tại cục bộ ở một số script minigame (`EBoxInteraction._beingWorked`, `GeneratorPuzzleManager.IsActive`, `CircuitMinigameManager.IsOpen`). | **Rất nguy hiểm:** Cấp TaskManager không biết ai đang làm task nào. Hai client có thể cùng mở minigame lau tường/dọn cống cùng lúc. |
| **`Completed`** | ✅ Có | `GameTaskObject.IsCompleted == true`, `TaskManager._completedTaskIndices.Contains(index)`. | Có cơ chế chống cộng trùng `_completedTaskIndices.Contains()`. |
| **`Failed`** | ⚠️ Cục bộ Minigame | `GeneratorPuzzleManager.FailPuzzle()`, đong sai bình trong `ChemicalMixingStation`. Cấp TaskManager chỉ có Hết giờ trận đấu = Thua. | Thất bại minigame hiện chỉ đóng UI hoặc bắt làm lại, chưa có cơ chế task bị thất bại vĩnh viễn hoặc sinh hậu quả gameplay. |
| **`Cancelled`** | ⚠️ Cục bộ Minigame | Đóng minigame bằng phím ESC hoặc văng do Infected áp sát (`Danger Scan`). Cấp Task có `ReopenTask()` khi E-Box bị phá. | Chưa có trạng thái `Cancelled` chuẩn hóa; việc hủy chủ yếu là khôi phục camera/cursor. |

---

### 3.2. Quy tắc vòng đời chi tiết

#### A. Khởi tạo nhiệm vụ (Task Instantiation)
- **Nguồn gốc:** Nhiệm vụ được đặt sẵn (Statically Placed) trong scene map (`Map_bio_1_V2.unity`) hoặc trong các prefab môi trường (`LAB3_Drain_*.prefab`, `DirtArea.prefab`).
- **Cơ chế Indexing:** Khi `TaskManager.Spawned()` chạy trên Host, hàm `WaitAndInitMatchTasks()` gọi `SortedTasks()`. Danh sách được sắp xếp bằng `OrderBy(name).ThenBy(position.x)`.
- **Rủi ro ID:** `GameTaskObject.taskId` trên Inspector hầu hết bị **để trống**. Lúc chạy, property `TaskId` trả về `${gameObject.name}_${GetInstanceID()}`. Hàm `GetInstanceID()` **không đồng nhất giữa các máy client**. May mắn là hệ thống hiện tại đồng bộ qua `int taskIndex` (thứ tự sắp xếp tên + vị trí x) chứ không đồng bộ qua chuỗi `taskId`. Tuy nhiên, nếu hai task có cùng tên và cùng vị trí X, thứ tự có thể bị xáo trộn.

#### B. Phân công và Chạy song song (Assignment & Concurrency)
- **Phân công (Player Assignment):** Toàn bộ nhiệm vụ hiện mang tính **Public Global (Shared Pool)** cho toàn đội Survivor + DCA. Bất kỳ ai cũng có thể tiếp cận và hoàn thành. Chưa có cơ chế giao task độc quyền cho từng cá nhân (Personal Quests).
- **Task Concurrency (Nhiều nhiệm vụ khác nhau chạy cùng lúc):** **HỖ TRỢ TỐT.** Người A có thể nối dây E-Box phòng Storage trong khi Người B đang sửa máy biến áp tại phòng Điện.
- **Objective Concurrency (Nhiều mục tiêu trong cùng 1 nhiệm vụ):** **CHƯA HỖ TRỢ CHUẨN HÓA.** Hầu hết `GameTaskObject` chỉ là 1 mục tiêu đơn. Ở các task phức tạp như `ChemicalMixingStation`, các bước (lọ rỗng → đong nước → ấp nhiệt) được code cứng tuần tự trong một file 2000 dòng.
- **Task Mutex / Tranh chấp (Hai người cùng làm 1 nhiệm vụ):**
  - `EBoxInteraction`: Có đồng bộ `NotifyWireSession` và `_beingWorked`.
  - `GeneratorPuzzle`: Có kiểm tra `CurrentTargetGenerator`.
  - `DirtAreaInteraction` & `DrainInteraction`: **KHÔNG CÓ KHÓA.** Hai người chơi cùng đứng gần và bấm [E] thì cả hai máy đều mở Canvas minigame! Ai hoàn thành trước sẽ gửi RPC, người còn lại hoàn thành sau sẽ bị coi là duplicate.

#### C. Hoàn thành và Lưu tiến trình (Completion & Persistence)
- **Quyền xác nhận (Authority):** Duy nhất **Host (StateAuthority)** có quyền chạy `InternalCompleteTask`, ghi nhận `CompletedTasks += 1`, đánh dấu `_completedTaskIndices`, và bắn `RPC_BroadcastTaskCompleted` tới các client.
- **Chống lặp callback:** Host kiểm tra `if (_completedTaskIndices.Contains(taskIndex)) return;` trước khi tăng biến đếm và kích hoạt sự kiện.
- **Phạm vi lưu trữ (Persistence):** **Match-Scope Only (Chỉ tồn tại trong trận).** Tiến trình lưu trên Networked Properties của Fusion và memory của TaskManager. Khi hết trận về Lobby hoặc reload scene, toàn bộ trạng thái reset về ban đầu.

---

## 4. Audit cách tích hợp Minigame hiện tại

### 4.1. Bảng đối chiếu 6 hệ thống Minigame

```
┌────────────────────────────────────────────────────────────────────────────────────────┐
│                              HỆ THỐNG MINIGAME TRONG OUTBREAK                          │
├─────────────────────────┬──────────────────────┬───────────────────────────────────────┤
│ Phân hệ Minigame        │ Kiểu kiến trúc       │ Đặc điểm Input / Cursor / Safety      │
├─────────────────────────┼──────────────────────┼───────────────────────────────────────┤
│ 1. WireTask             │ Component-based      │ Khóa PlayerCamera & InteractionDetector│
│    (Hộp điện E-Box)     │ Event Callback       │ Hỗ trợ Infected Sabotage & Rối dây   │
├─────────────────────────┼──────────────────────┼───────────────────────────────────────┤
│ 2. CircuitMinigame      │ Manager-centric      │ Có Danger Scan (Infected < 7m tự văng) │
│    (Mạch điện điều áp)  │ ScriptableObject Lv  │ Khóa Input, hỗ trợ chơi chuỗi 3 Stage │
├─────────────────────────┼──────────────────────┼───────────────────────────────────────┤
│ 3. GeneratorPuzzle      │ Manager-centric      │ Quản lý 3 Stage (Ống, Áp, Tần số)     │
│    (Máy phát điện)      │ Multi-stage State    │ Lưu stage riêng từng máy (SavedStage) │
├─────────────────────────┼──────────────────────┼───────────────────────────────────────┤
│ 4. CleanWallTask        │ Standalone Canvas    │ Chuột kéo lau vết bẩn, phím ESC đóng   │
│    (Lau tường)          │ Local Action Call    │ THIẾU Session Mutex trên mạng         │
├─────────────────────────┼──────────────────────┼───────────────────────────────────────┤
│ 5. DrainCleanTask       │ Standalone Canvas    │ Dọn rác cống, 1 cống active / ván     │
│    (Dọn cống khí)       │ Local Action Call    │ THIẾU Session Mutex trên mạng         │
├─────────────────────────┼──────────────────────┼───────────────────────────────────────┤
│ 6. ChemicalMixingStation│ NetworkBehaviour     │ Tích hợp sâu vào Fusion Networked     │
│    (Pha chế Vaccine)    │ State Machine        │ 4 bước liên hoàn, phức tạp nhất       │
└─────────────────────────┴──────────────────────┴───────────────────────────────────────┘
```

### 4.2. Các lỗi tiềm ẩn và rủi ro phát hiện từ mã nguồn

1. **Rủi ro kẹt chuột / khóa input (Input Lock Leak):**
   - Hầu hết các minigame (`WireTaskUI`, `CleanWallTaskUI`, `CircuitMinigameManager`, `GeneratorPuzzleManager`) đều có hàm khóa input kiểu:
     ```csharp
     Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
     Cursor.visible = locked;
     player.GetComponent<PlayerCamera>().enabled = !locked;
     player.GetComponent<PlayerInteractionDetector>().enabled = !locked;
     ```
   - **Vấn đề:** Nếu người chơi bị chết (`Incapacitated`), bị ngắt kết nối (`Disconnect`), hoặc scene bị hủy (`OnDestroy`) trong khi Minigame Canvas đang mở, một số script không gọi khôi phục lại camera và con trỏ chuột, khiến người chơi sau khi hồi sinh hoặc thoát ra ngoài bị mất điều khiển camera.
2. **So khớp chuỗi tên nhiệm vụ bằng Hardcoded String (String-Matching Smell):**
   - Trong `TaskManager.Tasks.cs` (dòng 216–221):
     ```csharp
     string n = (task.displayName + " " + task.gameObject.name).ToLower();
     if (n.Contains("phân tích") || n.Contains("cold")) ReportColdStorageAnalyzed();
     else if (n.Contains("tài liệu") || n.Contains("docs") || n.Contains("mật khẩu") ...) ReportFinalDocsCollected();
     else if (n.Contains("vaccine") || n.Contains("tổng hợp")) ReportVaccineCrafted();
     else if (n.Contains("biến áp") || n.Contains("transformer")) PowerGridManager.Instance?.SetTransformerRepaired(true);
     ```
   - Và trong `ActTaskMatcher` (dòng 400–420) liên tục dùng `n.Contains()`.
   - **Hậu quả:** Nếu Level Designer đổi tên hiển thị `displayName` trên Inspector mà không sửa code, hoặc đặt tên không chứa đúng từ khóa tiếng Việt/tiếng Anh, TaskManager sẽ **không nhận diện được sự kiện hoàn thành**, dẫn đến trận đấu bị kẹt vĩnh viễn ở Hồi 1 hoặc Hồi 2!
3. **Thiếu Session Mutex cho các Minigame đơn lẻ:**
   - Khi Người chơi A đang lau tường tại `DirtAreaInteraction`, Người chơi B chạy tới bấm [E] vẫn mở được `CleanWallCanvas` trên máy B. Khi B lau xong, task hoàn thành, Canvas của A vẫn còn mở và thao tác thừa.

---

## 5. Quy tắc chuẩn để tạo nhiệm vụ mới (Task Architecture Blueprint)

### 5.1. Bảng đối chiếu 15 thuộc tính kiến trúc

| Thuộc tính | Hiện trạng trong dự án | Phân loại | Đề xuất chuẩn hóa |
| :--- | :--- | :---: | :--- |
| **`TaskId`** | Tồn tại trường `string taskId` nhưng thường để trống, fallback sang `GetInstanceID()`. | ⚠️ Cần chuẩn hóa | Chuyển thành ID cố định dạng chuỗi enum/slug chuẩn (VD: `TASK_GEN_MAIN_01`, `TASK_TECH_REGULATOR`). |
| **`DisplayName`** | Đã có trường `displayName` trên `GameTaskObject`. | ✅ Đã có & dùng tốt | Giữ nguyên, hiển thị trên `TaskEntryUI`. |
| **`Description`** | Chưa có trên `GameTaskObject` (chỉ có trong MatchFlowManager). | ➕ Chưa có (Cần thêm) | Thêm trường `string taskDescription` để hiển thị tooltip/hướng dẫn chi tiết. |
| **`TaskType`** | Có `enum TaskCategory` (MainObjective, RoomInfrastructure, SideObjective). | ✅ Đã có & dùng tốt | Giữ nguyên phân loại này. |
| **`Prerequisites`** | Hardcode theo Hồi (`assignedAct`) hoặc biến riêng trong script. | ⚠️ Cần chuẩn hóa | Cấu hình mảng Task ID tiên quyết cần xong trước khi task này `Available`. |
| **`InteractionTarget`**| Gắn component trực tiếp lên GameObject thế giới. | ✅ Đã có & dùng tốt | Chuẩn hóa tương tác qua interface `IInteractable`. |
| **`Objectives`** | Mỗi GameTaskObject là 1 mục tiêu nguyên tử. | ⚠️ Cần chuẩn hóa | Bổ sung danh sách `TaskObjectiveDefinition[]` cho task nhiều bước. |
| **`MinigameType`** | Tham chiếu trực tiếp qua Inspector đến từng UI Canvas riêng lẻ. | ⚠️ Cần chuẩn hóa | Chuẩn hóa qua Interface chung `ITaskMinigame`. |
| **`AssignmentPolicy`**| Mặc định Shared Global cho Survivor + DCA. | ✅ Đã có & dùng tốt | Giữ mặc định Global; dự phòng enum `SharedTeam` / `RoleSpecific`. |
| **`ConcurrencyPolicy`**| Nhiều task khác nhau chạy song song; 1 task chỉ 1 người làm. | ⚠️ Cần chuẩn hóa | Thêm cờ `isExclusiveSession` (chỉ 1 người tương tác tại một thời điểm). |
| **`CompletionCondition`**| Báo cáo qua `ReportComplete()` khi minigame thành công. | ✅ Đã có & dùng tốt | Giữ nguyên cơ chế ReportComplete. |
| **`FailureCondition`**| Chưa có cấp TaskManager (chỉ có hết giờ trận đấu). | ➕ Chưa có | Bổ sung event thất bại nếu minigame có timeout hoặc số lần thử giới hạn. |
| **`RewardOrConsequence`**| Hardcode trong `InternalCompleteTask` (cộng EXP, đóng/mở điện). | ⚠️ Cần chuẩn hóa | Chuyển sang UnityEvent hoặc Action Handler đăng ký theo ID. |
| **`ProgressPersistence`**| Match-Scope (chỉ trong trận đấu). | ✅ Phù hợp GDD | Giữ nguyên Match-Scope (không cần persistent save disk). |
| **`NavigationTarget`**| Lấy `transform.position` của GameTaskObject. | ✅ Đã có & dùng tốt | Dùng cho Minimap và la bàn chỉ hướng. |

---

### 5.2. Mô hình kiến trúc đề xuất: Hybrid ScriptableObject + Runtime Component

Để tránh việc mỗi nhiệm vụ mới phải viết thêm code vào `TaskManager.Tasks.cs`, đề xuất mô hình phân tách:

1. **`TaskDefinitionSO` (ScriptableObject - Tĩnh):**
   - Chứa metadata: `taskId`, `displayName`, `description`, `taskIcon`, `category`, `assignedAct`, `isMandatory`, `prerequisiteTaskIds`, `minigamePrefab`.
   - Có thể tạo file asset `.asset` trong Project (`Assets/Settings/Tasks/Task_RestorePower.asset`) mà không cần đụng tới mã nguồn C#.
2. **`GameTaskObject` (MonoBehaviour - Runtime Entity trên Scene):**
   - Chỉ cần kéo thả `TaskDefinitionSO` vào ô cấu hình.
   - Quản lý trạng thái thực thi: `CurrentState` (`Locked`, `Available`, `InProgress`, `Completed`).
   - Quản lý Session Lock: Ai (`PlayerRef`) đang giữ minigame của task này.

---

## 6. Bộ quy tắc chuẩn để gắn Minigame vào nhiệm vụ

### 6.1. Quy trình chuẩn 11 bước tích hợp Minigame

```
[1. Tiếp cận]  --> Người chơi đến gần Interactable Collider
[2. Kiểm tra]  --> CanInteract() kiểm tra Role (Survivor/DCA), Điện phòng, Nhiệm vụ đang Available
[3. Tranh chấp]--> Kiểm tra Session Mutex Lock: Có ai đang làm minigame này không?
                   - Nếu CÓ: Hiển thị prompt "Đang có đồng đội thao tác..."
                   - Nếu KHÔNG: Cho phép tương tác
[4. Chiếm quyền] --> Đánh dấu Session Lock (gửi RPC báo Host giữ chỗ)
[5. Mở Minigame] --> Mở Canvas tương ứng, khóa Camera 3D và di chuyển, mở con trỏ chuột tự do
[6. Thao tác]  --> Người chơi giải câu đố minigame
[7. Giám sát]  --> Danger Scan liên tục kiểm tra (Infected áp sát < 7m, Survivor bị đánh gục)
[8. Kết thúc]  --> Minigame trả về kết quả có cấu trúc:
                   - SUCCESS: Hoàn thành hợp lệ
                   - CANCEL: Người chơi bấm ESC / nút [X]
                   - ABORT_DANGER: Bị quái áp sát hoặc bị đánh gục
[9. Báo cáo]   --> Nếu SUCCESS: Gọi GameTaskObject.ReportComplete() đúng 1 lần
[10. Đồng bộ]  --> Host nhận RPC, xác nhận, phát tán RPC_BroadcastTaskCompleted đến toàn phòng
[11. Giải phóng]--> Giải phóng Session Lock, đóng Canvas, khôi phục Input/Camera và khóa chuột
```

### 6.2. Hợp đồng giao tiếp chung đề xuất (Minigame Contract Interface)

Để các minigame sau này không phụ thuộc vào class cụ thể, chuẩn hóa qua Interface:

```csharp
public enum MinigameResult
{
    Success,       // Hoàn thành xuất sắc
    Cancelled,     // Người chơi chủ động đóng (ESC / Nút X)
    AbortedThreat, // Tự văng khẩn cấp do Infected áp sát
    Failed         // Thất bại do hết lượt / hỏng hóc
}

public interface ITaskMinigame
{
    bool IsOpen { get; }
    void OpenMinigame(PlayerController player, GameTaskObject boundTask, Action<MinigameResult> onFinished);
    void CloseMinigame(bool forceAbort = false, string reason = "");
}
```

---

## 7. Quy tắc Multiplayer & Xử lý chạy song song

### 7.1. Bảng quy tắc xử lý các tình huống biên Multiplayer

| Tình huống biên | Cách xử lý chuẩn hóa | Thành phần chịu trách nhiệm |
| :--- | :--- | :--- |
| **Người A làm Task A, Người B làm Task B** | Cả 2 thực thi hoàn toàn độc lập trên 2 máy. Ai xong trước báo cáo trước. | `TaskManager` (Đã hỗ trợ tốt) |
| **Hai người cùng bấm [E] vào 1 task** | Hệ thống `NetworkSessionLock` cấp quyền cho người đến trước theo Timestamp của Host. Người đến sau nhận thông báo "Đang có người thao tác". | `NetworkInteractableObject` |
| **Người chơi ngắt kết nối giữa lúc chơi minigame** | Sự kiện `PlayerLeft` trên Host tự động giải phóng `SessionLock`, đưa task trở lại trạng thái `Available`. | `NetworkRunnerCallbacks` |
| **Infected áp sát trong lúc đang giải đố** | `Danger Scan` (chu kỳ 0.15s) phát hiện Infected trong bán kính 7m → tự động kích hoạt `CloseMinigame(forceAbort: true)`, phát còi báo động và trả lại quyền điều khiển để Survivor bỏ chạy. | `ITaskMinigame` (Đã có mẫu trên Circuit & Generator) |
| **Infected phá hoại thiết bị đã hoàn thành** | Infected giữ [E] phá hoại (`InfectedSabotage`) → Host gọi `ReopenTask()`, trừ `CompletedTasks -= 1`, phát tiếng ồn thu hút và gây mất điện tạm thời. | `TaskManager.Sabotage.cs` |
| **Hai client đồng thời gửi RPC hoàn thành** | Host kiểm tra `_completedTaskIndices.Contains(taskIndex)`. Request đầu tiên được chấp nhận; request thứ hai bị bỏ qua an toàn mà không cộng đúp điểm. | `TaskManager.Tasks.cs` |

---

## 8. Thiết kế ví dụ nhiệm vụ khôi phục điện (Power Restoration Task)

### 8.1. Mô tả nhiệm vụ
- **Mã nhiệm vụ:** `TASK_ACT1_MAIN_GENERATOR`
- **Tên hiển thị:** "Khởi động & Cân Bằng Máy Phát Điện Chính"
- **Vị trí:** Phòng Máy Phát (Gen Room / GEN_AUX)
- **Hồi xuất hiện:** Hồi 1 (`MatchAct.Act1_Power`)
- **Phân loại:** Mục tiêu bắt buộc (`isMandatory = true`)

### 8.2. Kịch bản luồng tương tác End-to-End

1. **Điều kiện mở khóa:**
   - Trạm nhiên liệu (`FuelSupply`) phải có nhiên liệu (`IsMainGeneratorOnline == true`).
   - Phòng máy phát không bị cúp điện toàn phần.
2. **Bắt đầu tương tác:**
   - Survivor tiếp cận máy phát, HUD hiển thị: `[E] Cân Bằng Mạch Điện Máy Phát`.
   - Bấm [E] → Hệ thống chiếm Session Lock → Mở giao diện `CircuitBoardUI`.
3. **Thực hiện Minigame:**
   - Minigame tải dữ liệu câu đố từ `CircuitLevelData` (nguồn điện 12V, đích 24V).
   - Người chơi kéo các mảnh nối mạch (dây thẳng, dây góc, điện trở) từ khay linh kiện vào bàn cờ 5x5.
   - Trong lúc giải, nếu Infected lẻn vào phòng (< 7m), còi báo động hú, bảng điện đóng sập, chuột khóa lại và Survivor có thể rút súng tự vệ.
4. **Xác nhận kết quả:**
   - Khi mạch kín và điện áp đạt chuẩn (24V an toàn), `CircuitConnectivitySolver` trả về `IsSuccess = true`.
   - `CircuitMinigameManager` phát âm thanh thành công, hiển thị banner `⚡ HOÀN THÀNH CÂN BẰNG ĐIỆN ÁP!`.
   - Callback `OnPuzzleCompleted()` được gọi.
5. **Cập nhật thế giới game:**
   - `GameTaskObject.ReportComplete()` gửi RPC lên Host.
   - Host gọi `PowerGridManager.Instance.SetTransformerRepaired(true)` và `PowerGridManager.Instance.EvaluateGrid()`.
   - Toàn bộ đèn trần tại Khu vực A bật sáng, cửa tự động `BioAutoDoorController` tại khu vực chuyển sang trạng thái có điện.
   - `TaskListUI` trên toàn bộ client gạch ngang dòng "Cân Bằng Mạch Điện Máy Phát".
   - Host kiểm tra nếu toàn bộ task bắt buộc của Hồi 1 đã xong → tự động chuyển sang Hồi 2 (`AdvanceToAct(MatchAct.Act2_Labs)`), thưởng +60 EXP cho Infected.

### 8.3. Bảng phân loại thành phần Tái sử dụng vs Cần viết mới

| Hạng mục | Trạng thái hiện có trong Codebase | Đánh giá |
| :--- | :--- | :--- |
| **Thuật toán nối mạch & kiểm tra điện thế** | Đã có hoàn chỉnh trong `Assets/Script/CircuitMinigame/Core/CircuitGrid.cs` và `CircuitConnectivitySolver.cs`. | **Tái sử dụng 100%** |
| **Giao diện bàn cờ 5x5 và khay linh kiện** | Đã có trong `CircuitBoardUI.cs`, `CircuitPieceTrayUI.cs`. | **Tái sử dụng 100%** |
| **Logic cấp điện lưới** | Đã có trong `PowerGridManager.cs` và `RoomPowerZone.cs`. | **Tái sử dụng 100%** |
| **Phát tiếng động thu hút quái** | Đã có trong `NoiseManager.Instance.MakeNoise()`. | **Tái sử dụng 100%** |
| **Giao diện chuẩn `ITaskMinigame`** | Chưa có, hiện gọi trực tiếp `CircuitMinigameManager.Instance.StartPuzzle()`. | **Cần phát triển mới (nhẹ)** |
| **Session Mutex Lock đa người chơi** | Chưa có khóa độc quyền trên mạng. | **Cần phát triển mới (nhẹ)** |

---

## 9. Ma trận kiểm thử đề xuất (Test Matrix)

| ID | Test Case | Phân loại | Mục tiêu kiểm tra | Kết quả kỳ vọng |
| :---: | :--- | :---: | :--- | :--- |
| **TC01** | Bắt đầu nhiệm vụ hợp lệ | PlayMode | Survivor bấm [E] tại máy phát điện khi đủ điều kiện. | Mở Minigame Canvas, khóa camera/movement, chuột hiển thị tự do. |
| **TC02** | Bắt đầu khi chưa đủ điều kiện | PlayMode | Tương tác máy phát khi chưa nạp nhiên liệu / mất điện. | Không mở Canvas, hiện thông báo "⚠️ Cần cấp nhiên liệu trước". |
| **TC03** | Hai nhiệm vụ khác nhau chạy song song | Multiplayer | Player 1 làm E-Box, Player 2 làm máy phát điện cùng lúc. | Cả 2 đều mở được minigame riêng biệt, không xung đột input/camera. |
| **TC04** | Tranh chấp cùng một nhiệm vụ | Multiplayer | Player 1 và Player 2 cùng bấm [E] vào 1 cống thoát khí. | Người nhanh hơn vào minigame; người chậm hơn nhận thông báo bận. |
| **TC05** | Minigame thành công | PlayMode | Người chơi giải đúng mạch điện. | Minigame đóng sau 1.2s, task được gạch trên UI, đèn phòng sáng. |
| **TC06** | Minigame bị hủy chủ động | PlayMode | Người chơi bấm phím ESC hoặc nút [X]. | Minigame đóng ngay lập tức, trả lại camera và chuột bị khóa tâm. |
| **TC07** | Đột ngột bị Infected áp sát | PlayMode | Infected tiến vào bán kính < 7m khi Survivor đang giải đố. | Danger Scan tự động đóng minigame, hiện cảnh báo đỏ, mở điều khiển. |
| **TC08** | Chết hoặc Disconnect giữa nhiệm vụ | Multiplayer | Survivor bị quái cắn gục trong khi đang mở Canvas. | Canvas tự đóng, camera không bị kẹt, Session Lock được trả về rảnh. |
| **TC09** | Chống gọi Callback hoàn thành nhiều lần | EditMode / PlayMode | Giả lập gửi liên tiếp 5 RPC_ReportTaskCompleted cho 1 taskIndex. | Host chỉ xử lý 1 lần duy nhất; biến đếm `CompletedTasks` chỉ tăng 1. |
| **TC10** | Infected Sabotage mở lại nhiệm vụ | Multiplayer | Infected đập phá E-Box đã hoàn thành. | Task chuyển từ `Completed` sang `Available`, `CompletedTasks` giảm 1. |
| **TC11** | Chuyển Hồi và giữ nguyên tiến trình cũ | Multiplayer | Hoàn thành đủ task Hồi 1 để bước sang Hồi 2. | Các task Hồi 1 đã xong vẫn giữ trạng thái xong, các task Hồi 2 kích hoạt. |
| **TC12** | Client Reconnect khôi phục trạng thái | Multiplayer | Client bị rớt mạng rồi join lại phòng. | Nhận đủ `RPC_SyncTasksTo`, TaskListUI hiển thị đúng các task đã xong. |

> **Ghi chú:** Toàn bộ test case trên là kịch bản được thiết kế dựa trên logic mã nguồn hiện tại. Chưa có test case nào được đánh dấu là "Passed" do đang trong giai đoạn audit.

---

## 10. Kế hoạch triển khai theo từng Phase (Implementation Roadmap)

### Phase 1: Chuẩn hóa & An toàn hóa Input / Cursor (Thời lượng dự kiến: 1 ngày)
- **Mục tiêu:** Xử lý triệt để nguy cơ kẹt camera/chuột khi đóng minigame đột ngột.
- **Tập tin bị ảnh hưởng:**
  - `Assets/Script/WireTask/WireTaskUI.cs`
  - `Assets/Script/CleanWallTask/CleanWallTaskUI.cs`
  - `Assets/Script/DrainCleanTask/DrainCleanTaskUI.cs`
  - `Assets/Script/CircuitMinigame/CircuitMinigameManager.cs`
  - `Assets/Script/GeneratorPuzzle/GeneratorPuzzleManager.cs`
- **Hành động:** Tạo một helper dùng chung `PlayerInputLockScope` tự động giải phóng camera/cursor trong `OnDisable()` và `OnDestroy()`.

### Phase 2: Thêm Session Mutex Lock cho tương tác mạng (Thời lượng dự kiến: 1 - 2 ngày)
- **Mục tiêu:** Chống 2 người cùng mở đè minigame trên cùng một task.
- **Tập tin bị ảnh hưởng:**
  - `Assets/Script/Interaction/NetworkInteractableObject.cs`
  - `Assets/Script/CleanWallTask/DirtAreaInteraction.cs`
  - `Assets/Script/DrainCleanTask/DrainInteraction.cs`
- **Hành động:** Thêm `[Networked] PlayerRef CurrentInteractingPlayer` vào base class.

### Phase 3: Loại bỏ String-Matching & Chuẩn hóa Task ID (Thời lượng dự kiến: 2 ngày)
- **Mục tiêu:** Thay thế toàn bộ logic `name.Contains("phân tích")` bằng ID enum/slug tường minh.
- **Tập tin bị ảnh hưởng:**
  - `Assets/Script/Game/GameTaskObject.cs`
  - `Assets/Script/Game/TaskManager.Tasks.cs`
  - `Assets/Script/Game/TaskManager.Acts.cs`
- **Hành động:** Thêm `TaskType` / `TaskIdentifier` enum vào `GameTaskObject`, refactor `InternalCompleteTask` và `ActTaskMatcher` dùng switch-case theo enum.

### Phase 4: Thiết lập Interface chung `ITaskMinigame` (Thời lượng dự kiến: 2 ngày)
- **Mục tiêu:** Mọi minigame mới đều gắn kết với TaskManager qua một giao diện chuẩn duy nhất.
- **Tập tin bị ảnh hưởng:**
  - Tạo mới `Assets/Script/Game/Minigame/ITaskMinigame.cs`
  - Adapter cho `CircuitMinigameManager`, `WireTaskUI`, v.v.

---

## 11. Các câu hỏi cần xác nhận trước khi bắt đầu sửa code

1. **Về định hướng kiến trúc:** Team dự định ưu tiên phát triển theo **Mô hình Hồi Cốt Truyện (GDD 7.0 - Act State Machine)** hay **Mô hình Giai Đoạn Linh Hoạt (`MatchFlowManager`)**? Hiện tại cả hai đang cùng tồn tại song song trong code.
2. **Về Session Lock:** Đối với minigame dọn dẹp (Lau tường, Dọn cống), team muốn:
   - *Phương án A:* Chỉ 1 người làm tại một thời điểm (Exclusive Mutex).
   - *Phương án B:* Cho phép nhiều người cùng dọn để tăng tốc độ hoàn thành (Co-op Cleaning)?
3. **Về việc đổi tên Task:** Có thể chuẩn hóa mã `TaskId` trên các prefab trong scene thành dạng Enum (ví dụ: `TaskID.RestorePowerGenerator`, `TaskID.ColdStorageAnalysis`) để xóa bỏ hoàn toàn việc dò chuỗi `name.Contains()` không?

---
*Báo cáo được hoàn thành trong phiên Audit kiến trúc OUTBREAK. Không có code nào bị sửa đổi trong tác vụ này.*
