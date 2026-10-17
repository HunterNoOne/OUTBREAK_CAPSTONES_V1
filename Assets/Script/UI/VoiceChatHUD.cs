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
        [SerializeField] private Color colorActive   = new Color(0.09f, 0.87f, 0.59f, 1f);
        [SerializeField] private Color colorInactive = new Color(0.6f,  0.6f,  0.6f,  0.5f);
        [SerializeField] private Color colorInfected = new Color(1.0f,  0.25f, 0.25f, 1f);
        [SerializeField] private Color bgActive      = new Color(0.05f, 0.08f, 0.18f, 0.92f);
        [SerializeField] private Color bgInactive    = new Color(0.05f, 0.08f, 0.18f, 0.5f);

        // ── Active Speakers Container ─────────────────────────────────────────
        private Transform _speakersContainer;
        private readonly Dictionary<VivoxVoiceManager, GameObject> _speakerBadges = new Dictionary<VivoxVoiceManager, GameObject>();
        private readonly Dictionary<VivoxVoiceManager, float> _speakerFadeTimers = new Dictionary<VivoxVoiceManager, float>();

        // ── State ────────────────────────────────────────────────────────────
        private bool    _isTalking  = false;
        private float   _pulseTimer = 0f;
        private float[] _barTargets  = { 0.15f, 0.15f, 0.15f, 0.15f, 0.15f };
        private float[] _barCurrents = { 0.15f, 0.15f, 0.15f, 0.15f, 0.15f };

        private void Awake()
        {
            VivoxVoiceManager.OnLocalPlayerSpawnStateChanged += SetVisibility;
            VivoxVoiceManager.OnAnyPlayerSpeakingChanged += HandleAnyPlayerSpeakingChanged;
            VivoxVoiceManager.OnMicModeChanged += HandleMicModeChanged;
        }

        private void OnDestroy()
        {
            VivoxVoiceManager.OnLocalPlayerSpawnStateChanged -= SetVisibility;
            VivoxVoiceManager.OnAnyPlayerSpeakingChanged -= HandleAnyPlayerSpeakingChanged;
            VivoxVoiceManager.OnMicModeChanged -= HandleMicModeChanged;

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

            if (micIcon != null)
                micIcon.color = talking ? colorActive : colorInactive;

            if (panelBackground != null)
                panelBackground.color = talking ? bgActive : bgInactive;

            if (statusText != null)
            {
                var vm = VivoxVoiceManager.LocalInstance;
                var mode = vm != null ? vm.CurrentMicMode : VivoxVoiceManager.MicMode.PushToTalk;

                switch (mode)
                {
                    case VivoxVoiceManager.MicMode.PushToTalk:
                        statusText.text = talking ? "Đang nói..." : $"Giữ [{pushToTalkKey}] để nói";
                        break;
                    case VivoxVoiceManager.MicMode.Toggle:
                        statusText.text = talking ? $"Mic BẬT [{pushToTalkKey} tắt]" : $"Mic TẮT [{pushToTalkKey} bật]";
                        break;
                    case VivoxVoiceManager.MicMode.VoiceActivity:
                        statusText.text = talking ? "Đang nói..." : "Mic Tự Động (Voice)";
                        break;
                }
            }

            // Reset sóng về thấp khi không nói
            if (!talking)
            {
                for (int i = 0; i < waveBars.Length; i++)
                {
                    _barTargets[i]  = 0.15f;
                    _barCurrents[i] = 0.15f;
                    if (waveBars[i] != null)
                        waveBars[i].localScale = new Vector3(1f, 0.15f, 1f);
                }
            }
        }

        private void HandleMicModeChanged(VivoxVoiceManager.MicMode newMode)
        {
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
            if (_speakersContainer == null) return;

            List<VivoxVoiceManager> toRemove = null;

            var keys = new List<VivoxVoiceManager>(_speakerFadeTimers.Keys);
            foreach (var vm in keys)
            {
                if (vm == null)
                {
                    if (toRemove == null) toRemove = new List<VivoxVoiceManager>();
                    toRemove.Add(vm);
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
                        if (toRemove == null) toRemove = new List<VivoxVoiceManager>();
                        toRemove.Add(vm);
                    }
                }
            }

            if (toRemove != null)
            {
                foreach (var vm in toRemove)
                {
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
