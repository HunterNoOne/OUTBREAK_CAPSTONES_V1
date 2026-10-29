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
    /// Menu: OUTBREAK > Tester Tools > Bảng Kiểm Thử Chuỗi Nhiệm Vụ (Task Flow QA)
    /// </summary>
    public class TaskFlowTestControllerWindow : EditorWindow
    {
        private Vector2 _scrollPos;

        [MenuItem("Outbreak/QA & Debug/Task Flow QA Controller")]
        public static void OpenWindow()
        {
            var win = GetWindow<TaskFlowTestControllerWindow>("QA Task Flow Tester");
            win.minSize = new Vector2(440, 650);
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

            EditorGUILayout.LabelField("⚡ BẢNG ĐIỀU KHIỂN KIỂM THỬ RUNTIME", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Cây nguồn điện: Gốc (Máy cấp điện) -> Thân (2 Máy biến áp) -> Cành (E-Box phòng) -> Quả (Keypad & Cửa)", MessageType.None);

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

            // ── 4. BẢNG MẬT MÃ CỬA KEYPAD ───────────────────────────────────────────
            DrawKeypadSection();

            EditorGUILayout.Space(8);

            // ── 5. CHUYỂN HỒI NHIỆM VỤ (MATCH ACT) ──────────────────────────────────
            DrawActSection();

            EditorGUILayout.EndScrollView();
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
            if (GUILayout.Button("🔧 SURVIVOR SỬA MÁY (Repair)", GUILayout.Height(28)))
            {
                gen.TriggerRepair();
                Debug.Log("<color=green>[QA Tester] Đã kích hoạt Survivor sửa máy cấp điện thành công!</color>");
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
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"Biến áp 1: {(t1.IsRepaired ? "<color=green>ĐÃ SỬA</color>" : "<color=red>HỎNG</color>")}", new GUIStyle(EditorStyles.label) { richText = true });
                if (GUILayout.Button(t1.IsRepaired ? "Làm hỏng lại" : "Sửa xong", GUILayout.Width(110)))
                {
                    t1.SetRepaired(!t1.IsRepaired);
                }
                EditorGUILayout.EndHorizontal();
            }

            // Máy biến áp 2 (CircuitMinigame / Task 103)
            if (t2 != null)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"Biến áp 2: {(t2.IsRepaired ? "<color=green>ĐÃ SỬA</color>" : "<color=red>HỎNG</color>")}", new GUIStyle(EditorStyles.label) { richText = true });
                if (GUILayout.Button(t2.IsRepaired ? "Làm hỏng lại" : "Sửa xong", GUILayout.Width(110)))
                {
                    t2.SetRepaired(!t2.IsRepaired);
                }
                EditorGUILayout.EndHorizontal();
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
                    if (GUILayout.Button($"E-Box 1: {eb1State}"))
                    {
                        room.EBox1.SetFixedState(!room.EBox1.IsFixed);
                    }
                }
                if (room.EBox2 != null)
                {
                    string eb2State = room.EBox2.IsFixed ? "Sửa" : "Hỏng";
                    if (GUILayout.Button($"E-Box 2: {eb2State}"))
                    {
                        room.EBox2.SetFixedState(!room.EBox2.IsFixed);
                    }
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.EndVertical();
            }
        }

        private void DrawKeypadSection()
        {
            EditorGUILayout.LabelField("4. CỬA MẬT MÃ: TECH ROOM KEYPAD (DoorPasswordBoard)", EditorStyles.boldLabel);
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
            EditorGUILayout.LabelField("5. GIAI ĐOẠN TRẬN ĐẤU (Match Act)", EditorStyles.boldLabel);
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
