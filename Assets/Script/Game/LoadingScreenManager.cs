using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Game
{
    /// <summary>
    /// Manages the full-screen animated Loading Screen during scene transitions.
    /// Enforces a minimum display time so the screen never disappears too quickly.
    /// </summary>
    public class LoadingScreenManager : MonoBehaviour
    {
        public static LoadingScreenManager Instance { get; private set; }

        [Header("UI Components")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TextMeshProUGUI txtMapTitle;
        [SerializeField] private TextMeshProUGUI txtMapDescription;
        [SerializeField] private TextMeshProUGUI txtTip;
        [SerializeField] private Transform spinnerIcon;
        [SerializeField] private Slider progressBar;

        [Header("Timing")]
        [SerializeField] private float fadeInDuration  = 0.4f;
        [SerializeField] private float fadeOutDuration = 0.6f;
        [SerializeField] private float minDisplayTime  = 2.5f; // Minimum seconds the screen stays fully visible

        private static readonly string[] Tips = new[]
        {
            "Tip: Pay close attention to footsteps and ambient sounds!",
            "Tip: The DCA possesses specialized equipment for area lockdown and control.",
            "Tip: The Infected are fast and can spread infection rapidly at close range.",
            "Tip: Survivors must coordinate closely to find a safe escape route.",
            "Tip: Stay calm and monitor camera feeds to spot enemies from a distance.",
            "Tip: Teamwork is the key to survival—never go it alone!",
            "Tip: The Infected become more dangerous when many people are in the same area—spread out!"
        };

        private Coroutine _fadeCoroutine;
        private bool _isLoading = false;
        private float _showTime = 0f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            // FIX: Không được DontDestroyOnLoad(transform.root.gameObject) vì transform.root có thể là [NEW]_Canvas_Lobby!
            // Việc mang toàn bộ [NEW]_Canvas_Lobby sang Scene Game sẽ khiến UI Lobby đè lên game.
            // Giải pháp: Tách LoadingScreen ra một Canvas độc lập ở Root, rồi mới DontDestroyOnLoad.
            if (transform.parent != null)
            {
                var standaloneCanvas = new GameObject("[LoadingScreen_Canvas]");
                var c = standaloneCanvas.AddComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                c.sortingOrder = 9999;
                standaloneCanvas.AddComponent<CanvasScaler>();
                standaloneCanvas.AddComponent<GraphicRaycaster>();

                transform.SetParent(standaloneCanvas.transform, false);
                DontDestroyOnLoad(standaloneCanvas);
            }
            else
            {
                DontDestroyOnLoad(gameObject);
            }

            if (canvasGroup == null)
                canvasGroup = GetComponentInChildren<CanvasGroup>(true);

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.gameObject.SetActive(false);
                canvasGroup.blocksRaycasts = false;
            }
        }

        private void Update()
        {
            if (_isLoading && spinnerIcon != null)
            {
                spinnerIcon.Rotate(0f, 0f, -280f * Time.unscaledDeltaTime);
            }

            // Animate progress bar slowly while loading
            if (_isLoading && progressBar != null && progressBar.value < 0.85f)
            {
                progressBar.value = Mathf.MoveTowards(progressBar.value, 0.85f, 0.12f * Time.unscaledDeltaTime);
            }
        }

        public void ShowLoading(string mapTitle = "Đang Tải Bản Đồ...", string description = "")
        {
            _isLoading = true;
            _showTime  = Time.unscaledTime;

            if (canvasGroup != null)
            {
                canvasGroup.gameObject.SetActive(true);
                canvasGroup.blocksRaycasts = true;
            }

            if (txtMapTitle != null)       txtMapTitle.text       = mapTitle;
            if (txtMapDescription != null) txtMapDescription.text = description;
            if (txtTip != null)            txtTip.text            = Tips[Random.Range(0, Tips.Length)];
            if (progressBar != null)       progressBar.value      = 0f;

            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = StartCoroutine(FadeCanvasGroup(1f, fadeInDuration));
        }

        /// <summary>
        /// Request hiding. If minimum display time hasn't elapsed yet, waits until it has.
        /// </summary>
        public void HideLoading(float extraDelay = 0f)
        {
            if (!_isLoading) return;

            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = StartCoroutine(HideRoutine(extraDelay));
        }

        private IEnumerator HideRoutine(float extraDelay)
        {
            // Fill progress bar to 100% quickly
            if (progressBar != null)
            {
                float start = progressBar.value;
                float elapsed = 0f;
                while (elapsed < 0.4f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    progressBar.value = Mathf.Lerp(start, 1f, elapsed / 0.4f);
                    yield return null;
                }
                progressBar.value = 1f;
            }

            // Enforce minimum display time
            float timeSinceShow  = Time.unscaledTime - _showTime;
            float remainingWait  = Mathf.Max(0f, minDisplayTime - timeSinceShow) + extraDelay;
            if (remainingWait > 0f)
                yield return new WaitForSecondsRealtime(remainingWait);

            // Fade out
            yield return FadeCanvasGroup(0f, fadeOutDuration);

            _isLoading = false;
            if (canvasGroup != null)
            {
                canvasGroup.gameObject.SetActive(false);
                canvasGroup.blocksRaycasts = false;
            }
        }

        private IEnumerator FadeCanvasGroup(float targetAlpha, float duration)
        {
            if (canvasGroup == null) yield break;

            float startAlpha = canvasGroup.alpha;
            float elapsed    = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, Mathf.SmoothStep(0f, 1f, elapsed / duration));
                yield return null;
            }

            canvasGroup.alpha = targetAlpha;
        }
    }
}
