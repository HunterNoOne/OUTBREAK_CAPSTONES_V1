using Outbreak.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.EditorTools
{
    public static class FormulaOverlayUIBuilder
    {
        private const string CombineButtonName = "Mg4_CombineFormulaButton";
        private const string OverlayRootName = "FormulaOverlayMinigame";

        private const float LightTableMargin = 28f;
        private static readonly Vector2 LayerSize = new Vector2(960f, 500f);
        private static readonly Vector2 LayerOffset = Vector2.zero;

        [MenuItem("OUTBREAK/UI/Setup Formula Overlay Minigame (1-Click)")]
        public static void SetupFormulaOverlayMinigame()
        {
            InventoryUIManager inventoryUI = Object.FindFirstObjectByType<InventoryUIManager>(FindObjectsInactive.Include);
            Canvas rootCanvas = ResolveRootCanvas(inventoryUI);

            if (rootCanvas == null)
            {
                Debug.LogWarning("[FormulaOverlayUIBuilder] No Canvas found in the current scene. Open a scene with a Canvas before running.");
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Setup Formula Overlay Minigame");

            if (inventoryUI != null)
            {
                RemoveLegacyCombineButton(inventoryUI, rootCanvas);
            }

            FormulaOverlayMinigameUI overlayUI = SetupOverlayPanel(rootCanvas);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(rootCanvas.gameObject.scene);
            Selection.activeGameObject = overlayUI.gameObject;

            Debug.Log(
                $"[FormulaOverlayUIBuilder] FormulaOverlayMinigameUI setup complete on Canvas '{rootCanvas.name}'.");
        }

        private static Canvas ResolveRootCanvas(InventoryUIManager inventoryUI)
        {
            if (inventoryUI != null)
            {
                if (inventoryUI.rootCanvas != null)
                {
                    return inventoryUI.rootCanvas.rootCanvas != null
                        ? inventoryUI.rootCanvas.rootCanvas
                        : inventoryUI.rootCanvas;
                }

                Canvas parentCanvas = inventoryUI.GetComponentInParent<Canvas>(true);
                if (parentCanvas != null)
                {
                    return parentCanvas.rootCanvas != null ? parentCanvas.rootCanvas : parentCanvas;
                }
            }

            Canvas anyCanvas = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
            if (anyCanvas != null)
            {
                return anyCanvas.rootCanvas != null ? anyCanvas.rootCanvas : anyCanvas;
            }

            return null;
        }

        private static void RemoveLegacyCombineButton(InventoryUIManager inventoryUI, Canvas rootCanvas)
        {
            Transform parent = inventoryUI.inventoryBagPanel != null
                ? inventoryUI.inventoryBagPanel.transform
                : rootCanvas.transform;

            Transform existingChild = parent.Find(CombineButtonName);
            if (existingChild != null)
            {
                Undo.DestroyObjectImmediate(existingChild.gameObject);
            }
        }

        private static FormulaOverlayMinigameUI SetupOverlayPanel(Canvas rootCanvas)
        {
            // Remove existing instance in scene to keep setup idempotent
            FormulaOverlayMinigameUI existingOverlay = Object.FindFirstObjectByType<FormulaOverlayMinigameUI>(FindObjectsInactive.Include);
            if (existingOverlay != null)
            {
                Undo.DestroyObjectImmediate(existingOverlay.gameObject);
            }

            Transform existingNamed = rootCanvas.transform.Find(OverlayRootName);
            if (existingNamed != null)
            {
                Undo.DestroyObjectImmediate(existingNamed.gameObject);
            }

            // 1. FormulaOverlayMinigame (Root + Component)
            GameObject overlayGO = new GameObject(OverlayRootName, typeof(RectTransform), typeof(FormulaOverlayMinigameUI));
            overlayGO.transform.SetParent(rootCanvas.transform, false);
            Undo.RegisterCreatedObjectUndo(overlayGO, "Create FormulaOverlayMinigame");
            StretchFull(overlayGO.GetComponent<RectTransform>());

            FormulaOverlayMinigameUI overlayUI = overlayGO.GetComponent<FormulaOverlayMinigameUI>();

            // 2. RootPanel (Full-screen dark translucent backdrop, initially inactive)
            GameObject rootPanelGO = new GameObject("RootPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            rootPanelGO.transform.SetParent(overlayGO.transform, false);
            StretchFull(rootPanelGO.GetComponent<RectTransform>());
            Image backdrop = rootPanelGO.GetComponent<Image>();
            backdrop.color = new Color(0.02f, 0.04f, 0.07f, 0.86f);
            backdrop.raycastTarget = true;

            // 3. LightTable (Full-screen stretched card with small margin, dark slate background)
            GameObject lightTableGO = new GameObject("LightTable", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            lightTableGO.transform.SetParent(rootPanelGO.transform, false);
            RectTransform lightTableRect = lightTableGO.GetComponent<RectTransform>();
            lightTableRect.anchorMin = Vector2.zero;
            lightTableRect.anchorMax = Vector2.one;
            lightTableRect.pivot = new Vector2(0.5f, 0.5f);
            lightTableRect.offsetMin = new Vector2(LightTableMargin, LightTableMargin);
            lightTableRect.offsetMax = new Vector2(-LightTableMargin, -LightTableMargin);

            Image lightTableBg = lightTableGO.GetComponent<Image>();
            lightTableBg.color = new Color(0.09f, 0.12f, 0.16f, 0.98f);
            lightTableBg.raycastTarget = true;

            // 4. Layer1_Base (Fixed base panel + TMP_Text)
            TMP_Text layer1Text = CreateLayer(
                lightTableGO.transform,
                "Layer1_Base",
                new Color(0.05f, 0.08f, 0.11f, 0.92f),
                bgRaycastTarget: false,
                new Color(0.84f, 0.91f, 0.96f, 1f),
                out _);

            // 5. Layer2_FilmA (Draggable cyan translucent film)
            TMP_Text layer2Text = CreateLayer(
                lightTableGO.transform,
                "Layer2_FilmA",
                new Color(0.14f, 0.76f, 0.95f, 0.14f),
                bgRaycastTarget: true,
                new Color(0.45f, 0.92f, 1f, 0.95f),
                out RectTransform layer2Rect);

            // 6. Layer3_FilmB (Draggable amber translucent film)
            TMP_Text layer3Text = CreateLayer(
                lightTableGO.transform,
                "Layer3_FilmB",
                new Color(0.98f, 0.72f, 0.18f, 0.14f),
                bgRaycastTarget: true,
                new Color(1f, 0.85f, 0.42f, 0.95f),
                out RectTransform layer3Rect);

            // 7. StatusText (1-line status bar at bottom)
            GameObject statusGO = new GameObject("StatusText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            statusGO.transform.SetParent(lightTableGO.transform, false);
            RectTransform statusRect = statusGO.GetComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0f, 0f);
            statusRect.anchorMax = new Vector2(1f, 0f);
            statusRect.pivot = new Vector2(0.5f, 0f);
            statusRect.offsetMin = new Vector2(28f, 14f);
            statusRect.offsetMax = new Vector2(-28f, 58f);

            TextMeshProUGUI statusText = statusGO.GetComponent<TextMeshProUGUI>();
            statusText.text = "Drag Layer 2 (Cyan) and Layer 3 (Amber) to align [+] with Layer 1.";
            statusText.fontSize = 20f;
            statusText.alignment = TextAlignmentOptions.Center;
            statusText.color = new Color(0.68f, 0.78f, 0.86f, 1f);
            statusText.raycastTarget = false;

            // 8. CloseButton (Top-right)
            Button closeButton = CreateCloseButton(lightTableGO.transform);

            // Initially inactive
            rootPanelGO.SetActive(false);

            // Wire all [SerializeField] references via SerializedObject
            SerializedObject overlaySO = new SerializedObject(overlayUI);
            overlaySO.FindProperty("rootPanel").objectReferenceValue = rootPanelGO;
            overlaySO.FindProperty("layer1Text").objectReferenceValue = layer1Text;
            overlaySO.FindProperty("layer2Rect").objectReferenceValue = layer2Rect;
            overlaySO.FindProperty("layer2Text").objectReferenceValue = layer2Text;
            overlaySO.FindProperty("layer3Rect").objectReferenceValue = layer3Rect;
            overlaySO.FindProperty("layer3Text").objectReferenceValue = layer3Text;
            overlaySO.FindProperty("statusText").objectReferenceValue = statusText;
            overlaySO.FindProperty("closeButton").objectReferenceValue = closeButton;
            overlaySO.ApplyModifiedProperties();
            EditorUtility.SetDirty(overlayUI);

            return overlayUI;
        }

        private static TMP_Text CreateLayer(
            Transform parent,
            string name,
            Color panelColor,
            bool bgRaycastTarget,
            Color textColor,
            out RectTransform layerRect)
        {
            GameObject layerGO = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            layerGO.transform.SetParent(parent, false);

            layerRect = layerGO.GetComponent<RectTransform>();
            layerRect.anchorMin = new Vector2(0.5f, 0.5f);
            layerRect.anchorMax = new Vector2(0.5f, 0.5f);
            layerRect.pivot = new Vector2(0.5f, 0.5f);
            layerRect.anchoredPosition = LayerOffset;
            layerRect.sizeDelta = LayerSize;

            Image bg = layerGO.GetComponent<Image>();
            bg.color = panelColor;
            bg.raycastTarget = bgRaycastTarget;

            GameObject textGO = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textGO.transform.SetParent(layerGO.transform, false);
            RectTransform textRect = textGO.GetComponent<RectTransform>();
            StretchFull(textRect);

            TextMeshProUGUI tmp = textGO.GetComponent<TextMeshProUGUI>();
            tmp.text = string.Empty;
            tmp.fontSize = 22f;
            tmp.alignment = TextAlignmentOptions.TopLeft;
            tmp.color = textColor;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.lineSpacing = 0f;
            tmp.paragraphSpacing = 0f;
            tmp.extraPadding = false;
            tmp.margin = new Vector4(28f, 24f, 28f, 20f);

            return tmp;
        }

        private static Button CreateCloseButton(Transform parent)
        {
            GameObject btnGO = new GameObject("CloseButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnGO.transform.SetParent(parent, false);

            RectTransform rect = btnGO.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-16f, -14f);
            rect.sizeDelta = new Vector2(110f, 42f);

            Image bg = btnGO.GetComponent<Image>();
            bg.color = new Color(0.52f, 0.16f, 0.18f, 0.92f);

            Button btn = btnGO.GetComponent<Button>();
            btn.targetGraphic = bg;

            GameObject labelGO = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            labelGO.transform.SetParent(btnGO.transform, false);
            StretchFull(labelGO.GetComponent<RectTransform>());

            TextMeshProUGUI label = labelGO.GetComponent<TextMeshProUGUI>();
            label.text = "CLOSE [X]";
            label.fontSize = 18f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.raycastTarget = false;

            return btn;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
