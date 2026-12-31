using OUTBREAK.Lobby;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Editor.UIBuilders
{
    public static class LobbyMainMenuBuilder
    {
        private const string MainMenuPrefabPath = "Assets/Prefabs/UI/Panel_MainMenu.prefab";

        [MenuItem("Outbreak/UI Builders/Create Main Menu Prefab (Play-Settings-Quit)")]
        public static void CreateMainMenuPrefab()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Roboto-Bold SDF.asset");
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
            var btnPlay = CreateButton("Btn_Play", root.transform, "PLAY", font, sprCyan, new Color(0f, 0.92f, 1f, 1f));
            var btnSettings = CreateButton("Btn_Settings", root.transform, "SETTINGS", font, sprCyan, new Color(0.18f, 0.30f, 0.42f, 0.95f));
            var btnQuit = CreateButton("Btn_Quit", root.transform, "QUIT", font, sprOrange, new Color(0.65f, 0.16f, 0.20f, 0.95f));

            var so = new SerializedObject(panel);
            so.FindProperty("btnPlay").objectReferenceValue = btnPlay;
            so.FindProperty("btnSettings").objectReferenceValue = btnSettings;
            so.FindProperty("btnQuit").objectReferenceValue = btnQuit;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, MainMenuPrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.Refresh();
            Debug.Log($"<color=#00FFA3>[LobbyMainMenuBuilder] Created {MainMenuPrefabPath}</color>");
        }

        private static Button CreateButton(string name, Transform parent, string label, TMP_FontAsset font, Sprite sprite, Color tint)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = tint;

            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(go.transform, false);
            var rt = txtGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var tmp = txtGo.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = label;
            tmp.fontSize = 24f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            return go.GetComponent<Button>();
        }
    }
}
