using System.Collections.Generic;
using System.Text;
using Outbreak.Game;
using Outbreak.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Outbreak.UI
{
    public sealed class FormulaOverlayMinigameUI : MonoBehaviour
    {
        private static FormulaOverlayMinigameUI _instance;

        public static bool IsOpen { get; private set; }
        public static int LastClosedFrame { get; private set; } = -1;
        public static bool BlocksPause => IsOpen || Time.frameCount == LastClosedFrame;

        [Header("UI References")]
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private GameObject layer1Panel;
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
        private System.Action _onSolved;
        private bool _completed;

        private static readonly Color ColorStatusDefault = new Color32(0xE8, 0xE4, 0xD8, 0xFF); // UI_Kit #E8E4D8
        private static readonly Color ColorStatusComplete = new Color32(0x5B, 0xAA, 0x5A, 0xFF); // UI_Kit #5BAA5A
        private readonly List<Canvas> _hiddenCanvases = new List<Canvas>();

        public static FormulaOverlayMinigameUI Open(
            InventoryManager inventory,
            ChemicalMixingStation station,
            System.Action onSolved = null)
        {
            FormulaOverlayMinigameUI instance = ResolveInstance();
            if (instance == null) return null;

            instance.Show(inventory, station, onSolved);
            return instance;
        }

        public static FormulaOverlayMinigameUI OpenAssembled(ChemicalMixingStation station)
        {
            FormulaOverlayMinigameUI instance = ResolveInstance();
            if (instance == null) return null;

            instance.ShowAssembled(station);
            return instance;
        }

        public static FormulaOverlayMinigameUI OpenPartial(
            ChemicalMixingStation station,
            int layerMask,
            int totalLayers = 3)
        {
            FormulaOverlayMinigameUI instance = ResolveInstance();
            if (instance == null) return null;

            instance.ShowPartial(station, layerMask, totalLayers);
            return instance;
        }

        private static FormulaOverlayMinigameUI ResolveInstance()
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<FormulaOverlayMinigameUI>(FindObjectsInactive.Include);
            }

            if (_instance == null)
            {
                Debug.LogWarning("[FormulaOverlayMinigameUI] FormulaOverlayMinigameUI not found in scene.");
                return null;
            }

            if (!_instance.gameObject.activeSelf)
            {
                _instance.gameObject.SetActive(true);
            }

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

        private void OnDisable()
        {
            RestoreHiddenHUDs();
        }

        private void HideOtherHUDsExceptVitals()
        {
            RestoreHiddenHUDs();
            var allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var c in allCanvases)
            {
                if (c == null || !c.enabled || c == _canvas) continue;
                if (c.renderMode == RenderMode.WorldSpace) continue;

                string n = c.name.ToLowerInvariant();
                if (n.Contains("stamina") || n.Contains("health") || n.Contains("vital") ||
                    n.Contains("playerstatus") || n.Contains("playercondition") || n.Contains("stun"))
                    continue;

                c.enabled = false;
                _hiddenCanvases.Add(c);
            }
        }

        private void RestoreHiddenHUDs()
        {
            for (int i = 0; i < _hiddenCanvases.Count; i++)
            {
                if (_hiddenCanvases[i] != null)
                    _hiddenCanvases[i].enabled = true;
            }
            _hiddenCanvases.Clear();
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

        public void Show(
            InventoryManager inventory,
            ChemicalMixingStation station,
            System.Action onSolved = null)
        {
            EnsureInitialized();
            HideOtherHUDsExceptVitals();

            _inventory = inventory;
            _onSolved = onSolved;
            _completed = false;
            _layer2Locked = false;
            _layer3Locked = false;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            IsOpen = true;

            if (station != null)
                station.EnsureOfflineInitPublic();

            PopulateLayers(station);
            SetLayerVisibility(true, true, true);
            RandomizeLayerPositions();

            if (statusText != null)
            {
                statusText.text = "Drag Layer 2 (Cyan) and Layer 3 (Amber) to align [+] with Layer 1.";
                statusText.color = ColorStatusDefault;
            }

            SetLayerLocked(layer2Rect, _layer2Drag, false);
            SetLayerLocked(layer3Rect, _layer3Drag, false);

            if (rootPanel != null)
            {
                rootPanel.SetActive(true);
            }
        }

        public void ShowAssembled(ChemicalMixingStation station)
        {
            EnsureInitialized();
            HideOtherHUDsExceptVitals();

            _inventory = null;
            _onSolved = null;
            _completed = true;
            _layer2Locked = true;
            _layer3Locked = true;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            IsOpen = true;

            if (station != null)
                station.EnsureOfflineInitPublic();

            PopulateLayers(station);
            SetLayerVisibility(true, true, true);

            if (layer2Rect != null) layer2Rect.anchoredPosition = Vector2.zero;
            if (layer3Rect != null) layer3Rect.anchoredPosition = Vector2.zero;
            SetLayerLocked(layer2Rect, _layer2Drag, true);
            SetLayerLocked(layer3Rect, _layer3Drag, true);

            if (statusText != null)
            {
                statusText.text = "DECODED FORMULA - Solution sheet (Read Only).";
                statusText.color = ColorStatusComplete;
            }

            if (rootPanel != null)
            {
                rootPanel.SetActive(true);
            }
        }

        public void ShowPartial(ChemicalMixingStation station, int layerMask, int totalLayers = 3)
        {
            EnsureInitialized();
            HideOtherHUDsExceptVitals();

            _inventory = null;
            _onSolved = null;
            _completed = true;
            _layer2Locked = true;
            _layer3Locked = true;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            IsOpen = true;

            if (station != null)
                station.EnsureOfflineInitPublic();

            PopulateLayers(station);

            bool showLayer1 = (layerMask & 1) != 0;
            bool showLayer2 = (layerMask & 2) != 0;
            bool showLayer3 = (layerMask & 4) != 0;
            SetLayerVisibility(showLayer1, showLayer2, showLayer3);

            if (layer2Rect != null) layer2Rect.anchoredPosition = Vector2.zero;
            if (layer3Rect != null) layer3Rect.anchoredPosition = Vector2.zero;
            SetLayerLocked(layer2Rect, _layer2Drag, true);
            SetLayerLocked(layer3Rect, _layer3Drag, true);

            int loadedCount = (showLayer1 ? 1 : 0) + (showLayer2 ? 1 : 0) + (showLayer3 ? 1 : 0);
            int total = Mathf.Max(loadedCount, totalLayers > 0 ? totalLayers : 3);

            if (statusText != null)
            {
                statusText.text = $"USB DATA LOADED ({loadedCount}/{total}) - Insert remaining USBs to decode.";
                statusText.color = ColorStatusDefault;
            }

            if (rootPanel != null)
            {
                rootPanel.SetActive(true);
            }
        }

        private GameObject ResolveLayer1Object()
        {
            if (layer1Panel != null && layer1Panel != rootPanel)
            {
                return layer1Panel;
            }

            if (layer1Text == null) return null;

            Transform parent = layer1Text.transform.parent;
            if (parent != null
                && parent.gameObject != gameObject
                && (rootPanel == null || parent.gameObject != rootPanel)
                && (layer2Rect == null || !layer2Rect.IsChildOf(parent))
                && (layer3Rect == null || !layer3Rect.IsChildOf(parent)))
            {
                return parent.gameObject;
            }

            return layer1Text.gameObject;
        }

        private void SetLayerVisibility(bool showLayer1, bool showLayer2, bool showLayer3)
        {
            GameObject layer1Obj = ResolveLayer1Object();
            if (layer1Obj != null)
            {
                layer1Obj.SetActive(showLayer1);
            }

            if (layer2Rect != null)
            {
                layer2Rect.gameObject.SetActive(showLayer2);
            }
            else if (layer2Text != null)
            {
                layer2Text.gameObject.SetActive(showLayer2);
            }

            if (layer3Rect != null)
            {
                layer3Rect.gameObject.SetActive(showLayer3);
            }
            else if (layer3Text != null)
            {
                layer3Text.gameObject.SetActive(showLayer3);
            }
        }

        public void Close()
        {
            RestoreHiddenHUDs();
            if (!IsOpen) return;

            IsOpen = false;
            LastClosedFrame = Time.frameCount;
            _onSolved = null;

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
            int capB = station != null ? station.CapB : 3;
            int capC = station != null ? station.CapC : 5;
            int targetC = station != null ? station.TargetC : 4;
            int maxPours = station != null ? station.MaxPours : 10;
            Vector3Int startTemp = station != null ? station.StartTemp : new Vector3Int(45, 42, 28);
            Vector3Int highVec = station != null ? station.HighVec : new Vector3Int(10, 6, 3);
            Vector3Int midVec = station != null ? station.MidVec : new Vector3Int(4, 8, -2);
            Vector3Int lowVec = station != null ? station.LowVec : new Vector3Int(-3, -2, 7);
            int maxThermal = station != null ? station.MaxThermalMoves : 8;

            SyncLayerTextSettings();

            List<string> vialLines = BuildVialSolutionLines(capA, capB, capC, targetC, maxPours);
            List<string> thermalLines = BuildThermalSolutionLines(startTemp, highVec, midVec, lowVec, maxThermal);

            var l1 = new List<string>();
            var l2 = new List<string>();
            var l3 = new List<string>();

            AddRow(l1, l2, l3, "<b>VACCINE SYNTHESIS FORMULA - SOLUTION GUIDE</b>", " ", " ");
            AddRow(l1, l2, l3, $"<b>STEP 1 - VIAL POURING (A:{capA} / B:{capB} / C:{capC} ml -> Vial C = {targetC} ml)</b>", " ", " ");
            for (int i = 0; i < vialLines.Count; i++)
            {
                AddRow(l1, l2, l3, " ", vialLines[i], " ");
            }

            AddRow(l1, l2, l3, " ", " ", " ");
            AddRow(l1, l2, l3, "<b>STEP 2 - LOAD VACCINE INTO POD</b>", " ", " ");
            AddRow(l1, l2, l3, "  Insert the Near-Stable Vaccine into the Pod before thermal alignment.", " ", " ");
            AddRow(l1, l2, l3, " ", " ", " ");
            AddRow(l1, l2, l3, $"<b>STEP 3 - THERMAL ALIGNMENT ({startTemp.x}/{startTemp.y}/{startTemp.z} C -> 50/50/50 C)</b>", " ", " ");
            for (int i = 0; i < thermalLines.Count; i++)
            {
                AddRow(l1, l2, l3, " ", " ", thermalLines[i]);
            }

            if (layer1Text != null) layer1Text.text = JoinLayerLines(l1);
            if (layer2Text != null) layer2Text.text = JoinLayerLines(l2);
            if (layer3Text != null) layer3Text.text = JoinLayerLines(l3);
        }

        private static void AddRow(List<string> l1, List<string> l2, List<string> l3, string t1, string t2, string t3)
        {
            l1.Add(t1);
            l2.Add(t2);
            l3.Add(t3);
        }

        private static string JoinLayerLines(List<string> lines)
        {
            var sb = new StringBuilder("<line-height=36>");
            for (int i = 0; i < lines.Count; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(lines[i]);
            }
            return sb.ToString();
        }

        private static List<string> BuildVialSolutionLines(int capA, int capB, int capC, int targetC, int maxPours)
        {
            var lines = new List<string>();
            if (!VaccineSynthesisPuzzle.SolveVial(capA, capB, capC, capA, 0, 0, targetC,
                    out List<VaccineSynthesisPuzzle.VialStep> path))
            {
                lines.Add("  No valid vial pouring solution found.");
                return lines;
            }

            if (path.Count == 0)
            {
                lines.Add("  Vial C already matches the target volume.");
                return lines;
            }

            const int stepsPerLine = 4;
            var sb = new StringBuilder();
            for (int i = 0; i < path.Count; i++)
            {
                if (i % stepsPerLine == 0)
                {
                    if (sb.Length > 0)
                    {
                        lines.Add(sb.ToString());
                        sb.Clear();
                    }
                    sb.Append("  ");
                }
                else
                {
                    sb.Append("   ");
                }

                VaccineSynthesisPuzzle.VialStep step = path[i];
                sb.Append($"<b>{i + 1}) {VaccineSynthesisPuzzle.VialName(step.From)} -> {VaccineSynthesisPuzzle.VialName(step.To)}</b>");
            }

            if (sb.Length > 0) lines.Add(sb.ToString());
            lines.Add($"  Total: {path.Count}/{maxPours} pours");
            return lines;
        }

        private static List<string> BuildThermalSolutionLines(
            Vector3Int startTemp,
            Vector3Int highVec,
            Vector3Int midVec,
            Vector3Int lowVec,
            int maxThermal)
        {
            var lines = new List<string>();
            int searchDepth = Mathf.Max(maxThermal, VaccineSynthesisPuzzle.MaxThermalSearchDepth);
            VaccineSynthesisPuzzle.ThermalSolution sol = VaccineSynthesisPuzzle.SolveThermal(
                startTemp, highVec, midVec, lowVec, searchDepth);

            if (!sol.Solvable)
            {
                lines.Add("  No valid thermal button sequence found.");
                return lines;
            }

            if (sol.MinSteps == 0 || sol.ButtonSequence == null || sol.ButtonSequence.Count == 0)
            {
                lines.Add("  All 3 chambers are already at 50 / 50 / 50 C.");
                return lines;
            }

            const int buttonsPerLine = 6;
            var sb = new StringBuilder();
            for (int i = 0; i < sol.ButtonSequence.Count; i++)
            {
                if (i % buttonsPerLine == 0)
                {
                    if (sb.Length > 0)
                    {
                        lines.Add(sb.ToString());
                        sb.Clear();
                    }
                    sb.Append(i == 0 ? "  Order: <b>" : "  <b>-> ");
                }
                else
                {
                    sb.Append(" -> ");
                }

                sb.Append(ChemicalMixingStation.ButtonName(sol.ButtonSequence[i]));

                bool lineEnd = (i % buttonsPerLine == buttonsPerLine - 1) || (i == sol.ButtonSequence.Count - 1);
                if (lineEnd) sb.Append("</b>");
            }

            if (sb.Length > 0) lines.Add(sb.ToString());
            lines.Add($"  Total: {sol.MinSteps}/{maxThermal} steps (HIGH x{sol.HighPresses} | MID x{sol.MidPresses} | LOW x{sol.LowPresses})");
            return lines;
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
                statusText.text = "ALIGNED - 3 USBs decoded! Press E at the terminal anytime to view.";
                statusText.color = ColorStatusComplete;
            }

            if (_onSolved != null)
            {
                System.Action callback = _onSolved;
                _onSolved = null;
                callback.Invoke();
            }
            else if (_inventory != null && _inventory.CanCombineMg4Formula())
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
