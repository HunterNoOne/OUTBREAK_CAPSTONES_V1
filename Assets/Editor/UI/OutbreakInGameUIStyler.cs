using System.Collections.Generic;
using System.IO;
using OUTBREAK.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Editor.UI
{
    /// <summary>
    /// Phase 2 & 3 UI Kit Styler:
    /// - Styles all runtime In-Game HUD, Minigame, Shop, Settings & WinScreen UI Prefabs.
    /// - Styles Gameplay Map scenes (Map_bio_1_V4, Map_Forest) and Scene_QuizBattle.
    /// - Applies UI_Kit health/stamina bars (bar_frame, bar_fill_health, bar_fill_stamina),
    ///   inventory slots (slot, slot_selected), LED timers, and removes all AI neon glow.
    /// </summary>
    public static class OutbreakInGameUIStyler
    {
        private const string MapBioPath = "Assets/Scenes/Trieu/V3/Map_bio_1_V4.unity";
        private const string MapForestPath = "Assets/Scenes/Khoa/Map_Forest.unity";

        private static readonly string[] PrefabFolders =
        {
            "Assets/Resources/UI",
            "Assets/Prefab/UI",
            "Assets/Prefabs/UI",
            "Assets/Prefab/Character/Infe"
        };

        [MenuItem("Outbreak/UI Kit/4. Style All In-Game HUD & UI Prefabs", false, 4)]
        public static void StyleAllRuntimeUIPrefabs()
        {
            OutbreakUITheme theme = EnsureTheme();
            if (theme == null) return;

            var prefabPaths = new List<string>();
            foreach (string folder in PrefabFolders)
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folder });
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.IsNullOrEmpty(path)) continue;
                    // Skip freshly built Login prefab, DCA Tablet (custom map buttons), and 3D character prefabs
                    if (path.Contains("/Login/")) continue;
                    if (path.Contains("DCA_TabletScreenCanvas")) continue;
                    if (folder == "Assets/Prefab/Character/Infe" && !path.Contains("Canvas")) continue;
                    prefabPaths.Add(path);
                }
            }

            int updated = 0;
            foreach (string path in prefabPaths)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;

                try
                {
                    // Only style prefabs that actually contain UI components
                    if (root.GetComponentInChildren<Graphic>(true) != null)
                    {
                        StyleInGameHierarchy(root.transform, theme);
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        updated++;
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[OutbreakInGameUIStyler] Styled {updated} runtime UI Prefabs with OutbreakUITheme.");
        }

        [MenuItem("Outbreak/UI Kit/5. Style Gameplay Maps (Map_bio_1_V4 & Map_Forest)", false, 5)]
        public static void StyleGameplayMaps()
        {
            OutbreakUITheme theme = EnsureTheme();
            if (theme == null) return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            StyleSceneIfExists(MapBioPath, theme);
            StyleSceneIfExists(MapForestPath, theme);
        }

        [MenuItem("Outbreak/UI Kit/11. Style Pause, Tutorial & Win Screens", false, 11)]
        public static void StyleGroup3MenusAndWinScreens()
        {
            OutbreakUITheme theme = EnsureTheme();
            if (theme == null) return;

            int sceneCount = 0;
            // 1. Style PausePanel & TutorialBookCanvas in the active scene
            foreach (var rt in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (rt == null) continue;
                string n = rt.name.Trim().ToLowerInvariant();
                if (n == "pausepanel" || n == "panel_pausemenu" || n == "tutorialbookcanvas" || n == "roletabs")
                {
                    Undo.RegisterFullObjectHierarchyUndo(rt.gameObject, "Style Group 3 Menu");
                    StyleInGameHierarchy(rt.transform, theme);
                    sceneCount++;
                }
            }

            // 2. Style WinScreen, Settings & LoadingScreen prefabs
            string[] targetFoldersOrFiles =
            {
                "Assets/Resources/UI/WinScreen",
                "Assets/Prefabs/UI/Modal_Settings_V2.prefab",
                "Assets/Resources/UI/LoadingScreenCanvas.prefab"
            };

            int prefabCount = 0;
            foreach (string entry in targetFoldersOrFiles)
            {
                if (AssetDatabase.IsValidFolder(entry))
                {
                    foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { entry }))
                    {
                        if (StylePrefabAtPath(AssetDatabase.GUIDToAssetPath(guid), theme))
                            prefabCount++;
                    }
                }
                else if (File.Exists(entry))
                {
                    if (StylePrefabAtPath(entry, theme))
                        prefabCount++;
                }
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[OutbreakInGameUIStyler] Group 3 done: styled {sceneCount} scene menus (Pause/Tutorial) & {prefabCount} prefabs (WinScreen/Settings/Loading). Press Ctrl+S!");
        }

        [MenuItem("Outbreak/UI Kit/13. Style DCA_TabletScreenCanvas (Keep View_Minimap)", false, 13)]
        public static void StyleDCATabletKeepMinimap()
        {
            OutbreakUITheme theme = EnsureTheme();
            if (theme == null) return;

            const string dcaPrefabPath = "Assets/Resources/UI/DCA_TabletScreenCanvas.prefab";
            if (!File.Exists(dcaPrefabPath))
            {
                Debug.LogWarning($"[OutbreakInGameUIStyler] Not found: {dcaPrefabPath}");
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(dcaPrefabPath);
            if (root == null) return;

            try
            {
                Transform viewMinimap = FindChildRecursive(root.transform, "View_Minimap");
                // Temporarily detach View_Minimap so StyleInGameHierarchy never touches it or any Btn_BioDoor_*
                Transform originalParent = null;
                int originalSiblingIndex = 0;
                if (viewMinimap != null)
                {
                    originalParent = viewMinimap.parent;
                    originalSiblingIndex = viewMinimap.GetSiblingIndex();
                    viewMinimap.SetParent(null, true);
                }

                try
                {
                    StyleInGameHierarchy(root.transform, theme);
                }
                finally
                {
                    if (viewMinimap != null && originalParent != null)
                    {
                        viewMinimap.SetParent(originalParent, true);
                        viewMinimap.SetSiblingIndex(originalSiblingIndex);
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, dcaPrefabPath);
                Debug.Log("[OutbreakInGameUIStyler] Styled DCA_TabletScreenCanvas.prefab while preserving View_Minimap 100%!");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
        }

        [MenuItem("Outbreak/UI Kit/14. Style QuizCanvas (Prefab)", false, 14)]
        public static void StyleQuizCanvasPrefab()
        {
            OutbreakUITheme theme = EnsureTheme();
            if (theme == null) return;

            const string quizPrefabPath = "Assets/Resources/UI/QuizCanvas.prefab";
            if (!File.Exists(quizPrefabPath))
            {
                Debug.LogWarning($"[OutbreakInGameUIStyler] Not found: {quizPrefabPath}");
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(quizPrefabPath);
            if (root == null) return;
            try
            {
                StyleInGameHierarchy(root.transform, theme);

                // Fix dark ink texts from old light-paper Quiz theme so they pop on dark slate
                foreach (var tmp in root.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    if (tmp == null) continue;
                    string n = tmp.name.ToLowerInvariant();

                    if (n.Contains("title") || n.Contains("index") || n.Contains("questionindex") || n.Contains("timer"))
                    {
                        tmp.font = theme.fontHeading;
                        tmp.fontStyle = FontStyles.Bold;
                        tmp.color = theme.colorPrimary;
                    }
                    else if (tmp.color.r < 0.55f && tmp.color.g < 0.55f && tmp.color.b < 0.55f)
                    {
                        tmp.color = theme.colorText;
                    }
                    else if (n.Contains("question") || n.Contains("explanation") || n.Contains("advice") || n.Contains("score"))
                    {
                        tmp.color = theme.colorText;
                    }
                }

                // Fix timer slider track to bar_frame
                foreach (var slider in root.GetComponentsInChildren<Slider>(true))
                {
                    var bg = slider.transform.Find("Background")?.GetComponent<Image>();
                    if (bg != null && theme.barFrame != null)
                    {
                        bg.sprite = theme.barFrame;
                        bg.type = Image.Type.Sliced;
                        bg.color = Color.white;
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, quizPrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[OutbreakInGameUIStyler] Styled QuizCanvas.prefab with crisp light text & OutbreakUITheme!");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Transform FindChildRecursive(Transform parent, string targetName)
        {
            foreach (Transform child in parent)
            {
                if (child.name == targetName) return child;
                var found = FindChildRecursive(child, targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static bool StylePrefabAtPath(string path, OutbreakUITheme theme)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;
            var root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) return false;
            try
            {
                if (root.GetComponentInChildren<Graphic>(true) != null)
                {
                    StyleInGameHierarchy(root.transform, theme);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    return true;
                }
                return false;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void StyleSceneIfExists(string scenePath, OutbreakUITheme theme)
        {
            if (!File.Exists(scenePath))
            {
                Debug.LogWarning($"[OutbreakInGameUIStyler] Scene not found: {scenePath}");
                return;
            }

            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            int count = 0;
            foreach (var canvas in canvases)
            {
                if (canvas == null || canvas.renderMode == RenderMode.WorldSpace) continue;

                Undo.RegisterFullObjectHierarchyUndo(canvas.gameObject, "Style In-Game UI");

                var scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler != null)
                {
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920f, 1080f);
                    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                    scaler.matchWidthOrHeight = 0.5f;
                }

                StyleInGameHierarchy(canvas.transform, theme);
                count++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[OutbreakInGameUIStyler] Styled {count} canvases and saved {scenePath}");
        }

        private static void StyleInGameHierarchy(Transform root, OutbreakUITheme theme)
        {
            int b = 0, i = 0, s = 0, p = 0, t = 0;
            // Base UI Kit pass (panels, cards, headers, buttons, inputs, sliders, fonts, neon removal)
            OutbreakLobbyUIStyler.StyleHierarchy(root, theme, ref b, ref i, ref s, ref p, ref t);

            // In-Game specific pass: Health/Stamina bars, Inventory slots, LED timers
            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                if (img == null) continue;
                string n = img.name.ToLowerInvariant();
                string parentName = img.transform.parent != null ? img.transform.parent.name.ToLowerInvariant() : "";

                // Health / Stamina bar frames
                if ((n.Contains("bar") && (n.Contains("frame") || n.Contains("bg") || n.Contains("back"))) ||
                    ((parentName.Contains("health") || parentName.Contains("hp") || parentName.Contains("stamina")) && n == "background"))
                {
                    if (theme.barFrame != null)
                    {
                        img.sprite = theme.barFrame;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                    continue;
                }

                // Health bar fill
                if (n.Contains("fill") && (n.Contains("health") || n.Contains("hp") || parentName.Contains("health") || parentName.Contains("hp")))
                {
                    if (theme.barFillHealth != null)
                    {
                        img.sprite = theme.barFillHealth;
                        img.type = Image.Type.Filled;
                        img.fillMethod = Image.FillMethod.Horizontal;
                        img.color = Color.white;
                    }
                    continue;
                }

                // Stamina / Energy / Fuel bar fill
                if (n.Contains("fill") && (n.Contains("stamina") || n.Contains("energy") || n.Contains("fuel") || n.Contains("sprint") ||
                    parentName.Contains("stamina") || parentName.Contains("energy") || parentName.Contains("fuel")))
                {
                    if (theme.barFillStamina != null)
                    {
                        img.sprite = theme.barFillStamina;
                        img.type = Image.Type.Filled;
                        img.fillMethod = Image.FillMethod.Horizontal;
                        img.color = Color.white;
                    }
                    continue;
                }

                // Inventory / Hotbar slots
                if (n.Contains("slot") && !n.Contains("icon") && !n.Contains("item"))
                {
                    bool isSelected = n.Contains("select") || n.Contains("active") || n.Contains("highlight");
                    Sprite target = isSelected ? theme.slotSelected : theme.slot;
                    if (target != null)
                    {
                        img.sprite = target;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                }
                // Bag indicator button & icon (sprite swap only, no size change)
                if ((n.Contains("bag") || n.Contains("backpack")) && (n.Contains("icon") || n.Contains("img")))
                {
                    if (theme.iconBag != null)
                    {
                        img.sprite = theme.iconBag;
                        img.type = Image.Type.Simple;
                        img.preserveAspect = true;
                        img.color = theme.colorText;
                    }
                }
                else if (n.Contains("bag") && (n.Contains("btn") || n.Contains("button") || n.Contains("bg") || n.Contains("box") || n.Contains("indicator")))
                {
                    if (theme.slot != null)
                    {
                        img.sprite = theme.slot;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                }

                // Alert / Stun / Warning boxes -> UI_Kit_2 alert.png
                string rootName = root.name.ToLowerInvariant();
                if (n.Contains("stun") || n.Contains("alert") || n.Contains("warning") ||
                    rootName.Contains("stun") || parentName.Contains("stun"))
                {
                    if (img.color.a >= 0.05f && theme.alert != null)
                    {
                        img.sprite = theme.alert;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                }
            }

            // Crisp bold condensed font for timers / countdowns (and replace any leftover led_counter-7)
            foreach (var tmp in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (tmp == null) continue;
                string n = tmp.name.ToLowerInvariant();
                bool isLedFont = tmp.font != null && tmp.font.name.ToLowerInvariant().Contains("led_counter");
                if (isLedFont || n.Contains("timer") || n.Contains("countdown") || n.Contains("clock"))
                {
                    if (theme.fontHeading != null) tmp.font = theme.fontHeading;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.color = theme.colorPrimary;
                }
            }
        }

        private static OutbreakUITheme EnsureTheme()
        {
            OutbreakUITheme theme = OutbreakUIKitImporter.CreateOrUpdateThemeAsset();
            if (theme == null || theme.panel == null)
            {
                OutbreakUIKitImporter.ReimportKitAndBuildTheme();
                theme = OutbreakUIKitImporter.CreateOrUpdateThemeAsset();
            }
            return theme;
        }
    }
}
