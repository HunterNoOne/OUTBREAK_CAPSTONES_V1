#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Outbreak.Minimap;

namespace Outbreak.Minimap.Editor
{
    [CustomEditor(typeof(RoomZone))]
    public class RoomZoneEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            RoomZone zone = (RoomZone)target;

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("THIẾT LẬP VÙNG PHÒNG (AMONG US MINIMAP)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Phòng này tự động kích hoạt icon khi Local Player đi vào trigger collider.", MessageType.Info);

            DrawDefaultInspector();

            EditorGUILayout.Space(8);

            if (zone.TargetSlot != null)
            {
                if (GUILayout.Button("🎯 Chọn Slot Trên UI Bản Đồ", GUILayout.Height(28)))
                {
                    Selection.activeGameObject = zone.TargetSlot.gameObject;
                    EditorGUIUtility.PingObject(zone.TargetSlot.gameObject);
                }
            }
            else
            {
                EditorGUILayout.HelpBox("Chưa gán TargetSlot! Bấm nút bên dưới để tự động tìm và gán.", MessageType.Warning);
                if (GUILayout.Button("🔍 Tự Động Tìm Slot Theo RoomId", GUILayout.Height(28)))
                {
                    var allSlots = FindObjectsByType<MinimapRoomSlot>(FindObjectsSortMode.None);
                    foreach (var s in allSlots)
                    {
                        if (s.RoomId == zone.RoomId)
                        {
                            Undo.RecordObject(zone, "Assign TargetSlot");
                            zone.TargetSlot = s;
                            EditorUtility.SetDirty(zone);
                            Debug.Log($"[RoomZone] Đã gán thành công slot {s.name} cho phòng {zone.RoomName}");
                            break;
                        }
                    }
                }
            }
        }
    }

    [CustomEditor(typeof(MinimapController))]
    public class MinimapControllerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            MinimapController ctrl = (MinimapController)target;

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("HỆ THỐNG MINIMAP AMONG US (THEO PHÒNG)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Minimap dạng Fullscreen Overlay, hiển thị icon tĩnh theo phòng khi người chơi di chuyển.", MessageType.Info);

            DrawDefaultInspector();

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("CÔNG CỤ TEST & THIẾT LẬP", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("👁 Bật Map (Xem Thử Trên Scene)", GUILayout.Height(30)))
            {
                Undo.RecordObject(ctrl.gameObject, "Toggle Map In Editor");
                ctrl.SetMapOpen(true, instant: true);
            }
            if (GUILayout.Button("🙈 Ẩn Map (Gọn Scene View)", GUILayout.Height(30)))
            {
                Undo.RecordObject(ctrl.gameObject, "Toggle Map In Editor");
                ctrl.SetMapOpen(false, instant: true);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(6);
            if (GUILayout.Button("⚡ Chạy Lại Auto Setup Toàn Bộ", GUILayout.Height(32)))
            {
                MinimapSetupEditor.SetupMinimapInCurrentScene();
            }
        }
    }
}
#endif
