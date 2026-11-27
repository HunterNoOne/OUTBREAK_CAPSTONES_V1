using System;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.Interaction
{
    /// <summary>
    /// HUD Hướng Dẫn Tương Tác Căn Giữa Dọc (Vertical Layout: Vòng Tròn Trên, Chữ Dưới).
    /// - Root Container: Panel_InteractionPrompt (Anchor Center, PosX = 0, PosY = -120 ngay dưới tâm ngắm).
    /// - Phần trên: Vòng tròn tiến độ [E] (Radial 360 Ring 54x54 px, phím E nằm chính giữa).
    /// - Phần dưới: Thẻ chứa Text hướng dẫn tự co giãn (ContentSizeFitter), căn giữa.
    /// - Khi không nhìn vào vật thể nào: Ẩn hoàn toàn (SetActive = false).
    /// - Khi giữ E (Sửa máy): Hiện cả vòng tròn Fill tiến độ lẫn dòng chữ "SỬA CHỮA: GIAI ĐOẠN 1/3 (x%)" bên dưới.
    /// - Khi bấm 1 lần (Nhặt đồ, Mở cửa): Ẩn vòng tròn viền Fill, chỉ hiện icon phím [E] và text căn giữa.
    /// </summary>
    public class InteractionUI : MonoBehaviour
    {
        private static InteractionUI _instance;
        public static InteractionUI Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<InteractionUI>();
                    if (_instance == null)
                    {
                        _instance = CreateDefaultInteractionHUD();
                    }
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

        // Radial Ring References
        private GameObject radialRoot;
        private GameObject ringBackgroundObj;
        private RectTransform radialRect;
        private LayoutElement radialLayoutElement;
        private RectTransform keycapRect;
        private TextMeshProUGUI keyLabel;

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
            if (_instance == this)
            {
                _instance = null;
            }
        }

        public static Sprite GetOrCreateCircleSprite(int size = 32)
        {
            if (_cachedCircleSprite != null) return _cachedCircleSprite;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            float center = (size - 1) * 0.5f;
            float radius = size * 0.44f;
            float feather = 1.2f;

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

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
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

                    if (alpha > 0.002f)
                    {
                        pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                    else
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            _cachedHollowRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _cachedHollowRingSprite;
        }

        /// <summary>
        /// Đồng bộ và chuyển đổi sang cấu trúc Radial Ring quanh phím [E] căn giữa dọc (Vòng tròn trên, chữ dưới).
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
                GameObject canvasGO = new GameObject("Interaction_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                parentCanvas = canvasGO.GetComponent<Canvas>();
                parentCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }

            OUTBREAK.UI.UICanvasStandardizer.StandardizeCanvas(parentCanvas);

            // 1. Root Container: Panel_InteractionPrompt
            if (rootContainer == null)
            {
                Transform existing = parentCanvas.transform.Find("Panel_InteractionPrompt");
                if (existing == null) existing = parentCanvas.transform.Find("Panel_InteractionHUD");
                if (existing == null) existing = parentCanvas.transform.Find("Panel_RepairCheckpointHUD");
                if (existing == null) existing = parentCanvas.transform.Find("InteractionHUD");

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
            RectTransform rootRect = rootContainer.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            // PosX = 0, PosY = -120 (căn giữa hoàn hảo, ngay dưới tâm ngắm)
            rootRect.anchoredPosition = new Vector2(0f, -120f);

            CanvasGroup rootCg = rootContainer.GetComponent<CanvasGroup>();
            if (rootCg == null) rootCg = rootContainer.AddComponent<CanvasGroup>();
            rootCg.blocksRaycasts = false;
            rootCg.interactable = false;

            Image rootImg = rootContainer.GetComponent<Image>();
            if (rootImg != null)
            {
                rootImg.color = Color.clear;
                rootImg.raycastTarget = false;
            }

            DọnDẹpThanhNgangCũ(rootRect);

            // Bố cục dọc (Vertical Layout Group): Vòng tròn TRÊN, chữ DƯỚI
            HorizontalLayoutGroup oldHlg = rootContainer.GetComponent<HorizontalLayoutGroup>();
            if (oldHlg != null)
            {
                if (Application.isPlaying) Destroy(oldHlg);
                else DestroyImmediate(oldHlg);
            }

            VerticalLayoutGroup rootVlg = rootContainer.GetComponent<VerticalLayoutGroup>();
            if (rootVlg == null) rootVlg = rootContainer.AddComponent<VerticalLayoutGroup>();
            rootVlg.spacing = 10f; // Khoảng cách 10px giữa vòng tròn trên và chữ dưới
            rootVlg.padding = new RectOffset(0, 0, 0, 0);
            rootVlg.childAlignment = TextAnchor.MiddleCenter;
            rootVlg.childControlWidth = false;
            rootVlg.childControlHeight = false;
            rootVlg.childForceExpandWidth = false;
            rootVlg.childForceExpandHeight = false;

            ContentSizeFitter rootCsf = rootContainer.GetComponent<ContentSizeFitter>();
            if (rootCsf == null) rootCsf = rootContainer.AddComponent<ContentSizeFitter>();
            rootCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            rootCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset bestFont = GetBestVietnameseFont();
            Sprite ringSprite = GetOrCreateHollowRingSprite(128, 62f, 44f, 1.5f);

            // 2. Phần Trên: Cụm Vòng Tròn Tiến Độ (Radial_HoldProgress): Kích thước chuẩn HD 60x60 px
            Transform radialT = rootRect.Find("Radial_HoldProgress");
            if (radialT == null)
            {
                GameObject rObj = new GameObject("Radial_HoldProgress", typeof(RectTransform));
                rObj.transform.SetParent(rootRect, false);
                radialT = rObj.transform;
            }
            radialT.SetAsFirstSibling(); // Vòng tròn luôn nằm trên
            radialRoot = radialT.gameObject;
            radialRect = radialT.GetComponent<RectTransform>();
            radialRect.anchorMin = new Vector2(0.5f, 0.5f);
            radialRect.anchorMax = new Vector2(0.5f, 0.5f);
            radialRect.pivot = new Vector2(0.5f, 0.5f);
            radialRect.anchoredPosition = Vector2.zero;
            radialRect.sizeDelta = new Vector2(60f, 60f);

            radialLayoutElement = radialT.GetComponent<LayoutElement>();
            if (radialLayoutElement == null) radialLayoutElement = radialT.gameObject.AddComponent<LayoutElement>();
            radialLayoutElement.minWidth = 60f;
            radialLayoutElement.minHeight = 60f;
            radialLayoutElement.preferredWidth = 60f;
            radialLayoutElement.preferredHeight = 60f;
            radialLayoutElement.flexibleWidth = 0f;
            radialLayoutElement.flexibleHeight = 0f;

            // Layer 1: Ring_Background (Image sprite hình tròn rỗng 60x60, màu xám đen mờ #081622 Alpha = 0.6)
            Transform bgT = radialT.Find("Ring_Background");
            if (bgT == null)
            {
                GameObject bgObj = new GameObject("Ring_Background", typeof(RectTransform), typeof(Image));
                bgObj.transform.SetParent(radialT, false);
                bgT = bgObj.transform;
            }
            ringBackgroundObj = bgT.gameObject;
            RectTransform bgRect = bgT.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0.5f, 0.5f);
            bgRect.anchorMax = new Vector2(0.5f, 0.5f);
            bgRect.pivot = new Vector2(0.5f, 0.5f);
            bgRect.anchoredPosition = Vector2.zero;
            bgRect.sizeDelta = new Vector2(60f, 60f);

            Image bgImg = bgT.GetComponent<Image>();
            bgImg.sprite = ringSprite;
            bgImg.color = new Color(0.031f, 0.086f, 0.133f, 0.6f); // #081622 Alpha = 0.6
            bgImg.type = Image.Type.Simple;
            bgImg.raycastTarget = false;

            // Layer 2: Ring_Fill (Vòng tròn rỗng 60x60, Radial 360, Cyan Neon #00F5FF)
            Transform fillT = radialT.Find("Ring_Fill");
            if (fillT == null)
            {
                GameObject fillObj = new GameObject("Ring_Fill", typeof(RectTransform), typeof(Image));
                fillObj.transform.SetParent(radialT, false);
                fillT = fillObj.transform;
            }
            RectTransform fillRect = fillT.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0.5f, 0.5f);
            fillRect.anchorMax = new Vector2(0.5f, 0.5f);
            fillRect.pivot = new Vector2(0.5f, 0.5f);
            fillRect.anchoredPosition = Vector2.zero;
            fillRect.sizeDelta = new Vector2(60f, 60f);

            progressFillImage = fillT.GetComponent<Image>();
            progressFillImage.sprite = ringSprite;
            progressFillImage.type = Image.Type.Filled;
            progressFillImage.fillMethod = Image.FillMethod.Radial360;
            progressFillImage.fillOrigin = (int)Image.Origin360.Top; // Bắt đầu quét từ đỉnh
            progressFillImage.fillClockwise = true;
            progressFillImage.color = new Color(0f, 0.96f, 1f, 1f); // Cyan Neon #00F5FF
            progressFillImage.fillAmount = 0f;
            progressFillImage.raycastTarget = false;

            progressContainer = radialRoot;

            // Layer 3: Keycap_Center (nằm chính giữa vòng tròn 60x60, size 34x34)
            Transform keycapT = radialT.Find("Keycap_Center");
            if (keycapT == null) keycapT = rootRect.Find("Keycap_E");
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
            keycapT.SetAsLastSibling(); // Nằm trên cùng
            keycapRect = keycapT.GetComponent<RectTransform>();
            keycapRect.anchorMin = new Vector2(0.5f, 0.5f);
            keycapRect.anchorMax = new Vector2(0.5f, 0.5f);
            keycapRect.pivot = new Vector2(0.5f, 0.5f);
            keycapRect.anchoredPosition = Vector2.zero;
            keycapRect.sizeDelta = new Vector2(34f, 34f);

            Image keycapImg = keycapT.GetComponent<Image>();
            if (_cachedKeycapBg == null)
            {
                _cachedKeycapBg = CreateRoundedSprite(32, 6,
                    new Color(0.043f, 0.165f, 0.220f, 0.95f),
                    new Color(0f, 0.96f, 1f, 1f),
                    1.2f);
            }
            keycapImg.sprite = _cachedKeycapBg;
            keycapImg.type = Image.Type.Sliced;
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
                    kTmp.fontSize = 22f; // Cỡ chữ 22 theo yêu cầu
                    kTmp.fontStyle = FontStyles.Bold;
                    kTmp.alignment = TextAlignmentOptions.Center;
                    kTmp.color = Color.white;
                    kTmp.raycastTarget = false;
                }
            }

            // 3. Phần Dưới: Thẻ Chứa Text Hướng Dẫn (Panel_PromptText): Nằm dưới vòng tròn, Chiều cao 36px
            Transform promptPanelT = rootRect.Find("Panel_PromptText");
            if (promptPanelT == null)
            {
                GameObject pPanelObj = new GameObject("Panel_PromptText", typeof(RectTransform), typeof(Image));
                pPanelObj.transform.SetParent(rootRect, false);
                promptPanelT = pPanelObj.transform;
            }
            promptPanelT.SetSiblingIndex(1); // Nằm dưới vòng tròn

            RectTransform promptPanelRect = promptPanelT.GetComponent<RectTransform>();
            promptPanelRect.anchorMin = new Vector2(0.5f, 0.5f);
            promptPanelRect.anchorMax = new Vector2(0.5f, 0.5f);
            promptPanelRect.pivot = new Vector2(0.5f, 0.5f);
            promptPanelRect.sizeDelta = new Vector2(promptPanelRect.sizeDelta.x, 36f);

            LayoutElement pPanelLe = promptPanelT.GetComponent<LayoutElement>();
            if (pPanelLe == null) pPanelLe = promptPanelT.gameObject.AddComponent<LayoutElement>();
            pPanelLe.minHeight = 36f;
            pPanelLe.preferredHeight = 36f;
            pPanelLe.flexibleWidth = 0f;

            Image promptPanelImg = promptPanelT.GetComponent<Image>();
            if (_cachedPromptCardBg == null)
            {
                // Bo góc 8px, nền kính mờ #081622 (Alpha = 0.85), viền Cyan Neon #00F5FF (Alpha = 0.45, 1px)
                _cachedPromptCardBg = CreateRoundedSprite(32, 8,
                    new Color(0.031f, 0.086f, 0.133f, 0.85f),
                    new Color(0f, 0.96f, 1f, 0.45f),
                    1f);
            }
            promptPanelImg.sprite = _cachedPromptCardBg;
            promptPanelImg.type = Image.Type.Sliced;
            promptPanelImg.raycastTarget = false;

            HorizontalLayoutGroup pPanelHlg = promptPanelT.GetComponent<HorizontalLayoutGroup>();
            if (pPanelHlg == null) pPanelHlg = promptPanelT.gameObject.AddComponent<HorizontalLayoutGroup>();
            pPanelHlg.padding = new RectOffset(16, 16, 6, 6);
            pPanelHlg.childAlignment = TextAnchor.MiddleCenter;
            pPanelHlg.childControlWidth = true;
            pPanelHlg.childControlHeight = true;
            pPanelHlg.childForceExpandWidth = false;
            pPanelHlg.childForceExpandHeight = false;

            ContentSizeFitter pPanelCsf = promptPanelT.GetComponent<ContentSizeFitter>();
            if (pPanelCsf == null) pPanelCsf = promptPanelT.gameObject.AddComponent<ContentSizeFitter>();
            pPanelCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            pPanelCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Dòng chữ hướng dẫn (Txt_Instruction / promptText): fontSize = 16
            Transform txtT = promptPanelT.Find("Txt_Instruction");
            if (txtT == null) txtT = rootRect.Find("Txt_Instruction");
            if (txtT == null) txtT = rootRect.Find("PromptText");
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
            promptText.fontSize = 16f; // Cỡ chữ 16 theo yêu cầu
            promptText.enableAutoSizing = false;
            promptText.fontStyle = FontStyles.Bold;
            promptText.alignment = TextAlignmentOptions.Center; // CĂN GIỮA HOÀN HẢO
            promptText.color = Color.white; // Chữ nhãn: Màu TRẮNG NGUYÊN BẢN #FFFFFF
            promptText.richText = true;     // Hỗ trợ tag màu Cyan Neon cho %
            promptText.textWrappingMode = TextWrappingModes.NoWrap;
            promptText.raycastTarget = false;

            // Quét và tắt hoàn toàn mọi vòng tròn đen 0% cũ còn tồn tại trên Canvas
            DisableLegacyDamageCircles(parentCanvas);

            // Mặc định ẩn hoàn toàn cho đến khi có tương tác
            if (rootContainer != null)
            {
                rootContainer.SetActive(false);
            }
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
                if (h != null && h.damagePanel != null)
                {
                    h.damagePanel.SetActive(false);
                }
            }
        }

        private void DọnDẹpThanhNgangCũ(RectTransform rootRect)
        {
            string[] legacyNames = { "ProgressBar_Machine", "ProgressBar", "Container_Content", "Content_Area" };
            foreach (var name in legacyNames)
            {
                Transform t = rootRect.Find(name);
                if (t != null)
                {
                    if (Application.isPlaying) Destroy(t.gameObject);
                    else DestroyImmediate(t.gameObject);
                }
            }
        }

        public void EnsureCrosshairConfigured()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.Contains("Lobby") || OUTBREAK.UI.GamePauseUI.IsGamePaused)
            {
                if (crosshairImage != null && crosshairImage.gameObject != null)
                {
                    crosshairImage.gameObject.SetActive(false);
                }
                return;
            }

            if (crosshairImage != null) return;

            Canvas parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas == null)
            {
                parentCanvas = FindFirstObjectByType<Canvas>();
            }

            Transform existingDot = null;
            if (parentCanvas != null)
            {
                existingDot = parentCanvas.transform.Find("CrosshairDot");
            }
            if (existingDot == null)
            {
                existingDot = transform.Find("CrosshairDot");
            }

            if (existingDot != null)
            {
                crosshairImage = existingDot.GetComponent<Image>();
                if (crosshairImage != null) return;
            }

            GameObject crosshairGO = new GameObject("CrosshairDot", typeof(RectTransform), typeof(Image));
            if (parentCanvas != null)
            {
                crosshairGO.transform.SetParent(parentCanvas.transform, false);
            }
            else
            {
                crosshairGO.transform.SetParent(transform, false);
            }

            RectTransform rt = crosshairGO.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(crosshairNormalSize, crosshairNormalSize);

            crosshairImage = crosshairGO.GetComponent<Image>();
            crosshairImage.sprite = GetOrCreateCircleSprite(32);
            crosshairImage.color = normalCrosshairColor;
            crosshairImage.raycastTarget = false;
        }

        public void SetCrosshairVisible(bool visible)
        {
            if (crosshairImage != null && crosshairImage.gameObject != null)
            {
                crosshairImage.gameObject.SetActive(visible);
            }
        }

        public void SetCrosshairState(bool isInteractable)
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.Contains("Lobby") || OUTBREAK.UI.GamePauseUI.IsGamePaused)
            {
                if (crosshairImage != null && crosshairImage.gameObject != null)
                {
                    crosshairImage.gameObject.SetActive(false);
                }
                return;
            }

            EnsureCrosshairConfigured();

            if (crosshairImage != null)
            {
                crosshairImage.color = isInteractable ? interactableCrosshairColor : normalCrosshairColor;
                float scale = isInteractable ? crosshairHighlightScale : 1f;
                crosshairImage.transform.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private void EnsureFilledImageConfigured()
        {
            if (progressFillImage == null) return;

            if (progressFillImage.sprite == null)
            {
                progressFillImage.sprite = GetOrCreateHollowRingSprite(128, 62f, 44f, 1.5f);
            }

            progressFillImage.type = Image.Type.Filled;
            progressFillImage.fillMethod = Image.FillMethod.Radial360;
            progressFillImage.fillOrigin = (int)Image.Origin360.Top;
            progressFillImage.fillClockwise = true;
            progressFillImage.color = new Color(0f, 0.96f, 1f, 1f); // Cyan Neon #00F5FF
        }

        private string FormatInteractionText(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";

            // Format cho việc sửa máy: "Hold [E] Repair Stage 1/3 (15%)" -> "REPAIRING: STAGE 1/3 (<color=#00F5FF>15%</color>)"
            if (text.Contains("Repair Stage", StringComparison.OrdinalIgnoreCase) || text.Contains("Sửa Giai Đoạn", StringComparison.OrdinalIgnoreCase))
            {
                int idx = text.IndexOf("Stage", StringComparison.OrdinalIgnoreCase);
                if (idx < 0) idx = text.IndexOf("Giai Đoạn", StringComparison.OrdinalIgnoreCase);
                if (idx >= 0)
                {
                    string keyword = text.IndexOf("Stage", StringComparison.OrdinalIgnoreCase) >= 0 ? "Stage" : "Giai Đoạn";
                    string suffix = text.Substring(idx + keyword.Length).Trim();
                    suffix = Regex.Replace(suffix, @"\((\d+%)\)", "(<color=#00F5FF>$1</color>)");
                    return $"REPAIRING: STAGE {suffix}";
                }
            }

            // Nếu prompt bắt đầu bằng "[E] ", loại bỏ tiền tố thừa vì icon [E] đã hiển thị phía trên
            if (text.StartsWith("[E] ", StringComparison.OrdinalIgnoreCase))
            {
                text = text.Substring(4).Trim();
            }

            // Đổi mọi định dạng (XX%) sang (<color=#00F5FF>XX%</color>)
            if (Regex.IsMatch(text, @"\((\d+%)\)"))
            {
                text = Regex.Replace(text, @"\((\d+%)\)", "(<color=#00F5FF>$1</color>)");
            }

            // Loại bỏ các ký tự đặc biệt/emoji ngoài Font Atlas để tránh lỗi thiếu ký tự Unicode TMP
            text = text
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

            return text;
        }

        public void ShowPrompt(string text, bool showProgress = false, float initialProgress = 0f, bool canPress = true, string key = "E")
        {
            SetCrosshairState(true);
            SetKeyState(canPress, key);

            if (rootContainer != null)
            {
                rootContainer.SetActive(true);
                RectTransform rootRect = rootContainer.GetComponent<RectTransform>();
                if (rootRect != null)
                {
                    rootRect.anchoredPosition = new Vector2(0f, -120f);
                }
            }

            if (promptText != null)
            {
                promptText.text = FormatInteractionText(text);
            }

            // Quản lý hiển thị vòng tròn tiến độ Radial 360 quanh [E]
            if (radialRoot != null)
            {
                radialRoot.SetActive(true);
            }

            if (ringBackgroundObj != null)
            {
                ringBackgroundObj.SetActive(showProgress);
            }

            if (progressFillImage != null)
            {
                progressFillImage.gameObject.SetActive(showProgress);
                EnsureFilledImageConfigured();
                progressFillImage.fillAmount = Mathf.Clamp01(initialProgress);
            }

            // Kích thước icon:
            // - Khi tương tác giữ E (sửa máy, showProgress = true):
            //   Vòng tròn 54x54 px (Keycap 28x28 px ở giữa)
            // - Khi tương tác bấm 1 lần (nhặt đồ, mở cửa, showProgress = false):
            //   Ẩn vòng tròn viền Fill, chỉ hiện icon phím [E] 36x36 px
            if (radialRect != null && keycapRect != null)
            {
                if (showProgress)
                {
                    radialRect.sizeDelta = new Vector2(54f, 54f);
                    keycapRect.sizeDelta = new Vector2(28f, 28f);
                    if (radialLayoutElement != null)
                    {
                        radialLayoutElement.minWidth = 54f;
                        radialLayoutElement.minHeight = 54f;
                        radialLayoutElement.preferredWidth = 54f;
                        radialLayoutElement.preferredHeight = 54f;
                    }
                }
                else
                {
                    radialRect.sizeDelta = new Vector2(36f, 36f);
                    keycapRect.sizeDelta = new Vector2(36f, 36f);
                    if (radialLayoutElement != null)
                    {
                        radialLayoutElement.minWidth = 36f;
                        radialLayoutElement.minHeight = 36f;
                        radialLayoutElement.preferredWidth = 36f;
                        radialLayoutElement.preferredHeight = 36f;
                    }
                }
            }

            if (rootContainer != null)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(rootContainer.GetComponent<RectTransform>());
            }
        }

        public void UpdateProgress(float progress)
        {
            if (ringBackgroundObj != null && !ringBackgroundObj.activeSelf)
                ringBackgroundObj.SetActive(true);

            if (progressFillImage != null)
            {
                if (!progressFillImage.gameObject.activeSelf)
                {
                    progressFillImage.gameObject.SetActive(true);
                    if (radialRect != null) radialRect.sizeDelta = new Vector2(54f, 54f);
                    if (keycapRect != null) keycapRect.sizeDelta = new Vector2(28f, 28f);
                }
                EnsureFilledImageConfigured();
                progressFillImage.fillAmount = Mathf.Clamp01(progress);
            }

            // Đồng bộ % hiển thị trong chuỗi văn bản theo thời gian thực (0% -> 100%)
            // Phần chữ nhãn: Trắng #FFFFFF, phần số %: CYAN NEON #00F5FF
            if (promptText != null && !string.IsNullOrEmpty(promptText.text))
            {
                int pct = Mathf.RoundToInt(progress * 100f);
                if (Regex.IsMatch(promptText.text, @"\((?:<color=[^>]+>)?\d+%(?:</color>)?\)"))
                {
                    promptText.text = Regex.Replace(promptText.text, @"\((?:<color=[^>]+>)?\d+%(?:</color>)?\)", $"(<color=#00F5FF>{pct}%</color>)");
                }
            }
        }

        private void SetKeyState(bool canPress, string key = "E")
        {
            if (keyLabel == null && keycapRect != null)
                keyLabel = keycapRect.GetComponentInChildren<TextMeshProUGUI>(true);
            if (keyLabel == null) return;
            keyLabel.text = canPress ? key : "X";
            keyLabel.color = canPress ? Color.white : new Color(1f, 0.42f, 0.38f, 1f);
        }

        public void Hide()
        {
            SetKeyState(true);
            if (rootContainer != null)
                rootContainer.SetActive(false);

            if (ringBackgroundObj != null)
                ringBackgroundObj.SetActive(false);

            if (progressFillImage != null)
            {
                progressFillImage.gameObject.SetActive(false);
                progressFillImage.fillAmount = 0f;
            }

            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.Contains("Lobby"))
            {
                if (crosshairImage != null && crosshairImage.gameObject != null)
                {
                    crosshairImage.gameObject.SetActive(false);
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

        private static InteractionUI CreateDefaultInteractionHUD()
        {
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasGO = new GameObject("Interaction_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = canvasGO.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }

            OUTBREAK.UI.UICanvasStandardizer.StandardizeCanvas(canvas);

            GameObject root = new GameObject("Panel_InteractionPrompt", typeof(RectTransform), typeof(InteractionUI));
            root.transform.SetParent(canvas.transform, false);

            var ui = root.GetComponent<InteractionUI>();
            ui.EnsureUIStructure();
            ui.EnsureCrosshairConfigured();
            ui.Hide();

            return ui;
        }
    }
}
