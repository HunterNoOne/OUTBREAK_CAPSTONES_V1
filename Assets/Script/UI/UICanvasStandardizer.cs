using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace OUTBREAK.UI
{
    /// <summary>
    /// Chuẩn hóa toàn bộ Canvas UI trong game để không bị co rút hoặc méo mó khi thay đổi độ phân giải màn hình.
    /// Thiết lập chuẩn:
    /// - UI Scale Mode: Scale With Screen Size
    /// - Reference Resolution: 1920 x 1080
    /// - Screen Match Mode: Match Width Or Height
    /// - Match: 0.5
    /// Tự động chạy khi khởi động game và mỗi khi chuyển Scene.
    /// </summary>
    public static class UICanvasStandardizer
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            StandardizeAllCanvases();
        }

        public static void StandardizeCanvas(Canvas canvas)
        {
            if (canvas == null) return;

            // Nếu canvas ở WorldSpace (ví dụ bảng tên trên đầu nhân vật), không thêm CanvasScaler
            if (canvas.renderMode == RenderMode.WorldSpace) return;

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        public static void StandardizeAllCanvases()
        {
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            foreach (var canvas in canvases)
            {
                StandardizeCanvas(canvas);
            }
        }
    }
}
