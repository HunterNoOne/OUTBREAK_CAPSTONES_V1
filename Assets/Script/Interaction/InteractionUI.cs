using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.Interaction
{
    public class InteractionUI : MonoBehaviour
    {
        public static InteractionUI Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private GameObject rootContainer;
        [SerializeField] private TextMeshProUGUI promptText;
        [SerializeField] private Image progressFillImage;
        [SerializeField] private GameObject progressContainer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Hide();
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
