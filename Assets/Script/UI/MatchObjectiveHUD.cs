using Outbreak.Game;
using OUTBREAK.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.UI
{
    /// <summary>
    /// HUD mục tiêu trận đấu: đồng hồ, giai đoạn hiện tại, mục tiêu theo vai, tiến độ,
    /// thanh sơ tán và banner lớn mỗi khi chuyển giai đoạn.
    ///
    /// SETUP: thả component này vào 1 GameObject bất kỳ trong scene map (không cần Canvas/prefab —
    /// HUD tự dựng UI lúc chạy). Nên gán font tiếng Việt (VD: "SVN-Avo Bold SDF") vào ô Font.
    /// </summary>
    public class MatchObjectiveHUD : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private int sortingOrder = 40;
        [SerializeField] private float bannerSeconds = 5f;

        [Header("Colors (theo Art Style Guide)")]
        [SerializeField] private Color survivorColor = new Color32(0xE0, 0x8E, 0x45, 0xFF);
        [SerializeField] private Color infectedColor = new Color32(0xD6, 0x45, 0x50, 0xFF);
        [SerializeField] private Color dcaColor = new Color32(0x2A, 0x9D, 0x8F, 0xFF);
        [SerializeField] private Color panelColor = new Color(0.05f, 0.07f, 0.09f, 0.78f);

        private MatchFlowManager _flow;
        private TextMeshProUGUI _timerText;
        private TextMeshProUGUI _phaseText;
        private TextMeshProUGUI _objectiveText;
        private Image _extractionFill;
        private GameObject _extractionRoot;
        private CanvasGroup _bannerGroup;
        private TextMeshProUGUI _bannerTitle;
        private TextMeshProUGUI _bannerBody;
        private GameObject _panelRoot;
        private float _bannerUntil;
        private float _refreshTimer;

        private void Awake() => BuildUI();

        private void Update()
        {
            if (_flow == null)
            {
                _flow = MatchFlowManager.Instance;
                if (_flow == null) { _panelRoot.SetActive(false); return; }
                _flow.OnFlowChanged += ShowBannerForCurrentState;
                _flow.OnMatchEnded += HandleMatchEnded;
                ShowBannerForCurrentState();
            }

            if (_flow.Object == null || !_flow.Object.IsValid) return;

            _panelRoot.SetActive(_flow.State != MatchState.Ended);
            UpdateTimer();
            UpdateBannerFade();

            _refreshTimer -= Time.deltaTime;
            if (_refreshTimer > 0f) return;
            _refreshTimer = 0.2f;
            UpdateObjective();

            // Giữ banner vai trò suốt thời gian Briefing (local player có thể spawn sau HUD).
            if (_flow.State == MatchState.Briefing)
                ShowBannerForCurrentState();
        }

        private void OnDestroy()
        {
            if (_flow == null) return;
            _flow.OnFlowChanged -= ShowBannerForCurrentState;
            _flow.OnMatchEnded -= HandleMatchEnded;
        }

        // ── Refresh ───────────────────────────────────────────────────────

        private void UpdateTimer()
        {
            if (_flow.State == MatchState.Briefing)
            {
                _timerText.text = $"STARTING IN {Mathf.CeilToInt(_flow.RemainingBriefingSeconds)}";
                _timerText.color = Color.white;
                return;
            }

            if (_flow.IsOvertime)
            {
                _timerText.text = "OVERTIME";
                _timerText.color = infectedColor;
                return;
            }

            float t = _flow.RemainingMatchSeconds;
            _timerText.text = $"{Mathf.FloorToInt(t / 60f):00}:{Mathf.FloorToInt(t % 60f):00}";
            _timerText.color = t <= 60f ? infectedColor : Color.white;
        }

        private void UpdateObjective()
        {
            PlayerState local = PlayerState.FindLocalPlayer(_flow.Runner);
            bool isInfected = local != null && local.IsInfected;
            Color roleColor = RoleColor(local);

            string phaseLabel;
            switch (_flow.State)
            {
                case MatchState.Playing:
                    MatchPhaseDefinition phase = _flow.CurrentPhase;
                    phaseLabel = phase != null
                        ? $"PHASE {_flow.PhaseIndex + 1}/{_flow.PhaseCount} · {phase.title}"
                        : string.Empty;
                    break;
                case MatchState.Extraction:
                    phaseLabel = "FINAL PHASE · EVACUATION";
                    break;
                default:
                    phaseLabel = "PREPARATION";
                    break;
            }

            _phaseText.text = phaseLabel;
            _phaseText.color = roleColor;

            string objective = _flow.GetObjectiveFor(isInfected);
            TaskManager tm = TaskManager.Instance;
            if (_flow.State == MatchState.Playing && tm != null && tm.Object != null && tm.Object.IsValid && tm.RequiredTotalTasks > 0)
                objective += $"  <color=#FFFFFFAA>({tm.CompletedTasks}/{tm.RequiredTotalTasks})</color>";
            _objectiveText.text = objective;

            bool extracting = _flow.State == MatchState.Extraction;
            _extractionRoot.SetActive(extracting);
            if (extracting)
            {
                _extractionFill.fillAmount = _flow.ExtractionHoldSeconds > 0f
                    ? _flow.ExtractionProgress / _flow.ExtractionHoldSeconds
                    : 0f;
                _extractionFill.color = roleColor;
            }
        }

        private Color RoleColor(PlayerState local)
        {
            if (local == null) return Color.white;
            if (local.IsInfected) return infectedColor;
            if (local.IsDCA) return dcaColor;
            return survivorColor;
        }

        // ── Banner ────────────────────────────────────────────────────────

        private void ShowBannerForCurrentState()
        {
            if (_flow == null || _flow.Object == null || !_flow.Object.IsValid) return;

            PlayerState local = PlayerState.FindLocalPlayer(_flow.Runner);
            bool isInfected = local != null && local.IsInfected;

            switch (_flow.State)
            {
                case MatchState.Briefing:
                    string roleName = local == null ? "" : local.IsInfected ? "INFECTED" : local.IsDCA ? "DCA" : "SURVIVOR";
                    string roleGoal = local == null ? "" : local.IsInfected
                        ? "Infect all Survivors or stall them until time runs out."
                        : local.IsDCA
                            ? "Use cameras, minimap, and auto-doors to guide Survivors. Win with Survivors."
                            : "Restore facility power, find the formula, synthesize the Vaccine, and evacuate before time runs out.";
                    ShowBanner($"YOU ARE {roleName}", roleGoal, RoleColor(local));
                    break;

                case MatchState.Playing:
                    MatchPhaseDefinition phase = _flow.CurrentPhase;
                    if (phase == null) return;
                    string body = string.IsNullOrEmpty(phase.storyLine)
                        ? _flow.GetObjectiveFor(isInfected)
                        : $"{phase.storyLine}\n<size=80%>{_flow.GetObjectiveFor(isInfected)}</size>";
                    ShowBanner($"PHASE {_flow.PhaseIndex + 1} · {phase.title}", body, RoleColor(local));
                    break;

                case MatchState.Extraction:
                    ShowBanner("VACCINE IS READY!", _flow.GetObjectiveFor(isInfected), RoleColor(local));
                    break;
            }
        }

        private void HandleMatchEnded(MatchResult result, MatchEndReason reason)
        {
            _bannerUntil = 0f;
            _bannerGroup.alpha = 0f;
        }

        private void ShowBanner(string title, string body, Color color)
        {
            _bannerTitle.text = title;
            _bannerTitle.color = color;
            _bannerBody.text = body;
            _bannerGroup.alpha = 1f;
            _bannerUntil = Time.time + bannerSeconds;
        }

        private void UpdateBannerFade()
        {
            float remaining = _bannerUntil - Time.time;
            _bannerGroup.alpha = remaining <= 0f ? 0f : Mathf.Clamp01(remaining / 0.8f);
        }

        // ── Build UI ──────────────────────────────────────────────────────

        private void BuildUI()
        {
            var canvasGo = new GameObject("MatchObjectiveHUD_Canvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Panel trên cùng giữa màn hình
            _panelRoot = CreateRect("ObjectivePanel", canvasGo.transform, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(720f, 118f));
            var bg = _panelRoot.AddComponent<Image>();
            bg.color = panelColor;
            bg.raycastTarget = false;

            _timerText = CreateText("Timer", _panelRoot.transform, new Vector2(0f, -8f), new Vector2(700f, 44f), 38f, FontStyles.Bold);
            _phaseText = CreateText("Phase", _panelRoot.transform, new Vector2(0f, -52f), new Vector2(700f, 26f), 20f, FontStyles.Bold);
            _objectiveText = CreateText("Objective", _panelRoot.transform, new Vector2(0f, -78f), new Vector2(700f, 30f), 20f, FontStyles.Normal);

            _extractionRoot = CreateRect("ExtractionBar", _panelRoot.transform, new Vector2(0.5f, 0f), new Vector2(0f, -14f), new Vector2(560f, 10f));
            var barBg = _extractionRoot.AddComponent<Image>();
            barBg.color = new Color(1f, 1f, 1f, 0.15f);
            barBg.raycastTarget = false;
            var fillGo = CreateRect("Fill", _extractionRoot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 10f));
            _extractionFill = fillGo.AddComponent<Image>();
            _extractionFill.type = Image.Type.Filled;
            _extractionFill.fillMethod = Image.FillMethod.Horizontal;
            _extractionFill.fillAmount = 0f;
            _extractionFill.raycastTarget = false;
            _extractionRoot.SetActive(false);

            // Banner giữa màn hình
            var banner = CreateRect("PhaseBanner", canvasGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(1100f, 170f));
            _bannerGroup = banner.AddComponent<CanvasGroup>();
            _bannerGroup.alpha = 0f;
            _bannerGroup.blocksRaycasts = false;
            _bannerGroup.interactable = false;
            var bannerBg = banner.AddComponent<Image>();
            bannerBg.color = panelColor;
            bannerBg.raycastTarget = false;
            _bannerTitle = CreateText("Title", banner.transform, new Vector2(0f, -18f), new Vector2(1060f, 56f), 46f, FontStyles.Bold);
            _bannerBody = CreateText("Body", banner.transform, new Vector2(0f, -80f), new Vector2(1000f, 80f), 24f, FontStyles.Normal);
        }

        private static GameObject CreateRect(string name, Transform parent, Vector2 anchor, Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, anchor.y);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return go;
        }

        private TextMeshProUGUI CreateText(string name, Transform parent, Vector2 anchoredPos, Vector2 size, float fontSize, FontStyles style)
        {
            var go = CreateRect(name, parent, new Vector2(0.5f, 1f), anchoredPos, size);
            var text = go.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.richText = true;
            text.raycastTarget = false;
            text.color = Color.white;
            return text;
        }
    }
}
