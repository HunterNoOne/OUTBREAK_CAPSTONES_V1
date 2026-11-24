using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Fusion;
using OUTBREAK.Game;
using Outbreak.Game;

namespace Outbreak.UI
{
    /// <summary>
    /// HUD Hiển thị tiến trình Giai đoạn Sơ tán (Evacuation HUD).
    /// - Không gen UI bằng code (hoàn toàn dùng Prefab và Serialized Fields).
    /// - Hiển thị tên bãi đáp đã chọn (Alpha/Beta).
    /// - Thanh tiến độ 120s phòng thủ + Đồng hồ đếm ngược.
    /// - Nhãn cảnh báo động: Chờ Vaccine / Đang phòng thủ / Bị Tranh Chấp (Đỏ) / Lên trực thăng (15s).
    /// </summary>
    public class EvacuationHUD : MonoBehaviour
    {
        public static EvacuationHUD Instance { get; private set; }

        [Header("Root & Visibility")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Labels & Text Displays")]
        [SerializeField] private TextMeshProUGUI textPhaseTitle;
        [SerializeField] private TextMeshProUGUI textStatusBadge;
        [SerializeField] private TextMeshProUGUI textTimerCountdown;

        [Header("Defense Progress Bar")]
        [SerializeField] private Slider sliderDefenseProgress;
        [SerializeField] private Image fillProgressImage;

        [Header("Visual Colors (Art Style Guide)")]
        [SerializeField] private Color colorWaitingVaccine = new Color(1f, 0.78f, 0.15f, 1f); // Neon Amber
        [SerializeField] private Color colorDefending = new Color(0f, 0.95f, 0.65f, 1f);      // Cyber Emerald
        [SerializeField] private Color colorContested = new Color(1f, 0.22f, 0.22f, 1f);      // Red Alert
        [SerializeField] private Color colorBoarding = new Color(0f, 0.85f, 1f, 1f);          // Neon Cyan

        private PlayerState _localPlayer;
        private float _nextPlayerSearch = 0f;
        private float _blinkTimer = 0f;
        private bool _helipadChoiceSent = false;

        /// <summary>
        /// Đảm bảo luôn có 1 instance EvacuationHUD trong Scene (tìm sẵn hoặc nạp từ Resources/UI/EvacuationHUD).
        /// </summary>
        public static EvacuationHUD EnsureInstance()
        {
            if (Instance != null && Instance.gameObject != null)
            {
                if (!Instance.gameObject.activeSelf)
                    Instance.gameObject.SetActive(true);
                return Instance;
            }

            var existing = FindFirstObjectByType<EvacuationHUD>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Instance = existing;
                if (!existing.gameObject.activeSelf)
                    existing.gameObject.SetActive(true);
                return existing;
            }

            var prefab = Resources.Load<GameObject>("UI/EvacuationHUD");
            if (prefab != null)
            {
                var go = Instantiate(prefab);
                go.name = "EvacuationHUD";
                var hud = go.GetComponent<EvacuationHUD>() ?? go.AddComponent<EvacuationHUD>();
                Instance = hud;
                return hud;
            }

            Debug.LogWarning("[EvacuationHUD] Không tìm thấy Prefab tại Resources/UI/EvacuationHUD!");
            return null;
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            EnsureScreenCanvas();
            SetVisible(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void EnsureScreenCanvas()
        {
            Canvas parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas == null || parentCanvas.renderMode == RenderMode.WorldSpace)
            {
                // Tìm canvas của người chơi (ScreenSpaceOverlay)
                Canvas screenCanvas = null;
                var allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var c in allCanvases)
                {
                    if (c.renderMode == RenderMode.ScreenSpaceOverlay && c.gameObject.name.Contains("PlayerStatusCanvas"))
                    {
                        screenCanvas = c;
                        break;
                    }
                }
                if (screenCanvas == null)
                {
                    foreach (var c in allCanvases)
                    {
                        if (c.renderMode == RenderMode.ScreenSpaceOverlay && !c.name.Contains("TaskNavigation"))
                        {
                            screenCanvas = c;
                            break;
                        }
                    }
                }

                if (screenCanvas != null)
                {
                    transform.SetParent(screenCanvas.transform, false);
                    ResetRectTransform();
                }
                else
                {
                    // Nếu không có Canvas Screen nào thì tự nâng cấp thành Canvas ScreenSpaceOverlay
                    transform.SetParent(null, false);
                    var canvas = gameObject.GetComponent<Canvas>() ?? gameObject.AddComponent<Canvas>();
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.sortingOrder = 92;

                    var scaler = gameObject.GetComponent<CanvasScaler>() ?? gameObject.AddComponent<CanvasScaler>();
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920, 1080);
                    scaler.matchWidthOrHeight = 0.5f;

                    if (gameObject.GetComponent<GraphicRaycaster>() == null)
                        gameObject.AddComponent<GraphicRaycaster>();

                    ResetRectTransform();
                }
            }
        }

        private void ResetRectTransform()
        {
            var rt = GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -25f);
                rt.sizeDelta = new Vector2(580f, 110f);
                rt.localScale = Vector3.one;
            }
        }

        private void LateUpdate()
        {
            // 1. Tìm local player nếu chưa có
            if (_localPlayer == null || _localPlayer.Object == null || !_localPlayer.Object.IsValid || !_localPlayer.HasInputAuthority)
            {
                _localPlayer = null;
                if (Time.unscaledTime >= _nextPlayerSearch)
                {
                    NetworkRunner runner = NetworkRunner.GetRunnerForGameObject(gameObject);
                    _localPlayer = PlayerState.FindLocalPlayer(runner);
                    _nextPlayerSearch = Time.unscaledTime + 0.3f;
                }
            }

            var tm = TaskManager.Instance;
            if (tm == null)
            {
                SetVisible(false);
                return;
            }

            // Chỉ hiển thị khi bước vào Giai đoạn Sơ tán
            bool shouldShow = (tm.CurrentAct == MatchAct.Evacuation);
            SetVisible(shouldShow);

            if (!shouldShow) return;

            Canvas currentCanvas = GetComponentInParent<Canvas>();
            if (currentCanvas == null || currentCanvas.renderMode == RenderMode.WorldSpace)
            {
                EnsureScreenCanvas();
            }

            UpdateHUDDisplays(tm);
        }

        private void SetVisible(bool visible)
        {
            if (canvasGroup != null)
            {
                float targetAlpha = visible ? 1f : 0f;
                if (!Mathf.Approximately(canvasGroup.alpha, targetAlpha))
                {
                    canvasGroup.alpha = targetAlpha;
                    canvasGroup.interactable = visible;
                    canvasGroup.blocksRaycasts = visible;
                }
            }
        }

        private void UpdateHUDDisplays(TaskManager tm)
        {
            string padName = tm.SelectedHelipadIndex == 0 ? "ALPHA (CỔNG TÂY)" : 
                            (tm.SelectedHelipadIndex == 1 ? "BETA (CỔNG ĐÔNG)" : "ĐANG CHỜ DCA CHỈ ĐỊNH");

            if (tm.CurrentEvacState != EvacSubState.ChoosingHelipad)
            {
                _helipadChoiceSent = false;
            }

            switch (tm.CurrentEvacState)
            {
                case EvacSubState.ChoosingHelipad:
                    if (textPhaseTitle != null) textPhaseTitle.text = "GIAI ĐOẠN SƠ TÁN · CHỈ ĐỊNH ĐIỂM ĐÁP";
                    bool hasDCAInRoom = PlayerState.AllPlayers.Exists(p => p != null && p.IsDCA);
                    bool isLocalDCA = (_localPlayer != null && _localPlayer.IsDCA) || (!hasDCAInRoom && _localPlayer != null && !_localPlayer.IsInfected);
                    if (textStatusBadge != null)
                    {
                        if (isLocalDCA)
                        {
                            textStatusBadge.text = "[DCA] BẤM PHÍM [Z]: BÃI ALPHA (CỔNG TÂY)  |  PHÍM [X]: BÃI BETA (CỔNG ĐÔNG)";
                            textStatusBadge.color = colorWaitingVaccine;
                        }
                        else
                        {
                            textStatusBadge.text = "ĐANG CHỜ DCA LỰA CHỌN BÃI ĐÁP...";
                            textStatusBadge.color = colorWaitingVaccine;
                        }
                    }
                    if (textTimerCountdown != null)
                    {
                        textTimerCountdown.text = $"{Mathf.CeilToInt(tm.EvacChoiceTimer)}s";
                        textTimerCountdown.color = colorWaitingVaccine;
                    }
                    if (sliderDefenseProgress != null) sliderDefenseProgress.value = 0f;

                    // Chỉ cho phép DCA (hoặc Survivor khi không có ai là DCA) bấm phím Z hoặc X trực tiếp trên bàn phím.
                    // Nếu đang cầm DCA Tablet thì nhường cho DCATabletScreenController.Update() xử lý để tránh gửi trùng RPC trong cùng frame.
                    bool tabletHandlesInput = OUTBREAK.DCA.DCATabletScreenController.Instance != null &&
                                              OUTBREAK.DCA.DCATabletScreenController.Instance.IsHeldByLocalPlayer;
                    if (isLocalDCA && !tabletHandlesInput && !_helipadChoiceSent && tm.SelectedHelipadIndex == -1)
                    {
                        var kb = UnityEngine.InputSystem.Keyboard.current;
                        if (kb != null)
                        {
                            if (kb.zKey.wasPressedThisFrame)
                            {
                                _helipadChoiceSent = true;
                                tm.SetSelectedHelipad(0);
                                Debug.Log("[EvacuationHUD] DCA đã chọn Bãi đáp Alpha (Cổng Tây) bằng phím Z!");
                            }
                            else if (kb.xKey.wasPressedThisFrame)
                            {
                                _helipadChoiceSent = true;
                                tm.SetSelectedHelipad(1);
                                Debug.Log("[EvacuationHUD] DCA đã chọn Bãi đáp Beta (Cổng Đông) bằng phím X!");
                            }
                        }
                    }
                    break;

                case EvacSubState.InboundToHelipad:
                    if (textPhaseTitle != null) textPhaseTitle.text = $"GIAI ĐOẠN SƠ TÁN · BÃI ĐÁP {padName}";
                    if (textStatusBadge != null)
                    {
                        textStatusBadge.text = "MANG VẮC-XIN ĐẾN BÃI ĐÁP ĐỂ GỌI TRỰC THĂNG!";
                        textStatusBadge.color = colorWaitingVaccine;
                    }
                    if (textTimerCountdown != null)
                    {
                        textTimerCountdown.text = "CHỜ VẮC-XIN";
                        textTimerCountdown.color = colorWaitingVaccine;
                    }
                    if (sliderDefenseProgress != null) sliderDefenseProgress.value = 0f;
                    break;

                case EvacSubState.DefendingZone:
                    if (textPhaseTitle != null) textPhaseTitle.text = $"PHÒNG THỦ BÃI ĐÁP · {padName}";

                    float defenseTime = tm.EvacDefenseTimer;
                    int min = Mathf.FloorToInt(defenseTime / 60f);
                    int sec = Mathf.FloorToInt(defenseTime % 60f);
                    string timerStr = $"{min:D2}:{sec:D2}";

                    if (!tm.IsVaccineInZone)
                    {
                        // Vaccine bị rơi ra ngoài
                        _blinkTimer += Time.deltaTime * 5f;
                        Color blinkColor = (Mathf.Sin(_blinkTimer) > 0f) ? colorContested : Color.white;
                        if (textStatusBadge != null)
                        {
                            textStatusBadge.text = "[!] VẮC-XIN BỊ RƠI KHỎI BÃI ĐÁP! ĐỒNG HỒ TẠM DỪNG";
                            textStatusBadge.color = blinkColor;
                        }
                        if (textTimerCountdown != null)
                        {
                            textTimerCountdown.text = $"{timerStr} (TẠM DỪNG)";
                            textTimerCountdown.color = colorContested;
                        }
                    }
                    else if (tm.IsEvacContested)
                    {
                        // Có quái Infected đột nhập
                        _blinkTimer += Time.deltaTime * 6f;
                        Color blinkColor = (Mathf.Sin(_blinkTimer) > 0f) ? colorContested : Color.white;
                        if (textStatusBadge != null)
                        {
                            textStatusBadge.text = "[!] KHU VỰC BỊ TRANH CHẤP! TIÊU DIỆT QUÁI VẬT";
                            textStatusBadge.color = blinkColor;
                        }
                        if (textTimerCountdown != null)
                        {
                            textTimerCountdown.text = $"{timerStr} (TRANH CHẤP)";
                            textTimerCountdown.color = colorContested;
                        }
                    }
                    else
                    {
                        // Phòng thủ an toàn
                        if (textStatusBadge != null)
                        {
                            textStatusBadge.text = "[PHÒNG THỦ] ĐANG BẢO VỆ VẮC-XIN (TRỰC THĂNG ĐANG TỚI)";
                            textStatusBadge.color = colorDefending;
                        }
                        if (textTimerCountdown != null)
                        {
                            textTimerCountdown.text = timerStr;
                            textTimerCountdown.color = colorDefending;
                        }
                    }

                    if (sliderDefenseProgress != null)
                    {
                        sliderDefenseProgress.value = tm.EvacDefenseProgress / 100f;
                    }
                    if (fillProgressImage != null)
                    {
                        fillProgressImage.color = tm.IsEvacContested ? colorContested : colorDefending;
                    }
                    break;

                case EvacSubState.BoardingWindow:
                    if (textPhaseTitle != null) textPhaseTitle.text = "TRỰC THĂNG ĐÃ HẠ CÁNH! LÊN MÁY BAY!";
                    if (textStatusBadge != null)
                    {
                        textStatusBadge.text = "[KHẨN CẤP] TOÀN ĐỘI CẦM VẮC-XIN BƯỚC LÊN TRỰC THĂNG NGAY!";
                        textStatusBadge.color = colorBoarding;
                    }
                    if (textTimerCountdown != null)
                    {
                        int boardingSec = Mathf.CeilToInt(tm.EvacBoardingTimer);
                        textTimerCountdown.text = $"00:{boardingSec:D2}";
                        textTimerCountdown.color = colorBoarding;
                    }
                    if (sliderDefenseProgress != null) sliderDefenseProgress.value = 1f;
                    if (fillProgressImage != null) fillProgressImage.color = colorBoarding;
                    break;

                case EvacSubState.EvacSuccess:
                    if (textPhaseTitle != null) textPhaseTitle.text = "SƠ TÁN THÀNH CÔNG!";
                    if (textStatusBadge != null)
                    {
                        textStatusBadge.text = "[THẮNG] TOÀN ĐỘI ĐÃ ĐƯỢC CỨU THOÁT CÙNG VẮC-XIN!";
                        textStatusBadge.color = colorDefending;
                    }
                    break;

                case EvacSubState.EvacFailed:
                    if (textPhaseTitle != null) textPhaseTitle.text = "SƠ TÁN THẤT BẠI!";
                    if (textStatusBadge != null)
                    {
                        textStatusBadge.text = "[THẤT BẠI] DỊCH BỆNH ĐÃ BAO TRÙM CƠ SỞ!";
                        textStatusBadge.color = colorContested;
                    }
                    break;
            }
        }
    }
}
