using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;

namespace OUTBREAK.UI
{
    /// <summary>
    /// VoiceChatHUD — Giao diện hiển thị trạng thái Voice Chat chuyên nghiệp:
    /// 1. Panel Mic cục bộ (Góc dưới trái):
    ///    - Microphone Flat / Minimalist với hiệu ứng Audio Level Fill Indicator dâng/hạ theo âm lượng thực tế.
    ///    - Chân đế và vòng cung đổi màu đồng bộ theo trạng thái nói.
    ///    - Thiết kế tinh gọn, hiện đại theo phong cách Sci-Fi OUTBREAK (đã lược bỏ wavebars).
    /// 2. Danh sách Đồng Đội Đang Nói (Active Speakers):
    ///    - Tự động hiển thị huy hiệu Sci-Fi nổi lên khi có đồng đội phát biểu trong phòng: 🔊 [Tên đồng đội].
    ///    - Phân biệt màu sắc: Xanh ngọc (Survivor) / Đỏ thẫm (Infected).
    ///    - Tự động biến mất mượt mà khi họ ngừng nói.
    /// </summary>
    public class VoiceChatHUD : MonoBehaviour
    {
        [Header("Push-To-Talk Key")]
        [SerializeField] private Key pushToTalkKey = Key.V;

        [Header("UI References (Local Mic Panel)")]
        [Tooltip("Root GameObject chứa panel này để tự động ẩn/hiện khi player spawn")]
        [SerializeField] private GameObject uiRoot;

        [Tooltip("Image hoặc Graphic làm icon mic")]
        [SerializeField] private Graphic micIcon;

        [Tooltip("Ảnh hiển thị gạch chéo khi Mute (Tùy chọn)")]
        [SerializeField] private Image muteSlashImage;

        [Tooltip("Text hiện trạng thái mic (Tùy chọn)")]
        [SerializeField] private TextMeshProUGUI statusText;

        [Tooltip("Nền của panel HUD")]
        [SerializeField] private Image panelBackground;

        [Header("Màu sắc OUTBREAK Theme")]
        [SerializeField] private Color colorIdle          = new Color(0.294f, 0.333f, 0.388f, 1f); // #4B5563 Dark Gray
        [SerializeField] private Color colorSpeaking      = new Color(0.129f, 0.588f, 0.953f, 1f); // #2196F3 Blue
        [SerializeField] private Color colorHighlight     = new Color(0.220f, 0.741f, 0.973f, 1f); // #38BDF8 Cyan Blue
        [SerializeField] private Color colorDisconnected  = new Color(0.6f, 0.6f, 0.6f, 0.5f);     // Dimmed Gray
        [SerializeField] private Color colorActive        = new Color(0.129f, 0.588f, 0.953f, 1f); // Accent Active
        [SerializeField] private Color colorInactive      = new Color(0.518f, 0.573f, 0.651f, 1f); // #8492A6 Secondary
        [SerializeField] private Color colorInfected      = new Color(0.878f, 0.337f, 0.337f, 1f); // #E05656 Critical Red
        [SerializeField] private Color bgActive           = new Color(0.043f, 0.067f, 0.094f, 0.85f);
        [SerializeField] private Color bgInactive         = new Color(0.043f, 0.067f, 0.094f, 0.80f);
        [SerializeField, Range(0.1f, 1f)] private float idleAlpha = 0.40f;
        [SerializeField, Range(0.1f, 1f)] private float speakingAlpha = 1.00f;

        [Header("Audio Level Normalization & Smoothing")]
        [Tooltip("Ngưỡng lọc tiếng ồn - dưới mức này fill = 0 (Noise Gate)")]
        [SerializeField, Range(0.001f, 0.1f)] private float noiseGateThreshold = 0.015f;

        [Tooltip("Tốc độ dâng lên của mức Audio (mượt mà và nhạy)")]
        [SerializeField] private float riseSpeed = 22f;

        [Tooltip("Tốc độ hạ xuống của mức Audio khi ngừng nói")]
        [SerializeField] private float fallSpeed = 12f;

        private CanvasGroup _canvasGroup;
        private Material _micMaterialInstance;
        private static readonly int PropFillAmount = Shader.PropertyToID("_FillAmount");
        private static readonly int PropSpeakingActive = Shader.PropertyToID("_SpeakingActive");
        private static readonly int PropIdleColor = Shader.PropertyToID("_IdleColor");
        private static readonly int PropFillColorLow = Shader.PropertyToID("_FillColorLow");
        private static readonly int PropFillColorHigh = Shader.PropertyToID("_FillColorHigh");
        private static readonly int PropStandColor = Shader.PropertyToID("_StandColor");

        private float _currentSmoothedLevel = 0f;

        // ── Active Speakers Container ─────────────────────────────────────────
        private Transform _speakersContainer;
        private readonly Dictionary<VivoxVoiceManager, GameObject> _speakerBadges = new Dictionary<VivoxVoiceManager, GameObject>();
        private readonly Dictionary<VivoxVoiceManager, float> _speakerFadeTimers = new Dictionary<VivoxVoiceManager, float>();
        private readonly List<VivoxVoiceManager> _cachedSpeakerKeys = new List<VivoxVoiceManager>();
        private readonly List<VivoxVoiceManager> _cachedToRemoveSpeakers = new List<VivoxVoiceManager>();

        // ── State ────────────────────────────────────────────────────────────
        private bool _isTalking = false;

        private void Awake()
        {
            GameObject root = uiRoot != null ? uiRoot : gameObject;
            _canvasGroup = root.GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
                _canvasGroup = root.AddComponent<CanvasGroup>();
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;

            if (panelBackground != null)
            {
                panelBackground.raycastTarget = false;
                Outline outline = panelBackground.GetComponent<Outline>();
                if (outline == null) outline = panelBackground.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0.118f, 0.161f, 0.231f, 0.40f); // #1E293B 40%
                outline.effectDistance = new Vector2(1f, -1f);
                outline.useGraphicAlpha = false;
            }

            // Tự động tìm và ẩn mọi WaveBars cũ nếu còn sót lại trong hierarchy để giao diện gọn gàng
            Transform waveBarsTr = transform.Find("WaveBars") ?? (uiRoot != null ? uiRoot.transform.Find("WaveBars") : null);
            if (waveBarsTr != null)
            {
                waveBarsTr.gameObject.SetActive(false);
            }

            VivoxVoiceManager.OnLocalPlayerSpawnStateChanged += SetVisibility;
            VivoxVoiceManager.OnAnyPlayerSpeakingChanged += HandleAnyPlayerSpeakingChanged;
            VivoxVoiceManager.OnMicModeChanged += HandleMicModeChanged;
            VivoxVoiceManager.OnPushToTalkKeyChanged += HandlePushToTalkKeyChanged;

            InitMicFillMaterial();
        }

        private void InitMicFillMaterial()
        {
            if (micIcon != null)
            {
                if (micIcon.material != null && micIcon.material.shader != null && micIcon.material.shader.name.Contains("MicrophoneAudioLevelFill"))
                {
                    _micMaterialInstance = new Material(micIcon.material);
                    micIcon.material = _micMaterialInstance;
                }
                else
                {
                    Shader fillShader = Shader.Find("UI/MicrophoneAudioLevelFill");
                    if (fillShader != null)
                    {
                        _micMaterialInstance = new Material(fillShader);
                        micIcon.material = _micMaterialInstance;
                    }
                }

                if (_micMaterialInstance != null)
                {
                    _micMaterialInstance.SetColor(PropIdleColor, colorIdle);
                    _micMaterialInstance.SetColor(PropFillColorLow, colorSpeaking);
                    _micMaterialInstance.SetColor(PropFillColorHigh, colorHighlight);
                    _micMaterialInstance.SetColor(PropStandColor, colorIdle);
                    _micMaterialInstance.SetFloat(PropFillAmount, 0f);
                    _micMaterialInstance.SetFloat(PropSpeakingActive, 0f);
                }
            }
        }

        private void OnDestroy()
        {
            VivoxVoiceManager.OnLocalPlayerSpawnStateChanged -= SetVisibility;
            VivoxVoiceManager.OnAnyPlayerSpeakingChanged -= HandleAnyPlayerSpeakingChanged;
            VivoxVoiceManager.OnMicModeChanged -= HandleMicModeChanged;
            VivoxVoiceManager.OnPushToTalkKeyChanged -= HandlePushToTalkKeyChanged;

            if (_micMaterialInstance != null)
            {
                Destroy(_micMaterialInstance);
                _micMaterialInstance = null;
            }

            ClearAllSpeakerBadges();
        }

        private void Start()
        {
            EnsureSpeakersContainer();
            ApplyState(false);
            SetVisibility(VivoxVoiceManager.IsLocalPlayerSpawned);
        }

        private void SetVisibility(bool isVisible)
        {
            if (uiRoot != null)
                uiRoot.SetActive(isVisible);
        }

        private void Update()
        {
            if (uiRoot == null || !uiRoot.activeInHierarchy) return;

            // 1. Kiểm tra trạng thái nói của Local Player
            var localVM = VivoxVoiceManager.LocalInstance;
            bool speakingNow = localVM != null && localVM.IsSpeaking;

            if (speakingNow != _isTalking)
            {
                ApplyState(speakingNow);
            }

            // 2. Cập nhật Audio Level Fill Indicator liên tục với smoothing và noise gate
            UpdateAudioLevelVisualization(speakingNow);

            // 3. Cập nhật danh sách đồng đội đang nói (Active Speakers)
            UpdateActiveSpeakersList();
        }

        private void UpdateAudioLevelVisualization(bool isSpeaking)
        {
            float targetLevel = 0f;

            if (isSpeaking)
            {
                // Dữ liệu âm thanh thực tế từ VivoxVoiceManager (AudioEnergy của local participant)
                float rawEnergy = VivoxVoiceManager.LocalSpeechEnergy;

                // Ngưỡng lọc tiếng ồn (Noise Gate)
                if (rawEnergy > noiseGateThreshold)
                {
                    // Chuẩn hóa năng lượng thực tế vào dải [0, 1]
                    float normalized = Mathf.Clamp01((rawEnergy - noiseGateThreshold) / (0.30f - noiseGateThreshold));
                    targetLevel = Mathf.Pow(normalized, 0.8f); // Đường cong phản hồi tự nhiên cho tai người
                }
                else
                {
                    targetLevel = 0f;
                }
            }
            else
            {
                targetLevel = 0f;
            }

            // Smoothing: dâng nhanh (riseSpeed) bắt kịp từng âm, hạ mượt (fallSpeed) khi ngắt giọng
            float currentSpeed = (targetLevel > _currentSmoothedLevel) ? riseSpeed : fallSpeed;
            _currentSmoothedLevel = Mathf.MoveTowards(_currentSmoothedLevel, targetLevel, Time.deltaTime * currentSpeed);

            // Cập nhật material shader
            if (_micMaterialInstance != null)
            {
                _micMaterialInstance.SetFloat(PropFillAmount, _currentSmoothedLevel);
                _micMaterialInstance.SetFloat(PropSpeakingActive, isSpeaking ? 1.0f : 0.0f);
            }
        }

        private void ApplyState(bool talking)
        {
            _isTalking = talking;

            if (_canvasGroup != null)
                _canvasGroup.alpha = talking ? speakingAlpha : idleAlpha;

            if (micIcon != null)
            {
                if (_micMaterialInstance != null)
                {
                    micIcon.color = Color.white;
                    _micMaterialInstance.SetFloat(PropSpeakingActive, talking ? 1.0f : 0.0f);
                }
                else
                {
                    micIcon.color = talking ? colorSpeaking : colorIdle;
                }
                micIcon.raycastTarget = false;
            }

            if (panelBackground != null)
            {
                panelBackground.color = talking ? bgActive : bgInactive;
                Outline outline = panelBackground.GetComponent<Outline>();
                if (outline != null)
                {
                    outline.effectColor = talking
                        ? new Color(colorSpeaking.r, colorSpeaking.g, colorSpeaking.b, 0.85f)
                        : new Color(0.118f, 0.161f, 0.231f, 0.40f);
                }
            }

            var vm = VivoxVoiceManager.LocalInstance;
            bool isConnected = VivoxVoiceManager.IsVivoxReady;
            bool isMuted = false;

            if (vm != null)
            {
                var mode = vm.CurrentMicMode;
                Key activeKey = VivoxVoiceManager.CurrentPushToTalkKey != Key.None ? VivoxVoiceManager.CurrentPushToTalkKey : pushToTalkKey;

                if (!isConnected)
                {
                    if (statusText != null) statusText.text = "Voice: Disconnected";
                }
                else
                {
                    switch (mode)
                    {
                        case VivoxVoiceManager.MicMode.PushToTalk:
                            if (statusText != null) statusText.text = talking ? "Speaking..." : $"Hold [{activeKey}] to talk";
                            break;
                        case VivoxVoiceManager.MicMode.Toggle:
                            isMuted = !talking;
                            if (statusText != null) statusText.text = talking ? $"Mic ON [{activeKey} mute]" : $"Mic OFF [{activeKey} unmute]";
                            break;
                        case VivoxVoiceManager.MicMode.VoiceActivity:
                            if (statusText != null) statusText.text = talking ? "Speaking..." : "Auto Mic (Voice)";
                            break;
                    }
                }
            }
            else
            {
                if (statusText != null) statusText.text = "Voice: Initializing...";
            }

            // Cập nhật trạng thái hiển thị gạch chéo Muted (nếu có muteSlashImage)
            if (muteSlashImage != null)
            {
                muteSlashImage.gameObject.SetActive(isMuted);
            }
        }

        private void HandleMicModeChanged(VivoxVoiceManager.MicMode newMode)
        {
            ApplyState(_isTalking);
        }

        private void HandlePushToTalkKeyChanged(Key newKey)
        {
            pushToTalkKey = newKey;
            ApplyState(_isTalking);
        }

        #region Active Remote Speakers List

        private void EnsureSpeakersContainer()
        {
            if (_speakersContainer != null) return;

            // Tự động tạo container đặt ngay trên đầu Panel VoiceChat hiện tại
            Transform parent = uiRoot != null ? uiRoot.transform.parent : transform;
            GameObject containerGO = new GameObject("ActiveSpeakersContainer");
            containerGO.transform.SetParent(parent, false);

            RectTransform rt = containerGO.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);

            // Nằm ngay phía trên Panel VoiceChat
            RectTransform rootRT = (uiRoot != null ? uiRoot.GetComponent<RectTransform>() : GetComponent<RectTransform>());
            float bottomOffset = rootRT != null ? (rootRT.anchoredPosition.y + rootRT.rect.height + 12f) : 70f;
            float leftOffset = rootRT != null ? rootRT.anchoredPosition.x : 20f;
            rt.anchoredPosition = new Vector2(leftOffset, bottomOffset);
            rt.sizeDelta = new Vector2(240f, 200f);

            var vlg = containerGO.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.LowerLeft;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 6f;

            var csf = containerGO.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            _speakersContainer = containerGO.transform;
        }

        private void HandleAnyPlayerSpeakingChanged(VivoxVoiceManager vm, bool isSpeaking)
        {
            if (vm == null || vm.HasInputAuthority) return; // Bỏ qua chính bản thân

            if (isSpeaking)
            {
                if (!_speakerBadges.ContainsKey(vm) || _speakerBadges[vm] == null)
                {
                    CreateSpeakerBadge(vm);
                }
                _speakerFadeTimers[vm] = 0.35f;
            }
            else
            {
                if (_speakerFadeTimers.ContainsKey(vm))
                {
                    _speakerFadeTimers[vm] = 0.25f;
                }
            }
        }

        private void UpdateActiveSpeakersList()
        {
            if (_speakerBadges.Count == 0) return;

            _cachedSpeakerKeys.Clear();
            _cachedSpeakerKeys.AddRange(_speakerFadeTimers.Keys);

            _cachedToRemoveSpeakers.Clear();

            foreach (var vm in _cachedSpeakerKeys)
            {
                if (vm == null)
                {
                    _cachedToRemoveSpeakers.Add(vm);
                    continue;
                }

                if (vm.IsSpeaking)
                {
                    _speakerFadeTimers[vm] = 0.35f;
                }
                else
                {
                    _speakerFadeTimers[vm] -= Time.deltaTime;
                    if (_speakerFadeTimers[vm] <= 0f)
                    {
                        _cachedToRemoveSpeakers.Add(vm);
                    }
                }
            }

            foreach (var vm in _cachedToRemoveSpeakers)
            {
                if (vm != null && _speakerBadges.TryGetValue(vm, out var badge) && badge != null)
                {
                    Destroy(badge);
                }
                _speakerBadges.Remove(vm);
                _speakerFadeTimers.Remove(vm);
            }
        }

        private void CreateSpeakerBadge(VivoxVoiceManager vm)
        {
            EnsureSpeakersContainer();
            if (_speakersContainer == null) return;

            GameObject badgeGO = new GameObject($"Speaker_{vm.SpeakerName}");
            badgeGO.transform.SetParent(_speakersContainer, false);

            RectTransform badgeRT = badgeGO.AddComponent<RectTransform>();
            badgeRT.sizeDelta = new Vector2(170f, 32f);

            Image bg = badgeGO.AddComponent<Image>();
            bg.color = new Color(0.043f, 0.067f, 0.094f, 0.88f);
            bg.raycastTarget = false;

            Outline outline = badgeGO.AddComponent<Outline>();
            outline.effectColor = new Color(colorSpeaking.r, colorSpeaking.g, colorSpeaking.b, 0.70f);
            outline.effectDistance = new Vector2(1f, -1f);
            outline.useGraphicAlpha = false;

            // Icon loa 🔊
            GameObject iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(badgeGO.transform, false);
            RectTransform iconRT = iconGO.AddComponent<RectTransform>();
            iconRT.anchorMin = new Vector2(0f, 0.5f);
            iconRT.anchorMax = new Vector2(0f, 0.5f);
            iconRT.pivot = new Vector2(0f, 0.5f);
            iconRT.anchoredPosition = new Vector2(8f, 0f);
            iconRT.sizeDelta = new Vector2(20, 20);

            TextMeshProUGUI iconTxt = iconGO.AddComponent<TextMeshProUGUI>();
            iconTxt.text = "🔊";
            iconTxt.fontSize = 14;
            iconTxt.alignment = TextAlignmentOptions.Center;
            iconTxt.color = colorSpeaking;

            // Tên người chơi
            GameObject txtGO = new GameObject("NameText");
            txtGO.transform.SetParent(badgeGO.transform, false);
            RectTransform txtRT = txtGO.AddComponent<RectTransform>();
            txtRT.anchorMin = new Vector2(0f, 0f);
            txtRT.anchorMax = new Vector2(1f, 1f);
            txtRT.offsetMin = new Vector2(32f, 0f);
            txtRT.offsetMax = new Vector2(-6f, 0f);

            TextMeshProUGUI nameTxt = txtGO.AddComponent<TextMeshProUGUI>();
            string sName = vm.SpeakerName.ToString();
            nameTxt.text = string.IsNullOrEmpty(sName) ? "Teammate" : sName;
            nameTxt.fontSize = 13;
            nameTxt.fontStyle = FontStyles.Bold;
            nameTxt.color = Color.white;
            nameTxt.alignment = TextAlignmentOptions.Left;
            nameTxt.overflowMode = TextOverflowModes.Ellipsis;

            _speakerBadges[vm] = badgeGO;
        }

        private void ClearAllSpeakerBadges()
        {
            foreach (var kvp in _speakerBadges)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            _speakerBadges.Clear();
            _speakerFadeTimers.Clear();
        }

        #endregion
    }
}
