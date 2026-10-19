#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Outbreak.Game;
using Outbreak.Minimap;
using Outbreak.Minimap.Editor;

namespace Outbreak.Editor
{
    /// <summary>
    /// Công cụ kiểm tra và chuẩn hóa liên kết giữa Hệ Thống Nhiệm Vụ (TaskManager)
    /// và Bản Đồ Thu Nhỏ (Minimap / RoomZone / Slots).
    /// Menu: "Tools/Minimap/Validate Task Rooms" và "Outbreak/Minimap/Validate Task Rooms"
    /// </summary>
    public class MinimapTaskValidatorEditor : EditorWindow
    {
        [MenuItem("Tools/Minimap/Validate Task Rooms", false, 20)]
        [MenuItem("Outbreak/Minimap/Validate Task Rooms", false, 20)]
        public static void OpenWindow()
        {
            var window = GetWindow<MinimapTaskValidatorEditor>("Validate Task Rooms");
            window.minSize = new Vector2(550, 480);
            window.Show();
            window.RunValidation();
        }

        private Vector2 _scrollPos;

        // Kết quả kiểm tra
        private List<GameTaskObject> _tasksMissingRoom = new List<GameTaskObject>();
        private List<(GameTaskObject task, string roomId)> _tasksWithInvalidRoom = new List<(GameTaskObject, string)>();
        private List<string> _slotsMissingRoomZones = new List<string>();
        private List<GameTaskObject> _validTasks = new List<GameTaskObject>();

        private int _totalTasksCount = 0;
        private int _totalSlotsCount = 0;
        private int _totalZonesCount = 0;
        private bool _hasValidated = false;

        public void RunValidation()
        {
            TaskDatabaseSO.InvalidateCache();
            _tasksMissingRoom.Clear();
            _tasksWithInvalidRoom.Clear();
            _slotsMissingRoomZones.Clear();
            _validTasks.Clear();

            // 1. Quét tất cả GameTaskObject trong Scene
            var allTasks = FindObjectsByType<GameTaskObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            _totalTasksCount = allTasks.Length;

            // 2. Quét tất cả Slot phòng trên Minimap
            var allSlots = FindObjectsByType<MinimapRoomSlot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            _totalSlotsCount = allSlots.Length;
            var slotRoomIds = new HashSet<string>(allSlots.Where(s => s != null && !string.IsNullOrEmpty(s.RoomId)).Select(s => s.RoomId));

            // 3. Quét tất cả RoomZone trong Scene
            var allZones = FindObjectsByType<RoomZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            _totalZonesCount = allZones.Length;
            var zoneRoomIds = new HashSet<string>(allZones.Where(z => z != null && !string.IsNullOrEmpty(z.RoomId)).Select(z => z.RoomId));

            // 4. Kiểm tra từng Task
            foreach (var t in allTasks)
            {
                if (t == null) continue;

                string resolvedRoom = t.TargetRoomId;
                if (string.IsNullOrEmpty(resolvedRoom))
                {
                    resolvedRoom = TaskDatabaseSO.Instance?.GetRoomIdForTask(t.TaskIdInt, t.displayName);
                }
                if (string.IsNullOrEmpty(resolvedRoom) && MinimapController.Instance != null)
                {
                    resolvedRoom = MinimapController.Instance.ResolveRoomIdForTask(t);
                }

                if (string.IsNullOrEmpty(resolvedRoom))
                {
                    _tasksMissingRoom.Add(t);
                }
                else if (!slotRoomIds.Contains(resolvedRoom))
                {
                    _tasksWithInvalidRoom.Add((t, resolvedRoom));
                }
                else
                {
                    _validTasks.Add(t);
                }
            }

            // 5. Kiểm tra Slot nào thiếu RoomZone
            foreach (var slotId in slotRoomIds)
            {
                if (!zoneRoomIds.Contains(slotId))
                {
                    _slotsMissingRoomZones.Add(slotId);
                }
            }

            _hasValidated = true;
            Repaint();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(6);
            GUILayout.Label("🛠️ KIỂM TRA ĐỒNG BỘ NHIỆM VỤ & MINIMAP", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Kiểm tra tính toàn vẹn giữa TaskManager, GameTaskObject, RoomZone và Minimap Room Slots.", MessageType.Info);

            EditorGUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("🔄 Quét Lại Scene Hiện Tại", GUILayout.Height(30)))
            {
                RunValidation();
            }

            GUI.backgroundColor = new Color(0.2f, 0.9f, 0.4f);
            if (GUILayout.Button("⚡ Tự Động Gán & Chuẩn Hóa Phòng", GUILayout.Height(30)))
            {
                AutoFixAllTasks();
            }
            GUI.backgroundColor = Color.white;

            if (GUILayout.Button("📁 Tạo/Cập Nhật TaskDatabaseSO", GUILayout.Height(30)))
            {
                CreateOrUpdateTaskDatabase();
            }
            EditorGUILayout.EndHorizontal();

            if (!_hasValidated)
            {
                EditorGUILayout.HelpBox("Bấm 'Quét Lại Scene Hiện Tại' để bắt đầu kiểm tra.", MessageType.None);
                return;
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField($"📊 Thống kê: {_totalTasksCount} Nhiệm Vụ | {_totalSlotsCount} Slot UI | {_totalZonesCount} Vùng RoomZone", EditorStyles.miniBoldLabel);

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

            // 1. Task thiếu Room ID
            if (_tasksMissingRoom.Count > 0)
            {
                EditorGUILayout.Space(6);
                GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                GUI.backgroundColor = Color.white;
                GUILayout.Label($"❌ {_tasksMissingRoom.Count} Nhiệm vụ chưa được gán phòng (Target Room ID):", EditorStyles.boldLabel);
                foreach (var t in _tasksMissingRoom)
                {
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.ObjectField(t.gameObject, typeof(GameObject), true, GUILayout.Width(200));
                    EditorGUILayout.LabelField(t.displayName, GUILayout.Width(180));
                    if (GUILayout.Button("Chọn Object", GUILayout.Width(90)))
                    {
                        Selection.activeGameObject = t.gameObject;
                    }
                    EditorGUILayout.EndHorizontal();
                }
                EditorGUILayout.EndVertical();
            }

            // 2. Task có Room ID nhưng không có Slot trên UI
            if (_tasksWithInvalidRoom.Count > 0)
            {
                EditorGUILayout.Space(6);
                GUI.backgroundColor = new Color(1f, 0.6f, 0.2f);
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                GUI.backgroundColor = Color.white;
                GUILayout.Label($"⚠️ {_tasksWithInvalidRoom.Count} Nhiệm vụ có RoomId nhưng không khớp Slot UI trên Minimap:", EditorStyles.boldLabel);
                foreach (var item in _tasksWithInvalidRoom)
                {
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.ObjectField(item.task.gameObject, typeof(GameObject), true, GUILayout.Width(180));
                    EditorGUILayout.LabelField($"{item.task.displayName} -> <color=red>{item.roomId}</color>", new GUIStyle(EditorStyles.label) { richText = true }, GUILayout.Width(220));
                    if (GUILayout.Button("Chọn Object", GUILayout.Width(90)))
                    {
                        Selection.activeGameObject = item.task.gameObject;
                    }
                    EditorGUILayout.EndHorizontal();
                }
                EditorGUILayout.EndVertical();
            }

            // 3. Slot UI thiếu RoomZone trong 3D Scene
            if (_slotsMissingRoomZones.Count > 0)
            {
                EditorGUILayout.Space(6);
                GUI.backgroundColor = new Color(1f, 0.8f, 0.2f);
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                GUI.backgroundColor = Color.white;
                GUILayout.Label($"⚠️ {_slotsMissingRoomZones.Count} Slot phòng trên Minimap chưa có RoomZone Collider tương ứng trong Scene:", EditorStyles.boldLabel);
                foreach (var s in _slotsMissingRoomZones)
                {
                    EditorGUILayout.LabelField($"• Slot: {s} (Cần tạo RoomZone)");
                }
                if (GUILayout.Button("Tự Động Tạo Vùng RoomZone Còn Thiếu"))
                {
                    MinimapSetupEditor.SetupMinimapInCurrentScene();
                    RunValidation();
                }
                EditorGUILayout.EndVertical();
            }

            // 4. Danh sách nhiệm vụ hợp lệ
            if (_validTasks.Count > 0)
            {
                EditorGUILayout.Space(6);
                GUI.backgroundColor = new Color(0.3f, 0.8f, 0.5f);
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                GUI.backgroundColor = Color.white;
                GUILayout.Label($"✓ {_validTasks.Count} Nhiệm vụ đã liên kết phòng hợp lệ:", EditorStyles.boldLabel);
                foreach (var t in _validTasks)
                {
                    string room = !string.IsNullOrEmpty(t.TargetRoomId) ? t.TargetRoomId : TaskDatabaseSO.Instance?.GetRoomIdForTask(t.TaskIdInt, t.displayName);
                    EditorGUILayout.LabelField($"✓ [{room}] {t.displayName} (Act: {t.assignedAct})");
                }
                EditorGUILayout.EndVertical();
            }

            if (_tasksMissingRoom.Count == 0 && _tasksWithInvalidRoom.Count == 0 && _slotsMissingRoomZones.Count == 0)
            {
                EditorGUILayout.Space(12);
                EditorGUILayout.HelpBox("🎉 TUYỆT VỜI! Tất cả nhiệm vụ và hệ thống Minimap đều đã đồng bộ hoàn hảo 100%.", MessageType.Info);
            }

            EditorGUILayout.EndScrollView();
        }

        public static void AutoFixAllTasks()
        {
            TaskDatabaseSO.InvalidateCache();
            var db = TaskDatabaseSO.Instance;
            var allTasks = FindObjectsByType<GameTaskObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int fixedCount = 0;

            foreach (var task in allTasks)
            {
                if (task == null) continue;

                bool changed = false;
                string lowerName = (task.displayName + " " + task.gameObject.name).ToLower();

                // 1. Hạ tầng phòng (E-Boxes, cầu dao...): Luôn luôn active trong mọi Hồi
                if (lowerName.Contains("nối dây") || lowerName.Contains("e-box") || lowerName.Contains("ebox") || task.category == TaskCategory.RoomInfrastructure)
                {
                    if (task.category != TaskCategory.RoomInfrastructure)
                    {
                        task.category = TaskCategory.RoomInfrastructure;
                        changed = true;
                    }
                    if (task.assignedAct != MatchAct.All)
                    {
                        task.assignedAct = MatchAct.All;
                        changed = true;
                    }
                    if (string.IsNullOrEmpty(task.TargetRoomId) && MinimapController.Instance != null)
                    {
                        string r = MinimapController.Instance.GetRoomIdFromPosition(task.transform.position);
                        if (!string.IsNullOrEmpty(r))
                        {
                            task.TargetRoomId = r;
                            changed = true;
                        }
                    }
                }
                else
                {
                    // 2. Tra cứu nguồn chuẩn từ TaskDatabaseSO
                    TaskDefinitionEntry entry = null;
                    if (task.TaskIdInt > 0 && db != null)
                    {
                        entry = db.GetTask(task.TaskIdInt);
                    }
                    if (entry == null && db != null)
                    {
                        entry = db.FindTaskByName(task.displayName) ?? db.FindTaskByName(task.gameObject.name);
                    }

                    if (entry != null)
                    {
                        if (task.TaskIdInt <= 0)
                        {
                            task.TaskIdInt = entry.taskId;
                            changed = true;
                        }
                        if (string.IsNullOrEmpty(task.TargetRoomId) || task.TargetRoomId != entry.roomId)
                        {
                            task.TargetRoomId = entry.roomId;
                            changed = true;
                        }
                        if (task.assignedAct != entry.assignedAct)
                        {
                            task.assignedAct = entry.assignedAct;
                            changed = true;
                        }
                        if (task.category != entry.category)
                        {
                            task.category = entry.category;
                            changed = true;
                        }
                        if (task.isMandatory != entry.isMandatory)
                        {
                            task.isMandatory = entry.isMandatory;
                            changed = true;
                        }
                        if (entry.prerequisiteTaskIds != null && entry.prerequisiteTaskIds.Count > 0)
                        {
                            task.PrerequisiteTaskIds = entry.prerequisiteTaskIds.ToArray();
                            changed = true;
                        }
                    }
                }

                if (changed)
                {
                    EditorUtility.SetDirty(task);
                    fixedCount++;
                }
            }

            if (fixedCount > 0)
            {
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                Debug.Log($"<color=#00FFA3>[MinimapValidator] Đã tự động chuẩn hóa và gán phòng cho {fixedCount} GameTaskObject(s)!</color>");
            }
        }

        public static void CreateOrUpdateTaskDatabase()
        {
            const string taskOsPath = "Assets/TaskOs/TaskDatabase.asset";
            const string resourcesPath = "Assets/Resources/TaskDatabase.asset";

            // Nếu người dùng đã có file trong TaskOs, đồng bộ sang Resources
            TaskDatabaseSO taskOsDb = AssetDatabase.LoadAssetAtPath<TaskDatabaseSO>(taskOsPath);
            if (taskOsDb != null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                {
                    AssetDatabase.CreateFolder("Assets", "Resources");
                }
                AssetDatabase.CopyAsset(taskOsPath, resourcesPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                TaskDatabaseSO.InvalidateCache();
                Debug.Log($"<color=#00FFA3>[MinimapValidator] Đã đồng bộ thành công từ {taskOsPath} sang {resourcesPath}!</color>");
                return;
            }

            TaskDatabaseSO db = AssetDatabase.LoadAssetAtPath<TaskDatabaseSO>(resourcesPath);
            if (db == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                {
                    AssetDatabase.CreateFolder("Assets", "Resources");
                }
                db = ScriptableObject.CreateInstance<TaskDatabaseSO>();
                AssetDatabase.CreateAsset(db, resourcesPath);
            }

            var defaultList = new List<TaskDefinitionEntry>
            {
                new TaskDefinitionEntry
                {
                    taskId = 101,
                    taskKey = "TASK_GEN_MAIN",
                    displayName = "Máy cấp điện",
                    roomId = "GEN_AUX",
                    assignedAct = MatchAct.Act1_Power,
                    category = TaskCategory.MainObjective,
                    isMandatory = true,
                    sortOrder = 1,
                    description = "Khởi động máy phát điện chính tại phòng GEN_AUX."
                },
                new TaskDefinitionEntry
                {
                    taskId = 102,
                    taskKey = "TASK_TRANSFORMER_1",
                    displayName = "Máy biến áp",
                    roomId = "GEN_MAIN",
                    assignedAct = MatchAct.Act1_Power,
                    category = TaskCategory.MainObjective,
                    isMandatory = true,
                    sortOrder = 2,
                    description = "Khắc phục và kích hoạt máy biến áp 1 tại GEN_MAIN."
                },
                new TaskDefinitionEntry
                {
                    taskId = 103,
                    taskKey = "TASK_TRANSFORMER_2",
                    displayName = "Máy biến áp 2",
                    roomId = "SECRET_LAB",
                    assignedAct = MatchAct.Act1_Power,
                    category = TaskCategory.MainObjective,
                    isMandatory = true,
                    sortOrder = 3,
                    description = "Khởi động máy biến áp phụ tại SECRET_LAB."
                },
                new TaskDefinitionEntry
                {
                    taskId = 201,
                    taskKey = "TASK_DOC_1",
                    displayName = "Tài liệu số 1",
                    roomId = "HUB",
                    assignedAct = MatchAct.Act2_Labs,
                    category = TaskCategory.MainObjective,
                    isMandatory = true,
                    sortOrder = 4,
                    description = "Thu thập trang công thức tài liệu 1 tại phòng HUB."
                },
                new TaskDefinitionEntry
                {
                    taskId = 202,
                    taskKey = "TASK_DOC_2",
                    displayName = "Tài liệu số 2",
                    roomId = "MAIN_RESEARCH",
                    assignedAct = MatchAct.Act2_Labs,
                    category = TaskCategory.MainObjective,
                    isMandatory = true,
                    sortOrder = 5,
                    description = "Thu thập trang công thức tài liệu 2 tại phòng Nghiên Cứu Chính."
                },
                new TaskDefinitionEntry
                {
                    taskId = 203,
                    taskKey = "TASK_DOC_3",
                    displayName = "Tài liệu số 3",
                    roomId = "TECHNOLOGY",
                    assignedAct = MatchAct.Act2_Labs,
                    category = TaskCategory.MainObjective,
                    isMandatory = true,
                    sortOrder = 6,
                    description = "Thu thập trang công thức tài liệu 3 tại Phòng Kỹ Thuật (TECHNOLOGY)."
                },
                new TaskDefinitionEntry
                {
                    taskId = 204,
                    taskKey = "TASK_OPEN_PASS",
                    displayName = "Nhập mã mở kho kỹ thuật",
                    roomId = "TECHNOLOGY",
                    assignedAct = MatchAct.Act2_Labs,
                    category = TaskCategory.MainObjective,
                    isMandatory = true,
                    sortOrder = 7,
                    prerequisiteTaskIds = new List<int> { 101, 102, 103 },
                    description = "Tương tác với bảng mã số (Keypad) tại phòng Kỹ Thuật, giải đúng 3 lượt phép tính để mở khóa cửa kho."
                },
                new TaskDefinitionEntry
                {
                    taskId = 301,
                    taskKey = "TASK_VACCINE_SYNTHESIS",
                    displayName = "Pha Chế Ống Vaccine Gốc",
                    roomId = "MAIN_RESEARCH",
                    assignedAct = MatchAct.Act3_Vaccine,
                    category = TaskCategory.MainObjective,
                    isMandatory = true,
                    sortOrder = 8,
                    prerequisiteTaskIds = new List<int> { 201, 202, 203 },
                    description = "Điều chế vaccine tại trạm Chemical sau khi đã thu thập đủ 3 mảnh tài liệu công thức."
                }
            };

            db.SetTasks(defaultList);
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            TaskDatabaseSO.InvalidateCache();

            Debug.Log($"<color=#00FFA3>[MinimapValidator] Đã tạo/cập nhật thành công {resourcesPath} với {defaultList.Count} nhiệm vụ chuẩn!</color>");
        }
    }
}
#endif
