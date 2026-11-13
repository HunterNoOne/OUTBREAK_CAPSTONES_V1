using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using OUTBREAK.DCA;

namespace OUTBREAK.Editor
{
    /// <summary>
    /// Công cụ 1-Click để:
    /// 1. Tự động chuyển đổi các cửa trong Scene (đang gắn nhầm AutoDoorController) sang BioAutoDoorController chuẩn.
    /// 2. Tự động phân loại và cắm dây (Auto-Link) các cửa tương ứng vào danh sách Bio Auto Doors của từng BioAutoDoorButton trên DCA Dashboard.
    /// </summary>
    public class FixAndLinkBioDoorsEditor : EditorWindow
    {
        [MenuItem("Outbreak/Power & Acts/1-Click Link Bio Doors", false, 50)]
        [MenuItem("Outbreak/Power & Acts/1-Click Link Bio Doors (Alt)", false, 50)]
        public static void FixAndLinkAllBioDoorsMenu()
        {
            ExecuteFixAndLink(showDialog: true);
        }

        [MenuItem("Outbreak/Power & Acts/Bio Doors Setup Window", false, 51)]
        public static void OpenWindow()
        {
            var win = GetWindow<FixAndLinkBioDoorsEditor>("Bio Door Setup");
            win.minSize = new Vector2(450, 320);
            win.Show();
        }

        private Vector2 _scrollPos;

        private void OnGUI()
        {
            GUILayout.Space(10);
            EditorGUILayout.LabelField("🚪 HỆ THỐNG CỬA BIO (DCA LOCKDOWN)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Công cụ này giúp bạn:\n" +
                "1. Chuyển đổi toàn bộ cửa (LAB3_Door...) đang gắn nhầm AutoDoorController sang BioAutoDoorController.\n" +
                "2. Tự động quét và liên kết đúng các cửa vào từng nút BioAutoDoorButton trên DCA Dashboard.",
                MessageType.Info);

            GUILayout.Space(15);

            GUI.backgroundColor = new Color(0.2f, 0.8f, 0.3f);
            if (GUILayout.Button("⚡ 1-CLICK: SỬA HẾT & TỰ ĐỘNG GÁN CỬA VÀO NÚT", GUILayout.Height(45)))
            {
                ExecuteFixAndLink(showDialog: true);
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Space(10);
            EditorGUILayout.LabelField("Thao tác riêng lẻ:", EditorStyles.boldLabel);

            if (GUILayout.Button("1. Chỉ chuyển đổi Component cửa sang BioAutoDoorController", GUILayout.Height(30)))
            {
                int converted = ConvertAllDoorsInScene();
                EditorUtility.DisplayDialog("Chuyển đổi hoàn tất", $"Đã chuyển đổi {converted} cửa sang BioAutoDoorController.", "OK");
            }

            if (GUILayout.Button("2. Chỉ tự động gán cửa vào các nút BioAutoDoorButton", GUILayout.Height(30)))
            {
                int linked = AutoLinkDoorsToButtons();
                EditorUtility.DisplayDialog("Gán cửa hoàn tất", $"Đã liên kết cửa cho {linked} nút bấm DCA.", "OK");
            }
        }

        public static void ExecuteFixAndLink(bool showDialog)
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("1-Click Fix & Link Bio Doors");
            int group = Undo.GetCurrentGroup();

            int convertedCount = ConvertAllDoorsInScene();
            int linkedButtonCount = AutoLinkDoorsToButtons();

            Undo.CollapseUndoOperations(group);

            var activeScene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(activeScene);

            string msg = $"🎉 THÀNH CÔNG!\n\n" +
                         $"• Đã sửa/cấu hình: {convertedCount} cửa sang 'BioAutoDoorController'\n" +
                         $"• Đã tự động cắm dây: {linkedButtonCount} nút BioAutoDoorButton trên UI Dashboard\n\n" +
                         $"Scene đã được lưu trạng thái thay đổi (Dirty). Hãy nhấn Ctrl+S để lưu Scene!";

            Debug.Log($"<color=#00FF66><b>[BioDoorFix]</b> {msg.Replace("\n", " ")}</color>");

            if (showDialog)
            {
                EditorUtility.DisplayDialog("OUTBREAK - Bio Door Auto Setup", msg, "Tuyệt vời!");
            }
        }

        /// <summary>
        /// Quét tất cả cửa trong Scene: Gỡ AutoDoorController và Add BioAutoDoorController đúng chuẩn.
        /// </summary>
        public static int ConvertAllDoorsInScene()
        {
            int converted = 0;
            var allGameObjects = GetAllLoadedGameObjects();

            foreach (var go in allGameObjects)
            {
                bool isBioDoor = go.name.StartsWith("LAB3_Door", StringComparison.OrdinalIgnoreCase) ||
                                 go.name.Contains("Bio_AutoDoor", StringComparison.OrdinalIgnoreCase);

                var oldCtrl = go.GetComponent<AutoDoorController>();
                var bioCtrl = go.GetComponent<BioAutoDoorController>();

                // Nếu là cửa hoặc có gắn AutoDoorController nhầm
                if (oldCtrl != null || (isBioDoor && bioCtrl == null))
                {
                    // Lưu lại thông tin nếu có
                    string doorName = go.name;
                    Animator anim = go.GetComponent<Animator>();
                    if (anim == null) anim = go.GetComponentInChildren<Animator>();

                    if (oldCtrl != null)
                    {
                        Undo.DestroyObjectImmediate(oldCtrl);
                    }

                    if (bioCtrl == null)
                    {
                        bioCtrl = Undo.AddComponent<BioAutoDoorController>(go);
                    }

                    // Cấu hình SerializedObject cho BioAutoDoorController
                    if (bioCtrl != null)
                    {
                        SerializedObject so = new SerializedObject(bioCtrl);
                        SetPropertyString(so, "doorDisplayName", doorName);
                        SetPropertyObject(so, "doorAnimator", anim);
                        SetPropertyString(so, "triggerClose", "Close");
                        SetPropertyString(so, "triggerOpen", "Open");
                        SetPropertyString(so, "stateNameClosed", "Bio_AutoDoor_Closed");
                        SetPropertyString(so, "stateNameOpen", "Bio_AutoDoor_Open");
                        SetPropertyFloat(so, "lockdownDuration", 45f);
                        SetPropertyFloat(so, "actionCooldown", 15f);
                        so.ApplyModifiedProperties();

                        EditorUtility.SetDirty(bioCtrl);
                        EditorUtility.SetDirty(go);
                        converted++;
                    }
                }
                else if (bioCtrl != null)
                {
                    // Đã có sẵn BioAutoDoorController, đảm bảo các trường cơ bản được cấu hình
                    SerializedObject so = new SerializedObject(bioCtrl);
                    if (string.IsNullOrEmpty(so.FindProperty("doorDisplayName")?.stringValue))
                    {
                        SetPropertyString(so, "doorDisplayName", go.name);
                    }
                    if (so.FindProperty("doorAnimator")?.objectReferenceValue == null)
                    {
                        Animator anim = go.GetComponent<Animator>();
                        if (anim == null) anim = go.GetComponentInChildren<Animator>();
                        SetPropertyObject(so, "doorAnimator", anim);
                    }
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(bioCtrl);
                    converted++;
                }
            }

            return converted;
        }

        /// <summary>
        /// Quét tất cả BioAutoDoorButton và tự động gán cửa phù hợp theo tên phòng/khu vực.
        /// </summary>
        public static int AutoLinkDoorsToButtons()
        {
            var allButtons = GetAllComponentsInScene<BioAutoDoorButton>();
            var allDoors = GetAllComponentsInScene<BioAutoDoorController>();

            if (allButtons.Count == 0 || allDoors.Count == 0)
            {
                Debug.LogWarning($"[BioDoorFix] Không tìm thấy nút ({allButtons.Count}) hoặc cửa ({allDoors.Count}) trong Scene!");
                return 0;
            }

            int linkedButtons = 0;

            foreach (var btn in allButtons)
            {
                string btnName = btn.gameObject.name;
                string roomTag = ExtractRoomTagFromButton(btnName);

                if (string.IsNullOrEmpty(roomTag))
                {
                    Debug.LogWarning($"[BioDoorFix] Không trích xuất được tag phòng từ nút: {btnName}");
                    continue;
                }

                // Tìm các cửa có tên khớp với roomTag
                List<BioAutoDoorController> matchingDoors = new List<BioAutoDoorController>();
                foreach (var door in allDoors)
                {
                    if (IsDoorMatchingTag(door.gameObject.name, roomTag))
                    {
                        matchingDoors.Add(door);
                    }
                }

                if (matchingDoors.Count > 0)
                {
                    SerializedObject so = new SerializedObject(btn);
                    SerializedProperty listProp = so.FindProperty("bioAutoDoors");
                    if (listProp != null)
                    {
                        listProp.ClearArray();
                        listProp.arraySize = matchingDoors.Count;
                        for (int i = 0; i < matchingDoors.Count; i++)
                        {
                            listProp.GetArrayElementAtIndex(i).objectReferenceValue = matchingDoors[i];
                        }
                        so.ApplyModifiedProperties();
                        EditorUtility.SetDirty(btn);
                        linkedButtons++;

                        Debug.Log($"<color=#00E5FF>[BioDoorFix] Nút <b>{btnName}</b> ({roomTag}) $\\rightarrow$ Đã gán <b>{matchingDoors.Count}</b> cửa: {string.Join(", ", matchingDoors.ConvertAll(d => d.name))}</color>");
                    }
                }
                else
                {
                    Debug.LogWarning($"[BioDoorFix] Nút {btnName} (Tag: {roomTag}) không tìm thấy cửa nào phù hợp trong Scene!");
                }
            }

            return linkedButtons;
        }

        // ─── Helpers ─────────────────────────────────────────────────────────────

        private static string ExtractRoomTagFromButton(string btnName)
        {
            // Tên dạng: Btn_BioDoor_HUB, Btn_BioDoor_MAINRESEARCH, Btn_BioDoor_POI_ALPHA, etc.
            string tag = btnName;
            if (tag.StartsWith("Btn_BioDoor_", StringComparison.OrdinalIgnoreCase))
                tag = tag.Substring("Btn_BioDoor_".Length);
            else if (tag.StartsWith("Btn_", StringComparison.OrdinalIgnoreCase))
                tag = tag.Substring("Btn_".Length);

            return tag.Trim();
        }

        private static bool IsDoorMatchingTag(string doorName, string tag)
        {
            string normDoor = NormalizeIdentifier(doorName);
            string normTag = NormalizeIdentifier(tag);

            // Trường hợp đặc biệt AUX vs AUTX
            if (normTag == "GENAUTX" || normTag == "GENAUX")
            {
                return normDoor.Contains("GENAUX") || normDoor.Contains("GENAUTX");
            }

            // Trường hợp đặc biệt MAINRESEARCH vs MAIN_RESEARCH
            if (normTag == "MAINRESEARCH")
            {
                return normDoor.Contains("MAINRESEARCH");
            }

            // Trường hợp đặc biệt SECRETLAB vs SECRET_LAB
            if (normTag == "SECRETLAB")
            {
                return normDoor.Contains("SECRETLAB");
            }

            return normDoor.Contains(normTag);
        }

        private static string NormalizeIdentifier(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            // Xóa ký tự gạch dưới, khoảng trắng, dấu chấm, chuyển thành chữ hoa
            return Regex.Replace(input, @"[_\s\.\-]+", "").ToUpperInvariant();
        }

        private static List<GameObject> GetAllLoadedGameObjects()
        {
            var list = new List<GameObject>();
            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (var go in all)
            {
                if (go != null && go.scene.isLoaded && !EditorUtility.IsPersistent(go))
                {
                    list.Add(go);
                }
            }
            return list;
        }

        private static List<T> GetAllComponentsInScene<T>() where T : Component
        {
            var list = new List<T>();
            var all = Resources.FindObjectsOfTypeAll<T>();
            foreach (var comp in all)
            {
                if (comp != null && comp.gameObject.scene.isLoaded && !EditorUtility.IsPersistent(comp.gameObject))
                {
                    list.Add(comp);
                }
            }
            return list;
        }

        private static void SetPropertyString(SerializedObject so, string propName, string value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.stringValue = value;
        }

        private static void SetPropertyObject(SerializedObject so, string propName, UnityEngine.Object value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.objectReferenceValue = value;
        }

        private static void SetPropertyFloat(SerializedObject so, string propName, float value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.floatValue = value;
        }
    }
}
