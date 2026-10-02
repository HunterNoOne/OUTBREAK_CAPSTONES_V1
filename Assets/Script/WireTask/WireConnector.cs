using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Outbreak.WireTask
{
    /// <summary>
    /// Gắn lên mỗi đầu dây (WireEndpoint) ở phía BÊN TRÁI của WireCanvas.
    /// Người chơi bấm-giữ và kéo tới socket bên phải cùng màu để nối dây.
    ///
    /// DragLine hoạt động như sau:
    ///   - Khi bắt đầu kéo, DragLine được re-parent lên WirePanel (hoặc WireCanvas root)
    ///     để thoát khỏi local space của WireEndpoint.
    ///   - Pivot của DragLine phải là (0, 0.5) — đầu trái là gốc, kéo dài sang phải.
    ///   - anchoredPosition = vị trí tâm của WireEndpoint trong parent mới.
    ///   - sizeDelta.x = khoảng cách từ endpoint đến con trỏ chuột.
    ///   - localEulerAngles.z = góc quay theo hướng con trỏ chuột.
    ///
    /// Cấu trúc UI cần có trong WireCanvas:
    ///   WireCanvas
    ///     └─ WirePanel
    ///          ├─ LeftSide
    ///          │    ├─ WireEndpoint_Red    (Image + WireConnector [color=Red])
    ///          │    │    └─ DragLine       (Image, pivot=(0,0.5), width nhỏ ~6px)
    ///          │    ├─ WireEndpoint_Yellow
    ///          │    │    └─ DragLine
    ///          │    ├─ WireEndpoint_Blue
    ///          │    │    └─ DragLine
    ///          │    └─ WireEndpoint_Orange
    ///          │         └─ DragLine
    ///          └─ RightSide
    ///               ├─ WireSocket_Red    (Image + WireSocket [color=Red])
    ///               ├─ WireSocket_Yellow
    ///               ├─ WireSocket_Blue
    ///               └─ WireSocket_Orange
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class WireConnector : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler,
        IPointerEnterHandler, IPointerExitHandler
    {
        // ── Inspector ─────────────────────────────────────────────────────
        [Header("Wire Settings")]
        [Tooltip("Màu dây của đầu nối này")]
        [SerializeField] public WireTaskManager.WireColor wireColor;

        [Header("Drag Line Visual")]
        [Tooltip("Image con dùng để vẽ đường dây khi kéo.\n" +
                 "Đặt pivot = (0, 0.5). Không cần gán — tự tìm con tên 'DragLine'.")]
        [SerializeField] private RectTransform dragLine;

        [Tooltip("Độ dày đường dây kéo (pixel)")]
        [SerializeField] private float lineThickness = 6f;

        [Header("Wire Color Tint")]
        [Tooltip("Màu của đường dây khi kéo — nên khớp với màu dây")]
        [SerializeField] private Color dragLineColor = Color.white;

        [Header("Visual Feedback")]
        [SerializeField] private Color normalColor    = Color.white;
        [SerializeField] private Color hoverColor     = new Color(1f, 1f, 0.5f, 1f);
        [SerializeField] private Color draggingColor  = new Color(0.7f, 0.7f, 0.7f, 1f);
        [SerializeField] private Color connectedColor = new Color(0.3f, 1f, 0.3f, 1f);

        // ── Private ───────────────────────────────────────────────────────
        private Image          _image;
        private Image          _dragLineImage;
        private Canvas         _rootCanvas;
        private RectTransform  _dragLineOriginalParent;   // parent gốc (WireEndpoint)
        private Transform      _dragLinePanelParent;      // parent khi đang kéo (WirePanel)
        private bool           _isDragging  = false;
        private bool           _isConnected = false;

        // ─────────────────────────────────────────────────────────────────

        private void Awake()
        {
            _image = GetComponent<Image>();

            // Tự tìm DragLine nếu chưa gán trong Inspector
            if (dragLine == null)
            {
                Transform found = transform.Find("DragLine");
                if (found != null)
                    dragLine = found as RectTransform;
            }

            if (dragLine != null)
            {
                _dragLineImage          = dragLine.GetComponent<Image>();
                _dragLineOriginalParent = dragLine.parent as RectTransform;

                // Đặt màu đường dây
                if (_dragLineImage != null)
                    _dragLineImage.color = dragLineColor;

                dragLine.gameObject.SetActive(false);
            }

            // Tìm root Canvas
            _rootCanvas = GetComponentInParent<Canvas>();
            if (_rootCanvas != null)
            {
                Canvas root = _rootCanvas.rootCanvas;
                if (root != null) _rootCanvas = root;
            }

            // Tìm WirePanel (cha của LeftSide) để làm parent khi kéo
            // Hierarchy: WireCanvas → WirePanel → LeftSide → WireEndpoint
            // → đi lên 2 cấp từ WireEndpoint = WirePanel
            Transform panelCandidate = transform.parent?.parent; // LeftSide → WirePanel
            if (panelCandidate != null && panelCandidate.GetComponent<RectTransform>() != null)
                _dragLinePanelParent = panelCandidate;
            else
                _dragLinePanelParent = _rootCanvas != null ? _rootCanvas.transform : transform.parent;

            SetVisualState(VisualState.Normal);
        }

        private void OnEnable()
        {
            if (WireTaskManager.Instance != null)
                WireTaskManager.Instance.OnWireTaskReset += HandleReset;
        }

        private void OnDisable()
        {
            if (WireTaskManager.Instance != null)
                WireTaskManager.Instance.OnWireTaskReset -= HandleReset;

            // Dọn dẹp nếu đang kéo dở khi bị disable
            if (_isDragging)
                CancelDrag();
        }

        // ── Drag Handlers ─────────────────────────────────────────────────

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_isConnected) return;
            if (WireTaskManager.Instance == null) return;
            if (WireTaskManager.Instance.IsColorConnected(wireColor)) return;

            _isDragging = true;
            SetVisualState(VisualState.Dragging);

            if (dragLine == null) return;

            // Re-parent DragLine lên WirePanel để thoát khỏi local transform của endpoint
            dragLine.SetParent(_dragLinePanelParent, worldPositionStays: true);

            // Đặt pivot về (0, 0.5) để gốc là đầu trái đường dây
            dragLine.pivot = new Vector2(0f, 0.5f);

            // Đặt scale về 1 (tránh bị ảnh hưởng bởi scale của parent cũ)
            dragLine.localScale = Vector3.one;

            dragLine.gameObject.SetActive(true);

            UpdateDragLine(eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging) return;
            UpdateDragLine(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_isDragging) return;
            _isDragging = false;

            // Ẩn và trả DragLine về parent gốc
            RestoreDragLine();

            // Tìm socket dưới con trỏ
            WireSocket targetSocket = GetSocketUnderPointer(eventData);
            if (targetSocket != null)
            {
                if (WireTaskManager.Instance != null)
                    WireTaskManager.Instance.TryConnect(wireColor, targetSocket.SocketColor);
            }
            else
            {
                SetVisualState(VisualState.Normal);
            }
        }

        // ── Pointer Handlers ──────────────────────────────────────────────

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_isDragging && !_isConnected)
                SetVisualState(VisualState.Hover);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_isDragging && !_isConnected)
                SetVisualState(VisualState.Normal);
        }

        // ── Public API ────────────────────────────────────────────────────

        public void MarkConnected()
        {
            _isConnected = true;
            _isDragging  = false;
            SetVisualState(VisualState.Connected);
            RestoreDragLine();
        }

        public void ResetConnector()
        {
            _isConnected = false;
            _isDragging  = false;
            SetVisualState(VisualState.Normal);
            RestoreDragLine();
        }

        // ── Private Helpers ───────────────────────────────────────────────

        private void HandleReset() => ResetConnector();

        private void CancelDrag()
        {
            _isDragging = false;
            SetVisualState(VisualState.Normal);
            RestoreDragLine();
        }

        /// <summary>Ẩn DragLine và trả về parent gốc (WireEndpoint).</summary>
        private void RestoreDragLine()
        {
            if (dragLine == null) return;

            dragLine.gameObject.SetActive(false);

            // Trả về parent gốc nếu đã bị re-parent
            if (_dragLineOriginalParent != null && dragLine.parent != _dragLineOriginalParent)
            {
                dragLine.SetParent(_dragLineOriginalParent, worldPositionStays: false);
                dragLine.anchoredPosition = Vector2.zero;
                dragLine.localScale       = Vector3.one;
                dragLine.localEulerAngles = Vector3.zero;
            }
        }

        /// <summary>
        /// Tính toán vị trí và góc của DragLine để vẽ đường thẳng
        /// từ tâm WireEndpoint đến vị trí con trỏ chuột.
        /// DragLine đã được re-parent lên WirePanel nên dùng local space của WirePanel.
        /// </summary>
        private void UpdateDragLine(Vector2 screenPointerPos)
        {
            if (dragLine == null || _rootCanvas == null) return;

            Camera uiCamera = _rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : _rootCanvas.worldCamera;

            RectTransform panelRect = _dragLinePanelParent as RectTransform;
            if (panelRect == null) return;

            // Chuyển vị trí con trỏ sang local space của WirePanel
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                panelRect,
                screenPointerPos,
                uiCamera,
                out Vector2 pointerInPanel
            );

            // Chuyển vị trí world của WireEndpoint (transform.position) sang local space của WirePanel
            Vector2 endpointScreenPos = RectTransformUtility.WorldToScreenPoint(uiCamera, transform.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                panelRect,
                endpointScreenPos,
                uiCamera,
                out Vector2 originInPanel
            );

            // Hướng và khoảng cách
            Vector2 dir      = pointerInPanel - originInPanel;
            float   distance = dir.magnitude;
            float   angle    = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            // Đặt DragLine: gốc ở endpoint, kéo dài đến con trỏ
            dragLine.anchoredPosition = originInPanel;
            dragLine.sizeDelta        = new Vector2(distance, lineThickness);
            dragLine.localEulerAngles = new Vector3(0f, 0f, angle);
        }

        /// <summary>Tìm WireSocket nằm dưới con trỏ khi thả dây.</summary>
        private WireSocket GetSocketUnderPointer(PointerEventData eventData)
        {
            foreach (var go in eventData.hovered)
            {
                var socket = go.GetComponent<WireSocket>();
                if (socket != null) return socket;
                socket = go.GetComponentInParent<WireSocket>();
                if (socket != null) return socket;
            }
            return null;
        }

        // ── Visual State ──────────────────────────────────────────────────

        private enum VisualState { Normal, Hover, Dragging, Connected }

        private void SetVisualState(VisualState state)
        {
            if (_image == null) return;
            switch (state)
            {
                case VisualState.Normal:    _image.color = normalColor;    break;
                case VisualState.Hover:     _image.color = hoverColor;     break;
                case VisualState.Dragging:  _image.color = draggingColor;  break;
                case VisualState.Connected: _image.color = connectedColor; break;
            }
        }
    }
}
