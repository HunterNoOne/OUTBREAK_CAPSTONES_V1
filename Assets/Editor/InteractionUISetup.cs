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
                scaler.matchWidthOrHeight = 0.5f;
            }
            else
            {
                canvasGO = canvas.gameObject;
            }

            // Kiểm tra xem đã có InteractionUI chưa
            var existingUI = canvasGO.GetComponentInChildren<Outbreak.Interaction.InteractionUI>(true);
            if (existingUI != null)
            {
                existingUI.EnsureUIStructure();
                existingUI.EnsureCrosshairConfigured();
                Selection.activeGameObject = existingUI.gameObject;
                Debug.Log("[InteractionUISetup] InteractionUI đã tồn tại và được đồng bộ giao diện Sci-Fi Glassmorphism!");
                return;
            }

            // Container chính: Panel_InteractionHUD
            GameObject root = new GameObject("Panel_InteractionHUD", typeof(RectTransform), typeof(Outbreak.Interaction.InteractionUI));
            root.transform.SetParent(canvasGO.transform, false);

            var uiComp = root.GetComponent<Outbreak.Interaction.InteractionUI>();
            uiComp.EnsureUIStructure();
            uiComp.EnsureCrosshairConfigured();

            Undo.RegisterCreatedObjectUndo(root, "Create Interaction HUD (Sci-Fi Glassmorphism)");
            Selection.activeGameObject = root;

            Debug.Log("[InteractionUISetup] Đã tạo thành công Panel_InteractionHUD chuẩn Sci-Fi Glassmorphism!");
        }
    }
}
