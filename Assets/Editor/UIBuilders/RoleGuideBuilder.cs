#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.Core;
using Outbreak.Tutorial;

namespace Outbreak.Editor.UIBuilders
{
    public static class RoleGuideBuilder
    {
        private const string AssetsFolder = "Assets/Resources/Tutorial";
        private const string ImagesFolder = "Assets/UI/Tutorial";

        [MenuItem("OUTBREAK/Tutorial/Setup Role Guide Assets & UI")]
        public static void SetupAll()
        {
            EnsureFolder("Assets/Resources");
            EnsureFolder(AssetsFolder);

            ConvertTextureToSprite($"{ImagesFolder}/RoleGuide_Survivor.jpg");
            ConvertTextureToSprite($"{ImagesFolder}/RoleGuide_DCA.jpg");
            ConvertTextureToSprite($"{ImagesFolder}/RoleGuide_Infected.jpg");
            ConvertTextureToSprite($"{ImagesFolder}/RoleGuide_Controls.jpg");
            ConvertTextureToSprite($"{ImagesFolder}/RoleGuide_DCA_Doors.jpg");
            ConvertTextureToSprite($"{ImagesFolder}/RoleGuide_DCA_CCTV.jpg");
            ConvertTextureToSprite($"{ImagesFolder}/RoleGuide_DCA_Evac.jpg");
            ConvertTextureToSprite($"{ImagesFolder}/RoleGuide_Survivor_Gen1.png");
            ConvertTextureToSprite($"{ImagesFolder}/RoleGuide_Survivor_Gen2.png");
            ConvertTextureToSprite($"{ImagesFolder}/RoleGuide_Survivor_Gen3.png");
            ConvertTextureToSprite($"{ImagesFolder}/RoleGuide_Infected_Gen1.jpg");
            ConvertTextureToSprite($"{ImagesFolder}/RoleGuide_Infected_Fuel.jpg");
            ConvertTextureToSprite($"{ImagesFolder}/RoleGuide_Infected_Box.jpg");
            ConvertTextureToSprite($"{ImagesFolder}/RoleGuide_Infected_Gen2.jpg");
            ConvertTextureToSprite($"{ImagesFolder}/RoleGuide_Infected_Evolution.jpg");
            AssetDatabase.Refresh();

            var infGen1Sprite = LoadSprite($"{ImagesFolder}/RoleGuide_Infected_Gen1.jpg");
            var infFuelSprite = LoadSprite($"{ImagesFolder}/RoleGuide_Infected_Fuel.jpg");
            var infBoxSprite = LoadSprite($"{ImagesFolder}/RoleGuide_Infected_Box.jpg");
            var infEvoSprite = LoadSprite($"{ImagesFolder}/RoleGuide_Infected_Evolution.jpg");

            var controlsSprite = LoadSprite($"{ImagesFolder}/RoleGuide_Controls.jpg");
            var gen1Sprite = LoadSprite($"{ImagesFolder}/RoleGuide_Survivor_Gen1.png");
            var gen2Sprite = LoadSprite($"{ImagesFolder}/RoleGuide_Survivor_Gen2.png");
            var gen3Sprite = LoadSprite($"{ImagesFolder}/RoleGuide_Survivor_Gen3.png");
            var dcaDoorsSprite = LoadSprite($"{ImagesFolder}/RoleGuide_DCA_Doors.jpg");
            var dcaCctvSprite = LoadSprite($"{ImagesFolder}/RoleGuide_DCA_CCTV.jpg");
            var dcaEvacSprite = LoadSprite($"{ImagesFolder}/RoleGuide_DCA_Evac.jpg");

            var survivorSO = CreateOrUpdateSO(
                $"{AssetsFolder}/RoleGuide_Survivor.asset",
                PlayerRole.Survivor,
                RoleGuideTheme.Notebook,
                "SURVIVOR FIELD HANDBOOK",
                "Standard Quarantine Survival Protocol",
                new Color(0.22f, 0.78f, 0.96f, 1f),
                LoadSprite($"{ImagesFolder}/RoleGuide_Survivor.jpg"),
                new[]
                {
                    Tab("Power Grid (1/3)", "Generator Startup — Round 1/3: Rotate the circuit tiles to connect power flow from the green [IN] node to the orange [OUT] node."),
                    Tab("Voltage (2/3)", "Generator Startup — Round 2/3: Toggle the circuit breakers (+120V, +70V, +50V, +30V, -20V, +90V) so the current voltage matches the grid target (220V)."),
                    Tab("Frequency (3/3)", "Generator Startup — Round 3/3: Adjust the Frequency (Hz) and Amplitude (V) sliders until the red waveform matches the blue target wave."),
                    Tab("Controls & Tips", "• WASD — Move | Shift — Sprint | E — Interact | 1–5 — Hotbar\n• H / F1 — Open/Close Handbook | Esc — Close UI\n• Gather formula fragments, craft the vaccine, and coordinate over Vivox voice chat.")
                });
            if (survivorSO.tabs != null && survivorSO.tabs.Length >= 4)
            {
                if (gen1Sprite != null) survivorSO.tabs[0].illustration = gen1Sprite;
                if (gen2Sprite != null) survivorSO.tabs[1].illustration = gen2Sprite;
                if (gen3Sprite != null) survivorSO.tabs[2].illustration = gen3Sprite;
                if (controlsSprite != null) survivorSO.tabs[3].illustration = controlsSprite;
                EditorUtility.SetDirty(survivorSO);
            }

            var dcaSO = CreateOrUpdateSO(
                $"{AssetsFolder}/RoleGuide_DCA.asset",
                PlayerRole.DCA,
                RoleGuideTheme.Notebook,
                "DCA OPERATOR MANUAL",
                "Disease Control Agency — Tactical Support",
                new Color(0.18f, 0.85f, 0.72f, 1f),
                LoadSprite($"{ImagesFolder}/RoleGuide_DCA.jpg"),
                new[]
                {
                    Tab("Map & Doors", "Open the DCA Tactical Command Dashboard and go to MAP & DOORS. Hover over any room and click to lock its security doors for 45s to protect Survivors or trap the Infected."),
                    Tab("Camera CCTV", "Switch to CAMERA CCTV to monitor all 6 facility security cameras (Main Lobby, Resource Storage 1 & 2, Refueling Station, Crafting Area, Medical Area) in real time."),
                    Tab("Evacuation", "During the evacuation phase, open EVACUATION and choose Zone A (Alpha) or Zone B (Beta) within 5 seconds to guide Survivors to the safe extraction point."),
                    Tab("Controls & Tips", "• H / F1 — Open/Close Manual  |  Esc — Close UI\n• Call out Infected sightings over Vivox voice chat immediately.\n• Lock doors behind fleeing Survivors to break line of sight.")
                });
            if (dcaSO.tabs != null && dcaSO.tabs.Length >= 4)
            {
                if (dcaDoorsSprite != null) dcaSO.tabs[0].illustration = dcaDoorsSprite;
                if (dcaCctvSprite != null) dcaSO.tabs[1].illustration = dcaCctvSprite;
                if (dcaEvacSprite != null) dcaSO.tabs[2].illustration = dcaEvacSprite;
                if (controlsSprite != null) dcaSO.tabs[3].illustration = controlsSprite;
                EditorUtility.SetDirty(dcaSO);
            }

            var infectedSO = CreateOrUpdateSO(
                $"{AssetsFolder}/RoleGuide_Infected.asset",
                PlayerRole.Infected,
                RoleGuideTheme.BioOverlay,
                "INFECTED INSTINCT",
                "Bio-Overlay — Sabotage & Spread the Outbreak",
                new Color(0.32f, 0.90f, 0.42f, 1f),
                LoadSprite($"{ImagesFolder}/RoleGuide_Infected.jpg"),
                new[]
                {
                    Tab("Sabotage: Generator", "Approach the Generator and press E to sabotage it, interrupting Survivor power restoration."),
                    Tab("Sabotage: Fuel Station", "Disrupt the Refueling Station to slow down operational progress and force Humans to backtrack."),
                    Tab("Sabotage: Control Box", "Destroy the wall-mounted electrical/security control box to cut power and create openings."),
                    Tab("Evolution (Hold T)", "• Hold T to evolve into ADAPTED and choose your first skill:\n  - Fever: Spit venom causing Fever (CD 12s)\n  - Blight Trail: 6s pathogen trail (CD 22s)\n  - Paralyze: Next strike slows target (CD 16s)\n• H / F1 — Open/Close Bio-Overlay | Esc — Close UI")
                });
            if (infectedSO.tabs != null && infectedSO.tabs.Length >= 4)
            {
                if (infGen1Sprite != null) infectedSO.tabs[0].illustration = infGen1Sprite;
                if (infFuelSprite != null) infectedSO.tabs[1].illustration = infFuelSprite;
                if (infBoxSprite != null) infectedSO.tabs[2].illustration = infBoxSprite;
                if (infEvoSprite != null) infectedSO.tabs[3].illustration = infEvoSprite;
                EditorUtility.SetDirty(infectedSO);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            BuildCanvasInScene(new[] { survivorSO, dcaSO, infectedSO });

            Debug.Log("[RoleGuideBuilder] Role Guide assets & UI created and wired successfully!");
        }

        private static GuideTabContent Tab(string title, string body)
        {
            return new GuideTabContent { tabTitle = title, bodyText = body, illustration = null };
        }

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
                string name = Path.GetFileName(path);
                if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
                    AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static void ConvertTextureToSprite(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        }

        private static Sprite LoadSprite(string assetPath)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static RoleGuideContentSO CreateOrUpdateSO(
            string path,
            PlayerRole role,
            RoleGuideTheme theme,
            string header,
            string subtitle,
            Color accent,
            Sprite heroSprite,
            GuideTabContent[] tabs)
        {
            var so = AssetDatabase.LoadAssetAtPath<RoleGuideContentSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<RoleGuideContentSO>();
                AssetDatabase.CreateAsset(so, path);
            }

            so.role = role;
            so.theme = theme;
            so.headerTitle = header;
            so.subtitle = subtitle;
            so.accentColor = accent;
            so.tabs = tabs;

            if (so.tabs != null && heroSprite != null)
            {
                for (int i = 0; i < so.tabs.Length; i++)
                {
                    if (so.tabs[i].illustration == null)
                        so.tabs[i].illustration = heroSprite;
                }
            }

            EditorUtility.SetDirty(so);
            return so;
        }

        private static void BuildCanvasInScene(RoleGuideContentSO[] guides)
        {
            var existing = GameObject.Find("RoleGuideCanvas");
            if (existing != null)
                Object.DestroyImmediate(existing);

            var canvasGO = new GameObject("RoleGuideCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            // Reminder Badge ([H] Guide)
            var badgeGO = CreatePanel(canvasGO.transform, "FirstMatchReminderBadge", new Color(0.08f, 0.1f, 0.12f, 0.9f));
            var badgeRT = badgeGO.GetComponent<RectTransform>();
            badgeRT.anchorMin = new Vector2(1, 0);
            badgeRT.anchorMax = new Vector2(1, 0);
            badgeRT.pivot = new Vector2(1, 0);
            badgeRT.anchoredPosition = new Vector2(-28, 28);
            badgeRT.sizeDelta = new Vector2(220, 44);
            var badgeText = CreateText(badgeGO.transform, "Text", "[H] Role Guide", 18, TextAlignmentOptions.Center, Color.white);
            Stretch(badgeText.rectTransform);

            // Root Modal Panel
            var rootGO = CreatePanel(canvasGO.transform, "RoleGuideRoot", new Color(0.11f, 0.12f, 0.14f, 0.96f));
            var rootRT = rootGO.GetComponent<RectTransform>();
            rootRT.anchorMin = new Vector2(0.5f, 0.5f);
            rootRT.anchorMax = new Vector2(0.5f, 0.5f);
            rootRT.sizeDelta = new Vector2(960, 620);
            var rootBg = rootGO.GetComponent<Image>();

            // Accent Bar
            var accentGO = CreatePanel(rootGO.transform, "AccentBar", new Color(0.22f, 0.78f, 0.96f, 1f));
            var accentRT = accentGO.GetComponent<RectTransform>();
            accentRT.anchorMin = new Vector2(0, 1);
            accentRT.anchorMax = new Vector2(1, 1);
            accentRT.pivot = new Vector2(0.5f, 1);
            accentRT.sizeDelta = new Vector2(0, 6);
            var accentImg = accentGO.GetComponent<Image>();

            // Header
            var headerText = CreateText(rootGO.transform, "HeaderTitle", "ROLE HANDBOOK", 30, TextAlignmentOptions.Left, Color.white);
            headerText.fontStyle = FontStyles.Bold;
            headerText.rectTransform.anchorMin = new Vector2(0, 1);
            headerText.rectTransform.anchorMax = new Vector2(1, 1);
            headerText.rectTransform.pivot = new Vector2(0, 1);
            headerText.rectTransform.anchoredPosition = new Vector2(32, -22);
            headerText.rectTransform.sizeDelta = new Vector2(-120, 40);

            var subText = CreateText(rootGO.transform, "Subtitle", "Field Protocol", 16, TextAlignmentOptions.Left, new Color(0.75f, 0.8f, 0.85f, 1f));
            subText.rectTransform.anchorMin = new Vector2(0, 1);
            subText.rectTransform.anchorMax = new Vector2(1, 1);
            subText.rectTransform.pivot = new Vector2(0, 1);
            subText.rectTransform.anchoredPosition = new Vector2(32, -62);
            subText.rectTransform.sizeDelta = new Vector2(-120, 26);

            // Close Button
            var closeGO = CreateButton(rootGO.transform, "CloseButton", "X", out _);
            var closeRT = closeGO.GetComponent<RectTransform>();
            closeRT.anchorMin = new Vector2(1, 1);
            closeRT.anchorMax = new Vector2(1, 1);
            closeRT.pivot = new Vector2(1, 1);
            closeRT.anchoredPosition = new Vector2(-20, -20);
            closeRT.sizeDelta = new Vector2(44, 44);

            // 4 Tab Buttons
            var tabButtons = new Button[4];
            var tabLabels = new TMP_Text[4];
            var tabBar = new GameObject("TabBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tabBar.transform.SetParent(rootGO.transform, false);
            var tabBarRT = tabBar.GetComponent<RectTransform>();
            tabBarRT.anchorMin = new Vector2(0, 1);
            tabBarRT.anchorMax = new Vector2(1, 1);
            tabBarRT.pivot = new Vector2(0.5f, 1);
            tabBarRT.anchoredPosition = new Vector2(0, -100);
            tabBarRT.sizeDelta = new Vector2(-64, 44);
            var hlg = tabBar.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            for (int i = 0; i < 4; i++)
            {
                var btnGO = CreateButton(tabBar.transform, $"Tab_{i}", $"Tab {i + 1}", out var lbl);
                tabButtons[i] = btnGO.GetComponent<Button>();
                tabLabels[i] = lbl;
            }

            // Illustration Image
            var imgGO = new GameObject("Illustration", typeof(RectTransform), typeof(Image));
            imgGO.transform.SetParent(rootGO.transform, false);
            var imgRT = imgGO.GetComponent<RectTransform>();
            imgRT.anchorMin = new Vector2(0, 1);
            imgRT.anchorMax = new Vector2(1, 1);
            imgRT.pivot = new Vector2(0.5f, 1);
            imgRT.anchoredPosition = new Vector2(0, -160);
            imgRT.sizeDelta = new Vector2(-64, 210);
            var illuImg = imgGO.GetComponent<Image>();
            illuImg.preserveAspect = true;

            // Body Text
            var bodyText = CreateText(rootGO.transform, "BodyText", "", 20, TextAlignmentOptions.TopLeft, new Color(0.92f, 0.94f, 0.96f, 1f));
            bodyText.rectTransform.anchorMin = new Vector2(0, 0);
            bodyText.rectTransform.anchorMax = new Vector2(1, 1);
            bodyText.rectTransform.offsetMin = new Vector2(36, 72);
            bodyText.rectTransform.offsetMax = new Vector2(-36, -384);

            // Don't show again Toggle (with visible checkbox + checkmark)
            var toggleGO = new GameObject("DontShowAgainToggle", typeof(RectTransform), typeof(Toggle));
            toggleGO.transform.SetParent(rootGO.transform, false);
            var toggleRT = toggleGO.GetComponent<RectTransform>();
            toggleRT.anchorMin = new Vector2(0, 0);
            toggleRT.anchorMax = new Vector2(0, 0);
            toggleRT.pivot = new Vector2(0, 0);
            toggleRT.anchoredPosition = new Vector2(36, 22);
            toggleRT.sizeDelta = new Vector2(320, 28);

            var boxGO = CreatePanel(toggleGO.transform, "Background", new Color(0.2f, 0.23f, 0.27f, 1f));
            var boxRT = boxGO.GetComponent<RectTransform>();
            boxRT.anchorMin = new Vector2(0, 0.5f);
            boxRT.anchorMax = new Vector2(0, 0.5f);
            boxRT.pivot = new Vector2(0, 0.5f);
            boxRT.anchoredPosition = Vector2.zero;
            boxRT.sizeDelta = new Vector2(22, 22);

            var checkGO = CreatePanel(boxGO.transform, "Checkmark", new Color(0.22f, 0.78f, 0.96f, 1f));
            var checkRT = checkGO.GetComponent<RectTransform>();
            checkRT.anchorMin = new Vector2(0.2f, 0.2f);
            checkRT.anchorMax = new Vector2(0.8f, 0.8f);
            checkRT.offsetMin = Vector2.zero;
            checkRT.offsetMax = Vector2.zero;

            var toggle = toggleGO.GetComponent<Toggle>();
            toggle.targetGraphic = boxGO.GetComponent<Image>();
            toggle.graphic = checkGO.GetComponent<Image>();

            var toggleLabel = CreateText(toggleGO.transform, "Label", "Don't show reminder again", 16, TextAlignmentOptions.Left, new Color(0.82f, 0.86f, 0.9f, 1f));
            toggleLabel.rectTransform.anchorMin = new Vector2(0, 0);
            toggleLabel.rectTransform.anchorMax = new Vector2(1, 1);
            toggleLabel.rectTransform.offsetMin = new Vector2(32, 0);
            toggleLabel.rectTransform.offsetMax = Vector2.zero;

            // Attach & wire components
            var ui = canvasGO.AddComponent<RoleGuideUI>();
            var uiSO = new SerializedObject(ui);
            uiSO.FindProperty("rootPanel").objectReferenceValue = rootGO;
            uiSO.FindProperty("panelBackground").objectReferenceValue = rootBg;
            uiSO.FindProperty("headerTitleText").objectReferenceValue = headerText;
            uiSO.FindProperty("subtitleText").objectReferenceValue = subText;
            uiSO.FindProperty("accentBar").objectReferenceValue = accentImg;
            uiSO.FindProperty("bodyText").objectReferenceValue = bodyText;
            uiSO.FindProperty("illustrationImage").objectReferenceValue = illuImg;
            uiSO.FindProperty("dontShowAgainToggle").objectReferenceValue = toggle;
            uiSO.FindProperty("closeButton").objectReferenceValue = closeGO.GetComponent<Button>();

            var btnsProp = uiSO.FindProperty("tabButtons");
            btnsProp.arraySize = 4;
            var lblsProp = uiSO.FindProperty("tabLabels");
            lblsProp.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                btnsProp.GetArrayElementAtIndex(i).objectReferenceValue = tabButtons[i];
                lblsProp.GetArrayElementAtIndex(i).objectReferenceValue = tabLabels[i];
            }
            uiSO.ApplyModifiedProperties();

            var ctrl = canvasGO.AddComponent<RoleGuideController>();
            var ctrlSO = new SerializedObject(ctrl);
            ctrlSO.FindProperty("guideUI").objectReferenceValue = ui;
            ctrlSO.FindProperty("firstMatchReminderBadge").objectReferenceValue = badgeGO;
            var guidesProp = ctrlSO.FindProperty("roleGuides");
            guidesProp.arraySize = guides.Length;
            for (int i = 0; i < guides.Length; i++)
                guidesProp.GetArrayElementAtIndex(i).objectReferenceValue = guides[i];
            ctrlSO.ApplyModifiedProperties();

            rootGO.SetActive(false);
            badgeGO.SetActive(false);
            Selection.activeGameObject = canvasGO;
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static GameObject CreateButton(Transform parent, string name, string label, out TMP_Text tmpText)
        {
            var go = CreatePanel(parent, name, new Color(0.2f, 0.23f, 0.27f, 1f));
            go.AddComponent<Button>();
            tmpText = CreateText(go.transform, "Label", label, 18, TextAlignmentOptions.Center, Color.white);
            Stretch(tmpText.rectTransform);
            return go;
        }

        private static TMP_Text CreateText(Transform parent, string name, string text, int fontSize, TextAlignmentOptions align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.color = color;
            return tmp;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
#endif
