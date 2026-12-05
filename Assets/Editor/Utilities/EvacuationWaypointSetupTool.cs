using Outbreak.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.Editor.Utilities
{
    public static class EvacuationWaypointSetupTool
    {
        private const string PrefabPath = "Assets/Resources/UI/EvacuationHUD.prefab";

        [MenuItem("Tools/Outbreak/Setup Evacuation Waypoint Marker")]
        public static void SetupWaypointMarkerOnPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            if (root == null)
            {
                Debug.LogError($"[EvacuationWaypointSetupTool] Prefab not found at {PrefabPath}");
                return;
            }

            try
            {
                EvacuationHUD hud = root.GetComponent<EvacuationHUD>();
                if (hud == null)
                {
                    Debug.LogError("[EvacuationWaypointSetupTool] EvacuationHUD component missing on prefab root.");
                    return;
                }

                Transform existing = root.transform.Find("EvacuationWaypointMarker");
                GameObject markerGo = existing != null ? existing.gameObject : new GameObject("EvacuationWaypointMarker", typeof(RectTransform), typeof(CanvasGroup));
                markerGo.transform.SetParent(root.transform, false);

                RectTransform markerRt = markerGo.GetComponent<RectTransform>();
                markerRt.anchorMin = new Vector2(0.5f, 0.5f);
                markerRt.anchorMax = new Vector2(0.5f, 0.5f);
                markerRt.pivot = new Vector2(0.5f, 0.5f);
                markerRt.sizeDelta = new Vector2(140f, 80f);
                markerRt.anchoredPosition = Vector2.zero;

                CanvasGroup markerCg = markerGo.GetComponent<CanvasGroup>();
                if (markerCg == null) markerCg = markerGo.AddComponent<CanvasGroup>();
                markerCg.interactable = false;
                markerCg.blocksRaycasts = false;

                Image iconImage = EnsureChildImage(markerGo.transform, "IconDiamond", new Vector2(0f, 12f), new Vector2(22f, 22f), 45f);

                Transform arrowContainerTf = markerGo.transform.Find("ArrowContainer");
                GameObject arrowContainerGo = arrowContainerTf != null ? arrowContainerTf.gameObject : new GameObject("ArrowContainer", typeof(RectTransform));
                arrowContainerGo.transform.SetParent(markerGo.transform, false);
                RectTransform arrowContainerRt = arrowContainerGo.GetComponent<RectTransform>();
                arrowContainerRt.anchorMin = new Vector2(0.5f, 0.5f);
                arrowContainerRt.anchorMax = new Vector2(0.5f, 0.5f);
                arrowContainerRt.pivot = new Vector2(0.5f, 0.5f);
                arrowContainerRt.anchoredPosition = new Vector2(0f, 12f);
                arrowContainerRt.sizeDelta = new Vector2(48f, 48f);

                Image arrowImage = EnsureChildImage(arrowContainerGo.transform, "ArrowTip", new Vector2(0f, 22f), new Vector2(10f, 10f), 45f);

                TextMeshProUGUI labelText = EnsureChildText(markerGo.transform, "LabelText", new Vector2(0f, -14f), new Vector2(160f, 22f), 14f, FontStyles.Bold, "EVACUATION");
                TextMeshProUGUI distanceText = EnsureChildText(markerGo.transform, "DistanceText", new Vector2(0f, -32f), new Vector2(100f, 20f), 13f, FontStyles.Normal, "0m");

                EvacuationWaypointMarker marker = markerGo.GetComponent<EvacuationWaypointMarker>();
                if (marker == null) marker = markerGo.AddComponent<EvacuationWaypointMarker>();

                SerializedObject markerSo = new SerializedObject(marker);
                markerSo.FindProperty("markerRoot").objectReferenceValue = markerRt;
                markerSo.FindProperty("markerCanvasGroup").objectReferenceValue = markerCg;
                markerSo.FindProperty("iconImage").objectReferenceValue = iconImage;
                markerSo.FindProperty("arrowContainer").objectReferenceValue = arrowContainerRt;
                markerSo.FindProperty("arrowImage").objectReferenceValue = arrowImage;
                markerSo.FindProperty("labelText").objectReferenceValue = labelText;
                markerSo.FindProperty("distanceText").objectReferenceValue = distanceText;
                markerSo.ApplyModifiedPropertiesWithoutUndo();

                SerializedObject hudSo = new SerializedObject(hud);
                hudSo.FindProperty("waypointMarker").objectReferenceValue = marker;
                hudSo.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log($"[EvacuationWaypointSetupTool] Successfully configured EvacuationWaypointMarker on {PrefabPath}.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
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
