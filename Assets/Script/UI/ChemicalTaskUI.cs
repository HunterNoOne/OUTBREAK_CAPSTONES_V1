using OUTBREAK.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.Game
{
    /// <summary>
    /// Giao diện MG4 – Máy Tổng Hợp Vaccine (kiểu Resident Evil 3 Remake) & Xem Phiếu Công Thức:
    /// - Chế độ Xem Phiếu (Formula View): Hiển thị tờ giấy công thức LAB3 với thông số & gợi ý (Hint) động theo trận.
    /// - Chế độ Máy Tổng Hợp (Station View):
    ///   + Bên trái: Câu đố 1 – Đong dung dịch (3 lọ A, B, C có cột chất lỏng dâng theo ml, nút Gắn lọ vào khoang).
    ///   + Bên phải: Câu đố 2 – Điều nhiệt 3 khoang (3 cột nhiệt kế có vạch đích 50 màu xanh + 3 nút HIGH / MID / LOW).
    /// </summary>
    public sealed class ChemicalTaskUI : MonoBehaviour // PICPOD_UI_CONTEXT_V1
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text instructionsText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text sequenceText;
        [SerializeField] private RawImage formulaImage;
        [SerializeField] private GameObject formulaControls;
        [SerializeField] private GameObject stationControls;
        [SerializeField] private Button collectPageButton;
        [SerializeField] private Button formulaCloseButton;
        [SerializeField] private Button reagentAButton;
        [SerializeField] private Button reagentBButton;
        [SerializeField] private Button reagentCButton;
        [SerializeField] private Button clearSelectionButton;
        [SerializeField] private Button mixButton;
        [SerializeField] private Button roleActionButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text roleActionLabel;

        private ChemicalMixingStation _station;
        private bool _isStationView;
        private bool _mg4LayoutBuilt;
        private TMP_FontAsset _font;
        private VaccineSynthesisUiContext _uiContext = VaccineSynthesisUiContext.LabBench;
        private GameObject _vialPuzzleCard;
        private GameObject _thermalPuzzleCard;

        // ── Thành phần UI cho Tờ Giấy Công Thức (Dynamic Formula Sheet) ──
        private GameObject _paperCardRoot;
        private TMP_Text _paperSubHeaderText;
        private TMP_Text _paperSectionTitleText;
        private TMP_Text _paperBodyText;
        private TMP_Text _paperFooterText;
        private ScrollRect _paperScrollRect;
        private RectTransform _paperScrollContent;

        // ── Thành phần UI cho Máy Tổng Hợp MG4 (Vials + Thermal) ─────────
        private GameObject _mg4Root;
        private TMP_Text _pinnedHintsText;

        // Câu đố 1: Đong dung dịch
        private TMP_Text _vialSubHeaderText;
        private readonly RectTransform[] _vialOuterRects = new RectTransform[3];
        private readonly Image[] _vialBorderImages = new Image[3];
        private readonly RectTransform[] _vialFillRects = new RectTransform[3];
        private readonly Image[] _vialFillImages = new Image[3];
        private readonly TMP_Text[] _vialVolumeTexts = new TMP_Text[3];
        private readonly TMP_Text[] _vialNameTexts = new TMP_Text[3];
        private readonly Button[] _vialClickButtons = new Button[3];
        private Button _resetVialsButton;
        private Button _insertVialButton;
        private Image _insertVialButtonImage;
        private TMP_Text _insertVialButtonLabel;

        // Câu đố 2: Điều nhiệt 3 khoang
        private TMP_Text _thermalSubHeaderText;
        private GameObject _thermalLockOverlay;
        private TMP_Text _thermalLockText;
        private Button _placePreparedVialButton;
        private readonly TMP_Text[] _chamberValueTexts = new TMP_Text[3];
        private readonly RectTransform[] _chamberFillRects = new RectTransform[3];
        private readonly Image[] _chamberFillImages = new Image[3];
        private readonly Button[] _thermalButtons = new Button[3];
        private readonly TMP_Text[] _thermalButtonLabels = new TMP_Text[3];
        private Button _resetThermalButton;
        private Button _repairSabotageButton;

        private static readonly Color LiquidOrange = new Color32(0xE0, 0xA8, 0x2E, 0xFF); // UI_Kit Amber #E0A82E
        private static readonly Color LiquidReadyGreen = new Color32(0x5B, 0xAA, 0x5A, 0xFF); // UI_Kit Green #5BAA5A
        private static readonly Color BorderDefault = new Color(0.28f, 0.32f, 0.34f, 1f);
        private static readonly Color BorderSelected = new Color(0.08f, 0.62f, 0.52f, 1f);
        private static readonly Color HighRed = new Color(0.84f, 0.27f, 0.25f, 1f);
        private static readonly Color MidOrange = new Color(0.88f, 0.54f, 0.24f, 1f);
        private static readonly Color LowTeal = new Color(0.12f, 0.60f, 0.50f, 1f);

        private void Awake()
        {
            if (collectPageButton != null) collectPageButton.onClick.AddListener(CollectMissingPage);
            if (formulaCloseButton != null) formulaCloseButton.onClick.AddListener(Close);
            if (reagentAButton != null) reagentAButton.onClick.AddListener(() => SelectReagent(0));
            if (reagentBButton != null) reagentBButton.onClick.AddListener(() => SelectReagent(1));
            if (reagentCButton != null) reagentCButton.onClick.AddListener(() => SelectReagent(2));
            if (clearSelectionButton != null) clearSelectionButton.onClick.AddListener(ClearSelection);
            if (mixButton != null) mixButton.onClick.AddListener(Mix);
            if (roleActionButton != null) roleActionButton.onClick.AddListener(UseRoleAction);
            if (closeButton != null) closeButton.onClick.AddListener(Close);

            EnsureMg4Layout();
        }

        private readonly System.Collections.Generic.List<Canvas> _hiddenCanvases = new System.Collections.Generic.List<Canvas>();

        private void OnDisable()
        {
            RestoreHiddenHUDs();
            if (_paperCardRoot != null) _paperCardRoot.SetActive(false);
        }

        private void EnsureMg4Layout()
        {
            if (_mg4LayoutBuilt || titleText == null) return;
            _mg4LayoutBuilt = true;
            _font = titleText.font;

            Transform panel = titleText.transform.parent;
            RectTransform panelRect = panel as RectTransform;
            if (panelRect != null)
                panelRect.sizeDelta = new Vector2(1240f, 860f);

            // Chỉnh lại vị trí Title & Status cho vừa khung rộng 1240x860
            RectTransform titleRect = titleText.rectTransform;
            titleRect.anchoredPosition = new Vector2(0f, 382f);
            titleRect.sizeDelta = new Vector2(1160f, 48f);
            titleText.fontSize = 28f;

            if (statusText != null)
            {
                RectTransform statusRect = statusText.rectTransform;
                statusRect.anchoredPosition = new Vector2(0f, -342f);
                statusRect.sizeDelta = new Vector2(1140f, 44f);
                statusText.fontSize = 18f;
            }

            if (closeButton != null)
            {
                RectTransform closeRect = (RectTransform)closeButton.transform;
                closeRect.anchoredPosition = new Vector2(0f, -392f);
            }

            // Ẩn các nút A/B/C cũ trong stationControls
            if (reagentAButton != null) reagentAButton.gameObject.SetActive(false);
            if (reagentBButton != null) reagentBButton.gameObject.SetActive(false);
            if (reagentCButton != null) reagentCButton.gameObject.SetActive(false);
            if (clearSelectionButton != null) clearSelectionButton.gameObject.SetActive(false);
            if (mixButton != null) mixButton.gameObject.SetActive(false);
            if (roleActionButton != null) roleActionButton.gameObject.SetActive(false);
            if (sequenceText != null) sequenceText.gameObject.SetActive(false);
            if (instructionsText != null) instructionsText.gameObject.SetActive(false);

            BuildDynamicPaperCard(panel);
            BuildMg4SynthesisView(panel);
            ApplyOutbreakUIKitTheme(panel);
        }

        private void ApplyOutbreakUIKitTheme(Transform panel)
        {
            var theme = OutbreakUITheme.Load();
            if (theme == null || panel == null) return;

            var panelImg = panel.GetComponent<Image>();
            if (panelImg != null && theme.panel != null)
            {
                panelImg.sprite = theme.panel;
                panelImg.type = Image.Type.Sliced;
                panelImg.color = Color.white;
            }

            foreach (var outline in panel.GetComponentsInChildren<Outline>(true))
            {
                outline.enabled = false;
            }

            foreach (var btn in panel.GetComponentsInChildren<Button>(true))
            {
                if (btn == null) continue;
                var img = btn.GetComponent<Image>();
                if (img == null) continue;

                string n = btn.name.ToLowerInvariant();
                string lbl = btn.GetComponentInChildren<TextMeshProUGUI>(true)?.text?.ToLowerInvariant() ?? "";
                if (n.Contains("vial") && !n.Contains("reset") && !n.Contains("insert")) continue;

                if (btn == closeButton || n.Contains("close") || lbl.Contains("close"))
                {
                    theme.ApplyDangerButton(btn, img);
                    foreach (var t in btn.GetComponentsInChildren<TextMeshProUGUI>(true))
                    {
                        t.gameObject.SetActive(true);
                        if (string.IsNullOrWhiteSpace(t.text)) t.text = "CLOSE (ESC)";
                        t.font = theme.fontHeading;
                        t.fontStyle = FontStyles.Bold;
                        t.color = theme.colorText;
                    }
                }
                else if (n.Contains("reset") || lbl.Contains("reset"))
                {
                    theme.ApplyNormalButton(btn, img);
                    foreach (var t in btn.GetComponentsInChildren<TextMeshProUGUI>(true))
                    {
                        t.font = theme.fontHeading;
                        t.fontStyle = FontStyles.Bold;
                        t.color = theme.colorText;
                    }
                }
                else
                {
                    theme.ApplyPrimaryButton(btn, img);
                    foreach (var t in btn.GetComponentsInChildren<TextMeshProUGUI>(true))
                    {
                        t.font = theme.fontHeading;
                        t.fontStyle = FontStyles.Bold;
                        t.color = theme.colorTextDark;
                    }
                }
            }

            // Style the 3 lab vials as recessed dark tubes (screen.png) + crisp ml labels
            if (_vialBorderImages != null)
            {
                for (int i = 0; i < _vialBorderImages.Length; i++)
                {
                    if (_vialBorderImages[i] != null && theme.screen != null)
                    {
                        _vialBorderImages[i].sprite = theme.screen;
                        _vialBorderImages[i].type = Image.Type.Sliced;
                        _vialBorderImages[i].color = Color.white;
                    }
                    if (_vialFillImages != null && i < _vialFillImages.Length && _vialFillImages[i] != null && theme.barFillStamina != null)
                    {
                        _vialFillImages[i].sprite = theme.barFillStamina;
                        _vialFillImages[i].type = Image.Type.Sliced;
                    }
                }
            }
            if (_vialVolumeTexts != null)
            {
                for (int i = 0; i < _vialVolumeTexts.Length; i++)
                {
                    if (_vialVolumeTexts[i] != null)
                    {
                        _vialVolumeTexts[i].font = theme.fontHeading;
                        _vialVolumeTexts[i].fontStyle = FontStyles.Bold;
                        _vialVolumeTexts[i].color = theme.colorPrimary;
                    }
                }
            }

            foreach (var img in panel.GetComponentsInChildren<Image>(true))
            {
                if (img == null || img.transform == panel) continue;
                if (img.GetComponent<Button>() != null) continue;
                string n = img.name.ToLowerInvariant();
                if (n.Contains("liquid") || n.Contains("fill")) continue;

                // Bright cream/white paper cards -> dark UI_Kit screen/card
                if (img.color.a > 0.5f && img.color.r > 0.7f && img.color.g > 0.7f && img.color.b > 0.6f)
                {
                    Sprite target = (n.Contains("hint") || n.Contains("clue") || n.Contains("scroll"))
                        ? theme.screen
                        : theme.card;
                    if (target != null)
                    {
                        img.sprite = target;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                }
            }

            foreach (var tmp in panel.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (tmp == null) continue;
                if (tmp.GetComponentInParent<Button>() != null) continue;

                string txt = (tmp.text ?? "").ToLowerInvariant();
                if (tmp == titleText || txt.Contains("mg4") || txt.Contains("puzzle"))
                {
                    tmp.font = theme.fontHeading;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.color = theme.colorPrimary;
                }
                else if (tmp == statusText || txt.Contains("step "))
                {
                    tmp.font = theme.fontHeading;
                    tmp.color = theme.colorText;
                }
                else
                {
                    tmp.font = theme.fontBody;
                    if (tmp.color.r < 0.55f && tmp.color.g < 0.55f && tmp.color.b < 0.55f)
                    {
                        tmp.color = theme.colorText;
                    }
                }
            }
        }

        private void HideOtherHUDsExceptVitals()
        {
            RestoreHiddenHUDs();
            Canvas myCanvas = GetComponentInParent<Canvas>();
            var allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var c in allCanvases)
            {
                if (c == null || !c.enabled || c == myCanvas) continue;
                if (c.renderMode == RenderMode.WorldSpace) continue;

                string n = c.name.ToLowerInvariant();
                // Keep Health & Stamina HUD visible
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

        private void BuildDynamicPaperCard(Transform panel)
        {
            // Ẩn ảnh tĩnh cũ — tờ giấy động + scroll để chữ không bị cắt.
            if (formulaImage != null && formulaImage.transform.parent != null)
                formulaImage.transform.parent.gameObject.SetActive(false);

            _paperCardRoot = CreateRect("DynamicPaperCard", panel, new Vector2(0f, 8f), new Vector2(820f, 620f));
            Image cardBg = _paperCardRoot.AddComponent<Image>();
            cardBg.color = new Color(0.97f, 0.95f, 0.88f, 1f);
            Outline cardBorder = _paperCardRoot.AddComponent<Outline>();
            cardBorder.effectColor = new Color(0.08f, 0.26f, 0.24f, 1f);
            cardBorder.effectDistance = new Vector2(3f, -3f);

            GameObject headerBar = CreateRect("PaperHeaderBar", _paperCardRoot.transform, new Vector2(0f, 272f), new Vector2(812f, 64f));
            headerBar.AddComponent<Image>().color = new Color(0.05f, 0.25f, 0.23f, 1f);
            TMP_Text bannerLabel = CreateTmp("BannerText", headerBar.transform, new Vector2(0f, 0f), new Vector2(760f, 50f),
                22f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            bannerLabel.text = "OUTBREAK / LAB3 — VACCINE SYNTHESIS DOSSIER";

            _paperSubHeaderText = CreateTmp("PaperSubHeader", _paperCardRoot.transform, new Vector2(0f, 214f), new Vector2(760f, 36f),
                18f, new Color(0.12f, 0.28f, 0.26f, 1f), TextAlignmentOptions.Left, FontStyles.Bold);
            _paperSubHeaderText.textWrappingMode = TextWrappingModes.Normal;
            _paperSubHeaderText.overflowMode = TextOverflowModes.Ellipsis;

            _paperSectionTitleText = CreateTmp("PaperSectionTitle", _paperCardRoot.transform, new Vector2(0f, 172f), new Vector2(760f, 40f),
                22f, new Color(0.05f, 0.18f, 0.16f, 1f), TextAlignmentOptions.Left, FontStyles.Bold);
            _paperSectionTitleText.textWrappingMode = TextWrappingModes.Normal;
            _paperSectionTitleText.overflowMode = TextOverflowModes.Ellipsis;

            GameObject topLine = CreateRect("TopDivider", _paperCardRoot.transform, new Vector2(0f, 146f), new Vector2(760f, 2f));
            topLine.AddComponent<Image>().color = new Color(0.15f, 0.30f, 0.28f, 0.45f);

            // Vùng nội dung cuộn — chữ dài (bản chính thức) vẫn đọc được hết.
            GameObject scrollGo = CreateRect("PaperBodyScroll", _paperCardRoot.transform, new Vector2(0f, -10f), new Vector2(780f, 300f));
            Image scrollBg = scrollGo.AddComponent<Image>();
            scrollBg.color = new Color(0.99f, 0.98f, 0.94f, 1f);
            scrollBg.raycastTarget = true;
            _paperScrollRect = scrollGo.AddComponent<ScrollRect>();
            _paperScrollRect.horizontal = false;
            _paperScrollRect.vertical = true;
            _paperScrollRect.movementType = ScrollRect.MovementType.Clamped;
            _paperScrollRect.scrollSensitivity = 40f;
            _paperScrollRect.inertia = true;
            _paperScrollRect.decelerationRate = 0.135f;

            GameObject viewport = CreateRect("Viewport", scrollGo.transform, Vector2.zero, new Vector2(780f, 300f));
            RectTransform viewportRt = (RectTransform)viewport.transform;
            viewportRt.anchorMin = Vector2.zero;
            viewportRt.anchorMax = Vector2.one;
            viewportRt.offsetMin = new Vector2(10f, 8f);
            viewportRt.offsetMax = new Vector2(-28f, -8f);
            Image viewportImg = viewport.AddComponent<Image>();
            viewportImg.color = new Color(1f, 1f, 1f, 0.01f);
            viewportImg.raycastTarget = true;
            Mask mask = viewport.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            GameObject content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            _paperScrollContent = (RectTransform)content.transform;
            _paperScrollContent.anchorMin = new Vector2(0f, 1f);
            _paperScrollContent.anchorMax = new Vector2(1f, 1f);
            _paperScrollContent.pivot = new Vector2(0.5f, 1f);
            _paperScrollContent.anchoredPosition = Vector2.zero;
            _paperScrollContent.sizeDelta = new Vector2(0f, 0f);

            GameObject bodyGo = new GameObject("PaperBody", typeof(RectTransform));
            bodyGo.transform.SetParent(content.transform, false);
            RectTransform bodyRt = (RectTransform)bodyGo.transform;
            bodyRt.anchorMin = new Vector2(0f, 1f);
            bodyRt.anchorMax = new Vector2(1f, 1f);
            bodyRt.pivot = new Vector2(0.5f, 1f);
            bodyRt.sizeDelta = Vector2.zero;
            bodyRt.anchoredPosition = new Vector2(0f, -8f);

            TextMeshProUGUI bodyTmp = bodyGo.AddComponent<TextMeshProUGUI>();
            if (_font != null) bodyTmp.font = _font;
            bodyTmp.fontSize = 20f;
            bodyTmp.color = new Color(0.08f, 0.12f, 0.11f, 1f);
            bodyTmp.alignment = TextAlignmentOptions.TopLeft;
            bodyTmp.fontStyle = FontStyles.Normal;
            bodyTmp.textWrappingMode = TextWrappingModes.Normal;
            bodyTmp.richText = true;
            bodyTmp.overflowMode = TextOverflowModes.Overflow;
            bodyTmp.lineSpacing = 8f;
            bodyTmp.raycastTarget = false;
            _paperBodyText = bodyTmp;

            GameObject scrollbarGo = CreateRect("Scrollbar", scrollGo.transform, Vector2.zero, new Vector2(14f, 300f));
            RectTransform scrollbarRt = (RectTransform)scrollbarGo.transform;
            scrollbarRt.anchorMin = new Vector2(1f, 0f);
            scrollbarRt.anchorMax = new Vector2(1f, 1f);
            scrollbarRt.pivot = new Vector2(1f, 0.5f);
            scrollbarRt.offsetMin = new Vector2(-18f, 8f);
            scrollbarRt.offsetMax = new Vector2(-6f, -8f);
            scrollbarGo.AddComponent<Image>().color = new Color(0.82f, 0.80f, 0.72f, 1f);
            Scrollbar scrollbar = scrollbarGo.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            GameObject slidingArea = CreateRect("Sliding Area", scrollbarGo.transform, Vector2.zero, Vector2.zero);
            RectTransform slidingRt = (RectTransform)slidingArea.transform;
            slidingRt.anchorMin = Vector2.zero;
            slidingRt.anchorMax = Vector2.one;
            slidingRt.offsetMin = new Vector2(2f, 2f);
            slidingRt.offsetMax = new Vector2(-2f, -2f);

            GameObject handle = CreateRect("Handle", slidingArea.transform, Vector2.zero, Vector2.zero);
            RectTransform handleRt = (RectTransform)handle.transform;
            handleRt.anchorMin = Vector2.zero;
            handleRt.anchorMax = Vector2.one;
            handleRt.offsetMin = Vector2.zero;
            handleRt.offsetMax = Vector2.zero;
            Image handleImg = handle.AddComponent<Image>();
            handleImg.color = new Color(0.12f, 0.32f, 0.30f, 0.95f);
            scrollbar.targetGraphic = handleImg;
            scrollbar.handleRect = handleRt;

            _paperScrollRect.viewport = viewportRt;
            _paperScrollRect.content = _paperScrollContent;
            _paperScrollRect.verticalScrollbar = scrollbar;
            _paperScrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;

            GameObject bottomLine = CreateRect("BottomDivider", _paperCardRoot.transform, new Vector2(0f, -178f), new Vector2(760f, 2f));
            bottomLine.AddComponent<Image>().color = new Color(0.15f, 0.30f, 0.28f, 0.45f);

            _paperFooterText = CreateTmp("PaperFooter", _paperCardRoot.transform, new Vector2(0f, -235f), new Vector2(760f, 70f),
                16f, new Color(0.50f, 0.16f, 0.12f, 1f), TextAlignmentOptions.TopLeft, FontStyles.Italic);
            _paperFooterText.richText = true;
            _paperFooterText.textWrappingMode = TextWrappingModes.Normal;
            _paperFooterText.overflowMode = TextOverflowModes.Ellipsis;

            _paperCardRoot.SetActive(false);
        }

        private void BuildMg4SynthesisView(Transform panel)
        {
            _mg4Root = CreateRect("MG4_SynthesisContainer", panel, Vector2.zero, new Vector2(1180f, 660f));

            // 1. Khung Sổ Tay Gợi Ý (Pinned Formula Hints) ở phía trên
            GameObject hintBox = CreateRect("PinnedHintsBar", _mg4Root.transform, new Vector2(0f, 272f), new Vector2(1160f, 108f));
            hintBox.AddComponent<Image>().color = new Color(0.89f, 0.87f, 0.79f, 1f);
            Outline hintOutline = hintBox.AddComponent<Outline>();
            hintOutline.effectColor = new Color(0.12f, 0.35f, 0.32f, 0.8f);
            hintOutline.effectDistance = new Vector2(2f, -2f);

            _pinnedHintsText = CreateTmp("PinnedHintsText", hintBox.transform, Vector2.zero, new Vector2(1124f, 94f),
                16.5f, new Color(0.08f, 0.17f, 0.16f, 1f), TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            _pinnedHintsText.richText = true;

            // 2. Cột Trái: Câu đố 1 – Đong dung dịch (Bàn lab)
            GameObject leftCard = CreateRect("VialPuzzleCard", _mg4Root.transform, new Vector2(-295f, -42f), new Vector2(565f, 495f));
            _vialPuzzleCard = leftCard;
            leftCard.AddComponent<Image>().color = new Color(0.98f, 0.97f, 0.93f, 1f);
            Outline leftOutline = leftCard.AddComponent<Outline>();
            leftOutline.effectColor = new Color(0.20f, 0.32f, 0.30f, 0.65f);
            leftOutline.effectDistance = new Vector2(2f, -2f);

            TMP_Text leftHeading = CreateTmp("LeftHeading", leftCard.transform, new Vector2(0f, 214f), new Vector2(520f, 34f),
                21f, new Color(0.09f, 0.24f, 0.34f, 1f), TextAlignmentOptions.Left, FontStyles.Bold);
            leftHeading.text = "Puzzle 1 – Liquid Measuring (Lab Bench)";

            _vialSubHeaderText = CreateTmp("VialSubHeader", leftCard.transform, new Vector2(0f, 180f), new Vector2(520f, 28f),
                16f, new Color(0.32f, 0.36f, 0.38f, 1f), TextAlignmentOptions.Left, FontStyles.Normal);

            float[] vialX = { -165f, 0f, 165f };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                GameObject vialSlot = CreateRect($"VialSlot_{i}", leftCard.transform, new Vector2(vialX[i], -6f), new Vector2(130f, 280f));

                // Khung lọ thủy tinh (chiều cao sẽ co giãn theo dung tích CapA, CapB, CapC)
                GameObject vialOuter = CreateRect("VialOuter", vialSlot.transform, new Vector2(0f, -80f), new Vector2(96f, 180f));
                _vialOuterRects[i] = (RectTransform)vialOuter.transform;
                _vialOuterRects[i].pivot = new Vector2(0.5f, 0f);
                _vialBorderImages[i] = vialOuter.AddComponent<Image>();
                _vialBorderImages[i].color = new Color(0.94f, 0.95f, 0.96f, 1f);
                Outline vialOutline = vialOuter.AddComponent<Outline>();
                vialOutline.effectColor = BorderDefault;
                vialOutline.effectDistance = new Vector2(2.5f, -2.5f);

                // Lớp chất lỏng bên trong lọ
                GameObject fillObj = CreateRect("LiquidFill", vialOuter.transform, Vector2.zero, Vector2.zero);
                RectTransform fillRect = (RectTransform)fillObj.transform;
                fillRect.anchorMin = new Vector2(0f, 0f);
                fillRect.anchorMax = new Vector2(1f, 0f);
                fillRect.pivot = new Vector2(0.5f, 0f);
                fillRect.offsetMin = new Vector2(4f, 4f);
                fillRect.offsetMax = new Vector2(-4f, 4f);
                _vialFillRects[i] = fillRect;
                _vialFillImages[i] = fillObj.AddComponent<Image>();
                _vialFillImages[i].color = LiquidOrange;

                // Nhãn ml trên đỉnh lọ
                _vialVolumeTexts[i] = CreateTmp("VolumeText", vialOuter.transform, new Vector2(0f, 16f), new Vector2(120f, 28f),
                    17f, new Color(0.22f, 0.26f, 0.28f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
                RectTransform volRect = _vialVolumeTexts[i].rectTransform;
                volRect.anchorMin = volRect.anchorMax = new Vector2(0.5f, 1f);
                volRect.pivot = new Vector2(0.5f, 0f);
                volRect.anchoredPosition = new Vector2(0f, 6f);

                // Nút bấm trực tiếp lên thân lọ
                Button vialBtn = vialOuter.AddComponent<Button>();
                vialBtn.targetGraphic = _vialBorderImages[i];
                vialBtn.onClick.AddListener(() => _station?.OnVialClicked(index));
                _vialClickButtons[i] = vialBtn;

                // Nhãn tên Lọ A / Lọ B / Lọ C bên dưới
                _vialNameTexts[i] = CreateTmp("VialName", vialSlot.transform, new Vector2(0f, -108f), new Vector2(125f, 30f),
                    18f, new Color(0.10f, 0.14f, 0.16f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
                _vialNameTexts[i].text = $"Vial {VaccineSynthesisPuzzle.VialName(i)}";
            }

            TMP_Text vialHintFooter = CreateTmp("VialHintFooter", leftCard.transform, new Vector2(0f, -152f), new Vector2(520f, 26f),
                15f, new Color(0.38f, 0.42f, 0.44f, 1f), TextAlignmentOptions.Left, FontStyles.Italic);
            vialHintFooter.text = "Click source vial → click target vial. No scale markings.";

            _resetVialsButton = CreateStyledButton("ResetVialsBtn", "RESET VIALS", leftCard.transform,
                new Vector2(-145f, -204f), new Vector2(210f, 48f), new Color(0.32f, 0.38f, 0.40f, 1f), out _);
            _resetVialsButton.onClick.AddListener(() => _station?.ResetVials());

            _insertVialButton = CreateStyledButton("InsertVialBtn", "INSERT 3 EMPTY PHIALS", leftCard.transform,
                new Vector2(110f, -204f), new Vector2(280f, 48f), new Color(0.10f, 0.54f, 0.42f, 1f), out _insertVialButtonLabel);
            _insertVialButtonImage = _insertVialButton.GetComponent<Image>();
            _insertVialButton.onClick.AddListener(() => _station?.ConfirmInsertVial());

            // 3. Cột Phải: Câu đố 2 – Điều nhiệt (picpod2)
            GameObject rightCard = CreateRect("ThermalPuzzleCard", _mg4Root.transform, new Vector2(295f, -42f), new Vector2(565f, 495f));
            _thermalPuzzleCard = rightCard;
            rightCard.AddComponent<Image>().color = new Color(0.98f, 0.97f, 0.93f, 1f);
            Outline rightOutline = rightCard.AddComponent<Outline>();
            rightOutline.effectColor = new Color(0.20f, 0.32f, 0.30f, 0.65f);
            rightOutline.effectDistance = new Vector2(2f, -2f);

            TMP_Text rightHeading = CreateTmp("RightHeading", rightCard.transform, new Vector2(0f, 214f), new Vector2(520f, 34f),
                21f, new Color(0.09f, 0.24f, 0.34f, 1f), TextAlignmentOptions.Left, FontStyles.Bold);
            rightHeading.text = "Puzzle 2 – Thermal Calibration (picpod2)";

            _thermalSubHeaderText = CreateTmp("ThermalSubHeader", rightCard.transform, new Vector2(0f, 180f), new Vector2(520f, 28f),
                16f, new Color(0.32f, 0.36f, 0.38f, 1f), TextAlignmentOptions.Left, FontStyles.Normal);

            float[] chamberX = { -195f, -95f, 5f };
            const float chamberHeight = 200f;
            for (int i = 0; i < 3; i++)
            {
                GameObject chamberSlot = CreateRect($"ChamberSlot_{i}", rightCard.transform, new Vector2(chamberX[i], 0f), new Vector2(86f, 270f));

                // Số nhiệt độ to đậm phía trên cột
                _chamberValueTexts[i] = CreateTmp("TempValue", chamberSlot.transform, new Vector2(0f, 122f), new Vector2(84f, 34f),
                    24f, new Color(0.10f, 0.14f, 0.16f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);

                // Thân cột nhiệt kế [0..80]
                GameObject gaugeBox = CreateRect("GaugeBox", chamberSlot.transform, new Vector2(0f, -96f), new Vector2(64f, chamberHeight));
                RectTransform gaugeRect = (RectTransform)gaugeBox.transform;
                gaugeRect.pivot = new Vector2(0.5f, 0f);
                gaugeBox.AddComponent<Image>().color = new Color(0.93f, 0.94f, 0.95f, 1f);
                Outline gaugeOutline = gaugeBox.AddComponent<Outline>();
                gaugeOutline.effectColor = BorderDefault;
                gaugeOutline.effectDistance = new Vector2(2f, -2f);

                // Cột màu cam dâng theo nhiệt độ
                GameObject fillObj = CreateRect("TempFill", gaugeBox.transform, Vector2.zero, Vector2.zero);
                RectTransform fillRect = (RectTransform)fillObj.transform;
                fillRect.anchorMin = new Vector2(0f, 0f);
                fillRect.anchorMax = new Vector2(1f, 0f);
                fillRect.pivot = new Vector2(0.5f, 0f);
                fillRect.offsetMin = new Vector2(3f, 3f);
                fillRect.offsetMax = new Vector2(-3f, 3f);
                _chamberFillRects[i] = fillRect;
                _chamberFillImages[i] = fillObj.AddComponent<Image>();
                _chamberFillImages[i].color = LiquidOrange;

                // Vạch đích màu xanh lá ở mức 50/80 (= 62.5% chiều cao cột)
                float targetY = (50f / 80f) * chamberHeight;
                GameObject targetLine = CreateRect("TargetLine50", gaugeBox.transform, new Vector2(0f, targetY), new Vector2(78f, 3.5f));
                RectTransform lineRect = (RectTransform)targetLine.transform;
                lineRect.anchorMin = lineRect.anchorMax = new Vector2(0.5f, 0f);
                targetLine.AddComponent<Image>().color = new Color(0.12f, 0.65f, 0.48f, 1f);

                if (i == 0)
                {
                    TMP_Text lbl50 = CreateTmp("Label50", targetLine.transform, new Vector2(-52f, 8f), new Vector2(34f, 22f),
                        14f, new Color(0.12f, 0.60f, 0.45f, 1f), TextAlignmentOptions.Right, FontStyles.Bold);
                    lbl50.text = "50";
                }

                TMP_Text chamberName = CreateTmp("ChamberName", chamberSlot.transform, new Vector2(0f, -114f), new Vector2(88f, 26f),
                    15.5f, new Color(0.20f, 0.24f, 0.26f, 1f), TextAlignmentOptions.Center, FontStyles.Normal);
                chamberName.text = $"Chamber {i + 1}";
            }

            // 3 Nút điều nhiệt HIGH / MID / LOW bên phải 3 cột
            Color[] btnColors = { HighRed, MidOrange, LowTeal };
            string[] btnTitles = { "HIGH", "MID", "LOW" };
            float[] btnY = { 66f, 0f, -66f };
            for (int i = 0; i < 3; i++)
            {
                int btnIndex = i;
                _thermalButtons[i] = CreateStyledButton($"ThermalBtn_{btnTitles[i]}", btnTitles[i], rightCard.transform,
                    new Vector2(162f, btnY[i]), new Vector2(168f, 56f), btnColors[i], out _thermalButtonLabels[i]);
                _thermalButtonLabels[i].fontSize = 16.5f;
                _thermalButtons[i].onClick.AddListener(() => _station?.PressThermalButton(btnIndex));
            }

            TMP_Text thermalHintFooter = CreateTmp("ThermalHintFooter", rightCard.transform, new Vector2(0f, -152f), new Vector2(520f, 26f),
                15f, new Color(0.38f, 0.42f, 0.44f, 1f), TextAlignmentOptions.Left, FontStyles.Italic);
            thermalHintFooter.text = "Each button affects all 3 chambers simultaneously.";

            _resetThermalButton = CreateStyledButton("ResetThermalBtn", "RESET TEMP", rightCard.transform,
                new Vector2(-135f, -204f), new Vector2(220f, 48f), new Color(0.32f, 0.38f, 0.40f, 1f), out _);
            _resetThermalButton.onClick.AddListener(() => _station?.ResetThermal());

            _repairSabotageButton = CreateStyledButton("RepairSabotageBtn", "CLEAR WARNING", rightCard.transform,
                new Vector2(125f, -204f), new Vector2(250f, 48f), new Color(0.72f, 0.38f, 0.14f, 1f), out _);
            _repairSabotageButton.onClick.AddListener(() => _station?.UseRoleAction());

            // Lớp phủ chỉ khóa khi chưa đặt Vaccine gần ổn định vào máy.
            _thermalLockOverlay = CreateRect("ThermalLockOverlay", rightCard.transform, new Vector2(0f, -15f), new Vector2(545f, 330f));
            _thermalLockOverlay.AddComponent<Image>().color = new Color(0.95f, 0.94f, 0.90f, 0.88f);
            _thermalLockText = CreateTmp("ThermalLockText", _thermalLockOverlay.transform, new Vector2(0f, 40f), new Vector2(480f, 180f),
                19f, new Color(0.14f, 0.26f, 0.25f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            _thermalLockText.richText = true;
            _placePreparedVialButton = CreateStyledButton(
                "PlacePreparedVialBtn",
                "INSERT SEMI-SYNTHESIZED VACCINE",
                _thermalLockOverlay.transform,
                new Vector2(0f, -110f),
                new Vector2(420f, 52f),
                new Color(0.10f, 0.54f, 0.42f, 1f),
                out _);
            _placePreparedVialButton.onClick.AddListener(() => _station?.TryInsertPreparedVialFromUi());
        }

        public void ShowFormula(
            ChemicalMixingStation station,
            Texture2D texture,
            string title,
            string instructions,
            bool canCollectPage)
        {
            ShowFormula(station, texture, title, string.Empty, instructions, string.Empty, canCollectPage);
        }

        public void ShowFormula(
            ChemicalMixingStation station,
            Texture2D texture,
            string headerTitle,
            string sectionHeading,
            string mainBody,
            string footerNote,
            bool canCollectPage)
        {
            EnsureMg4Layout();
            _station = station;
            _isStationView = false;

            if (titleText != null) titleText.text = headerTitle;
            if (statusText != null) statusText.gameObject.SetActive(false);
            if (sequenceText != null) sequenceText.gameObject.SetActive(false);
            if (stationControls != null) stationControls.SetActive(false);
            if (_mg4Root != null) _mg4Root.SetActive(false);

            if (_paperCardRoot != null)
            {
                // ShowFormula được gọi lại mỗi lần UI refresh — chỉ về đầu trang khi mở tài liệu mới,
                // còn lại giữ vị trí cuộn để người chơi kéo xuống được.
                string nextHeader = headerTitle ?? string.Empty;
                string nextBody = mainBody ?? string.Empty;
                bool newDocument = !_paperCardRoot.activeSelf
                                   || (_paperSubHeaderText != null
                                       && _paperSubHeaderText.text != nextHeader);
                bool bodyChanged = _paperBodyText != null && _paperBodyText.text != nextBody;
                float scrollPosition = newDocument || _paperScrollRect == null
                    ? 1f : _paperScrollRect.verticalNormalizedPosition;
                _paperCardRoot.SetActive(true);
                if (_paperSubHeaderText != null) _paperSubHeaderText.text = nextHeader;
                if (_paperSectionTitleText != null) _paperSectionTitleText.text = sectionHeading ?? string.Empty;
                if (_paperBodyText != null)
                {
                    if (bodyChanged) _paperBodyText.text = nextBody;
                    if (newDocument || bodyChanged)
                        RefreshPaperBodyScroll(scrollPosition);
                }
                if (_paperFooterText != null) _paperFooterText.text = footerNote ?? string.Empty;
            }

            if (formulaControls != null) formulaControls.SetActive(true);
            HideOtherHUDsExceptVitals();
            if (collectPageButton != null)
            {
                collectPageButton.gameObject.SetActive(canCollectPage);
                TMP_Text collectLabel = collectPageButton.GetComponentInChildren<TMP_Text>(true);
                if (collectLabel != null && canCollectPage)
                    collectLabel.text = "COLLECT FRAGMENT";
            }
        }

        public void ShowStation(ChemicalMixingStation station)
        {
            ShowStation(station, VaccineSynthesisUiContext.LabBench);
        }

        public void ShowStation(ChemicalMixingStation station, VaccineSynthesisUiContext context)
        {
            EnsureMg4Layout();
            _station = station;
            _uiContext = context;
            _isStationView = true;

            if (titleText != null)
            {
                titleText.text = context == VaccineSynthesisUiContext.ThermalPod
                    ? "MG4 – PICPOD2 (INSERT SEMI-SYNTHESIZED VACCINE + THERMAL CONTROL → MASTER VACCINE)"
                    : "MG4 – LAB BENCH (3 EMPTY PHIALS → MEASURE → SEMI-SYNTHESIZED VACCINE)";
            }
            if (statusText != null) statusText.gameObject.SetActive(true);
            if (_paperCardRoot != null) _paperCardRoot.SetActive(false);
            if (formulaControls != null) formulaControls.SetActive(false);
            HideOtherHUDsExceptVitals();
            if (stationControls != null) stationControls.SetActive(true);
            if (_mg4Root != null) _mg4Root.SetActive(true);

            ApplyContextVisibility();
            _station.RefreshChemicalUI(this);
        }

        private void ApplyContextVisibility()
        {
            bool lab = _uiContext == VaccineSynthesisUiContext.LabBench;
            if (_vialPuzzleCard != null) _vialPuzzleCard.SetActive(lab);
            if (_thermalPuzzleCard != null) _thermalPuzzleCard.SetActive(!lab);

            // Khi chỉ hiện 1 panel, căn giữa cho dễ nhìn.
            if (_vialPuzzleCard != null && lab)
                ((RectTransform)_vialPuzzleCard.transform).anchoredPosition = new Vector2(0f, -42f);
            if (_thermalPuzzleCard != null && !lab)
                ((RectTransform)_thermalPuzzleCard.transform).anchoredPosition = new Vector2(0f, -42f);
        }

        public void RefreshSynthesisStation(
            ChemicalMixingStation station,
            int stage,
            bool canAct,
            bool hasMissingPage,
            bool isSabotaged,
            string compactHints,
            string statusLine,
            VaccineSynthesisUiContext uiContext = VaccineSynthesisUiContext.LabBench)
        {
            EnsureMg4Layout();
            if (!_isStationView || station == null) return;

            _uiContext = uiContext;
            ApplyContextVisibility();

            if (statusText != null) statusText.text = statusLine;
            if (_pinnedHintsText != null) _pinnedHintsText.text = compactHints;

            // ── Cập nhật Câu đố 1: Đong dung dịch 3 lọ ─────────────────────
            int[] caps = { Mathf.Max(1, station.CapA), Mathf.Max(1, station.CapB), Mathf.Max(1, station.CapC) };
            int[] curs = { station.CurA, station.CurB, station.CurC };
            int maxCap = Mathf.Max(caps[0], Mathf.Max(caps[1], caps[2]));

            bool emptyLoaded = !station.AreEmptyPhialsPendingLoad();

            if (_vialSubHeaderText != null)
            {
                if (!emptyLoaded)
                {
                    int next = station.NextEmptyPhialSlot();
                    bool holdsNext = next >= 0 && station.LocalPlayerHoldsPhial(next);
                    string nextName = next >= 0
                        ? ChemicalMixingStation.EmptyPhialDisplayName
                        : "empty phial";
                    _vialSubHeaderText.text = holdsNext
                        ? $"Step 0: Press button to insert {nextName} onto bench."
                        : $"Step 0: Requires {nextName} in inventory ({station.CountInsertedEmptyPhials()}/{ChemicalMixingStation.RequiredEmptyPhials} inserted).";
                }
                else
                {
                    _vialSubHeaderText.text =
                        $"Requirement: Vial C must contain exactly {station.TargetC} ml  ·  Pours: {station.PoursUsed} / {station.MaxPours}  ·  Spare: {station.SpareVialsLeft}/3";
                }
            }

            bool vialMeasuringActive = canAct && emptyLoaded && stage == ChemicalMixingStation.StageVialMeasuring;
            bool vialMeasuredReady = emptyLoaded && curs[2] == station.TargetC;

            for (int i = 0; i < 3; i++)
            {
                float heightRatio = Mathf.Clamp((float)caps[i] / maxCap, 0.38f, 1f);
                float outerHeight = 195f * heightRatio;
                _vialOuterRects[i].sizeDelta = new Vector2(96f, outerHeight);

                float fillRatio = emptyLoaded ? Mathf.Clamp01((float)curs[i] / caps[i]) : 0f;
                float fillHeight = Mathf.Max(0f, (outerHeight - 8f) * fillRatio);
                _vialFillRects[i].sizeDelta = new Vector2(0f, fillHeight);
                _vialFillImages[i].color = (i == 2 && vialMeasuredReady) ? LiquidReadyGreen : LiquidOrange;

                _vialVolumeTexts[i].text = emptyLoaded ? $"{curs[i]}/{caps[i]} ml" : "— / —";
                _vialClickButtons[i].interactable = vialMeasuringActive;

                bool isSelected = station.SelectedSourceVial == i;
                Outline outline = _vialOuterRects[i].GetComponent<Outline>();
                if (outline != null)
                {
                    outline.effectColor = isSelected
                        ? BorderSelected
                        : (i == 2 && vialMeasuredReady) ? LiquidReadyGreen : BorderDefault;
                    outline.effectDistance = isSelected ? new Vector2(4f, -4f) : new Vector2(2.5f, -2.5f);
                }
            }

            if (_resetVialsButton != null)
                _resetVialsButton.interactable = canAct && emptyLoaded
                    && (stage == ChemicalMixingStation.StageVialMeasuring || stage == ChemicalMixingStation.StageVialReadyToInsert);

            if (_insertVialButton != null)
            {
                if (!emptyLoaded)
                {
                    int next = station.NextEmptyPhialSlot();
                    int inserted = station.CountInsertedEmptyPhials();
                    bool holdsNext = next >= 0 && station.LocalPlayerHoldsPhial(next);
                    _insertVialButton.interactable = canAct && holdsNext;
                    if (_insertVialButtonLabel != null)
                        _insertVialButtonLabel.text = holdsNext
                            ? $"INSERT {ChemicalMixingStation.EmptyPhialDisplayName.ToUpperInvariant()} ({inserted}/{ChemicalMixingStation.RequiredEmptyPhials})"
                            : next >= 0
                                ? $"REQUIRES {ChemicalMixingStation.EmptyPhialDisplayName.ToUpperInvariant()} ({inserted}/{ChemicalMixingStation.RequiredEmptyPhials})"
                                : "COLLECT 3 EMPTY PHIALS FIRST";
                }
                else
                {
                    bool canExport = canAct
                        && vialMeasuredReady
                        && stage < ChemicalMixingStation.StageThermalControl
                        && (stage == ChemicalMixingStation.StageVialMeasuring
                            || stage == ChemicalMixingStation.StageVialReadyToInsert);
                    _insertVialButton.interactable = canExport;
                    if (_insertVialButtonLabel != null)
                    {
                        if (stage >= ChemicalMixingStation.StageThermalControl)
                            _insertVialButtonLabel.text = "INSERTED IN PICPOD2 ✓";
                        else if (station.LocalPlayerHasPreparedVial() || station.PreparedVialExported)
                            _insertVialButtonLabel.text = "VACCINE READY — TAKE TO PICPOD2";
                        else if (vialMeasuredReady)
                            _insertVialButtonLabel.text = $"TAKE VACCINE ({station.TargetC} ML)";
                        else
                            _insertVialButtonLabel.text = $"REQUIRES VIAL C AT {station.TargetC} ML";
                    }
                }
            }

            // ── Cập nhật Câu đố 2: Điều nhiệt 3 khoang ────────────────────
            if (_thermalSubHeaderText != null)
            {
                _thermalSubHeaderText.text =
                    $"Target: All 3 chambers = 50  ·  Fail if < 0 or > 80  ·  Moves: {station.ThermalMovesUsed} / {station.MaxThermalMoves}";
            }

            int[] temps = { station.CurrentTemp.x, station.CurrentTemp.y, station.CurrentTemp.z };
            const float chamberHeight = 200f;
            for (int i = 0; i < 3; i++)
            {
                _chamberValueTexts[i].text = temps[i].ToString();
                float ratio = Mathf.Clamp01(temps[i] / 80f);
                _chamberFillRects[i].sizeDelta = new Vector2(0f, (chamberHeight - 6f) * ratio);
                _chamberFillImages[i].color = temps[i] == 50 ? LiquidReadyGreen : LiquidOrange;
            }

            Vector3Int[] vecs = { station.HighVec, station.MidVec, station.LowVec };
            string[] btnNames = { "HIGH", "MID", "LOW" };
            bool settling = station.IsThermalSettling;
            bool canPressThermal = canAct && stage == ChemicalMixingStation.StageThermalControl
                                   && !settling && !station.IsComplete;

            for (int i = 0; i < 3; i++)
            {
                _thermalButtons[i].interactable = canPressThermal;
                _thermalButtonLabels[i].text = settling
                    ? $"{btnNames[i]}\n<size=82%>Stabilizing…</size>"
                    : $"{btnNames[i]}\n<size=82%>{VaccineSynthesisPuzzle.FormatVector(vecs[i])}</size>";
            }

            if (_resetThermalButton != null)
                _resetThermalButton.interactable = canPressThermal;

            if (settling && _thermalSubHeaderText != null)
            {
                int left = Mathf.CeilToInt(station.ThermalSettleRemainingSeconds);
                _thermalSubHeaderText.text =
                    $"Chambers at 50/50/50 — stabilizing vaccine sample… {left}s left";
            }

            if (_repairSabotageButton != null)
            {
                _repairSabotageButton.gameObject.SetActive(isSabotaged);
                _repairSabotageButton.interactable = canAct && isSabotaged;
            }

            if (_thermalLockOverlay != null)
            {
                bool locked = stage < ChemicalMixingStation.StageThermalControl;
                _thermalLockOverlay.SetActive(locked);
                bool holdsPrepared = station.LocalPlayerHasPreparedVial();
                if (_placePreparedVialButton != null)
                    _placePreparedVialButton.gameObject.SetActive(locked && holdsPrepared && canAct);
                if (locked && _thermalLockText != null)
                {
                    _thermalLockText.text = holdsPrepared
                        ? $"<b>{ChemicalMixingStation.NearStableDisplayName.ToUpperInvariant()} READY</b>\n\nClick button below to insert into pod.\nVial will be consumed to begin thermal control."
                        : $"<b>NO {ChemicalMixingStation.NearStableDisplayName.ToUpperInvariant()}</b>\n\nMeasure solution at lab bench, retrieve semi-synthesized vial,\nthen return here to insert into chamber.";
                }
            }
        }

        // Giữ hàm cũ để tương thích ngược nếu có nơi gọi
        public void RefreshStation(
            string instructions,
            string status,
            string sequence,
            bool canSelectReagents,
            bool canMix,
            bool showRoleAction,
            bool canUseRoleAction,
            string roleActionText)
        {
            if (_station != null)
                _station.RefreshChemicalUI(this);
        }

        private void RefreshPaperBodyScroll(float normalizedPosition)
        {
            if (_paperBodyText == null || _paperScrollRect == null || _paperScrollContent == null)
                return;

            Canvas.ForceUpdateCanvases();
            float width = Mathf.Max(120f, _paperScrollRect.viewport.rect.width - 8f);
            float preferred = _paperBodyText.GetPreferredValues(_paperBodyText.text, width, 0f).y;
            float height = Mathf.Max(_paperScrollRect.viewport.rect.height, preferred + 16f);
            _paperBodyText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, preferred);
            _paperScrollContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);

            Canvas.ForceUpdateCanvases();
            _paperScrollRect.verticalNormalizedPosition = normalizedPosition;
            _paperScrollRect.velocity = Vector2.zero;
        }

        private GameObject CreateRect(string name, Transform parent, Vector2 anchoredPos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return go;
        }

        private TMP_Text CreateTmp(
            string name,
            Transform parent,
            Vector2 anchoredPos,
            Vector2 size,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment,
            FontStyles style)
        {
            GameObject go = CreateRect(name, parent, anchoredPos, size);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (_font != null) tmp.font = _font;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.fontStyle = style;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private Button CreateStyledButton(
            string name,
            string label,
            Transform parent,
            Vector2 anchoredPos,
            Vector2 size,
            Color color,
            out TMP_Text labelText)
        {
            GameObject go = CreateRect(name, parent, anchoredPos, size);
            Image img = go.AddComponent<Image>();
            img.color = color;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.colors = new ColorBlock
            {
                normalColor = color,
                highlightedColor = Color.Lerp(color, Color.white, 0.16f),
                pressedColor = Color.Lerp(color, Color.black, 0.16f),
                selectedColor = Color.Lerp(color, Color.white, 0.10f),
                disabledColor = new Color(color.r, color.g, color.b, 0.42f),
                colorMultiplier = 1f,
                fadeDuration = 0.1f
            };
            labelText = CreateTmp("Label", go.transform, Vector2.zero, size - new Vector2(14f, 6f),
                17f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            labelText.text = label;
            labelText.richText = true;
            return btn;
        }

        private void SelectReagent(int index)
        {
            if (_station != null) _station.SelectReagent(index);
        }

        private void ClearSelection()
        {
            if (_station != null) _station.ClearSelection();
        }

        private void Mix()
        {
            if (_station != null) _station.SubmitMix();
        }

        private void UseRoleAction()
        {
            if (_station != null) _station.UseRoleAction();
        }

        private void CollectMissingPage()
        {
            Close();
        }

        private void Close()
        {
            RestoreHiddenHUDs();
            if (_station != null) _station.CloseLocal();
        }
    }
}
