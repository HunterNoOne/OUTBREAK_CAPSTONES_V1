# Real-Time Session Management — Tài liệu & Hướng dẫn Setup Unity

## 1. Tổng quan kiến trúc

Hệ thống quản lý phiên đăng nhập sử dụng **Native WebSocket (`/ws/session`)** kết hợp **Session Cache (`IMemoryCache`, TTL 60s)** thay thế hoàn toàn cơ chế polling 5 giây/lần cũ:

- **Sơ đồ UML Sequence Diagram (`.drawio`):** [RealtimeSession_Sequence.drawio](file:///c:/Users/TRIEU/OneDrive/Desktop/Marterial%20Game/OUTBREAK_CAPSTONES_V1/Docs/Diagrams/RealtimeSession_Sequence.drawio)
- **Single-Device Session:** Khi thiết bị mới đăng nhập cùng tài khoản, `Outbreak.Api` cập nhật `activeSessionId` + cache và đẩy ngay frame JSON `{"type":"kicked","reason":"session_mismatch",...}` (close code `4001`) tới thiết bị cũ.
- **Instant Ban Kick:** Khi Admin bấm Ban từ `Outbreak.AdminWeb`, server invalidate cache và đẩy ngay `{"type":"kicked","reason":"banned",...}` (close code `4003`).
- **Auto-Reconnect (Exponential Backoff):** Nếu mạng chập chờn hoặc server restart, `WebSocketSessionTransport` tự động kết nối lại sau `2s → 4s → 8s → 16s → tối đa 30s` mà **không** đá nhầm người chơi.

---

## 2. Cấu trúc file (OOP / SOLID)

### Backend (`Outbreak.Api`)
| Thành phần | File | Trách nhiệm |
|---|---|---|
| Model | `Outbreak.Api/Services/Session/UserSessionState.cs` | Lưu `(ActiveSessionId, IsBanned)` |
| Cache | `ISessionCache.cs`, `MemorySessionCache.cs` | Cache-aside 60s trên `IMemoryCache`, fallback Firestore |
| Connection Manager | `ISessionConnectionManager.cs`, `InMemorySessionConnectionManager.cs` | Quản lý WebSocket theo `uid`, push event `kicked` & đóng socket |
| Middleware | `Outbreak.Api/Middleware/SessionWebSocketMiddleware.cs` | Xử lý handshake `/ws/session` và vòng đời kết nối |
| Auth & Admin | `AuthService.cs`, `AdminController.cs`, `FirebaseRequestAuthenticator.cs` | Cập nhật/invalidate cache và gọi `KickAsync` khi login mới / ban |

### Unity Client (`Assets/Script/Firebase`)
| Thành phần | File | Trách nhiệm |
|---|---|---|
| Transport Interface | `Assets/Script/Firebase/Session/ISessionTransport.cs` | Abstraction tầng mạng (`OnKicked`, `ConnectAsync`, `DisconnectAsync`) |
| Backoff Policy | `Assets/Script/Firebase/Session/ExponentialBackoffPolicy.cs` | Tính thời gian chờ reconnect `2s → 30s` |
| WebSocket Client | `Assets/Script/Firebase/Session/WebSocketSessionTransport.cs` | Dùng `ClientWebSocket` thuần (0 DLL ngoài), lắng nghe frame `kicked` & close code `4001`/`4003` |
| MonoBehaviour | `Assets/Script/Firebase/SessionManager.cs` | Điều phối lifecycle Unity, đẩy event `OnKicked` về Main Thread qua `ConcurrentQueue` và load về `Khoa_Login` |

---

## 3. Hướng dẫn Setup trong Unity Editor

> [!NOTE]
> Không cần cài thêm bất kỳ NuGet package hay DLL ngoài nào (dùng `System.Net.WebSockets.ClientWebSocket` có sẵn trong Unity).

### Bước 1: Kiểm tra GameObject `SessionManager` trong Scene Login (`Khoa_Login`)
1. Mở scene **`Khoa_Login`** trong Unity Editor.
2. Tìm GameObject chứa component **`SessionManager`** (nếu chưa có: tạo Empty GameObject ở root Hierarchy, đặt tên `SessionManager`, rồi `Add Component → SessionManager`).
3. Trong Inspector của `SessionManager`, kiểm tra:
   - **`Login Scene Name`**: `Khoa_Login` (trùng tên scene login trong Build Settings).
   - Không cần gán thêm bất kỳ reference nào khác (`WebSocketSessionTransport` được khởi tạo tự động trong `Awake()`, và `SessionManager` tự gắn `DontDestroyOnLoad`).

### Bước 2: Kiểm tra cấu hình URL Backend
1. Mở `BackendConfig` (hoặc cấu hình `ApiManager` trong scene) đảm bảo `ActiveBaseUrl` trỏ đúng tới `Outbreak.Api` (ví dụ `http://localhost:5126` hoặc `https://<domain>`).
2. `SessionManager` tự động chuyển đổi `http://` → `ws://` và `https://` → `wss://` kèm `/ws/session?uid=...&sessionId=...`.

### Bước 3: Kiểm thử thực tế (Play Mode)
1. Chạy backend:
   ```powershell
   dotnet run --project Outbreak.Api\Outbreak.Api.csproj
   ```
2. Bấm **Play** trong Unity Editor (Máy A) và đăng nhập tài khoản test → Console hiện log kết nối WebSocket thành công (không còn log polling 5s/lần).
3. Đăng nhập cùng tài khoản đó từ build thứ 2 / Multiplayer Play Mode (Máy B) **hoặc** bấm **Ban** từ `Outbreak.AdminWeb`:
   - Máy A lập tức nhận event `kicked`, gọi `FirebaseAuthManager.Instance.Logout()` và tự chuyển về scene `Khoa_Login` kèm thông báo trên `LoginUIController`.
4. Thử tắt rồi bật lại `Outbreak.Api` khi đang ở Lobby → Máy A tự động reconnect theo backoff và vẫn giữ nguyên phiên đăng nhập.
