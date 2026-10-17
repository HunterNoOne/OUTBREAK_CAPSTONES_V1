# KẾ HOẠCH TOÀN DIỆN AUDIT & CLEAN CODE — UNITY PROJECT OUTBREAK

> **Dự án**: OUTBREAK (Multiplayer 3D Co-op Survival Horror)  
> **Phiên bản Unity**: `6000.3.22f1` (Unity 6 LTS Preview)  
> **Network Framework**: Photon Fusion (Shared Mode / Host-Client Architecture)  
> **Input System**: Unity New Input System (`com.unity.inputsystem: 1.20.0`)  
> **Voice Chat**: Unity Vivox Service (`com.unity.services.vivox: 16.12.1`)  
> **Ngôn ngữ**: C# (.NET Standard 2.1 / C# 9.0+)  
> **Branch thực thi**: `Trieu_map`

---

## 1. TỔNG QUAN KIẾN TRÚC HIỆN TẠI

### 1.1. Hạ tầng kỹ thuật (Core Engine & Dependencies)
- **Engine**: Unity 6000.3.22f1 (URP & HDRP packages present, Canvas/UGUI 2.0).
- **Networking**: Photon Fusion SDK tích hợp trong `Assets/Photon/Fusion`. Sử dụng mô hình `NetworkBehaviour` với `[Networked]` properties, RPCs (`[Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]`), `FixedUpdateNetwork()`, và `ChangeDetector`.
- **Audio & Voice**: Unity Vivox SDK (`VivoxVoiceManager.cs`, `VoiceChatHUD.cs`) quản lý kênh đàm thoại 3D positional audio và 2D radio.
- **Backend / Authentication**: Firebase Auth & REST API (`Assets/Script/Firebase`).

### 1.2. Phân bố thư mục Scripts (`Assets/Script`)
Hiện có **267 file C#** trong `Assets/Script` được chia thành các phân hệ nghiệp vụ chính:
1. **Core / Matchflow & Networking**: `Assets/Script/NetworkManager.cs`, `Assets/Script/NetworkInputData.cs`, `Assets/Script/Game/MatchFlow/`.
2. **Player & Roles**: `PlayerController.cs` (phân chia partial: `HUD`, `Inventory`, `Movement`, `RoleVisual`), `PlayerCamera.cs`, `PlayerState*.cs`, `PlayerStats.cs`.
3. **Infected System**: `Assets/Script/Infected/` (`InfectedController.cs`, `InfectedCombat.cs`, `InfectedSabotage.cs`), `Assets/Script/Game/InfectedAbilityController*.cs`.
4. **Interaction Framework**: `Assets/Script/Interaction/` (`IInteractable`, `PlayerInteractionDetector.cs`, `InteractionUI.cs`, các triển khai `DoorInteractable`, `CabinetDrawerInteractable`, `ItemPickupInteractable`...).
5. **Inventory & Items**: `Assets/Script/Inventory/` (`InventoryManager.cs`, `HeldItemController.cs`, `ItemDatabase.cs`, `ItemBehaviorDispatcher.cs`).
6. **Tasks & Objectives (Nhiệm vụ & Câu đố)**:
   - **Chemical & Vaccine Lab (MG4)**: `Assets/Script/Game/ChemicalMixingStation.cs`, `VaccineSynthesisPuzzle.cs`, `Assets/Script/UI/ChemicalTaskUI.cs`.
   - **Electrical Wire Task**: `Assets/Script/WireTask/` (`WireTaskManager.cs`, `WireTaskUI.cs`, `WireConnector.cs`, `EBoxInteraction.cs`).
   - **Generator Puzzle**: `Assets/Script/GeneratorPuzzle/` (`GeneratorPuzzleManager.cs`, `Stage1_Routing`, `Stage2_Voltage`, `Stage3_Frequency`).
   - **Password Door & Morse Code**: `Assets/Script/PasswordDoor/` (`BioAutoDoorController.cs`, `DoorPasswordBoard.cs`, `MorseLightTransmitter.cs`, `PasswordDoorUI.cs`).
   - **Clean Tasks**: `Assets/Script/CleanWallTask/`, `Assets/Script/DrainCleanTask/`.
   - **Camera Repair & CCTV**: `Assets/Script/CameraRepairTask/`, `Assets/Script/DCA/`.
7. **NPC & AI**: `Assets/Script/NPC/` (`NPCCubePatrol.cs`, `NPCCubeAttack.cs`, `NPCWatchingPath.cs`).
8. **UI & HUD**: `Assets/Script/UI/` (`LocalPlayerMiniMap.cs`, `InventoryUIManager.cs`, `TaskListUI.cs`, `PlayerStatusHUD.cs`, `ItemRadarScanner.cs`...).
9. **Dev Tools & Cheats**: `Assets/Script/Dev/GameCheatTool.cs` (tự động nạp qua `[RuntimeInitializeOnLoadMethod]`).

---

## 2. CÁC VẤN ĐỀ ĐÃ XÁC MINH TRONG CODEBASE (VERIFIED ISSUES)

### Vấn đề 1: Garbage Allocation & CPU Spikes trong Hot Paths (`Update` / `FixedUpdateNetwork`)
- **[CRITICAL] `NPCCubePatrol.cs` (dòng 184, 342-398)**:
  - Hàm `DetectPlayers()` được gọi **mỗi frame trong `Update()`**.
  - Bên trong thực hiện:
    - `FindObjectsByType<PlayerController>(FindObjectsSortMode.None)`: tạo mảng mới mỗi frame.
    - `FindObjectsByType<InfectedController>(FindObjectsSortMode.None)`: tạo mảng mới mỗi frame.
    - `GameObject.FindGameObjectsWithTag("Player")`: tạo mảng mới mỗi frame.
    - `Camera.main`: duyệt toàn bộ cây hierarchy tìm tag "MainCamera" mỗi frame.
  - *Hậu quả*: Gây giật lag (GC spikes) liên tục cho CPU, tăng đột biến khi có nhiều NPC trong scene.
- **[HIGH] `NPCCubeAttack.cs` (dòng 590-608)**:
  - `FindDetentionPoint()` tìm `NPCDetentionPoint` qua `FindAnyObjectByType` và `GameObject.Find("NPC_Detention_Point")` nhưng **không lưu ngược lại vào `detentionPoint`**, dẫn đến mỗi lần gọi giam giữ đều duyệt toàn bộ scene hierarchy.
- **[HIGH] `PlayerInteractionDetector.cs` (dòng 85-91, 181-183, 226)**:
  - Cấp phát closure delegate `UsingActor(() => { ... })` mỗi frame trong `Render()` và `Update()`.
  - `Physics.RaycastAll` cấp phát mảng `RaycastHit[]` mỗi frame và chạy `System.Array.Sort` kèm lambda delegate.
  - `Physics.OverlapSphere` cấp phát `Collider[]` mới mỗi frame khi không nhắm trúng vật thể.
- **[MEDIUM] `PlayerController.Movement.cs` (dòng 46-47)**:
  - `GetComponent<InfectedAbilityController>()` được gọi mỗi fixed tick 60Hz trong `FixedUpdateNetwork()` thay vì cache một lần tại `Spawned()` / `Awake()`.

---

### Vấn đề 2: Vòng đời Singleton & Nguy cơ Rò rỉ Bộ Nhớ (Lifecycle & Memory Leaks)
- **[HIGH] `PlayerCamera.cs` (dòng 92-93, 512-513)**:
  - `public static Dictionary<NetworkRunner, float> CurrentYaws` và `CurrentPitchs` lưu trữ tham chiếu đến `NetworkRunner`. Khi match kết thúc hoặc runner shutdown, từ điển static không bao giờ `Remove(runner)` hay `Clear()`, gây memory leak qua nhiều session.
- **[HIGH] `InteractionUI.cs`**:
  - Không có `Awake()` lẫn `OnDestroy()`. Khi chuyển Scene hoặc tải lại bản đồ, `_instance` lưu trữ con trỏ trơ (dangling fake-null Unity Object), dẫn tới nguy cơ `MissingReferenceException` khi truy cập `InteractionUI.Instance`.
- **[HIGH] `TaskManager.cs` (dòng 152-156)**:
  - `Awake()` gán `Instance = this;` nhưng **không có `OnDestroy()` hoặc `Despawned()` để gán `Instance = null;`**. Khi thoát trận về Lobby, `TaskManager.Instance` vẫn trỏ tới đối tượng đã bị destroy.

---

### Vấn đề 3: Đăng ký Event Trùng Lặp (Duplicate Event Subscription)
- **[HIGH] `LobbyCoordinator.cs` (dòng 188 & 299)**:
  - Trong `AutoSetupAll()` (gọi từ `Awake()` và `Start()`): `roomActionsModule.OnRoomEntered += HandleRoomEntered;`.
  - Đồng thời trong `OnEnable()`: `roomActionsModule.OnRoomEntered += HandleRoomEntered;`.
  - Khi scene vừa nạp, cả hai đều chạy, khiến `HandleRoomEntered` bị đăng ký **2 lần**, dẫn tới callback xử lý vào phòng chạy lặp lại 2 lần.

---

### Vấn đề 4: API Bị Deprecated Trong Unity 6
- **[MEDIUM] `ChemicalTaskUI.cs` (dòng 175, 180, 235, 282, 807)**:
  - Thuộc tính `TMP_Text.enableWordWrapping` bị deprecated trong TextMeshPro trên Unity 6 (`CS0618: 'The enabledWordWrapping property is now obsolete. Please use the textWrappingMode property instead.'`). Cần chuyển sang `textWrappingMode = TextWrappingModes.Normal`.

---

### Vấn đề 5: Biến và Field Không Được Sử Dụng (Dead Code / Unused Fields)
- **[LOW] `DatLobbyItemSpawner.cs` (dòng 20, 104)**:
  - Field `itemSpacing` có `[SerializeField]` nhưng bị bỏ quên vì dòng 104 hardcode `(i - 1) * 0.7f`.
- **[LOW] `VoiceChatHUD.cs` (dòng 22, 127)**:
  - Field `pushToTalkKey` có `[SerializeField]` nhưng text UI hardcode `"Giữ [V] để nói"`, khiến field không được tham chiếu (CS0414).
- **[LOW] `LocalPlayerMiniMap.cs` (dòng 111)**:
  - Field `private Transform dynamicCanvasRoot;` không bao giờ được gán giá trị (CS0649).
- **[LOW] `PlayerCamera.cs` (dòng 52, 53)**:
  - Fields `zoomInSpeed` và `zoomOutSpeed` khai báo nhưng không dùng (CS0414).
- **[LOW] `IKAimController.cs` (dòng 37)**:
  - Field `_maxAimWeight` khai báo nhưng không dùng (CS0414).
- **[LOW] `InfectedAbilityController.cs` (dòng 30, 43, 188)**:
  - Fields `trailSampleInterval`, `feverDuration`, `_hasPendingTrailPosition` gán nhưng không đọc (CS0414).
- **[LOW] `InfectedController.cs` (dòng 14)**:
  - Field `jumpForce` khai báo nhưng Infected dùng cơ chế Animation Lock thay vì nhảy vật lý (CS0414).

---

### Vấn đề 6: Các God-Classes Cần Quy Hoạch Dần (Architectural Debt)
- **`ChemicalMixingStation.cs`** (1,974 dòng, 92KB): Vừa được commit để phục vụ puzzle MG4 vaccine. Bao gồm toàn bộ authority, RPC, solver BFS, visual transforms và sabotage. *(Phân loại Nhóm C — Cần giữ nguyên gameplay/networking và chỉ clean cục bộ hoặc chia partial class sau khi đã kiểm chứng an toàn)*.
- **`SecurityCameraManager.cs`** (1,230 dòng, 54KB): Quản lý CCTV, Render Texture, Slime Task, Drone movement.
- **`LocalPlayerMiniMap.cs`** (1,174 dòng, 48KB): Tích hợp định vị, world bounds, render icon, shortcut toggle.
- **`NPCCubePatrol.cs`** (1,135 dòng, 47KB): Tích hợp FSM tuần tra, tầm nhìn, 3D billboard text, movement.
- **`InventoryManager.cs`** (1,170 dòng, 49KB): Tích hợp dữ liệu mạng, thao tác ô đồ, drop/throw, crafting table.

---

## 3. BẢNG DANH SÁCH FILE VÀ MỨC ĐỘ ƯU TIÊN REFACTOR

| File | Phân hệ | Mức ưu tiên | Vấn đề cụ thể | Rủi ro | Giải pháp an toàn |
|---|---|---|---|---|---|
| `Assets/Script/NPC/NPCCubePatrol.cs` | NPC/AI | **Critical** | `DetectPlayers()` chạy `FindObjectsByType` và `FindGameObjectsWithTag` mỗi frame | Thấp (chỉ tối ưu tần suất quét) | Throttle quét tìm player (0.2s/lần) và cache danh sách player |
| `Assets/Script/Interaction/PlayerInteractionDetector.cs` | Gameplay | **High** | Closure delegate trong `Render()`, `Physics.RaycastAll` & `OverlapSphere` cấp phát GC mỗi frame | Trung bình (cần giữ nguyên tầm và góc tương tác) | Dùng `Physics.RaycastNonAlloc` & `OverlapSphereNonAlloc` với buffer tĩnh, loại bỏ lambda closure |
| `Assets/Script/NPC/NPCCubeAttack.cs` | NPC/AI | **High** | `FindDetentionPoint()` không cache biến `detentionPoint` sau khi tìm thấy | Rất thấp | Gán `detentionPoint = typed.transform;` khi tìm thấy lần đầu |
| `Assets/Script/PlayerController.Movement.cs` | Player | **High** | `GetComponent<InfectedAbilityController>()` chạy trong `FixedUpdateNetwork` mỗi tick 60Hz | Rất thấp | Cache component tại `Spawned()` / `Awake()` |
| `Assets/Script/Lobby/LobbyCoordinator.cs` | Lobby | **High** | Duplicate event subscription `roomActionsModule.OnRoomEntered` | Rất thấp | Bỏ subscription thừa trong `AutoSetupAll()`, chỉ giữ trong `OnEnable`/`OnDisable` |
| `Assets/Script/PlayerCamera.cs` | Camera/Input | **High** | Static Dictionary `CurrentYaws`/`CurrentPitchs` leak `NetworkRunner` | Rất thấp | Thêm hàm dọn dẹp static khi runner shutdown / scene unload; dọn field unused |
| `Assets/Script/Interaction/InteractionUI.cs` | UI | **High** | Thiếu `Awake()` và `OnDestroy()` cho Singleton | Rất thấp | Thêm `Awake()` gán Instance và `OnDestroy()` reset `_instance = null` |
| `Assets/Script/Game/TaskManager.cs` | Gameplay | **High** | Thiếu `OnDestroy()` / `Despawned()` reset `Instance = null` | Rất thấp | Thêm reset `Instance = null` trong `OnDestroy()` |
| `Assets/Script/UI/ChemicalTaskUI.cs` | UI | **Medium** | Dùng API obsolete `enableWordWrapping` trong Unity 6 | Rất thấp | Thay bằng `textWrappingMode = TextWrappingModes.Normal` |
| `Assets/Script/Lobby/DatLobbyItemSpawner.cs` | Lobby | **Low** | Bỏ quên field `itemSpacing` bằng cách hardcode 0.7f | Rất thấp | Sử dụng `itemSpacing` trong công thức tính tọa độ spawn |
| `Assets/Script/UI/VoiceChatHUD.cs` | UI | **Low** | Field `pushToTalkKey` không được đọc vào text hiển thị | Rất thấp | Nạp `pushToTalkKey` vào chuỗi hiển thị phím bấm |
| `Assets/Script/UI/LocalPlayerMiniMap.cs` | UI | **Low** | Field `dynamicCanvasRoot` không bao giờ gán | Rất thấp | Xóa field rác hoặc gán mặc định chuẩn xác |
| `Assets/Script/Infected/InfectedController.cs` | Infected | **Low** | Field `jumpForce` cảnh báo CS0414 do Infected dùng animation | Rất thấp | Thêm ghi chú hoặc xử lý suppression/khử warning an toàn |
| `Assets/Script/Player/IKAimController.cs` | Player | **Low** | Field `_maxAimWeight` CS0414 | Rất thấp | Khử warning hoặc sử dụng đúng mục đích điều chỉnh IK |

---

## 4. KẾ HOẠCH TRIỂN KHAI THEO TỪNG GIAI ĐOẠN (EXECUTION PHASES)

### Phase 1 — Audit & Lập Bản Đồ Kiến Trúc (ĐÃ HOÀN THÀNH)
- [x] Kiểm tra Unity Version: `6000.3.22f1`.
- [x] Kiểm tra Package dependencies: Fusion, Vivox, URP/HDRP, Input System, Navigation.
- [x] Quét toàn bộ 267 file C# để xác định kiến trúc, coupling và hot paths.
- [x] Lập danh sách các vấn đề hiệu năng, singleton lifecycle, event subscription, deprecated API.
- [x] Tạo tài liệu `CODE_CLEANUP_PLAN.md`.

### Phase 2 — Safe Cleanup (Các Thay Đổi Cục Bộ Rủi Ro Thấp & Khử Warning)
1. **Khử cảnh báo Deprecated API trong `ChemicalTaskUI.cs`**:
   - Chuyển `enableWordWrapping = true` sang `textWrappingMode = TextWrappingModes.Normal`.
2. **Sửa các field bị bỏ quên / Unused Warnings**:
   - `DatLobbyItemSpawner.cs`: dùng `itemSpacing` thay cho số hardcode `0.7f`.
   - `VoiceChatHUD.cs`: liên kết `pushToTalkKey` vào nhãn hiển thị nút bấm.
   - `LocalPlayerMiniMap.cs`: dọn field `dynamicCanvasRoot`.
   - `IKAimController.cs`, `PlayerCamera.cs`: dọn các biến không dùng.
3. **Kiểm tra compile sau mỗi bước qua `dotnet build Assembly-CSharp.csproj`**.

### Phase 3 — Sửa Lỗi Vòng Đời & Event (Lifecycle, Leaks & Subscriptions)
1. **`LobbyCoordinator.cs`**: Loại bỏ đăng ký trùng lặp `roomActionsModule.OnRoomEntered` trong `AutoSetupAll()`.
2. **`InteractionUI.cs`**: Thêm chuẩn hóa Singleton lifecycle (`Awake()` gán Instance, `OnDestroy()` reset null).
3. **`TaskManager.cs`**: Thêm `OnDestroy()` và `Despawned()` để đảm bảo `Instance = null` khi hủy scene.
4. **`PlayerCamera.cs`**: Bổ sung cơ chế dọn sạch `CurrentYaws` và `CurrentPitchs` khi runner shutdown hoặc camera despawn.

### Phase 4 — Tối Ưu Hiệu Năng & Allocations (Hot Paths & GC)
1. **`NPCCubePatrol.cs`**:
   - Thay thế việc gọi `DetectPlayers()` mỗi frame bằng bộ đếm thời gian (0.2s/lần quét).
   - Tái sử dụng danh sách cache thay vì gọi `FindObjectsByType` liên tục.
2. **`NPCCubeAttack.cs`**:
   - Cache `detentionPoint` khi tìm thấy lần đầu để tránh duyệt scene hierarchy.
3. **`PlayerInteractionDetector.cs`**:
   - Thay `Physics.RaycastAll` và `Physics.OverlapSphere` bằng NonAlloc (`Physics.RaycastNonAlloc`, `Physics.OverlapSphereNonAlloc`) với buffer mảng tĩnh cố định.
   - Tránh cấp phát lambda delegate trong `UsingActor`.
4. **`PlayerController.Movement.cs`**:
   - Cache `InfectedAbilityController` thay vì gọi `GetComponent` mỗi 60Hz tick.

### Phase 5 — Rà Soát Dead Code & Assets Dư Thừa (Dead Code Review)
- Phân loại rõ ràng Nhóm A (an toàn để dọn), Nhóm B (cần xác minh), Nhóm C (không được xóa).
- Lưu ý đặc biệt: Không xóa các script như `GameCheatTool.cs` (chạy qua `[RuntimeInitializeOnLoadMethod]`) hoặc các script cấu hình Editor.

### Phase 6 — Kiểm Thử & Xác Nhận (Validation)
- Biên dịch C# toàn bộ project bằng `dotnet build Assembly-CSharp.csproj`.
- Xác nhận số lượng Warning giảm, Error = 0.
- Kiểm tra tính tương thích với Network Authority của Photon Fusion (không thay đổi authority, RPC, hay networked properties).

### Phase 7 — Báo Cáo Hoàn Thành (Final Summary Report)
- Báo cáo chi tiết các file đã sửa, đo lường cải thiện, và khuyến nghị cho các đợt phát triển tiếp theo.

---

## 5. BẢO VỆ GAMEPLAY VÀ MULTIPLAYER (SAFEGUARDS)
1. **Network Authority**: Giữ nguyên toàn bộ cơ chế State Authority và Input Authority của Photon Fusion. Không chuyển đổi logic authority từ Host/Server sang Client.
2. **Game Balance**: Giữ nguyên toàn bộ thông số HP, damage, tốc độ, bán kính quét, thời gian cooldown, thời gian lock.
3. **Serialized Fields & GUIDs**: Không đổi tên biến có `[SerializeField]` hoặc `[Networked]` để tránh mất dữ liệu trong Scene và Prefab Unity.
4. **Git Safe**: Không commit hoặc push code trừ khi có yêu cầu cụ thể từ người dùng. Mọi thay đổi đều được kiểm tra diff chi tiết.
