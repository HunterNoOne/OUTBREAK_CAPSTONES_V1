using UnityEditor;
using UnityEngine;
using Outbreak.Game;

namespace Outbreak.Editor
{
    [CustomEditor(typeof(GameTaskObject))]
    [CanEditMultipleObjects]
    public class GameTaskObjectEditor : UnityEditor.Editor
    {
        private SerializedProperty _taskIdProp;
        private SerializedProperty _displayNameProp;
        private SerializedProperty _taskIconProp;
        private SerializedProperty _isMandatoryProp;
        private SerializedProperty _categoryProp;
        private SerializedProperty _assignedActProp;

        private void OnEnable()
        {
            _taskIdProp = serializedObject.FindProperty("taskId");
            _displayNameProp = serializedObject.FindProperty("displayName");
            _taskIconProp = serializedObject.FindProperty("taskIcon");
            _isMandatoryProp = serializedObject.FindProperty("isMandatory");
            _categoryProp = serializedObject.FindProperty("category");
            _assignedActProp = serializedObject.FindProperty("assignedAct");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            var task = (GameTaskObject)target;
            var category = (TaskCategory)_categoryProp.enumValueIndex;
            var act = (MatchAct)_assignedActProp.enumValueIndex;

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
                _assignedActProp.enumValueIndex = (int)MatchAct.Act1_Power;
            }
            if (GUILayout.Button("Hồi 2", GUILayout.Height(24)))
            {
                _categoryProp.enumValueIndex = (int)TaskCategory.MainObjective;
                _assignedActProp.enumValueIndex = (int)MatchAct.Act2_Labs;
            }
            if (GUILayout.Button("Hồi 3", GUILayout.Height(24)))
            {
                _categoryProp.enumValueIndex = (int)TaskCategory.MainObjective;
                _assignedActProp.enumValueIndex = (int)MatchAct.Act3_Vaccine;
            }
            if (GUILayout.Button("Sơ Tán", GUILayout.Height(24)))
            {
                _categoryProp.enumValueIndex = (int)TaskCategory.MainObjective;
                _assignedActProp.enumValueIndex = (int)MatchAct.Evacuation;
            }
            if (GUILayout.Button("Hạ Tầng E-Box", GUILayout.Height(24)))
            {
                _categoryProp.enumValueIndex = (int)TaskCategory.RoomInfrastructure;
                _assignedActProp.enumValueIndex = (int)MatchAct.All;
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
            EditorGUILayout.PropertyField(_taskIdProp, new GUIContent("Task ID (Tùy Chọn)"));

            // ── RUNTIME STATUS ────────────────────────────────────────────────────────
            if (Application.isPlaying)
            {
                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField("🟢 Trạng Thái Thời Gian Thực (Runtime)", EditorStyles.boldLabel);
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField($"• Đang Active: {(task.IsTaskActive ? "<color=green>ĐANG MỞ TƯƠNG TÁC</color>" : "<color=gray>ĐANG KHÓA</color>")}", new GUIStyle(EditorStyles.label) { richText = true });
                EditorGUILayout.LabelField($"• Đã Xong: {(task.IsCompleted ? "<color=green>ĐÃ HOÀN THÀNH ✓</color>" : "<color=red>CHƯA XONG</color>")}", new GUIStyle(EditorStyles.label) { richText = true });
                EditorGUILayout.EndVertical();
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}
