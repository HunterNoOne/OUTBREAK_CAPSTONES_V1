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

        [Header("Toggle Hide UI (Optional Inspector Overrides)")]
        [SerializeField] private string showPanelLabel = "SHOW PANEL [H]";
        [SerializeField] private bool overrideToggleColorsWhenHidden = false;
        [SerializeField] private Color hiddenToggleBgColor = new Color(0f, 0.95f, 1f, 0.95f);
        [SerializeField] private Color hiddenToggleTextColor = Color.black;

        public const string PrefabResourcePath = "UI/SurvivorVictoryScreen";

        private Coroutine _fadeCoroutine;
        private bool _isContentHidden = false;
        private readonly List<Canvas> _suppressedCanvases = new List<Canvas>();

        private string _initialToggleLabel;
        private Color _initialToggleBgColor;
        private bool _hasInitialToggleBgColor;
        private Color _initialToggleTextColor;
        private bool _hasInitialToggleTextColor;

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

            // Lưu lại cấu hình Inspector gốc của nút Ẩn/Hiện để không ghi đè chỉnh sửa thủ công
            if (textToggleHideUI != null)
            {
                _initialToggleLabel = textToggleHideUI.text;
                _initialToggleTextColor = textToggleHideUI.color;
                _hasInitialToggleTextColor = true;
            }
            if (btnToggleHideUI != null)
            {
                var img = btnToggleHideUI.GetComponent<Image>();
                if (img != null)
                {
                    _initialToggleBgColor = img.color;
                    _hasInitialToggleBgColor = true;
                }
            }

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
        /// Không tự sinh UI bằng code để tôn trọng tuyệt đối Prefab chỉnh sửa thủ công trong Unity.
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

            var prefab = Resources.Load<GameObject>(PrefabResourcePath);
            if (prefab != null)
            {
                var go = Object.Instantiate(prefab);
                go.name = "SurvivorVictoryScreen";
                Instance = go.GetComponent<SurvivorVictoryUI>();
                if (Instance == null)
                {
                    Debug.LogError($"[SurvivorVictoryUI] Prefab tại 'Assets/Resources/{PrefabResourcePath}.prefab' thiếu component SurvivorVictoryUI!");
                }
                return Instance;
            }

            Debug.LogError($"[SurvivorVictoryUI] Không tìm thấy Prefab tại 'Assets/Resources/{PrefabResourcePath}.prefab' và không có instance nào trong Scene. Hãy đặt Prefab vào Resources/UI hoặc dùng menu 'Outbreak/UI Builders/Build Survivor Victory UI' để tạo mới.");
            return null;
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
            string padName = (helipadIndex == 1) ? "HELIPAD BETA (EAST GATE)" : "HELIPAD ALPHA (WEST GATE)";
            if (textMissionLocation != null)
                textMissionLocation.text = $"EVACUATION POINT: {padName}";

            // Cập nhật thời gian chiến dịch
            int minutes = Mathf.FloorToInt(elapsedSeconds / 60f);
            int seconds = Mathf.FloorToInt(elapsedSeconds % 60f);
            if (textMissionTime != null)
                textMissionTime.text = $"COMPLETION TIME: {minutes:00}:{seconds:00}";

            // Tình trạng Vaccine và Đội
            if (textVaccineStatus != null)
                textVaccineStatus.text = "VACCINE SAMPLE: SECURED INTACT (100%)";

            if (textTeamStatus != null)
                textTeamStatus.text = "RESULT: SUCCESSFULLY EVACUATED BIO-LAB FACILITY";

            // Danh sách thành viên và MVP
            BuildPlayerSummary();

            // Thưởng EXP
            if (textExpReward != null)
                textExpReward.text = "REWARD: +650 EXP (OUTSTANDING OPERATION - RANK S)";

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
                localRole = localPlayer.IsDCA ? "DCA Commander" : "Survivor";
            }

            if (textPlayerSummary != null)
            {
                textPlayerSummary.text = $"• <b>[{localRole}]</b> {localName} - <color=#00FFA3>Evacuated Successfully</color>\n" +
                                         $"• <b>Status:</b> Survived intact, helipad defense complete.";
            }

            if (textMvpTitle != null)
            {
                textMvpTitle.text = "HONOR: <b>OUTBREAK BANE (VACCINE DELIVERER)</b>";
            }

            if (textDetailsContent != null)
            {
                textDetailsContent.text = "<b>OPERATION STATISTICS:</b>\n\n" +
                                          $"• Evacuation Helipad: {(TaskManager.Instance != null && TaskManager.Instance.SelectedHelipadIndex == 1 ? "Beta (Cổng Đông)" : "Alpha (Cổng Tây)")}\n" +
                                          $"• Helipad Defense Progress: 100% / 120s\n" +
                                          $"• Power Grid Status: Stable\n" +
                                          $"• Vaccine Synthesis: Successful\n" +
                                          $"• Rescue Unit: Rescue Helicopter 01 departed safely.\n";
            }
        }

        private void PlayVictoryMusic()
        {
            if (audioSource == null) return;

            // Tôn trọng AudioClip, volume và loop mà người dùng đã chỉnh trên Prefab/Inspector
            AudioClip clipToPlay = victoryBgm != null ? victoryBgm : audioSource.clip;
            if (clipToPlay == null)
            {
                clipToPlay = Resources.Load<AudioClip>("Audio/Heroes Theme");
            }

            if (clipToPlay != null)
            {
                if (audioSource.clip != clipToPlay)
                {
                    audioSource.clip = clipToPlay;
                }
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
                    NetWorkManager.Instance.Disconnect();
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
                string defaultLabel = !string.IsNullOrEmpty(_initialToggleLabel) ? _initialToggleLabel : "HIDE PANEL [H]";
                string hiddenLabel = !string.IsNullOrEmpty(showPanelLabel) ? showPanelLabel : "SHOW PANEL [H]";
                textToggleHideUI.text = _isContentHidden ? hiddenLabel : defaultLabel;
            }

            if (overrideToggleColorsWhenHidden)
            {
                if (btnToggleHideUI != null && _hasInitialToggleBgColor)
                {
                    var img = btnToggleHideUI.GetComponent<Image>();
                    if (img != null)
                    {
                        img.color = _isContentHidden ? hiddenToggleBgColor : _initialToggleBgColor;
                    }
                }

                if (textToggleHideUI != null && _hasInitialToggleTextColor)
                {
                    textToggleHideUI.color = _isContentHidden ? hiddenToggleTextColor : _initialToggleTextColor;
                }
            }

            if (btnUnhideFloating != null)
            {
                btnUnhideFloating.gameObject.SetActive(_isContentHidden);
            }
        }
    }
}
