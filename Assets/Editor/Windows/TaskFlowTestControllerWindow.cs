using UnityEditor;
using UnityEngine;
using Outbreak.Game;
using Outbreak.Interaction;
using Outbreak.PasswordDoor;
using Outbreak.Interaction.GeneratorPuzzle;
using Outbreak.CircuitMinigame;
using OUTBREAK.DCA;

namespace Outbreak.EditorTools
{
    /// <summary>
    /// Bảng điều khiển kiểm thử nhanh cho Tester / Developer (PlayMode Debug Tool).
    /// Giúp test trực tiếp cây nguồn điện: Gốc (Máy phát) -> Thân (2 Máy biến áp) -> Cành (E-Box) -> Quả (Keypad & Cửa).
    /// Hỗ trợ Testcase kiểm tra Cooldown 60s phá hoại của Infected.
    /// Menu: Outbreak > QA & Debug > Task Flow QA Controller
    /// </summary>
    public class TaskFlowTestControllerWindow : EditorWindow
    {
        private Vector2 _scrollPos;

        [MenuItem("Outbreak/QA & Debug/Task Flow QA Controller")]
        public static void OpenWindow()
        {
            var win = GetWindow<TaskFlowTestControllerWindow>("QA Task Flow Tester");
            win.minSize = new Vector2(460, 720);
            win.Show();
        }

        private void OnGUI()
        {
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Vui lòng nhấn PLAY (PlayMode) để sử dụng bảng kiểm thử runtime này!", MessageType.Info);
                return;
            }

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

            EditorGUILayout.LabelField("⚡ BẢNG ĐIỀU KHIỂN KIỂM THỬ RUNTIME & COOLDOWN 60S", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Cây nguồn điện: Gốc (Máy cấp điện) -> Thân (2 Máy biến áp) -> Cành (E-Box phòng) -> Quả (Keypad & Cửa)", MessageType.None);

            EditorGUILayout.Space(8);

            // ── 0. BẢNG TỔNG HỢP KIỂM THỬ COOLDOWN 60S INFECTED SABOTAGE ─────────
            DrawInfectedCooldownSummarySection();

            EditorGUILayout.Space(8);

            // ── 1. GỐC: MÁY CẤP ĐIỆN CHÍNH ──────────────────────────────────────────
            DrawGeneratorSection();

            EditorGUILayout.Space(8);

            // ── 2. THÂN: 2 MÁY BIẾN ÁP (TRANSFORMERS) ───────────────────────────────
            DrawTransformersSection();

            EditorGUILayout.Space(8);

            // ── 3. CÀNH & QUẢ: CÁC PHÒNG & E-BOX ────────────────────────────────────
            DrawRoomsSection();

            EditorGUILayout.Space(8);

            // ── 4. CAMERA QUAN SÁT & CHẤT NHỜN ──────────────────────────────────────
            DrawCameraSlimeSection();

            EditorGUILayout.Space(8);

            // ── 5. BẢNG MẬT MÃ CỬA KEYPAD ───────────────────────────────────────────
            DrawKeypadSection();

            EditorGUILayout.Space(8);

            // ── 6. CHUYỂN HỒI NHIỆM VỤ (MATCH ACT) ──────────────────────────────────
            DrawActSection();

            EditorGUILayout.EndScrollView();
        }

        private void DrawInfectedCooldownSummarySection()
        {
            EditorGUILayout.LabelField("🛡️ KIỂM TRA COOLDOWN 60S PHÁ HOẠI (INFECTED SABOTAGE)", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical("box");

            var gen = FindFirstObjectByType<FuelGeneratorInteractable>();
            var t1 = FindFirstObjectByType<GeneratorPuzzleInteractable>();
            var t2 = FindFirstObjectByType<SecondaryRegulatorCircuitInteractable>();
            var taskMgr = TaskManager.Instance;

            // 1. Máy phát chính
            float genCd = gen != null ? gen.SabotageCooldownRemaining : 0f;
            DrawCooldownRow("Máy phát than chính", genCd, gen != null && gen.IsRunning && !gen.IsBroken && genCd <= 0f);

            // 2. Biến áp 1
            float t1Cd = t1 != null ? t1.SabotageCooldownRemaining : 0f;
            DrawCooldownRow("Biến áp 1 (3 vòng)", t1Cd, t1 != null && t1.IsRepaired && !t1.IsBioLeaking && t1Cd <= 0f);

            // 3. Biến áp 2
            float t2Cd = t2 != null ? t2.SabotageCooldownRemaining : 0f;
            DrawCooldownRow("Biến áp 2 (Mạch điện)", t2Cd, t2 != null && t2.IsRepaired && !t2.IsBioLeaking && t2Cd <= 0f);

            // 4. Camera slime
            float camCd = taskMgr != null ? taskMgr.CameraSlimeCooldownRemaining : 0f;
            DrawCooldownRow("Chất nhờn Camera", camCd, camCd <= 0f);

            EditorGUILayout.EndVertical();
        }

        private void DrawCooldownRow(string label, float remainingSeconds, bool canBeSabotaged)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"• {label}:", GUILayout.Width(170));
            if (remainingSeconds > 0f)
            {
                EditorGUILayout.LabelField($"⏳ <color=yellow>ĐANG BẢO HỘ ({Mathf.CeilToInt(remainingSeconds)}s)</color>", new GUIStyle(EditorStyles.label) { richText = true });
            }
            else if (canBeSabotaged)
            {
                EditorGUILayout.LabelField($"⚠️ <color=#FF5555>CÓ THỂ PHÁ HOẠI (Sẵn sàng)</color>", new GUIStyle(EditorStyles.label) { richText = true });
            }
            else
            {
                EditorGUILayout.LabelField($"<color=gray>Chưa sẵn sàng phá (Chưa chạy/Đang hỏng)</color>", new GUIStyle(EditorStyles.label) { richText = true });
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawGeneratorSection()
        {
            EditorGUILayout.LabelField("1. GỐC CÂY: MÁY CẤP ĐIỆN CHÍNH (Fuel Generator)", EditorStyles.boldLabel);
            var grid = PowerGridManager.Instance;
            var gen = grid != null ? grid.MainGenerator : FindFirstObjectByType<FuelGeneratorInteractable>();

            if (gen == null)
            {
                EditorGUILayout.HelpBox("Không tìm thấy FuelGeneratorInteractable trong Scene!", MessageType.Warning);
                return;
            }

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField($"Trạng thái máy: {(gen.IsRunning ? "<color=green>ĐANG CHẠY</color>" : "<color=red>DỪNG</color>")} | Hỏng: {(gen.IsBroken ? "<color=red>BỊ HỎNG (120s)</color>" : "<color=green>BÌNH THƯỜNG</color>")}", new GUIStyle(EditorStyles.label) { richText = true });
            float cd = gen.SabotageCooldownRemaining;
            EditorGUILayout.LabelField($"Cooldown bảo hộ phá: {(cd > 0f ? $"<color=yellow>ĐANG ĐẾM NGƯỢC ({Mathf.CeilToInt(cd)}s)</color>" : "<color=green>HẾT COOLDOWN</color>")}", new GUIStyle(EditorStyles.label) { richText = true });
            if (grid != null)
            {
                EditorGUILayout.LabelField($"Điện tổng (Main Power): {(grid.IsMainPowerOnline ? "<color=green>CÓ ĐIỆN</color>" : "<color=red>MẤT ĐIỆN</color>")}", new GUIStyle(EditorStyles.label) { richText = true });
            }

            EditorGUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
            if (GUILayout.Button("💣 INFECTED PHÁ MÁY (Sabotage)", GUILayout.Height(28)))
            {
                gen.TriggerSabotage();
                Debug.Log("<color=yellow>[QA Tester] Đã kích hoạt Infected phá máy cấp điện!</color>");
            }

            GUI.backgroundColor = new Color(0.4f, 1f, 0.4f);
            if (GUILayout.Button("🔧 SURVIVOR SỬA MÁY (Kích hoạt 60s CD)", GUILayout.Height(28)))
            {
                gen.TriggerRepair();
                Debug.Log("<color=green>[QA Tester] Đã kích hoạt Survivor sửa máy cấp điện thành công (bắt đầu 60s cooldown)!</color>");
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawTransformersSection()
        {
            EditorGUILayout.LabelField("2. THÂN CÂY: 2 MÁY BIẾN ÁP (Main Transformers)", EditorStyles.boldLabel);
            var grid = PowerGridManager.Instance;

            var t1 = FindFirstObjectByType<GeneratorPuzzleInteractable>();
            var t2 = FindFirstObjectByType<SecondaryRegulatorCircuitInteractable>();

            EditorGUILayout.BeginVertical("box");
            if (grid != null)
            {
                EditorGUILayout.LabelField($"Nguồn biến áp trạm: {(grid.IsMainTransformerOnline ? "<color=green>HOÀN THÀNH</color>" : "<color=red>CHƯA SỬA ĐỦ</color>")}", new GUIStyle(EditorStyles.label) { richText = true });
            }

            // Máy biến áp 1 (GeneratorPuzzle / Task 102)
            if (t1 != null)
            {
                EditorGUILayout.BeginVertical("box");
                float cd1 = t1.SabotageCooldownRemaining;
                string status1 = t1.IsBioLeaking ? "<color=red>RÒ RỈ SINH HỌC</color>" : (t1.IsRepaired ? "<color=green>ĐÃ SỬA HOÀN TẤT</color>" : "<color=yellow>CHƯA XONG</color>");
                EditorGUILayout.LabelField($"Biến áp 1: {status1} | Cooldown: {(cd1 > 0f ? $"<color=yellow>{Mathf.CeilToInt(cd1)}s</color>" : "<color=green>0s</color>")}", new GUIStyle(EditorStyles.label) { richText = true });

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button(t1.IsRepaired ? "Đánh dấu Chưa Xong" : "✅ Sửa Xong (Bắt đầu 60s CD)", GUILayout.Height(24)))
                {
                    t1.SetRepaired(!t1.IsRepaired);
                }
                if (GUILayout.Button("☣️ Infected Phá [Q] (Bio Leak)", GUILayout.Height(24)))
                {
                    t1.SabotageBioLeak(null);
                }
                if (GUILayout.Button("🛠️ Vá rò rỉ (Reset 3 vòng)", GUILayout.Height(24)))
                {
                    t1.CompleteRepairBioLeak(null);
                }
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
            }

            // Máy biến áp 2 (CircuitMinigame / Task 103)
            if (t2 != null)
            {
                EditorGUILayout.BeginVertical("box");
                float cd2 = t2.SabotageCooldownRemaining;
                string status2 = t2.IsBioLeaking ? "<color=red>RÒ RỈ SINH HỌC</color>" : (t2.IsRepaired ? "<color=green>ĐÃ CÂN BẰNG 100%</color>" : "<color=yellow>CHƯA XONG</color>");
                EditorGUILayout.LabelField($"Biến áp 2: {status2} | Cooldown: {(cd2 > 0f ? $"<color=yellow>{Mathf.CeilToInt(cd2)}s</color>" : "<color=green>0s</color>")}", new GUIStyle(EditorStyles.label) { richText = true });

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button(t2.IsRepaired ? "Đánh dấu Chưa Xong" : "✅ Cân bằng 100% (Bắt đầu 60s CD)", GUILayout.Height(24)))
                {
                    t2.SetRepaired(!t2.IsRepaired);
                }
                if (GUILayout.Button("☣️ Infected Phá [Q] (Bio Leak)", GUILayout.Height(24)))
                {
                    t2.SabotageBioLeak(null);
                }
                if (GUILayout.Button("🛠️ Vá rò rỉ (Xáo 3 vòng)", GUILayout.Height(24)))
                {
                    t2.CompleteRepairBioLeak(null);
                }
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
            }

            if (t1 == null && t2 == null)
            {
                EditorGUILayout.HelpBox("Không tìm thấy biến áp nào trong Scene!", MessageType.Info);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawRoomsSection()
        {
            EditorGUILayout.LabelField("3. CÀNH & QUẢ: CÁC PHÒNG & E-BOX (RoomPowerZone)", EditorStyles.boldLabel);

            if (RoomPowerZone.AllRooms == null || RoomPowerZone.AllRooms.Count == 0)
            {
                EditorGUILayout.HelpBox("Chưa có RoomPowerZone nào được đăng ký trong Scene!", MessageType.Info);
                return;
            }

            var taskMgr = TaskManager.Instance;

            foreach (var room in RoomPowerZone.AllRooms)
            {
                if (room == null) continue;

                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.LabelField($"Phòng: <b>{room.RoomDisplayName}</b> ({room.RoomID})", new GUIStyle(EditorStyles.label) { richText = true });
                EditorGUILayout.LabelField($"Điện phòng: {(room.IsRoomPowered ? "<color=green>CÓ ĐIỆN</color>" : "<color=red>MẤT ĐIỆN</color>")}", new GUIStyle(EditorStyles.label) { richText = true });

                EditorGUILayout.BeginHorizontal();
                if (room.EBox1 != null)
                {
                    string eb1State = room.EBox1.IsFixed ? "Sửa" : "Hỏng";
                    int idx1 = TaskManager.SortedTaskIndex(room.EBox1.GetComponent<GameTaskObject>());
                    float cd1 = (taskMgr != null && idx1 >= 0) ? Mathf.Max(0f, taskMgr.CutReadyAt(idx1) - Time.time) : 0f;
                    string cdText1 = cd1 > 0f ? $" ({Mathf.CeilToInt(cd1)}s)" : "";

                    if (GUILayout.Button($"E-Box 1: {eb1State}{cdText1}"))
                    {
                        room.EBox1.SetFixedState(!room.EBox1.IsFixed);
                    }
                }
                if (room.EBox2 != null)
                {
                    string eb2State = room.EBox2.IsFixed ? "Sửa" : "Hỏng";
                    int idx2 = TaskManager.SortedTaskIndex(room.EBox2.GetComponent<GameTaskObject>());
                    float cd2 = (taskMgr != null && idx2 >= 0) ? Mathf.Max(0f, taskMgr.CutReadyAt(idx2) - Time.time) : 0f;
                    string cdText2 = cd2 > 0f ? $" ({Mathf.CeilToInt(cd2)}s)" : "";

                    if (GUILayout.Button($"E-Box 2: {eb2State}{cdText2}"))
                    {
                        room.EBox2.SetFixedState(!room.EBox2.IsFixed);
                    }
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.EndVertical();
            }
        }

        private void DrawCameraSlimeSection()
        {
            EditorGUILayout.LabelField("4. CAMERA AN NINH & KỸ NĂNG CHẤT NHỜN (Camera Slime)", EditorStyles.boldLabel);
            var taskMgr = TaskManager.Instance;

            EditorGUILayout.BeginVertical("box");
            float camCd = taskMgr != null ? taskMgr.CameraSlimeCooldownRemaining : 0f;
            EditorGUILayout.LabelField($"Cooldown ném chất nhờn (60s): {(camCd > 0f ? $"<color=yellow>ĐANG HỒI ({Mathf.CeilToInt(camCd)}s)</color>" : "<color=green>SẴN SÀNG NÉM</color>")}", new GUIStyle(EditorStyles.label) { richText = true });
            EditorGUILayout.EndVertical();
        }

        private void DrawKeypadSection()
        {
            EditorGUILayout.LabelField("5. CỬA MẬT MÃ: TECH ROOM KEYPAD (DoorPasswordBoard)", EditorStyles.boldLabel);
            var board = FindFirstObjectByType<DoorPasswordBoard>();

            if (board == null)
            {
                EditorGUILayout.HelpBox("Không tìm thấy DoorPasswordBoard trong Scene!", MessageType.Info);
                return;
            }

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField($"Điện Keypad: {(board.IsPowered ? "<color=green>CÓ ĐIỆN</color>" : "<color=red>MẤT ĐIỆN</color>")} | Mở khóa: {(board.IsUnlocked ? "<color=green>ĐÃ MỞ</color>" : "<color=yellow>ĐANG KHÓA</color>")}", new GUIStyle(EditorStyles.label) { richText = true });

            EditorGUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(0.4f, 0.8f, 1f);
            if (GUILayout.Button("🔓 GIẢI MÃ THÀNH CÔNG (Unlock)", GUILayout.Height(28)))
            {
                board.UnlockDoor();
                Debug.Log("<color=green>[QA Tester] Đã kích hoạt mở khóa mật khẩu Keypad thành công!</color>");
            }

            GUI.backgroundColor = new Color(1f, 0.7f, 0.3f);
            if (GUILayout.Button("❌ NHẬP SAI 3 LẦN (Alarm)", GUILayout.Height(28)))
            {
                var door = board.TargetDoorController;
                if (door != null) door.PlayAlarmAudio();
                Debug.Log("<color=yellow>[QA Tester] Đã kích hoạt báo động còi hú 999m!</color>");
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawActSection()
        {
            EditorGUILayout.LabelField("6. GIAI ĐOẠN TRẬN ĐẤU (Match Act)", EditorStyles.boldLabel);
            var taskMgr = TaskManager.Instance;
            if (taskMgr == null) return;

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField($"Hồi hiện tại: <b>{taskMgr.CurrentAct}</b>", new GUIStyle(EditorStyles.label) { richText = true });

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Sang Hồi 1 (Act 1)"))
            {
                taskMgr.CurrentAct = MatchAct.Act1_Power;
            }
            if (GUILayout.Button("Sang Hồi 2 (Act 2)"))
            {
                taskMgr.CurrentAct = MatchAct.Act2_Labs;
            }
            if (GUILayout.Button("Sang Hồi 3 (Act 3)"))
            {
                taskMgr.CurrentAct = MatchAct.Act3_Vaccine;
            }
            if (GUILayout.Button("Sơ tán (Evac)"))
            {
                taskMgr.CurrentAct = MatchAct.Evacuation;
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void OnInspectorUpdate()
        {
            Repaint();
        }
    }
}
