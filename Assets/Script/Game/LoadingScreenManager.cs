using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OUTBREAK.Game
{
    /// <summary>
    /// Manages the full-screen animated Loading Screen during scene transitions and multiplayer sync.
    /// Zero runtime UI construction: loads the pre-authored Prefab at Resources/UI/LoadingScreenCanvas.
    /// Disables Update() automatically while idle to incur zero per-frame overhead during gameplay.
    /// </summary>
    public class LoadingScreenManager : MonoBehaviour
    {
        public const string DefaultPrefabResourcePath = "UI/LoadingScreenCanvas";

        public static LoadingScreenManager Instance { get; private set; }

        [Header("UI Components")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TextMeshProUGUI txtMapTitle;
        [SerializeField] private TextMeshProUGUI txtMapDescription;
        [SerializeField] private TextMeshProUGUI txtTip;
        [SerializeField] private Transform spinnerIcon;
        [SerializeField] private Slider progressBar;

        [Header("Timing")]
        [SerializeField] private float fadeInDuration  = 0.3f;
        [SerializeField] private float fadeOutDuration = 0.5f;
        [SerializeField] private float minDisplayTime  = 1.2f;
        [SerializeField] private float progressSmoothSpeed = 3.5f;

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
        private Coroutine _asyncSceneCoroutine;
        private bool _isLoading;
        private bool _useRealProgress;
        private float _targetProgress;
        private float _displayedProgress;
        private float _showTime;
        private int _lastReportedPercent = -1;

        public bool IsLoading => _isLoading;

        /// <summary>
        /// Returns the active LoadingScreenManager or instantiates the pre-authored Prefab from
        /// <c>Assets/Resources/UI/LoadingScreenCanvas.prefab</c>. Never builds UI objects in code.
        /// </summary>
        public static LoadingScreenManager GetOrCreate()
        {
            if (Instance != null) return Instance;

            var existing = FindFirstObjectByType<LoadingScreenManager>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var prefab = Resources.Load<LoadingScreenManager>(DefaultPrefabResourcePath);
            if (prefab == null)
            {
                Debug.LogWarning(
                    $"[LoadingScreenManager] Prefab not found at 'Resources/{DefaultPrefabResourcePath}'. " +
                    "Use menu 'Outbreak/UI Builders/Save Loading Screen Prefab' or drag LoadingScreenCanvas into Assets/Resources/UI/.");
                return null;
            }

            return Instantiate(prefab);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            // Prefab is expected to be a root Canvas; detach cleanly if nested inside another Canvas.
            if (transform.parent != null)
                transform.SetParent(null, false);

            DontDestroyOnLoad(gameObject);

            if (canvasGroup == null)
                canvasGroup = GetComponentInChildren<CanvasGroup>(true);

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
                // Only deactivate a child panel — never deactivate the GameObject hosting LoadingScreenManager
                // or StartCoroutine() calls on this component will fail!
                if (canvasGroup.gameObject != gameObject)
                    canvasGroup.gameObject.SetActive(false);
            }

            // Idle optimization: no Update() ticks while hidden.
            enabled = false;
        }

        private void Update()
        {
            if (!_isLoading)
            {
                enabled = false;
                return;
            }

            if (spinnerIcon != null)
                spinnerIcon.Rotate(0f, 0f, -280f * Time.unscaledDeltaTime);

            if (progressBar != null)
            {
                if (_useRealProgress)
                {
                    if (!Mathf.Approximately(_displayedProgress, _targetProgress))
                    {
                        _displayedProgress = Mathf.MoveTowards(
                            _displayedProgress,
                            _targetProgress,
                            progressSmoothSpeed * Time.unscaledDeltaTime);
                        progressBar.value = _displayedProgress;
                    }
                }
                else if (progressBar.value < 0.85f)
                {
                    progressBar.value = Mathf.MoveTowards(progressBar.value, 0.85f, 0.12f * Time.unscaledDeltaTime);
                    _displayedProgress = progressBar.value;
                }
            }
        }

        public void ShowLoading(string mapTitle = "Loading...", string description = "", bool useRealProgress = false)
        {
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            _isLoading = true;
            _useRealProgress = useRealProgress;
            _targetProgress = 0f;
            _displayedProgress = 0f;
            _lastReportedPercent = -1;
            _showTime = Time.unscaledTime;
            enabled = true;

            if (canvasGroup != null)
            {
                if (canvasGroup.gameObject != gameObject)
                    canvasGroup.gameObject.SetActive(true);
                canvasGroup.blocksRaycasts = true;
            }

            if (txtMapTitle != null)       txtMapTitle.text       = mapTitle;
            if (txtMapDescription != null) txtMapDescription.text = description;
            if (txtTip != null)            txtTip.text            = Tips[UnityEngine.Random.Range(0, Tips.Length)];
            if (progressBar != null)       progressBar.value      = 0f;

            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = StartCoroutine(FadeCanvasGroup(1f, fadeInDuration));
        }

        /// <summary>
        /// Updates the real progress target (monotonically increasing during a loading cycle)
        /// and optionally updates the status/description text.
        /// </summary>
        public void SetProgress(float normalizedProgress, string statusText = null)
        {
            if (!_isLoading) return;
            _useRealProgress = true;
            _targetProgress = Mathf.Max(_targetProgress, Mathf.Clamp01(normalizedProgress));

            if (!string.IsNullOrEmpty(statusText) && txtMapDescription != null)
                txtMapDescription.text = statusText;
        }

        /// <summary>
        /// Zero-GC helper for scene loading progress: only formats/updates text when integer % changes.
        /// </summary>
        public void SetSceneLoadProgress(float rawUnityProgress, float maxBarFraction, string statusPrefix)
        {
            if (!_isLoading) return;

            float normalized = Mathf.Clamp01(rawUnityProgress / 0.9f);
            _useRealProgress = true;
            _targetProgress = Mathf.Max(_targetProgress, normalized * maxBarFraction);

            int pct = Mathf.RoundToInt(normalized * 100f);
            if (pct != _lastReportedPercent)
            {
                _lastReportedPercent = pct;
                if (txtMapDescription != null)
                    txtMapDescription.text = $"{statusPrefix} ({pct}%)";
            }
        }

        public void SetStatus(string statusText)
        {
            if (!_isLoading || txtMapDescription == null || string.IsNullOrEmpty(statusText)) return;
            txtMapDescription.text = statusText;
        }

        /// <summary>
        /// Loads a single Unity scene asynchronously with real progress (0% -> 90% load, 90% -> 100% settle).
        /// Falls back safely to direct SceneManager.LoadSceneAsync if the Prefab is missing.
        /// </summary>
        public static void LoadSceneAsyncSafe(string sceneName, string title = null, string description = null, float settleSeconds = 0.25f)
        {
            if (string.IsNullOrWhiteSpace(sceneName)) return;

            if (string.IsNullOrEmpty(title) || string.IsNullOrEmpty(description))
            {
                var resolved = ResolveSceneLoadingCopy(sceneName);
                if (string.IsNullOrEmpty(title)) title = resolved.Title;
                if (string.IsNullOrEmpty(description)) description = resolved.Description;
            }

            var mgr = GetOrCreate();
            if (mgr != null)
                mgr.LoadSceneAsyncWithLoading(sceneName, title, description, settleSeconds);
            else
                SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        }

        public void LoadSceneAsyncWithLoading(string sceneName, string title, string description, float settleSeconds = 0.25f)
        {
            if (string.IsNullOrWhiteSpace(sceneName)) return;
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
            if (_asyncSceneCoroutine != null) StopCoroutine(_asyncSceneCoroutine);
            _asyncSceneCoroutine = StartCoroutine(LoadSceneAsyncRoutine(sceneName, title, description, settleSeconds));
        }

        private IEnumerator LoadSceneAsyncRoutine(string sceneName, string title, string description, float settleSeconds)
        {
            ShowLoading(title, description, useRealProgress: true);
            yield return new WaitForSecondsRealtime(Mathf.Min(fadeInDuration, 0.25f));

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (op == null)
            {
                Debug.LogError($"[LoadingScreenManager] SceneManager.LoadSceneAsync('{sceneName}') returned null.");
                HideLoading(0f, ignoreMinDisplayTime: true);
                _asyncSceneCoroutine = null;
                yield break;
            }

            while (!op.isDone)
            {
                SetSceneLoadProgress(op.progress, 0.90f, description);
                yield return null;
            }

            SetProgress(0.95f, "Finalizing...");
            if (settleSeconds > 0f)
                yield return new WaitForSecondsRealtime(settleSeconds);

            SetProgress(1f, "Ready!");
            HideLoading(0f, ignoreMinDisplayTime: true);
            _asyncSceneCoroutine = null;
        }

        public void HideLoading(float extraDelay = 0f, bool ignoreMinDisplayTime = false)
        {
            if (!_isLoading) return;

            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = StartCoroutine(HideRoutine(extraDelay, ignoreMinDisplayTime));
        }

        private IEnumerator HideRoutine(float extraDelay, bool ignoreMinDisplayTime)
        {
            _targetProgress = 1f;
            if (progressBar != null)
            {
                float start = progressBar.value;
                float elapsed = 0f;
                while (elapsed < 0.3f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    progressBar.value = Mathf.Lerp(start, 1f, elapsed / 0.3f);
                    yield return null;
                }
                progressBar.value = 1f;
            }

            if (!ignoreMinDisplayTime)
            {
                float timeSinceShow = Time.unscaledTime - _showTime;
                float remainingWait = Mathf.Max(0f, minDisplayTime - timeSinceShow) + extraDelay;
                if (remainingWait > 0f)
                    yield return new WaitForSecondsRealtime(remainingWait);
            }
            else if (extraDelay > 0f)
            {
                yield return new WaitForSecondsRealtime(extraDelay);
            }

            yield return FadeCanvasGroup(0f, fadeOutDuration);

            _isLoading = false;
            _useRealProgress = false;
            _lastReportedPercent = -1;
            enabled = false;

            if (canvasGroup != null)
            {
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
                if (canvasGroup.gameObject != gameObject)
                    canvasGroup.gameObject.SetActive(false);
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

        public static (string Title, string Description) ResolveSceneLoadingCopy(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
                return ("Loading...", "Preparing environment...");

            if (sceneName.IndexOf("Lobby", StringComparison.OrdinalIgnoreCase) >= 0)
                return ("Returning to Lobby...", "Loading lobby and synchronizing profile...");

            if (sceneName.IndexOf("Login", StringComparison.OrdinalIgnoreCase) >= 0)
                return ("Signing Out...", "Returning to login screen...");

            if (sceneName.IndexOf("Map_bio", StringComparison.OrdinalIgnoreCase) >= 0)
                return ("Map 1: Medical Facility", "Loading bio-containment facility...");

            if (sceneName.IndexOf("Forest", StringComparison.OrdinalIgnoreCase) >= 0)
                return ("Map 2: The Forest", "Loading quarantine forest...");

            return ($"Loading {sceneName}...", "Preparing the combat zone...");
        }
    }
}
