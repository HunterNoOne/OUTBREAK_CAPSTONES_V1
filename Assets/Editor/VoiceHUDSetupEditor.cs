using UnityEngine;
using UnityEditor;
using TMPro;
using UnityEngine.UI;

namespace Outbreak.EditorTools
{
    public static class VoiceHUDSetupEditor
    {
        public static readonly string[] PlayerPrefabPaths = new string[]
        {
            "Assets/Prefab/Character/Player_V2.prefab",
            "Assets/Prefab/Character/InfectedVersion2.prefab",
            "Assets/Prefab/Character/exported-model.prefab"
        };

        // =========================================================
        // 1. MENU CHÍNH OUTBREAK TRÊN THANH CÔNG CỤ UNITY
        // =========================================================
        [MenuItem("OUTBREAK/Voice/🎙 1-Click Setup Voice HUD Cho Tất Cả Player Prefabs", false, 10)]
        public static void SetupAllPlayerPrefabs()
        {
            int successCount = 0;

            foreach (string path in PlayerPrefabPaths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;

                string assetPath = AssetDatabase.GetAssetPath(prefab);
                GameObject prefabRoot = PrefabUtility.LoadPrefabContents(assetPath);

                if (prefabRoot != null)
                {
                    bool changed = SetupIndicatorOnGameObject(prefabRoot);
                    if (changed)
                    {
                        PrefabUtility.SaveAsPrefabAsset(prefabRoot, assetPath);
                        successCount++;
                        Debug.Log($"<color=#00FFA3>[Voice HUD Editor] Đã setup thành công Voice HUD trên đầu prefab: {prefab.name}</color>");
                    }
                    PrefabUtility.UnloadPrefabContents(prefabRoot);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "Setup Voice HUD Hoàn Tất",
                $"Đã cài đặt thành công Voice HUD 3D trên đầu {successCount} Player Prefabs!\n\n" +
                "• Player_V2.prefab\n" +
                "• InfectedVersion2.prefab\n" +
                "• exported-model.prefab\n\n" +
                "Bây giờ khi vào game, bất kỳ ai nói chuyện (bấm phím V hoặc Voice Activity) sẽ hiện biểu tượng Mic 🎙️ và tên trên đầu!",
                "Tuyệt vời!"
            );
        }

        [MenuItem("OUTBREAK/Voice/🎯 Setup Voice HUD Cho Nhân Vật Trong Scene Hiện Tại", false, 11)]
        public static void SetupSceneCharacters()
        {
            var indicators = Object.FindObjectsByType<PlayerTalkingIndicator>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int count = 0;

            foreach (var indicator in indicators)
            {
                if (indicator != null)
                {
                    indicator.EnsureDefaultTalkingIndicator();
                    EditorUtility.SetDirty(indicator.gameObject);
                    count++;
                }
            }

            var voiceManagers = Object.FindObjectsByType<VivoxVoiceManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var vm in voiceManagers)
            {
                if (vm != null && vm.GetComponent<PlayerTalkingIndicator>() == null)
                {
                    var newIndicator = vm.gameObject.AddComponent<PlayerTalkingIndicator>();
                    newIndicator.EnsureDefaultTalkingIndicator();
                    EditorUtility.SetDirty(vm.gameObject);
                    count++;
                }
            }

            EditorUtility.DisplayDialog(
                "Setup Scene Hoàn Tất",
                $"Đã cài đặt thành công Voice HUD trên đầu {count} nhân vật trong Scene hiện tại!",
                "OK"
            );
        }

        [MenuItem("OUTBREAK/Voice/📋 Mở Bảng Quản Lý Voice HUD (Window)...", false, 12)]
        public static void OpenVoiceHUDWindow()
        {
            VoiceHUDSetupWindow.ShowWindow();
        }

        // =========================================================
        // 2. MENU ALIAS TRONG TOOLS (DỄ TÌM KIẾM THEO THÓI QUEN)
        // =========================================================
        [MenuItem("Tools/OUTBREAK/🎙 1-Click Setup Voice HUD Cho Tất Cả Player Prefabs", false, 55)]
        public static void SetupAllPlayerPrefabs_FromTools() => SetupAllPlayerPrefabs();

        [MenuItem("Tools/Voice/🎙 1-Click Setup Voice HUD Cho Tất Cả Player Prefabs", false, 1)]
        public static void SetupAllPlayerPrefabs_FromToolsVoice() => SetupAllPlayerPrefabs();

        [MenuItem("Tools/Voice/🎯 Setup Voice HUD Cho Nhân Vật Trong Scene Hiện Tại", false, 2)]
        public static void SetupSceneCharacters_FromToolsVoice() => SetupSceneCharacters();

        [MenuItem("Tools/Voice/📋 Mở Bảng Quản Lý Voice HUD...", false, 3)]
        public static void OpenVoiceHUDWindow_FromTools() => OpenVoiceHUDWindow();

        // =========================================================
        // 3. MENU CHUỘT PHẢI HIERARCHY
        // =========================================================
        [MenuItem("GameObject/OUTBREAK/🎙 Setup Voice HUD Trên Đầu Nhân Vật", false, 20)]
        public static void SetupSelectedGameObject(MenuCommand command)
        {
            GameObject target = command.context as GameObject;
            if (target == null && Selection.activeGameObject != null)
            {
                target = Selection.activeGameObject;
            }

            if (target != null)
            {
                SetupIndicatorOnGameObject(target);
                EditorUtility.DisplayDialog("Setup Voice HUD", $"Đã setup thành công Voice HUD trên đầu {target.name}!", "OK");
            }
        }

        // =========================================================
        // 4. MENU CHUỘT PHẢI TRONG PROJECT VIEW (ASSETS)
        // =========================================================
        [MenuItem("Assets/OUTBREAK/🎙 Setup Voice HUD Cho Prefab Này", false, 30)]
        public static void SetupSelectedAssetPrefab()
        {
            GameObject selected = Selection.activeGameObject;
            if (selected == null) return;

            string assetPath = AssetDatabase.GetAssetPath(selected);
            if (string.IsNullOrEmpty(assetPath) || !assetPath.EndsWith(".prefab"))
            {
                EditorUtility.DisplayDialog("Lỗi", "Vui lòng chọn 1 file Prefab trong thẻ Project!", "OK");
                return;
            }

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(assetPath);
            if (prefabRoot != null)
            {
                SetupIndicatorOnGameObject(prefabRoot);
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, assetPath);
                PrefabUtility.UnloadPrefabContents(prefabRoot);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                EditorUtility.DisplayDialog("Thành Công", $"Đã cài đặt Voice HUD 3D trên đầu prefab: {selected.name}!", "Tuyệt vời");
            }
        }

        [MenuItem("Assets/OUTBREAK/🎙 Setup Voice HUD Cho Prefab Này", true)]
        public static bool ValidateSelectedAssetPrefab()
        {
            return Selection.activeGameObject != null && AssetDatabase.GetAssetPath(Selection.activeGameObject).EndsWith(".prefab");
        }

        // =========================================================
        // HELPER SETUP
        // =========================================================
        public static bool SetupIndicatorOnGameObject(GameObject root)
        {
            if (root == null) return false;

            PlayerTalkingIndicator indicator = root.GetComponent<PlayerTalkingIndicator>();
            if (indicator == null)
            {
                indicator = root.AddComponent<PlayerTalkingIndicator>();
            }

            indicator.EnsureDefaultTalkingIndicator();
            EditorUtility.SetDirty(indicator);
            EditorUtility.SetDirty(root);
            return true;
        }
    }

    /// <summary>
    /// Cửa sổ trực quan giúp xem trạng thái Voice HUD trên các prefab và 1-click kích hoạt
    /// </summary>
    public class VoiceHUDSetupWindow : EditorWindow
    {
        public static void ShowWindow()
        {
            var window = GetWindow<VoiceHUDSetupWindow>("Voice HUD Setup");
            window.minSize = new Vector2(460, 420);
            window.Show();
        }

        private void OnGUI()
        {
            // Banner
            EditorGUILayout.Space(8);
            GUIStyle bannerStyle = new GUIStyle(EditorStyles.helpBox);
            bannerStyle.padding = new RectOffset(12, 12, 10, 10);
            EditorGUILayout.BeginVertical(bannerStyle);
            {
                GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel)
                {
                    fontSize = 15,
                    alignment = TextAnchor.MiddleCenter
                };
                titleStyle.normal.textColor = new Color(0.09f, 0.88f, 0.60f);
                GUILayout.Label("🎙️ OUTBREAK — BẢNG ĐIỀU KHIỂN VOICE HUD 3D", titleStyle);

                GUIStyle subStyle = new GUIStyle(EditorStyles.miniLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true
                };
                subStyle.normal.textColor = new Color(0.7f, 0.8f, 0.9f);
                GUILayout.Label("Tự động cài đặt biểu tượng Mic 🎙️ và Tên người chơi 3D hiển thị trên đầu", subStyle);
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("DANH SÁCH PREFAB NHÂN VẬT:", EditorStyles.boldLabel);

            foreach (string path in VoiceHUDSetupEditor.PlayerPrefabPaths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                {
                    string prefabName = prefab != null ? prefab.name : System.IO.Path.GetFileNameWithoutExtension(path);
                    EditorGUILayout.LabelField(prefabName, GUILayout.Width(160));

                    if (prefab != null)
                    {
                        var indicator = prefab.GetComponent<PlayerTalkingIndicator>();
                        if (indicator != null && indicator.IconRoot != null)
                        {
                            GUIStyle readyStyle = new GUIStyle(EditorStyles.label);
                            readyStyle.normal.textColor = new Color(0.1f, 0.85f, 0.4f);
                            EditorGUILayout.LabelField("✔ Đã cài Voice HUD", readyStyle, GUILayout.Width(130));
                        }
                        else
                        {
                            GUIStyle warnStyle = new GUIStyle(EditorStyles.label);
                            warnStyle.normal.textColor = new Color(1.0f, 0.6f, 0.2f);
                            EditorGUILayout.LabelField("⚠ Chưa cài HUD", warnStyle, GUILayout.Width(130));
                        }

                        if (GUILayout.Button("Xem Prefab", GUILayout.Width(80)))
                        {
                            EditorGUIUtility.PingObject(prefab);
                            Selection.activeObject = prefab;
                        }
                    }
                    else
                    {
                        EditorGUILayout.LabelField("❌ Không tìm thấy file", GUILayout.Width(130));
                    }
                }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space(14);

            // Nút 1-Click to bự
            Color oldBg = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.1f, 0.88f, 0.55f);

            GUIStyle bigBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                fixedHeight = 42
            };

            if (GUILayout.Button("🎙 1-CLICK SETUP TẤT CẢ PLAYER PREFABS", bigBtnStyle))
            {
                VoiceHUDSetupEditor.SetupAllPlayerPrefabs();
            }

            EditorGUILayout.Space(4);

            GUI.backgroundColor = new Color(0.3f, 0.75f, 1.0f);
            if (GUILayout.Button("🎯 Setup Cho Nhân Vật Trong Scene Hiện Tại", GUILayout.Height(30)))
            {
                VoiceHUDSetupEditor.SetupSceneCharacters();
            }

            GUI.backgroundColor = oldBg;

            EditorGUILayout.Space(12);

            EditorGUILayout.HelpBox(
                "💡 Ghi chú tính năng:\n" +
                "• Tự động xoay mặt về Camera của người nhìn (Billboard 3D).\n" +
                "• Ẩn với chính mình ở góc nhìn thứ nhất (không che tâm ngắm).\n" +
                "• Tự đổi màu Xanh Ngọc (Survivor) hoặc Đỏ Máu (Infected).\n" +
                "• Hiển thị tên người chơi và hiệu ứng nhịp đập khi phát âm thanh.",
                MessageType.Info
            );
        }
    }
}
