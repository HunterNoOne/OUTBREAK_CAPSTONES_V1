using System;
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
    /// Applies the OUTBREAK UI_Kit / UI_Kit_2 visual system (OutbreakUITheme) across the entire
    /// Lobby scene (Trieu_Lobby_V3.unity) and Panel_MainMenu.prefab without breaking any
    /// existing Photon, Backend, Shop, CharacterSelect, Settings, or QuizReview references.
    /// </summary>
    public static class OutbreakLobbyUIStyler
    {
        private const string LobbyScenePath = "Assets/Scenes/Trieu/V3/Trieu_Lobby_V3.unity";
        private const string MainMenuPrefabPath = "Assets/Prefabs/UI/Panel_MainMenu.prefab";

        [MenuItem("Outbreak/UI Kit/3. Style Lobby UI (Trieu_Lobby_V3)", false, 3)]
        public static void StyleLobbyScene()
        {
            OutbreakUITheme theme = OutbreakUIKitImporter.CreateOrUpdateThemeAsset();
            if (theme == null || theme.panel == null)
            {
                OutbreakUIKitImporter.ReimportKitAndBuildTheme();
                theme = OutbreakUIKitImporter.CreateOrUpdateThemeAsset();
            }

            var activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.path != LobbyScenePath && File.Exists(LobbyScenePath))
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    EditorSceneManager.OpenScene(LobbyScenePath);
                }
            }

            int styledCanvases = 0;
            int styledButtons = 0;
            int styledInputs = 0;
            int styledSliders = 0;
            int styledPanels = 0;
            int styledTexts = 0;

            var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var canvas in canvases)
            {
                if (canvas == null) continue;
                // Skip WorldSpace 3D canvases (e.g., player overhead nicknames)
                if (canvas.renderMode == RenderMode.WorldSpace) continue;

                Undo.RegisterFullObjectHierarchyUndo(canvas.gameObject, "Style Lobby UI with OutbreakUITheme");

                var scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler != null)
                {
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920f, 1080f);
                    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                    scaler.matchWidthOrHeight = 0.5f;
                }

                StyleHierarchy(canvas.transform, theme,
                    ref styledButtons, ref styledInputs, ref styledSliders, ref styledPanels, ref styledTexts);
                styledCanvases++;
            }

            // Also update Panel_MainMenu.prefab if it exists
            UpdateMainMenuPrefab(theme);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[OutbreakLobbyUIStyler] Styled {styledCanvases} canvases: " +
                      $"{styledPanels} panels, {styledButtons} buttons, {styledInputs} inputs, " +
                      $"{styledSliders} sliders, {styledTexts} texts.");
        }

        private static void UpdateMainMenuPrefab(OutbreakUITheme theme)
        {
            if (!File.Exists(MainMenuPrefabPath)) return;

            var prefabRoot = PrefabUtility.LoadPrefabContents(MainMenuPrefabPath);
            if (prefabRoot == null) return;

            try
            {
                int b = 0, i = 0, s = 0, p = 0, t = 0;
                StyleHierarchy(prefabRoot.transform, theme, ref b, ref i, ref s, ref p, ref t);
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, MainMenuPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        public static void StyleHierarchy(
            Transform root, OutbreakUITheme theme,
            ref int styledButtons, ref int styledInputs, ref int styledSliders,
            ref int styledPanels, ref int styledTexts)
        {
            // 1. Style Sliders first
            foreach (var slider in root.GetComponentsInChildren<Slider>(true))
            {
                StyleSlider(slider, theme);
                styledSliders++;
            }

            // 2. Style TMP_InputFields
            foreach (var input in root.GetComponentsInChildren<TMP_InputField>(true))
            {
                StyleInputField(input, theme);
                styledInputs++;
            }

            // 3. Style Buttons
            foreach (var btn in root.GetComponentsInChildren<Button>(true))
            {
                StyleButton(btn, theme);
                styledButtons++;
            }

            // 4. Remove legacy Glow / Pulse / Halo / Neon overlay objects on buttons & panels
            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                if (img == null) continue;
                string n = img.name.ToLowerInvariant();
                if (n.Contains("glow") || n.Contains("halo") || n.Contains("aura") ||
                    n.Contains("neon") || n.Contains("pulse_ring") || n.Contains("outer_ring"))
                {
                    img.gameObject.SetActive(false);
                    continue;
                }

                // Swap old coin icon to UI_Kit icon_coin
                if ((n.Contains("coin") && n.Contains("icon")) || n == "icon_coin" || n == "coinicon")
                {
                    if (theme.iconCoin != null)
                    {
                        img.sprite = theme.iconCoin;
                        img.type = Image.Type.Simple;
                        img.preserveAspect = true;
                        img.color = Color.white;
                    }
                    continue;
                }

                // Recolor any remaining neon-cyan icons (e.g., edit pencil) to warm amber
                if (IsNeonCyan(img.color))
                {
                    img.color = theme.colorPrimary;
                }

                if (StyleSurfaceImage(img, theme))
                    styledPanels++;
            }

            // 5. Style Typography (TMP_Text)
            foreach (var tmp in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                StyleText(tmp, theme);
                styledTexts++;
            }
        }

        private static void StyleSlider(Slider slider, OutbreakUITheme theme)
        {
            if (slider == null) return;

            var bg = slider.transform.Find("Background")?.GetComponent<Image>();
            if (bg != null && theme.sliderTrack != null)
            {
                bg.sprite = theme.sliderTrack;
                bg.type = Image.Type.Sliced;
                bg.color = Color.white;
            }

            if (slider.fillRect != null)
            {
                var fillImg = slider.fillRect.GetComponent<Image>();
                if (fillImg != null && theme.sliderFill != null)
                {
                    fillImg.sprite = theme.sliderFill;
                    fillImg.type = Image.Type.Sliced;
                    fillImg.color = Color.white;
                }
            }

            if (slider.handleRect != null)
            {
                var handleImg = slider.handleRect.GetComponent<Image>();
                if (handleImg != null && theme.sliderHandle != null)
                {
                    handleImg.sprite = theme.sliderHandle;
                    handleImg.type = Image.Type.Simple;
                    handleImg.preserveAspect = true;
                    handleImg.color = Color.white;
                }
            }
        }

        private static void StyleInputField(TMP_InputField input, OutbreakUITheme theme)
        {
            if (input == null) return;

            var bg = input.GetComponent<Image>();
            if (bg != null && theme.screen != null)
            {
                bg.sprite = theme.screen;
                bg.type = Image.Type.Sliced;
                bg.color = Color.white;
            }

            RemoveNeonEffects(input.gameObject);

            if (input.textComponent != null)
            {
                input.textComponent.font = theme.fontBody;
                input.textComponent.color = theme.colorText;
            }

            if (input.placeholder is TextMeshProUGUI ph)
            {
                ph.font = theme.fontBody;
                ph.color = theme.colorTextMuted;
            }

            input.caretColor = theme.colorPrimary;
            input.selectionColor = new Color(theme.colorPrimary.r, theme.colorPrimary.g, theme.colorPrimary.b, 0.35f);
        }

        private static void StyleButton(Button btn, OutbreakUITheme theme)
        {
            if (btn == null) return;
            var img = btn.GetComponent<Image>();
            if (img == null) return;

            // Skip invisible hit-area buttons or pure icon/portrait cards
            if (img.color.a < 0.05f && img.sprite == null) return;

            string n = btn.name.ToLowerInvariant();
            string label = btn.GetComponentInChildren<TextMeshProUGUI>(true)?.text?.ToLowerInvariant() ?? "";

            // Skip character/map preview cards that display artwork sprites
            if (n.Contains("avatar") || n.Contains("portrait") || n.Contains("preview"))
                return;

            RemoveNeonEffects(btn.gameObject);

            // Close button (X)
            if (n.Contains("close") || label.Trim() == "x" || label.Trim() == "×")
            {
                if (theme.btnClose != null)
                {
                    img.sprite = theme.btnClose;
                    img.type = Image.Type.Simple;
                    img.preserveAspect = true;
                    img.color = Color.white;
                    btn.transition = Selectable.Transition.ColorTint;
                }
                return;
            }

            // Tab buttons
            if (n.Contains("tab"))
            {
                img.sprite = theme.tab;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
                return;
            }

            // Danger / destructive buttons
            if (IsDangerButton(n, label))
            {
                theme.ApplyDangerButton(btn, img);
                SetButtonLabelStyle(btn, theme.fontHeading, theme.colorText);
                return;
            }

            // Primary CTA buttons
            if (IsPrimaryButton(n, label))
            {
                theme.ApplyPrimaryButton(btn, img);
                SetButtonLabelStyle(btn, theme.fontHeading, theme.colorTextDark);
                return;
            }

            // Default: tactile normal button
            theme.ApplyNormalButton(btn, img);
            SetButtonLabelStyle(btn, theme.fontHeading, theme.colorText);
        }

        private static bool StyleSurfaceImage(Image img, OutbreakUITheme theme)
        {
            if (img == null) return false;
            // Skip images that belong to interactive controls or backdrops/icons
            if (img.GetComponent<Button>() != null) return false;
            if (img.GetComponent<TMP_InputField>() != null) return false;
            if (img.GetComponentInParent<Slider>() != null) return false;

            string n = img.name.ToLowerInvariant();

            // Never touch full-screen backdrop photos, icons, portraits, or masks
            if (n.Contains("background_image") || n.Contains("backdrop") || n.Contains("icon") ||
                n.Contains("logo") || n.Contains("avatar") || n.Contains("portrait") ||
                n.Contains("thumbnail") || n.Contains("preview") || n.Contains("map_img") ||
                n.Contains("character_img") || n.Contains("fill") || n.Contains("handle"))
                return false;

            // Dark overlay dimmer: keep subtle neutral dark (#22262A) instead of blue/cyan tint
            if (n.Contains("overlay") || n.Contains("dim") || n.Contains("blocker"))
            {
                img.color = new Color(theme.colorBackground.r, theme.colorBackground.g, theme.colorBackground.b, 0.72f);
                return true;
            }

            // Header / TopBar
            if (n.Contains("topbar") || n.Contains("header"))
            {
                if (theme.header != null)
                {
                    img.sprite = theme.header;
                    img.type = Image.Type.Sliced;
                    img.color = Color.white;
                    RemoveNeonEffects(img.gameObject);
                    return true;
                }
            }

            // Coin / Currency / Pill / Badge / RoomCode boxes -> recessed screen surface
            if (n.Contains("coin") || n.Contains("currency") || n.Contains("wallet") ||
                n.Contains("pill") || n.Contains("badge") || n.Contains("roomcode") || n.Contains("code_bg"))
            {
                if (theme.screen != null)
                {
                    img.sprite = theme.screen;
                    img.type = Image.Type.Sliced;
                    img.color = Color.white;
                    RemoveNeonEffects(img.gameObject);
                    return true;
                }
            }

            // Cards / Slots / Rows
            if (n.Contains("card") || n.Contains("item") || n.Contains("row") || n.Contains("slot"))
            {
                if (theme.card != null)
                {
                    img.sprite = theme.card;
                    img.type = Image.Type.Sliced;
                    img.color = Color.white;
                    RemoveNeonEffects(img.gameObject);
                    return true;
                }
            }

            // Main Panels / Modals / Boxes
            if (n.Contains("panel") || n.Contains("modal") || n.Contains("box") ||
                n.Contains("frame") || n.Contains("container") || n.Contains("window") ||
                n.Contains("popup") || n.Contains("dialog"))
            {
                // Skip completely transparent layout containers
                if (img.color.a < 0.05f) return false;

                if (theme.panel != null)
                {
                    img.sprite = theme.panel;
                    img.type = Image.Type.Sliced;
                    img.color = Color.white;
                    RemoveNeonEffects(img.gameObject);
                    return true;
                }
            }

            return false;
        }

        private static void StyleText(TextMeshProUGUI tmp, OutbreakUITheme theme)
        {
            if (tmp == null) return;

            // Skip texts already styled inside Buttons or InputFields
            if (tmp.GetComponentInParent<Button>() != null) return;
            if (tmp.GetComponentInParent<TMP_InputField>() != null) return;

            bool isHeading = tmp.fontSize >= 22f || (tmp.fontStyle & FontStyles.Bold) != 0;
            tmp.font = isHeading ? theme.fontHeading : theme.fontBody;

            // Replace AI neon cyan/bright-green tints with our cohesive palette
            if (IsNeonCyan(tmp.color))
            {
                tmp.color = theme.colorPrimary;
            }
            else if (tmp.color.r > 0.7f && tmp.color.g > 0.7f && tmp.color.b > 0.7f)
            {
                tmp.color = theme.colorText;
            }
        }

        private static void SetButtonLabelStyle(Button btn, TMP_FontAsset font, Color color)
        {
            foreach (var txt in btn.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (font != null) txt.font = font;
                txt.color = color;
            }
        }

        private static void RemoveNeonEffects(GameObject go)
        {
            foreach (var outline in go.GetComponents<Outline>())
            {
                UnityEngine.Object.DestroyImmediate(outline);
            }
        }

        private static bool IsPrimaryButton(string name, string label)
        {
            return name.Contains("play") || name.Contains("start") || name.Contains("ready") ||
                   name.Contains("confirm") || name.Contains("buy") || name.Contains("purchase") ||
                   name.Contains("equip") || name.Contains("create") || name.Contains("join") ||
                   name.Contains("save") || name.Contains("apply") ||
                   label.Contains("play") || label.Contains("start") || label.Contains("ready") ||
                   label.Contains("create") || label.Contains("buy");
        }

        private static bool IsDangerButton(string name, string label)
        {
            return name.Contains("quit") || name.Contains("exit") || name.Contains("leave") ||
                   name.Contains("logout") || name.Contains("kick") || name.Contains("delete") ||
                   name.Contains("cancel") ||
                   label.Contains("quit") || label.Contains("exit") || label.Contains("leave") ||
                   label.Contains("logout");
        }

        private static bool IsNeonCyan(Color c)
        {
            return c.r < 0.25f && c.g > 0.75f && c.b > 0.75f;
        }
    }
}
