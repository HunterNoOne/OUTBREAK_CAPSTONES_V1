using UnityEngine;
using Outbreak.Minimap;

namespace Outbreak.UI
{
    /// <summary>
    /// Tự động đồng bộ ẩn/hiện GameObject theo trạng thái mở/đóng của MinimapController.
    /// Dùng cho Tactical_OuterFrame hoặc bất kỳ UI trang trí nào đi kèm Full Map.
    /// </summary>
    [DisallowMultipleComponent]
    public class MinimapVisibilitySync : MonoBehaviour
    {
        private CanvasGroup _canvasGroup;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
            {
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            if (Application.isPlaying)
            {
                bool isOpen = MinimapController.Instance != null && MinimapController.Instance.IsMapOpen;
                SetVisible(isOpen);
            }
        }

        private void OnEnable()
        {
            MinimapController.OnMapToggleStateChanged += HandleMapToggleStateChanged;

            if (Application.isPlaying)
            {
                bool isOpen = MinimapController.Instance != null && MinimapController.Instance.IsMapOpen;
                SetVisible(isOpen);
            }
        }

        private void OnDisable()
        {
            MinimapController.OnMapToggleStateChanged -= HandleMapToggleStateChanged;
        }

        private void HandleMapToggleStateChanged(bool isOpen)
        {
            SetVisible(isOpen);
        }

        public void SetVisible(bool visible)
        {
            if (_canvasGroup == null)
            {
                _canvasGroup = GetComponent<CanvasGroup>();
                if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            _canvasGroup.alpha = visible ? 1f : 0f;
            _canvasGroup.interactable = visible;
            _canvasGroup.blocksRaycasts = visible;
        }
    }
}
