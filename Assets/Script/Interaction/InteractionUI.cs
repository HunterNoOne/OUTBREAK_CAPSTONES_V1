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
                    _instance = FindAnyObjectByType<InteractionUI>();
                    if (_instance == null)
                    {
                        var go = new GameObject("InteractionUI");
                        _instance = go.AddComponent<InteractionUI>();
                        DontDestroyOnLoad(go);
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

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            EnsureUIElements();
            Hide();
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void EnsureUIElements()
        {
            if (rootContainer != null && promptText != null) return;

            // Tự động tạo Canvas và Text nếu chưa được cấu hình qua Inspector
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                var canvasObj = new GameObject("InteractionCanvas");
                canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 100;
                canvasObj.AddComponent<CanvasScaler>();
                canvasObj.AddComponent<GraphicRaycaster>();
                transform.SetParent(canvasObj.transform, false);
            }

            if (rootContainer == null)
            {
                rootContainer = new GameObject("RootContainer");
                rootContainer.transform.SetParent(transform, false);
                var rect = rootContainer.AddComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0.35f);
                rect.anchorMax = new Vector2(0.5f, 0.35f);
                rect.sizeDelta = new Vector2(400f, 100f);
            }

            if (promptText == null)
            {
                var textObj = new GameObject("PromptText");
                textObj.transform.SetParent(rootContainer.transform, false);
                var textRect = textObj.AddComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.sizeDelta = Vector2.zero;

                promptText = textObj.AddComponent<TextMeshProUGUI>();
                promptText.alignment = TextAlignmentOptions.Center;
                promptText.fontSize = 24;
                promptText.color = Color.white;
                promptText.outlineWidth = 0.2f;
                promptText.outlineColor = Color.black;
            }
        }

        private void EnsureFilledImageConfigured()
        {
            if (progressFillImage == null) return;

            // Unity UI yêu cầu Sprite (hoặc Texture) để có thể hiển thị Image.Type.Filled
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
            EnsureUIElements();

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
            if (rootContainer != null)
                rootContainer.SetActive(false);

            if (progressContainer != null)
                progressContainer.SetActive(false);

            if (progressFillImage != null)
                progressFillImage.fillAmount = 0f;
        }
    }
}
