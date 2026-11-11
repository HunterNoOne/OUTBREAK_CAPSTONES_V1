using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Outbreak.Game;

namespace Outbreak.Editor
{
    [CustomEditor(typeof(GameTaskObject))]
    [CanEditMultipleObjects]
    public class GameTaskObjectEditor : UnityEditor.Editor
    {
        private static readonly string[] RoomIdOptions = new string[]
        {
            "(Tự Động Nhận Diện / Theo Database)",
            "HUB",
            "POI_BETA",
            "GEN_MAIN",
            "GEN_AUX",
            "ARMORY",
            "EQUIPMENT",
            "SECURITY",
            "STORAGE",
            "MAIN_RESEARCH",
            "SUPPLY",
            "BIOLOGY",
            "SECRET_LAB",
            "POI_ALPHA",
            "TECHNOLOGY",
            "MEDICAL",
            "QUARANTINE",
            "WORKSHOP",
            "CHEMICAL"
        };

        private static readonly string[] RoomDisplayNames = new string[]
        {
            "⚪ (Tự Động Nhận Diện / Theo Database)",
            "HUB - Phòng Trung Tâm",
            "POI_BETA - Khu Thử Nghiệm Beta",
            "GEN_MAIN - Máy Phát Điện Chính",
            "GEN_AUX - Máy Phát Điện Phụ",
            "ARMORY - Kho Vũ Khí",
            "EQUIPMENT - Phòng Thiết Bị",
            "SECURITY - Phòng An Ninh",
            "STORAGE - Kho Lưu Trữ",
            "MAIN_RESEARCH - Nghiên Cứu Chính",
            "SUPPLY - Kho Tiếp Tế",
            "BIOLOGY - Phòng Sinh Học",
            "SECRET_LAB - Phòng biến áp phụ",
            "POI_ALPHA - Khu Thử Nghiệm Alpha",
            "TECHNOLOGY - Phòng Kỹ Thuật",
            "MEDICAL - Phòng Y Tế",
            "QUARANTINE - Khu Cách Ly",
            "WORKSHOP - Xưởng Kỹ Thuật",
            "CHEMICAL - Phòng Hóa Chất"
        };

        private SerializedProperty _taskIdIntProp;
        private SerializedProperty _taskIdProp;
        private SerializedProperty _displayNameProp;
        private SerializedProperty _taskIconProp;
        private SerializedProperty _targetRoomIdProp;
        private SerializedProperty _isMandatoryProp;
        private SerializedProperty _categoryProp;
        private SerializedProperty _assignedActProp;
        private SerializedProperty _prerequisiteTaskIdsProp;

        private void OnEnable()
        {
            _taskIdIntProp = serializedObject.FindProperty("taskIdInt");
            _taskIdProp = serializedObject.FindProperty("taskId");
            _displayNameProp = serializedObject.FindProperty("displayName");
            _taskIconProp = serializedObject.FindProperty("taskIcon");
            _targetRoomIdProp = serializedObject.FindProperty("targetRoomId");
            _isMandatoryProp = serializedObject.FindProperty("isMandatory");
            _categoryProp = serializedObject.FindProperty("category");
            _assignedActProp = serializedObject.FindProperty("assignedAct");
            _prerequisiteTaskIdsProp = serializedObject.FindProperty("prerequisiteTaskIds");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            var task = (GameTaskObject)target;
            var category = (TaskCategory)_categoryProp.enumValueIndex;
            var act = (MatchAct)_assignedActProp.intValue;

            // ── HEADER BANNER ────────────────────────────────────────────────────────
            EditorGUILayout.Space(4);
            Color bannerColor = category == TaskCategory.RoomInfrastructure 
                ? new Color(0.4f, 0.5f, 0.6f) 
                : act switch
                {
                    MatchAct.Act1_Power => new Color(0.1f, 0.7f, 0.9f),
                    MatchAct.Act2_Labs => new Color(0.9f, 0.75f, 0.1f),
                    MatchAct.Act3_Vaccine => new Color(0.2f, 0.9f, 0.4f),
                    MatchAct.Evacuation => new Color(1f, 0.45f, 0.2f),
                    _ => new Color(0.7f, 0.7f, 0.7f)
                };

            GUI.backgroundColor = bannerColor;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUI.contentColor = Color.white;

            string headerText = category == TaskCategory.RoomInfrastructure
                ? "⚡ HẠ TẦNG PHÒNG (E-BOX / CẦU DAO - LUÔN ACTIVE)"
                : act switch
                {
                    MatchAct.Act1_Power => "⚡ HỒI 1: KHỞI ĐỘNG NGUỒN ĐIỆN & BIẾN ÁP",
                    MatchAct.Act2_Labs => "🧪 HỒI 2: PHÂN TÍCH MẪU & TÀI LIỆU KỸ THUẬT",
                    MatchAct.Act3_Vaccine => "💉 HỒI 3: ĐIỀU CHẾ VACCINE HOÀN CHỈNH",
                    MatchAct.Evacuation => "🚁 GIAI ĐOẠN SƠ TÁN: BÃI ĐÁP TRỰC THĂNG",
                    MatchAct.All => "🌐 HOẠT ĐỘNG TRONG MỌI HỒI",
                    _ => "⚪ TỰ ĐỘNG NHẬN DIỆN (CHƯA CHỈ ĐỊNH HỒI)"
                };

            EditorGUILayout.LabelField(headerText, EditorStyles.boldLabel);
            EditorGUILayout.EndVertical();
            GUI.backgroundColor = Color.white;

            EditorGUILayout.Space(6);

            // ── THIẾT LẬP NHANH (QUICK ACT SELECTOR) ───────────────────────────────────
            EditorGUILayout.LabelField("⚡ Chọn Nhanh Giai Đoạn Xuất Hiện:", EditorStyles.miniBoldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Hồi 1", GUILayout.Height(24)))
            {
                _categoryProp.enumValueIndex = (int)TaskCategory.MainObjective;
                _assignedActProp.intValue = (int)MatchAct.Act1_Power;
            }
            if (GUILayout.Button("Hồi 2", GUILayout.Height(24)))
            {
                _categoryProp.enumValueIndex = (int)TaskCategory.MainObjective;
                _assignedActProp.intValue = (int)MatchAct.Act2_Labs;
            }
            if (GUILayout.Button("Hồi 3", GUILayout.Height(24)))
            {
                _categoryProp.enumValueIndex = (int)TaskCategory.MainObjective;
                _assignedActProp.intValue = (int)MatchAct.Act3_Vaccine;
            }
            if (GUILayout.Button("Sơ Tán", GUILayout.Height(24)))
            {
                _categoryProp.enumValueIndex = (int)TaskCategory.MainObjective;
                _assignedActProp.intValue = (int)MatchAct.Evacuation;
            }
            if (GUILayout.Button("Hạ Tầng E-Box", GUILayout.Height(24)))
            {
                _categoryProp.enumValueIndex = (int)TaskCategory.RoomInfrastructure;
                _assignedActProp.intValue = (int)MatchAct.All;
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(8);

            // ── PROPERTIES ────────────────────────────────────────────────────────────
            EditorGUILayout.LabelField("📋 Cấu Hình Nhiệm Vụ", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_displayNameProp, new GUIContent("Tên Hiển Thị (UI)"));
            EditorGUILayout.PropertyField(_taskIconProp, new GUIContent("Icon Nhiệm Vụ"));
            EditorGUILayout.PropertyField(_isMandatoryProp, new GUIContent("Bắt Buộc Qua Hồi?", "Tick chọn nếu nhiệm vụ này là điều kiện bắt buộc để chuyển sang Hồi tiếp theo"));

            EditorGUILayout.Space(4);
            EditorGUILayout.PropertyField(_categoryProp, new GUIContent("Phân Loại"));
            if (_categoryProp.enumValueIndex != (int)TaskCategory.RoomInfrastructure)
            {
                EditorGUILayout.PropertyField(_assignedActProp, new GUIContent("Xuất Hiện Ở Hồi"));
            }

            EditorGUILayout.Space(4);

            // ── ROOM SELECTION POPUP ──────────────────────────────────────────────────
            EditorGUILayout.LabelField("🗺️ Liên Kết Phòng Trên Minimap", EditorStyles.boldLabel);
            string currentRoomId = _targetRoomIdProp.stringValue;
            int selectedIndex = 0;
            if (!string.IsNullOrEmpty(currentRoomId))
            {
                for (int i = 1; i < RoomIdOptions.Length; i++)
                {
                    if (string.Equals(RoomIdOptions[i], currentRoomId, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedIndex = i;
                        break;
                    }
                }
            }

            int newIndex = EditorGUILayout.Popup("Phòng Chứa Task", selectedIndex, RoomDisplayNames);
            if (newIndex != selectedIndex)
            {
                _targetRoomIdProp.stringValue = newIndex == 0 ? "" : RoomIdOptions[newIndex];
            }

            if (string.IsNullOrEmpty(_targetRoomIdProp.stringValue))
            {
                string dbRoom = TaskDatabaseSO.Instance?.GetRoomIdForTask(_taskIdIntProp.intValue, _displayNameProp.stringValue);
                if (!string.IsNullOrEmpty(dbRoom))
                {
                    EditorGUILayout.HelpBox($"✓ Tự động nhận diện từ Database: {dbRoom}", MessageType.Info);
                }
                else
                {
                    EditorGUILayout.HelpBox("Chưa gán phòng cố định. Hệ thống sẽ tự nhận diện theo vị trí 3D hoặc từ khóa.", MessageType.None);
                }
            }

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("🔗 Định Danh & Điều Kiện Kích Hoạt", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_taskIdIntProp, new GUIContent("Task ID Số (VD: 101, 102...)"));
            EditorGUILayout.PropertyField(_taskIdProp, new GUIContent("Task ID Chuỗi (Tùy Chọn)"));
            EditorGUILayout.PropertyField(_prerequisiteTaskIdsProp, new GUIContent("Task Điều Kiện (Cần Xong Trước)", "Danh sách Task ID bắt buộc phải hoàn thành trước thì task này mới mở"));

            // ── RUNTIME STATUS ────────────────────────────────────────────────────────
            if (Application.isPlaying)
            {
                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField("🟢 Trạng Thái Thời Gian Thực (Runtime)", EditorStyles.boldLabel);
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField($"• Đang Active: {(task.IsTaskActive ? "<color=green>ĐANG MỞ TƯƠNG TÁC</color>" : "<color=gray>ĐANG KHÓA</color>")}", new GUIStyle(EditorStyles.label) { richText = true });
                EditorGUILayout.LabelField($"• Đã Xong: {(task.IsCompleted ? "<color=green>ĐÃ HOÀN THÀNH ✓</color>" : "<color=red>CHƯA XONG</color>")}", new GUIStyle(EditorStyles.label) { richText = true });
                EditorGUILayout.LabelField($"• Phòng Hiện Tại: {task.TargetRoomId}");
                EditorGUILayout.EndVertical();
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}
