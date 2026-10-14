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
        IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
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

        [Header("Dây rối (E-Box bị phá)")]
        [SerializeField] private Color tangledLineColor = new Color(0.85f, 0.1f, 0.05f, 1f);
        [SerializeField] private Color tangledEndpointColor = new Color(1f, 0.35f, 0.2f, 1f);

        // ── Private ───────────────────────────────────────────────────────
        private Image          _image;
        private Image          _dragLineImage;
        private Canvas         _rootCanvas;
        private RectTransform  _dragLineOriginalParent;   // parent gốc (WireEndpoint)
        private Transform      _dragLinePanelParent;      // parent khi đang kéo (WirePanel)
        private bool           _isDragging  = false;
        private bool           _isConnected = false;
        private bool           _isTangled   = false;
        private bool           _dragLocked  = false;

        /// <summary>Đang cắm sai do E-Box bị phá — phải bấm vào để rút ra.</summary>
        public bool IsTangled => _isTangled;

        /// <summary>Gọi khi người chơi rút xong sợi dây rối này.</summary>
        public event System.Action<WireConnector> Untangled;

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

                // Đặt màu đường dây. Dây không nhận chuột để không che đầu dây / socket bên dưới
                if (_dragLineImage != null)
                {
                    _dragLineImage.color = dragLineColor;
                    _dragLineImage.raycastTarget = false;
                }

                dragLine.gameObject.SetActive(false);
            }

            // Tìm root Canvas — dùng helper để tránh null khi Canvas chưa active
            RefreshRootCanvas();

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

            // Đảm bảo root canvas luôn hợp lệ khi GameObject được enable
            RefreshRootCanvas();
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
            if (_isConnected || _isTangled || _dragLocked) return;

            // Làm mới root canvas mỗi lần bắt đầu kéo để đảm bảo luôn có giá trị hợp lệ
            RefreshRootCanvas();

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

            // Tìm socket dưới con trỏ
            WireSocket targetSocket = GetSocketUnderPointer(eventData);
            if (targetSocket != null)
            {
                if (WireTaskManager.Instance != null)
                    WireTaskManager.Instance.TryConnect(wireColor, targetSocket.SocketColor);
                // Nếu nối đúng, DragLine sẽ được giữ lại và snap vào socket bởi MarkConnectedToSocket()
                // Nếu nối sai, event OnWireTaskReset sẽ kích hoạt HandleReset() → RestoreDragLine()
                // Nên chỉ ẩn DragLine khi KHÔNG tìm thấy socket nào
            }
            else
            {
                // Thả ra ngoài → ẩn và trả về gốc
                RestoreDragLine();
                SetVisualState(VisualState.Normal);
            }
        }

        // ── Pointer Handlers ──────────────────────────────────────────────

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_isDragging && !_isConnected && !_isTangled)
                SetVisualState(VisualState.Hover);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_isDragging && !_isConnected && !_isTangled)
                SetVisualState(VisualState.Normal);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            // Bấm vào đầu dây đang rối → rút dây ra
            if (_isTangled) Untangle();
        }

        private void Update()
        {
            if (!_isTangled || _dragLineImage == null) return;

            // Dây chập: chớp đỏ, thỉnh thoảng tối hẳn
            float t = Time.unscaledTime * 9f + (int)wireColor * 1.7f;
            float flicker = Mathf.PerlinNoise(t, 0.5f) > 0.3f ? 1f : 0.25f;
            Color c = tangledLineColor * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t)));
            c.a = tangledLineColor.a * flicker;
            _dragLineImage.color = c;
        }

        // ── Public API ────────────────────────────────────────────────────

        /// <summary>
        /// Đánh dấu đã nối đúng và snap DragLine từ endpoint đến vị trí socket.
        /// Giữ DragLine hiển thị như đường dây đã nối cố định.
        /// </summary>
        /// <param name="socketWorldPos">Vị trí world của socket để snap đầu dây tới</param>
        public void MarkConnectedToSocket(Vector3 socketWorldPos)
        {
            _isConnected = true;
            _isDragging  = false;
            SetVisualState(VisualState.Connected);
            SnapLineTo(socketWorldPos);
        }

        /// <summary>E-Box bị phá: vẽ sẵn dây này cắm vào socket SAI, chờ người chơi bấm để rút.</summary>
        public void ShowTangledTo(Vector3 wrongSocketWorldPos)
        {
            _isTangled   = true;
            _isConnected = false;
            _isDragging  = false;
            if (_image != null) _image.color = tangledEndpointColor;
            SnapLineTo(wrongSocketWorldPos);
        }

        public void Untangle()
        {
            if (!_isTangled) return;
            _isTangled = false;
            RestoreDragLine();
            SetVisualState(VisualState.Normal);
            Untangled?.Invoke(this);
        }

        public void SetDragLocked(bool locked)
        {
            _dragLocked = locked;
        }

        /// <summary>Kéo DragLine cố định từ endpoint đến một điểm world (socket).</summary>
        private void SnapLineTo(Vector3 socketWorldPos)
        {
            if (dragLine == null) return;

            // Đảm bảo DragLine đang ở panel parent (có thể chưa được re-parent nếu chưa kéo)
            if (dragLine.parent != _dragLinePanelParent)
            {
                dragLine.SetParent(_dragLinePanelParent, worldPositionStays: true);
                dragLine.pivot = new Vector2(0f, 0.5f);
                dragLine.localScale = Vector3.one;
            }

            // Snap DragLine: tính khoảng cách và góc từ endpoint đến socket
            RefreshRootCanvas();

            Camera uiCamera = null;
            if (_rootCanvas != null)
            {
                uiCamera = _rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? null
                    : _rootCanvas.worldCamera;
            }

            RectTransform panelRect = _dragLinePanelParent as RectTransform;
            if (panelRect == null)
            {
                // Fallback: chỉ hiện DragLine mà không snap chính xác
                dragLine.gameObject.SetActive(true);
                return;
            }

            // Vị trí endpoint trong panel
            Vector2 endpointScreenPos = RectTransformUtility.WorldToScreenPoint(uiCamera, transform.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                panelRect, endpointScreenPos, uiCamera, out Vector2 originInPanel);

            // Vị trí socket trong panel
            Vector2 socketScreenPos = RectTransformUtility.WorldToScreenPoint(uiCamera, socketWorldPos);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                panelRect, socketScreenPos, uiCamera, out Vector2 socketInPanel);

            // Tính hướng và khoảng cách
            Vector2 dir      = socketInPanel - originInPanel;
            float   distance = dir.magnitude;
            float   angle    = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            // Đặt DragLine snap cố định
            dragLine.anchoredPosition = originInPanel;
            dragLine.sizeDelta        = new Vector2(distance, lineThickness);
            dragLine.localEulerAngles = new Vector3(0f, 0f, angle);

            dragLine.gameObject.SetActive(true);
        }

        /// <summary>
        /// Đánh dấu đã nối (fallback không có vị trí socket).
        /// </summary>
        public void MarkConnected()
        {
            _isConnected = true;
            _isDragging  = false;
            SetVisualState(VisualState.Connected);
            // Giữ DragLine ở trạng thái hiện tại (đã được UpdateDragLine cập nhật lần cuối)
            // Không gọi RestoreDragLine() để DragLine không bị ẩn
        }

        public void ResetConnector()
        {
            _isConnected = false;
            _isDragging  = false;
            _isTangled   = false;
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
            if (_dragLineImage != null)
                _dragLineImage.color = dragLineColor;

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

        /// <summary>
        /// Tìm WireSocket nằm dưới con trỏ khi thả dây.
        /// Thử theo thứ tự:
        ///   1. eventData.hovered (nhanh nhất, cần Raycast Target = true trên socket)
        ///   2. Tìm socket gần nhất theo vị trí màn hình (fallback khi bị chặn raycast)
        /// </summary>
        private WireSocket GetSocketUnderPointer(PointerEventData eventData)
        {
            // Bước 1: tìm qua danh sách hovered của EventSystem
            foreach (var go in eventData.hovered)
            {
                var socket = go.GetComponent<WireSocket>();
                if (socket != null) return socket;
                socket = go.GetComponentInParent<WireSocket>();
                if (socket != null) return socket;
            }

            // Bước 2: fallback — tìm WireSocket nào gần con trỏ nhất trong scene
            // (dùng khi DragLine hoặc overlay chặn raycast tới socket)
            WireSocket[] allSockets = Object.FindObjectsByType<WireSocket>(FindObjectsSortMode.None);
            if (allSockets.Length == 0) return null;

            Camera uiCamera = null;
            if (_rootCanvas != null)
            {
                uiCamera = _rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? null
                    : _rootCanvas.worldCamera;
            }

            // Ngưỡng khoảng cách: nếu con trỏ cách tâm socket <= nửa chiều rộng socket thì coi là trúng
            const float hitThresholdMultiplier = 1.2f; // cho phép dung sai 20%

            foreach (var socket in allSockets)
            {
                if (socket == null) continue;

                RectTransform socketRect = socket.GetComponent<RectTransform>();
                if (socketRect == null) continue;

                // Chuyển vị trí con trỏ sang local space của socket
                Vector2 localPoint;
                bool inside = RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    socketRect, eventData.position, uiCamera, out localPoint);

                if (!inside) continue;

                // Kiểm tra điểm nằm trong rect socket (kể cả thêm dung sai)
                Rect rect = socketRect.rect;
                float halfW = rect.width  * 0.5f * hitThresholdMultiplier;
                float halfH = rect.height * 0.5f * hitThresholdMultiplier;

                if (localPoint.x >= -halfW && localPoint.x <= halfW &&
                    localPoint.y >= -halfH && localPoint.y <= halfH)
                {
                    return socket;
                }
            }

            return null;
        }

        /// <summary>
        /// Làm mới tham chiếu root Canvas. Cần gọi khi GameObject được enable hoặc trước khi kéo
        /// để đảm bảo Canvas không bị null do Canvas chưa active khi Awake chạy.
        /// </summary>
        private void RefreshRootCanvas()
        {
            if (_rootCanvas != null && _rootCanvas.isActiveAndEnabled) return;

            _rootCanvas = GetComponentInParent<Canvas>();
            if (_rootCanvas != null)
            {
                Canvas root = _rootCanvas.rootCanvas;
                if (root != null) _rootCanvas = root;
            }

            // Nếu vẫn null, tìm tất cả Canvas trong scene
            if (_rootCanvas == null)
            {
                Canvas[] allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
                foreach (var c in allCanvases)
                {
                    if (c.isRootCanvas && c.isActiveAndEnabled)
                    {
                        _rootCanvas = c;
                        break;
                    }
                }
            }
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
