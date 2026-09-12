using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Outbreak.EditorTools
{
    public static class InteractionUISetup
    {
        [MenuItem("Tools/Outbreak/Create Interaction HUD Canvas")]
        public static void CreateInteractionHUD()
        {
            // Tìm Canvas hiện tại hoặc tạo mới
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            GameObject canvasGO;

            if (canvas == null)
            {
                canvasGO = new GameObject("Interaction_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = canvasGO.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;

                var scaler = canvasGO.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
            }
            else
            {
                canvasGO = canvas.gameObject;
            }

            // Kiểm tra xem đã có InteractionUI chưa
            var existingUI = canvasGO.GetComponentInChildren<Outbreak.Interaction.InteractionUI>(true);
            if (existingUI != null)
            {
                Selection.activeGameObject = existingUI.gameObject;
                Debug.Log("[InteractionUISetup] InteractionUI đã tồn tại trong Canvas!");
                return;
            }

            // Container chính
            GameObject root = new GameObject("InteractionHUD", typeof(RectTransform), typeof(Outbreak.Interaction.InteractionUI));
            root.transform.SetParent(canvasGO.transform, false);

            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 0.35f);
            rootRect.anchorMax = new Vector2(0.5f, 0.35f);
            rootRect.sizeDelta = new Vector2(400, 100);

            // Text Prompt
            GameObject textGO = new GameObject("PromptText", typeof(TextMeshProUGUI));
            textGO.transform.SetParent(root.transform, false);
            TextMeshProUGUI promptText = textGO.GetComponent<TextMeshProUGUI>();
            promptText.text = "[E] Tương tác";
            promptText.fontSize = 24;
            promptText.alignment = TextAlignmentOptions.Center;
            promptText.color = Color.white;

            RectTransform textRect = textGO.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0, 0.4f);
            textRect.anchorMax = new Vector2(1, 1);
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            // Progress Bar Container
            GameObject barContainer = new GameObject("ProgressBar", typeof(RectTransform), typeof(Image));
            barContainer.transform.SetParent(root.transform, false);
            Image bgImage = barContainer.GetComponent<Image>();
            bgImage.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);

            RectTransform barRect = barContainer.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0.1f, 0.1f);
            barRect.anchorMax = new Vector2(0.9f, 0.35f);
            barRect.offsetMin = Vector2.zero;
            barRect.offsetMax = Vector2.zero;

            // Fill Image
            GameObject fillGO = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGO.transform.SetParent(barContainer.transform, false);
            Image fillImage = fillGO.GetComponent<Image>();
            fillImage.color = new Color(0.2f, 0.8f, 0.4f, 1f);
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillAmount = 0f;

            RectTransform fillRect = fillGO.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            // Crosshair Dot (Tâm ngắm chấm tròn ở giữa màn hình)
            GameObject crosshairGO = new GameObject("CrosshairDot", typeof(RectTransform), typeof(Image));
            crosshairGO.transform.SetParent(canvasGO.transform, false);
            RectTransform crosshairRect = crosshairGO.GetComponent<RectTransform>();
            crosshairRect.anchorMin = new Vector2(0.5f, 0.5f);
            crosshairRect.anchorMax = new Vector2(0.5f, 0.5f);
            crosshairRect.pivot = new Vector2(0.5f, 0.5f);
            crosshairRect.anchoredPosition = Vector2.zero;
            crosshairRect.sizeDelta = new Vector2(7f, 7f);

            Image crosshairImg = crosshairGO.GetComponent<Image>();
            crosshairImg.sprite = Outbreak.Interaction.InteractionUI.GetOrCreateCircleSprite(32);
            crosshairImg.color = new Color(1f, 1f, 1f, 0.9f);
            crosshairImg.raycastTarget = false;

            // Setup serialize fields qua SerializedObject
            var uiComp = root.GetComponent<Outbreak.Interaction.InteractionUI>();
            SerializedObject so = new SerializedObject(uiComp);
            so.FindProperty("rootContainer").objectReferenceValue = root;
            so.FindProperty("promptText").objectReferenceValue = promptText;
            so.FindProperty("progressFillImage").objectReferenceValue = fillImage;
            so.FindProperty("progressContainer").objectReferenceValue = barContainer;
            so.FindProperty("crosshairImage").objectReferenceValue = crosshairImg;
            so.ApplyModifiedProperties();

            Undo.RegisterCreatedObjectUndo(root, "Create Interaction HUD");
            Undo.RegisterCreatedObjectUndo(crosshairGO, "Create Crosshair Dot");
            Selection.activeGameObject = root;

            Debug.Log("[InteractionUISetup] Đã tạo thành công Interaction HUD Canvas với Text, Progress Bar và Crosshair Dot!");
        }
    }
}
