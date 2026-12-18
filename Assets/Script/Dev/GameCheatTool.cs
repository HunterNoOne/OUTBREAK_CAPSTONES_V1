using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Fusion;
using Outbreak.Inventory;
using Outbreak.Interaction;
using Outbreak.Interaction.GeneratorPuzzle;
using Outbreak.Game;
using OUTBREAK.Game;
using OUTBREAK.Core;
using OUTBREAK.Lobby;
using OUTBREAK.DCA;
using Outbreak.PasswordDoor;
using Outbreak.DrainCleanTask;
using Outbreak.CameraRepairTask;
using Outbreak.WireTask;

namespace OUTBREAK.Dev
{
    /// <summary>
    /// GameCheatTool: Bộ công cụ Debug & Cheat tối thượng dành cho Nhà phát triển và Kiểm thử viên.
    /// - Tự động nạp sau khi load scene, không cần kéo thả tay.
    /// - Phím bật/tắt: F1, Dấu huyền (`~`), hoặc Insert.
    /// - Hỗ trợ đầy đủ: Hoàn thành nhanh Hồi 1-4, Mật mã cửa PIN 4 số, Điện & Cửa, Spawner Item, God Mode, Teleport.
    /// </summary>
    public class GameCheatTool : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitialize()
        {
            if (FindFirstObjectByType<GameCheatTool>() == null)
            {
                var go = new GameObject("[ULTIMATE_CHEAT_TOOL]");
                go.AddComponent<GameCheatTool>();
                DontDestroyOnLoad(go);
                Debug.Log("<color=#00FFA3><b>[GameCheatTool]</b> Đã kích hoạt Tool Cheat V2 tối thượng! Bấm [F1] hoặc [`~`] để mở.</color>");
            }
        }

        public static bool IsOpen { get; private set; }

        private bool _isOpen = false;
        private Rect _windowRect = new Rect(20, 20, 560, 660);
        private Vector2 _scrollPos = Vector2.zero;
        private int _selectedTab = 0;
        private readonly string[] _tabNames = new string[]
        {
            "Hồi & TG",
            "Mật Mã & MG",
            "Điện & Cửa",
            "Vật Phẩm",
            "Di Chuyển"
        };

        // Custom inputs
        private string _customItemIdInput = "item_dca_tablet";

        // Toggles
        private bool _godModeEnabled = false;
        private bool _infiniteStaminaEnabled = false;
        private bool _speedHackEnabled = false;
        private float _speedHackMultiplier = 3.0f;

        // Performance tracker
        private float _fps = 60f;
        private float _fpsUpdateTimer = 0f;

        private void Update()
        {
            // FPS Counter
            _fpsUpdateTimer += Time.unscaledDeltaTime;
            if (_fpsUpdateTimer >= 0.3f)
            {
                _fps = 1.0f / Mathf.Max(0.0001f, Time.unscaledDeltaTime);
                _fpsUpdateTimer = 0f;
            }

            // Phím tắt bật/tắt Menu: F1, BackQuote (`~`), Insert
            bool toggleKey = false;
            if (UnityEngine.InputSystem.Keyboard.current != null)
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb.f1Key.wasPressedThisFrame || kb.backquoteKey.wasPressedThisFrame || kb.insertKey.wasPressedThisFrame)
                {
                    toggleKey = true;
                }
                else if (_isOpen && kb.escapeKey.wasPressedThisFrame)
                {
                    // Cho phép ấn ESC để tắt Cheat tool nhanh
                    _isOpen = false;
                    IsOpen = false;
                }
            }
            else
            {
                if (Input.GetKeyDown(KeyCode.F1) || Input.GetKeyDown(KeyCode.BackQuote) || Input.GetKeyDown(KeyCode.Insert))
                {
                    toggleKey = true;
                }
                else if (_isOpen && Input.GetKeyDown(KeyCode.Escape))
                {
                    _isOpen = false;
                    IsOpen = false;
                }
            }

            if (toggleKey)
            {
                _isOpen = !_isOpen;
                IsOpen = _isOpen;
                if (_isOpen)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }

            // Xử lý God Mode (Bất tử & Tự hồi phục)
            if (_godModeEnabled)
            {
                var pc = FindLocalPlayer();
                if (pc != null)
                {
                    var ps = pc.GetComponent<PlayerState>();
                    if (ps != null)
                    {
                        if (ps.DamagePercentage > 0f) ps.DamagePercentage = 0f;
                        if (ps.IsIncapacitated) ps.IsIncapacitated = false;
                        if (ps.CurrentDisease != DiseaseType.None) ps.CureDisease(100f);
                    }
                }
            }

            // Xử lý Infinite Stamina
            if (_infiniteStaminaEnabled)
            {
                var pc = FindLocalPlayer();
                if (pc != null)
                {
                    var stamina = pc.GetComponent<PlayerStamina>();
                    if (stamina != null)
                    {
                        stamina.ResetStamina();
                    }
                }
            }

            // Xử lý Speed Hack / Bay noclip
            if (_speedHackEnabled)
            {
                var localPlayer = FindLocalPlayer();
                if (localPlayer != null)
                {
                    var cc = localPlayer.GetComponent<CharacterController>();
                    if (cc != null && cc.enabled)
                    {
                        Vector3 forward = Camera.main != null ? Camera.main.transform.forward : localPlayer.transform.forward;
                        Vector3 right = Camera.main != null ? Camera.main.transform.right : localPlayer.transform.right;
                        forward.y = 0f; forward.Normalize();
                        right.y = 0f; right.Normalize();

                        Vector3 move = Vector3.zero;
                        if (UnityEngine.InputSystem.Keyboard.current != null)
                        {
                            var kb = UnityEngine.InputSystem.Keyboard.current;
                            if (kb.wKey.isPressed) move += forward;
                            if (kb.sKey.isPressed) move -= forward;
                            if (kb.dKey.isPressed) move += right;
                            if (kb.aKey.isPressed) move -= right;
                            if (kb.spaceKey.isPressed) move += Vector3.up;
                            if (kb.leftShiftKey.isPressed || kb.leftCtrlKey.isPressed) move -= Vector3.up;
                        }
                        else
                        {
                            if (Input.GetKey(KeyCode.W)) move += forward;
                            if (Input.GetKey(KeyCode.S)) move -= forward;
                            if (Input.GetKey(KeyCode.D)) move += right;
                            if (Input.GetKey(KeyCode.A)) move -= right;
                            if (Input.GetKey(KeyCode.Space)) move += Vector3.up;
                            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.LeftControl)) move -= Vector3.up;
                        }

                        if (move.sqrMagnitude > 0.01f)
                        {
                            float speed = 12f * _speedHackMultiplier;
                            cc.Move(move.normalized * (speed * Time.deltaTime));
                        }
                    }
                }
            }
        }

        private void OnGUI()
        {
            if (!_isOpen) return;

            GUI.skin.window.fontSize = 13;
            GUI.skin.button.fontSize = 12;
            GUI.skin.label.fontSize = 12;

            _windowRect = GUI.Window(99991, _windowRect, DrawCheatWindow, "OUTBREAK CHEAT & TEST TOOL [F1 / ~]");
        }

        private void DrawCheatWindow(int windowID)
        {
            GUI.DragWindow(new Rect(0, 0, 560, 26));

            // Status Bar cố định ở trên
            DrawTopQuickStatusBar();

            GUILayout.Space(6);
            _selectedTab = GUILayout.Toolbar(_selectedTab, _tabNames, GUILayout.Height(32));
            GUILayout.Space(8);

            _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.Width(540), GUILayout.Height(530));

            switch (_selectedTab)
            {
                case 0:
                    DrawActsAndTasksTab();
                    GUILayout.Space(12);
                    DrawMatchAndLobbyTab();
                    break;
                case 1:
                    DrawPasswordDoorTab();
                    break;
                case 2:
                    DrawDoorsAndPowerTab();
                    break;
                case 3:
                    DrawItemsTab();
                    break;
                case 4:
                    DrawPlayerAndTeleportTab();
                    break;
            }

            GUILayout.EndScrollView();

            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(0.7f, 0.9f, 1f);
            if (GUILayout.Button("🔓 Mở Khóa Chuột (Unlock Cursor)", GUILayout.Height(26)))
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            GUI.backgroundColor = new Color(1f, 0.6f, 0.6f);
            if (GUILayout.Button("❌ Đóng Menu (F1 / ESC)", GUILayout.Height(26)))
            {
                _isOpen = false;
                IsOpen = false;
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();
        }

        private void DrawTopQuickStatusBar()
        {
            var net = NetWorkManager.Instance ?? FindFirstObjectByType<NetWorkManager>();
            var runner = net != null ? net.runner : null;
            var pc = FindLocalPlayer();
            var ps = pc != null ? pc.GetComponent<PlayerState>() : null;
            var taskMgr = TaskManager.Instance ?? FindFirstObjectByType<TaskManager>();

            string netStr = runner != null && runner.IsRunning
                ? (runner.IsServer ? "<color=#00FFA3>HOST</color>" : "<color=#FFCC00>CLIENT</color>")
                : "<color=#FF5555>OFFLINE</color>";

            string roleStr = ps != null
                ? (ps.IsInfected ? "<color=#FF4444>INFECTED</color>" : (ps.CurrentRole == PlayerRole.DCA ? "<color=#00D4FF>DCA</color>" : "<color=#00FFA3>SURVIVOR</color>"))
                : "<color=#888888>NONE</color>";

            string actStr = taskMgr != null ? GetActShortName(taskMgr.CurrentAct) : "LOBBY";
            string timerStr = taskMgr != null ? FormatTimer(taskMgr.MatchTimer) : "--:--";

            GUILayout.BeginVertical("box");
            GUILayout.BeginHorizontal();
            GUILayout.Label($"<b>FPS:</b> <color=#00FFCC>{_fps:F0}</color> | <b>Mạng:</b> {netStr} | <b>Thời gian:</b> <color=#FFDD44>{timerStr}</color>");
            GUILayout.FlexibleSpace();
            GUILayout.Label($"<b>Hồi:</b> <color=#FFAA00>{actStr}</color> | <b>Role:</b> {roleStr}");
            GUILayout.EndHorizontal();

            if (pc != null)
            {
                Vector3 p = pc.transform.position;
                GUILayout.Label($"<size=11><b>Vị trí:</b> X:{p.x:F1}, Y:{p.y:F1}, Z:{p.z:F1} | <b>Máu:</b> {(ps != null ? 100f - ps.DamagePercentage : 100f):F0}% | <b>Nhiễm:</b> {(ps != null ? ps.DamagePercentage : 0f):F0}%</size>");
            }
            GUILayout.EndVertical();
        }

        // ==========================================
        // TAB 0: HỒI & NHIỆM VỤ (ACTS & TASKS)
        // ==========================================
        private void DrawActsAndTasksTab()
        {
            var taskMgr = TaskManager.Instance ?? FindFirstObjectByType<TaskManager>();

            GUILayout.Label("<b><size=14><color=#00FFA3>--- TIẾN TRÌNH CỐT TRUYỆN (ACT STATE MACHINE) ---</color></size></b>");

            if (taskMgr == null)
            {
                GUILayout.Label("<color=yellow>Không tìm thấy TaskManager trong Scene này (có thể bạn đang ở Lobby).</color>");
                return;
            }

            bool canRunTaskCheats = CanRunAuthorityTaskCheats(taskMgr);
            if (!canRunTaskCheats)
            {
                GUILayout.Label("<color=yellow>Các lệnh thay đổi nhiệm vụ chỉ chạy trên Host hoặc khi chơi offline.</color>");
            }

            GUILayout.BeginVertical("box");
            GUILayout.Label($"Hồi Cốt Truyện Hiện Tại: <b><size=14><color=#FFAA00>{GetActTitle(taskMgr.CurrentAct)}</color></size></b>");
            GUILayout.Label($"Nhiệm vụ đã hoàn thành: <b>{taskMgr.CompletedTasks} / {taskMgr.RequiredTotalTasks}</b>");
            GUILayout.Label($"Nhiệm vụ bắt buộc hoàn thành: <b>{(taskMgr.AreAllMandatoryTasksDoneForCurrentAct() ? "<color=#00FFA3>ĐÃ ĐỦ ĐIỀU KIỆN QUA HỒI ✓</color>" : "<color=#FF6666>CHƯA ĐỦ ĐIỀU KIỆN</color>")}</b>");
            GUILayout.EndVertical();

            GUILayout.Space(8);

            // NÚT THẦN KỲ: HOÀN THÀNH NGAY HỒI HIỆN TẠI
            bool guiEnabled = GUI.enabled;
            GUI.enabled = guiEnabled && canRunTaskCheats;
            GUI.backgroundColor = new Color(0.2f, 1f, 0.4f);
            if (GUILayout.Button($"⚡ HOÀN THÀNH TOÀN BỘ MỤC TIÊU {GetActShortName(taskMgr.CurrentAct).ToUpper()} (TỰ ĐỘNG CHUYỂN HỒI)", GUILayout.Height(40)))
            {
                AutoCompleteCurrentAct(taskMgr);
            }
            GUI.backgroundColor = Color.white;
            GUI.enabled = guiEnabled;

            GUILayout.Space(6);
            GUI.enabled = guiEnabled && canRunTaskCheats;
            GUI.backgroundColor = new Color(0.1f, 0.85f, 1f);
            if (GUILayout.Button("VÀO THẲNG SƠ TÁN + MỞ QUIZ TABLET (TEST NHANH)", GUILayout.Height(36)))
            {
                JumpToEvacAndOpenQuiz(taskMgr);
            }
            GUI.backgroundColor = Color.white;
            GUI.enabled = guiEnabled;

            GUILayout.Space(6);
            GUI.backgroundColor = new Color(0f, 0.95f, 1f);
            if (GUILayout.Button("XEM THỬ GIAO DIỆN THẮNG TRẬN (SURVIVOR VICTORY UI)", GUILayout.Height(32)))
            {
                var ui = Outbreak.UI.SurvivorVictoryUI.EnsureInstance();
                if (ui != null)
                {
                    ui.ShowVictory(taskMgr.SelectedHelipadIndex >= 0 ? taskMgr.SelectedHelipadIndex : 0, taskMgr.ElapsedTime > 0 ? taskMgr.ElapsedTime : 485f);
                }
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Space(8);
            GUILayout.Label("<b>Chuyển Hồi Trực Tiếp (Direct Act Jump):</b>");
            GUI.enabled = guiEnabled && canRunTaskCheats;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("⚡ Hồi 1 (Điện)", GUILayout.Height(30)))
            {
                SetActForDebug(taskMgr, MatchAct.Act1_Power);
            }
            if (GUILayout.Button("🧪 Hồi 2 (Lab/Mật)", GUILayout.Height(30)))
            {
                SetActForDebug(taskMgr, MatchAct.Act2_Labs);
            }
            if (GUILayout.Button("💉 Hồi 3 (Vaccine)", GUILayout.Height(30)))
            {
                SetActForDebug(taskMgr, MatchAct.Act3_Vaccine);
            }
            if (GUILayout.Button("🚁 Hồi 4 (Sơ Tán)", GUILayout.Height(30)))
            {
                SetActForDebug(taskMgr, MatchAct.Evacuation);
            }
            GUILayout.EndHorizontal();
            GUI.enabled = guiEnabled;

            if (taskMgr.CurrentAct == MatchAct.Evacuation)
            {
                GUILayout.Space(10);
                GUILayout.Label("<b><size=13><color=#00FFA3>--- ĐIỀU KHIỂN GIAI ĐOẠN SƠ TÁN (HỒI 4) ---</color></size></b>");
                GUILayout.Label($"Trạng thái hiện tại: <b>{taskMgr.CurrentEvacState}</b> | Bãi đáp: <b>{(taskMgr.SelectedHelipadIndex == 0 ? "Alpha (Cổng Tây)" : taskMgr.SelectedHelipadIndex == 1 ? "Beta (Cổng Đông)" : "Chưa chọn")}</b>");

                GUILayout.BeginHorizontal();
                GUI.backgroundColor = new Color(0.2f, 0.9f, 1f);
                if (GUILayout.Button("1. Chọn Bãi Alpha (Cổng Tây)", GUILayout.Height(30)))
                {
                    taskMgr.SetSelectedHelipad(0);
                }
                GUI.backgroundColor = new Color(1f, 0.75f, 0.2f);
                if (GUILayout.Button("2. Chọn Bãi Beta (Cổng Đông)", GUILayout.Height(30)))
                {
                    taskMgr.SetSelectedHelipad(1);
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUI.backgroundColor = new Color(0.4f, 1f, 0.6f);
                if (GUILayout.Button("📍 Bay đến Bãi Alpha", GUILayout.Height(28)))
                {
                    var pad = Outbreak.Game.EvacuationHelipad.GetHelipad(0);
                    if (pad != null) TeleportPlayer(pad.transform.position + Vector3.up * 0.5f);
                    else TeleportToRoomOrDoor("LAB3_Exit_Extraction");
                }
                if (GUILayout.Button("📍 Bay đến Bãi Beta", GUILayout.Height(28)))
                {
                    var pad = Outbreak.Game.EvacuationHelipad.GetHelipad(1);
                    if (pad != null) TeleportPlayer(pad.transform.position + Vector3.up * 0.5f);
                    else TeleportToRoomOrDoor("POI");
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                GUI.enabled = guiEnabled && canRunTaskCheats;
                GUI.backgroundColor = new Color(0.3f, 1f, 0.3f);
                if (GUILayout.Button("⚡ Giả lập Vaccine vào bãi (Bắt đầu 2p phòng thủ)", GUILayout.Height(30)))
                {
                    taskMgr.IsVaccineInZone = true;
                    taskMgr.CurrentEvacState = Outbreak.Game.EvacSubState.DefendingZone;
                }
                if (GUILayout.Button("🏆 Kích Hoạt Thắng Trận (Sơ Tán Thành Công)", GUILayout.Height(30)))
                {
                    taskMgr.AddEvacDefenseProgress(100f);
                    taskMgr.TriggerGameWin();
                }
                GUI.backgroundColor = new Color(0f, 0.95f, 1f);
                if (GUILayout.Button("🎬 Xem Thử Giao Diện Thắng (Survivor Victory UI)", GUILayout.Height(30)))
                {
                    var ui = Outbreak.UI.SurvivorVictoryUI.EnsureInstance();
                    if (ui != null)
                    {
                        ui.ShowVictory(taskMgr.SelectedHelipadIndex >= 0 ? taskMgr.SelectedHelipadIndex : 0, taskMgr.ElapsedTime);
                    }
                }
                GUI.enabled = guiEnabled;
                GUI.backgroundColor = Color.white;
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(14);
            GUILayout.Label("<b><size=14><color=#00FFA3>--- DANH SÁCH NHIỆM VỤ ĐANG KÍCH HOẠT (ACTIVE TASKS) ---</color></size></b>");

            var activeTasks = taskMgr.ActiveTasks;
            if (activeTasks == null || activeTasks.Count == 0)
            {
                GUILayout.Label("<color=#AAAAAA>Hiện không có nhiệm vụ nào đang active (hoặc đã hoàn thành hết).</color>");
            }
            else
            {
                GUILayout.BeginHorizontal();
                GUI.backgroundColor = new Color(0.3f, 0.85f, 1f);
                GUI.enabled = guiEnabled && canRunTaskCheats;
                if (GUILayout.Button($"✔ HOÀN THÀNH TẤT CẢ {activeTasks.Count} NHIỆM VỤ ĐANG ACTIVE", GUILayout.Height(32)))
                {
                    foreach (var t in activeTasks.ToList())
                    {
                        if (t != null) CompleteTaskForDebug(taskMgr, t);
                    }
                }
                GUI.enabled = guiEnabled;
                GUI.backgroundColor = Color.white;
                GUILayout.EndHorizontal();

                GUILayout.Space(6);

                var localPlayer = FindLocalPlayer();
                Vector3 playerPos = localPlayer != null ? localPlayer.transform.position : Vector3.zero;

                for (int i = 0; i < activeTasks.Count; i++)
                {
                    var t = activeTasks[i];
                    if (t == null) continue;

                    float dist = Vector3.Distance(playerPos, t.transform.position);
                    string mandBadge = t.isMandatory ? "<color=#FF6666>[BẮT BUỘC]</color>" : "<color=#88CCFF>[PHỤ]</color>";

                    GUILayout.BeginVertical("box");
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"{i + 1}. <b>{t.displayName}</b> {mandBadge} ({dist:F0}m)", GUILayout.Width(300));

                    GUI.backgroundColor = new Color(0.4f, 1f, 0.5f);
                    GUI.enabled = guiEnabled && canRunTaskCheats;
                    if (GUILayout.Button("✔ Xong", GUILayout.Width(80), GUILayout.Height(24)))
                    {
                        CompleteTaskForDebug(taskMgr, t);
                    }
                    GUI.enabled = guiEnabled;
                    GUI.backgroundColor = new Color(1f, 0.85f, 0.3f);
                    if (GUILayout.Button("📍 Bay Đến", GUILayout.Width(90), GUILayout.Height(24)))
                    {
                        TeleportPlayer(t.transform.position + Vector3.up * 0.2f);
                    }
                    GUI.backgroundColor = Color.white;
                    GUILayout.EndHorizontal();
                    GUILayout.EndVertical();
                }
            }

            GUILayout.Space(14);
            GUILayout.Label("<b><size=14><color=#00FFA3>--- TIỆN ÍCH E-BOX SABOTAGE & MINIGAMES ---</color></size></b>");

            guiEnabled = GUI.enabled;
            GUI.enabled = guiEnabled && canRunTaskCheats;
            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(0.4f, 1f, 0.6f);
            if (GUILayout.Button("🔧 Sửa Tất Cả Hộp Điện E-Box", GUILayout.Height(30)))
            {
                var eboxes = FindObjectsByType<EBoxInteraction>(FindObjectsSortMode.None);
                foreach (var box in eboxes)
                {
                    if (box == null) continue;
                    box.SetFixedState(true);
                    box.SetSabotaged(false);

                    var t = box.GetComponent<GameTaskObject>();
                    if (t != null) CompleteTaskForDebug(taskMgr, t);
                }
                Debug.Log($"<color=#00FFA3>[CheatTool] Đã sửa {eboxes.Length} hộp điện E-Box!</color>");
            }

            GUI.backgroundColor = new Color(1f, 0.5f, 0.5f);
            if (GUILayout.Button("✂ Cắt Dây E-Box Ngẫu Nhiên (Sabotage)", GUILayout.Height(30)))
            {
                var eboxes = FindObjectsByType<EBoxInteraction>(FindObjectsSortMode.None);
                if (eboxes.Length > 0)
                {
                    var randomBox = eboxes[UnityEngine.Random.Range(0, eboxes.Length)];
                    var t = randomBox.GetComponent<GameTaskObject>();
                    var localPc = FindLocalPlayer();
                    if (t != null && localPc != null)
                    {
                        taskMgr.RequestEBoxCut(t, localPc.Object);
                        Debug.Log($"<color=orange>[CheatTool] Đã kích hoạt Sabotage cắt dây tại {t.displayName}!</color>");
                    }
                }
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();
            GUI.enabled = guiEnabled;

            GUILayout.Space(6);
            GUI.enabled = guiEnabled && canRunTaskCheats;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("🌊 Hoàn Thành Dọn Cống (Drain Clean)", GUILayout.Height(30)))
            {
                if (DrainCleanTaskManager.Instance != null)
                {
                    var drainManager = DrainCleanTaskManager.Instance;
                    var drainTask = drainManager.TaskObject;
                    if (drainTask == null && drainManager.CurrentActiveDrain != null)
                        drainTask = drainManager.CurrentActiveDrain.GetComponent<GameTaskObject>();
                    if (drainTask != null)
                    {
                        drainManager.ReportDrainTaskComplete();
                        Debug.Log("<color=#00FFA3>[CheatTool] Đã báo cáo hoàn thành Dọn Cống Thoát Khí!</color>");
                    }
                    else
                    {
                        Debug.LogWarning("[CheatTool] Không tìm thấy GameTaskObject của cống đang hoạt động; không thể hoàn thành task.");
                    }
                }
                else
                {
                    Debug.LogWarning("[CheatTool] Không tìm thấy DrainCleanTaskManager; không thể xác định cống đang hoạt động.");
                }
            }

            if (GUILayout.Button("📷 Sửa Toàn Bộ Camera Bị Hỏng", GUILayout.Height(30)))
            {
                if (CameraRepairTaskManager.Instance != null)
                {
                    CameraRepairTaskManager.Instance.CompleteCameraRepair();
                    Debug.Log("<color=#00FFA3>[CheatTool] Đã sửa chữa toàn bộ hệ thống Camera quan sát!</color>");
                }
                else
                {
                    Debug.LogWarning("[CheatTool] Không tìm thấy CameraRepairTaskManager; không thể hoàn thành task camera.");
                }
            }
            GUILayout.EndHorizontal();
            GUI.enabled = guiEnabled;
        }

        private void AutoCompleteCurrentAct(TaskManager taskMgr)
        {
            if (!CanRunAuthorityTaskCheats(taskMgr))
            {
                Debug.LogWarning("[CheatTool] Chỉ Host hoặc chế độ offline mới được hoàn thành nhiệm vụ bằng cheat.");
                return;
            }

            MatchAct act = taskMgr.CurrentAct;
            if ((int)act < (int)MatchAct.Act1_Power || (int)act > (int)MatchAct.Evacuation)
            {
                Debug.LogWarning($"[CheatTool] Không thể tự hoàn thành nhiệm vụ ở hồi {act}.");
                return;
            }

            var actTasks = FindObjectsByType<GameTaskObject>(FindObjectsSortMode.None)
                .Where(task => task != null && !task.IsCompleted && ActTaskMatcher.MatchesAct(task, act))
                .ToArray();

            if (act == MatchAct.Act1_Power)
            {
                foreach (var puzzle in FindObjectsByType<GeneratorPuzzleInteractable>(FindObjectsSortMode.None))
                {
                    var task = puzzle != null ? puzzle.GetComponent<GameTaskObject>() : null;
                    if (task != null && actTasks.Contains(task))
                        puzzle.SetRepaired(true);
                }
            }
            else if (act == MatchAct.Act2_Labs)
            {
                FindPasswordDoor()?.ForceUnlockAndOpen();
            }

            foreach (var task in actTasks)
            {
                CompleteTaskForDebug(taskMgr, task);
            }

            if (act == MatchAct.Act1_Power && PowerGridManager.Instance != null)
            {
                PowerGridManager.Instance.IsMainGeneratorOnline = true;
                PowerGridManager.Instance.IsMainTransformerOnline = true;
                PowerGridManager.Instance.EvaluateGrid();
            }

            switch (act)
            {
                case MatchAct.Act1_Power:
                    if (taskMgr.CurrentAct == act) taskMgr.AdvanceToAct(MatchAct.Act2_Labs);
                    Debug.Log("<color=#00FFA3>[CheatTool] Đã hoàn tất nhiệm vụ Hồi 1 và đồng bộ sang Hồi 2.</color>");
                    break;

                case MatchAct.Act2_Labs:
                    taskMgr.ReportColdStorageAnalyzed();
                    taskMgr.ReportFinalDocsCollected();
                    if (taskMgr.CurrentAct == act) taskMgr.AdvanceToAct(MatchAct.Act3_Vaccine);
                    Debug.Log("<color=#00FFA3>[CheatTool] Đã hoàn tất nhiệm vụ Hồi 2 và đồng bộ sang Hồi 3.</color>");
                    break;

                case MatchAct.Act3_Vaccine:
                    taskMgr.ReportVaccineCrafted();
                    Debug.Log("<color=#00FFA3>[CheatTool] Đã hoàn tất nhiệm vụ Hồi 3 và bắt đầu sơ tán.</color>");
                    break;

                case MatchAct.Evacuation:
                    taskMgr.AddEvacDefenseProgress(100f);
                    Debug.Log("<color=#00FFA3>[CheatTool] Đã hoàn tất sơ tán và kích hoạt điều kiện thắng.</color>");
                    break;
            }
        }

        private static bool CanRunAuthorityTaskCheats(TaskManager taskMgr)
        {
            if (taskMgr == null) return false;

            if (taskMgr.Object != null && taskMgr.Object.IsValid)
                return taskMgr.HasStateAuthority;

            NetworkRunner runner = taskMgr.Runner;
            return runner == null || !runner.IsRunning || taskMgr.HasStateAuthority;
        }

        private static void SetActForDebug(TaskManager taskMgr, MatchAct act)
        {
            if (!CanRunAuthorityTaskCheats(taskMgr)) return;

            taskMgr.CurrentAct = act;
            taskMgr.CompletedTasks = Mathf.Clamp((int)act - 1, 0, taskMgr.RequiredTotalTasks);
            taskMgr.UpdateActTasks(act);

            if (act == MatchAct.Evacuation)
                taskMgr.StartEvacuationPhase();
        }

        private static void CompleteTaskForDebug(TaskManager taskMgr, GameTaskObject task)
        {
            if (taskMgr == null || task == null || task.IsCompleted) return;
            if (!CanRunAuthorityTaskCheats(taskMgr)) return;

            var fuelGenerator = task.GetComponent<FuelGeneratorInteractable>();
            if (fuelGenerator != null && fuelGenerator.Object != null
                && fuelGenerator.Object.IsValid && fuelGenerator.HasStateAuthority)
            {
                fuelGenerator.NetworkedTotalFuelAdded = 3;
                fuelGenerator.NetworkedQuestCompleted = true;
                if (fuelGenerator.Runner != null)
                    fuelGenerator.NetworkedFuelTimer = TickTimer.CreateFromSeconds(fuelGenerator.Runner, 9999f);
            }

            var generatorPuzzle = task.GetComponent<GeneratorPuzzleInteractable>();
            if (generatorPuzzle != null)
                generatorPuzzle.SetRepaired(true);

            var secondaryRegulator = task.GetComponent<Outbreak.CircuitMinigame.SecondaryRegulatorCircuitInteractable>();
            if (secondaryRegulator != null)
            {
                secondaryRegulator.SetRepaired(true);
                PowerGridManager.Instance?.SetSecondaryRegulatorRepaired(true);
                PowerGridManager.Instance?.EvaluateGrid();
            }

            var ebox = task.GetComponent<EBoxInteraction>();
            if (ebox != null)
            {
                ebox.SetFixedState(true);
                ebox.SetSabotaged(false);
            }

            taskMgr.CompleteTask(task);
        }

        // ==========================================
        // TAB 1: MẬT MÃ CỬA KHO MẬT (SECRET LAB)
        // ==========================================
        private void DrawPasswordDoorTab()
        {
            GUILayout.Label("<b><size=14><color=#00FFA3>--- MẬT MÃ CỬA KHO MẬT (HỒI 2) ---</color></size></b>");

            var passwordDoor = FindPasswordDoor();

            if (passwordDoor == null)
            {
                GUILayout.Label("<color=yellow>Chưa tìm thấy Cửa Kho Mật / Cửa có bảng mật khẩu trong Scene này.</color>");
                return;
            }

            int code = passwordDoor.PasswordCode;
            string codeStr = code >= 0 ? code.ToString("D4") : "Chưa sinh mã";
            bool isUnlocked = passwordDoor.IsPasswordUnlocked;

            GUILayout.BeginVertical("box");
            GUILayout.Label($"Cánh cửa: <b><color=#00D4FF>{passwordDoor.DoorDisplayName}</color></b> ({passwordDoor.name})");
            GUILayout.Label($"Trạng thái cửa: {(isUnlocked ? "<color=#00FFA3><b>ĐÃ MỞ KHÓA HOÀN TOÀN 🔓</b></color>" : "<color=#FF5555><b>ĐANG KHÓA CHỜ GIẢI MÃ 🔒</b></color>")}");
            GUILayout.Label($"Nhập sai: <b>{passwordDoor.WrongAttempts}/3 lần</b> | Khóa bàn phím: <b>{passwordDoor.RemainingLockoutTime:F1}s</b>");
            GUILayout.EndVertical();

            GUILayout.Space(8);

            // BẢNG HIỂN THỊ MẬT MÃ 4 CHỮ SỐ TRỰC QUAN
            GUILayout.BeginVertical("box");
            GUILayout.Label("<b><color=#FFCC00>MẬT MÃ 4 CHỮ SỐ HIỆN TẠI (CHÍNH XÁC):</color></b>");
            GUILayout.BeginHorizontal();
            if (code >= 0)
            {
                int d0 = (code / 1000) % 10;
                int d1 = (code / 100) % 10;
                int d2 = (code / 10) % 10;
                int d3 = code % 10;

                GUILayout.Label($"<size=22><color=#00FFFF><b> [ {d0} ] </b></color></size>", GUILayout.Width(90));
                GUILayout.Label($"<size=22><color=#00FFFF><b> [ {d1} ] </b></color></size>", GUILayout.Width(90));
                GUILayout.Label($"<size=22><color=#00FFFF><b> [ {d2} ] </b></color></size>", GUILayout.Width(90));
                GUILayout.Label($"<size=22><color=#00FFFF><b> [ {d3} ] </b></color></size>", GUILayout.Width(90));
            }
            else
            {
                GUILayout.Label("<size=18><color=red>Chưa được khởi tạo</color></size>");
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(10);
            GUILayout.Label("<b>Hành Động Nhanh (1-Click Actions):</b>");

            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(0.2f, 1f, 0.4f);
            if (GUILayout.Button("🔓 MỞ KHÓA CỬA KHO MẬT NGAY", GUILayout.Height(36)))
            {
                if (passwordDoor.Zone != null)
                {
                    passwordDoor.Zone.UnlockAndOpenAllRoomDoors();
                }
                else
                {
                    passwordDoor.ForceUnlockAndOpen();
                }
                Debug.Log("<color=#00FFA3>[CheatTool] ĐÃ MỞ KHÓA VÀ MỞ TOÀN BỘ CỬA PHÒNG THÀNH CÔNG!</color>");
            }

            GUI.backgroundColor = new Color(0.3f, 0.85f, 1f);
            if (GUILayout.Button("📝 TỰ ĐỘNG NHẬP MÃ ĐÚNG", GUILayout.Height(36)))
            {
                if (code >= 0)
                {
                    passwordDoor.SubmitPassword(code.ToString("D4"));
                    Debug.Log($"<color=#00FFA3>[CheatTool] Đã gửi mã chính xác {code:D4} vào cửa!</color>");
                }
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("🎲 Đổi Mật Mã Ngẫu Nhiên Mới", GUILayout.Height(30)))
            {
                passwordDoor.GenerateNewPasswordCode();
                Debug.Log($"<color=#00FFFF>[CheatTool] Đã sinh mật mã mới: {passwordDoor.PasswordCode:D4}</color>");
            }

            if (GUILayout.Button("🧼 Xóa Phạt Khóa 15s & Lỗi Sai", GUILayout.Height(30)))
            {
                passwordDoor.NetworkedLockoutTimer = 0f;
                passwordDoor.NetworkedWrongAttempts = 0;
                Debug.Log("<color=#00FFA3>[CheatTool] Đã xóa toàn bộ thời gian khóa phạt của cửa!</color>");
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(1f, 0.85f, 0.3f);
            if (GUILayout.Button("📍 Dịch Chuyển Đến Cửa Kho Mật", GUILayout.Height(32)))
            {
                TeleportPlayer(passwordDoor.transform.position + passwordDoor.transform.forward * 1.5f);
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();
        }

        // ==========================================
        // TAB 2: LƯỚI ĐIỆN & CỬA (POWER & DOORS)
        // ==========================================
        private void DrawDoorsAndPowerTab()
        {
            var powerGrid = PowerGridManager.Instance ?? FindFirstObjectByType<PowerGridManager>();
            var doors = FindObjectsByType<BioAutoDoorController>(FindObjectsSortMode.None);

            GUILayout.Label("<b><size=14><color=#00FFA3>--- ĐIỀU KHIỂN HỆ THỐNG ĐIỆN TOÀN BẢN ĐỒ ---</color></size></b>");

            if (powerGrid != null)
            {
                GUILayout.BeginVertical("box");
                GUILayout.Label($"Máy phát chính (Main Gen): <b>{(powerGrid.IsMainGeneratorOnline ? "<color=#00FFA3>BẬT (ONLINE)</color>" : "<color=#FF5555>TẮT (OFFLINE)</color>")}</b>");
                GUILayout.Label($"Máy biến áp chính (Transformer): <b>{(powerGrid.IsMainTransformerOnline ? "<color=#00FFA3>BẬT (ONLINE)</color>" : "<color=#FF5555>TẮT (OFFLINE)</color>")}</b>");
                GUILayout.Label($"Máy điều áp thứ cấp (Regulator): <b>{(powerGrid.IsSecondaryRegulatorOnline ? "<color=#00FFA3>BẬT (ONLINE)</color>" : "<color=#FF5555>TẮT (OFFLINE)</color>")}</b>");
                GUILayout.EndVertical();

                GUILayout.Space(6);
                GUILayout.BeginHorizontal();
                GUI.backgroundColor = new Color(0.3f, 1f, 0.5f);
                if (GUILayout.Button("⚡ CẤP ĐIỆN TOÀN TRẠM (Full Power)", GUILayout.Height(35)))
                {
                    powerGrid.IsMainGeneratorOnline = true;
                    powerGrid.IsMainTransformerOnline = true;
                    powerGrid.IsSecondaryRegulatorOnline = true;
                    powerGrid.EvaluateGrid();
                    Debug.Log("<color=#00FFA3>[CheatTool] Đã bật toàn bộ điện trạm!</color>");
                }

                GUI.backgroundColor = new Color(1f, 0.45f, 0.45f);
                if (GUILayout.Button("🌑 CÚP ĐIỆN TOÀN TRẠM (Blackout)", GUILayout.Height(35)))
                {
                    powerGrid.IsMainGeneratorOnline = false;
                    powerGrid.IsMainTransformerOnline = false;
                    powerGrid.IsSecondaryRegulatorOnline = false;
                    powerGrid.EvaluateGrid();
                    Debug.Log("<color=#FF5555>[CheatTool] Đã ngắt điện toàn trạm!</color>");
                }
                GUI.backgroundColor = Color.white;
                GUILayout.EndHorizontal();

                GUILayout.Space(6);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("🔋 Nạp Đầy Nhiên Liệu Máy Phát (Fuel Gen 100%)", GUILayout.Height(30)))
                {
                    var fuelGen = FindFirstObjectByType<FuelGeneratorInteractable>();
                    if (fuelGen != null)
                    {
                        fuelGen.NetworkedTotalFuelAdded = 3;
                        fuelGen.NetworkedQuestCompleted = true;
                        fuelGen.NetworkedFuelTimer = TickTimer.CreateFromSeconds(fuelGen.Runner, 9999f);
                        fuelGen.GetComponent<GameTaskObject>()?.ReportComplete();
                        powerGrid.EvaluateGrid();
                        Debug.Log("<color=#00FFA3>[CheatTool] Đã nạp đầy nhiên liệu cho máy phát điện!</color>");
                    }
                }

                if (GUILayout.Button("🔧 Sửa Toàn Bộ Máy Biến Áp (Puzzle Auto-Solve)", GUILayout.Height(30)))
                {
                    var puzzles = FindObjectsByType<GeneratorPuzzleInteractable>(FindObjectsSortMode.None);
                    foreach (var p in puzzles)
                    {
                        p.SetRepaired(true);
                        p.GetComponent<GameTaskObject>()?.ReportComplete();
                    }
                    powerGrid.IsMainTransformerOnline = true;
                    powerGrid.IsSecondaryRegulatorOnline = true;
                    powerGrid.EvaluateGrid();
                    Debug.Log($"<color=#00FFA3>[CheatTool] Đã giải xong {puzzles.Length} puzzle máy phát!</color>");
                }
                GUILayout.EndHorizontal();

                GUILayout.Space(4);
                GUILayout.BeginHorizontal();
                GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
                if (GUILayout.Button("💥 Phá Hỏng Biến Áp Chính", GUILayout.Height(28)))
                {
                    var puzzles = FindObjectsByType<GeneratorPuzzleInteractable>(FindObjectsSortMode.None);
                    foreach (var p in puzzles)
                    {
                        p.SetRepaired(false);
                    }
                    powerGrid.IsMainTransformerOnline = false;
                    powerGrid.EvaluateGrid();
                    Debug.Log("<color=#FF5555>[CheatTool] Đã phá hỏng máy biến áp chính -> Sập điện tổng!</color>");
                }

                if (GUILayout.Button("💥 Phá Hỏng Biến Áp Tech (Regulator)", GUILayout.Height(28)))
                {
                    if (powerGrid.SecondaryRegulator != null)
                    {
                        var genPuzzle = powerGrid.SecondaryRegulator.GetComponent<GeneratorPuzzleInteractable>();
                        if (genPuzzle != null) genPuzzle.SetRepaired(false);
                    }
                    powerGrid.IsSecondaryRegulatorOnline = false;
                    powerGrid.EvaluateGrid();
                    Debug.Log("<color=#FF5555>[CheatTool] Đã phá biến áp Tech -> TechRoom mất điện, các phòng khác vẫn chạy!</color>");
                }
                GUI.backgroundColor = Color.white;
                GUILayout.EndHorizontal();

                GUILayout.Space(8);
                GUILayout.Label("<b><color=#FFD700>🔌 QUẢN LÝ E-BOX TECH ROOM (HỎNG NGẪU NHIÊN / DỰ PHÒNG)</color></b>");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("🎲 Random Lại 2 E-Box", GUILayout.Height(30)))
                {
                    var techRoom = Outbreak.Game.RoomPowerZone.AllRooms.Find(r => r != null && r.RoomID == "TechRoom");
                    if (techRoom != null) techRoom.RandomizeEBoxStates();
                }
                if (GUILayout.Button("⚡ Sửa Hộp 1, Phá Hộp 2", GUILayout.Height(30)))
                {
                    var techRoom = Outbreak.Game.RoomPowerZone.AllRooms.Find(r => r != null && r.RoomID == "TechRoom");
                    if (techRoom != null)
                    {
                        if (techRoom.EBox1 != null) { techRoom.EBox1.SetFixedState(true); techRoom.EBox1.SetSabotaged(false); }
                        if (techRoom.EBox2 != null) { techRoom.EBox2.SetFixedState(false); techRoom.EBox2.SetSabotaged(true); }
                        techRoom.EvaluatePower(powerGrid.IsMainPowerOnline, powerGrid.IsTechRoomPowerAvailable);
                    }
                }
                if (GUILayout.Button("⚡ Sửa Hộp 2, Phá Hộp 1", GUILayout.Height(30)))
                {
                    var techRoom = Outbreak.Game.RoomPowerZone.AllRooms.Find(r => r != null && r.RoomID == "TechRoom");
                    if (techRoom != null)
                    {
                        if (techRoom.EBox1 != null) { techRoom.EBox1.SetFixedState(false); techRoom.EBox1.SetSabotaged(true); }
                        if (techRoom.EBox2 != null) { techRoom.EBox2.SetFixedState(true); techRoom.EBox2.SetSabotaged(false); }
                        techRoom.EvaluatePower(powerGrid.IsMainPowerOnline, powerGrid.IsTechRoomPowerAvailable);
                    }
                }
                if (GUILayout.Button("💥 Phá Sạch Cả 2 Hộp", GUILayout.Height(30)))
                {
                    var techRoom = Outbreak.Game.RoomPowerZone.AllRooms.Find(r => r != null && r.RoomID == "TechRoom");
                    if (techRoom != null)
                    {
                        if (techRoom.EBox1 != null) { techRoom.EBox1.SetFixedState(false); techRoom.EBox1.SetSabotaged(true); }
                        if (techRoom.EBox2 != null) { techRoom.EBox2.SetFixedState(false); techRoom.EBox2.SetSabotaged(true); }
                        techRoom.EvaluatePower(powerGrid.IsMainPowerOnline, powerGrid.IsTechRoomPowerAvailable);
                    }
                }
                GUILayout.EndHorizontal();
            }
            else
            {
                GUILayout.Label("<color=yellow>Không tìm thấy PowerGridManager trong Scene này.</color>");
            }

            GUILayout.Space(14);
            GUILayout.Label($"<b><size=14><color=#00FFA3>--- ĐIỀU KHIỂN {doors.Length} CỬA TỰ ĐỘNG (BIO DOORS) ---</color></size></b>");

            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(0.4f, 1f, 0.6f);
            if (GUILayout.Button("🚪 MỞ TẤT CẢ CÁC CỬA (Open All)", GUILayout.Height(34)))
            {
                foreach (var d in doors)
                {
                    if (d != null) d.RequestOpenDoor();
                }
                Debug.Log($"[CheatTool] Đã mở {doors.Length} cánh cửa.");
            }

            GUI.backgroundColor = new Color(1f, 0.6f, 0.3f);
            if (GUILayout.Button("🔒 KHÓA TẤT CẢ CỬA (Lockdown 45s)", GUILayout.Height(34)))
            {
                foreach (var d in doors)
                {
                    if (d != null) d.RequestLockdownFromDCA();
                }
                Debug.Log($"[CheatTool] Đã khóa {doors.Length} cánh cửa.");
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            if (GUILayout.Button("🔄 Xóa Thời Gian Hồi (Reset Cooldown Toàn Bộ Cửa)", GUILayout.Height(28)))
            {
                foreach (var d in doors)
                {
                    if (d != null)
                    {
                        d.NetworkedCooldownTimer = 0f;
                    }
                }
                Debug.Log("[CheatTool] Đã xóa cooldown của tất cả các cửa.");
            }
        }

        // ==========================================
        // TAB 3: KHO ĐỒ & VẬT PHẨM (ITEMS)
        // ==========================================
        private void DrawItemsTab()
        {
            var pc = FindLocalPlayer();
            var inv = pc != null ? pc.Inventory : null;
            var runner = pc != null ? pc.Runner : null;

            GUILayout.Label("<b><size=14><color=#00FFA3>--- SPAWN VẬT PHẨM & TÚI ĐỒ (INVENTORY) ---</color></size></b>");

            if (pc == null)
            {
                GUILayout.Label("<color=red>Chưa tìm thấy người chơi Local trong Scene!</color>");
                return;
            }

            ItemDatabase db = inv != null ? inv.itemDatabase : null;
            if (db == null)
            {
#if UNITY_EDITOR
                db = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/Prefab/Invertory/ItemDatabase.asset");
#endif
            }

            // GÓI COMBO 1 CHẠM
            GUILayout.BeginVertical("box");
            GUILayout.Label("<b>Gói Combo Test Nhanh (1 Chạm):</b>");
            GUILayout.BeginHorizontal();

            GUI.backgroundColor = new Color(0.3f, 1f, 0.5f);
            if (GUILayout.Button("🎁 Combo Sinh Tồn", GUILayout.Height(32)))
            {
                string[] combo = { "item_dca_tablet", "item_vaccine", "item_medkit", "Key", "item_energy", "item_repair_tool", "item_camera_glass" };
                foreach (var id in combo) inv?.RequestAddItem(id, 1);
            }

            GUI.backgroundColor = new Color(0.3f, 0.85f, 1f);
            if (GUILayout.Button("🧪 Combo Hồi 2 & 3", GUILayout.Height(32)))
            {
                string[] combo = { "item_document", "Item_PlantSample", "item_vitamin_c", "item_vaccine_ultra" };
                foreach (var id in combo) inv?.RequestAddItem(id, 1);
            }

            GUI.backgroundColor = new Color(1f, 0.8f, 0.3f);
            if (GUILayout.Button("🛡️ Combo Kháng Độc", GUILayout.Height(32)))
            {
                string[] combo = { "Mask", "item_gloves", "item_adrenaline", "item_sedative" };
                foreach (var id in combo) inv?.RequestAddItem(id, 1);
            }

            GUI.backgroundColor = new Color(1f, 0.45f, 0.45f);
            if (GUILayout.Button("🗑️ Xóa Sạch Túi", GUILayout.Height(32)))
            {
                if (inv != null)
                {
                    for (int i = 0; i < InventoryManager.INVENTORY_SIZE; i++)
                    {
                        inv.ConsumeItem(i, 999);
                    }
                    Debug.Log("<color=#FF5555>[CheatTool] Đã dọn sạch túi đồ!</color>");
                }
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.Space(8);
            GUILayout.Label("<b>Nhập Item ID Bất Kỳ:</b>");
            GUILayout.BeginHorizontal();
            _customItemIdInput = GUILayout.TextField(_customItemIdInput, GUILayout.Width(200), GUILayout.Height(26));
            if (GUILayout.Button("+ Nhận Vào Túi", GUILayout.Width(130), GUILayout.Height(26)))
            {
                if (inv != null && !string.IsNullOrEmpty(_customItemIdInput))
                {
                    inv.RequestAddItem(_customItemIdInput.Trim(), 1);
                    Debug.Log($"[CheatTool] Nhận item ID '{_customItemIdInput.Trim()}'.");
                }
            }
            if (GUILayout.Button("Drop Ra Sàn", GUILayout.Width(130), GUILayout.Height(26)))
            {
                if (!string.IsNullOrEmpty(_customItemIdInput))
                {
                    SpawnItemOnGround(_customItemIdInput.Trim(), db, runner, pc.transform.position + pc.transform.forward * 1.5f + Vector3.up * 0.5f);
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            GUILayout.Label("<b>Danh Sách Item Chi Tiết Theo Nhóm:</b>");

            var itemsToSpawn = new (string id, string name, string category)[]
            {
                // Nhiệm Vụ & Cốt Truyện
                ("item_dca_tablet", "📱 Máy Tính Bảng DCA", "Nhiệm Vụ"),
                ("Key", "🔑 Chìa Khóa Cơ", "Nhiệm Vụ"),
                ("item_energy", "⛽ Nhiên Liệu Máy Phát", "Nhiệm Vụ"),
                ("item_repair_tool", "🔧 Hộp Đồ Nghề Sửa Chữa", "Nhiệm Vụ"),
                ("item_camera_glass", "🔍 Lớp Kính Camera", "Nhiệm Vụ"),
                ("item_document", "📄 Tài Liệu Nghiên Cứu", "Nhiệm Vụ"),
                ("Item_PlantSample", "🌿 Mẫu Thực Vật", "Nhiệm Vụ"),
                ("item_vaccine_ultra", "🧪 Ultra Vaccine (Thắng Trận)", "Nhiệm Vụ"),

                // Y Tế & Sinh Tồn
                ("item_vaccine", "💉 Vaccine Thường", "Y Tế"),
                ("item_medkit", "🩹 Hộp Cứu Thương Medkit", "Y Tế"),
                ("Item_Bandage", "🩹 Băng Gạc Vô Trùng", "Y Tế"),
                ("Item_StrongHeal", "🧪 Thuốc Hồi Phục Mạnh", "Y Tế"),
                ("item_sedative", "💊 Thuốc An Thần", "Y Tế"),
                ("item_adrenaline", "⚡ Adrenaline Tăng Tốc", "Y Tế"),
                ("item_vitamin_c", "🍋 Vitamin C", "Y Tế"),
                ("item_antibiotics", "💊 Kháng Sinh", "Y Tế"),
                ("item_herbal_soup", "🥣 Canh Thảo Dược", "Y Tế"),

                // Trang Bị & Nguyên Liệu
                ("Mask", "😷 Khẩu Trang Bảo Hộ", "Trang Bị"),
                ("item_gloves", "🧤 Găng Tay Bảo Hộ", "Trang Bị"),
                ("item_walking_stick", "🦯 Gậy Chống", "Trang Bị"),
                ("item_scrap_battery", "🔋 Pin Phế Liệu", "Nguyên Liệu"),
                ("item_scrap_wires", "🔌 Dây Điện Phế Liệu", "Nguyên Liệu"),
                ("item_gold_coin", "🪙 Đồng Xu Vàng", "Nguyên Liệu")
            };

            foreach (var item in itemsToSpawn)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"<b>{item.name}</b> <color=#888888>({item.id})</color>", GUILayout.Width(260));

                if (GUILayout.Button("+ Túi", GUILayout.Width(110), GUILayout.Height(24)))
                {
                    inv?.RequestAddItem(item.id, 1);
                }

                if (GUILayout.Button("Drop", GUILayout.Width(110), GUILayout.Height(24)))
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
                Debug.LogWarning("[CheatTool] Chỉ Host/Server mới có quyền spawn vật phẩm lên mạng Fusion!");
                return;
            }

            ItemData data = db != null ? db.GetById(itemId) : null;
            if (data != null && data.dropPrefab != null)
            {
                NetworkObject spawnedObj = runner.Spawn(data.dropPrefab, pos, Quaternion.identity);
                if (spawnedObj != null)
                {
                    var pickup = spawnedObj.GetComponent<ItemPickupInteractable>();
                    if (pickup != null) pickup.InitFromInventory(data.itemId, 1, data);
                    var rb = spawnedObj.GetComponent<Rigidbody>();
                    if (rb != null) rb.isKinematic = false;
                    Debug.Log($"[CheatTool] Đã spawn '{data.itemName}' tại {pos}");
                }
            }
            else
            {
                Debug.LogWarning($"[CheatTool] Không tìm thấy dữ liệu dropPrefab cho item: {itemId}");
            }
        }

        // ==========================================
        // TAB 4: BẢN THÂN & TELEPORT (PLAYER)
        // ==========================================
        private void DrawPlayerAndTeleportTab()
        {
            var pc = FindLocalPlayer();
            var ps = pc != null ? pc.GetComponent<PlayerState>() : null;
            var stamina = pc != null ? pc.GetComponent<PlayerStamina>() : null;

            GUILayout.Label("<b><size=14><color=#00FFA3>--- ĐIỀU KHIỂN NHÂN VẬT & CHEAT BẢN THÂN ---</color></size></b>");

            if (pc == null || ps == null)
            {
                GUILayout.Label("<color=red>Chưa tìm thấy Local Player trong Scene!</color>");
                return;
            }

            // TOGGLES TIỆN ÍCH
            GUILayout.BeginVertical("box");
            GUILayout.Label("<b>Chế Độ Bất Tử & Siêu Năng Lực:</b>");

            _godModeEnabled = GUILayout.Toggle(_godModeEnabled, " 🛡️ <b>BẬT BẤT TỬ (GOD MODE)</b>: Không mất máu, tự giải bệnh, không thể gục ngã.");
            _infiniteStaminaEnabled = GUILayout.Toggle(_infiniteStaminaEnabled, " ⚡ <b>VÔ HẠN THỂ LỰC (INFINITE STAMINA)</b>: Chạy nhảy thoải mái không lo kiệt sức.");
            _speedHackEnabled = GUILayout.Toggle(_speedHackEnabled, " 🚀 <b>BAY XUYÊN TƯỜNG (SPEED HACK / NOCLIP)</b>: [WASD] + [Space: Lên] / [Shift: Xuống].");

            if (_speedHackEnabled)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Tốc độ bay: <b>{_speedHackMultiplier:F1}x</b>", GUILayout.Width(130));
                _speedHackMultiplier = GUILayout.HorizontalSlider(_speedHackMultiplier, 1.0f, 10.0f);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();

            GUILayout.Space(8);
            GUILayout.Label("<b>Hồi Phục & Chỉ Số:</b>");
            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(0.3f, 1f, 0.5f);
            if (GUILayout.Button("💚 Hồi Đầy Máu & Giải Bệnh", GUILayout.Height(30)))
            {
                ps.CureDisease(100f);
                ps.DamagePercentage = 0f;
                ps.IsIncapacitated = false;
            }

            GUI.backgroundColor = new Color(0.3f, 0.85f, 1f);
            if (GUILayout.Button("⚡ Hồi Đầy Thể Lực", GUILayout.Height(30)))
            {
                stamina?.ResetStamina();
            }

            GUI.backgroundColor = new Color(1f, 0.85f, 0.3f);
            if (GUILayout.Button("🩹 Hồi Sinh / Đứng Dậy", GUILayout.Height(30)))
            {
                ps.Revive(100f);
            }

            GUI.backgroundColor = new Color(1f, 0.5f, 0.5f);
            if (GUILayout.Button("💀 Tự Gục Ngã", GUILayout.Height(30)))
            {
                ps.DamagePercentage = 100f;
                ps.IsIncapacitated = true;
                ps.IncapacitationTimer = 45f;
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("<b>Chuyển Đổi Role Tức Thì:</b>");
            GUILayout.BeginHorizontal();

            GUI.backgroundColor = new Color(0.3f, 1f, 0.5f);
            if (GUILayout.Button("🟢 SURVIVOR", GUILayout.Height(32)))
            {
                if (ps.IsInfected) ps.CureInfected();
                PlayerRoleRegistry.SetRole(ps.Object.InputAuthority, PlayerRole.Survivor);
                ps.CurrentRole = PlayerRole.Survivor;
                ps.IsIncapacitated = false;
                Debug.Log("<color=#00FFA3>[CheatTool] Đã đổi Role thành Survivor!</color>");
            }

            GUI.backgroundColor = new Color(0.2f, 0.7f, 1f);
            if (GUILayout.Button("🔵 DCA OFFICER", GUILayout.Height(32)))
            {
                if (ps.IsInfected) ps.CureInfected();
                PlayerRoleRegistry.SetRole(ps.Object.InputAuthority, PlayerRole.DCA);
                ps.CurrentRole = PlayerRole.DCA;
                ps.IsIncapacitated = false;
                Debug.Log("<color=#00D4FF>[CheatTool] Đã đổi Role thành DCA Officer!</color>");
            }

            GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
            if (GUILayout.Button("🔴 INFECTED", GUILayout.Height(32)))
            {
                ps.ConvertIntoInfected(force: true);
                Debug.Log("<color=#FF4444>[CheatTool] Đã biến đổi thành Infected!</color>");
            }

            GUI.backgroundColor = new Color(0.85f, 0.55f, 1f);
            if (GUILayout.Button("🧬 +50 EXP Quái", GUILayout.Height(32)))
            {
                ps.AddEvolutionPoints(50f);
                Debug.Log("<color=#BB66FF>[CheatTool] Đã cộng +50 EXP Tiến Hóa!</color>");
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();

            GUILayout.Space(14);
            GUILayout.Label("<b><size=14><color=#00FFA3>--- DỊCH CHUYỂN TỨC THỜI (MAP TELEPORT POINTS) ---</color></size></b>");

            var teleportLocations = new (string name, string roomKeyword)[]
            {
                ("Sảnh Trung Tâm (Central HUB)", "HUB"),
                ("Phòng Máy Phát Điện (Generator Main)", "GEN_MAIN"),
                ("Phòng Biến Áp (Transformer Aux)", "GEN_AUX"),
                ("Phòng Kho Lạnh (Cold Storage)", "STORAGE"),
                ("Cửa Kho Mật (Secret Lab)", "SECRET"),
                ("Phòng Y Tế (Medical Lab)", "MEDICAL"),
                ("Phòng Sinh Học (Biology Lab)", "BIOLOGY"),
                ("Phòng Hóa Học (Chemical Lab)", "CHEMICAL"),
                ("Phòng Kỹ Thuật (Workshop / Security)", "WORKSHOP")
            };

            for (int i = 0; i < teleportLocations.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                var loc1 = teleportLocations[i];
                if (GUILayout.Button($"📍 {loc1.name}", GUILayout.Height(28)))
                {
                    TeleportToRoomOrDoor(loc1.roomKeyword);
                }

                if (i + 1 < teleportLocations.Length)
                {
                    var loc2 = teleportLocations[i + 1];
                    if (GUILayout.Button($"📍 {loc2.name}", GUILayout.Height(28)))
                    {
                        TeleportToRoomOrDoor(loc2.roomKeyword);
                    }
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(4);
            var helipad = GameObject.Find("Helipad") ?? GameObject.Find("Helipad_Evac");
            if (GUILayout.Button("🚁 Sân Trực Thăng Sơ Tán (Helipad Evacuation)", GUILayout.Height(30)))
            {
                if (helipad != null)
                {
                    TeleportPlayer(helipad.transform.position + Vector3.up * 1f);
                }
                else
                {
                    TeleportToRoomOrDoor("POI_ALPHA");
                }
            }
        }

        private void TeleportToRoomOrDoor(string keyword)
        {
            var doors = FindObjectsByType<BioAutoDoorController>(FindObjectsSortMode.None);
            foreach (var d in doors)
            {
                if (d != null && (d.name.ToUpper().Contains(keyword.ToUpper()) || d.DoorDisplayName.ToUpper().Contains(keyword.ToUpper())))
                {
                    TeleportPlayer(d.transform.position + d.transform.forward * 1.5f);
                    return;
                }
            }

            // Fallback tìm GameTaskObject
            var tasks = FindObjectsByType<GameTaskObject>(FindObjectsSortMode.None);
            foreach (var t in tasks)
            {
                if (t != null && (t.name.ToUpper().Contains(keyword.ToUpper()) || t.displayName.ToUpper().Contains(keyword.ToUpper())))
                {
                    TeleportPlayer(t.transform.position + Vector3.up * 0.2f);
                    return;
                }
            }

            Debug.LogWarning($"[CheatTool] Chưa tìm thấy vị trí khớp với '{keyword}' trong Scene hiện tại!");
        }

        private void TeleportPlayer(Vector3 targetPos)
        {
            var pc = FindLocalPlayer();
            if (pc == null) return;

            var cc = pc.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            pc.transform.position = targetPos + Vector3.up * 0.25f;

            if (cc != null) cc.enabled = true;
            Debug.Log($"<color=#00FFA3>[CheatTool] Đã dịch chuyển người chơi tới: {targetPos}</color>");
        }

        // ==========================================
        // TAB 5: TRẬN ĐẤU & PHÒNG (MATCH & WIN)
        // ==========================================
        private void DrawMatchAndLobbyTab()
        {
            var taskMgr = TaskManager.Instance ?? FindFirstObjectByType<TaskManager>();
            var net = NetWorkManager.Instance ?? FindFirstObjectByType<NetWorkManager>();
            var runner = net != null ? net.runner : null;

            GUILayout.Label("<b><size=14><color=#00FFA3>--- ĐIỀU KHIỂN KẾT THÚC TRẬN ĐẤU ---</color></size></b>");

            GUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(0.3f, 1f, 0.5f);
            if (GUILayout.Button("🏆 SURVIVOR / DCA THẮNG NGAY (Trigger Win)", GUILayout.Height(38)))
            {
                if (taskMgr != null)
                {
                    taskMgr.TriggerGameWin();
                    Debug.Log("<color=#00FFA3>[CheatTool] Kích hoạt Survivor/DCA Thắng Trận!</color>");
                }
            }

            GUI.backgroundColor = new Color(1f, 0.45f, 0.45f);
            if (GUILayout.Button("💀 INFECTED THẮNG NGAY (Trigger Loss)", GUILayout.Height(38)))
            {
                if (taskMgr != null)
                {
                    taskMgr.TriggerInfectedWin("Cheat Tool Test");
                    Debug.Log("<color=#FF5555>[CheatTool] Kích hoạt Infected Thắng Trận!</color>");
                }
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUI.backgroundColor = new Color(0f, 0.95f, 1f);
            if (GUILayout.Button("XEM THỬ GIAO DIỆN THẮNG TRẬN (SURVIVOR VICTORY UI)", GUILayout.Height(32)))
            {
                var ui = Outbreak.UI.SurvivorVictoryUI.EnsureInstance();
                if (ui != null)
                {
                    ui.ShowVictory(taskMgr != null && taskMgr.SelectedHelipadIndex >= 0 ? taskMgr.SelectedHelipadIndex : 0, taskMgr != null && taskMgr.ElapsedTime > 0 ? taskMgr.ElapsedTime : 485f);
                }
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Space(10);
            GUILayout.Label("<b>Điều Chỉnh Đồng Hồ Trận Đấu:</b>");
            if (taskMgr != null)
            {
                GUILayout.Label($"Thời gian còn lại: <b><size=16><color=#FFDD44>{FormatTimer(taskMgr.MatchTimer)}</color></size></b> ({taskMgr.MatchTimer:F0}s)");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("➕ Cộng +60s Thời Gian", GUILayout.Height(30)))
                {
                    taskMgr.MatchTimer += 60f;
                }
                if (GUILayout.Button("➖ Trừ -60s Thời Gian", GUILayout.Height(30)))
                {
                    taskMgr.MatchTimer = Mathf.Max(5f, taskMgr.MatchTimer - 60f);
                }
                if (GUILayout.Button("⏱️ Đặt Còn 30 Giây (Gấp Rút)", GUILayout.Height(30)))
                {
                    taskMgr.MatchTimer = 30f;
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(14);
            GUILayout.Label("<b><size=14><color=#00FFA3>--- ĐIỀU KHIỂN PHÒNG & SẢNH CHỜ (LOBBY) ---</color></size></b>");

            GUI.backgroundColor = new Color(1f, 0.6f, 0.6f);
            if (GUILayout.Button("🏠 VỀ LOBBY NGAY (Host Return All To Lobby)", GUILayout.Height(34)))
            {
                if (net != null)
                {
                    if (runner != null && runner.IsServer)
                    {
                        net.ReturnAllToLobby();
                    }
                    else
                    {
                        Debug.LogWarning("[CheatTool] Chỉ Host/Server mới có quyền đưa toàn bộ phòng về Lobby!");
                    }
                }
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("⚡ Tự Động Bật/Tắt Sẵn Sàng (Toggle Ready)", GUILayout.Height(30)))
            {
                var pc = FindLocalPlayer();
                if (pc != null)
                {
                    bool nextReady = !pc.IsLobbyReady;
                    pc.RPC_SetLobbyReady(nextReady);
                    Debug.Log($"[CheatTool] Đã set IsLobbyReady = {nextReady}");
                }
            }

            if (GUILayout.Button("🚀 Host: Ép Bắt Đầu Trận (Force Start)", GUILayout.Height(30)))
            {
                var matchStart = FindFirstObjectByType<LobbyMatchStartModule>();
                if (matchStart != null)
                {
                    matchStart.StartGameAsHost();
                }
            }
            GUILayout.EndHorizontal();
        }

        // ==========================================
        // HELPERS
        // ==========================================

        private BioAutoDoorController FindPasswordDoor()
        {
            var doors = FindObjectsByType<BioAutoDoorController>(FindObjectsSortMode.None);
            foreach (var d in doors)
            {
                if (d != null && (d.IsPasswordProtected || d.name.ToUpper().Contains("SECRET") || d.DoorDisplayName.ToUpper().Contains("SECRET") || d.PasswordCode >= 0))
                {
                    return d;
                }
            }
            return null;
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

            if (pcs.Any(pc => pc != null && pc.Object != null && pc.Object.IsValid))
                return null;

            var net = NetWorkManager.Instance ?? FindFirstObjectByType<NetWorkManager>();
            if (net != null && net.runner != null && net.runner.IsRunning)
                return null;

            return pcs.FirstOrDefault(pc => pc != null);
        }

        private string GetActTitle(MatchAct act)
        {
            switch (act)
            {
                case MatchAct.Act1_Power: return "Hồi 1: Khôi Phục Hệ Thống Điện Trạm";
                case MatchAct.Act2_Labs: return "Hồi 2: Thí Nghiệm & Kho Mật";
                case MatchAct.Act3_Vaccine: return "Hồi 3: Điều Chế Kháng Thể Vaccine";
                case MatchAct.Evacuation: return "Hồi 4: Sơ Tán Bằng Trực Thăng";
                case MatchAct.End: return "Kết Thúc Trận Đấu";
                case MatchAct.Lobby: return "Sảnh Chờ (Lobby)";
                default: return act.ToString();
            }
        }

        private string GetActShortName(MatchAct act)
        {
            switch (act)
            {
                case MatchAct.Act1_Power: return "Hồi 1 (Điện)";
                case MatchAct.Act2_Labs: return "Hồi 2 (Kho Mật)";
                case MatchAct.Act3_Vaccine: return "Hồi 3 (Vaccine)";
                case MatchAct.Evacuation: return "Hồi 4 (Sơ Tán)";
                case MatchAct.End: return "Kết Thúc";
                case MatchAct.Lobby: return "Lobby";
                default: return act.ToString();
            }
        }

        private void JumpToEvacAndOpenQuiz(TaskManager taskMgr)
        {
            if (taskMgr == null) return;

            SetActForDebug(taskMgr, MatchAct.Evacuation);
            if (taskMgr.SelectedHelipadIndex < 0)
                taskMgr.SetSelectedHelipad(0);

            taskMgr.CurrentEvacState = EvacSubState.DefendingZone;

            var pc = FindLocalPlayer();
            if (pc != null)
            {
                var quizUi = QuizUIController.EnsureInstance();
                if (quizUi != null)
                {
                    _isOpen = false;
                    IsOpen = false;
                    quizUi.OpenQuizFromTablet(pc);
                }
            }
        }

        private string FormatTimer(float seconds)
        {
            int m = Mathf.FloorToInt(Mathf.Max(0f, seconds) / 60f);
            int s = Mathf.FloorToInt(Mathf.Max(0f, seconds) % 60f);
            return $"{m:00}:{s:00}";
        }
    }
}
