using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using OUTBREAK.Game;
using Outbreak.Game;

namespace Outbreak.UI
{
    /// <summary>
    /// Giao diện Chiến Thắng dành riêng cho Phe Người (Survivor & DCA).
    /// - 100% Cấu trúc Prefab trực quan, toàn quyền chỉnh sửa trên Unity Inspector.
    /// - Sorting Order = 32000 và tự động ẩn mọi Gameplay HUD cũ (Máu, Thể lực, Khung viền, Tooltip...) để không bị đè.
    /// - Nút Ẩn/Hiện bảng nằm độc lập ở góc màn hình và có nút nổi ở giữa, đảm bảo không bao giờ bị mất nút khi ẩn bảng.
    /// - Không có đồng hồ đếm ngược ép buộc (người chơi chủ động bấm nút về Lobby).
    /// - Tích hợp hình ảnh Sci-Fi cứu hộ và bài nhạc Heroes Theme hào hùng.
    /// - Không can thiệp vào logic/UI của phe Infected.
    /// </summary>
    public class SurvivorVictoryUI : MonoBehaviour
    {
        public static SurvivorVictoryUI Instance { get; private set; }

        [Header("Root & Visibility")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image backgroundArtImage;
        [SerializeField] private GameObject contentContainer;

        [Header("Mission Overview Texts")]
        [SerializeField] private TextMeshProUGUI textMissionLocation;
        [SerializeField] private TextMeshProUGUI textMissionTime;
        [SerializeField] private TextMeshProUGUI textVaccineStatus;
        [SerializeField] private TextMeshProUGUI textTeamStatus;

        [Header("Player & Performance Texts")]
        [SerializeField] private TextMeshProUGUI textPlayerSummary;
        [SerializeField] private TextMeshProUGUI textMvpTitle;
        [SerializeField] private TextMeshProUGUI textExpReward;

        [Header("Interactive Buttons")]
        [SerializeField] private Button btnReturnLobby;
        [SerializeField] private Button btnMatchDetails;
        [SerializeField] private Button btnCloseDetails;
        [SerializeField] private Button btnToggleHideUI;
        [SerializeField] private TextMeshProUGUI textToggleHideUI;
        [SerializeField] private Button btnUnhideFloating;
        [SerializeField] private Button btnFooterHideUI;

        [Header("Details Popup (Tùy chọn xem chi tiết)")]
        [SerializeField] private GameObject panelDetailsPopup;
        [SerializeField] private TextMeshProUGUI textDetailsContent;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip victoryBgm;

        private Coroutine _fadeCoroutine;
        private bool _isContentHidden = false;
        private readonly List<Canvas> _suppressedCanvases = new List<Canvas>();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }

            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();

            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();

            // Gán sự kiện cho các nút bấm
            if (btnReturnLobby != null)
                btnReturnLobby.onClick.AddListener(OnClickReturnToLobby);

            if (btnMatchDetails != null)
                btnMatchDetails.onClick.AddListener(OnClickToggleDetails);

            if (btnCloseDetails != null)
                btnCloseDetails.onClick.AddListener(OnClickToggleDetails);

            if (btnToggleHideUI != null)
                btnToggleHideUI.onClick.AddListener(OnClickToggleHideUI);

            if (btnUnhideFloating != null)
                btnUnhideFloating.onClick.AddListener(OnClickToggleHideUI);

            if (btnFooterHideUI != null)
                btnFooterHideUI.onClick.AddListener(OnClickToggleHideUI);

            // Cho phép nhấp vào hình nền để hiện lại bảng nếu đang ẩn
            if (backgroundArtImage != null)
            {
                var artBtn = backgroundArtImage.GetComponent<Button>();
                if (artBtn == null) artBtn = backgroundArtImage.gameObject.AddComponent<Button>();
                artBtn.transition = Selectable.Transition.None;
                artBtn.onClick.AddListener(() =>
                {
                    if (_isContentHidden)
                    {
                        OnClickToggleHideUI();
                    }
                });
            }

            if (panelDetailsPopup != null)
                panelDetailsPopup.SetActive(false);

            if (btnUnhideFloating != null)
                btnUnhideFloating.gameObject.SetActive(false);

            // Mặc định ẩn khi vừa khởi tạo
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
        }

        private void Update()
        {
            // Lắng nghe phím tắt điều khiển khi giao diện chiến thắng đang mở
            if (canvasGroup != null && canvasGroup.alpha > 0.1f)
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb == null) return;

                // Phím H: Ẩn / Hiện Bảng thông tin
                if (kb.hKey.wasPressedThisFrame)
                {
                    OnClickToggleHideUI();
                }
                // Phím Space hoặc ESC: Nếu đang ẩn bảng thì bấm để hiện lại ngay
                else if (_isContentHidden && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                {
                    OnClickToggleHideUI();
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Đảm bảo luôn có 1 instance SurvivorVictoryUI sẵn sàng.
        /// Tìm trong Scene trước, nếu chưa có thì nạp từ Prefab trong Resources.
        /// </summary>
        public static SurvivorVictoryUI EnsureInstance()
        {
            if (Instance != null && Instance.gameObject != null)
                return Instance;

            var found = Object.FindFirstObjectByType<SurvivorVictoryUI>(FindObjectsInactive.Include);
            if (found != null)
            {
                Instance = found;
                return found;
            }

            var prefab = Resources.Load<GameObject>("UI/SurvivorVictoryScreen");
            if (prefab != null)
            {
                var go = Object.Instantiate(prefab);
                go.name = "SurvivorVictoryScreen";
                Instance = go.GetComponent<SurvivorVictoryUI>();
                return Instance;
            }

            // Fallback an toàn nếu chưa bấm tạo Prefab trong Editor
            return CreateRuntimeFallbackInstance();
        }

        private static SurvivorVictoryUI CreateRuntimeFallbackInstance()
        {
            var existing = Object.FindFirstObjectByType<SurvivorVictoryUI>(FindObjectsInactive.Include);
            if (existing != null) return existing;

            GameObject root = new GameObject("SurvivorVictoryScreen");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 32000; // Đặt layer cao nhất game để đè sạch UI cũ

            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            root.AddComponent<GraphicRaycaster>();
            var cg = root.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            var audioSrc = root.AddComponent<AudioSource>();
            audioSrc.playOnAwake = false;
            audioSrc.loop = true;
            audioSrc.volume = 0.85f;

            var ui = root.AddComponent<SurvivorVictoryUI>();
            ui.canvasGroup = cg;
            ui.audioSource = audioSrc;

            var art = Resources.Load<Sprite>("UI/SurvivorVictoryArt");
            var font = Resources.Load<TMP_FontAsset>("Fonts/SVN-Avo Bold SDF");
            var bgm = Resources.Load<AudioClip>("Audio/Heroes Theme");
            ui.victoryBgm = bgm;

            // 1. Background Image (Chiếm trọn màn hình)
            GameObject bgGO = new GameObject("Background_Art");
            bgGO.transform.SetParent(root.transform, false);
            var bgRect = bgGO.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;
            var bgImg = bgGO.AddComponent<Image>();
            bgImg.sprite = art;
            bgImg.color = Color.white;
            ui.backgroundArtImage = bgImg;

            // 2. Nút Cố Định Ẩn/Hiện Bảng (Nằm trên Root Canvas - Không bao giờ bị biến mất!)
            var (btnToggle, txtToggle) = CreateButtonWithLabel("Btn_ToggleHideUI_TopRight", root, font, "ẨN BẢNG [H]", new Color(0.10f, 0.16f, 0.24f, 0.88f), new Color(0f, 0.95f, 1f, 1f), new Vector2(0.80f, 0.92f), new Vector2(0.97f, 0.97f));
            ui.btnToggleHideUI = btnToggle;
            ui.textToggleHideUI = txtToggle;
            btnToggle.onClick.AddListener(ui.OnClickToggleHideUI);

            // 3. Nút Nổi Hình Viên Thuốc (Xuất hiện ở giữa dưới khi bảng đang ẩn)
            var (btnUnhide, _) = CreateButtonWithLabel("Btn_UnhideFloating", root, font, "NHẤP VÀO ĐÂY HOẶC BẤM [H] ĐỂ HIỆN LẠI BẢNG THÀNH TÍCH", new Color(0f, 0.95f, 1f, 0.95f), Color.black, new Vector2(0.26f, 0.04f), new Vector2(0.74f, 0.10f));
            btnUnhide.onClick.AddListener(ui.OnClickToggleHideUI);
            btnUnhide.gameObject.SetActive(false);
            ui.btnUnhideFloating = btnUnhide;

            // 4. Content Container (Vùng thông tin & thành tích ở nửa dưới màn hình)
            GameObject contentGO = new GameObject("Content_Container");
            contentGO.transform.SetParent(root.transform, false);
            var contentRect = contentGO.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0.04f, 0.04f);
            contentRect.anchorMax = new Vector2(0.96f, 0.44f);
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;
            var contentImg = contentGO.AddComponent<Image>();
            contentImg.color = new Color(0.03f, 0.06f, 0.10f, 0.88f);
            var outline = contentGO.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0.95f, 1f, 0.4f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            ui.contentContainer = contentGO;

            // Panel Overview (Cột trái)
            GameObject ovGO = new GameObject("Panel_Overview");
            ovGO.transform.SetParent(contentGO.transform, false);
            var ovRect = ovGO.AddComponent<RectTransform>();
            ovRect.anchorMin = new Vector2(0.03f, 0.28f);
            ovRect.anchorMax = new Vector2(0.48f, 0.94f);
            ovRect.offsetMin = Vector2.zero;
            ovRect.offsetMax = Vector2.zero;

            ui.textMissionLocation = CreateTextElement("Text_MissionLocation", ovGO, font, "ĐIỂM SƠ TÁN: BÃI ĐÁP ALPHA (CỔNG TÂY)", 16, FontStyles.Bold, new Color(0f, 0.95f, 1f, 1f), new Vector2(0, 0.75f), new Vector2(1, 1f));
            ui.textMissionTime = CreateTextElement("Text_MissionTime", ovGO, font, "THỜI GIAN HOÀN THÀNH: 08:42", 15, FontStyles.Normal, new Color(1f, 0.85f, 0.2f, 1f), new Vector2(0, 0.50f), new Vector2(1, 0.75f));
            ui.textVaccineStatus = CreateTextElement("Text_VaccineStatus", ovGO, font, "MẪU VẬT VẮC-XIN: NGUYÊN VẸN 100%", 15, FontStyles.Normal, new Color(0f, 1f, 0.65f, 1f), new Vector2(0, 0.25f), new Vector2(1, 0.50f));
            ui.textTeamStatus = CreateTextElement("Text_TeamStatus", ovGO, font, "TÌNH TRẠNG: TẨU THOÁT THÀNH CÔNG KHỎI TRẠM BIO-LAB", 14, FontStyles.Normal, Color.white, new Vector2(0, 0f), new Vector2(1, 0.25f));

            // Panel Debrief (Cột phải)
            GameObject dbGO = new GameObject("Panel_Debrief");
            dbGO.transform.SetParent(contentGO.transform, false);
            var dbRect = dbGO.AddComponent<RectTransform>();
            dbRect.anchorMin = new Vector2(0.52f, 0.28f);
            dbRect.anchorMax = new Vector2(0.97f, 0.94f);
            dbRect.offsetMin = Vector2.zero;
            dbRect.offsetMax = Vector2.zero;

            ui.textPlayerSummary = CreateTextElement("Text_PlayerSummary", dbGO, font, "• <b>[DCA Chỉ Huy]</b> Player - Tẩu Thoát Thành Công\n• <b>Trạng thái:</b> Sống sót trọn vẹn, giải cứu mẫu vật.", 15, FontStyles.Normal, Color.white, new Vector2(0, 0.50f), new Vector2(1, 1f));
            ui.textMvpTitle = CreateTextElement("Text_MvpTitle", dbGO, font, "VINH DANH: <b>KHẮC TINH DỊCH BỆNH (VACCINE DELIVERER)</b>", 16, FontStyles.Bold, new Color(1f, 0.85f, 0.15f, 1f), new Vector2(0, 0.25f), new Vector2(1, 0.50f));
            ui.textExpReward = CreateTextElement("Text_ExpReward", dbGO, font, "ĐIỂM THƯỞNG: +650 EXP (CHIẾN DỊCH XUẤT SẮC - HẠNG S)", 15, FontStyles.Bold, new Color(0f, 0.95f, 1f, 1f), new Vector2(0, 0f), new Vector2(1, 0.25f));

            // Footer Buttons
            GameObject footerGO = new GameObject("Footer_Buttons");
            footerGO.transform.SetParent(contentGO.transform, false);
            var footerRect = footerGO.AddComponent<RectTransform>();
            footerRect.anchorMin = new Vector2(0.03f, 0.04f);
            footerRect.anchorMax = new Vector2(0.97f, 0.24f);
            footerRect.offsetMin = Vector2.zero;
            footerRect.offsetMax = Vector2.zero;

            CreateTextElement("Text_ProjectBranding", footerGO, font, "OUTBREAK · SU26SE490 · BIO-CONTAINMENT SUCCESS", 13, FontStyles.Normal, new Color(0.6f, 0.7f, 0.8f, 0.8f), new Vector2(0, 0), new Vector2(0.38f, 1f));

            ui.btnReturnLobby = CreateButtonElement("Btn_ReturnLobby", footerGO, font, "VỀ SẢNH CHỜ", new Color(0f, 0.95f, 1f, 0.95f), Color.black, new Vector2(0.78f, 0.08f), new Vector2(0.99f, 0.92f));
            ui.btnReturnLobby.onClick.AddListener(ui.OnClickReturnToLobby);

            ui.btnMatchDetails = CreateButtonElement("Btn_MatchDetails", footerGO, font, "CHI TIẾT TRẬN ĐẤU", new Color(0.12f, 0.20f, 0.30f, 0.90f), Color.white, new Vector2(0.58f, 0.08f), new Vector2(0.76f, 0.92f));
            ui.btnMatchDetails.onClick.AddListener(ui.OnClickToggleDetails);

            ui.btnFooterHideUI = CreateButtonElement("Btn_FooterHideUI", footerGO, font, "ẨN BẢNG", new Color(0.12f, 0.15f, 0.22f, 0.70f), new Color(0.8f, 0.8f, 0.8f, 0.9f), new Vector2(0.42f, 0.08f), new Vector2(0.56f, 0.92f));
            ui.btnFooterHideUI.onClick.AddListener(ui.OnClickToggleHideUI);

            // Popup Details
            GameObject popupGO = new GameObject("Panel_DetailsPopup");
            popupGO.transform.SetParent(root.transform, false);
            var popupRect = popupGO.AddComponent<RectTransform>();
            popupRect.anchorMin = new Vector2(0.25f, 0.25f);
            popupRect.anchorMax = new Vector2(0.75f, 0.75f);
            popupRect.offsetMin = Vector2.zero;
            popupRect.offsetMax = Vector2.zero;

            var popupBg = popupGO.AddComponent<Image>();
            popupBg.color = new Color(0.04f, 0.08f, 0.14f, 0.96f);
            var popupOutline = popupGO.AddComponent<Outline>();
            popupOutline.effectColor = new Color(0f, 0.95f, 1f, 0.8f);
            popupOutline.effectDistance = new Vector2(2f, -2f);

            ui.textDetailsContent = CreateTextElement("Text_DetailsContent", popupGO, font, "CHI TIẾT BÁO CÁO NHIỆM VỤ", 15, FontStyles.Normal, Color.white, new Vector2(0.08f, 0.18f), new Vector2(0.92f, 0.92f));
            ui.btnCloseDetails = CreateButtonElement("Btn_CloseDetails", popupGO, font, "ĐÓNG", new Color(0.8f, 0.2f, 0.2f, 0.95f), Color.white, new Vector2(0.38f, 0.04f), new Vector2(0.62f, 0.15f));
            ui.btnCloseDetails.onClick.AddListener(ui.OnClickToggleDetails);
            popupGO.SetActive(false);
            ui.panelDetailsPopup = popupGO;

            Instance = ui;
            return ui;
        }

        private static TextMeshProUGUI CreateTextElement(string name, GameObject parent, TMP_FontAsset font, string initialText, float fontSize, FontStyles style, Color color, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = initialText;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            return tmp;
        }

        private static Button CreateButtonElement(string name, GameObject parent, TMP_FontAsset font, string labelText, Color bgColor, Color textColor, Vector2 anchorMin, Vector2 anchorMax)
        {
            var (btn, _) = CreateButtonWithLabel(name, parent, font, labelText, bgColor, textColor, anchorMin, anchorMax);
            return btn;
        }

        private static (Button, TextMeshProUGUI) CreateButtonWithLabel(string name, GameObject parent, TMP_FontAsset font, string labelText, Color bgColor, Color textColor, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var img = go.AddComponent<Image>();
            img.color = bgColor;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(bgColor.r * 1.2f, bgColor.g * 1.2f, bgColor.b * 1.2f, 0.9f);
            outline.effectDistance = new Vector2(1f, -1f);

            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(bgColor.r * 1.15f, bgColor.g * 1.15f, bgColor.b * 1.15f, 1f);
            colors.pressedColor = new Color(bgColor.r * 0.8f, bgColor.g * 0.8f, bgColor.b * 0.8f, 1f);
            btn.colors = colors;

            GameObject textGO = new GameObject("Label");
            textGO.transform.SetParent(go.transform, false);
            var textRect = textGO.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            var tmp = textGO.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = labelText;
            tmp.fontSize = 15;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = textColor;
            tmp.alignment = TextAlignmentOptions.Center;

            return (btn, tmp);
        }

        /// <summary>
        /// Kích hoạt màn hình chiến thắng của phe Người.
        /// </summary>
        public void ShowVictory(int helipadIndex = 0, float elapsedSeconds = 0f)
        {
            gameObject.SetActive(true);

            // Đặt Canvas sortingOrder lên cực đại (32000) để đảm bảo đè lên mọi UI trong game
            var canvas = GetComponent<Canvas>();
            if (canvas != null)
            {
                canvas.overrideSorting = true;
                canvas.sortingOrder = 32000;
            }

            // Ẩn toàn bộ gameplay HUD cũ (Máu, Thể Lực, Mic, Tooltip, Khung viền giáp...)
            SuppressAllInGameHUDs();

            // Reset trạng thái ẩn bảng
            _isContentHidden = false;
            if (contentContainer != null) contentContainer.SetActive(true);
            if (panelDetailsPopup != null) panelDetailsPopup.SetActive(false);
            UpdateToggleHideVisuals();

            // Mở khóa chuột để người chơi tương tác với nút bấm
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // Khóa di chuyển nhân vật local nếu đang còn sống
            LockLocalPlayerControls();

            // Cập nhật thông tin địa điểm bãi đáp
            string padName = (helipadIndex == 1) ? "BÃI ĐÁP BETA (CỔNG ĐÔNG)" : "BÃI ĐÁP ALPHA (CỔNG TÂY)";
            if (textMissionLocation != null)
                textMissionLocation.text = $"ĐIỂM SƠ TÁN: {padName}";

            // Cập nhật thời gian chiến dịch
            int minutes = Mathf.FloorToInt(elapsedSeconds / 60f);
            int seconds = Mathf.FloorToInt(elapsedSeconds % 60f);
            if (textMissionTime != null)
                textMissionTime.text = $"THỜI GIAN HOÀN THÀNH: {minutes:00}:{seconds:00}";

            // Tình trạng Vaccine và Đội
            if (textVaccineStatus != null)
                textVaccineStatus.text = "MẪU VẬT VẮC-XIN: BẢO VỆ NGUYÊN VẸN (100%)";

            if (textTeamStatus != null)
                textTeamStatus.text = "KẾT QUẢ: TẨU THOÁT THÀNH CÔNG KHỎI TRẠM BIO-LAB";

            // Danh sách thành viên và MVP
            BuildPlayerSummary();

            // Thưởng EXP
            if (textExpReward != null)
                textExpReward.text = "ĐIỂM THƯỞNG: +650 EXP (CHIẾN DỊCH XUẤT SẮC - HẠNG S)";

            // Phát nhạc chiến thắng hào hùng Heroes Theme
            PlayVictoryMusic();

            // Hiệu ứng mờ dần hiện lên (Smooth Fade-In)
            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = StartCoroutine(FadeInCoroutine());
        }

        private void SuppressAllInGameHUDs()
        {
            // 1. Tắt Tooltip nếu đang mở
            if (ItemTooltipUI.Instance != null)
            {
                ItemTooltipUI.Instance.Hide();
            }
            var tooltips = Object.FindObjectsByType<ItemTooltipUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in tooltips)
            {
                if (t != null && t.gameObject != null)
                {
                    t.Hide();
                    t.gameObject.SetActive(false);
                }
            }

            // 2. Ẩn tất cả các Canvas gameplay trong Scene (trừ Canvas của Victory UI và Cheat Tool)
            _suppressedCanvases.Clear();
            var allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var c in allCanvases)
            {
                if (c == null || c.gameObject == null) continue;
                if (c.transform.root == this.transform.root) continue;
                if (c.gameObject.name.Contains("Cheat")) continue;

                c.enabled = false;
                _suppressedCanvases.Add(c);
            }

            // 3. Tắt chủ động các component HUD nếu chúng chạy cơ chế ngoài canvas
            var statusHuds = Object.FindObjectsByType<PlayerStatusHUD>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var sh in statusHuds)
            {
                if (sh != null && sh.gameObject != null) sh.gameObject.SetActive(false);
            }

            var evacHuds = Object.FindObjectsByType<EvacuationHUD>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var eh in evacHuds)
            {
                if (eh != null && eh.gameObject != null) eh.gameObject.SetActive(false);
            }

            var objHuds = Object.FindObjectsByType<MatchObjectiveHUD>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var oh in objHuds)
            {
                if (oh != null && oh.gameObject != null) oh.gameObject.SetActive(false);
            }

            var invUIs = Object.FindObjectsByType<InventoryUIManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var inv in invUIs)
            {
                if (inv != null && inv.inventoryBagPanel != null) inv.inventoryBagPanel.SetActive(false);
            }
        }

        private void BuildPlayerSummary()
        {
            // Tìm thông tin người chơi phe Người (DCA & Survivor)
            string localName = OUTBREAK.PlayerProfileManager.GetNickname();
            string localRole = "Survivor";

            var localPlayer = PlayerState.FindLocalPlayer();
            if (localPlayer != null)
            {
                localRole = localPlayer.IsDCA ? "DCA Chỉ Huy" : "Survivor";
            }

            if (textPlayerSummary != null)
            {
                textPlayerSummary.text = $"• <b>[{localRole}]</b> {localName} - <color=#00FFA3>Tẩu Thoát Thành Công</color>\n" +
                                         $"• <b>Trạng thái:</b> Sống sót trọn vẹn, hoàn tất bảo vệ bãi đáp.";
            }

            if (textMvpTitle != null)
            {
                textMvpTitle.text = "VINH DANH: <b>KHẮC TINH DỊCH BỆNH (VACCINE DELIVERER)</b>";
            }

            if (textDetailsContent != null)
            {
                textDetailsContent.text = "<b>CHI TIẾT THỐNG KÊ CHIẾN DỊCH:</b>\n\n" +
                                          $"• Bãi đáp tiếp cận: {(TaskManager.Instance != null && TaskManager.Instance.SelectedHelipadIndex == 1 ? "Beta (Cổng Đông)" : "Alpha (Cổng Tây)")}\n" +
                                          $"• Tiến trình bảo vệ bãi đáp: 100% / 120 giây\n" +
                                          $"• Tình trạng nguồn điện: Cấp điện ổn định\n" +
                                          $"• Mẫu Vắc-xin tổng hợp: Thành công\n" +
                                          $"• Đơn vị cứu hộ: Trực thăng giải cứu số 01 đã cất cánh an toàn.\n";
            }
        }

        private void PlayVictoryMusic()
        {
            if (audioSource == null) return;

            if (victoryBgm == null)
            {
                victoryBgm = Resources.Load<AudioClip>("Audio/Heroes Theme");
            }

            if (victoryBgm != null)
            {
                audioSource.clip = victoryBgm;
                audioSource.loop = true;
                audioSource.volume = 0.85f;
                audioSource.Play();
            }
        }

        private IEnumerator FadeInCoroutine()
        {
            if (canvasGroup == null) yield break;

            canvasGroup.alpha = 0f;
            float duration = 0.6f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }

            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        private void LockLocalPlayerControls()
        {
            var controllers = Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            for (int i = 0; i < controllers.Length; i++)
            {
                var pc = controllers[i];
                if (pc != null && pc.HasInputAuthority)
                {
                    pc.enabled = false;
                }
            }
        }

        // ── Xử lý Nút Bấm ──────────────────────────────────────────────────

        public void OnClickReturnToLobby()
        {
            Debug.Log("<color=#00FFA3>[SurvivorVictoryUI] Người chơi nhấn nút: VỀ SẢNH CHỜ.</color>");

            if (audioSource != null)
            {
                audioSource.Stop();
            }

            if (NetWorkManager.Instance != null && NetWorkManager.Instance.runner != null)
            {
                if (NetWorkManager.Instance.runner.IsServer)
                {
                    NetWorkManager.Instance.ReturnAllToLobby();
                }
                else
                {
                    NetWorkManager.Instance.runner.Shutdown();
                }
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(0);
            }
        }

        public void OnClickToggleDetails()
        {
            if (panelDetailsPopup != null)
            {
                panelDetailsPopup.SetActive(!panelDetailsPopup.activeSelf);
            }
        }

        public void OnClickToggleHideUI()
        {
            _isContentHidden = !_isContentHidden;

            if (contentContainer != null)
            {
                contentContainer.SetActive(!_isContentHidden);
            }

            if (panelDetailsPopup != null && _isContentHidden)
            {
                panelDetailsPopup.SetActive(false);
            }

            UpdateToggleHideVisuals();
        }

        private void UpdateToggleHideVisuals()
        {
            if (textToggleHideUI != null)
            {
                textToggleHideUI.text = _isContentHidden ? "HIỆN BẢNG [H]" : "ẨN BẢNG [H]";
            }

            if (btnToggleHideUI != null)
            {
                var img = btnToggleHideUI.GetComponent<Image>();
                if (img != null)
                {
                    img.color = _isContentHidden
                        ? new Color(0f, 0.95f, 1f, 0.95f) // Đổi thành màu Neon Cyan sáng khi đang ẩn để đập ngay vào mắt người chơi
                        : new Color(0.10f, 0.16f, 0.24f, 0.88f);
                }

                if (textToggleHideUI != null)
                {
                    textToggleHideUI.color = _isContentHidden ? Color.black : new Color(0f, 0.95f, 1f, 1f);
                }
            }

            if (btnUnhideFloating != null)
            {
                btnUnhideFloating.gameObject.SetActive(_isContentHidden);
            }
        }
    }
}
