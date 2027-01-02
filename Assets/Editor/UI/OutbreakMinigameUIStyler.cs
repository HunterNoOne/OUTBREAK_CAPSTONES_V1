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

        [MenuItem("Outbreak/UI Kit/12. Style WireCanvas (UI_Kit_4)", false, 12)]
        public static void StyleWireCanvas()
        {
            OutbreakUITheme theme = OutbreakUIKitImporter.CreateOrUpdateThemeAsset();
            if (theme == null || theme.panel == null)
            {
                OutbreakUIKitImporter.ReimportKitAndBuildTheme();
                theme = OutbreakUIKitImporter.CreateOrUpdateThemeAsset();
            }

            const string wirePrefabPath = "Assets/UI/WireCanvas.prefab";
            int updated = 0;

            // 1. Style Assets/UI/WireCanvas.prefab directly
            if (System.IO.File.Exists(wirePrefabPath))
            {
                var prefabRoot = PrefabUtility.LoadPrefabContents(wirePrefabPath);
                if (prefabRoot != null)
                {
                    try
                    {
                        var wireUI = prefabRoot.GetComponentInChildren<Outbreak.WireTask.WireTaskUI>(true);
                        if (wireUI != null)
                        {
                            ApplyWireKit4(wireUI, theme);
                            PrefabUtility.SaveAsPrefabAsset(prefabRoot, wirePrefabPath);
                            updated++;
                        }
                    }
                    finally
                    {
                        PrefabUtility.UnloadPrefabContents(prefabRoot);
                    }
                }
            }

            // 2. Also style any WireTaskUI instance in the active scene
            var sceneWireUI = Object.FindFirstObjectByType<Outbreak.WireTask.WireTaskUI>(FindObjectsInactive.Include);
            if (sceneWireUI != null)
            {
                Undo.RegisterFullObjectHierarchyUndo(sceneWireUI.gameObject, "Style WireCanvas (UI_Kit_4)");
                ApplyWireKit4(sceneWireUI, theme);
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                updated++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[OutbreakMinigameUIStyler] Styled WireCanvas (UI_Kit_4) on {updated} target(s) (Prefab + Scene)!");
        }

        private static void ApplyWireKit4(Outbreak.WireTask.WireTaskUI wireUI, OutbreakUITheme theme)
        {
            const string wireKit = "Assets/UI/Kit/Wire/";
            Sprite sprEbox   = AssetDatabase.LoadAssetAtPath<Sprite>(wireKit + "ebox_panel.png");
            Sprite sprBody   = AssetDatabase.LoadAssetAtPath<Sprite>(wireKit + "cable_body.png");
            Sprite sprSleeve = AssetDatabase.LoadAssetAtPath<Sprite>(wireKit + "cable_sleeve.png");
            Sprite sprCopper = AssetDatabase.LoadAssetAtPath<Sprite>(wireKit + "cable_copper.png");

            var so = new SerializedObject(wireUI);
            var wirePanelObj = so.FindProperty("wirePanel")?.objectReferenceValue as GameObject;
            var completedObj = so.FindProperty("completedPanel")?.objectReferenceValue as GameObject;
            var closeBtn     = so.FindProperty("closeButton")?.objectReferenceValue as Button;
            var titleTmp     = so.FindProperty("titleText")?.objectReferenceValue as TextMeshProUGUI;

            // Remove legacy neon outlines
            foreach (var outline in wireUI.GetComponentsInChildren<Outline>(true))
                Object.DestroyImmediate(outline);

            // 0. Standardize WireCanvas CanvasScaler to 1920x1080 (Match 0.5) so it never blows up
            var scaler = wireUI.GetComponentInParent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
            }

            // 1. Main electrical box panel -> ebox_panel.png (centered 920x640, never stretched full screen)
            if (wirePanelObj != null && sprEbox != null)
            {
                var rt = wirePanelObj.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = Vector2.zero;
                    rt.sizeDelta = new Vector2(1180f, 760f);
                }

                var img = wirePanelObj.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = sprEbox;
                    img.type = Image.Type.Simple;
                    img.preserveAspect = false;
                    img.color = Color.white;
                }
            }

            // 2. Completed overlay panel -> theme.panel
            if (completedObj != null && theme.panel != null)
            {
                var img = completedObj.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = theme.panel;
                    img.type = Image.Type.Sliced;
                    img.color = Color.white;
                }
            }

            // 3. Close button -> clean X icon (btn_close)
            if (closeBtn != null && theme.btnClose != null)
            {
                var img = closeBtn.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = theme.btnClose;
                    img.type = Image.Type.Simple;
                    img.preserveAspect = true;
                    img.color = Color.white;
                }
                foreach (var t in closeBtn.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    t.text = "";
                    t.gameObject.SetActive(false);
                }
            }

            // 4. Hide redundant legacy backgrounds (InsideBox BG, E-Box BG) & style sleeves/lines cleanly
            foreach (var img in wireUI.GetComponentsInChildren<Image>(true))
            {
                if (img == null) continue;
                if (wirePanelObj != null && img.gameObject == wirePanelObj) continue;
                if (completedObj != null && img.gameObject == completedObj) continue;
                if (closeBtn != null && img.gameObject == closeBtn.gameObject) continue;

                string n = img.name.ToLowerInvariant();

                // DimBackground -> clean dark overlay, NOT ebox_panel
                if (n.Contains("dimbackground"))
                {
                    img.sprite = null;
                    img.color = new Color32(0x14, 0x17, 0x1A, 0xCC);
                    continue;
                }

                // Hide redundant legacy tangled-wire photo & old white box
                if (n.Contains("insidebox") || n.Contains("e-box"))
                {
                    img.gameObject.SetActive(false);
                    continue;
                }

                if ((n.Contains("copper") || n.Contains("tip") || n.Contains("pin")) && sprCopper != null)
                {
                    img.sprite = sprCopper;
                    img.type = Image.Type.Simple;
                    img.preserveAspect = true;
                    img.color = Color.white;
                }
                else if ((n.Contains("endpoint") || n.Contains("socket") || n.Contains("sleeve") || n.Contains("connector")) && sprSleeve != null)
                {
                    img.sprite = sprSleeve;
                    img.type = Image.Type.Simple;
                    img.preserveAspect = false;
                    img.color = GetWireColorFromName(n, img.color);

                    // Sleek proportions matching target design on 1920x1080
                    var rt = img.rectTransform;
                    rt.sizeDelta = new Vector2(120f, 66f);

                    // Add copper tip sticking inward (right side for Endpoint, left side for Socket)
                    if (sprCopper != null && (n.Contains("endpoint") || n.Contains("socket")))
                    {
                        bool isLeft = n.Contains("endpoint");
                        Transform tipT = img.transform.Find("CopperTip");
                        GameObject tipGo = tipT != null ? tipT.gameObject : new GameObject("CopperTip", typeof(RectTransform), typeof(Image));
                        tipGo.transform.SetParent(img.transform, false);
                        var tipRt = tipGo.GetComponent<RectTransform>();
                        tipRt.anchorMin = isLeft ? new Vector2(1f, 0.5f) : new Vector2(0f, 0.5f);
                        tipRt.anchorMax = tipRt.anchorMin;
                        tipRt.pivot = isLeft ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
                        tipRt.anchoredPosition = Vector2.zero;
                        tipRt.sizeDelta = new Vector2(32f, 42f);

                        var tipImg = tipGo.GetComponent<Image>();
                        tipImg.sprite = sprCopper;
                        tipImg.type = Image.Type.Simple;
                        tipImg.color = Color.white;
                        tipImg.raycastTarget = false;
                    }
                }
                else if ((n.Contains("dragline") || n.Contains("cable") || n.Contains("wire") || n.Contains("line")) && sprBody != null)
                {
                    img.sprite = sprBody;
                    img.type = Image.Type.Sliced;
                    if (img.transform.parent != null)
                        img.color = GetWireColorFromName(img.transform.parent.name.ToLowerInvariant(), img.color);
                }
            }

            // 4b. Space LeftSide / RightSide VerticalLayoutGroups neatly below top hazard stripe
            foreach (var vlg in wireUI.GetComponentsInChildren<VerticalLayoutGroup>(true))
            {
                string vn = vlg.name.ToLowerInvariant();
                if (vn.Contains("leftside") || vn.Contains("rightside"))
                {
                    vlg.padding = new RectOffset(0, 0, 96, 36);
                    vlg.spacing = 38f;
                    vlg.childAlignment = TextAnchor.MiddleCenter;
                    vlg.childControlHeight = false;
                    vlg.childForceExpandHeight = false;
                }
            }

            // 4c. Set serialized color fields on WireConnector & WireSocket so they stay colored in Play Mode!
            foreach (var conn in wireUI.GetComponentsInChildren<Outbreak.WireTask.WireConnector>(true))
            {
                Color c = GetWireColorFromName(conn.name.ToLowerInvariant(), Color.white);
                var cso = new SerializedObject(conn);
                SetColorProp(cso, "normalColor", c);
                SetColorProp(cso, "hoverColor", Color.Lerp(c, Color.white, 0.2f));
                SetColorProp(cso, "draggingColor", Color.Lerp(c, Color.white, 0.25f));
                SetColorProp(cso, "connectedColor", c);
                SetColorProp(cso, "dragLineColor", c);
                cso.ApplyModifiedPropertiesWithoutUndo();
            }
            foreach (var sock in wireUI.GetComponentsInChildren<Outbreak.WireTask.WireSocket>(true))
            {
                Color c = GetWireColorFromName(sock.name.ToLowerInvariant(), Color.white);
                var sso = new SerializedObject(sock);
                SetColorProp(sso, "normalColor", c);
                SetColorProp(sso, "connectedColor", c);
                sso.ApplyModifiedPropertiesWithoutUndo();
            }

            // 5. Typography
            foreach (var tmp in wireUI.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (tmp == null) continue;
                if (closeBtn != null && tmp.transform.IsChildOf(closeBtn.transform)) continue;

                if (tmp == titleTmp)
                {
                    tmp.font = theme.fontHeading;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.fontSize = 36f;
                    tmp.color = theme.colorPrimary;
                }
                else
                {
                    tmp.font = theme.fontBody;
                    tmp.color = theme.colorText;
                }
            }
        }

        private static void SetColorProp(SerializedObject so, string propName, Color value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null && prop.propertyType == SerializedPropertyType.Color)
                prop.colorValue = value;
        }

        private static Color GetWireColorFromName(string lowerName, Color fallback)
        {
            if (lowerName.Contains("red"))    return new Color32(0xD9, 0x41, 0x36, 0xFF);
            if (lowerName.Contains("yellow")) return new Color32(0xE0, 0xA8, 0x2E, 0xFF);
            if (lowerName.Contains("blue"))   return new Color32(0x3B, 0x82, 0xC4, 0xFF);
            if (lowerName.Contains("orange")) return new Color32(0xE0, 0x7A, 0x2E, 0xFF);
            if (lowerName.Contains("green"))  return new Color32(0x5B, 0xAA, 0x5A, 0xFF);
            return fallback;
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
