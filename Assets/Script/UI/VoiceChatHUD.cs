using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;

namespace OUTBREAK.UI
{
    /// <summary>
    /// VoiceChatHUD — Hiệu ứng mic HUD góc màn hình khi bấm Push-To-Talk.
    /// 
    /// CÁCH SETUP TRONG UNITY EDITOR:
    /// 1. Tạo Canvas (Screen Space - Overlay) trong GameScene
    /// 2. Tạo Panel con làm nền (đặt tên VoiceChatPanel, góc dưới trái)
    /// 3. Bên trong Panel tạo:
    ///    - Image hoặc TextMeshPro làm icon Mic (gán vào micIcon)
    ///    - TextMeshPro hiện trạng thái (gán vào statusText)
    ///    - 5 cái Image nhỏ đứng cạnh nhau làm thanh sóng (gán vào waveBars)
    ///    - Image làm nền panel (gán vào panelBackground)
    /// 4. Gắn script này lên GameObject bất kỳ trong GameScene
    /// 5. Gán tất cả references vào Inspector
    /// </summary>
    public class VoiceChatHUD : MonoBehaviour
    {
        [Header("Push-To-Talk Key")]
        [SerializeField] private Key pushToTalkKey = Key.V;

        [Header("UI References")]
        [Tooltip("Kéo chính GameObject chứa panel này vào đây (hoặc một object con chứa toàn bộ UI) để tự động ẩn/hiện khi player spawn")]
        [SerializeField] private GameObject uiRoot;

        [Tooltip("Image hoặc GameObject làm icon mic (sẽ đổi màu khi nói)")]
        [SerializeField] private Graphic micIcon;

        [Tooltip("Text hiện 'Đang nói...' hoặc 'Giữ [V] để nói'")]
        [SerializeField] private TextMeshProUGUI statusText;

        [Tooltip("Nền của panel HUD (đổi màu khi active)")]
        [SerializeField] private Image panelBackground;

        [Tooltip("5 thanh sóng âm thanh (Image, đứng theo hàng ngang)")]
        [SerializeField] private RectTransform[] waveBars = new RectTransform[5];

        [Header("Màu sắc")]
        [SerializeField] private Color colorActive   = new Color(0.09f, 0.87f, 0.59f, 1f);
        [SerializeField] private Color colorInactive = new Color(0.6f,  0.6f,  0.6f,  0.5f);
        [SerializeField] private Color bgActive      = new Color(0.05f, 0.08f, 0.18f, 0.92f);
        [SerializeField] private Color bgInactive    = new Color(0.05f, 0.08f, 0.18f, 0.5f);

        // ── State ────────────────────────────────────────────────────────────
        private bool    _isTalking  = false;
        private float   _pulseTimer = 0f;
        private float[] _barTargets  = { 0.15f, 0.15f, 0.15f, 0.15f, 0.15f };
        private float[] _barCurrents = { 0.15f, 0.15f, 0.15f, 0.15f, 0.15f };

        // ────────────────────────────────────────────────────────────────────
        void Awake()
        {
            VivoxVoiceManager.OnLocalPlayerSpawnStateChanged += SetVisibility;
        }

        void OnDestroy()
        {
            VivoxVoiceManager.OnLocalPlayerSpawnStateChanged -= SetVisibility;
        }

        void Start()
        {
            ApplyState(false);
            // Cập nhật trạng thái hiển thị ngay khi bắt đầu
            SetVisibility(VivoxVoiceManager.IsLocalPlayerSpawned);
        }

        void SetVisibility(bool isVisible)
        {
            if (uiRoot != null)
                uiRoot.SetActive(isVisible);
        }

        void Update()
        {
            if (Keyboard.current == null || uiRoot == null || !uiRoot.activeInHierarchy) return;

            if (Keyboard.current[pushToTalkKey].wasPressedThisFrame  && !_isTalking) ApplyState(true);
            if (Keyboard.current[pushToTalkKey].wasReleasedThisFrame &&  _isTalking) ApplyState(false);

            if (_isTalking) AnimateBars();
        }

        // ────────────────────────────────────────────────────────────────────
        void ApplyState(bool talking)
        {
            _isTalking = talking;

            if (micIcon != null)
                micIcon.color = talking ? colorActive : colorInactive;

            if (panelBackground != null)
                panelBackground.color = talking ? bgActive : bgInactive;

            if (statusText != null)
                statusText.text = talking ? "Đang nói..." : "Giữ [V] để nói";

            // Reset sóng về thấp khi không nói
            if (!talking)
                for (int i = 0; i < waveBars.Length; i++)
                {
                    _barTargets[i]  = 0.15f;
                    _barCurrents[i] = 0.15f;
                    if (waveBars[i] != null)
                        waveBars[i].localScale = new Vector3(1f, 0.15f, 1f);
                }
        }

        void AnimateBars()
        {
            _pulseTimer += Time.deltaTime;

            if (_pulseTimer > 0.08f)
            {
                _pulseTimer = 0f;
                // Lấy độ lớn âm thanh thật từ mic (0.0 đến 1.0)
                float energy = VivoxVoiceManager.LocalSpeechEnergy;

                for (int i = 0; i < _barTargets.Length; i++)
                {
                    if (energy < 0.02f)
                    {
                        // Mic yên lặng
                        _barTargets[i] = 0.15f;
                    }
                    else
                    {
                        // Mic có tiếng -> nhảy theo âm lượng, thêm chút random cho tự nhiên
                        float randomOffset = Random.Range(-0.1f, 0.2f);
                        float target = energy * 1.5f + randomOffset;
                        _barTargets[i] = Mathf.Clamp(target, 0.2f, 1.0f);
                    }
                }
            }

            // Lerp mượt về target
            for (int i = 0; i < waveBars.Length; i++)
            {
                if (waveBars[i] == null) continue;
                _barCurrents[i] = Mathf.Lerp(_barCurrents[i], _barTargets[i], Time.deltaTime * 18f);
                waveBars[i].localScale = new Vector3(1f, _barCurrents[i], 1f);
            }
        }
    }
}
