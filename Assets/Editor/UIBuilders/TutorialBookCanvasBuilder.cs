#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Outbreak.Tutorial;

namespace Outbreak.Editor.UIBuilders
{
    public static class TutorialBookCanvasBuilder
    {
        private static readonly Color BgDark = new Color(0.04f, 0.05f, 0.07f, 0.92f);
        private static readonly Color PanelBg = new Color(0.09f, 0.11f, 0.14f, 0.98f);
        private static readonly Color CardBg = new Color(0.06f, 0.08f, 0.10f, 1f);
        private static readonly Color BtnInactive = new Color(0.14f, 0.17f, 0.22f, 1f);
        private static readonly Color BorderSubtle = new Color(0.22f, 0.30f, 0.38f, 0.85f);

        [MenuItem("OUTBREAK/Tutorial/Create Tutorial Catalog Asset")]
        public static void CreateCatalogAsset()
        {
            const string folder = "Assets/Resources/Tutorial";
            const string path = folder + "/TutorialCatalogData.asset";
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/Resources", "Tutorial");

            var asset = AssetDatabase.LoadAssetAtPath<TutorialCatalogSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<TutorialCatalogSO>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.sections.Clear();
            foreach (var kv in TutorialCatalog.CreateDefault())
            {
                asset.sections.Add(new TutorialRoleSection
                {
                    role = kv.Key,
                    topics = kv.Value
                });
            }

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = asset;
            Debug.Log($"[TutorialBookCanvasBuilder] Created/updated data asset at {path}");
        }

        [MenuItem("OUTBREAK/Tutorial/Build Tutorial Book Canvas")]
        public static void Build()
        {
            var existing = GameObject.Find("TutorialBookCanvas");
            if (existing != null)
                Object.DestroyImmediate(existing);

            var canvasGO = new GameObject("TutorialBookCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            var rootPanel = CreatePanel(canvasGO.transform, "RootOverlay", BgDark);
            Stretch(rootPanel.GetComponent<RectTransform>());

            // Top Bar
            var topBar = CreatePanel(rootPanel.transform, "TopBar", PanelBg);
            var topRT = topBar.GetComponent<RectTransform>();
            topRT.anchorMin = new Vector2(0, 1);
            topRT.anchorMax = new Vector2(1, 1);
            topRT.pivot = new Vector2(0.5f, 1);
            topRT.sizeDelta = new Vector2(0, 80);

            var header = CreateText(topBar.transform, "Title", "TUTORIAL", 26, TextAlignmentOptions.Left, Color.white);
            header.fontStyle = FontStyles.Bold;
            header.rectTransform.anchorMin = new Vector2(0, 0);
            header.rectTransform.anchorMax = new Vector2(0, 1);
            header.rectTransform.pivot = new Vector2(0, 0.5f);
            header.rectTransform.anchoredPosition = new Vector2(40, 0);
            header.rectTransform.sizeDelta = new Vector2(260, 0);

            var tabGroup = new GameObject("RoleTabs", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tabGroup.transform.SetParent(topBar.transform, false);
            var tgRT = tabGroup.GetComponent<RectTransform>();
            tgRT.anchorMin = new Vector2(0.5f, 0.5f);
            tgRT.anchorMax = new Vector2(0.5f, 0.5f);
            tgRT.sizeDelta = new Vector2(540, 48);
            var hlg = tabGroup.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            var surBtn = CreateButton(tabGroup.transform, "Tab_Survivor", "SURVIVOR", BtnInactive, 18);
            var dcaBtn = CreateButton(tabGroup.transform, "Tab_DCA", "DCA", BtnInactive, 18);
            var infBtn = CreateButton(tabGroup.transform, "Tab_Infected", "INFECTED", BtnInactive, 18);

            var closeBtn = CreateButton(topBar.transform, "CloseButton", "X", new Color(0.55f, 0.18f, 0.18f, 1f), 22);
            var cRT = closeBtn.GetComponent<RectTransform>();
            cRT.anchorMin = new Vector2(1, 0.5f);
            cRT.anchorMax = new Vector2(1, 0.5f);
            cRT.pivot = new Vector2(1, 0.5f);
            cRT.anchoredPosition = new Vector2(-32, 0);
            cRT.sizeDelta = new Vector2(52, 48);

            // Left Sidebar
            var sidebar = CreatePanel(rootPanel.transform, "Sidebar", PanelBg);
            var sRT = sidebar.GetComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0, 0);
            sRT.anchorMax = new Vector2(0, 1);
            sRT.offsetMin = new Vector2(36, 36);
            sRT.offsetMax = new Vector2(380, -108);
            var vlg = sidebar.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 14, 14);
            vlg.spacing = 8;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var topicTemplate = CreateButton(sidebar.transform, "TopicButtonTemplate", "Topic Name", BtnInactive, 18);
            topicTemplate.gameObject.AddComponent<LayoutElement>().preferredHeight = 54;
            topicTemplate.gameObject.SetActive(false);

            // Right Panel
            var right = CreatePanel(rootPanel.transform, "RightPanel", PanelBg);
            var rRT = right.GetComponent<RectTransform>();
            rRT.anchorMin = new Vector2(0, 0);
            rRT.anchorMax = new Vector2(1, 1);
            rRT.offsetMin = new Vector2(408, 36);
            rRT.offsetMax = new Vector2(-36, -108);

            // Image Frame
            var imgFrame = CreatePanel(right.transform, "ImageFrame", CardBg);
            var ifRT = imgFrame.GetComponent<RectTransform>();
            ifRT.anchorMin = new Vector2(0, 0.30f);
            ifRT.anchorMax = new Vector2(1, 1);
            ifRT.offsetMin = new Vector2(32, 16);
            ifRT.offsetMax = new Vector2(-32, -28);

            var slideGO = new GameObject("SlideImage", typeof(RectTransform), typeof(Image));
            slideGO.transform.SetParent(imgFrame.transform, false);
            Stretch(slideGO.GetComponent<RectTransform>());
            var slideImg = slideGO.GetComponent<Image>();
            slideImg.preserveAspect = true;

            var prevBtn = CreateButton(imgFrame.transform, "PrevButton", "<", new Color(0, 0, 0, 0.65f), 28);
            var pRT = prevBtn.GetComponent<RectTransform>();
            pRT.anchorMin = new Vector2(0, 0.5f);
            pRT.anchorMax = new Vector2(0, 0.5f);
            pRT.pivot = new Vector2(0, 0.5f);
            pRT.anchoredPosition = new Vector2(12, 0);
            pRT.sizeDelta = new Vector2(52, 72);

            var nextBtn = CreateButton(imgFrame.transform, "NextButton", ">", new Color(0, 0, 0, 0.65f), 28);
            var nRT = nextBtn.GetComponent<RectTransform>();
            nRT.anchorMin = new Vector2(1, 0.5f);
            nRT.anchorMax = new Vector2(1, 0.5f);
            nRT.pivot = new Vector2(1, 0.5f);
            nRT.anchoredPosition = new Vector2(-12, 0);
            nRT.sizeDelta = new Vector2(52, 72);

            var pageText = CreateText(right.transform, "PageIndicator", "1 / 3", 16, TextAlignmentOptions.Right, new Color(0.65f, 0.78f, 0.88f, 1f));
            var piRT = pageText.rectTransform;
            piRT.anchorMin = new Vector2(1, 0.24f);
            piRT.anchorMax = new Vector2(1, 0.30f);
            piRT.pivot = new Vector2(1, 0.5f);
            piRT.anchoredPosition = new Vector2(-36, 0);
            piRT.sizeDelta = new Vector2(120, 32);

            var titleText = CreateText(right.transform, "SlideTitle", "Slide Title", 28, TextAlignmentOptions.Left, Color.white);
            titleText.fontStyle = FontStyles.Bold;
            titleText.rectTransform.anchorMin = new Vector2(0, 0.20f);
            titleText.rectTransform.anchorMax = new Vector2(1, 0.29f);
            titleText.rectTransform.offsetMin = new Vector2(36, 0);
            titleText.rectTransform.offsetMax = new Vector2(-160, 0);

            var descText = CreateText(right.transform, "SlideDescription", "Slide description text...", 21, TextAlignmentOptions.TopLeft, new Color(0.86f, 0.9f, 0.94f, 1f));
            descText.rectTransform.anchorMin = new Vector2(0, 0);
            descText.rectTransform.anchorMax = new Vector2(1, 0.19f);
            descText.rectTransform.offsetMin = new Vector2(36, 20);
            descText.rectTransform.offsetMax = new Vector2(-36, 0);

            // Wire TutorialBookUI component
            var ui = canvasGO.AddComponent<TutorialBookUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("rootPanel").objectReferenceValue = rootPanel;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("survivorTabButton").objectReferenceValue = surBtn;
            so.FindProperty("dcaTabButton").objectReferenceValue = dcaBtn;
            so.FindProperty("infectedTabButton").objectReferenceValue = infBtn;
            so.FindProperty("topicListContainer").objectReferenceValue = sidebar.transform;
            so.FindProperty("topicButtonTemplate").objectReferenceValue = topicTemplate;
            so.FindProperty("slideImage").objectReferenceValue = slideImg;
            so.FindProperty("slideTitle").objectReferenceValue = titleText;
            so.FindProperty("slideDescription").objectReferenceValue = descText;
            so.FindProperty("pageIndicator").objectReferenceValue = pageText;
            so.FindProperty("prevButton").objectReferenceValue = prevBtn;
            so.FindProperty("nextButton").objectReferenceValue = nextBtn;
            so.ApplyModifiedProperties();

            Selection.activeGameObject = canvasGO;
            Debug.Log("[TutorialBookCanvasBuilder] TutorialBookCanvas created in Scene and fully wired!");
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = BorderSubtle;
            outline.effectDistance = new Vector2(1.2f, -1.2f);
            return go;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color bg, int fontSize)
        {
            var go = CreatePanel(parent, name, bg);
            var btn = go.AddComponent<Button>();
            var txt = CreateText(go.transform, "Label", label, fontSize, TextAlignmentOptions.Center, Color.white);
            Stretch(txt.rectTransform);
            return btn;
        }

        private static TMP_Text CreateText(Transform parent, string name, string text, int size, TextAlignmentOptions align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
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
