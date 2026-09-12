using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.Interaction
{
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

        private static Sprite _cachedCircleSprite;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            EnsureCrosshairConfigured();
            Hide();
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

        public void EnsureCrosshairConfigured()
        {
            if (crosshairImage != null) return;

            // Kiểm tra xem đã có GameObject CrosshairDot trong Canvas chưa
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

            // Tạo GameObject CrosshairDot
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

        /// <summary>
        /// Đổi màu tâm ngắm: trắng khi bình thường, đỏ tươi khi gặp đồ vật hoặc thứ tương tác được.
        /// </summary>
        public void SetCrosshairState(bool isInteractable)
        {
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
                Texture2D whiteTex = Texture2D.whiteTexture;
                progressFillImage.sprite = Sprite.Create(whiteTex, new Rect(0, 0, whiteTex.width, whiteTex.height), new Vector2(0.5f, 0.5f));
            }

            if (progressFillImage.type != Image.Type.Filled)
            {
                progressFillImage.type = Image.Type.Filled;
                progressFillImage.fillMethod = Image.FillMethod.Horizontal;
                progressFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            }
        }

        public void ShowPrompt(string text, bool showProgress = false, float initialProgress = 0f)
        {
            SetCrosshairState(true);

            if (rootContainer != null)
                rootContainer.SetActive(true);

            if (promptText != null)
                promptText.text = text;

            if (progressContainer != null)
                progressContainer.SetActive(showProgress);

            if (progressFillImage != null)
            {
                EnsureFilledImageConfigured();
                progressFillImage.fillAmount = Mathf.Clamp01(initialProgress);
            }
        }

        public void UpdateProgress(float progress)
        {
            if (progressContainer != null && !progressContainer.activeSelf)
                progressContainer.SetActive(true);

            if (progressFillImage != null)
            {
                EnsureFilledImageConfigured();
                progressFillImage.fillAmount = Mathf.Clamp01(progress);
            }
        }

        public void Hide()
        {
            // Chỉ ẩn hộp chữ prompt và thanh tiến trình, tâm ngắm vẫn luôn hiển thị ở giữa màn hình
            if (rootContainer != null)
                rootContainer.SetActive(false);

            if (progressContainer != null)
                progressContainer.SetActive(false);

            if (progressFillImage != null)
                progressFillImage.fillAmount = 0f;
        }

        private static InteractionUI CreateDefaultInteractionHUD()
        {
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasGO = new GameObject("Interaction_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = canvasGO.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;

                var scaler = canvasGO.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
            }

            GameObject root = new GameObject("InteractionHUD", typeof(RectTransform), typeof(InteractionUI));
            root.transform.SetParent(canvas.transform, false);

            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 0.35f);
            rootRect.anchorMax = new Vector2(0.5f, 0.35f);
            rootRect.sizeDelta = new Vector2(450, 100);

            // Text Prompt
            GameObject textGO = new GameObject("PromptText", typeof(TextMeshProUGUI));
            textGO.transform.SetParent(root.transform, false);
            TextMeshProUGUI pText = textGO.GetComponent<TextMeshProUGUI>();
            pText.text = "";
            pText.fontSize = 24;
            pText.alignment = TextAlignmentOptions.Center;
            pText.color = Color.white;
            RectTransform tr = textGO.GetComponent<RectTransform>();
            tr.anchorMin = new Vector2(0, 0.4f);
            tr.anchorMax = new Vector2(1, 1);
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;

            // Progress bar
            GameObject barGO = new GameObject("ProgressBar", typeof(RectTransform), typeof(Image));
            barGO.transform.SetParent(root.transform, false);
            Image bgImg = barGO.GetComponent<Image>();
            bgImg.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);
            RectTransform br = barGO.GetComponent<RectTransform>();
            br.anchorMin = new Vector2(0.1f, 0.1f);
            br.anchorMax = new Vector2(0.9f, 0.35f);
            br.offsetMin = Vector2.zero;
            br.offsetMax = Vector2.zero;

            // Fill Image
            GameObject fillGO = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGO.transform.SetParent(barGO.transform, false);
            Image fillImg = fillGO.GetComponent<Image>();
            fillImg.color = new Color(0.2f, 0.8f, 0.4f, 1f);
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            RectTransform fr = fillGO.GetComponent<RectTransform>();
            fr.anchorMin = Vector2.zero;
            fr.anchorMax = Vector2.one;
            fr.offsetMin = Vector2.zero;
            fr.offsetMax = Vector2.zero;

            var ui = root.GetComponent<InteractionUI>();
            ui.rootContainer = root;
            ui.promptText = pText;
            ui.progressContainer = barGO;
            ui.progressFillImage = fillImg;

            ui.EnsureCrosshairConfigured();
            ui.Hide();

            return ui;
        }
    }
}
