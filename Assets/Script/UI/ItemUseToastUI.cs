using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Outbreak.UI
{
    /// <summary>
    /// UI Controller quản lý hiển thị thông báo Toast ngắn khi người chơi dùng vật phẩm.
    /// Thiết kế chuẩn Dark Glassmorphism Sci-Fi (#0B0F19, viền Cyan Neon, font SVN-Avo TMP).
    /// Có cơ chế tự động tìm/gắn lên Canvas đang hoạt động nếu chưa được kéo vào Scene bằng tay.
    /// </summary>
    public class ItemUseToastUI : MonoBehaviour
    {
        public static ItemUseToastUI Instance { get; private set; }

        [Header("UI References (Kéo từ Inspector hoặc tự gắn)")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image iconImage;
        [SerializeField] private TextMeshProUGUI messageText;

        [Header("Timing Settings")]
        [SerializeField] private float displayDuration = 2.0f;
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
        /// </summary>
        /// <param name="message">Nội dung thông báo (vd: 'Đã tiêm Ống Tiêm Adrenaline!')</param>
        /// <param name="icon">Icon của vật phẩm (tùy chọn)</param>
        public static void ShowToast(string message, Sprite icon = null)
        {
            Debug.Log($"<color=#00F5FF>[ItemUseToast]</color> {message}");

            if (Instance == null)
            {
                EnsureInstance();
            }

            if (Instance != null)
            {
                Instance.Show(message, icon);
            }
        }

        /// <summary>
        /// Đảm bảo luôn có 1 Toast Controller trên Canvas hoạt động.
        /// </summary>
        public static ItemUseToastUI EnsureInstance()
        {
            if (Instance != null) return Instance;

            // 1. Tìm instance có sẵn trên bất kỳ Canvas nào
            Instance = Object.FindFirstObjectByType<ItemUseToastUI>();
            if (Instance != null) return Instance;

            // 2. Tìm Canvas phù hợp để gắn vào
            Canvas targetCanvas = null;
            Canvas[] allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (var c in allCanvases)
            {
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                string cName = c.gameObject.name;
                if (cName.Contains("HUD") || cName.Contains("Player") || cName.Contains("Main"))
                {
                    targetCanvas = c;
                    break;
                }
            }
            if (targetCanvas == null && allCanvases.Length > 0)
            {
                targetCanvas = allCanvases[0];
            }

            if (targetCanvas == null) return null;

            // 3. Thử tải Prefab từ Resources nếu có
            GameObject prefab = Resources.Load<GameObject>("UI/ToastItemNotification");
            if (prefab != null)
            {
                GameObject instanceObj = Object.Instantiate(prefab, targetCanvas.transform, false);
                instanceObj.name = "ToastItemNotification";
                Instance = instanceObj.GetComponent<ItemUseToastUI>();
                return Instance;
            }

            // 4. Fallback tự dựng GameObject Toast Dark Glassmorphism chuẩn
            GameObject toastGO = new GameObject("ToastItemNotification", typeof(RectTransform), typeof(CanvasGroup), typeof(ItemUseToastUI));
            toastGO.transform.SetParent(targetCanvas.transform, false);

            RectTransform rt = toastGO.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 180f);
            rt.sizeDelta = new Vector2(380f, 48f);

            CanvasGroup cg = toastGO.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;

            // Background
            GameObject bgGO = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGO.transform.SetParent(toastGO.transform, false);
            RectTransform bgRt = bgGO.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.sizeDelta = Vector2.zero;
            Image bgImg = bgGO.GetComponent<Image>();
            Sprite glassSpr = Resources.Load<Sprite>("UI/spr_panel_glass_neon");
            if (glassSpr != null)
            {
                bgImg.sprite = glassSpr;
                bgImg.type = Image.Type.Sliced;
            }
            else
            {
                bgImg.color = new Color(11f / 255f, 15f / 255f, 25f / 255f, 0.9f);
            }

            // Icon Image
            GameObject iconGO = new GameObject("Img_Icon", typeof(RectTransform), typeof(Image));
            iconGO.transform.SetParent(toastGO.transform, false);
            RectTransform iconRt = iconGO.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(14f, 0f);
            iconRt.sizeDelta = new Vector2(30f, 30f);
            Image icImg = iconGO.GetComponent<Image>();
            icImg.preserveAspect = true;
            iconGO.SetActive(false);

            // Text
            GameObject txtGO = new GameObject("Txt_Message", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGO.transform.SetParent(toastGO.transform, false);
            RectTransform txtRt = txtGO.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(50f, 0f);
            txtRt.offsetMax = new Vector2(-16f, 0f);
            TextMeshProUGUI tmp = txtGO.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts/SVN-Avo Bold SDF");
            if (font != null) tmp.font = font;
            tmp.fontSize = 15;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.color = Color.white;

            ItemUseToastUI controller = toastGO.GetComponent<ItemUseToastUI>();
            controller.canvasGroup = cg;
            controller.iconImage = icImg;
            controller.messageText = tmp;

            Instance = controller;
            return Instance;
        }

        /// <summary>
        /// Kích hoạt chuỗi hiển thị Toast: Fade In -> Hiển thị -> Fade Out.
        /// </summary>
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

            // 1. Fade In
            float timer = 0f;
            while (timer < fadeDuration)
            {
                timer += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Clamp01(timer / fadeDuration);
                yield return null;
            }
            canvasGroup.alpha = 1f;

            // 2. Chờ hiển thị
            yield return new WaitForSecondsRealtime(displayDuration);

            // 3. Fade Out
            timer = fadeDuration;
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
