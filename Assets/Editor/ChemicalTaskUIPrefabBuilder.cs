#if UNITY_EDITOR
using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.Game.Editor
{
    public static class ChemicalTaskUIPrefabBuilder
    {
        private const string PrefabPath = "Assets/Resources/UI/ChemicalTaskUI.prefab";
        private static readonly Color PanelColor = new Color(0.95f, 0.93f, 0.85f, 0.99f);
        private static readonly Color InkColor = new Color(0.08f, 0.16f, 0.15f, 1f);
        private static readonly Color AccentColor = new Color(0.04f, 0.28f, 0.26f, 1f);

        [MenuItem("Outbreak/NV8/Rebuild Chemical Task UI Prefab")]
        public static void EnsurePrefabExists()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/Fonts/SVN-Avo Bold SDF.asset");
            if (font == null)
                throw new InvalidOperationException("Could not find the project SVN-Avo TextMesh Pro font asset.");

            GameObject canvasObject = new GameObject(
                "ChemicalTaskUI",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            try
            {
                Canvas canvas = canvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 100;
                CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;

                Image backdrop = CreateImage("Backdrop", canvasObject.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                    new Color(0.015f, 0.035f, 0.04f, 0.72f));
                backdrop.raycastTarget = true;

                Image panel = CreateImage("Panel", canvasObject.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(1060f, 820f), PanelColor);
                panel.raycastTarget = true;
                CreateImage("HeaderAccent", panel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(0f, 0f), new Vector2(0f, 14f), AccentColor);

                TMP_Text title = CreateText("Title", panel.transform, font, new Vector2(0f, 344f),
                    new Vector2(980f, 58f), 32f, InkColor, TextAlignmentOptions.Center, FontStyles.Bold);
                TMP_Text instructions = CreateText("Instructions", panel.transform, font, new Vector2(0f, 230f),
                    new Vector2(940f, 112f), 21f, InkColor, TextAlignmentOptions.TopLeft, FontStyles.Normal);
                TMP_Text status = CreateText("Status", panel.transform, font, new Vector2(0f, 77f),
                    new Vector2(940f, 62f), 21f, InkColor, TextAlignmentOptions.Center, FontStyles.Bold);
                TMP_Text sequence = CreateText("Sequence", panel.transform, font, new Vector2(0f, 16f),
                    new Vector2(940f, 48f), 26f, AccentColor, TextAlignmentOptions.Center, FontStyles.Bold);

                RawImage formulaImage = CreateRawImage("FormulaImage", panel.transform, new Vector2(0f, -100f),
                    new Vector2(440f, 440f), Color.white);

                GameObject formulaControls = CreateContainer("FormulaControls", panel.transform);
                Button collectPage = CreateButton("CollectPageButton", "NHẶT PHIẾU", formulaControls.transform,
                    font, new Vector2(0f, -347f), new Vector2(360f, 54f), AccentColor);
                Button formulaClose = CreateButton("FormulaCloseButton", "ĐÓNG (ESC)", formulaControls.transform,
                    font, new Vector2(0f, -386f), new Vector2(220f, 42f), new Color(0.20f, 0.28f, 0.26f, 1f));

                GameObject stationControls = CreateContainer("StationControls", panel.transform);
                Button reagentA = CreateButton("ReagentAButton", "MẪU A", stationControls.transform, font,
                    new Vector2(-300f, -104f), new Vector2(250f, 56f), AccentColor);
                Button reagentB = CreateButton("ReagentBButton", "MẪU B", stationControls.transform, font,
                    new Vector2(0f, -104f), new Vector2(250f, 56f), AccentColor);
                Button reagentC = CreateButton("ReagentCButton", "MẪU C", stationControls.transform, font,
                    new Vector2(300f, -104f), new Vector2(250f, 56f), AccentColor);
                Button clear = CreateButton("ClearSelectionButton", "XÓA LỰA CHỌN", stationControls.transform, font,
                    new Vector2(-180f, -185f), new Vector2(300f, 52f), new Color(0.29f, 0.36f, 0.34f, 1f));
                Button mix = CreateButton("MixButton", "PHA CHẾ VACCINE", stationControls.transform, font,
                    new Vector2(180f, -185f), new Vector2(360f, 52f), new Color(0.08f, 0.42f, 0.31f, 1f));
                Button roleAction = CreateButton("RoleActionButton", "KIỂM TRA THIẾT BỊ", stationControls.transform, font,
                    new Vector2(0f, -263f), new Vector2(420f, 50f), new Color(0.63f, 0.35f, 0.12f, 1f));
                Button stationClose = CreateButton("StationCloseButton", "ĐÓNG (ESC)", stationControls.transform, font,
                    new Vector2(0f, -347f), new Vector2(220f, 42f), new Color(0.20f, 0.28f, 0.26f, 1f));

                ChemicalTaskUI ui = canvasObject.AddComponent<ChemicalTaskUI>();
                SerializedObject serialized = new SerializedObject(ui);
                SetObjectReference(serialized, "titleText", title);
                SetObjectReference(serialized, "instructionsText", instructions);
                SetObjectReference(serialized, "statusText", status);
                SetObjectReference(serialized, "sequenceText", sequence);
                SetObjectReference(serialized, "formulaImage", formulaImage);
                SetObjectReference(serialized, "formulaControls", formulaControls);
                SetObjectReference(serialized, "stationControls", stationControls);
                SetObjectReference(serialized, "collectPageButton", collectPage);
                SetObjectReference(serialized, "formulaCloseButton", formulaClose);
                SetObjectReference(serialized, "reagentAButton", reagentA);
                SetObjectReference(serialized, "reagentBButton", reagentB);
                SetObjectReference(serialized, "reagentCButton", reagentC);
                SetObjectReference(serialized, "clearSelectionButton", clear);
                SetObjectReference(serialized, "mixButton", mix);
                SetObjectReference(serialized, "roleActionButton", roleAction);
                SetObjectReference(serialized, "closeButton", stationClose);
                TMP_Text roleLabel = roleAction.GetComponentInChildren<TMP_Text>();
                SetObjectReference(serialized, "roleActionLabel", roleLabel);
                serialized.ApplyModifiedPropertiesWithoutUndo();

                formulaControls.SetActive(false);
                stationControls.SetActive(false);
                EnsureAssetFolder("Assets/Resources");
                EnsureAssetFolder("Assets/Resources/UI");
                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(canvasObject, PrefabPath);
                if (savedPrefab == null)
                    throw new InvalidOperationException("Unity failed to save the chemical task UI prefab.");
                AssetDatabase.SaveAssets();
                Debug.Log($"Rebuilt chemical task UI prefab at {PrefabPath}.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvasObject);
            }
        }

        private static void EnsureAssetFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int separator = path.LastIndexOf('/');
            string parent = path.Substring(0, separator);
            string name = path.Substring(separator + 1);
            EnsureAssetFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        private static void SetObjectReference(SerializedObject owner, string propertyName, UnityEngine.Object value)
        {
            SerializedProperty property = owner.FindProperty(propertyName);
            if (property == null) throw new InvalidOperationException("Missing UI prefab field: " + propertyName);
            property.objectReferenceValue = value;
        }

        private static Image CreateImage(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPosition,
            Vector2 size,
            Color color)
        {
            GameObject child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            child.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)child.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            Image image = child.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static RawImage CreateRawImage(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            GameObject frame = new GameObject(name + "Frame", typeof(RectTransform));
            frame.transform.SetParent(parent, false);
            RectTransform frameRect = (RectTransform)frame.transform;
            frameRect.anchorMin = frameRect.anchorMax = new Vector2(0.5f, 0.5f);
            frameRect.pivot = new Vector2(0.5f, 0.5f);
            frameRect.anchoredPosition = position;
            frameRect.sizeDelta = size;

            GameObject child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage),
                typeof(AspectRatioFitter));
            child.transform.SetParent(frame.transform, false);
            RectTransform rect = (RectTransform)child.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            RawImage image = child.GetComponent<RawImage>();
            image.color = color;
            image.raycastTarget = false;
            AspectRatioFitter aspectFitter = child.GetComponent<AspectRatioFitter>();
            aspectFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspectFitter.aspectRatio = size.x / size.y;
            return image;
        }

        private static TMP_Text CreateText(
            string name,
            Transform parent,
            TMP_FontAsset font,
            Vector2 position,
            Vector2 size,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment,
            FontStyles style)
        {
            GameObject child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            child.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)child.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            TextMeshProUGUI text = child.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = style;
            text.enableWordWrapping = true;
            text.raycastTarget = false;
            return text;
        }

        private static GameObject CreateContainer(string name, Transform parent)
        {
            GameObject child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)child.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return child;
        }

        private static Button CreateButton(
            string name,
            string label,
            Transform parent,
            TMP_FontAsset font,
            Vector2 position,
            Vector2 size,
            Color color)
        {
            Image image = CreateImage(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                position, size, color);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = color,
                highlightedColor = Color.Lerp(color, Color.white, 0.16f),
                pressedColor = Color.Lerp(color, Color.black, 0.16f),
                selectedColor = Color.Lerp(color, Color.white, 0.1f),
                disabledColor = new Color(color.r, color.g, color.b, 0.45f),
                colorMultiplier = 1f,
                fadeDuration = 0.12f
            };
            TMP_Text text = CreateText("Label", image.transform, font, Vector2.zero, size - new Vector2(20f, 10f),
                20f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            text.text = label;
            RectTransform textRect = (RectTransform)text.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;
            textRect.offsetMin = new Vector2(10f, 5f);
            textRect.offsetMax = new Vector2(-10f, -5f);
            return button;
        }
    }
}
#endif
