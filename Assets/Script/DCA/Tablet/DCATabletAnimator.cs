using System;
using System.Collections;
using UnityEngine;

namespace OUTBREAK.DCA
{

    public sealed class DCATabletAnimator
    {
        private const float OpenDuration = 0.22f;
        private const float CloseDuration = 0.16f;
        private const float OpenStartScale = 0.88f;
        private const float CloseEndScale = 0.92f;
        private const float OpenSlideOffsetY = -35f;
        private const float CloseSlideOffsetY = -25f;

        private CanvasGroup _panelCanvasGroup;
        private RectTransform _animPanelRect;
        private Vector2 _baseAnchoredPos;
        private bool _hasBasePos;
        private Coroutine _activeCoroutine;
        private bool _isAnimatingClose;

        public CanvasGroup PanelCanvasGroup => _panelCanvasGroup;
        public RectTransform AnimPanelRect => _animPanelRect;
        public bool IsAnimatingClose => _isAnimatingClose;

        /// <summary>Tìm và lưu tham chiếu Main_Dashboard_Panel cùng CanvasGroup (tự tạo nếu thiếu).</summary>
        public void EnsureTargets(Transform root)
        {
            if (root == null) return;

            if (_animPanelRect == null)
            {
                Transform mainPanel = FindChildTransform(root, "Main_Dashboard_Panel");
                _animPanelRect = mainPanel != null
                    ? mainPanel.GetComponent<RectTransform>()
                    : root.GetComponent<RectTransform>();
            }

            if (_animPanelRect != null && !_hasBasePos)
            {
                _baseAnchoredPos = _animPanelRect.anchoredPosition;
                _hasBasePos = true;
            }

            if (_panelCanvasGroup == null && _animPanelRect != null)
                _panelCanvasGroup = _animPanelRect.GetComponent<CanvasGroup>();
            if (_panelCanvasGroup == null)
                _panelCanvasGroup = root.GetComponentInChildren<CanvasGroup>(true);
            if (_panelCanvasGroup == null)
                _panelCanvasGroup = root.GetComponent<CanvasGroup>();
            if (_panelCanvasGroup == null)
            {
                GameObject targetObj = _animPanelRect != null ? _animPanelRect.gameObject : root.gameObject;
                _panelCanvasGroup = targetObj.AddComponent<CanvasGroup>();
            }
        }

        /// <summary>Phát hiệu ứng mở mượt (bật tương tác chuột ngay lập tức để người chơi không phải chờ).</summary>
        public void PlayOpen(MonoBehaviour host)
        {
            if (host == null) return;

            EnsureTargets(host.transform);
            StopCurrent(host);
            _isAnimatingClose = false;

            SetInteractable(true);

            if (host.gameObject.activeInHierarchy)
            {
                _activeCoroutine = host.StartCoroutine(AnimateOpenRoutine());
            }
            else
            {
                ApplyFrame(1f, 1f, 0f);
            }
        }

        /// <summary>Phát hiệu ứng đóng mượt và luôn đảm bảo gọi <paramref name="onComplete"/> khi kết thúc.</summary>
        public void PlayClose(MonoBehaviour host, Action onComplete)
        {
            if (host == null)
            {
                _isAnimatingClose = false;
                onComplete?.Invoke();
                return;
            }

            EnsureTargets(host.transform);

            if (_isAnimatingClose || !host.gameObject.activeInHierarchy)
            {
                StopCurrent(host);
                _isAnimatingClose = false;
                SnapHidden();
                onComplete?.Invoke();
                return;
            }

            StopCurrent(host);
            _isAnimatingClose = true;
            _activeCoroutine = host.StartCoroutine(AnimateCloseRoutine(onComplete));
        }

        /// <summary>Đưa panel ngay lập tức về trạng thái ẩn sạch (alpha = 0, tắt raycast, trả vị trí gốc).</summary>
        public void SnapHidden()
        {
            SetInteractable(false);
            ApplyFrame(0f, 1f, 0f);
        }

        /// <summary>Hủy coroutine đang chạy và trả transform về trạng thái mặc định.</summary>
        public void Cancel(MonoBehaviour host)
        {
            StopCurrent(host);
            _isAnimatingClose = false;
            ApplyFrame(_panelCanvasGroup != null ? _panelCanvasGroup.alpha : 1f, 1f, 0f);
        }

        private void StopCurrent(MonoBehaviour host)
        {
            if (_activeCoroutine != null && host != null)
            {
                host.StopCoroutine(_activeCoroutine);
            }
            _activeCoroutine = null;
        }

        private IEnumerator AnimateOpenRoutine()
        {
            SetInteractable(true);
            ApplyFrame(0f, OpenStartScale, OpenSlideOffsetY);

            float elapsed = 0f;
            while (elapsed < OpenDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / OpenDuration);

                float alpha = EaseOutCubic(t);
                float scale = Mathf.LerpUnclamped(OpenStartScale, 1f, EaseOutBack(t));
                float offsetY = Mathf.LerpUnclamped(OpenSlideOffsetY, 0f, alpha);
                ApplyFrame(alpha, scale, offsetY);

                yield return null;
            }

            ApplyFrame(1f, 1f, 0f);
            _activeCoroutine = null;
        }

        private IEnumerator AnimateCloseRoutine(Action onComplete)
        {
            SetInteractable(false);

            float startAlpha = _panelCanvasGroup != null ? _panelCanvasGroup.alpha : 1f;
            float startScale = _animPanelRect != null ? _animPanelRect.localScale.x : 1f;
            float startOffsetY = (_animPanelRect != null && _hasBasePos)
                ? _animPanelRect.anchoredPosition.y - _baseAnchoredPos.y
                : 0f;

            float elapsed = 0f;
            while (elapsed < CloseDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / CloseDuration);
                float ease = SmoothStep(t);

                float alpha = Mathf.Lerp(startAlpha, 0f, ease);
                float scale = Mathf.Lerp(startScale, CloseEndScale, ease);
                float offsetY = Mathf.Lerp(startOffsetY, CloseSlideOffsetY, ease);
                ApplyFrame(alpha, scale, offsetY);

                yield return null;
            }

            SnapHidden();
            _isAnimatingClose = false;
            _activeCoroutine = null;
            onComplete?.Invoke();
        }

        /// <summary>Áp dụng trực tiếp 1 khung hình hiệu ứng (alpha, scale, độ lệch trục Y) lên UI.</summary>
        private void ApplyFrame(float alpha, float scale, float offsetY)
        {
            if (_panelCanvasGroup != null)
            {
                _panelCanvasGroup.alpha = alpha;
            }

            if (_animPanelRect != null)
            {
                _animPanelRect.localScale = new Vector3(scale, scale, 1f);
                if (_hasBasePos)
                {
                    _animPanelRect.anchoredPosition = new Vector2(_baseAnchoredPos.x, _baseAnchoredPos.y + offsetY);
                }
            }
        }

        private void SetInteractable(bool enabled)
        {
            if (_panelCanvasGroup == null) return;
            _panelCanvasGroup.interactable = enabled;
            _panelCanvasGroup.blocksRaycasts = enabled;
        }

        // ── Pure Easing Math Helpers ─────────────────────────────────────

        private static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.35f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        private static float SmoothStep(float t) => t * t * (3f - 2f * t);

        private static Transform FindChildTransform(Transform parent, string name)
        {
            if (parent == null) return null;
            var all = parent.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name.Equals(name, StringComparison.OrdinalIgnoreCase))
                    return all[i];
            }
            return null;
        }
    }
}
