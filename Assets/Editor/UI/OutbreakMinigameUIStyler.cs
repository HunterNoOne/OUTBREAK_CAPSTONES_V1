using OUTBREAK.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Editor.UI
{
    /// <summary>
    /// Phase 2B / Group 2 Minigame UI Kit Styler:
    /// Styles CircuitMinigameCanvas, GeneratorPuzzleUI_Canvas, ChemicalTaskUI, and CraftingUI
    /// in the active Map scene using UI_Kit + UI_Kit_2 sprites (panel, header, screen, tile,
    /// slider_*, led_*, btn_*). Never alters RectTransform sizes or gameplay logic.
    /// </summary>
    public static class OutbreakMinigameUIStyler
    {
        [MenuItem("Outbreak/UI Kit/7. Style Minigames (Active Map)", false, 7)]
        public static void StyleMinigamesInActiveScene()
        {
            OutbreakUITheme theme = OutbreakUIKitImporter.CreateOrUpdateThemeAsset();
            if (theme == null || theme.panel == null)
            {
                OutbreakUIKitImporter.ReimportKitAndBuildTheme();
                theme = OutbreakUIKitImporter.CreateOrUpdateThemeAsset();
            }

            int touched = 0;
            var allObjects = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (var rt in allObjects)
            {
                if (rt == null) continue;
                string n = rt.name.Trim().ToLowerInvariant();

                if (n == "circuitminigamecanvas" || n == "maincircuitpanel" ||
                    n == "generatorpuzzleui_canvas" || n == "panel_generatorpuzzle" ||
                    n == "chemicaltaskui" || n == "craftingui")
                {
                    Undo.RegisterFullObjectHierarchyUndo(rt.gameObject, "Style Minigame UI");
                    StyleMinigameRoot(rt.transform, theme);
                    touched++;
                }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[OutbreakMinigameUIStyler] Styled {touched} Minigame UI roots in '{EditorSceneManager.GetActiveScene().name}'. Press Ctrl+S to save!");
        }

        [MenuItem("Outbreak/UI Kit/8. Polish CircuitMinigameCanvas (Active Map)", false, 8)]
        public static void PolishCircuitMinigameCanvas()
        {
            OutbreakUITheme theme = OutbreakUIKitImporter.CreateOrUpdateThemeAsset();
            if (theme == null || theme.panel == null)
            {
                OutbreakUIKitImporter.ReimportKitAndBuildTheme();
                theme = OutbreakUIKitImporter.CreateOrUpdateThemeAsset();
            }

            GameObject circuitCanvas = GameObject.Find("CircuitMinigameCanvas");
            if (circuitCanvas == null)
            {
                Debug.LogWarning("[OutbreakMinigameUIStyler] CircuitMinigameCanvas not found in active scene!");
                return;
            }

            Undo.RegisterFullObjectHierarchyUndo(circuitCanvas, "Polish CircuitMinigameCanvas");
            StyleMinigameRoot(circuitCanvas.transform, theme);

            // Specific polish for CircuitMinigameCanvas layout & visual quirks
            foreach (var img in circuitCanvas.GetComponentsInChildren<Image>(true))
            {
                if (img == null) continue;
                string n = img.name.ToLowerInvariant();

                // Voltage & Target readout cards -> recessed screen.png (cleaner than riveted panel)
                if (n.Contains("voltage") || n.Contains("target"))
                {
                    if (theme.screen != null && img.color.a >= 0.05f)
                    {
                        img.sprite = theme.screen;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                }
                // Fix stray dot/led sitting behind "ROUND 1 / 3" text
                else if (n.Contains("round") && img.sprite == theme.ledOff)
                {
                    img.sprite = theme.screen;
                    img.type = Image.Type.Sliced;
                    img.color = Color.white;
                }
                // Fix grid cell background -> tile.png
                else if ((n.Contains("cell") || n.Contains("slot")) && !n.Contains("wire") && !n.Contains("pipe") && !n.Contains("icon"))
                {
                    if (theme.tile != null)
                    {
                        img.sprite = theme.tile;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                }
            }

            // Recolor all blue/cyan hint & label texts to warm palette
            foreach (var tmp in circuitCanvas.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (tmp == null) continue;
                string n = tmp.name.ToLowerInvariant();
                string txt = (tmp.text ?? "").ToLowerInvariant();

                if (txt.Contains("round") || n.Contains("round"))
                {
                    tmp.font = theme.fontHeading;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.color = theme.colorPrimary;
                }
                else if (txt.Contains("select part") || txt.Contains("left click") || txt.Contains("right click") || n.Contains("hint") || n.Contains("instruction"))
                {
                    tmp.font = theme.fontBody;
                    tmp.color = theme.colorTextMuted;
                }
                else if (txt.Contains("voltage") && !txt.Contains("incorrect"))
                {
                    tmp.font = theme.fontHeading;
                    tmp.color = theme.colorTextMuted;
                }
                else if (txt.Contains("incorrect") || txt.Contains("error") || txt.Contains("overload"))
                {
                    tmp.font = theme.fontHeading;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.color = theme.colorDanger;
                }
                else if (tmp.color.r < 0.35f && tmp.color.b > 0.65f)
                {
                    tmp.color = theme.colorText;
                }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[OutbreakMinigameUIStyler] Polished CircuitMinigameCanvas! Press Ctrl+S to save.");
        }

        [MenuItem("Outbreak/UI Kit/9. Polish ChemicalTaskUI (Prefab & Scene)", false, 9)]
        public static void PolishChemicalTaskUI()
        {
            OutbreakUITheme theme = OutbreakUIKitImporter.CreateOrUpdateThemeAsset();
            if (theme == null || theme.panel == null)
            {
                OutbreakUIKitImporter.ReimportKitAndBuildTheme();
                theme = OutbreakUIKitImporter.CreateOrUpdateThemeAsset();
            }

            // 1. Polish Prefab at Assets/Resources/UI/ChemicalTaskUI.prefab
            string prefabPath = "Assets/Resources/UI/ChemicalTaskUI.prefab";
            if (System.IO.File.Exists(prefabPath))
            {
                var prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
                if (prefabRoot != null)
                {
                    try
                    {
                        ApplyChemicalTaskTheme(prefabRoot.transform, theme);
                        PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                    }
                    finally
                    {
                        PrefabUtility.UnloadPrefabContents(prefabRoot);
                    }
                }
            }

            // 2. Also polish any ChemicalTaskUI instance in the active scene
            foreach (var rt in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (rt != null && rt.name.ToLowerInvariant().Contains("chemicaltaskui"))
                {
                    Undo.RegisterFullObjectHierarchyUndo(rt.gameObject, "Polish ChemicalTaskUI");
                    ApplyChemicalTaskTheme(rt.transform, theme);
                }
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[OutbreakMinigameUIStyler] Polished ChemicalTaskUI (Prefab & Scene)! Press Ctrl+S to save.");
        }

        [MenuItem("Outbreak/UI Kit/10. Style FormulaOverlayMinigame (Editor Only)", false, 10)]
        public static void StyleFormulaOverlayMinigame()
        {
            OutbreakUITheme theme = OutbreakUIKitImporter.CreateOrUpdateThemeAsset();
            if (theme == null || theme.panel == null)
            {
                OutbreakUIKitImporter.ReimportKitAndBuildTheme();
                theme = OutbreakUIKitImporter.CreateOrUpdateThemeAsset();
            }

            var comp = Object.FindFirstObjectByType<Outbreak.UI.FormulaOverlayMinigameUI>(FindObjectsInactive.Include);
            if (comp == null)
            {
                Debug.LogWarning("[OutbreakMinigameUIStyler] FormulaOverlayMinigameUI not found in active scene!");
                return;
            }

            Undo.RegisterFullObjectHierarchyUndo(comp.gameObject, "Style FormulaOverlayMinigame");
            StyleMinigameRoot(comp.transform, theme);

            // Apply dedicated UI_Kit_3 sprites from Assets/UI/Kit/Formula/
            const string formulaKit = "Assets/UI/Kit/Formula/";
            Sprite sprFrame  = AssetDatabase.LoadAssetAtPath<Sprite>(formulaKit + "terminal_frame.png");
            Sprite sprLayer1 = AssetDatabase.LoadAssetAtPath<Sprite>(formulaKit + "layer_1.png");
            Sprite sprLayer2 = AssetDatabase.LoadAssetAtPath<Sprite>(formulaKit + "layer_2.png");
            Sprite sprLayer3 = AssetDatabase.LoadAssetAtPath<Sprite>(formulaKit + "layer_3.png");

            var so = new SerializedObject(comp);
            var rootObj   = so.FindProperty("rootPanel")?.objectReferenceValue as GameObject;
            var layer1Obj = so.FindProperty("layer1Panel")?.objectReferenceValue as GameObject;
            var layer2Rt  = so.FindProperty("layer2Rect")?.objectReferenceValue as RectTransform;
            var layer3Rt  = so.FindProperty("layer3Rect")?.objectReferenceValue as RectTransform;

            if (rootObj != null && sprFrame != null)
            {
                var img = rootObj.GetComponent<Image>();
                if (img != null) { img.sprite = sprFrame; img.type = Image.Type.Sliced; img.color = Color.white; }
            }
            if (layer1Obj != null && sprLayer1 != null)
            {
                var img = layer1Obj.GetComponent<Image>();
                if (img != null) { img.sprite = sprLayer1; img.type = Image.Type.Simple; img.color = Color.white; }
            }
            if (layer2Rt != null && sprLayer2 != null)
            {
                var img = layer2Rt.GetComponent<Image>();
                if (img != null) { img.sprite = sprLayer2; img.type = Image.Type.Simple; img.color = Color.white; }
            }
            if (layer3Rt != null && sprLayer3 != null)
            {
                var img = layer3Rt.GetComponent<Image>();
                if (img != null) { img.sprite = sprLayer3; img.type = Image.Type.Simple; img.color = Color.white; }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = comp.gameObject;
            Debug.Log("[OutbreakMinigameUIStyler] Styled FormulaOverlayMinigame with UI_Kit_3 in Editor! Press Ctrl+S.");
        }

        private static void ApplyChemicalTaskTheme(Transform root, OutbreakUITheme theme)
        {
            // 1. Style all Buttons cleanly first
            foreach (var btn in root.GetComponentsInChildren<Button>(true))
            {
                if (btn == null) continue;
                var img = btn.GetComponent<Image>();
                if (img == null) continue;

                string n = btn.name.ToLowerInvariant();
                string lbl = btn.GetComponentInChildren<TextMeshProUGUI>(true)?.text?.ToLowerInvariant() ?? "";

                // Skip Vial clickable surfaces so liquid fill stays intact
                if (n.Contains("vial") && !n.Contains("reset") && !n.Contains("insert"))
                    continue;

                if (n.Contains("close") || lbl.Contains("close"))
                {
                    theme.ApplyDangerButton(btn, img);
                    foreach (var t in btn.GetComponentsInChildren<TextMeshProUGUI>(true))
                    {
                        t.gameObject.SetActive(true);
                        if (string.IsNullOrWhiteSpace(t.text)) t.text = "CLOSE (ESC)";
                        t.font = theme.fontHeading;
                        t.fontStyle = FontStyles.Bold;
                        t.color = theme.colorText;
                    }
                }
                else if (n.Contains("reset") || lbl.Contains("reset"))
                {
                    theme.ApplyNormalButton(btn, img);
                    foreach (var t in btn.GetComponentsInChildren<TextMeshProUGUI>(true))
                    {
                        t.font = theme.fontHeading;
                        t.fontStyle = FontStyles.Bold;
                        t.color = theme.colorText;
                    }
                }
                else
                {
                    theme.ApplyPrimaryButton(btn, img);
                    foreach (var t in btn.GetComponentsInChildren<TextMeshProUGUI>(true))
                    {
                        t.font = theme.fontHeading;
                        t.fontStyle = FontStyles.Bold;
                        t.color = theme.colorTextDark;
                    }
                }
            }

            // 2. Replace bright cream/white paper cards with dark slate UI_Kit surfaces
            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                if (img == null) continue;
                if (img.GetComponent<Button>() != null) continue;
                string n = img.name.ToLowerInvariant();

                // Skip liquid fills inside vials
                if (n.Contains("liquid") || n.Contains("fill")) continue;

                // Outer main panel -> panel.png
                if (n.Contains("mainpanel") || n.Contains("rootpanel") || n == "panel" || n.Contains("bg_panel"))
                {
                    if (theme.panel != null)
                    {
                        img.sprite = theme.panel;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                    continue;
                }

                // Bright cream/beige/white boxes (r > 0.7 && g > 0.7 && b > 0.6) -> dark screen.png or card.png
                if (img.color.a > 0.5f && img.color.r > 0.7f && img.color.g > 0.7f && img.color.b > 0.6f)
                {
                    Sprite target = (n.Contains("clue") || n.Contains("fragment") || n.Contains("note"))
                        ? theme.screen
                        : theme.card;
                    if (target != null)
                    {
                        img.sprite = target;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                }
            }

            // 3. Fix all dark/unreadable texts on dark backgrounds
            foreach (var tmp in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (tmp == null) continue;
                if (tmp.GetComponentInParent<Button>() != null) continue;

                string n = tmp.name.ToLowerInvariant();
                string txt = (tmp.text ?? "").ToLowerInvariant();

                if (n.Contains("title") || txt.Contains("mg4") || txt.Contains("puzzle"))
                {
                    tmp.font = theme.fontHeading;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.color = theme.colorPrimary;
                }
                else if (txt.Contains("step ") || n.Contains("status") || n.Contains("step"))
                {
                    tmp.font = theme.fontHeading;
                    tmp.color = theme.colorText;
                }
                else
                {
                    tmp.font = theme.fontBody;
                    // Any dark ink text (from old light theme) -> warm off-white #E8E4D8
                    if (tmp.color.r < 0.55f && tmp.color.g < 0.55f && tmp.color.b < 0.55f)
                    {
                        tmp.color = theme.colorText;
                    }
                }
            }
        }

        private static void StyleMinigameRoot(Transform root, OutbreakUITheme theme)
        {
            int b = 0, i = 0, s = 0, p = 0, t = 0;
            OutbreakLobbyUIStyler.StyleHierarchy(root, theme, ref b, ref i, ref s, ref p, ref t);

            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                if (img == null) continue;
                string n = img.name.ToLowerInvariant();

                // Oscilloscope / Meter / Display / Board / Grid screens -> UI_Kit_2 screen.png
                if (n.Contains("oscilloscope") || n.Contains("meter") || n.Contains("display") ||
                    n.Contains("screen") || n.Contains("board") || n.Contains("grid"))
                {
                    if (theme.screen != null && img.color.a >= 0.05f)
                    {
                        img.sprite = theme.screen;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                    continue;
                }

                // Circuit grid cells / tiles -> UI_Kit_2 tile.png
                if ((n.Contains("tile") || n.Contains("cell") || n.Contains("node_bg")) && !n.Contains("pipe") && !n.Contains("wire"))
                {
                    if (theme.tile != null)
                    {
                        img.sprite = theme.tile;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                    continue;
                }

                // LED status indicators -> UI_Kit_2 led_off / led_on / led_error
                if (n.Contains("led") || n.Contains("indicator") || n.Contains("status_dot"))
                {
                    Sprite led = n.Contains("error") || n.Contains("fail") ? theme.ledError
                               : n.Contains("on") || n.Contains("active") ? theme.ledOn
                               : theme.ledOff;
                    if (led != null)
                    {
                        img.sprite = led;
                        img.type = Image.Type.Simple;
                        img.preserveAspect = true;
                        img.color = Color.white;
                    }
                    continue;
                }

                // Close buttons: keep clean X icon (btn_close) and hide "[ESC] CLOSE" text
                var btn = img.GetComponent<Button>();
                if (btn != null && n.Contains("close"))
                {
                    if (theme.btnClose != null)
                    {
                        img.sprite = theme.btnClose;
                        img.type = Image.Type.Simple;
                        img.preserveAspect = true;
                        img.color = Color.white;
                        btn.transition = Selectable.Transition.ColorTint;
                    }
                    foreach (var lbl in btn.GetComponentsInChildren<TextMeshProUGUI>(true))
                    {
                        lbl.text = "";
                        lbl.gameObject.SetActive(false);
                    }
                    continue;
                }

                // Plus / Minus / Next / Prev icon buttons
                if (btn != null)
                {
                    if (n.Contains("plus") || n.Contains("inc") || n.Contains("add"))
                    {
                        if (theme.btnPlus != null) { img.sprite = theme.btnPlus; img.type = Image.Type.Simple; img.preserveAspect = true; img.color = Color.white; }
                    }
                    else if (n.Contains("minus") || n.Contains("dec") || n.Contains("sub"))
                    {
                        if (theme.btnMinus != null) { img.sprite = theme.btnMinus; img.type = Image.Type.Simple; img.preserveAspect = true; img.color = Color.white; }
                    }
                    else if (n.Contains("next"))
                    {
                        if (theme.btnNext != null) { img.sprite = theme.btnNext; img.type = Image.Type.Simple; img.preserveAspect = true; img.color = Color.white; }
                    }
                    else if (n.Contains("prev"))
                    {
                        if (theme.btnPrev != null) { img.sprite = theme.btnPrev; img.type = Image.Type.Simple; img.preserveAspect = true; img.color = Color.white; }
                    }
                }
            }

            // Refresh all PipeTile components so they immediately display UI_Kit_2 pipe_* sprites in Editor
            foreach (var pipe in root.GetComponentsInChildren<Outbreak.Interaction.GeneratorPuzzle.PipeTile>(true))
            {
                if (pipe != null)
                {
                    pipe.UpdateVisual();
                    EditorUtility.SetDirty(pipe);
                }
            }

            // Ensure no leftover dot-matrix led_counter-7 fonts or bright cyan/blue headings
            foreach (var tmp in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (tmp == null) continue;
                bool isLedFont = tmp.font != null && tmp.font.name.ToLowerInvariant().Contains("led_counter");
                bool isBlueCyan = tmp.color.r < 0.35f && tmp.color.b > 0.7f;
                if (isLedFont || isBlueCyan)
                {
                    if (theme.fontHeading != null) tmp.font = theme.fontHeading;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.color = theme.colorPrimary;
                }
            }
        }
    }
}
