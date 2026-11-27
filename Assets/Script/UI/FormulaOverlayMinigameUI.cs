using Outbreak.Game;
using Outbreak.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Outbreak.UI
{
    /// <summary>
    /// Minigame Soi Phim 3 Lớp (3-Layer Lab Overlay) để ghép 3 mảnh phiếu công thức MG4
    /// thành item_mg4_formula_complete.
    /// 100% dựa trên UI dựng sẵn qua [SerializeField], không tự tạo GameObject/Canvas lúc runtime.
    /// </summary>
    public sealed class FormulaOverlayMinigameUI : MonoBehaviour
    {
        private static FormulaOverlayMinigameUI _instance;

        public static bool IsOpen { get; private set; }
        public static int LastClosedFrame { get; private set; } = -1;
        public static bool BlocksPause => IsOpen || Time.frameCount == LastClosedFrame;

        [Header("UI References")]
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private TMP_Text layer1Text;
        [SerializeField] private RectTransform layer2Rect;
        [SerializeField] private TMP_Text layer2Text;
        [SerializeField] private RectTransform layer3Rect;
        [SerializeField] private TMP_Text layer3Text;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button closeButton;

        [Header("Alignment Settings")]
        [SerializeField] private float snapThreshold = 28f;
        [SerializeField] private Vector2 dragBounds = new Vector2(460f, 220f);

        private Canvas _canvas;
        private OverlayLayerDragger _layer2Drag;
        private OverlayLayerDragger _layer3Drag;
        private bool _layer2Locked;
        private bool _layer3Locked;
        private bool _initialized;

        private InventoryManager _inventory;
        private bool _completed;

        private static readonly Color ColorStatusDefault = new Color(0.68f, 0.78f, 0.86f, 1f);
        private static readonly Color ColorStatusComplete = new Color(0.15f, 0.88f, 0.62f, 1f);

        public static FormulaOverlayMinigameUI Open(InventoryManager inventory, ChemicalMixingStation station)
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<FormulaOverlayMinigameUI>(FindObjectsInactive.Include);
            }

            if (_instance == null)
            {
                Debug.LogWarning("[FormulaOverlayMinigameUI] Không tìm thấy FormulaOverlayMinigameUI trong scene. Hãy thêm UI Prefab/Component vào Canvas.");
                return null;
            }

            if (!_instance.gameObject.activeSelf)
            {
                _instance.gameObject.SetActive(true);
            }

            _instance.Show(inventory, station);
            return _instance;
        }

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
            }

            EnsureInitialized();

            if (rootPanel != null && !IsOpen)
            {
                rootPanel.SetActive(false);
            }
        }

        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            _canvas = GetComponentInParent<Canvas>();

            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Close);
            }

            _layer2Drag = AttachDragger(layer2Rect);
            _layer3Drag = AttachDragger(layer3Rect);
        }

        private OverlayLayerDragger AttachDragger(RectTransform target)
        {
            if (target == null) return null;

            OverlayLayerDragger dragger = target.GetComponent<OverlayLayerDragger>();
            if (dragger == null)
            {
                dragger = target.gameObject.AddComponent<OverlayLayerDragger>();
            }

            dragger.Initialize(_canvas, dragBounds, OnLayerMoved);
            return dragger;
        }

        private void OnDestroy()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
            }

            if (_instance == this) _instance = null;
            if (IsOpen)
            {
                IsOpen = false;
                LastClosedFrame = Time.frameCount;
            }
        }

        private void Update()
        {
            if (!IsOpen) return;

            if (Cursor.lockState != CursorLockMode.None)
                Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible)
                Cursor.visible = true;

            bool escPressed = false;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                escPressed = true;
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!escPressed && Input.GetKeyDown(KeyCode.Escape))
                escPressed = true;
#endif
            if (escPressed)
            {
                Close();
            }
        }

        public void Show(InventoryManager inventory, ChemicalMixingStation station)
        {
            EnsureInitialized();

            _inventory = inventory;
            _completed = false;
            _layer2Locked = false;
            _layer3Locked = false;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            IsOpen = true;

            if (station != null)
                station.EnsureOfflineInitPublic();

            PopulateLayers(station);
            RandomizeLayerPositions();

            if (statusText != null)
            {
                statusText.text = "Align Layer 2 (Blue) and Layer 3 (Yellow) [+] markers with Layer 1 to synthesize.";
                statusText.color = ColorStatusDefault;
            }

            SetLayerLocked(layer2Rect, _layer2Drag, false);
            SetLayerLocked(layer3Rect, _layer3Drag, false);

            if (rootPanel != null)
            {
                rootPanel.SetActive(true);
            }
        }

        public void Close()
        {
            if (!IsOpen) return;

            IsOpen = false;
            LastClosedFrame = Time.frameCount;

            if (rootPanel != null)
            {
                rootPanel.SetActive(false);
            }

            if (!InventoryUIManager.IsBagOpen && !OUTBREAK.UI.GamePauseUI.IsGamePaused)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void PopulateLayers(ChemicalMixingStation station)
        {
            int capA = station != null ? station.CapA : 8;
            int capB = station != null ? station.CapB : 5;
            int capC = station != null ? station.CapC : 3;
            int targetC = station != null ? station.TargetC : 2;
            int maxPours = station != null ? station.MaxPours : 6;
            Vector3Int startTemp = station != null ? station.StartTemp : new Vector3Int(40, 60, 50);
            Vector3Int highVec = station != null ? station.HighVec : new Vector3Int(10, -5, 5);
            Vector3Int midVec = station != null ? station.MidVec : new Vector3Int(-5, 10, -5);
            Vector3Int lowVec = station != null ? station.LowVec : new Vector3Int(5, -5, 10);
            int maxThermal = station != null ? station.MaxThermalMoves : 6;

            SyncLayerTextSettings();

            if (layer1Text != null)
            {
                layer1Text.text =
                    "<line-height=36>" +
                    "<b>STEP 1 — MEASURE SOLUTION (3 PHIALS A / B / C)</b>\n" +
                    "  Capacity A / B / C:<pos=300>        <pos=365>/<pos=390>        <pos=455>/<pos=480>        <pos=545>ml\n" +
                    "  Target Phial C:<pos=300>        <pos=365>ml<pos=470>Max:<pos=580>        <pos=645>pours\n" +
                    " \n" +
                    "<b>STEP 2 — INSERT SAMPLE INTO THERMAL POD</b>\n" +
                    "  Insert semi-synthesized vaccine into Pod before adjusting temperature.\n" +
                    " \n" +
                    "<b>STEP 3 — CALIBRATE 3 POD CHAMBERS → 50 / 50 / 50 °C</b>\n" +
                    "  Initial Temp:<pos=300>        <pos=365>/<pos=390>        <pos=455>/<pos=480>        <pos=545>°C<pos=610>Max:<pos=720>        <pos=780>steps\n" +
                    "  HIGH  (C1 / C2 / C3):<pos=300>          <pos=415>|<pos=440>          <pos=555>|<pos=580>\n" +
                    "  MID   (C1 / C2 / C3):<pos=300>          <pos=415>|<pos=440>          <pos=555>|<pos=580>\n" +
                    "  LOW   (C1 / C2 / C3):<pos=300>          <pos=415>|<pos=440>          <pos=555>|<pos=580>";
            }

            if (layer2Text != null)
            {
                layer2Text.text =
                    "<line-height=36>" +
                    " \n" +
                    $"<pos=310><b>{capA}</b><pos=400><b>{capB}</b><pos=490><b>{capC}</b>\n" +
                    $"<pos=310><b>{targetC}</b><pos=590><b>{maxPours}</b>\n" +
                    " \n" +
                    " \n" +
                    " \n" +
                    " \n" +
                    " \n" +
                    $"<pos=310><b>{startTemp.x}</b><pos=400><b>{startTemp.y}</b><pos=490><b>{startTemp.z}</b>\n" +
                    $"<pos=310><b>{FmtDelta(highVec.x)}</b>\n" +
                    $"<pos=310><b>{FmtDelta(midVec.x)}</b>\n" +
                    $"<pos=310><b>{FmtDelta(lowVec.x)}</b>";
            }

            if (layer3Text != null)
            {
                layer3Text.text =
                    "<line-height=36>" +
                    " \n" +
                    " \n" +
                    " \n" +
                    " \n" +
                    " \n" +
                    " \n" +
                    " \n" +
                    " \n" +
                    $"<pos=730><b>{maxThermal}</b>\n" +
                    $"<pos=450><b>{FmtDelta(highVec.y)}</b><pos=590><b>{FmtDelta(highVec.z)}</b>\n" +
                    $"<pos=450><b>{FmtDelta(midVec.y)}</b><pos=590><b>{FmtDelta(midVec.z)}</b>\n" +
                    $"<pos=450><b>{FmtDelta(lowVec.y)}</b><pos=590><b>{FmtDelta(lowVec.z)}</b>";
            }
        }

        private void SyncLayerTextSettings()
        {
            float baseFontSize = layer1Text != null ? layer1Text.fontSize : 22f;
            ApplyLayerTextSettings(layer1Text, baseFontSize);
            ApplyLayerTextSettings(layer2Text, baseFontSize);
            ApplyLayerTextSettings(layer3Text, baseFontSize);
        }

        private static void ApplyLayerTextSettings(TMP_Text tmp, float fontSize)
        {
            if (tmp == null) return;
            tmp.alignment = TextAlignmentOptions.TopLeft;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.lineSpacing = 0f;
            tmp.paragraphSpacing = 0f;
            tmp.extraPadding = false;
            tmp.fontSize = fontSize;
        }

        private static string FmtDelta(int value)
        {
            return value >= 0 ? $"+{value}" : value.ToString();
        }

        private void RandomizeLayerPositions()
        {
            float minX = Mathf.Min(280f, dragBounds.x);
            float maxX = Mathf.Min(420f, dragBounds.x);
            float maxY = Mathf.Min(110f, dragBounds.y);

            Vector2 pos2 = new Vector2(-Random.Range(minX, maxX), Random.Range(-maxY, maxY));
            Vector2 pos3 = new Vector2(Random.Range(minX, maxX), Random.Range(-maxY, maxY));

            if (layer2Rect != null) layer2Rect.anchoredPosition = pos2;
            if (layer3Rect != null) layer3Rect.anchoredPosition = pos3;
        }

        private void OnLayerMoved()
        {
            if (_completed || layer2Rect == null || layer3Rect == null) return;

            if (!_layer2Locked && layer2Rect.anchoredPosition.magnitude <= snapThreshold)
            {
                _layer2Locked = true;
                layer2Rect.anchoredPosition = Vector2.zero;
                SetLayerLocked(layer2Rect, _layer2Drag, true);
            }

            if (!_layer3Locked && layer3Rect.anchoredPosition.magnitude <= snapThreshold)
            {
                _layer3Locked = true;
                layer3Rect.anchoredPosition = Vector2.zero;
                SetLayerLocked(layer3Rect, _layer3Drag, true);
            }

            if (_layer2Locked && _layer3Locked)
            {
                CompleteAlignment();
            }
        }

        private static void SetLayerLocked(RectTransform rect, OverlayLayerDragger dragger, bool locked)
        {
            if (dragger != null)
            {
                dragger.SetLocked(locked);
            }

            if (rect != null)
            {
                Image bg = rect.GetComponent<Image>();
                if (bg != null)
                {
                    bg.raycastTarget = !locked;
                }
            }
        }

        private void CompleteAlignment()
        {
            _completed = true;
            _layer2Locked = true;
            _layer3Locked = true;

            if (layer2Rect != null) layer2Rect.anchoredPosition = Vector2.zero;
            if (layer3Rect != null) layer3Rect.anchoredPosition = Vector2.zero;
            SetLayerLocked(layer2Rect, _layer2Drag, true);
            SetLayerLocked(layer3Rect, _layer3Drag, true);

            if (statusText != null)
            {
                statusText.text = "ALIGNED — Formula Document Synthesized!";
                statusText.color = ColorStatusComplete;
            }

            if (_inventory != null && _inventory.CanCombineMg4Formula())
            {
                _inventory.RequestCombineMg4Formula();
            }
        }

        private sealed class OverlayLayerDragger : MonoBehaviour, IPointerDownHandler, IDragHandler, IEndDragHandler
        {
            private Canvas _canvas;
            private Vector2 _dragBounds;
            private System.Action _onMoved;
            private bool _locked;
            private RectTransform _rectTransform;

            public void Initialize(Canvas canvas, Vector2 dragBounds, System.Action onMoved)
            {
                _rectTransform = GetComponent<RectTransform>();
                _canvas = canvas;
                _dragBounds = dragBounds;
                _onMoved = onMoved;
            }

            public void SetLocked(bool locked)
            {
                _locked = locked;
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                if (_locked) return;
                transform.SetAsLastSibling();
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (_locked || _rectTransform == null) return;

                float scale = _canvas != null && _canvas.scaleFactor > 0.01f ? _canvas.scaleFactor : 1f;
                Vector2 next = _rectTransform.anchoredPosition + eventData.delta / scale;
                next.x = Mathf.Clamp(next.x, -_dragBounds.x, _dragBounds.x);
                next.y = Mathf.Clamp(next.y, -_dragBounds.y, _dragBounds.y);
                _rectTransform.anchoredPosition = next;
                _onMoved?.Invoke();
            }

            public void OnEndDrag(PointerEventData eventData)
            {
                if (_locked) return;
                _onMoved?.Invoke();
            }
        }
    }
}
