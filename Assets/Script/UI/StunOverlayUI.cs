using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Fusion;
using Outbreak.Infected;

namespace Outbreak.UI
{
    /// <summary>
    /// UI hiển thị trạng thái BỊ CHOÁNG / TÊ LIỆT của Người chơi hoặc Quái vật (Infected).
    /// Thiết kế chuẩn Inspector-driven (100% Canvas Prefab, cấm sinh code runtime).
    /// Người dùng có thể tự do mở Prefab hoặc Inspector để đổi vị trí, font chữ, màu sắc, scale.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class StunOverlayUI : MonoBehaviour
    {
        public static StunOverlayUI Instance { get; private set; }

        [Header("Root & Panels (Inspector)")]
        [Tooltip("CanvasGroup điều khiển độ mờ / ẩn hiện mượt mà")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Tooltip("RectTransform gốc của Panel thông báo")]
        [SerializeField] private RectTransform containerRect;

        [Header("Text & Visual Elements (Inspector)")]
        [Tooltip("Text tiêu đề (VD: BỊ CHOÁNG / TÊ LIỆT)")]
        [SerializeField] private TextMeshProUGUI txtTitle;

        [Tooltip("Text đếm ngược thời gian (VD: Tỉnh lại sau: 4 giây)")]
        [SerializeField] private TextMeshProUGUI txtTimer;

        [Tooltip("Text chú thích (VD: Không thể di chuyển hoặc tấn công)")]
        [SerializeField] private TextMeshProUGUI txtSubHint;

        [Tooltip("Ảnh nền / khung viền cảnh báo")]
        [SerializeField] private Image imgBackground;

        [Tooltip("Ảnh viền sáng hoặc hiệu ứng chớp sáng")]
        [SerializeField] private Image imgBorderGlow;

        [Header("Tùy chọn phong cách màu sắc")]
        [SerializeField] private Color colorStunWarning = new Color(1f, 0.85f, 0.1f, 1f); // Vàng cam choáng
        [SerializeField] private Color colorParalysis = new Color(0f, 0.95f, 1f, 1f);      // Cyan tê liệt điện

        private PlayerController _cachedPlayer;
        private InfectedController _cachedInfected;
        private float _lastDisplayedTime = -1f;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            AutoBindComponents();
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

        private void Reset()
        {
            AutoBindComponents();
        }

        public void AutoBindComponents()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (containerRect == null) containerRect = GetComponent<RectTransform>();

            if (txtTitle == null)
            {
                var tr = transform.Find("Txt_Title");
                if (tr != null) txtTitle = tr.GetComponent<TextMeshProUGUI>();
            }

            if (txtTimer == null)
            {
                var tr = transform.Find("Txt_Timer");
                if (tr != null) txtTimer = tr.GetComponent<TextMeshProUGUI>();
            }

            if (txtSubHint == null)
            {
                var tr = transform.Find("Txt_SubHint");
                if (tr != null) txtSubHint = tr.GetComponent<TextMeshProUGUI>();
            }

            if (imgBackground == null)
            {
                var tr = transform.Find("Background");
                if (tr != null) imgBackground = tr.GetComponent<Image>();
            }

            if (imgBorderGlow == null)
            {
                var tr = transform.Find("BorderGlow");
                if (tr != null) imgBorderGlow = tr.GetComponent<Image>();
            }
        }

        private void Update()
        {
            float stunTimeRemaining = GetLocalStunTimeRemaining();

            if (stunTimeRemaining > 0f)
            {
                SetVisible(true);
                UpdateDisplay(stunTimeRemaining);
            }
            else
            {
                SetVisible(false);
            }
        }

        /// <summary>
        /// Lấy thời gian choáng còn lại của Local Player (hỗ trợ cả PlayerController và InfectedController)
        /// </summary>
        private float GetLocalStunTimeRemaining()
        {
            // 1. Kiểm tra cache PlayerController
            if (_cachedPlayer == null || !_cachedPlayer.isActiveAndEnabled || !_cachedPlayer.HasInputAuthority)
            {
                _cachedPlayer = FindLocalPlayer();
            }

            if (_cachedPlayer != null && _cachedPlayer.Object != null && _cachedPlayer.Object.IsValid && _cachedPlayer.HasInputAuthority)
            {
                if (_cachedPlayer.NPCStunPanelTimeRemaining > 0f)
                    return _cachedPlayer.NPCStunPanelTimeRemaining;
            }

            // 2. Kiểm tra cache InfectedController
            if (_cachedInfected == null || !_cachedInfected.isActiveAndEnabled || !_cachedInfected.HasInputAuthority)
            {
                _cachedInfected = FindLocalInfected();
            }

            if (_cachedInfected != null && _cachedInfected.Object != null && _cachedInfected.Object.IsValid && _cachedInfected.HasInputAuthority)
            {
                if (_cachedInfected.NPCStunPanelTimeRemaining > 0f)
                    return _cachedInfected.NPCStunPanelTimeRemaining;
            }

            return 0f;
        }

        private void UpdateDisplay(float timeRemaining)
        {
            int secondsCeil = Mathf.CeilToInt(timeRemaining);

            if (secondsCeil != Mathf.CeilToInt(_lastDisplayedTime))
            {
                _lastDisplayedTime = timeRemaining;

                if (txtTimer != null)
                {
                    txtTimer.text = $"Tỉnh lại sau: {secondsCeil} giây";
                }

                if (txtTitle != null)
                {
                    // Nếu thời gian dài > 2.5s (Súng điện tê liệt 4s)
                    if (timeRemaining > 2.5f)
                    {
                        txtTitle.text = "TÊ LIỆT ĐIỆN";
                        txtTitle.color = colorParalysis;
                    }
                    else
                    {
                        txtTitle.text = "BỊ CHOÁNG";
                        txtTitle.color = colorStunWarning;
                    }
                }

                if (txtSubHint != null)
                {
                    txtSubHint.text = "Không thể di chuyển hoặc tấn công!";
                }
            }
        }

        private void SetVisible(bool visible)
        {
            if (canvasGroup == null) return;
            float targetAlpha = visible ? 1f : 0f;
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, Time.deltaTime * 8f);
        }

        private PlayerController FindLocalPlayer()
        {
            var runner = Object.FindFirstObjectByType<NetworkRunner>();
            foreach (var pc in Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            {
                if (pc == null || !pc.isActiveAndEnabled) continue;
                if (pc.Object != null && pc.Object.IsValid)
                {
                    if (pc.HasInputAuthority) return pc;
                }
                else if (runner == null || !runner.IsRunning)
                {
                    return pc;
                }
            }
            return null;
        }

        private InfectedController FindLocalInfected()
        {
            var runner = Object.FindFirstObjectByType<NetworkRunner>();
            foreach (var ic in Object.FindObjectsByType<InfectedController>(FindObjectsSortMode.None))
            {
                if (ic == null || !ic.isActiveAndEnabled) continue;
                if (ic.Object != null && ic.Object.IsValid)
                {
                    if (ic.HasInputAuthority) return ic;
                }
                else if (runner == null || !runner.IsRunning)
                {
                    return ic;
                }
            }
            return null;
        }
    }
}
