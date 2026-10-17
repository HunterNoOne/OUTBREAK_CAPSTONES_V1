using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Fusion;
using Outbreak.Inventory;
using Outbreak.Interaction;
using Outbreak.Game;
using OUTBREAK.Game;
using OUTBREAK.Lobby;

namespace OUTBREAK.Dev
{
    /// <summary>
    /// GameCheatTool: Tool cheat / debug đa năng để kiểm tra trực tiếp trong game (Lobby & Map).
    /// Tự động khởi tạo sau khi load scene, không cần kéo thả vào scene/prefab bằng tay.
    /// Phím bật/tắt menu: F1 hoặc dấu huyền (Backquote `~`).
    /// </summary>
    public class GameCheatTool : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitialize()
        {
            if (FindFirstObjectByType<GameCheatTool>() == null)
            {
                var go = new GameObject("[DEBUG_CHEAT_TOOL]");
                go.AddComponent<GameCheatTool>();
                DontDestroyOnLoad(go);
                Debug.Log("<color=#00FFCC>[GameCheatTool] Đã khởi tạo Cheat Tool thành công! Bấm F1 hoặc `~` để mở menu.</color>");
            }
        }

        public static bool IsOpen { get; private set; }

        private bool _isOpen = false;
        private Rect _windowRect = new Rect(30, 30, 480, 580);
        private Vector2 _scrollPos = Vector2.zero;
        private int _selectedTab = 0;
        private readonly string[] _tabNames = new string[] { "Trận & Lobby", "Người Chơi & Role", "Vật Phẩm (Items)", "Nhiệm Vụ (Tasks)", "Cửa & Điện (Doors)" };
        private string _customItemIdInput = "item_dca_tablet";

        // Speed hack flag
        private bool _speedHackEnabled = false;

        private void Update()
        {
            // Kiểm tra phím F1, phím Backquote `~`, hoặc phím Insert
            bool toggleKey = false;

            if (UnityEngine.InputSystem.Keyboard.current != null)
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb.f1Key.wasPressedThisFrame || kb.backquoteKey.wasPressedThisFrame || kb.insertKey.wasPressedThisFrame)
                {
                    toggleKey = true;
                }
            }
            else
            {
                if (Input.GetKeyDown(KeyCode.F1) || Input.GetKeyDown(KeyCode.BackQuote) || Input.GetKeyDown(KeyCode.Insert))
                {
                    toggleKey = true;
                }
            }

            if (toggleKey)
            {
                _isOpen = !_isOpen;
                IsOpen = _isOpen;
                if (_isOpen)
                {
                    // Mở khóa chuột để dễ bấm nút GUI
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }

            // Xử lý Speed Hack nếu được bật
            if (_speedHackEnabled)
            {
                var localPlayer = FindLocalPlayer();
                if (localPlayer != null)
                {
                    var cc = localPlayer.GetComponent<CharacterController>();
                    if (cc != null && cc.enabled)
                    {
                        Vector3 forward = localPlayer.transform.forward;
                        Vector3 right = localPlayer.transform.right;
                        Vector3 move = Vector3.zero;

                        if (UnityEngine.InputSystem.Keyboard.current != null)
                        {
                            var kb = UnityEngine.InputSystem.Keyboard.current;
                            if (kb.wKey.isPressed) move += forward;
                            if (kb.sKey.isPressed) move -= forward;
                            if (kb.dKey.isPressed) move += right;
                            if (kb.aKey.isPressed) move -= right;
                            if (kb.spaceKey.isPressed) move += Vector3.up;
                            if (kb.leftShiftKey.isPressed) move -= Vector3.up;
                        }
                        else
                        {
                            if (Input.GetKey(KeyCode.W)) move += forward;
                            if (Input.GetKey(KeyCode.S)) move += forward;
                            if (Input.GetKey(KeyCode.D)) move += right;
                            if (Input.GetKey(KeyCode.A)) move += right;
                            if (Input.GetKey(KeyCode.Space)) move += Vector3.up;
                            if (Input.GetKey(KeyCode.LeftShift)) move -= Vector3.up;
                        }

                        if (move.sqrMagnitude > 0.01f)
                        {
                            cc.Move(move.normalized * (25f * Time.deltaTime));
                        }
                    }
                }
            }
        }

        private void OnGUI()
        {
            if (!_isOpen) return;

            GUI.skin.window.fontSize = 14;
            GUI.skin.button.fontSize = 13;
            GUI.skin.label.fontSize = 13;

            _windowRect = GUI.Window(99991, _windowRect, DrawCheatWindow, "🛠 OUTBREAK CHEAT & TEST TOOL (F1 / `)");
        }

        private void DrawCheatWindow(int windowID)
        {
            GUI.DragWindow(new Rect(0, 0, 480, 25));

            GUILayout.Space(5);
            _selectedTab = GUILayout.Toolbar(_selectedTab, _tabNames, GUILayout.Height(30));
            GUILayout.Space(10);

            _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.Width(460), GUILayout.Height(470));

            switch (_selectedTab)
            {
                case 0:
                    DrawMatchAndLobbyTab();
                    break;
                case 1:
                    DrawPlayerAndRoleTab();
                    break;
                case 2:
                    DrawItemsTab();
                    break;
                case 3:
                    DrawTasksTab();
                    break;
                case 4:
                    DrawDoorsAndPowerTab();
                    break;
            }

            GUILayout.EndScrollView();

            GUILayout.Space(5);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Mở Khóa Chuột (Unlock Cursor)", GUILayout.Height(24)))
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (GUILayout.Button("Đóng Menu (F1)", GUILayout.Height(24)))
            {
                _isOpen = false;
                IsOpen = false;
            }
            GUILayout.EndHorizontal();
        }

        // ==========================================
        // TAB 1: TRẬN & LOBBY
        // ==========================================
        private void DrawMatchAndLobbyTab()
        {
            var net = NetWorkManager.Instance ?? FindFirstObjectByType<NetWorkManager>();
            var runner = net != null ? net.runner : null;

            GUILayout.Label("<b>--- ĐIỀU KHIỂN PHÒNG & TRẬN ĐẤU ---</b>");

            string netStatus = runner != null && runner.IsRunning
                ? $"Kết Nối: {(runner.IsServer ? "<color=green>HOST / SERVER</color>" : "<color=yellow>CLIENT</color>")} | Scene: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}"
                : "<color=red>Chưa kết nối mạng Fusion</color>";
            GUILayout.Label(netStatus);

            GUILayout.Space(10);

            // 1. Về Lobby ngay
            GUI.backgroundColor = new Color(1f, 0.6f, 0.6f);
            if (GUILayout.Button("🏠 VỀ LOBBY NGAY (Host Return to Lobby)", GUILayout.Height(35)))
            {
                if (net != null)
                {
                    if (runner != null && runner.IsServer)
                    {
                        net.ReturnAllToLobby();
                    }
                    else
                    {
                        Debug.LogWarning("[CheatTool] Chỉ Host mới có quyền chuyển toàn bộ phòng về Lobby!");
                    }
                }
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Space(5);

            // 2. Thắng trận ngay (Trigger Win)
            GUI.backgroundColor = new Color(0.6f, 1f, 0.6f);
            if (GUILayout.Button("🏆 THẮNG TRẬN NGAY (Trigger Game Win & Countdown về Lobby)", GUILayout.Height(35)))
            {
                var taskMgr = TaskManager.Instance ?? FindFirstObjectByType<TaskManager>();
                if (taskMgr != null)
                {
                    if (taskMgr.HasStateAuthority)
                    {
                        taskMgr.TriggerGameWin();
                    }
                    else
                    {
                        Debug.LogWarning("[CheatTool] Bạn là Client. Gọi CompleteTask() để tăng tiến độ win...");
                        taskMgr.CompleteTask(999);
                    }
                }
                else
                {
                    Debug.LogWarning("[CheatTool] Không tìm thấy TaskManager trong scene hiện tại!");
                }
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Space(10);
            GUILayout.Label("<b>--- ĐIỀU KHIỂN SẢNH (LOBBY) ---</b>");

            // 3. Tự động sẵn sàng
            if (GUILayout.Button("⚡ Tự Động Bật/Tắt Sẵn Sàng (Toggle Ready)", GUILayout.Height(30)))
            {
                var matchStart = FindFirstObjectByType<LobbyMatchStartModule>();
                if (matchStart != null)
                {
                    var pc = FindLocalPlayer();
                    if (pc != null)
                    {
                        bool nextReady = !pc.IsLobbyReady;
                        pc.RPC_SetLobbyReady(nextReady);
                        Debug.Log($"[CheatTool] Đã set IsLobbyReady = {nextReady}");
                    }
                }
                else
                {
                    var pc = FindLocalPlayer();
                    if (pc != null)
                    {
                        bool nextReady = !pc.IsLobbyReady;
                        pc.RPC_SetLobbyReady(nextReady);
                        Debug.Log($"[CheatTool] Đã set IsLobbyReady = {nextReady}");
                    }
                }
            }

            // 4. Force Bắt đầu trận
            if (GUILayout.Button("🚀 Host: Bắt Đầu Trận (Force Start Match)", GUILayout.Height(30)))
            {
                var matchStart = FindFirstObjectByType<LobbyMatchStartModule>();
                if (matchStart != null)
                {
                    matchStart.StartGameAsHost();
                }
                else
                {
                    Debug.LogWarning("[CheatTool] Không có LobbyMatchStartModule trong scene!");
                }
            }
        }

        // ==========================================
        // TAB 2: NGƯỜI CHƠI & ROLE
        // ==========================================
        private void DrawPlayerAndRoleTab()
        {
            var pc = FindLocalPlayer();
            var ps = pc != null ? pc.GetComponent<PlayerState>() : null;
            var stamina = pc != null ? pc.GetComponent<PlayerStamina>() : null;

            GUILayout.Label("<b>--- THÔNG TIN PLAYER HIỆN TẠI ---</b>");
            if (pc == null || ps == null)
            {
                GUILayout.Label("<color=red>Chưa tìm thấy Local Player trong Scene!</color>");
                return;
            }

            GUILayout.Label($"Role: <b>{ps.CurrentRole}</b> | Infected: <b>{ps.IsInfected}</b> | Gục ngã: <b>{ps.IsIncapacitated}</b>");
            GUILayout.Label($"Sát thương/Bệnh: <b>{ps.DamagePercentage:F0}%</b> | Máu Infected: <b>{ps.InfectedHealth:F0}</b>");
            GUILayout.Label($"Thể lực (Stamina): <b>{(stamina != null ? stamina.CurrentStamina : 0f):F0}</b>");

            GUILayout.Space(10);
            GUILayout.Label("<b>--- HỒI MÁU & THỂ LỰC ---</b>");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("💚 Hồi Đầy Máu (Cure All)", GUILayout.Height(30)))
            {
                if (ps.HasStateAuthority)
                {
                    ps.CureDisease(100f);
                    ps.DamagePercentage = 0f;
                    ps.IsIncapacitated = false;
                }
                else
                {
                    Debug.LogWarning("[CheatTool] Cần StateAuthority (Host hoặc chủ nhân Object) để sửa chỉ số trực tiếp.");
                }
            }

            if (GUILayout.Button("⚡ Hồi Đầy Thể Lực", GUILayout.Height(30)))
            {
                if (stamina != null)
                {
                    stamina.ResetStamina();
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(5);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("🩹 Hồi Sinh / Đứng Dậy", GUILayout.Height(30)))
            {
                if (ps.HasStateAuthority)
                {
                    ps.Revive(100f);
                }
            }

            if (GUILayout.Button("💀 Gục Ngã (Incapacitate)", GUILayout.Height(30)))
            {
                if (ps.HasStateAuthority)
                {
                    ps.DamagePercentage = 100f;
                    ps.IsIncapacitated = true;
                    ps.IncapacitationTimer = 45f;
                }
                else
                {
                    Debug.LogWarning("[CheatTool] Chỉ StateAuthority mới có quyền đổi trạng thái gục ngã.");
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            GUILayout.Label("<b>--- CHUYỂN ĐỔI ROLE & TRẠNG THÁI ---</b>");

            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
            if (GUILayout.Button("☣ Biến Thành INFECTED", GUILayout.Height(35)))
            {
                if (ps.HasStateAuthority)
                {
                    ps.ConvertIntoInfected(force: true);
                }
                else
                {
                    Debug.LogWarning("[CheatTool] Chỉ StateAuthority mới có thể đổi role trực tiếp!");
                }
            }
            GUI.backgroundColor = Color.white;

            GUI.backgroundColor = new Color(0.4f, 0.8f, 1f);
            if (GUILayout.Button("✨ Cứu Chữa / Về SURVIVOR", GUILayout.Height(35)))
            {
                if (ps.HasStateAuthority)
                {
                    ps.CureInfected();
                }
                else
                {
                    Debug.LogWarning("[CheatTool] Chỉ StateAuthority mới có thể đổi role trực tiếp!");
                }
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            GUILayout.Label("<b>--- TIỆN ÍCH DI CHUYỂN ---</b>");

            _speedHackEnabled = GUILayout.Toggle(_speedHackEnabled, " Bật Bay / Di Chuyển Siêu Tốc (WASD + Space/Shift, Xuyên tường nhẹ)");
        }

        // ==========================================
        // TAB 3: VẬT PHẨM (ITEMS)
        // ==========================================
        private void DrawItemsTab()
        {
            var pc = FindLocalPlayer();
            var inv = pc != null ? pc.Inventory : null;
            var runner = pc != null ? pc.Runner : null;

            GUILayout.Label("<b>--- SPAWN VẬT PHẨM VÀO TÚI HOẶC RA SÀN ---</b>");

            if (pc == null)
            {
                GUILayout.Label("<color=red>Chưa tìm thấy người chơi local!</color>");
                return;
            }

            ItemDatabase db = inv != null ? inv.itemDatabase : null;
            if (db == null)
            {
#if UNITY_EDITOR
                db = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/Prefab/Invertory/ItemDatabase.asset");
#endif
            }

            var itemsToSpawn = new (string id, string name)[]
            {
                ("item_dca_tablet", "📱 Máy Tính Bảng DCA"),
                ("item_vaccine", "💉 Vaccine Thường"),
                ("item_vaccine_ultra", "🧪 Ultra Vaccine (Thắng Trận)"),
                ("item_medkit", "🩹 Hộp Cứu Thương (Medkit)"),
                ("Key", "🔑 Chìa Khóa Cơ"),
                ("item_document", "📄 Tài Liệu Nghiên Cứu"),
                ("Mask", "😷 Khẩu Trang Bảo Hộ"),
                ("item_gloves", "🧤 Găng Tay Bảo Hộ"),
                ("item_sedative", "💊 Thuốc An Thần"),
                ("item_adrenaline", "⚡ Adrenaline Tăng Tốc"),
                ("item_gold_coin", "🪙 Đồng Xu Vàng"),
                ("item_scrap_battery", "🔋 Pin Phế Liệu"),
                ("item_scrap_wires", "🔌 Dây Điện Phế Liệu"),
                ("item_walking_stick", "🦯 Gậy Chống"),
                ("Item_Bandage", "🩹 Băng Gạc Vô Trùng"),
                ("Item_PlantSample", "🌿 Mẫu Thực Vật"),
                ("Item_StrongHeal", "🧪 Thuốc Hồi Phục Mạnh"),
                ("item_vitamin_c", "🍋 Vitamin C"),
                ("item_antibiotics", "💊 Kháng Sinh"),
                ("item_herbal_soup", "🥣 Canh Thảo Dược")
            };

            GUILayout.Space(5);

            // Nút nhận toàn bộ bộ đồ test
            GUI.backgroundColor = new Color(0.8f, 1f, 0.5f);
            if (GUILayout.Button("🎁 NHẬN TRỌN BỘ ITEM TEST VÀO TÚI", GUILayout.Height(35)))
            {
                foreach (var item in itemsToSpawn)
                {
                    if (inv != null) inv.RequestAddItem(item.id, 1);
                }
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Space(10);
            GUILayout.Label("<b>Nhập Item ID Bất Kỳ Để Nhận/Drop:</b>");
            GUILayout.BeginHorizontal();
            _customItemIdInput = GUILayout.TextField(_customItemIdInput, GUILayout.Width(180), GUILayout.Height(24));
            if (GUILayout.Button("+ Nhận Vào Túi", GUILayout.Width(120), GUILayout.Height(24)))
            {
                if (inv != null && !string.IsNullOrEmpty(_customItemIdInput))
                {
                    inv.RequestAddItem(_customItemIdInput.Trim(), 1);
                    Debug.Log($"[CheatTool] Đã gửi yêu cầu thêm item ID '{_customItemIdInput.Trim()}' vào túi.");
                }
            }
            if (GUILayout.Button("Drop Ra Sàn", GUILayout.Width(120), GUILayout.Height(24)))
            {
                if (!string.IsNullOrEmpty(_customItemIdInput))
                {
                    SpawnItemOnGround(_customItemIdInput.Trim(), db, runner, pc.transform.position + pc.transform.forward * 1.5f + Vector3.up * 0.5f);
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            GUILayout.Label("<b>Danh Sách Item Chi Tiết:</b>");

            foreach (var item in itemsToSpawn)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(item.name, GUILayout.Width(180));

                if (GUILayout.Button("+ Nhận Vào Túi", GUILayout.Width(120), GUILayout.Height(24)))
                {
                    if (inv != null)
                    {
                        inv.RequestAddItem(item.id, 1);
                        Debug.Log($"[CheatTool] Đã gửi yêu cầu thêm '{item.name}' ({item.id}) vào túi đồ.");
                    }
                }

                if (GUILayout.Button("Drop Ra Sàn", GUILayout.Width(120), GUILayout.Height(24)))
                {
                    SpawnItemOnGround(item.id, db, runner, pc.transform.position + pc.transform.forward * 1.5f + Vector3.up * 0.5f);
                }
                GUILayout.EndHorizontal();
            }
        }

        private void SpawnItemOnGround(string itemId, ItemDatabase db, NetworkRunner runner, Vector3 pos)
        {
            if (runner == null || !runner.IsServer)
            {
                Debug.LogWarning("[CheatTool] Chỉ Host/Server mới có quyền spawn vật phẩm lên Network trực tiếp!");
                return;
            }

            ItemData data = db != null ? db.GetById(itemId) : null;
            if (data != null && data.dropPrefab != null)
            {
                NetworkObject spawnedObj = runner.Spawn(data.dropPrefab, pos, Quaternion.identity);
                if (spawnedObj != null)
                {
                    var pickup = spawnedObj.GetComponent<ItemPickupInteractable>();
                    if (pickup != null)
                    {
                        pickup.InitFromInventory(data.itemId, 1, data);
                    }
                    var rb = spawnedObj.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.isKinematic = false;
                    }
                    Debug.Log($"[CheatTool] Đã spawn '{data.itemName}' tại {pos}");
                }
            }
            else
            {
                Debug.LogWarning($"[CheatTool] Không tìm thấy dữ liệu hoặc prefab rơi cho item: {itemId}");
            }
        }

        // ==========================================
        // TAB 4: NHIỆM VỤ (TASKS)
        // ==========================================
        private void DrawTasksTab()
        {
            var taskMgr = TaskManager.Instance ?? FindFirstObjectByType<TaskManager>();

            GUILayout.Label("<b>--- TIẾN ĐỘ NHIỆM VỤ (TASKS) ---</b>");

            if (taskMgr == null)
            {
                GUILayout.Label("<color=yellow>Không tìm thấy TaskManager trong Scene này (có thể bạn đang ở Lobby).</color>");
                return;
            }

            GUILayout.Label($"Đã hoàn thành: <b>{taskMgr.CompletedTasks} / {taskMgr.RequiredTotalTasks}</b>");
            GUILayout.Label($"Trạng thái thắng trận: <b>{taskMgr.IsGameWon}</b>");

            GUILayout.Space(10);

            if (GUILayout.Button("✔ Hoàn Thành 1 Nhiệm Vụ (+1 Task)", GUILayout.Height(35)))
            {
                taskMgr.CompleteTask(1);
            }

            GUILayout.Space(5);

            if (GUILayout.Button("✔ Hoàn Thành TẤT CẢ Nhiệm Vụ Cần Thiết", GUILayout.Height(35)))
            {
                int remaining = Mathf.Max(1, taskMgr.RequiredTotalTasks - taskMgr.CompletedTasks);
                taskMgr.CompleteTask(remaining);
            }

            GUILayout.Space(5);

            if (GUILayout.Button("➕ Thêm 1 Nhiệm Vụ Vào Tổng Số Yêu Cầu", GUILayout.Height(30)))
            {
                taskMgr.AddNewTask(1);
            }
        }

        // ==========================================
        // TAB 5: CỬA & LƯỚI ĐIỆN (DOORS & POWER)
        // ==========================================
        private void DrawDoorsAndPowerTab()
        {
            GUILayout.Label("<b>--- MẬT MÃ CỬA MORSE (KHO MẬT - HỒI 2) ---</b>");

            var doors = FindObjectsByType<OUTBREAK.DCA.BioAutoDoorController>(FindObjectsSortMode.None);
            OUTBREAK.DCA.BioAutoDoorController passwordDoor = null;
            foreach (var d in doors)
            {
                if (d != null && (d.IsPasswordProtected || d.PasswordCode >= 0 || d.name.Contains("19") || d.name.Contains("SECRET")))
                {
                    passwordDoor = d;
                    break;
                }
            }

            if (passwordDoor != null)
            {
                string codeStr = passwordDoor.PasswordCode >= 0 ? passwordDoor.PasswordCode.ToString("D4") : "Chưa tạo";
                bool isUnlocked = passwordDoor.IsPasswordUnlocked || passwordDoor.IsMorseUnlocked;

                GUILayout.Label($"Cánh cửa: <b>{passwordDoor.DoorDisplayName}</b> ({passwordDoor.name})");
                GUILayout.Label($"Trạng thái: {(isUnlocked ? "<color=green>ĐÃ MỞ KHÓA ✓</color>" : "<color=red>ĐANG KHÓA CHỜ MÃ 🔒</color>")}");
                GUILayout.Label($"Mật mã 4 số chính xác: <color=yellow><size=18><b>{codeStr}</b></size></color>");
                GUILayout.Label($"Số lần nhập sai: <b>{passwordDoor.WrongAttempts}/3</b> | Lockout: <b>{passwordDoor.RemainingLockoutTime:F1}s</b>");

                GUILayout.Space(5);
                GUILayout.BeginHorizontal();
                GUI.backgroundColor = new Color(0.5f, 1f, 0.5f);
                if (GUILayout.Button("🔓 MỞ KHÓA CỬA KHO MẬT NGAY", GUILayout.Height(35)))
                {
                    passwordDoor.ForceUnlockAndOpen();
                    Debug.Log("<color=green>[CheatTool] ĐÃ MỞ KHÓA CỬA KHO MẬT THÀNH CÔNG!</color>");
                }
                GUI.backgroundColor = Color.white;

                if (GUILayout.Button("🎲 Đổi Mật Mã Mới", GUILayout.Height(35)))
                {
                    passwordDoor.GenerateNewPasswordCode();
                    Debug.Log($"<color=cyan>[CheatTool] Đã đổi mã mới: {passwordDoor.PasswordCode:D4}</color>");
                }
                GUILayout.EndHorizontal();
            }
            else
            {
                GUILayout.Label("<color=yellow>Chưa tìm thấy BioAutoDoorController có mật khẩu trong Scene này.</color>");
            }

            GUILayout.Space(15);
            GUILayout.Label("<b>--- ĐIỀU KHIỂN HỆ THỐNG ĐIỆN TOÀN TRẠM ---</b>");

            var powerGrid = Outbreak.Game.PowerGridManager.Instance ?? FindFirstObjectByType<Outbreak.Game.PowerGridManager>();
            if (powerGrid != null)
            {
                GUILayout.Label($"Máy phát chính (Main Gen): <b>{(powerGrid.IsMainGeneratorOnline ? "<color=green>BẬT</color>" : "<color=red>TẮT</color>")}</b>");
                GUILayout.Label($"Máy biến áp chính (Transformer): <b>{(powerGrid.IsMainTransformerOnline ? "<color=green>BẬT</color>" : "<color=red>TẮT</color>")}</b>");
                GUILayout.Label($"Máy điều áp thứ cấp (Regulator): <b>{(powerGrid.IsSecondaryRegulatorOnline ? "<color=green>BẬT</color>" : "<color=red>TẮT</color>")}</b>");

                GUILayout.Space(5);
                GUILayout.BeginHorizontal();
                GUI.backgroundColor = new Color(0.6f, 1f, 0.6f);
                if (GUILayout.Button("⚡ CẤP ĐIỆN TOÀN BẢN ĐỒ (Bật Toàn Bộ Nguồn)", GUILayout.Height(35)))
                {
                    powerGrid.IsMainGeneratorOnline = true;
                    powerGrid.IsMainTransformerOnline = true;
                    powerGrid.IsSecondaryRegulatorOnline = true;
                    Debug.Log("<color=green>[CheatTool] Đã bật toàn bộ hệ thống điện!</color>");
                }
                GUI.backgroundColor = Color.white;

                GUI.backgroundColor = new Color(1f, 0.6f, 0.6f);
                if (GUILayout.Button("🌑 CÚP ĐIỆN TOÀN BẢN ĐỒ (Tắt Toàn Bộ Nguồn)", GUILayout.Height(35)))
                {
                    powerGrid.IsMainGeneratorOnline = false;
                    powerGrid.IsMainTransformerOnline = false;
                    powerGrid.IsSecondaryRegulatorOnline = false;
                    Debug.Log("<color=red>[CheatTool] Đã cúp điện toàn bộ bản đồ!</color>");
                }
                GUI.backgroundColor = Color.white;
                GUILayout.EndHorizontal();
            }
            else
            {
                GUILayout.Label("<color=yellow>Không tìm thấy PowerGridManager trong Scene này.</color>");
            }

            GUILayout.Space(15);
            GUILayout.Label("<b>--- ĐIỀU KHIỂN TẤT CẢ CỬA TỰ ĐỘNG (BIO DOORS) ---</b>");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("🚪 MỞ TẤT CẢ CỬA BIO (Open All)", GUILayout.Height(30)))
            {
                foreach (var d in doors)
                {
                    if (d != null) d.RequestOpenDoor();
                }
                Debug.Log($"[CheatTool] Đã gửi lệnh mở {doors.Length} cánh cửa.");
            }

            if (GUILayout.Button("🔒 ĐÓNG TẤT CẢ CỬA BIO (Lock All 45s)", GUILayout.Height(30)))
            {
                foreach (var d in doors)
                {
                    if (d != null) d.RequestLockdownFromDCA();
                }
                Debug.Log($"[CheatTool] Đã gửi lệnh đóng {doors.Length} cánh cửa.");
            }
            GUILayout.EndHorizontal();
        }

        private PlayerController FindLocalPlayer()
        {
            var pcs = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var pc in pcs)
            {
                if (pc != null && pc.Object != null && pc.Object.IsValid && pc.HasInputAuthority)
                {
                    return pc;
                }
            }
            // Fallback nếu trong lobby hoặc chạy single
            if (pcs.Length > 0) return pcs[0];
            return null;
        }
    }
}
