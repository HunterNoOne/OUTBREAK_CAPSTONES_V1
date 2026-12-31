using System;
using System.Text.RegularExpressions;
using OUTBREAK.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Outbreak.Interaction
{
    public class InteractionUI : MonoBehaviour
    {
        private static readonly Color CyanNeon = new Color32(0xE0, 0xA8, 0x2E, 0xFF); // UI_Kit Primary Amber #E0A82E
        private static readonly Regex PlainPercentRegex = new Regex(@"\((\d+%)\)", RegexOptions.Compiled);
        private static readonly Regex ColoredPercentRegex = new Regex(@"\((?:<color=[^>]+>)?\d+%(?:</color>)?\)", RegexOptions.Compiled);

        private static readonly string[] LegacyContainerNames =
        {
            "ProgressBar_Machine", "ProgressBar", "Container_Content", "Content_Area"
        };

        private static InteractionUI _instance;
        public static InteractionUI Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<InteractionUI>() ?? CreateDefaultInteractionHUD();
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("UI References")]
        [SerializeField] private GameObject rootContainer;
        [SerializeField] private TextMeshProUGUI promptText;
        [SerializeField] private Image progressFillImage;
        [SerializeField] private GameObject progressContainer;

        [Header("Crosshair References")]
        [SerializeField] private Image crosshairImage;
        [SerializeField] private Color normalCrosshairColor = new Color(1f, 1f, 1f, 0.9f);
        [SerializeField] private Color interactableCrosshairColor = new Color(1f, 0.15f, 0.15f, 1f);
        [SerializeField] private float crosshairNormalSize = 7f;
        [SerializeField] private float crosshairHighlightScale = 1.35f;

        private GameObject radialRoot;
        private GameObject ringBackgroundObj;
        private RectTransform _rootRect;
        private RectTransform radialRect;
        private LayoutElement radialLayoutElement;
        private RectTransform keycapRect;
        private TextMeshProUGUI keyLabel;

        // Dirty-state caches to prevent per-frame Canvas/Layout rebuilds and TMP mesh regeneration
        private bool _isPromptVisible;
        private string _lastRawPromptText;
        private bool _lastShowProgress;
        private bool _lastCanPress = true;
        private string _lastKey = "E";
        private bool _hasCrosshairState;
        private bool _lastCrosshairInteractable;
        private bool _lastCrosshairHidden;
        private bool _filledImageConfigured;
        private int _lastProgressPct = -1;
        private static bool _lobbySceneCacheInitialized;
        private static bool _cachedIsLobbyScene;

        private static Sprite _cachedCircleSprite;
        private static Sprite _cachedHollowRingSprite;
        private static Sprite _cachedKeycapBg;
        private static Sprite _cachedPromptCardBg;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            EnsureUIStructure();
            EnsureCrosshairConfigured();
            Hide();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        public static Sprite GetOrCreateCircleSprite(int size = 32)
        {
            if (_cachedCircleSprite != null) return _cachedCircleSprite;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float center = (size - 1) * 0.5f;
            float radius = size * 0.44f;
            const float feather = 1.2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((radius - dist) / feather + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            _cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _cachedCircleSprite;
        }

        public static Sprite GetOrCreateHollowRingSprite(int size = 128, float outerRadius = 62f, float innerRadius = 44f, float feather = 1.5f)
        {
            if (_cachedHollowRingSprite != null) return _cachedHollowRingSprite;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    float alphaOut = Mathf.Clamp01((outerRadius - dist) / feather + 0.5f);
                    float alphaIn = Mathf.Clamp01((dist - innerRadius) / feather + 0.5f);
                    float alpha = Mathf.Min(alphaOut, alphaIn);

                    pixels[y * size + x] = alpha > 0.002f ? new Color(1f, 1f, 1f, alpha) : Color.clear;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            _cachedHollowRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _cachedHollowRingSprite;
        }

        public void EnsureUIStructure()
        {
            Canvas parentCanvas = GetComponentInParent<Canvas>() ?? FindFirstObjectByType<Canvas>();
            if (parentCanvas == null)
            {
                GameObject canvasGO = new GameObject("Interaction_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                parentCanvas = canvasGO.GetComponent<Canvas>();
                parentCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }

            UICanvasStandardizer.StandardizeCanvas(parentCanvas);

            if (rootContainer == null)
            {
                Transform existing = parentCanvas.transform.Find("Panel_InteractionPrompt")
                                     ?? parentCanvas.transform.Find("Panel_InteractionHUD")
                                     ?? parentCanvas.transform.Find("Panel_RepairCheckpointHUD")
                                     ?? parentCanvas.transform.Find("InteractionHUD");

                if (existing != null)
                {
                    rootContainer = existing.gameObject;
                }
                else
                {
                    GameObject hudObj = new GameObject("Panel_InteractionPrompt", typeof(RectTransform));
                    hudObj.transform.SetParent(parentCanvas.transform, false);
                    rootContainer = hudObj;
                }
            }

            rootContainer.name = "Panel_InteractionPrompt";
            _rootRect = rootContainer.GetComponent<RectTransform>();
            RectTransform rootRect = _rootRect;
            CenterRect(rootRect, rootRect.sizeDelta, new Vector2(0f, -120f));

            CanvasGroup rootCg = GetOrAddComponent<CanvasGroup>(rootContainer);
            rootCg.blocksRaycasts = false;
            rootCg.interactable = false;

            Image rootImg = rootContainer.GetComponent<Image>();
            if (rootImg != null)
            {
                rootImg.color = Color.clear;
                rootImg.raycastTarget = false;
            }

            CleanupLegacyHorizontalBars(rootRect);

            HorizontalLayoutGroup oldHlg = rootContainer.GetComponent<HorizontalLayoutGroup>();
            if (oldHlg != null)
            {
                if (Application.isPlaying) Destroy(oldHlg);
                else DestroyImmediate(oldHlg);
            }

            VerticalLayoutGroup rootVlg = GetOrAddComponent<VerticalLayoutGroup>(rootContainer);
            rootVlg.spacing = 10f;
            rootVlg.padding = new RectOffset(0, 0, 0, 0);
            rootVlg.childAlignment = TextAnchor.MiddleCenter;
            rootVlg.childControlWidth = false;
            rootVlg.childControlHeight = false;
            rootVlg.childForceExpandWidth = false;
            rootVlg.childForceExpandHeight = false;

            ContentSizeFitter rootCsf = GetOrAddComponent<ContentSizeFitter>(rootContainer);
            rootCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            rootCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset bestFont = GetBestVietnameseFont();
            Sprite ringSprite = GetOrCreateHollowRingSprite(128, 62f, 44f, 1.5f);

            BuildRadialSection(rootRect, ringSprite, bestFont);
            BuildPromptSection(rootRect, bestFont);

            DisableLegacyDamageCircles(parentCanvas);

            if (rootContainer != null) rootContainer.SetActive(false);
        }

        public void EnsureCrosshairConfigured()
        {
            if (ShouldHideCrosshair())
            {
                if (crosshairImage != null && crosshairImage.gameObject != null)
                    crosshairImage.gameObject.SetActive(false);
                return;
            }

            if (crosshairImage != null) return;

            Canvas parentCanvas = GetComponentInParent<Canvas>() ?? FindFirstObjectByType<Canvas>();
            Transform existingDot = (parentCanvas != null ? parentCanvas.transform.Find("CrosshairDot") : null)
                                    ?? transform.Find("CrosshairDot");

            if (existingDot != null)
            {
                crosshairImage = existingDot.GetComponent<Image>();
                if (crosshairImage != null) return;
            }

            GameObject crosshairGO = new GameObject("CrosshairDot", typeof(RectTransform), typeof(Image));
            crosshairGO.transform.SetParent(parentCanvas != null ? parentCanvas.transform : transform, false);

            CenterRect(crosshairGO.GetComponent<RectTransform>(), new Vector2(crosshairNormalSize, crosshairNormalSize), Vector2.zero);

            crosshairImage = crosshairGO.GetComponent<Image>();
            crosshairImage.sprite = GetOrCreateCircleSprite(32);
            crosshairImage.color = normalCrosshairColor;
            crosshairImage.raycastTarget = false;
        }

        public void SetCrosshairVisible(bool visible)
        {
            if (crosshairImage != null && crosshairImage.gameObject != null)
                crosshairImage.gameObject.SetActive(visible);
        }

        public void SetCrosshairState(bool isInteractable)
        {
            bool hidden = ShouldHideCrosshair();
            if (hidden)
            {
                if (!_hasCrosshairState || !_lastCrosshairHidden)
                {
                    _hasCrosshairState = true;
                    _lastCrosshairHidden = true;
                    if (crosshairImage != null && crosshairImage.gameObject != null && crosshairImage.gameObject.activeSelf)
                        crosshairImage.gameObject.SetActive(false);
                }
                return;
            }

            if (_hasCrosshairState && !_lastCrosshairHidden && _lastCrosshairInteractable == isInteractable && crosshairImage != null)
                return;

            EnsureCrosshairConfigured();

            if (crosshairImage != null)
            {
                _hasCrosshairState = true;
                _lastCrosshairHidden = false;
                _lastCrosshairInteractable = isInteractable;
                crosshairImage.color = isInteractable ? interactableCrosshairColor : normalCrosshairColor;
                float scale = isInteractable ? crosshairHighlightScale : 1f;
                crosshairImage.transform.localScale = new Vector3(scale, scale, 1f);
            }
        }

        public void ShowPrompt(string text, bool showProgress = false, float initialProgress = 0f, bool canPress = true, string key = "E")
        {
            SetCrosshairState(true);

            bool stateChanged = !_isPromptVisible
                || _lastShowProgress != showProgress
                || _lastCanPress != canPress
                || !string.Equals(_lastKey, key, StringComparison.Ordinal)
                || !string.Equals(_lastRawPromptText, text, StringComparison.Ordinal);

            if (!stateChanged)
            {
                if (showProgress && progressFillImage != null)
                {
                    float clamped = Mathf.Clamp01(initialProgress);
                    if (!Mathf.Approximately(progressFillImage.fillAmount, clamped))
                        progressFillImage.fillAmount = clamped;
                }
                return;
            }

            _isPromptVisible = true;
            _lastRawPromptText = text;
            _lastShowProgress = showProgress;
            _lastCanPress = canPress;
            _lastKey = key;
            _lastProgressPct = -1;

            SetKeyState(canPress, key);

            if (rootContainer != null)
            {
                if (!rootContainer.activeSelf) rootContainer.SetActive(true);
                if (_rootRect == null) _rootRect = rootContainer.GetComponent<RectTransform>();
                if (_rootRect != null) _rootRect.anchoredPosition = new Vector2(0f, -120f);
            }

            if (promptText != null) promptText.text = FormatInteractionText(text);
            if (radialRoot != null && !radialRoot.activeSelf) radialRoot.SetActive(true);
            if (ringBackgroundObj != null && ringBackgroundObj.activeSelf != showProgress) ringBackgroundObj.SetActive(showProgress);

            if (progressFillImage != null)
            {
                if (progressFillImage.gameObject.activeSelf != showProgress)
                    progressFillImage.gameObject.SetActive(showProgress);
                EnsureFilledImageConfigured();
                progressFillImage.fillAmount = Mathf.Clamp01(initialProgress);
            }

            if (radialRect != null && keycapRect != null)
            {
                float ringSize = showProgress ? 54f : 36f;
                float keySize = showProgress ? 28f : 36f;
                radialRect.sizeDelta = new Vector2(ringSize, ringSize);
                keycapRect.sizeDelta = new Vector2(keySize, keySize);
                if (radialLayoutElement != null) SetLayoutSize(radialLayoutElement, ringSize);
            }

            if (rootContainer != null)
            {
                Canvas.ForceUpdateCanvases();
                if (_rootRect == null) _rootRect = rootContainer.GetComponent<RectTransform>();
                if (_rootRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(_rootRect);
            }
        }

        public void UpdateProgress(float progress)
        {
            if (ringBackgroundObj != null && !ringBackgroundObj.activeSelf)
                ringBackgroundObj.SetActive(true);

            float clamped = Mathf.Clamp01(progress);
            if (progressFillImage != null)
            {
                if (!progressFillImage.gameObject.activeSelf)
                {
                    progressFillImage.gameObject.SetActive(true);
                    if (radialRect != null) radialRect.sizeDelta = new Vector2(54f, 54f);
                    if (keycapRect != null) keycapRect.sizeDelta = new Vector2(28f, 28f);
                }
                EnsureFilledImageConfigured();
                if (!Mathf.Approximately(progressFillImage.fillAmount, clamped))
                    progressFillImage.fillAmount = clamped;
            }

            if (promptText != null && !string.IsNullOrEmpty(promptText.text))
            {
                int pct = Mathf.RoundToInt(clamped * 100f);
                if (pct != _lastProgressPct)
                {
                    _lastProgressPct = pct;
                    if (ColoredPercentRegex.IsMatch(promptText.text))
                        promptText.text = ColoredPercentRegex.Replace(promptText.text, $"(<color=#E0A82E>{pct}%</color>)");
                }
            }
        }

        public void Hide()
        {
            _isPromptVisible = false;
            _lastRawPromptText = null;
            _lastProgressPct = -1;

            SetKeyState(true);
            if (rootContainer != null && rootContainer.activeSelf) rootContainer.SetActive(false);
            if (ringBackgroundObj != null && ringBackgroundObj.activeSelf) ringBackgroundObj.SetActive(false);

            if (progressFillImage != null)
            {
                if (progressFillImage.gameObject.activeSelf) progressFillImage.gameObject.SetActive(false);
                progressFillImage.fillAmount = 0f;
            }

            if (IsInLobbyScene()
                && crosshairImage != null && crosshairImage.gameObject != null && crosshairImage.gameObject.activeSelf)
            {
                crosshairImage.gameObject.SetActive(false);
            }
        }

        private void BuildRadialSection(RectTransform rootRect, Sprite ringSprite, TMP_FontAsset bestFont)
        {
            Transform radialT = rootRect.Find("Radial_HoldProgress");
            if (radialT == null)
            {
                GameObject rObj = new GameObject("Radial_HoldProgress", typeof(RectTransform));
                rObj.transform.SetParent(rootRect, false);
                radialT = rObj.transform;
            }
            radialT.SetAsFirstSibling();
            radialRoot = radialT.gameObject;
            radialRect = radialT.GetComponent<RectTransform>();
            CenterRect(radialRect, new Vector2(60f, 60f), Vector2.zero);

            radialLayoutElement = GetOrAddComponent<LayoutElement>(radialT.gameObject);
            SetLayoutSize(radialLayoutElement, 60f);

            Transform bgT = radialT.Find("Ring_Background");
            if (bgT == null)
            {
                GameObject bgObj = new GameObject("Ring_Background", typeof(RectTransform), typeof(Image));
                bgObj.transform.SetParent(radialT, false);
                bgT = bgObj.transform;
            }
            ringBackgroundObj = bgT.gameObject;
            CenterRect(bgT.GetComponent<RectTransform>(), new Vector2(60f, 60f), Vector2.zero);

            Image bgImg = bgT.GetComponent<Image>();
            bgImg.sprite = ringSprite;
            bgImg.color = new Color(0.031f, 0.086f, 0.133f, 0.6f);
            bgImg.type = Image.Type.Simple;
            bgImg.raycastTarget = false;

            Transform fillT = radialT.Find("Ring_Fill");
            if (fillT == null)
            {
                GameObject fillObj = new GameObject("Ring_Fill", typeof(RectTransform), typeof(Image));
                fillObj.transform.SetParent(radialT, false);
                fillT = fillObj.transform;
            }
            CenterRect(fillT.GetComponent<RectTransform>(), new Vector2(60f, 60f), Vector2.zero);

            progressFillImage = fillT.GetComponent<Image>();
            progressFillImage.sprite = ringSprite;
            progressFillImage.type = Image.Type.Filled;
            progressFillImage.fillMethod = Image.FillMethod.Radial360;
            progressFillImage.fillOrigin = (int)Image.Origin360.Top;
            progressFillImage.fillClockwise = true;
            progressFillImage.color = CyanNeon;
            progressFillImage.fillAmount = 0f;
            progressFillImage.raycastTarget = false;

            progressContainer = radialRoot;

            Transform keycapT = radialT.Find("Keycap_Center") ?? rootRect.Find("Keycap_E");
            if (keycapT == null)
            {
                GameObject kObj = new GameObject("Keycap_Center", typeof(RectTransform), typeof(Image));
                kObj.transform.SetParent(radialT, false);
                keycapT = kObj.transform;

                GameObject kTextObj = new GameObject("Txt_Key", typeof(RectTransform), typeof(TextMeshProUGUI));
                kTextObj.transform.SetParent(keycapT, false);
            }
            if (keycapT.parent != radialT) keycapT.SetParent(radialT, false);
            keycapT.name = "Keycap_Center";
            keycapT.SetAsLastSibling();
            keycapRect = keycapT.GetComponent<RectTransform>();
            CenterRect(keycapRect, new Vector2(34f, 34f), Vector2.zero);

            Image keycapImg = keycapT.GetComponent<Image>();
            if (_cachedKeycapBg == null)
            {
                var theme = OutbreakUITheme.Load();
                _cachedKeycapBg = theme != null && theme.slotSelected != null
                    ? theme.slotSelected
                    : CreateRoundedSprite(32, 6,
                        new Color32(0x22, 0x26, 0x2A, 0xF2),
                        CyanNeon,
                        1.2f);
            }
            keycapImg.sprite = _cachedKeycapBg;
            keycapImg.type = Image.Type.Sliced;
            keycapImg.color = Color.white;
            keycapImg.raycastTarget = false;

            Transform kTxtT = keycapT.Find("Txt_Key");
            if (kTxtT != null)
            {
                TextMeshProUGUI kTmp = kTxtT.GetComponent<TextMeshProUGUI>();
                if (kTmp != null)
                {
                    RectTransform kTxtRect = kTxtT.GetComponent<RectTransform>();
                    kTxtRect.anchorMin = Vector2.zero;
                    kTxtRect.anchorMax = Vector2.one;
                    kTxtRect.offsetMin = Vector2.zero;
                    kTxtRect.offsetMax = Vector2.zero;

                    if (bestFont != null) kTmp.font = bestFont;
                    keyLabel = kTmp;
                    kTmp.text = "E";
                    kTmp.fontSize = 22f;
                    kTmp.fontStyle = FontStyles.Bold;
                    kTmp.alignment = TextAlignmentOptions.Center;
                    kTmp.color = Color.white;
                    kTmp.raycastTarget = false;
                }
            }
        }

        private void BuildPromptSection(RectTransform rootRect, TMP_FontAsset bestFont)
        {
            Transform promptPanelT = rootRect.Find("Panel_PromptText");
            if (promptPanelT == null)
            {
                GameObject pPanelObj = new GameObject("Panel_PromptText", typeof(RectTransform), typeof(Image));
                pPanelObj.transform.SetParent(rootRect, false);
                promptPanelT = pPanelObj.transform;
            }
            promptPanelT.SetSiblingIndex(1);

            RectTransform promptPanelRect = promptPanelT.GetComponent<RectTransform>();
            CenterRect(promptPanelRect, new Vector2(promptPanelRect.sizeDelta.x, 36f));

            LayoutElement pPanelLe = GetOrAddComponent<LayoutElement>(promptPanelT.gameObject);
            pPanelLe.minHeight = 36f;
            pPanelLe.preferredHeight = 36f;
            pPanelLe.flexibleWidth = 0f;

            Image promptPanelImg = promptPanelT.GetComponent<Image>();
            if (_cachedPromptCardBg == null)
            {
                var theme = OutbreakUITheme.Load();
                _cachedPromptCardBg = theme != null && theme.screen != null
                    ? theme.screen
                    : CreateRoundedSprite(32, 8,
                        new Color32(0x22, 0x26, 0x2A, 0xE6),
                        new Color32(0xE0, 0xA8, 0x2E, 0x80),
                        1f);
            }
            promptPanelImg.sprite = _cachedPromptCardBg;
            promptPanelImg.type = Image.Type.Sliced;
            promptPanelImg.color = Color.white;
            promptPanelImg.raycastTarget = false;

            HorizontalLayoutGroup pPanelHlg = GetOrAddComponent<HorizontalLayoutGroup>(promptPanelT.gameObject);
            pPanelHlg.padding = new RectOffset(16, 16, 6, 6);
            pPanelHlg.childAlignment = TextAnchor.MiddleCenter;
            pPanelHlg.childControlWidth = true;
            pPanelHlg.childControlHeight = true;
            pPanelHlg.childForceExpandWidth = false;
            pPanelHlg.childForceExpandHeight = false;

            ContentSizeFitter pPanelCsf = GetOrAddComponent<ContentSizeFitter>(promptPanelT.gameObject);
            pPanelCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            pPanelCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Transform txtT = promptPanelT.Find("Txt_Instruction") ?? rootRect.Find("Txt_Instruction") ?? rootRect.Find("PromptText");
            if (txtT == null)
            {
                GameObject tObj = new GameObject("Txt_Instruction", typeof(RectTransform), typeof(TextMeshProUGUI));
                tObj.transform.SetParent(promptPanelT, false);
                txtT = tObj.transform;
            }
            if (txtT.parent != promptPanelT) txtT.SetParent(promptPanelT, false);
            txtT.name = "Txt_Instruction";

            promptText = txtT.GetComponent<TextMeshProUGUI>();
            if (bestFont != null) promptText.font = bestFont;
            promptText.fontSize = 16f;
            promptText.enableAutoSizing = false;
            promptText.fontStyle = FontStyles.Bold;
            promptText.alignment = TextAlignmentOptions.Center;
            promptText.color = Color.white;
            promptText.richText = true;
            promptText.textWrappingMode = TextWrappingModes.NoWrap;
            promptText.raycastTarget = false;
        }

        private static void DisableLegacyDamageCircles(Canvas parentCanvas)
        {
            if (parentCanvas == null) return;

            Transform dmg = parentCanvas.transform.Find("DamagePanel");
            if (dmg != null) dmg.gameObject.SetActive(false);

            Transform statusCanvas = parentCanvas.transform.root.Find("PlayerStatusCanvas");
            if (statusCanvas != null)
            {
                Transform sDmg = statusCanvas.Find("DamagePanel");
                if (sDmg != null) sDmg.gameObject.SetActive(false);
            }

            var allHud = FindObjectsByType<PlayerStatusHUD>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var h in allHud)
            {
                if (h != null && h.damagePanel != null) h.damagePanel.SetActive(false);
            }
        }

        private static void CleanupLegacyHorizontalBars(RectTransform rootRect)
        {
            foreach (var name in LegacyContainerNames)
            {
                Transform t = rootRect.Find(name);
                if (t == null) continue;
                if (Application.isPlaying) Destroy(t.gameObject);
                else DestroyImmediate(t.gameObject);
            }
        }

        private static bool IsInLobbyScene()
        {
            if (!_lobbySceneCacheInitialized)
            {
                _lobbySceneCacheInitialized = true;
                _cachedIsLobbyScene = SceneManager.GetActiveScene().name.Contains("Lobby");
                SceneManager.sceneLoaded += (scene, mode) =>
                {
                    _cachedIsLobbyScene = scene.name.Contains("Lobby");
                };
            }
            return _cachedIsLobbyScene;
        }

        private static bool ShouldHideCrosshair()
        {
            return IsInLobbyScene() || GamePauseUI.IsGamePaused;
        }

        private void EnsureFilledImageConfigured()
        {
            if (progressFillImage == null || _filledImageConfigured) return;

            if (progressFillImage.sprite == null)
                progressFillImage.sprite = GetOrCreateHollowRingSprite(128, 62f, 44f, 1.5f);

            progressFillImage.type = Image.Type.Filled;
            progressFillImage.fillMethod = Image.FillMethod.Radial360;
            progressFillImage.fillOrigin = (int)Image.Origin360.Top;
            progressFillImage.fillClockwise = true;
            progressFillImage.color = CyanNeon;
            _filledImageConfigured = true;
        }

        private static string FormatInteractionText(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";

            if (text.Contains("Repair Stage", StringComparison.OrdinalIgnoreCase) || text.Contains("Sửa Giai Đoạn", StringComparison.OrdinalIgnoreCase))
            {
                int idx = text.IndexOf("Stage", StringComparison.OrdinalIgnoreCase);
                string keyword = "Stage";
                if (idx < 0)
                {
                    idx = text.IndexOf("Giai Đoạn", StringComparison.OrdinalIgnoreCase);
                    keyword = "Giai Đoạn";
                }
                if (idx >= 0)
                {
                    string suffix = text.Substring(idx + keyword.Length).Trim();
                    suffix = PlainPercentRegex.Replace(suffix, "(<color=#E0A82E>$1</color>)");
                    return $"REPAIRING: STAGE {suffix}";
                }
            }

            if (text.StartsWith("[E] ", StringComparison.OrdinalIgnoreCase))
                text = text.Substring(4).Trim();

            if (PlainPercentRegex.IsMatch(text))
                text = PlainPercentRegex.Replace(text, "(<color=#E0A82E>$1</color>)");

            // Strip emoji/symbols missing from the TMP font atlas.
            return text
                .Replace("⚠️", "[!]")
                .Replace("⚡", "[PWR]")
                .Replace("✓", "[OK]")
                .Replace("★", "*")
                .Replace("◆", ">")
                .Replace("✕", "X")
                .Replace("↺", "[R]")
                .Replace("➔", "->")
                .Replace("▶", ">")
                .Replace("👁️", "")
                .Replace("👁", "");
        }

        private void SetKeyState(bool canPress, string key = "E")
        {
            if (keyLabel == null && keycapRect != null)
                keyLabel = keycapRect.GetComponentInChildren<TextMeshProUGUI>(true);
            if (keyLabel == null) return;

            keyLabel.text = canPress ? key : "X";
            keyLabel.color = canPress ? Color.white : new Color(1f, 0.42f, 0.38f, 1f);
        }

        private static void CenterRect(RectTransform rt, Vector2 size, Vector2? anchoredPos = null)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            if (anchoredPos.HasValue) rt.anchoredPosition = anchoredPos.Value;
            rt.sizeDelta = size;
        }

        private static void SetLayoutSize(LayoutElement le, float size)
        {
            le.minWidth = size;
            le.minHeight = size;
            le.preferredWidth = size;
            le.preferredHeight = size;
            le.flexibleWidth = 0f;
            le.flexibleHeight = 0f;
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
            return TMP_Settings.defaultFontAsset;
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
                        c = (borderWidth > 0f && d >= (r - borderWidth))
                            ? Color.Lerp(border, fill, Mathf.Clamp01(r - d))
                            : fill;

                        if (d > r - 1.0f)
                            c.a *= Mathf.Clamp01(r - d);
                    }
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
        }

        private static InteractionUI CreateDefaultInteractionHUD()
        {
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasGO = new GameObject("Interaction_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = canvasGO.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }

            UICanvasStandardizer.StandardizeCanvas(canvas);

            GameObject root = new GameObject("Panel_InteractionPrompt", typeof(RectTransform), typeof(InteractionUI));
            root.transform.SetParent(canvas.transform, false);

            var ui = root.GetComponent<InteractionUI>();
            ui.EnsureUIStructure();
            ui.EnsureCrosshairConfigured();
            ui.Hide();

            return ui;
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            return comp != null ? comp : go.AddComponent<T>();
        }
    }
}
