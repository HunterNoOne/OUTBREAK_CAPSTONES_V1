using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Outbreak.UI
{
    /// <summary>
    /// UI Controller quản lý hiển thị thông báo Toast ngắn khi người chơi dùng vật phẩm.
    /// Tích hợp và đồng bộ hoàn toàn với ItemToastNotificationUI để đảm bảo không bao giờ bị lỗi null.
    /// </summary>
    public class ItemUseToastUI : MonoBehaviour
    {
        public static ItemUseToastUI Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image iconImage;
        [SerializeField] private TextMeshProUGUI messageText;

        [Header("Timing Settings")]
        [SerializeField] private float displayDuration = 2.5f;
        [SerializeField] private float fadeDuration = 0.25f;

        private Coroutine _toastCoroutine;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }

            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Gọi hiển thị thông báo Toast dùng vật phẩm từ bất kỳ script nào.
        /// Tự động chuyển tiếp sang ItemToastNotificationUI tập trung.
        /// </summary>
        public static void ShowToast(string message, Sprite icon = null)
        {
            Debug.Log($"<color=#00F5FF>[ItemUseToast]</color> {message}");

            // Ưu tiên hiển thị qua ItemToastNotificationUI tập trung
            ItemToastNotificationUI.ShowToast(message, icon);

            if (Instance != null)
            {
                Instance.Show(message, icon);
            }
        }

        public void Show(string message, Sprite icon = null)
        {
            if (messageText == null)
                messageText = GetComponentInChildren<TextMeshProUGUI>(true);

            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();

            if (messageText != null)
                messageText.text = message;

            if (iconImage != null)
            {
                if (icon != null)
                {
                    iconImage.sprite = icon;
                    iconImage.gameObject.SetActive(true);
                }
                else
                {
                    iconImage.gameObject.SetActive(false);
                }
            }

            if (_toastCoroutine != null)
            {
                StopCoroutine(_toastCoroutine);
            }

            _toastCoroutine = StartCoroutine(ToastRoutine());
        }

        private IEnumerator ToastRoutine()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            if (canvasGroup == null) yield break;

            canvasGroup.alpha = 1f;
            yield return new WaitForSecondsRealtime(displayDuration);

            float timer = fadeDuration;
            while (timer > 0f)
            {
                timer -= Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Clamp01(timer / fadeDuration);
                yield return null;
            }
            canvasGroup.alpha = 0f;
            _toastCoroutine = null;
        }
    }
}
