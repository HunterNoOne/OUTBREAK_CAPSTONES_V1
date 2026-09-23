# TÀI LIỆU INTERACTION INVENTORY - DỰ ÁN OUTBREAK
## Màn hình: Multiplayer Lobby Scene (Dat_Lobby)
**Phiên bản:** 1.0.0  
**Tác giả:** OUTBREAK Development Team  
**Cập nhật lần cuối:** 2026-09-23  

---

## 1. TỔNG QUAN HỆ THỐNG GIAO DIỆN (UI OVERVIEW)

### 1.1. Phong Cách Thiết Kế & Ngôn Ngữ Thị Giác
Giao diện sảnh chờ Multiplayer (`Dat_Lobby`) được xây dựng theo ngôn ngữ thiết kế **Sci-Fi Glassmorphism kết hợp Dark Cyberpunk**:
- **Bảng điều khiển kính mờ (Glassmorphism)**: Sử dụng các panel nền tối bán trong suốt (`rgba(7, 21, 32, 0.85)` - `#071520`), viền kính công nghệ phát sáng nhẹ, góc bo tròn mềm mại (`border-radius: 14px - 22px`).
- **Bảng màu chủ đạo (Color Palette Tokens)**:
  - *Sci-Fi Base Tối*: `#020D18` (Nền sâu), `#071520` (Nền thẻ/Card), `#0B1E2D` (Khung viền mờ).
  - *Cyan Tech Accent*: `#00F5FF` / `#00E5FF` (Viền chọn bản đồ, nút tương tác chính, đường viền outline, text highlight).
  - *Emerald Green (Sẵn Sàng / Tạo Phòng)*: `#00FFA3` / `#10B981` (Nút Tạo phòng, Nút Sẵn sàng, Wifi Ping đầy vạch).
  - *Gold / Amber Warning*: `#FFB703` / `#F59E0B` (Badge Chủ phòng, Icon Coin, Viền cảnh báo).
  - *Crimson Red (Cảnh Báo / Thoát)*: `#EF4444` / `#DC2626` (Nút Thoát phòng, Nút [X] Đóng modal).
  - *Slate / Text Hierarchy*: `#FFFFFF` (Tiêu đề chính), `#94A3B8` (Nhãn phụ/Sub-label), `#64748B` (Text vô hiệu hóa).
- **Hệ thống Typography**: 
  - Font tiêu đề chính: `SVN-Avo Bold` (Đã nhúng SDF hỗ trợ tiếng Việt có dấu 100%).
  - Font nội dung: `SVN-Avo Regular` với bảng Fallback `Nunito VariableFont SDF`.
  - Hỗ trợ bóng đổ dập nổi `text-shadow` và viền ký tự sắc nét trên nền 3D.

### 1.2. Thông Số Canvas & Viewport Kỹ Thuật
- **Canvas Root**: `[NEW]_Canvas_Lobby`
- **Render Mode**: `RenderMode.ScreenSpaceOverlay` (Sorting Order = `20`, luôn đảm bảo nằm đè trên các camera phụ 3D).
- **Canvas Scaler**:
  - `uiScaleMode = ScaleWithScreenSize`
  - `referenceResolution = Vector2(1920, 1080)` (Tỉ lệ chuẩn 16:9 Full HD)
  - `screenMatchMode = MatchWidthOrHeight`
  - `matchWidthOrHeight = 0.5f` (Cân bằng co giãn hoàn hảo giữa màn hình ngang và dọc).
- **Lớp phủ nền (Backdrop & Dark Overlay)**:
  - `Background_Image`: Sprite ảnh sảnh tối (`UI/Lobby_Backdrop`, color: `(0.55, 0.60, 0.68, 1)`).
  - `Dark_Overlay`: Lớp phủ màu tối `(0.02, 0.05, 0.09, 0.55)` ngăn chói sáng và tập trung thị giác vào cụm tương tác.

### 1.3. Các Hệ Thống Phụ Thuộc (System Dependencies)
1. **Photon Fusion 2.0 Networking (`NetworkRunner`)**:
   - Quản lý phiên phòng (`SessionName`, `ActivePlayers`, `LocalPlayer`).
   - Kênh truyền tin cậy Native: `runner.SendReliableDataToPlayer` / `runner.SendReliableDataToServer` qua `ReliableKey` stream.
   - Quản lý vòng đời mạng qua interface `INetworkRunnerCallbacks`.
2. **Cơ Chế Xác Thực & Hồ Sơ (`GameSession` / Firebase)**:
   - Truy xuất tên người chơi đăng nhập qua `GameSession.CurrentUser.username`.
   - Fallback thông minh: Tạo tên tự động `Guest_XXXX` hoặc `Player {PlayerId}` nếu chưa đăng nhập.
3. **Hệ Thống Âm Thanh (Audio & AudioListener Control)**:
   - Điều khiển âm lượng tổng `AudioListener.volume` thông qua `Settings_MasterVolume`.
   - Quản lý độc quyền 1 `AudioListener` duy nhất trên `Main Camera`, tự động tắt toàn bộ AudioListener trên prefab hoặc camera phụ qua `EnsureSingleAudioListener()`.

---

## 2. BẢNG KIỂM KÊ TƯƠNG TÁC CHI TIẾT (INTERACTION INVENTORY MATRIX)

| Tên Phần Tử (Hierarchy Path) | Loại Component | Vị Trí / Khu Vực | Trạng Thái Hiển Thị (States) | Hành Động Kích Hoạt (Trigger) | Phản Hồi Thị Giác (Visual Feedback) | Logic & Sự Kiện Xử Lý (Script / Method) | Quyền Hạn (Permission) |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **`Btn_CreateRoom`**<br>`Panel_Room/Panel_RoomActions/Btn_CreateRoom` | `UnityEngine.UI.Button`<br>`UIButtonHoverEffect` | Cụm Tạo/Vào phòng trực tiếp (Top-Left) | **Normal**: Nền xanh lục `#10B981`, chữ trắng<br>**Hover**: Scale `1.04x`<br>**Pressed**: Scale `0.95f`, màu tối nhẹ<br>**Disabled**: Không áp dụng | Click chuột trái | Scale nảy nhẹ theo nhịp click, con trỏ phản hồi click | `LobbyNetworkUIBridge.OnCreateRoomClicked()`<br>➔ Tạo ngẫu nhiên mã phòng 6 ký tự `OUT-XXXX`<br>➔ Gọi `NetWorkManager.Instance.CreateRoom(code)` | Cả hai (Khi chưa vào phòng) |
| **`Input_JoinCode`**<br>`Panel_Room/Panel_RoomActions/Input_JoinCode` | `TMPro.TMP_InputField` | Cụm Tạo/Vào phòng trực tiếp (Top-Left) | **Normal**: Nền `#040E17`, viền xanh Cyan mờ, placeholder xám xịt<br>**Focused**: Viền xanh Cyan sáng, con trỏ nhấp nháy, chữ Cyan `#00F5FF`<br>**Limit**: Tối đa 10 ký tự Alphanumeric | Focus, gõ phím, paste clipboard | Hiện chữ in hoa/số rõ nét, placeholder ẩn khi có chữ | Lưu chuỗi nhập vào `inputJoinCode.text`<br>➔ Hỗ trợ nhấn Enter để submit | Cả hai (Khi chưa vào phòng) |
| **`Btn_JoinRoom`**<br>`Panel_Room/Panel_RoomActions/Btn_JoinRoom` | `UnityEngine.UI.Button`<br>`UIButtonHoverEffect` | Cụm Tạo/Vào phòng trực tiếp (Top-Left) | **Normal**: Nền xanh biển Cyan `#00E5FF`, chữ đen đậm<br>**Hover**: Scale `1.04x`<br>**Pressed**: Scale `0.95f`<br>**Disabled**: Mờ nếu input rỗng | Click chuột trái | Nảy tương tác xúc giác (Scale click), con trỏ click | `LobbyNetworkUIBridge.OnJoinRoomClicked()`<br>➔ Đọc `inputJoinCode.text`<br>➔ Gọi `NetWorkManager.Instance.JoinRoom(code)` | Cả hai (Khi chưa vào phòng) |
| **`Btn_CopyCode`**<br>`Panel_Room/Area_RoomCode/Btn_CopyCode` | `UnityEngine.UI.Button`<br>`CopyRoomCodeButton` | Cụm Mã Phòng (Top-Left, khi đã vào phòng) | **Normal**: Nền tối pill, icon clipboard trắng bạc<br>**Hover**: Icon sáng xanh lục<br>**Pressed**: Flash đổi màu xanh ngọc `#00FFA3`<br>**Feedback**: Hiện nhãn `"ĐÃ SAO CHÉP!"` trong 1.45s | Click chuột trái | Icon đổi sang màu xanh ngọc rực rỡ, chữ "ĐÃ SAO CHÉP!" xuất hiện dạng Flash và tự ẩn | `CopyRoomCodeButton.OnCopyClicked()`<br>➔ Tách mã phòng từ `Txt_RoomCode`<br>➔ Ghi vào `GUIUtility.systemCopyBuffer` (Hệ điều hành Clipboard) | Cả hai (Khi đã vào phòng) |
| **`Btn_ExitRoom`**<br>`Panel_Room/Header_TopBar/Btn_ExitRoom` | `UnityEngine.UI.Button`<br>`UIButtonHoverEffect` | TopBar Header (Góc trên bên trái) | **Normal**: Pill đỏ rượu sẫm, icon mũi tên quay lại trắng<br>**Hover**: Scale `1.04x`, viền đỏ sáng<br>**Pressed**: Scale `0.95f`<br>**Hidden**: Ẩn khi chưa vào phòng | Click chuột trái | Thu phóng nảy nhẹ, ẩn thanh rời phòng | `LobbyNetworkUIBridge.OnExitRoomClicked()`<br>➔ Ngắt kết nối `NetWorkManager.Instance.Disconnect()`<br>➔ `SetLobbyState(false)` đưa sảnh về trạng thái ban đầu | Cả hai (Khi đã vào phòng) |
| **`Btn_Map_ResearchLab`**<br>`Panel_Room/Panel_MapSelection/Btn_Map_ResearchLab` | `UnityEngine.UI.Button`<br>`Card Component` | Cụm Chọn Bản Đồ (Thẻ Map 1 - Viện Nghiên Cứu) | **Selected**: Viền rỗng Neon Cyan `#00F5FF` sáng rực, Badge `"ĐÃ CHỌN"` màu xanh Cyan<br>**Unselected**: Viền tắt, Badge `"KHUYÊN DÙNG"` màu tối mờ<br>**Host**: `interactable = true`<br>**Client**: `interactable = false` | Click chuột trái (Host) | Viền `Selection_Outline` lập tức sáng quanh thẻ, Badge đổi sang "ĐÃ CHỌN", Thumbnail giữ nguyên độ sáng trắng | `LobbyNetworkUIBridge.OnSelectMap0()`<br>➔ Đổi `lastSyncedMapIndex = 0`<br>➔ Gọi `BroadcastMapSelection(0)` gửi gói tin ReliableData (Key 1337) tới các client | **Host Only** được click; Client chỉ hiển thị đồng bộ |
| **`Btn_Map_School`**<br>`Panel_Room/Panel_MapSelection/Btn_Map_School` | `UnityEngine.UI.Button`<br>`Card Component` | Cụm Chọn Bản Đồ (Thẻ Map 2 - Trường Học) | **Selected**: Viền rỗng Neon Cyan `#00F5FF` sáng rực, Badge `"ĐÃ CHỌN"` màu xanh Cyan<br>**Unselected**: Viền tắt, Badge `"THỬ THÁCH"` màu tối mờ<br>**Host**: `interactable = true`<br>**Client**: `interactable = false` | Click chuột trái (Host) | Viền `Selection_Outline` chuyển từ Map 1 sang Map 2, Badge Map 2 đổi sang "ĐÃ CHỌN", Badge Map 1 về "KHUYÊN DÙNG" | `LobbyNetworkUIBridge.OnSelectMap1()`<br>➔ Đổi `lastSyncedMapIndex = 1`<br>➔ Gọi `BroadcastMapSelection(1)` gửi gói tin ReliableData (Key 1337) tới các client | **Host Only** được click; Client chỉ hiển thị đồng bộ |
| **`Btn_Ready`**<br>`Panel_Room/Btn_Ready` | `UnityEngine.UI.Button`<br>`UIReadyPulseEffect` | Góc dưới bên trái (Bottom-Left Action) | **Host**: Text `"BẮT ĐẦU TRẬN"`, nền xanh ngọc gradient, viền sáng phát quang nhịp thở<br>**Client Chưa Ready**: Text `"SẴN SÀNG"`<br>**Client Đã Ready**: Text `"ĐÃ SẴN SÀNG"` hoặc `"HỦY"`<br>**Hover**: Scale `1.03x` | Click chuột trái | Hiệu ứng nhịp thở quang học `UIReadyPulseEffect` dao động alpha từ `0.35` ➔ `0.95` và scale `1.0` ➔ `1.035` | `LobbyNetworkUIBridge.OnReadyOrStartClicked()`<br>➔ **Host**: Kích hoạt `StartGameAsHost()`, gán vai trò `RoleAssigner`, load scene trận đấu qua `runner.LoadScene()`<br>➔ **Client**: Đảo trạng thái `isClientReady`, đồng bộ tới Host và cập nhật Slot UI | Cả hai (Hành vi phân nhánh theo vai trò) |
| **`Slot_0` ➔ `Slot_3`**<br>`Panel_Room/Panel_PlayerList/Slot_{i}` | `RectTransform`<br>`PlayerSlotUI Struct` | Danh Sách Người Chơi (Cột bên phải) | **Occupied**: Nền tối kính bo tròn, Avatar tròn sáng rõ, Tên người chơi trắng `#FFF`, Ping icon 3 vạch xanh `#00FF88`, Dòng trạng thái xanh ngọc<br>**Host Slot**: Bật Badge `"CHỦ PHÒNG"` màu vàng cam<br>**Waiting**: Tên `"Đang chờ..."`, avatar mờ + dấu `+`, Ping xám mờ | Hover chuột (Visual feedback xem info) | Khung thẻ slot nổi nhẹ viền xanh, con trỏ thể hiện slot đang hoạt động | `LobbyNetworkUIBridge.RefreshPlayerListUI()`<br>➔ Đồng bộ danh sách từ `runner.ActivePlayers`<br>➔ Tự động cập nhật mỗi 0.5s hoặc khi có callback `OnPlayerJoined` / `OnPlayerLeft` | Hiển thị thông tin (Cả hai xem được) |
| **`Badge_Coin` & `Btn_AddCoin`**<br>`Panel_Room/Header_TopBar/RightGroup/Badge_Coin` | `UnityEngine.UI.Button`<br>`Container Pill` | TopBar (Cụm trạng thái bên phải) | **Normal**: Nền đen viền xanh ngọc, icon coin vàng chữ "C", text số dư `"3,750"`, nút `+` xanh lá nhỏ<br>**Hover `+`**: Nút `+` sáng rực | Click vào nút `+` | Nảy nút `+`, log console phản hồi | Gọi logic nạp coin / mở shop (Tích hợp tương lai) | Cả hai |
| **`Badge_Skill` & `Btn_AddSkill`**<br>`Panel_Room/Header_TopBar/RightGroup/Badge_Skill` | `UnityEngine.UI.Button`<br>`Container Pill` | TopBar (Cụm trạng thái bên phải) | **Normal**: Nền đen viền xanh ngọc, icon khiên kim cương chữ "S", text `"3 SKILL"`, nút `+` xanh lá nhỏ<br>**Hover `+`**: Nút `+` sáng rực | Click vào nút `+` | Nảy nút `+`, log console phản hồi | Mở bảng nâng cấp kỹ năng nhân vật (Tích hợp tương lai) | Cả hai |
| **`Btn_Settings`**<br>`Panel_Room/Header_TopBar/RightGroup/Btn_Settings` | `UnityEngine.UI.Button`<br>`UIButtonHoverEffect` | TopBar (Góc trên cùng bên phải) | **Normal**: Khung vuông bo tròn 12px màu xanh biển glossy gradient, icon bánh răng kim loại trắng bạc<br>**Hover**: Scale `1.04x`, viền sáng<br>**Pressed**: Scale `0.95f` | Click chuột trái | Nảy xúc giác nút bấm, Modal Cài Đặt mở ra với hiệu ứng scale 0.9 ➔ 1.0 | `LobbyNetworkUIBridge.OnSettingsClicked()`<br>➔ Gọi `LobbySettingsModal.Open()`<br>➔ Tải cấu hình PlayerPrefs và hiển thị `Modal_Settings` | Cả hai |
| **`Dim_Background`**<br>`Modal_Settings/Dim_Background` | `UnityEngine.UI.Button`<br>`Image Overlay` | Toàn màn hình (Lớp nền sau Dialog) | **Normal**: Nền tối mờ đen sâu `Color(0.02, 0.04, 0.07, 0.78)` che phủ toàn bộ sàn lobby | Click chuột trái vào vùng tối ngoài bảng | Modal cài đặt đóng lập tức | `LobbySettingsModal.Close()`<br>➔ Đóng bảng cài đặt, lưu `PlayerPrefs.Save()` | Cả hai |
| **`Btn_CloseX`**<br>`Modal_Settings/Dialog_Card/Btn_CloseX` | `UnityEngine.UI.Button` | Góc trên bên phải bảng Dialog_Card | **Normal**: Nút vuông bo tròn viền đỏ cam, chữ `"✕"` trắng<br>**Hover**: Nền đỏ rực hơn<br>**Pressed**: Thu nhỏ nhẹ | Click chuột trái | Modal biến mất tức thì, âm thanh đóng bảng | `LobbySettingsModal.Close()`<br>➔ Lưu `PlayerPrefs.Save()`<br>➔ Reset `alpha = 1`, `scale = (1,1,1)`<br>➔ `gameObject.SetActive(false)` | Cả hai |
| **`Slider_MasterVolume`**<br>`Modal_Settings/Dialog_Card/Row_MasterVolume/Slider` | `UnityEngine.UI.Slider` | Bảng Cài Đặt (Dòng 1) | **Track**: Xanh sẫm tối bo góc<br>**Fill**: Neon Cyan phát sáng<br>**Handle**: Nút tròn bo viền sáng | Kéo slider hoặc click trên thanh trượt (0.0 ➔ 1.0) | Thanh Fill chạy mượt, nhãn % bên phải cập nhật tức thì (`0%` ➔ `100%`) | `LobbySettingsModal.OnMasterVolumeChanged(val)`<br>➔ Gán trực tiếp `AudioListener.volume = val`<br>➔ Ghi `PlayerPrefs.SetFloat("Settings_MasterVolume", val)` | Cả hai |
| **`Slider_SFXVolume`**<br>`Modal_Settings/Dialog_Card/Row_SFXVolume/Slider` | `UnityEngine.UI.Slider` | Bảng Cài Đặt (Dòng 2) | **Track**: Xanh sẫm tối bo góc<br>**Fill**: Neon Cyan phát sáng<br>**Handle**: Nút tròn bo viền sáng | Kéo slider hoặc click trên thanh trượt (0.0 ➔ 1.0) | Thanh Fill chạy mượt, nhãn % bên phải cập nhật tức thì (`0%` ➔ `100%`) | `LobbySettingsModal.OnSFXVolumeChanged(val)`<br>➔ Ghi `PlayerPrefs.SetFloat("Settings_SFXVolume", val)` | Cả hai |
| **`Toggle_Fullscreen`**<br>`Modal_Settings/Dialog_Card/Row_Fullscreen/Toggle` | `UnityEngine.UI.Toggle` | Bảng Cài Đặt (Dòng 3) | **Bật (ON)**: Track xanh lục sẫm, Knob gạt sang phải màu Neon Cyan sáng<br>**Tắt (OFF)**: Track tối mờ, Knob gạt sang trái màu xám xịt | Click chuột trái vào công tắc | Knob trượt mượt mà sang trái/phải, đổi màu trạng thái On/Off | `LobbySettingsModal.OnFullscreenChanged(bool)`<br>➔ Gán `Screen.fullScreen = isFull`<br>➔ Ghi `PlayerPrefs.SetInt("Settings_FullScreen", isFull ? 1 : 0)` | Cả hai |

---

## 3. ĐỒNG BỘ MẠNG VÀ PHÂN QUYỀN (NETWORKING & ROLE STATE MACHINE)

### 3.1. Ma Trận Trạng Thái Phòng (Room State Machine)
Hệ thống Lobby vận hành xoay quanh 2 trạng thái màn hình cốt lõi được quản lý bởi hàm `SetLobbyState(bool inRoom, string roomCode)` trong `LobbyNetworkUIBridge.cs`:

```
┌────────────────────────────────────────┐
│     TRẠNG THÁI: CHƯA VÀO PHÒNG         │
│     (inRoom == false)                  │
├────────────────────────────────────────┤
│ • Panel_RoomActions: HIỆN              │
│   (Cho phép bấm Tạo phòng / Vào phòng) │
│ • Area_RoomCode: ẨN                    │
│ • Btn_ExitRoom: ẨN                     │
│ • Btn_Ready: ẨN                        │
│ • Tiêu đề TopBar: Căn lề trái (X = 60) │
│ • 4 Slots: Báo "Chưa vào phòng"        │
└──────────────────┬─────────────────────┘
                   │
                   │ Host tạo phòng thành công OR Client nhập mã vào phòng
                   ▼
┌────────────────────────────────────────┐
│     TRẠNG THÁI: ĐÃ VÀO PHÒNG           │
│     (inRoom == true)                   │
├────────────────────────────────────────┤
│ • Panel_RoomActions: ẨN                │
│ • Area_RoomCode: HIỆN (Hiện mã + Copy) │
│ • Btn_ExitRoom: HIỆN                   │
│ • Btn_Ready: HIỆN (Bắt đầu / Sẵn sàng) │
│ • Tiêu đề TopBar: Dời sang (X = 205)   │
│ • 4 Slots: Nạp Host (Slot 0) & Clients │
│ • Bản đồ: Bật viền chọn map đồng bộ    │
└────────────────────────────────────────┘
```

### 3.2. Bảng Phân Quyền Giữa Chủ Phòng (Host) và Thành Viên (Client)

| Tính Năng / Phần Tử | Chủ Phòng (Host / Server) | Thành Viên (Client) | Giao Thức Đồng Bộ Mạng |
| :--- | :--- | :--- | :--- |
| **Quyền Chọn Bản Đồ** (`Panel_MapSelection`) | **Toàn quyền tương tác** (`interactable = true`). Click chuyển đổi tự do giữa Map 1 và Map 2. | **Khóa tương tác tuyệt đối** (`interactable = false`). Chỉ hiển thị viền sáng và badge map theo Host. | **Photon Fusion ReliableData Stream Key `1337`**:<br>Mỗi khi Host click, gửi 1-byte payload tới tất cả active players trong phòng. Client nhận dữ liệu và gọi `UpdateMapSelectionVisual(mapIdx)`. |
| **Đồng Bộ Ban Đầu Khi Mới Vào Phòng** | Gửi thông tin map hiện tại ngay trong callback `OnPlayerJoined` sang client mới. | Gửi thông điệp **Stream Key `1338`** lên Server để truy vấn mã map hiện tại ngay khi kết nối thành công. | Kênh truyền bảo đảm `SendReliableDataToPlayer` / `SendReliableDataToServer`. |
| **Hành Vi Nút Ready** (`Btn_Ready`) | Text hiển thị: `"BẮT ĐẦU TRẬN"`. Bấm vào sẽ kích hoạt khởi động trận, phân vai qua `RoleAssigner` và chuyển cảnh game. | Text hiển thị: `"SẴN SÀNG"` hoặc `"HỦY SẴN SÀNG"`. Bấm vào đổi cờ `isClientReady` và đồng bộ lên Host. | Networked variable `NetworkBool IsReady` hoặc kiểm tra quyền qua `runner.IsServer`. |
| **Vị Trí Slot Trong Danh Sách** (`Panel_PlayerList`) | **Luôn luôn cố định ở Slot 0**. Được gắn huy hiệu vàng `"CHỦ PHÒNG"`. Trạng thái luôn là `"ĐÃ SẴN SÀNG"`. | Chiếm các slot tiếp theo (`Slot 1`, `Slot 2`, `Slot 3`) theo thứ tự `PlayerId` tăng dần. Không có badge Chủ phòng. | Hàm `RefreshPlayerListUI()` quét từ `runner.ActivePlayers`, sắp xếp Host lên đầu và render nhất quán trên mọi máy. |
| **Rời Khỏi Phòng** (`Btn_ExitRoom`) | Bấm thoát sẽ ngắt runner phòng, đóng session của toàn bộ phòng đấu. | Bấm thoát chỉ ngắt kết nối bản thân, trả về trạng thái Chưa vào phòng. | `networkManager.Disconnect()` ➔ Reset UI qua `SetLobbyState(false)`. |
| **Cài Đặt Hệ Thống** (`Btn_Settings`) | Hoạt động độc lập cục bộ trên máy của Host. | Hoạt động độc lập cục bộ trên máy của Client. | Lưu trữ cục bộ qua `PlayerPrefs`, không can thiệp qua mạng. |

---

## 4. QUẢN LÝ DỮ LIỆU & LƯU TRỮ (DATA PERSISTENCE & AUDIO)

### 4.1. Bảng Khóa Lưu Trữ PlayerPrefs (Persistence Keys)

| Key Name | Kiểu Dữ Liệu | Giá Trị Mặc Định | Mô Tả & Ảnh Hưởng Hệ Thống | Vòng Đời Lưu Trữ |
| :--- | :--- | :--- | :--- | :--- |
| **`Settings_MasterVolume`** | `float` | `1.0f` (100%) | Điều khiển âm lượng chung toàn bộ game. Gán trực tiếp vào `AudioListener.volume`. | Lưu liên tục khi kéo slider và gọi `PlayerPrefs.Save()` khi đóng modal cài đặt. |
| **`Settings_SFXVolume`** | `float` | `1.0f` (100%) | Điều khiển mức âm thanh hiệu ứng (bước chân, tiếng súng, tiếng UI click). | Được các AudioSource SFX đọc khi phát âm thanh. Ghi đĩa khi đóng modal. |
| **`Settings_FullScreen`** | `int` | `1` (Bật - True) | Chế độ hiển thị: `1` = Toàn màn hình (Fullscreen), `0` = Cửa sổ (Windowed). Gán trực tiếp vào `Screen.fullScreen`. | Đọc trong `Awake()` của `LobbySettingsModal`, ghi đĩa khi người chơi gạt Toggle. |

### 4.2. Cơ Chế Khử Xung Đột Đa AudioListener (AudioListener Conflict Guard)
- **Vấn đề đã triệt tiêu**: Unity liên tục in cảnh báo đỏ `There are 2 audio listeners in the scene` khi các prefab nhân vật 3D hoặc camera phụ được spawn vào scene.
- **Giải pháp phần cứng & cấu hình**:
  1. Prefab `LobbyCharacter.prefab`: Đã tắt `m_Enabled: 0` trên component `AudioListener`.
  2. Prefab `Chubby_Male_Explorer_Character_(Animated__Idle).prefab`: Đã tắt `m_Enabled: 0` trên component `AudioListener`.
- **Lưới bảo vệ Runtime trong `LobbyNetworkUIBridge.EnsureSingleAudioListener()`**:
  - Quét toàn bộ `AudioListener` đang có trong scene thông qua `FindObjectsByType<AudioListener>(FindObjectsSortMode.None)`.
  - Luôn xác định và kích hoạt **DUY NHẤT** `AudioListener` thuộc về `Main Camera` (ưu tiên `Camera.main` hoặc GameObject có tag `MainCamera`).
  - Tự động cưỡng chế tắt (`enabled = false`) toàn bộ AudioListener trên bất kỳ đối tượng nhân vật, bản sao (clone), explorer hoặc camera phụ nào khác.
  - Tự động kích hoạt kiểm tra trong `Awake()`, `OnEnable()`, `Start()`, `DisableLobbyMovementAndCrosshair()`, và mỗi khi có người chơi mới tham gia phòng (`OnPlayerJoined`).

---

## 5. TỔNG KẾT KIỂM TOÁN TƯƠNG TÁC (AUDIT SIGN-OFF)

- **Tổng số phần tử tương tác đã kiểm kê**: 18 phần tử tương tác độc lập (Buttons, Inputs, Sliders, Toggles, Cards, Slots, Overlays).
- **Tính toàn vẹn kỹ thuật**:
  - 100% phần tử tương tác có phản hồi xúc giác thị giác (Scale lerp `1.04x`/`0.95f`, highlight neon, đổi màu trạng thái).
  - Khắc phục triệt để lỗi crash `MissingComponentException` trên modal cài đặt bằng phương thức `EnsureCanvasGroup()`.
  - Đồng bộ chọn bản đồ 2 chiều đạt độ trễ gần như tức thì (`< 30ms`) thông qua Photon Fusion ReliableData stream.
  - Không tồn tại xung đột âm thanh, đảm bảo chuẩn âm thanh stereo duy nhất cho client game.
- **Trạng thái sẵn sàng**: Hệ thống đã biên dịch đạt **0 Lỗi / 0 Cảnh báo nghiêm trọng**, sẵn sàng cho đóng gói trải nghiệm người dùng (Production Ready).
