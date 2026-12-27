using OUTBREAK.Lobby.QuizBattle;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OUTBREAK.Editor.UIBuilders
{
    public static class QuizBattleModePrefabBuilder
    {
        private const string MainMenuPrefabPath = "Assets/Prefabs/UI/Panel_MainMenu.prefab";
        private const string ModePrefabPath = "Assets/Prefabs/UI/Panel_PlayModeSelect.prefab";
        private const string QuizBattlePrefabPath = "Assets/Prefabs/UI/Panel_QuizBattle.prefab";
        private const string StandaloneScenePath = "Assets/Scenes/Scene_QuizBattle.unity";

        [MenuItem("Outbreak/UI Builders/Create Main Menu Prefab (Play-Settings-Quit)")]
        public static void CreateMainMenuPrefab()
        {
            var headerFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/SVN-Avo_Bold_SDF.asset");
            var sprCyan = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Asset UI/Main/Main/Button/Button_Cyan.png");
            var sprOrange = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Asset UI/Main/Main/Button/Button_Orange.png");

            var root = new GameObject("Panel_MainMenu", typeof(RectTransform));
            var rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0f, 0.5f);
            rootRt.anchorMax = new Vector2(0f, 0.5f);
            rootRt.pivot = new Vector2(0f, 0.5f);
            rootRt.anchoredPosition = new Vector2(72f, 0f);
            rootRt.sizeDelta = new Vector2(340f, 290f);

            var vlg = root.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 18f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            var panel = root.AddComponent<LobbyMainMenuPanel>();

            var btnPlay = CreateMenuButton("Btn_Play", root.transform, "PLAY", headerFont, sprCyan, new Color(0f, 0.92f, 1f, 1f));
            var btnSettings = CreateMenuButton("Btn_Settings", root.transform, "SETTINGS", headerFont, sprCyan, new Color(0.18f, 0.30f, 0.42f, 0.95f));
            var btnQuit = CreateMenuButton("Btn_Quit", root.transform, "QUIT", headerFont, sprOrange, new Color(0.65f, 0.16f, 0.20f, 0.95f));

            var so = new SerializedObject(panel);
            so.FindProperty("btnPlay").objectReferenceValue = btnPlay;
            so.FindProperty("btnSettings").objectReferenceValue = btnSettings;
            so.FindProperty("btnQuit").objectReferenceValue = btnQuit;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, MainMenuPrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.Refresh();
            Debug.Log($"<color=#00FFA3>[QuizBattleModePrefabBuilder] Created {MainMenuPrefabPath}</color>");
        }

        private static Button CreateMenuButton(string name, Transform parent, string label, TMP_FontAsset font, Sprite sprite, Color tint)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = tint;

            var txt = CreateText("Label", go.transform, label, font, 26f, Color.white);
            Stretch(txt.rectTransform);
            return go.GetComponent<Button>();
        }

        [MenuItem("Outbreak/UI Builders/Create Play Mode Select Prefab")]
        public static void CreatePlayModeSelectPrefab()
        {
            var headerFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/SVN-Avo_Bold_SDF.asset");
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Roboto-Bold SDF.asset");
            var sprCyan = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Asset UI/Main/Main/Button/Button_Cyan.png");
            var sprOrange = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Asset UI/Main/Main/Button/Button_Orange.png");

            var root = new GameObject("Panel_PlayModeSelect", typeof(RectTransform), typeof(Image));
            Stretch(root.GetComponent<RectTransform>());
            root.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.08f, 0.88f);

            var modal = root.AddComponent<QuizBattleModeSelectModal>();

            // Center container
            var card = new GameObject("ModeCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(root.transform, false);
            var cardRt = card.GetComponent<RectTransform>();
            cardRt.sizeDelta = new Vector2(900f, 480f);
            card.GetComponent<Image>().color = new Color(0.05f, 0.09f, 0.14f, 0.96f);

            // Title
            var title = CreateText("Txt_Title", card.transform, "SELECT GAME MODE", headerFont, 32f, new Color(0f, 0.92f, 1f));
            var titleRt = title.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -24f);
            titleRt.sizeDelta = new Vector2(0f, 48f);

            // Two mode cards side-by-side
            var row = new GameObject("ModeRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(card.transform, false);
            var rowRt = row.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.05f, 0.22f);
            rowRt.anchorMax = new Vector2(0.95f, 0.82f);
            rowRt.offsetMin = Vector2.zero;
            rowRt.offsetMax = Vector2.zero;
            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 28f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            var btnCoop = CreateModeCard(
                "Btn_Mode_Coop", row.transform,
                "CO-OP SURVIVAL",
                "Team up in 3D Lobby\nSurvive waves & cure the outbreak",
                headerFont, bodyFont, sprCyan, new Color(0.06f, 0.16f, 0.22f, 0.98f));

            var btnQuiz = CreateModeCard(
                "Btn_Mode_QuizBattle", row.transform,
                "QUIZ BATTLE",
                "Standalone Learning Mode\nSolo vs Bot  •  1v1 Quick Match",
                headerFont, bodyFont, sprOrange, new Color(0.18f, 0.11f, 0.06f, 0.98f));

            // Back button
            var btnBackGo = new GameObject("Btn_Back", typeof(RectTransform), typeof(Image), typeof(Button));
            btnBackGo.transform.SetParent(card.transform, false);
            var backRt = btnBackGo.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(0.5f, 0f);
            backRt.anchorMax = new Vector2(0.5f, 0f);
            backRt.pivot = new Vector2(0.5f, 0f);
            backRt.anchoredPosition = new Vector2(0f, 22f);
            backRt.sizeDelta = new Vector2(200f, 48f);
            btnBackGo.GetComponent<Image>().color = new Color(0.22f, 0.26f, 0.32f, 1f);
            var backTxt = CreateText("Label", btnBackGo.transform, "BACK", headerFont, 20f, Color.white);
            Stretch(backTxt.rectTransform);

            var so = new SerializedObject(modal);
            so.FindProperty("btnCoopMode").objectReferenceValue = btnCoop;
            so.FindProperty("btnQuizBattleMode").objectReferenceValue = btnQuiz;
            so.FindProperty("btnBack").objectReferenceValue = btnBackGo.GetComponent<Button>();
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, ModePrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.Refresh();
            Debug.Log($"<color=#00FFA3>[QuizBattleModePrefabBuilder] Created {ModePrefabPath}</color>");
        }

        [MenuItem("Outbreak/UI Builders/Create Standalone QuizBattle Scene")]
        public static void CreateStandaloneScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.04f, 0.07f, 1f);

            // EventSystem
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            // Canvas + Panel_QuizBattle
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            var quizPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(QuizBattlePrefabPath);
            QuizBattleController ctrl = null;
            if (quizPrefab != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(quizPrefab, canvasGo.transform);
                ctrl = inst.GetComponent<QuizBattleController>();
            }

            // NetworkBridge + StandaloneManager
            var mgrGo = new GameObject("QuizBattle_StandaloneRoot", typeof(QuizBattleNetworkBridge), typeof(QuizBattleStandaloneManager));
            if (ctrl != null)
            {
                var soMgr = new SerializedObject(mgrGo.GetComponent<QuizBattleStandaloneManager>());
                soMgr.FindProperty("controller").objectReferenceValue = ctrl;
                soMgr.ApplyModifiedPropertiesWithoutUndo();

                var soBridge = new SerializedObject(mgrGo.GetComponent<QuizBattleNetworkBridge>());
                soBridge.FindProperty("controller").objectReferenceValue = ctrl;
                soBridge.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.SaveScene(scene, StandaloneScenePath);
            AddSceneToBuildSettings(StandaloneScenePath);
            Debug.Log($"<color=#00FFA3>[QuizBattleModePrefabBuilder] Created standalone scene {StandaloneScenePath} & added to Build Settings.</color>");
        }

        private static Button CreateModeCard(
            string name, Transform parent, string title, string subtitle,
            TMP_FontAsset headerFont, TMP_FontAsset bodyFont, Sprite sprite, Color bgColor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = bgColor;

            var t1 = CreateText("Title", go.transform, title, headerFont, 26f, Color.white);
            t1.rectTransform.anchorMin = new Vector2(0.06f, 0.52f);
            t1.rectTransform.anchorMax = new Vector2(0.94f, 0.88f);
            t1.rectTransform.offsetMin = Vector2.zero;
            t1.rectTransform.offsetMax = Vector2.zero;

            var t2 = CreateText("Subtitle", go.transform, subtitle, bodyFont, 16f, new Color(0.82f, 0.9f, 0.96f));
            t2.rectTransform.anchorMin = new Vector2(0.06f, 0.14f);
            t2.rectTransform.anchorMax = new Vector2(0.94f, 0.50f);
            t2.rectTransform.offsetMin = Vector2.zero;
            t2.rectTransform.offsetMax = Vector2.zero;

            return go.GetComponent<Button>();
        }

        private static TMP_Text CreateText(string name, Transform parent, string text, TMP_FontAsset font, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes)
                if (s.path == scenePath) return;
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
