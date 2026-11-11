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
    ///    - Hiển thị chế độ mic: Giữ [V] để nói / Mic Bật-Tắt / Mic Tự động (Voice Activity).
    ///    - 5 thanh sóng âm thanh (wave bars) nhảy múa theo mức độ năng lượng mic thực tế.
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

        [Tooltip("Text hiện trạng thái mic")]
        [SerializeField] private TextMeshProUGUI statusText;

        [Tooltip("Nền của panel HUD")]
        [SerializeField] private Image panelBackground;

        [Tooltip("5 thanh sóng âm thanh (Image, đứng theo hàng ngang)")]
        [SerializeField] private RectTransform[] waveBars = new RectTransform[5];

        [Header("Màu sắc")]
        [SerializeField] private Color colorActive   = new Color(0.145f, 0.851f, 0.804f, 1f);  // #25D9CD Accent Active
        [SerializeField] private Color colorInactive = new Color(0.518f, 0.573f, 0.651f, 1f);  // #8492A6 Text Secondary
        [SerializeField] private Color colorInfected = new Color(0.878f, 0.337f, 0.337f, 1f);  // #E05656 Critical Red
        [SerializeField] private Color bgActive      = new Color(0.043f, 0.067f, 0.094f, 0.80f); // #0B1118 80%
        [SerializeField] private Color bgInactive    = new Color(0.043f, 0.067f, 0.094f, 0.80f); // #0B1118 80%
        [SerializeField, Range(0.1f, 1f)] private float idleAlpha = 0.30f;
        [SerializeField, Range(0.1f, 1f)] private float speakingAlpha = 1.00f;

        private CanvasGroup _canvasGroup;

        // ── Active Speakers Container ─────────────────────────────────────────
        private Transform _speakersContainer;
        private readonly Dictionary<VivoxVoiceManager, GameObject> _speakerBadges = new Dictionary<VivoxVoiceManager, GameObject>();
        private readonly Dictionary<VivoxVoiceManager, float> _speakerFadeTimers = new Dictionary<VivoxVoiceManager, float>();
        private readonly List<VivoxVoiceManager> _cachedSpeakerKeys = new List<VivoxVoiceManager>();
        private readonly List<VivoxVoiceManager> _cachedToRemoveSpeakers = new List<VivoxVoiceManager>();

        // ── State ────────────────────────────────────────────────────────────
        private bool    _isTalking  = false;
        private float   _pulseTimer = 0f;
        private float[] _barTargets  = { 0.22f, 0.22f, 0.22f, 0.22f, 0.22f };
        private float[] _barCurrents = { 0.22f, 0.22f, 0.22f, 0.22f, 0.22f };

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

            // Only keep first 3 wave bars active for minimal 3-bar waveform
            if (waveBars != null)
            {
                for (int i = 0; i < waveBars.Length; i++)
                {
                    if (waveBars[i] == null) continue;
                    if (i >= 3)
                        waveBars[i].gameObject.SetActive(false);
                }
            }

            VivoxVoiceManager.OnLocalPlayerSpawnStateChanged += SetVisibility;
            VivoxVoiceManager.OnAnyPlayerSpeakingChanged += HandleAnyPlayerSpeakingChanged;
            VivoxVoiceManager.OnMicModeChanged += HandleMicModeChanged;
            VivoxVoiceManager.OnPushToTalkKeyChanged += HandlePushToTalkKeyChanged;
        }

        private void OnDestroy()
        {
            VivoxVoiceManager.OnLocalPlayerSpawnStateChanged -= SetVisibility;
            VivoxVoiceManager.OnAnyPlayerSpeakingChanged -= HandleAnyPlayerSpeakingChanged;
            VivoxVoiceManager.OnMicModeChanged -= HandleMicModeChanged;
            VivoxVoiceManager.OnPushToTalkKeyChanged -= HandlePushToTalkKeyChanged;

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

            if (_isTalking)
            {
                AnimateBars();
            }

            // 2. Cập nhật danh sách đồng đội đang nói (Active Speakers)
            UpdateActiveSpeakersList();
        }

        private void ApplyState(bool talking)
        {
            _isTalking = talking;

            if (_canvasGroup != null)
                _canvasGroup.alpha = talking ? speakingAlpha : idleAlpha;

            Color activeTone = talking ? colorActive : colorInactive;

            if (micIcon != null)
            {
                micIcon.color = activeTone;
                micIcon.raycastTarget = false;
            }

            if (panelBackground != null)
            {
                panelBackground.color = talking ? bgActive : bgInactive;
                Outline outline = panelBackground.GetComponent<Outline>();
                if (outline != null)
                {
                    outline.effectColor = talking
                        ? new Color(colorActive.r, colorActive.g, colorActive.b, 0.85f)
                        : new Color(0.118f, 0.161f, 0.231f, 0.40f);
                }
            }

            if (statusText != null)
            {
                var vm = VivoxVoiceManager.LocalInstance;
                var mode = vm != null ? vm.CurrentMicMode : VivoxVoiceManager.MicMode.PushToTalk;

                Key activeKey = VivoxVoiceManager.CurrentPushToTalkKey != Key.None ? VivoxVoiceManager.CurrentPushToTalkKey : pushToTalkKey;
                switch (mode)
                {
                    case VivoxVoiceManager.MicMode.PushToTalk:
                        statusText.text = talking ? "Đang nói..." : $"Giữ [{activeKey}] để nói";
                        break;
                    case VivoxVoiceManager.MicMode.Toggle:
                        statusText.text = talking ? $"Mic BẬT [{activeKey} tắt]" : $"Mic TẮT [{activeKey} bật]";
                        break;
                    case VivoxVoiceManager.MicMode.VoiceActivity:
                        statusText.text = talking ? "Đang nói..." : "Mic Tự Động (Voice)";
                        break;
                }
            }

            for (int i = 0; i < waveBars.Length; i++)
            {
                if (waveBars[i] == null) continue;
                Graphic barGraphic = waveBars[i].GetComponent<Graphic>();
                if (barGraphic != null)
                {
                    barGraphic.color = activeTone;
                    barGraphic.raycastTarget = false;
                }
                if (!talking)
                {
                    _barTargets[i]  = 0.22f;
                    _barCurrents[i] = 0.22f;
                    waveBars[i].localScale = new Vector3(1f, 0.22f, 1f);
                }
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

        private void AnimateBars()
        {
            _pulseTimer += Time.deltaTime;

            if (_pulseTimer > 0.08f)
            {
                _pulseTimer = 0f;
                float energy = VivoxVoiceManager.LocalSpeechEnergy;

                for (int i = 0; i < _barTargets.Length; i++)
                {
                    if (energy < 0.02f)
                    {
                        _barTargets[i] = 0.15f;
                    }
                    else
                    {
                        float randomOffset = Random.Range(-0.1f, 0.2f);
                        float target = energy * 1.5f + randomOffset;
                        _barTargets[i] = Mathf.Clamp(target, 0.2f, 1.0f);
                    }
                }
            }

            for (int i = 0; i < waveBars.Length; i++)
            {
                if (waveBars[i] == null) continue;
                _barCurrents[i] = Mathf.Lerp(_barCurrents[i], _barTargets[i], Time.deltaTime * 18f);
                waveBars[i].localScale = new Vector3(1f, _barCurrents[i], 1f);
            }
        }

        #region Active Remote Speakers List

        private void EnsureSpeakersContainer()
        {
            if (_speakersContainer != null) return;

            // Tự động tạo container đặt ngay trên đầu Panel VoiceChat hiện tại
            Transform parent = uiRoot != null ? uiRoot.transform.parent : transform;
            GameObject containerGO = new GameObject("ActiveSpeakers_Container");
            containerGO.transform.SetParent(parent, false);

            RectTransform rect = containerGO.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);

            // Đặt cao hơn panel local mic một chút
            Vector2 basePos = new Vector2(30f, 130f);
            if (uiRoot != null)
            {
                RectTransform rootRT = uiRoot.GetComponent<RectTransform>();
                if (rootRT != null)
                {
                    basePos = rootRT.anchoredPosition + new Vector2(0f, rootRT.sizeDelta.y + 12f);
                }
            }
            rect.anchoredPosition = basePos;
            rect.sizeDelta = new Vector2(240, 200);

            var vlg = containerGO.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.LowerLeft;
            vlg.spacing = 6f;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            _speakersContainer = containerGO.transform;
        }

        private void HandleAnyPlayerSpeakingChanged(VivoxVoiceManager vm, bool isSpeaking)
        {
            if (vm == null || vm == VivoxVoiceManager.LocalInstance) return;

            if (isSpeaking)
            {
                _speakerFadeTimers[vm] = 0.5f; // Giữ 0.5s sau khi ngưng nói
                ShowSpeakerBadge(vm);
            }
            else
            {
                if (!_speakerFadeTimers.ContainsKey(vm))
                {
                    _speakerFadeTimers[vm] = 0.35f;
                }
            }
        }

        private void UpdateActiveSpeakersList()
        {
            if (_speakersContainer == null || _speakerFadeTimers.Count == 0) return;

            _cachedSpeakerKeys.Clear();
            _cachedSpeakerKeys.AddRange(_speakerFadeTimers.Keys);
            _cachedToRemoveSpeakers.Clear();

            for (int i = 0; i < _cachedSpeakerKeys.Count; i++)
            {
                var vm = _cachedSpeakerKeys[i];
                if (vm == null)
                {
                    _cachedToRemoveSpeakers.Add(vm);
                    continue;
                }

                if (vm.IsSpeaking)
                {
                    _speakerFadeTimers[vm] = 0.5f;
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

            if (_cachedToRemoveSpeakers.Count > 0)
            {
                for (int i = 0; i < _cachedToRemoveSpeakers.Count; i++)
                {
                    var vm = _cachedToRemoveSpeakers[i];
                    _speakerFadeTimers.Remove(vm);
                    if (_speakerBadges.TryGetValue(vm, out var badge))
                    {
                        if (badge != null) Destroy(badge);
                        _speakerBadges.Remove(vm);
                    }
                }
            }
        }

        private void ShowSpeakerBadge(VivoxVoiceManager vm)
        {
            EnsureSpeakersContainer();

            if (_speakerBadges.TryGetValue(vm, out var badge) && badge != null)
            {
                badge.SetActive(true);
                return;
            }

            // Tạo badge hiển thị đồng đội đang nói
            GameObject badgeGO = new GameObject($"Speaker_{vm.SpeakerName}");
            badgeGO.transform.SetParent(_speakersContainer, false);

            RectTransform rt = badgeGO.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(210, 32);

            Image bg = badgeGO.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.08f, 0.16f, 0.88f);

            var outline = badgeGO.AddComponent<Outline>();
            outline.effectColor = new Color(colorActive.r, colorActive.g, colorActive.b, 0.8f);
            outline.effectDistance = new Vector2(1f, -1f);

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
            iconTxt.color = colorActive;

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
            nameTxt.text = string.IsNullOrEmpty(sName) ? "Đồng Đội" : sName;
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
