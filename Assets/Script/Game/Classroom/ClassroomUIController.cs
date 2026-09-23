using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Outbreak.Game.Classroom;

namespace Outbreak.Game.UI
{
    /// <summary>
    /// Điều khiển UI Thông Báo Nhiệm Vụ / Đếm Ngược Minigame.
    /// - Anchor Presets: Top - Center (Min: x=0.5, y=1; Max: x=0.5, y=1; Pivot: x=0.5, y=1).
    /// - Anchored Position: PosX = 0, PosY = -60.
    /// - Banner kính mờ bo góc nhỏ gọn: Chiều cao 40px, padding hai bên 20px.
    /// - Nền kính xám đen #06131D (Alpha = 0.8), viền neon vàng cam #FFB703 (Alpha = 0.4).
    /// - Text căn giữa, màu vàng cam neon, font UTF-8 sắc nét: "⚠ LỚP HỌC MỚI: HÃY TÌM BÀN! ({0}s)".
    /// </summary>
    public class ClassroomUIController : MonoBehaviour
    {
        public static ClassroomUIController Instance { get; private set; }

        [SerializeField] private GameObject uiPanel;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private TextMeshProUGUI timerText;

        private static Sprite cachedBannerBg;
        private bool _warnedNull = false;
        private ClassroomEventManager.ClassroomState _lastState = ClassroomEventManager.ClassroomState.WaitingForMatchStart;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoEnsureInScene()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (sceneName.Contains("Lobby") || sceneName.Contains("Login")) return;

            if (FindFirstObjectByType<ClassroomUIController>() == null)
            {
                GameObject go = new GameObject("[Auto]_ClassroomUIController");
                ClassroomUIController ctrl = go.AddComponent<ClassroomUIController>();
                ctrl.EnsureUIStructure();
            }
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }

            EnsureUIStructure();

            if (uiPanel != null)
                uiPanel.SetActive(false);
        }

        private void Start()
        {
            if (uiPanel != null)
                uiPanel.SetActive(false);
        }

        /// <summary>
        /// Khởi tạo hoặc căn chỉnh lại Banner thông báo nhiệm vụ Top-Center (PosX = 0, PosY = -60).
        /// </summary>
        public void EnsureUIStructure()
        {
            Canvas parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas == null)
            {
                parentCanvas = FindFirstObjectByType<Canvas>();
            }

            if (parentCanvas == null)
            {
                GameObject canvasGO = new GameObject("ClassroomUI_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                parentCanvas = canvasGO.GetComponent<Canvas>();
                parentCanvas.renderMode = RenderMode.ScreenSpaceOverlay;

                var scaler = canvasGO.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
            }

            // 1. Root Banner: Banner_MissionCountdown
            if (uiPanel == null)
            {
                Transform existing = parentCanvas.transform.Find("Banner_MissionCountdown");
                if (existing == null) existing = parentCanvas.transform.Find("Badge_ClassroomTimer");
                if (existing == null) existing = parentCanvas.transform.Find("Panel_MinigameLockout");

                if (existing != null)
                {
                    uiPanel = existing.gameObject;
                }
                else
                {
                    GameObject panelObj = new GameObject("Banner_MissionCountdown", typeof(RectTransform));
                    panelObj.transform.SetParent(parentCanvas.transform, false);
                    uiPanel = panelObj;
                }
            }

            uiPanel.name = "Banner_MissionCountdown";
            RectTransform panelRect = uiPanel.GetComponent<RectTransform>();
            // Anchor Presets: Top - Center (Min: x=0.5, y=1; Max: x=0.5, y=1; Pivot: x=0.5, y=1)
            panelRect.anchorMin = new Vector2(0.5f, 1f);
            panelRect.anchorMax = new Vector2(0.5f, 1f);
            panelRect.pivot = new Vector2(0.5f, 1f);
            // Anchored Position: PosX = 0, PosY = -60
            panelRect.anchoredPosition = new Vector2(0f, -60f);
            panelRect.sizeDelta = new Vector2(300f, 40f); // Chiều cao 40px

            CanvasGroup cg = uiPanel.GetComponent<CanvasGroup>();
            if (cg == null) cg = uiPanel.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            Image bgImage = uiPanel.GetComponent<Image>();
            if (bgImage == null) bgImage = uiPanel.AddComponent<Image>();
            if (cachedBannerBg == null)
            {
                // Bo góc 10px, nền kính xám đen #06131D (Alpha = 0.8), viền neon vàng cam #FFB703 (Alpha = 0.4, 1.5px)
                cachedBannerBg = CreateRoundedSprite(48, 10,
                    new Color(0.024f, 0.075f, 0.114f, 0.8f),
                    new Color(1f, 0.718f, 0.012f, 0.4f),
                    1.5f);
            }
            bgImage.sprite = cachedBannerBg;
            bgImage.type = Image.Type.Sliced;
            bgImage.raycastTarget = false;

            // Horizontal Layout Group + Content Size Fitter: Padding hai bên 20px
            HorizontalLayoutGroup hlg = uiPanel.GetComponent<HorizontalLayoutGroup>();
            if (hlg == null) hlg = uiPanel.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(20, 20, 6, 6);
            hlg.spacing = 0f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            ContentSizeFitter csf = uiPanel.GetComponent<ContentSizeFitter>();
            if (csf == null) csf = uiPanel.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            TMP_FontAsset bestFont = GetBestVietnameseFont();

            // 2. Dòng thông báo chính (statusText)
            if (statusText == null)
            {
                Transform txtT = panelRect.Find("Txt_Status");
                if (txtT != null)
                {
                    statusText = txtT.GetComponent<TextMeshProUGUI>();
                }
                else
                {
                    GameObject statusObj = new GameObject("Txt_Status", typeof(RectTransform), typeof(TextMeshProUGUI));
                    statusObj.transform.SetParent(panelRect, false);
                    statusText = statusObj.GetComponent<TextMeshProUGUI>();
                }
            }

            statusText.transform.SetAsFirstSibling();
            if (bestFont != null) statusText.font = bestFont;
            statusText.fontSize = 15f;
            statusText.fontStyle = FontStyles.Bold;
            statusText.alignment = TextAlignmentOptions.Center;
            statusText.color = new Color(1f, 0.718f, 0.012f, 1f); // #FFB703 Vàng cam neon
            statusText.characterSpacing = 1.1f;
            statusText.textWrappingMode = TextWrappingModes.NoWrap;
            statusText.raycastTarget = false;
            statusText.text = "⚠ LỚP HỌC MỚI: HÃY TÌM BÀN! (30s)";

            // 3. Tắt timerText con riêng lẻ (gom chung vào statusText cho gọn)
            if (timerText == null)
            {
                Transform timerT = panelRect.Find("Txt_Timer");
                if (timerT != null)
                {
                    timerText = timerT.GetComponent<TextMeshProUGUI>();
                }
            }
            if (timerText != null)
            {
                timerText.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (ClassroomEventManager.Instance != null && ClassroomEventManager.Instance.Object != null && ClassroomEventManager.Instance.Object.IsValid)
            {
                var state = ClassroomEventManager.Instance.CurrentState;

                if (state != _lastState)
                {
                    Debug.Log($"[ClassroomUI] State changed to: {state}");
                    _lastState = state;
                }

                if (state == ClassroomEventManager.ClassroomState.Active)
                {
                    if (uiPanel != null && !uiPanel.activeSelf)
                        uiPanel.SetActive(true);

                    float time = ClassroomEventManager.Instance.StateTimer.IsRunning ? (ClassroomEventManager.Instance.StateTimer.RemainingTime(ClassroomEventManager.Instance.Runner) ?? 0f) : 0f;
                    int remaining = Mathf.CeilToInt(time);

                    if (statusText != null)
                    {
                        if (ClassroomEventManager.Instance.IsLockedIn)
                        {
                            statusText.text = $"🔒 VỊ TRÍ ĐÃ BỊ KHÓA! ({remaining}s)";
                            statusText.color = new Color(1f, 0.35f, 0.1f, 1f); // Cam đỏ cảnh báo
                        }
                        else
                        {
                            statusText.text = $"⚠ LỚP HỌC MỚI: HÃY TÌM BÀN! ({remaining}s)";
                            statusText.color = new Color(1f, 0.718f, 0.012f, 1f); // #FFB703 Vàng cam neon
                        }
                    }

                    if (timerText != null)
                    {
                        timerText.text = $"{remaining}s";
                    }

                    if (uiPanel != null)
                    {
                        LayoutRebuilder.ForceRebuildLayoutImmediate(uiPanel.GetComponent<RectTransform>());
                    }
                }
                else
                {
                    if (uiPanel != null && uiPanel.activeSelf)
                        uiPanel.SetActive(false);
                }
            }
            else
            {
                if (uiPanel != null && uiPanel.activeSelf)
                    uiPanel.SetActive(false);

                if (!_warnedNull)
                {
                    _warnedNull = true;
                }
            }
        }

        private static TMP_FontAsset GetBestVietnameseFont()
        {
            var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            if (fonts != null)
            {
                foreach (var f in fonts)
                {
                    if (f != null && (f.name.Contains("Nunito") || f.name.Contains("SVN-Avo")))
                        return f;
                }
            }
            return TMPro.TMP_Settings.defaultFontAsset;
        }

        private static Sprite CreateRoundedSprite(int size, int radius, Color fill, Color border, float borderWidth = 1.5f)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            float r = radius;
            float minC = r;
            float maxC = size - r - 1f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x, minC, maxC);
                    float cy = Mathf.Clamp(y, minC, maxC);
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));

                    Color c = Color.clear;
                    if (d <= r)
                    {
                        if (borderWidth > 0f && d >= (r - borderWidth))
                        {
                            float t = Mathf.Clamp01((r - d) / 1.0f);
                            c = Color.Lerp(border, fill, t);
                        }
                        else
                        {
                            c = fill;
                        }

                        if (d > r - 1.0f)
                        {
                            float aa = Mathf.Clamp01(r - d);
                            c.a *= aa;
                        }
                    }
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
        }
    }
}
