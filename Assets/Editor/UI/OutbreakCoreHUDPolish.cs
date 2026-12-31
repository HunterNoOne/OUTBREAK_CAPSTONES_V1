using OUTBREAK.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Editor.UI
{
    /// <summary>
    /// Dedicated Phase 2A polisher for Core In-Game HUD (Group 1) in the active Map scene:
    /// - Status HP / Stamina (Panel_StatusCard, InfectedNoiseHUD)
    /// - Task / Objective List (TaskListUI_ScrollView)
    /// - Inventory / Hotbar / Tooltip (InvertoryUi, BagPanel, ToolbarPanel, UI_ItemTooltipPanel)
    /// - Interaction Prompt (InteractionHUD)
    /// - Minimap (MinimapUI)
    /// Preserves 100% of existing references & gameplay logic.
    /// </summary>
    public static class OutbreakCoreHUDPolish
    {
        private const string KitComponentsRoot = "Assets/UI/Kit/Components/";

        [MenuItem("Outbreak/UI Kit/6. Polish Core HUD (Active Map)", false, 6)]
        public static void PolishCoreHUDInActiveScene()
        {
            OutbreakUITheme theme = OutbreakUIKitImporter.CreateOrUpdateThemeAsset();
            if (theme == null || theme.panel == null)
            {
                OutbreakUIKitImporter.ReimportKitAndBuildTheme();
                theme = OutbreakUIKitImporter.CreateOrUpdateThemeAsset();
            }

            Sprite mapPlayer = AssetDatabase.LoadAssetAtPath<Sprite>(KitComponentsRoot + "map_player.png");
            Sprite mapObjective = AssetDatabase.LoadAssetAtPath<Sprite>(KitComponentsRoot + "map_objective.png");
            Sprite mapDoor = AssetDatabase.LoadAssetAtPath<Sprite>(KitComponentsRoot + "map_door.png");

            int touched = 0;
            var allObjects = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (var rt in allObjects)
            {
                if (rt == null) continue;
                string n = rt.name.Trim().ToLowerInvariant();

                // 1. Status Card & Noise HUD
                if (n == "panel_statuscard" || n == "infectednoisehud" || n == "playerconditionhud")
                {
                    Undo.RegisterFullObjectHierarchyUndo(rt.gameObject, "Polish Status HUD");
                    PolishStatusHUD(rt.transform, theme);
                    touched++;
                }
                // 2. Task List
                else if (n == "tasklistui_scrollview" || n == "tasklistpanel" || n == "objectivepanel")
                {
                    Undo.RegisterFullObjectHierarchyUndo(rt.gameObject, "Polish Task List HUD");
                    PolishTaskHUD(rt.transform, theme);
                    touched++;
                }
                // 3. Inventory / Hotbar / Tooltip
                else if (n == "invertoryui" || n == "inventoryui" || n == "bagpanel" ||
                         n == "toolbarpanel" || n == "ui_itemtooltippanel")
                {
                    Undo.RegisterFullObjectHierarchyUndo(rt.gameObject, "Polish Inventory HUD");
                    PolishInventoryHUD(rt.transform, theme);
                    touched++;
                }
                // 4. Interaction HUD
                else if (n == "interactionhud")
                {
                    Undo.RegisterFullObjectHierarchyUndo(rt.gameObject, "Polish Interaction HUD");
                    PolishInteractionHUD(rt.transform, theme);
                    touched++;
                }
                // 5. Minimap
                else if (n.Contains("minimap") && rt.GetComponent<Image>() != null)
                {
                    Undo.RegisterFullObjectHierarchyUndo(rt.gameObject, "Polish Minimap HUD");
                    PolishMinimapHUD(rt.transform, theme, mapPlayer, mapObjective, mapDoor);
                    touched++;
                }
            }

            // 6. Catch-all for any Health/Stamina Sliders & Bars anywhere in the scene
            //    (handles Unity Slider hierarchy: HealthSlider -> Fill Area -> Fill)
            foreach (var slider in Object.FindObjectsByType<Slider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (slider == null) continue;
                string path = GetHierarchyPath(slider.transform).ToLowerInvariant();
                bool isHealth = path.Contains("health") || path.Contains("hp") || path.Contains("blood");
                bool isStamina = path.Contains("stamina") || path.Contains("energy") || path.Contains("sprint") || path.Contains("noise");
                if (!isHealth && !isStamina) continue;

                Undo.RegisterFullObjectHierarchyUndo(slider.gameObject, "Polish Health/Stamina Slider");

                var bg = slider.transform.Find("Background")?.GetComponent<Image>();
                if (bg != null && theme.barFrame != null)
                {
                    bg.sprite = theme.barFrame;
                    bg.type = Image.Type.Sliced;
                    bg.color = Color.white;
                }

                if (slider.fillRect != null)
                {
                    var fillImg = slider.fillRect.GetComponent<Image>();
                    Sprite targetFill = isHealth ? theme.barFillHealth : theme.barFillStamina;
                    if (fillImg != null && targetFill != null)
                    {
                        fillImg.sprite = targetFill;
                        fillImg.type = Image.Type.Sliced;
                        fillImg.color = Color.white;
                    }
                }

                // Also style the immediate container panel with theme.panel
                if (slider.transform.parent != null)
                {
                    var parentImg = slider.transform.parent.GetComponent<Image>();
                    if (parentImg != null && theme.panel != null)
                    {
                        Undo.RecordObject(parentImg, "Polish Vitals Container Panel");
                        parentImg.sprite = theme.panel;
                        parentImg.type = Image.Type.Sliced;
                        parentImg.color = new Color(1f, 1f, 1f, 0.94f);
                    }
                }
                touched++;
            }

            // 7. Also polish Assets/UI/Player/Prefabs/StaminaHUD.prefab directly
            string staminaPrefabPath = "Assets/UI/Player/Prefabs/StaminaHUD.prefab";
            if (System.IO.File.Exists(staminaPrefabPath))
            {
                var prefabRoot = PrefabUtility.LoadPrefabContents(staminaPrefabPath);
                if (prefabRoot != null)
                {
                    try
                    {
                        PolishStatusHUD(prefabRoot.transform, theme);
                        // Also handle any Slider inside StaminaHUD.prefab
                        foreach (var slider in prefabRoot.GetComponentsInChildren<Slider>(true))
                        {
                            string path = GetHierarchyPath(slider.transform).ToLowerInvariant();
                            bool isHealth = path.Contains("health") || path.Contains("hp") || path.Contains("blood");
                            var bg = slider.transform.Find("Background")?.GetComponent<Image>();
                            if (bg != null && theme.barFrame != null)
                            {
                                bg.sprite = theme.barFrame;
                                bg.type = Image.Type.Sliced;
                                bg.color = Color.white;
                            }
                            if (slider.fillRect != null)
                            {
                                var fillImg = slider.fillRect.GetComponent<Image>();
                                Sprite targetFill = isHealth ? theme.barFillHealth : theme.barFillStamina;
                                if (fillImg != null && targetFill != null)
                                {
                                    fillImg.sprite = targetFill;
                                    fillImg.type = Image.Type.Sliced;
                                    fillImg.color = Color.white;
                                }
                            }
                        }
                        PrefabUtility.SaveAsPrefabAsset(prefabRoot, staminaPrefabPath);
                        touched++;
                    }
                    finally
                    {
                        PrefabUtility.UnloadPrefabContents(prefabRoot);
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[OutbreakCoreHUDPolish] Polished {touched} Core HUD roots in '{EditorSceneManager.GetActiveScene().name}'. Press Ctrl+S to save!");
        }

        private static string GetHierarchyPath(Transform t)
        {
            string p = t.name;
            while (t.parent != null)
            {
                t = t.parent;
                p = t.name + "/" + p;
            }
            return p;
        }

        private static void PolishStatusHUD(Transform root, OutbreakUITheme theme)
        {
            ApplyBasePass(root, theme);

            var rootImg = root.GetComponent<Image>();
            if (rootImg != null && theme.panel != null)
            {
                rootImg.sprite = theme.panel;
                rootImg.type = Image.Type.Sliced;
                rootImg.color = new Color(1f, 1f, 1f, 0.94f);
            }

            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                string n = img.name.ToLowerInvariant();
                if (n.Contains("heart") || (n.Contains("health") && n.Contains("icon")))
                {
                    if (theme.iconHeart != null) { img.sprite = theme.iconHeart; img.preserveAspect = true; img.color = theme.colorGood; }
                }
                else if (n.Contains("bolt") || n.Contains("stamina_icon") || (n.Contains("stamina") && n.Contains("icon")))
                {
                    if (theme.iconBolt != null) { img.sprite = theme.iconBolt; img.preserveAspect = true; img.color = theme.colorPrimary; }
                }
                else if (n.Contains("fill") && (n.Contains("hp") || n.Contains("health")))
                {
                    if (theme.barFillHealth != null)
                    {
                        img.sprite = theme.barFillHealth;
                        img.type = Image.Type.Filled;
                        img.fillMethod = Image.FillMethod.Horizontal;
                        img.color = Color.white;
                    }
                }
                else if (n.Contains("fill") && (n.Contains("stam") || n.Contains("energy") || n.Contains("noise")))
                {
                    if (theme.barFillStamina != null)
                    {
                        img.sprite = theme.barFillStamina;
                        img.type = Image.Type.Filled;
                        img.fillMethod = Image.FillMethod.Horizontal;
                        img.color = Color.white;
                    }
                }
                else if (n.Contains("bar") && (n.Contains("bg") || n.Contains("frame") || n.Contains("back")))
                {
                    if (theme.barFrame != null)
                    {
                        img.sprite = theme.barFrame;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                }
            }
        }

        private static void PolishTaskHUD(Transform root, OutbreakUITheme theme)
        {
            ApplyBasePass(root, theme);

            var rootImg = root.GetComponent<Image>();
            if (rootImg != null && theme.panel != null)
            {
                rootImg.sprite = theme.panel;
                rootImg.type = Image.Type.Sliced;
                rootImg.color = new Color(1f, 1f, 1f, 0.92f);
            }

            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                string n = img.name.ToLowerInvariant();
                if (n.Contains("check") || n.Contains("done") || n.Contains("complete"))
                {
                    if (theme.iconCheck != null)
                    {
                        img.sprite = theme.iconCheck;
                        img.preserveAspect = true;
                        img.color = theme.colorGood;
                    }
                }
            }

            foreach (var tmp in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                string n = tmp.name.ToLowerInvariant();
                if (n.Contains("timer") || n.Contains("clock"))
                {
                    if (theme.fontHeading != null) tmp.font = theme.fontHeading;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.color = theme.colorPrimary;
                }
                else if (n.Contains("progress") || n.Contains("count") || n.Contains("subtitle"))
                {
                    tmp.font = theme.fontHeading;
                    tmp.color = theme.colorPrimary;
                }
            }
        }

        private static void PolishInventoryHUD(Transform root, OutbreakUITheme theme)
        {
            ApplyBasePass(root, theme);

            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                string n = img.name.ToLowerInvariant();
                if (n.Contains("tooltip") && theme.panel != null)
                {
                    img.sprite = theme.panel;
                    img.type = Image.Type.Sliced;
                    img.color = new Color(1f, 1f, 1f, 0.96f);
                }
                else if (n.Contains("select") || n.Contains("highlight") || n.Contains("active_border"))
                {
                    if (theme.slotSelected != null)
                    {
                        img.sprite = theme.slotSelected;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                }
                else if (n.Contains("slot") && !n.Contains("icon") && !n.Contains("item"))
                {
                    if (theme.slot != null)
                    {
                        img.sprite = theme.slot;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                }
                else if ((n.Contains("bag") || n.Contains("backpack")) && (n.Contains("icon") || n.Contains("img")))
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
            }
        }

        private static void PolishInteractionHUD(Transform root, OutbreakUITheme theme)
        {
            ApplyBasePass(root, theme);

            var rootImg = root.GetComponent<Image>();
            if (rootImg != null && theme.screen != null)
            {
                rootImg.sprite = theme.screen;
                rootImg.type = Image.Type.Sliced;
                rootImg.color = new Color(1f, 1f, 1f, 0.94f);
            }

            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                if (img.transform == root) continue;
                string n = img.name.ToLowerInvariant();
                if (n.Contains("fill") || n.Contains("progress"))
                {
                    if (theme.barFillStamina != null)
                    {
                        img.sprite = theme.barFillStamina;
                        img.type = Image.Type.Filled;
                        img.fillMethod = Image.FillMethod.Horizontal;
                        img.color = Color.white;
                    }
                }
                else if (n.Contains("key") || n.Contains("hotkey") || n.Contains("keycap"))
                {
                    if (theme.slotSelected != null)
                    {
                        img.sprite = theme.slotSelected;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                }
                else if (n.Contains("bg") || n.Contains("panel") || n.Contains("box") || n.Contains("prompt"))
                {
                    if (img.color.a >= 0.05f && theme.screen != null)
                    {
                        img.sprite = theme.screen;
                        img.type = Image.Type.Sliced;
                        img.color = new Color(1f, 1f, 1f, 0.92f);
                    }
                }
            }

            foreach (var tmp in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (theme.fontHeading != null) tmp.font = theme.fontHeading;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = theme.colorText;
            }
        }

        private static void PolishMinimapHUD(
            Transform root, OutbreakUITheme theme,
            Sprite mapPlayer, Sprite mapObjective, Sprite mapDoor)
        {
            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                string n = img.name.ToLowerInvariant();
                if (n.Contains("frame") || n.Contains("border") || n == "minimapui")
                {
                    if (theme.panel != null)
                    {
                        img.sprite = theme.panel;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                }
                else if (n.Contains("player") && mapPlayer != null)
                {
                    img.sprite = mapPlayer;
                    img.preserveAspect = true;
                    img.color = Color.white;
                }
                else if ((n.Contains("objective") || n.Contains("task") || n.Contains("target")) && mapObjective != null)
                {
                    img.sprite = mapObjective;
                    img.preserveAspect = true;
                    img.color = Color.white;
                }
                else if (n.Contains("door") && mapDoor != null)
                {
                    img.sprite = mapDoor;
                    img.preserveAspect = true;
                    img.color = Color.white;
                }
            }
        }

        private static void ApplyBasePass(Transform root, OutbreakUITheme theme)
        {
            int b = 0, i = 0, s = 0, p = 0, t = 0;
            OutbreakLobbyUIStyler.StyleHierarchy(root, theme, ref b, ref i, ref s, ref p, ref t);
        }
    }
}
