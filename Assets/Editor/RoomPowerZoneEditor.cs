using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Outbreak.Game;
using Outbreak.WireTask;
using Outbreak.PasswordDoor;
using OUTBREAK.DCA;

namespace Outbreak.Editor
{
    [CustomEditor(typeof(RoomPowerZone))]
    [CanEditMultipleObjects]
    public class RoomPowerZoneEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            RoomPowerZone script = (RoomPowerZone)target;

            EditorGUILayout.Space(5);
            EditorGUILayout.HelpBox(
                $"⚡ Vùng Điện Phòng: {script.RoomDisplayName}\n" +
                $"• Quản lý 2 E-Box (1 trong 2 sửa xong là phòng có điện).\n" +
                $"• Đèn chọn được: {script.RoomLights?.Count ?? 0} đèn.\n" +
                $"• Cửa kiểm soát: {script.RoomDoors?.Count ?? 0} cửa (Tất cả cửa sẽ mất điện/khóa khi phòng mất điện).\n" +
                $"• Bảng Mật Khẩu: Tự động khóa khi mất điện, DCA mất kết nối.",
                MessageType.Info);
            EditorGUILayout.Space(5);

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("🛠️ Công Cụ Cài Đặt Nhanh (Scene Setup)", EditorStyles.boldLabel);

            // 1. Nút gán đèn đang chọn
            GUI.backgroundColor = new Color(1f, 0.9f, 0.3f);
            if (GUILayout.Button("💡 Gán Các Đèn Đang Chọn Trong Scene Vào Phòng Này", GUILayout.Height(28)))
            {
                AssignSelectedLights(script);
            }
            GUI.backgroundColor = Color.white;

            // 2. Nút gán cửa đang chọn
            GUI.backgroundColor = new Color(0.4f, 0.8f, 1f);
            if (GUILayout.Button("🚪 Gán Các Cửa Đang Chọn Trong Scene Vào Phòng Này", GUILayout.Height(28)))
            {
                AssignSelectedDoors(script);
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.Space(2);

            // 3. Nút tìm E-Box & Cửa tự động
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("🔍 Tự Tìm 2 E-Box Gần Phòng", GUILayout.Height(26)))
            {
                AutoFindEBoxes(script);
            }

            if (GUILayout.Button("🚪 Tự Dò Tất Cả Cửa Gần Phòng", GUILayout.Height(26)))
            {
                AutoFindDoorAndBoard(script);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(4);

            // 4. Nút test bật/tắt điện trong game
            if (Application.isPlaying)
            {
                GUI.backgroundColor = script.IsRoomPowered ? new Color(1f, 0.5f, 0.5f) : new Color(0.4f, 1f, 0.5f);
                string testBtn = script.IsRoomPowered ? "🔌 Test Cúp Điện Phòng Này" : "⚡ Test Bật Điện Phòng Này";
                if (GUILayout.Button(testBtn, GUILayout.Height(28)))
                {
                    script.EvaluatePower(!script.IsRoomPowered, !script.IsRoomPowered);
                }
                GUI.backgroundColor = Color.white;
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(8);

            DrawDefaultInspector();
        }

        private void AssignSelectedDoors(RoomPowerZone zone)
        {
            var selectedGOs = Selection.gameObjects;
            if (selectedGOs == null || selectedGOs.Length == 0)
            {
                EditorUtility.DisplayDialog("Chưa Chọn Cửa", "Hãy chọn 1 hoặc nhiều GameObject Cửa (BioAutoDoorController) trong Hierarchy trước khi bấm nút này!", "OK");
                return;
            }

            Undo.RecordObject(zone, "Assign Selected Doors");
            var doorsList = zone.RoomDoors;
            int addedCount = 0;

            foreach (var go in selectedGOs)
            {
                var doors = go.GetComponentsInChildren<BioAutoDoorController>(true);
                foreach (var d in doors)
                {
                    if (!doorsList.Contains(d))
                    {
                        doorsList.Add(d);
                        addedCount++;
                    }
                }
            }

            EditorUtility.SetDirty(zone);
            Debug.Log($"<color=#00FFA3>[RoomPowerZone] Đã gán thêm {addedCount} cửa vào {zone.RoomDisplayName} (Tổng: {doorsList.Count} cửa)!</color>");
        }

        private void AssignSelectedLights(RoomPowerZone zone)
        {
            var selectedGOs = Selection.gameObjects;
            if (selectedGOs == null || selectedGOs.Length == 0)
            {
                EditorUtility.DisplayDialog("Chưa Chọn Đèn", "Hãy chọn 1 hoặc nhiều Light GameObject trong Hierarchy trước khi bấm nút này!", "OK");
                return;
            }

            Undo.RecordObject(zone, "Assign Selected Lights");
            var lightsList = zone.RoomLights;
            int addedCount = 0;

            foreach (var go in selectedGOs)
            {
                var lights = go.GetComponentsInChildren<Light>(true);
                foreach (var l in lights)
                {
                    if (!lightsList.Contains(l))
                    {
                        lightsList.Add(l);
                        addedCount++;
                    }
                }
            }

            zone.CacheLightSettings();
            EditorUtility.SetDirty(zone);
            Debug.Log($"<color=#00FFA3>[RoomPowerZone] Đã gán thêm {addedCount} đèn vào {zone.RoomDisplayName} (Tổng: {lightsList.Count} đèn)!</color>");
        }

        private void AutoFindEBoxes(RoomPowerZone zone)
        {
            Undo.RecordObject(zone, "Auto Find E-Boxes");
            var allEBoxes = Object.FindObjectsByType<EBoxInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            System.Array.Sort(allEBoxes, (a, b) =>
                Vector3.Distance(zone.transform.position, a.transform.position)
                .CompareTo(Vector3.Distance(zone.transform.position, b.transform.position)));

            SerializedObject so = new SerializedObject(zone);
            if (allEBoxes.Length > 0)
            {
                so.FindProperty("eBox1").objectReferenceValue = allEBoxes[0];
            }
            if (allEBoxes.Length > 1)
            {
                so.FindProperty("eBox2").objectReferenceValue = allEBoxes[1];
            }
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(zone);
            Debug.Log($"[RoomPowerZone] Đã tìm và gán 2 E-Box gần nhất cho {zone.RoomDisplayName}!");
        }

        private void AutoFindDoorAndBoard(RoomPowerZone zone)
        {
            Undo.RecordObject(zone, "Auto Find Door And Board");
            SerializedObject so = new SerializedObject(zone);

            // Tìm tất cả cửa trong bán kính 20m
            var allDoors = Object.FindObjectsByType<BioAutoDoorController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var doorsList = zone.RoomDoors;
            int addedCount = 0;

            foreach (var d in allDoors)
            {
                if (Vector3.Distance(zone.transform.position, d.transform.position) <= 20f)
                {
                    if (!doorsList.Contains(d))
                    {
                        doorsList.Add(d);
                        addedCount++;
                    }
                }
            }

            // Gán fallback cửa gần nhất cho roomDoor
            var nearestDoor = FindNearest<BioAutoDoorController>(zone.transform.position);
            if (nearestDoor != null)
            {
                so.FindProperty("roomDoor").objectReferenceValue = nearestDoor;
                if (!doorsList.Contains(nearestDoor)) doorsList.Add(nearestDoor);
            }

            var board = zone.GetComponentInChildren<DoorPasswordBoard>() ?? FindNearest<DoorPasswordBoard>(zone.transform.position);
            if (board != null) so.FindProperty("passwordBoard").objectReferenceValue = board;

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(zone);
            Debug.Log($"[RoomPowerZone] Đã tìm và gán {doorsList.Count} cửa (thêm mới {addedCount}) & Bảng mã cho {zone.RoomDisplayName}!");
        }

        private T FindNearest<T>(Vector3 center) where T : Component
        {
            var all = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            T nearest = null;
            float minDist = float.MaxValue;
            foreach (var item in all)
            {
                float d = Vector3.Distance(center, item.transform.position);
                if (d < minDist)
                {
                    minDist = d;
                    nearest = item;
                }
            }
            return nearest;
        }
    }
}
