using UnityEngine;
using UnityEngine.UI;

namespace Outbreak.CleanWallTask
{
    /// <summary>
    /// Gắn lên từng vết bẩn (Dirt Spot) trong CleanWallCanvas hoặc để CleanWallTaskUI tự quản lý.
    /// Đại diện cho một vết bẩn cần được lau sạch.
    /// </summary>
    public class DirtSpot : MonoBehaviour
    {
        [Header("Dirt Settings")]
        [Tooltip("Độ bẩn ban đầu (1.0 = bẩn hoàn toàn, 0.0 = sạch hoàn toàn)")]
        [Range(0f, 1f)]
        [SerializeField] private float initialDirtiness = 1.0f;

        [Tooltip("Tự động ẩn GameObject khi đã lau sạch hoàn toàn (dirtiness <= 0)")]
        [SerializeField] private bool disableWhenClean = false;

        // ── Runtime State ──────────────────────────────────────────────────
        public float CurrentDirtiness { get; private set; } = 1.0f;
        public bool IsClean => CurrentDirtiness <= 0.001f;

        private Graphic _graphic; // Image hoặc RawImage
        private SpriteRenderer _spriteRenderer;
        private Color _originalColor = Color.white;
        private RectTransform _rectTransform;
        private bool _isInitialized = false;

        public RectTransform RectTransform
        {
            get
            {
                if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
                return _rectTransform;
            }
        }

        private void Awake()
        {
            Init();
            ResetSpot();
        }

        private void Init()
        {
            if (_isInitialized) return;
            _isInitialized = true;

            _rectTransform = GetComponent<RectTransform>();
            _graphic = GetComponent<Graphic>();
            _spriteRenderer = GetComponent<SpriteRenderer>();

            if (_graphic != null)
            {
                _originalColor = _graphic.color;
                if (_originalColor.a <= 0f) _originalColor.a = 1f;
            }
            else if (_spriteRenderer != null)
            {
                _originalColor = _spriteRenderer.color;
                if (_originalColor.a <= 0f) _originalColor.a = 1f;
            }
        }

        /// <summary>
        /// Khởi tạo hoặc đặt lại độ bẩn về ban đầu.
        /// </summary>
        public void ResetSpot()
        {
            Init();
            CurrentDirtiness = Mathf.Clamp01(initialDirtiness);
            gameObject.SetActive(true);
            ApplyVisualAlpha();
        }

        /// <summary>
        /// Giảm độ bẩn khi khăn lau chà qua.
        /// </summary>
        /// <param name="amount">Lượng độ bẩn được lau đi (0.0 -> 1.0)</param>
        public void Clean(float amount)
        {
            if (IsClean) return;

            CurrentDirtiness = Mathf.Max(0f, CurrentDirtiness - amount);
            ApplyVisualAlpha();

            if (disableWhenClean && IsClean)
            {
                gameObject.SetActive(false);
            }
        }

        private void ApplyVisualAlpha()
        {
            if (_graphic != null)
            {
                Color c = _originalColor;
                c.a = _originalColor.a * CurrentDirtiness;
                _graphic.color = c;
            }
            else if (_spriteRenderer != null)
            {
                Color c = _originalColor;
                c.a = _originalColor.a * CurrentDirtiness;
                _spriteRenderer.color = c;
            }
        }
    }
}
