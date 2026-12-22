using Fusion;
using Outbreak.Game;
using OUTBREAK.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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

        [Header("Waypoint Marker")]
        [SerializeField] private EvacuationWaypointMarker waypointMarker;

        [Header("Visual Colors (Art Style Guide)")]
        [SerializeField] private Color colorWaitingVaccine = new Color(1f, 0.78f, 0.15f, 1f); // Neon Amber
        [SerializeField] private Color colorDefending = new Color(0f, 0.95f, 0.65f, 1f);      // Cyber Emerald
        [SerializeField] private Color colorContested = new Color(1f, 0.22f, 0.22f, 1f);      // Red Alert
        [SerializeField] private Color colorBoarding = new Color(0f, 0.85f, 1f, 1f);          // Neon Cyan

        private PlayerState _localPlayer;
        private float _nextPlayerSearch = 0f;
        private float _blinkTimer = 0f;
        private bool _helipadChoiceSent = false;
        private int _lastChoiceSec = -1;
        private int _lastDefenseSec = -1;
        private int _lastDefenseMode = -1;
        private int _lastBoardingSec = -1;
        private string _lastPhaseTitle;
        private string _lastStatusBadge;
        private string _lastTimerText;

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
            if (waypointMarker == null) waypointMarker = GetComponentInChildren<EvacuationWaypointMarker>(true);
            EnsureScreenCanvas();
            SetVisible(false);
        }

        private const int DedicatedSortingOrder = 92;
        private Canvas _dedicatedCanvas;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void EnsureScreenCanvas()
        {
            // Nếu đã nằm trong Canvas độc lập riêng của EvacuationHUD -> chỉ đảm bảo cấu hình đúng
            if (_dedicatedCanvas != null && transform.parent == _dedicatedCanvas.transform)
            {
                _dedicatedCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _dedicatedCanvas.overrideSorting = true;
                _dedicatedCanvas.sortingOrder = DedicatedSortingOrder;
                return;
            }

            // Tạo Canvas ScreenSpaceOverlay độc lập ở top-level (sortingOrder = 160, trên QuizCanvas 155)
            // để EvacuationHUD giữ nguyên kích thước 580x110 và không bị tắt khi ẩn PlayerStatusCanvas/PlayerHUDCanvas.
            GameObject canvasObj = new GameObject("EvacuationHUD_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = DedicatedSortingOrder;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            _dedicatedCanvas = canvas;
            transform.SetParent(canvasObj.transform, false);
            ResetRectTransform();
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
                if (waypointMarker != null) waypointMarker.Hide();
                return;
            }

            // Chỉ hiển thị khi bước vào Giai đoạn Sơ tán
            bool shouldShow = (tm.CurrentAct == MatchAct.Evacuation);
            SetVisible(shouldShow);

            if (!shouldShow)
            {
                if (waypointMarker != null) waypointMarker.Hide();
                return;
            }

            if (_dedicatedCanvas == null || transform.parent != _dedicatedCanvas.transform)
            {
                Canvas currentCanvas = GetComponentInParent<Canvas>();
                if (currentCanvas == null || currentCanvas.renderMode == RenderMode.WorldSpace)
                {
                    EnsureScreenCanvas();
                }
            }

            UpdateHUDDisplays(tm);
            if (waypointMarker != null) waypointMarker.UpdateMarker(tm, _localPlayer);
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

        private void SetPhaseTitle(string value)
        {
            if (textPhaseTitle != null && _lastPhaseTitle != value)
            {
                _lastPhaseTitle = value;
                textPhaseTitle.text = value;
            }
        }

        private void SetStatusBadge(string value, Color color)
        {
            if (textStatusBadge == null) return;
            if (_lastStatusBadge != value)
            {
                _lastStatusBadge = value;
                textStatusBadge.text = value;
            }
            textStatusBadge.color = color;
        }

        private void SetTimerCountdown(string value, Color color)
        {
            if (textTimerCountdown == null) return;
            if (_lastTimerText != value)
            {
                _lastTimerText = value;
                textTimerCountdown.text = value;
            }
            textTimerCountdown.color = color;
        }

        private void UpdateHUDDisplays(TaskManager tm)
        {
            string padName = tm.SelectedHelipadIndex == 0 ? "ALPHA (WEST GATE)" : 
                            (tm.SelectedHelipadIndex == 1 ? "BETA (EAST GATE)" : "WAITING DCA DECISION");

            if (tm.CurrentEvacState != EvacSubState.ChoosingHelipad)
            {
                _helipadChoiceSent = false;
            }

            switch (tm.CurrentEvacState)
            {
                case EvacSubState.ChoosingHelipad:
                    SetPhaseTitle("EVOCATION PHASE · DESIGNATION OF LANDING POINT");
                    bool hasDCAInRoom = false;
                    var allPlayers = PlayerState.AllPlayers;
                    for (int i = 0; i < allPlayers.Count; i++)
                    {
                        if (allPlayers[i] != null && allPlayers[i].IsDCA)
                        {
                            hasDCAInRoom = true;
                            break;
                        }
                    }
                    bool isLocalDCA = _localPlayer != null && _localPlayer.IsDCA;
                    bool isFallbackChooser = !hasDCAInRoom && _localPlayer != null && !_localPlayer.IsInfected;
                    if (hasDCAInRoom && isLocalDCA)
                    {
                        SetStatusBadge("DCA PLEASE ACCESS DEVICE TO SELECT A REGION", colorWaitingVaccine);
                    }
                    else if (isFallbackChooser)
                    {
                        SetStatusBadge("[Z]: ALPHA BEACH | [X]: BETA BEACH", colorWaitingVaccine);
                    }
                    else
                    {
                        SetStatusBadge("WAITING FOR DCA TO ACCESS THE ZONE SELECTION DEVICE...", colorWaitingVaccine);
                    }
                    if (textTimerCountdown != null)
                    {
                        int choiceSec = Mathf.CeilToInt(tm.EvacChoiceTimer);
                        if (choiceSec != _lastChoiceSec)
                        {
                            _lastChoiceSec = choiceSec;
                            SetTimerCountdown($"{choiceSec}s", colorWaitingVaccine);
                        }
                        else
                        {
                            textTimerCountdown.color = colorWaitingVaccine;
                        }
                    }
                    if (sliderDefenseProgress != null) sliderDefenseProgress.value = 0f;

                    // Khi có DCA trong phòng, KHÔNG bắt phím Z/X từ EvacuationHUD (DCA chọn trực tiếp qua thiết bị DCA Tablet).
                    // Chỉ giữ phím tắt Z/X fallback cho Survivor khi phòng không có DCA để tránh kẹt game.
                    if (isFallbackChooser && !_helipadChoiceSent && tm.SelectedHelipadIndex == -1)
                    {
                        var kb = UnityEngine.InputSystem.Keyboard.current;
                        if (kb != null)
                        {
                            if (kb.zKey.wasPressedThisFrame)
                            {
                                _helipadChoiceSent = true;
                                tm.SetSelectedHelipad(0);
                                Debug.Log("[EvacuationHUD] Survivor (fallback, no DCA) selected Helipad Alpha (West Gate) via Z key!");
                            }
                            else if (kb.xKey.wasPressedThisFrame)
                            {
                                _helipadChoiceSent = true;
                                tm.SetSelectedHelipad(1);
                                Debug.Log("[EvacuationHUD] Survivor (fallback, no DCA) selected Helipad Beta (East Gate) via X key!");
                            }
                        }
                    }
                    break;

                case EvacSubState.InboundToHelipad:
                    SetPhaseTitle($"EVACUATION PHASE · HELIPAD {padName}");
                    SetStatusBadge("BRING THE VACCINE TO THE HELIPAD TO CALL THE HELI!", colorWaitingVaccine);
                    SetTimerCountdown("WAITING VACCHINE", colorWaitingVaccine);
                    if (sliderDefenseProgress != null) sliderDefenseProgress.value = 0f;
                    break;

                case EvacSubState.DefendingZone:
                    SetPhaseTitle($"DEFEDING HELIPAD · {padName}");

                    int totalSec = Mathf.Max(0, Mathf.FloorToInt(tm.EvacDefenseTimer));
                    int defenseMode = !tm.IsVaccineInZone ? 1 : (tm.IsEvacContested ? 2 : 0);

                    if (defenseMode == 1)
                    {
                        // Vaccine bị rơi ra ngoài
                        _blinkTimer += Time.deltaTime * 5f;
                        Color blinkColor = (Mathf.Sin(_blinkTimer) > 0f) ? colorContested : Color.white;
                        SetStatusBadge("[!] VACCINE OUTSIDE LANDING ZONE! TIMER PAUSED", blinkColor);
                        if (totalSec != _lastDefenseSec || defenseMode != _lastDefenseMode)
                        {
                            _lastDefenseSec = totalSec;
                            _lastDefenseMode = defenseMode;
                            SetTimerCountdown($"{totalSec / 60:D2}:{totalSec % 60:D2} (PAUSED)", colorContested);
                        }
                        else if (textTimerCountdown != null)
                        {
                            textTimerCountdown.color = colorContested;
                        }
                    }
                    else if (defenseMode == 2)
                    {
                        // Có quái Infected đột nhập
                        _blinkTimer += Time.deltaTime * 6f;
                        Color blinkColor = (Mathf.Sin(_blinkTimer) > 0f) ? colorContested : Color.white;
                        SetStatusBadge("[!] AREA CONTESTED! ELIMINATE THE INFECTED", blinkColor);
                        if (totalSec != _lastDefenseSec || defenseMode != _lastDefenseMode)
                        {
                            _lastDefenseSec = totalSec;
                            _lastDefenseMode = defenseMode;
                            SetTimerCountdown($"{totalSec / 60:D2}:{totalSec % 60:D2} (CONTESTED)", colorContested);
                        }
                        else if (textTimerCountdown != null)
                        {
                            textTimerCountdown.color = colorContested;
                        }
                    }
                    else
                    {
                        // Phòng thủ an toàn
                        SetStatusBadge("PROTECTING THE VACCINE (HELICOPTER INBOUND)", colorDefending);
                        if (totalSec != _lastDefenseSec || defenseMode != _lastDefenseMode)
                        {
                            _lastDefenseSec = totalSec;
                            _lastDefenseMode = defenseMode;
                            SetTimerCountdown($"{totalSec / 60:D2}:{totalSec % 60:D2}", colorDefending);
                        }
                        else if (textTimerCountdown != null)
                        {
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
                    SetPhaseTitle("HELICOPTER HAS LANDED! GET ON THE HELI!");
                    SetStatusBadge("[URGENT] FULL TEAM HOLDS THE VACCINE. GET ON THE HELI NOW!", colorBoarding);
                    if (textTimerCountdown != null)
                    {
                        int boardingSec = Mathf.CeilToInt(tm.EvacBoardingTimer);
                        if (boardingSec != _lastBoardingSec)
                        {
                            _lastBoardingSec = boardingSec;
                            SetTimerCountdown($"00:{boardingSec:D2}", colorBoarding);
                        }
                        else
                        {
                            textTimerCountdown.color = colorBoarding;
                        }
                    }
                    if (sliderDefenseProgress != null) sliderDefenseProgress.value = 1f;
                    if (fillProgressImage != null) fillProgressImage.color = colorBoarding;
                    break;

                case EvacSubState.EvacSuccess:
                    SetPhaseTitle("SUCCESSFUL!");
                    SetStatusBadge("[WIN] THE WHOLE TEAM WAS SAVED WITH THE VACCINE!", colorDefending);
                    break;

                case EvacSubState.EvacFailed:
                    SetPhaseTitle("FAILED!");
                    SetStatusBadge("[FAIL] THE EPIDEMIC HAS COVER THE FACILITY!", colorContested);
                    break;
            }
        }
    }
}
