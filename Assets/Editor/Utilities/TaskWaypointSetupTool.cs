using System.IO;
using Outbreak.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.Editor.Utilities
{
    public static class TaskWaypointSetupTool
    {
        private const string PrefabDirectory = "Assets/Resources/UI";
        private const string PrefabPath = "Assets/Resources/UI/TaskWaypointHUD.prefab";
        private const int CanvasSortingOrder = 91;

        [MenuItem("Tools/Outbreak/Setup Task Waypoint HUD Prefab")]
        public static void SetupTaskWaypointHudPrefab()
        {
            if (!Directory.Exists(PrefabDirectory))
            {
                Directory.CreateDirectory(PrefabDirectory);
                AssetDatabase.Refresh();
            }

            bool loadedExisting = File.Exists(PrefabPath);
            GameObject root = loadedExisting
                ? PrefabUtility.LoadPrefabContents(PrefabPath)
                : new GameObject("TaskWaypointHUD", typeof(RectTransform));

            if (root == null)
            {
                Debug.LogError($"[TaskWaypointSetupTool] Failed to load or create prefab at {PrefabPath}.");
                return;
            }

            try
            {
                ConfigureCanvas(root);

                TaskWaypointMarker marker = root.GetComponent<TaskWaypointMarker>();
                if (marker == null) marker = root.AddComponent<TaskWaypointMarker>();

                Transform markerTf = root.transform.Find("MarkerRoot");
                GameObject markerGo = markerTf != null
                    ? markerTf.gameObject
                    : new GameObject("MarkerRoot", typeof(RectTransform), typeof(CanvasGroup));
                markerGo.transform.SetParent(root.transform, false);

                RectTransform markerRt = markerGo.GetComponent<RectTransform>();
                markerRt.anchorMin = new Vector2(0.5f, 0.5f);
                markerRt.anchorMax = new Vector2(0.5f, 0.5f);
                markerRt.pivot = new Vector2(0.5f, 0.5f);
                markerRt.sizeDelta = new Vector2(140f, 80f);
                markerRt.anchoredPosition = Vector2.zero;

                CanvasGroup markerCg = markerGo.GetComponent<CanvasGroup>();
                if (markerCg == null) markerCg = markerGo.AddComponent<CanvasGroup>();
                markerCg.alpha = 0f;
                markerCg.interactable = false;
                markerCg.blocksRaycasts = false;

                Image iconImage = EnsureChildImage(markerGo.transform, "IconDiamond", new Vector2(0f, 12f), new Vector2(22f, 22f), 45f);

                Transform arrowContainerTf = markerGo.transform.Find("ArrowContainer");
                GameObject arrowContainerGo = arrowContainerTf != null
                    ? arrowContainerTf.gameObject
                    : new GameObject("ArrowContainer", typeof(RectTransform));
                arrowContainerGo.transform.SetParent(markerGo.transform, false);

                RectTransform arrowContainerRt = arrowContainerGo.GetComponent<RectTransform>();
                arrowContainerRt.anchorMin = new Vector2(0.5f, 0.5f);
                arrowContainerRt.anchorMax = new Vector2(0.5f, 0.5f);
                arrowContainerRt.pivot = new Vector2(0.5f, 0.5f);
                arrowContainerRt.anchoredPosition = new Vector2(0f, 12f);
                arrowContainerRt.sizeDelta = new Vector2(48f, 48f);

                Image arrowImage = EnsureChildImage(arrowContainerGo.transform, "ArrowTip", new Vector2(0f, 22f), new Vector2(10f, 10f), 45f);

                TextMeshProUGUI labelText = EnsureChildText(markerGo.transform, "LabelText", new Vector2(0f, -14f), new Vector2(180f, 22f), 14f, FontStyles.Bold, "TASK");
                TextMeshProUGUI distanceText = EnsureChildText(markerGo.transform, "DistanceText", new Vector2(0f, -32f), new Vector2(100f, 20f), 13f, FontStyles.Normal, "0m");

                SerializedObject markerSo = new SerializedObject(marker);
                markerSo.FindProperty("markerRoot").objectReferenceValue = markerRt;
                markerSo.FindProperty("markerCanvasGroup").objectReferenceValue = markerCg;
                markerSo.FindProperty("iconImage").objectReferenceValue = iconImage;
                markerSo.FindProperty("arrowContainer").objectReferenceValue = arrowContainerRt;
                markerSo.FindProperty("arrowImage").objectReferenceValue = arrowImage;
                markerSo.FindProperty("labelText").objectReferenceValue = labelText;
                markerSo.FindProperty("distanceText").objectReferenceValue = distanceText;
                markerSo.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"[TaskWaypointSetupTool] Configured TaskWaypointHUD prefab at {PrefabPath}.");
            }
            finally
            {
                if (loadedExisting)
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
                else
                {
                    Object.DestroyImmediate(root);
                }
            }
        }

        private static void ConfigureCanvas(GameObject root)
        {
            Canvas canvas = root.GetComponent<Canvas>();
            if (canvas == null) canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = CanvasSortingOrder;

            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        private static Image EnsureChildImage(Transform parent, string name, Vector2 pos, Vector2 size, float rotationZ)
        {
            Transform tf = parent.Find(name);
            GameObject go = tf != null ? tf.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            rt.localRotation = Quaternion.Euler(0f, 0f, rotationZ);

            Image img = go.GetComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        private static TextMeshProUGUI EnsureChildText(Transform parent, string name, Vector2 pos, Vector2 size, float fontSize, FontStyles style, string defaultText)
        {
            Transform tf = parent.Find(name);
            GameObject go = tf != null ? tf.gameObject : new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = defaultText;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
