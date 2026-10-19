using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Outbreak.UI
{
    /// <summary>
    /// UI Controller quản lý hiển thị thông báo Toast tập trung khi người chơi dùng vật phẩm.
    /// Thiết kế chuẩn Dark Glassmorphism Sci-Fi (#0D131D, viền Cyan Neon, font SVN-Avo Bold SDF).
    /// Đặt ở Top-Center màn hình (cách đỉnh 80px) để không bao giờ bị balo hay hotbar che khuất.
    /// Có cơ chế tự động tìm/gắn lên Canvas đang hoạt động nếu chưa có sẵn.
    /// </summary>
    public class ItemToastNotificationUI : MonoBehaviour
    {
        public static ItemToastNotificationUI Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image iconImage;
        [SerializeField] private TextMeshProUGUI messageText;
        [SerializeField] private Outline borderOutline;

        [Header("Settings")]
        [SerializeField] private float displayDuration = 2.5f;
        [SerializeField] private float fadeDuration = 0.25f;

        private Coroutine _toastCoroutine;
        private static readonly Color DefaultNeonCyan = new Color(0f / 255f, 245f / 255f, 255f / 255f, 1f); // #00F5FF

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
        /// Hàm tĩnh tập trung gọi hiển thị thông báo Toast từ bất kỳ đâu mà không sợ null reference.
        /// </summary>
        /// <param name="message">Nội dung thông báo (vd: 'Đã tiêm Ống Tiêm Adrenaline!')</param>
        /// <param name="textColor">Màu chữ tùy chọn (mặc định là Cyan Neon #00F5FF)</param>
        public static void ShowNotification(string message, Color? textColor = null)
        {
            EnsureInstance();

            if (Instance != null)
            {
                Instance.TriggerToast(message, null, textColor ?? DefaultNeonCyan);
            }
            else
            {
                Debug.LogWarning($"[ToastUI] Instance null! Không thể hiện message: {message}");
            }
        }

        /// <summary>
        /// Hiển thị thông báo Toast kèm theo Icon vật phẩm.
        /// </summary>
        public static void ShowToast(string message, Sprite icon = null, Color? textColor = null)
        {
            EnsureInstance();

            if (Instance != null)
            {
                Instance.TriggerToast(message, icon, textColor ?? DefaultNeonCyan);
            }
            else
            {
                Debug.LogWarning($"[ToastUI] Instance null! Không thể hiện message: {message}");
            }
        }

        /// <summary>
        /// Đảm bảo luôn có 1 Toast Controller trên Canvas hoạt động.
        /// </summary>
        public static ItemToastNotificationUI EnsureInstance()
        {
            if (Instance != null) return Instance;

            // 1. Tìm instance có sẵn trong Scene
            Instance = Object.FindFirstObjectByType<ItemToastNotificationUI>();
            if (Instance != null) return Instance;

            // 2. Tìm Canvas HUD tốt nhất (ưu tiên từ InventoryUIManager hoặc StaminaHUD)
            Canvas targetCanvas = null;
            var invUI = Object.FindFirstObjectByType<InventoryUIManager>();
            if (invUI != null && invUI.rootCanvas != null && invUI.rootCanvas.gameObject.activeInHierarchy)
            {
                targetCanvas = invUI.rootCanvas;
            }
            else if (invUI != null)
            {
                targetCanvas = invUI.GetComponentInParent<Canvas>();
            }

            if (targetCanvas == null)
            {
                var staminaHUD = Object.FindFirstObjectByType<StaminaHUD>();
                if (staminaHUD != null)
                {
                    targetCanvas = staminaHUD.GetComponentInParent<Canvas>();
                }
            }

            if (targetCanvas == null)
            {
                Canvas[] allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
                foreach (var c in allCanvases)
                {
                    if (c == null || !c.gameObject.activeInHierarchy) continue;
                    if (c.renderMode == RenderMode.WorldSpace) continue; // Bỏ qua WorldSpace Canvas
                    string cName = c.gameObject.name;
                    if (cName.Contains("HUD") || cName.Contains("Player") || cName.Contains("Inventory") || cName.Contains("Main"))
                    {
                        targetCanvas = c;
                        break;
                    }
                }
                if (targetCanvas == null && allCanvases.Length > 0)
                {
                    foreach (var c in allCanvases)
                    {
                        if (c != null && c.isActiveAndEnabled && c.renderMode != RenderMode.WorldSpace)
                        {
                            targetCanvas = c;
                            break;
                        }
                    }
                }
            }

            if (targetCanvas == null)
            {
                Debug.LogWarning("[ItemToastNotificationUI] Không tìm thấy Canvas thích hợp để gắn Toast!");
                return null;
            }

            // 3. Tự động dựng GameObject Toast chuẩn Sci-Fi Card Panel tại Top-Center
            GameObject toastGO = new GameObject("ItemToastNotificationUI", typeof(RectTransform), typeof(CanvasGroup), typeof(ItemToastNotificationUI));
            toastGO.transform.SetParent(targetCanvas.transform, false);

            RectTransform rt = toastGO.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -80f); // Cách đỉnh màn hình 80px (không bị che bởi balo hay hotbar)
            rt.sizeDelta = new Vector2(400f, 48f);

            CanvasGroup cg = toastGO.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;

            // Background (#0D131D, Alpha = 0.95)
            GameObject bgGO = new GameObject("Background", typeof(RectTransform), typeof(Image), typeof(Outline));
            bgGO.transform.SetParent(toastGO.transform, false);
            RectTransform bgRt = bgGO.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.sizeDelta = Vector2.zero;
            Image bgImg = bgGO.GetComponent<Image>();
            bgImg.color = new Color(13f / 255f, 19f / 255f, 29f / 255f, 0.95f);

            Outline bgOutline = bgGO.GetComponent<Outline>();
            bgOutline.effectColor = new Color(0f / 255f, 245f / 255f, 255f / 255f, 0.85f);
            bgOutline.effectDistance = new Vector2(1.2f, -1.2f);

            // Icon Image (32x32 px)
            GameObject iconGO = new GameObject("Img_Icon", typeof(RectTransform), typeof(Image));
            iconGO.transform.SetParent(toastGO.transform, false);
            RectTransform iconRt = iconGO.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(12f, 0f);
            iconRt.sizeDelta = new Vector2(32f, 32f);
            Image icImg = iconGO.GetComponent<Image>();
            icImg.preserveAspect = true;
            iconGO.SetActive(false);

            // Message Text
            GameObject txtGO = new GameObject("Txt_Message", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGO.transform.SetParent(toastGO.transform, false);
            RectTransform txtRt = txtGO.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(52f, 0f);
            txtRt.offsetMax = new Vector2(-16f, 0f);
            TextMeshProUGUI tmp = txtGO.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts/SVN-Avo Bold SDF");
            if (font != null) tmp.font = font;
            tmp.fontSize = 14;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.color = DefaultNeonCyan;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;

            ItemToastNotificationUI controller = toastGO.GetComponent<ItemToastNotificationUI>();
            controller.canvasGroup = cg;
            controller.iconImage = icImg;
            controller.messageText = tmp;
            controller.borderOutline = bgOutline;

            Instance = controller;
            return Instance;
        }

        public static string SanitizeText(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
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

        public void TriggerToast(string message, Color textColor)
        {
            TriggerToast(message, null, textColor);
        }

        public void TriggerToast(string message, Sprite icon, Color textColor)
        {
            if (messageText == null) messageText = GetComponentInChildren<TextMeshProUGUI>(true);
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();

            if (messageText != null)
            {
                messageText.text = SanitizeText(message);
                messageText.color = textColor;
            }

            if (iconImage != null)
            {
                if (icon != null)
                {
                    iconImage.sprite = icon;
                    iconImage.gameObject.SetActive(true);
                    if (messageText != null)
                    {
                        var rt = messageText.GetComponent<RectTransform>();
                        rt.offsetMin = new Vector2(52f, 0f);
                    }
                }
                else
                {
                    iconImage.gameObject.SetActive(false);
                    if (messageText != null)
                    {
                        var rt = messageText.GetComponent<RectTransform>();
                        rt.offsetMin = new Vector2(16f, 0f);
                    }
                }
            }

            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            if (_toastCoroutine != null)
            {
                StopCoroutine(_toastCoroutine);
            }

            _toastCoroutine = StartCoroutine(ToastRoutine());
        }

        private IEnumerator ToastRoutine()
        {
            if (canvasGroup == null) yield break;

            // 1. Hiện tức thì 100% trong khung hình đầu tiên
            canvasGroup.alpha = 1f;

            // 2. Chờ hiển thị theo thời gian thực (không bị ảnh hưởng bởi pause/timeScale)
            yield return new WaitForSecondsRealtime(displayDuration);

            // 3. Fade Out mượt mà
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
