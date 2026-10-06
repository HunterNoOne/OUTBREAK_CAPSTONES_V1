using UnityEngine;
using UnityEngine.UI;
using TMPro;
using OUTBREAK.Game;

namespace Outbreak.UI
{
    /// <summary>
    /// UI Controller quản lý dải hiển thị Status Buff ngay dưới thanh Thể Lực (StaminaHUD).
    /// Hiển thị Icon + Radial Cooldown + Thời gian đếm ngược của các buff đang kích hoạt.
    /// Tự động bám ngay dưới chân StaminaHUD.
    /// </summary>
    public class StatusBuffHUD : MonoBehaviour
    {
        public static StatusBuffHUD Instance { get; private set; }

        [Header("Dải Buff Slots (Kéo từ Inspector hoặc tự gắn)")]
        [SerializeField] private StatusBuffSlotUI[] buffSlots;

        [Header("Buff Icons (Kéo Sprite tương ứng)")]
        [SerializeField] private Sprite adrenalineIcon;
        [SerializeField] private Sprite sedativeIcon;
        [SerializeField] private Sprite glovesIcon;
        [SerializeField] private Sprite maskIcon;
        [SerializeField] private Sprite immunityIcon;

        private PlayerState _localPlayerState;
        private PlayerStatusManager _localStatusManager;
        private float _findPlayerTimer = 0f;

        // Bộ đếm cục bộ tức thì khi dùng item (Client-side immediate feedback)
        private static float s_localAdrenalineTimer = 0f;
        private static bool s_localGlovesEquipped = false;
        private static float s_localSedativeTimer = 0f;
        private static bool s_localMaskEquipped = false;

        public static void TriggerAdrenalineBuff(float duration = 10f)
        {
            s_localAdrenalineTimer = duration;
            EnsureInstance();
        }

        public static void TriggerGlovesBuff()
        {
            s_localGlovesEquipped = true;
            EnsureInstance();
        }

        public static void TriggerSedativeBuff(float duration = 30f)
        {
            s_localSedativeTimer = duration;
            EnsureInstance();
        }

        public static void TriggerMaskBuff()
        {
            s_localMaskEquipped = true;
            EnsureInstance();
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            EnsureSlotReferences();
        }

        private void Start()
        {
            if (adrenalineIcon == null) adrenalineIcon = Resources.Load<Sprite>("UI/Adrenaline_Icon");
            if (glovesIcon == null)     glovesIcon     = Resources.Load<Sprite>("UI/Gloves_Icon");
            if (sedativeIcon == null)   sedativeIcon   = Resources.Load<Sprite>("UI/Sedative_Icon");
            if (maskIcon == null)       maskIcon       = Resources.Load<Sprite>("UI/Mask_Icon");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Tự động tìm hoặc gắn StatusBuffHUD ngay bên dưới chân StaminaHUD.
        /// </summary>
        public static StatusBuffHUD EnsureInstance()
        {
            if (Instance != null) return Instance;

            Instance = Object.FindFirstObjectByType<StatusBuffHUD>();
            if (Instance != null) return Instance;

            // Tìm StaminaHUD trong Scene để gắn ngay bên dưới
            StaminaHUD staminaHUD = Object.FindFirstObjectByType<StaminaHUD>();
            Transform parentTransform = null;
            Vector2 targetPos = new Vector2(32f, -115f);
            Vector2 anchorMin = new Vector2(0f, 1f);
            Vector2 anchorMax = new Vector2(0f, 1f);
            Vector2 pivot = new Vector2(0f, 1f);

            if (staminaHUD != null)
            {
                parentTransform = staminaHUD.transform.parent != null ? staminaHUD.transform.parent : staminaHUD.transform;
                RectTransform stRt = staminaHUD.GetComponent<RectTransform>();
                if (stRt != null)
                {
                    anchorMin = stRt.anchorMin;
                    anchorMax = stRt.anchorMax;
                    pivot = stRt.pivot;
                    // Đặt lùi xuống dưới đáy của StaminaHUD
                    float offsetY = stRt.pivot.y == 0 ? -50f : -(stRt.sizeDelta.y + 12f);
                    targetPos = new Vector2(stRt.anchoredPosition.x, stRt.anchoredPosition.y + offsetY);
                }
            }
            else
            {
                Canvas mainCanvas = Object.FindFirstObjectByType<Canvas>();
                if (mainCanvas != null) parentTransform = mainCanvas.transform;
            }

            if (parentTransform == null) return null;

            // Thử tải từ Resources
            GameObject prefab = Resources.Load<GameObject>("UI/StatusBuffHUD");
            if (prefab != null)
            {
                GameObject instanceObj = Object.Instantiate(prefab, parentTransform, false);
                instanceObj.name = "StatusBuffHUD";
                Instance = instanceObj.GetComponent<StatusBuffHUD>();
                return Instance;
            }

            // Fallback tự dựng GameObject StatusBuffHUD
            GameObject hudGO = new GameObject("StatusBuffHUD", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(StatusBuffHUD));
            hudGO.transform.SetParent(parentTransform, false);

            RectTransform rt = hudGO.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = targetPos;
            rt.sizeDelta = new Vector2(260f, 44f);

            HorizontalLayoutGroup hlg = hudGO.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.childAlignment = TextAnchor.MiddleLeft;

            StatusBuffHUD controller = hudGO.GetComponent<StatusBuffHUD>();
            controller.buffSlots = new StatusBuffSlotUI[5];
            for (int i = 0; i < 5; i++)
            {
                controller.buffSlots[i] = CreateBuffSlotFallback(hudGO.transform, $"Slot_Buff_{i}");
            }

            Instance = controller;
            return Instance;
        }

        private static StatusBuffSlotUI CreateBuffSlotFallback(Transform parent, string name)
        {
            GameObject slotGO = new GameObject(name, typeof(RectTransform), typeof(StatusBuffSlotUI));
            slotGO.transform.SetParent(parent, false);

            RectTransform slotRt = slotGO.GetComponent<RectTransform>();
            slotRt.sizeDelta = new Vector2(40f, 40f);

            // Background
            GameObject bgGO = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGO.transform.SetParent(slotGO.transform, false);
            RectTransform bgRt = bgGO.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.sizeDelta = Vector2.zero;
            Image bgImg = bgGO.GetComponent<Image>();
            bgImg.color = new Color(11f / 255f, 15f / 255f, 25f / 255f, 0.9f);

            // Icon Image
            GameObject iconGO = new GameObject("Img_Icon", typeof(RectTransform), typeof(Image));
            iconGO.transform.SetParent(slotGO.transform, false);
            RectTransform iconRt = iconGO.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(28f, 28f);
            Image icImg = iconGO.GetComponent<Image>();
            icImg.preserveAspect = true;

            // Radial Cooldown Overlay
            GameObject cdGO = new GameObject("CooldownOverlay", typeof(RectTransform), typeof(Image));
            cdGO.transform.SetParent(slotGO.transform, false);
            RectTransform cdRt = cdGO.GetComponent<RectTransform>();
            cdRt.anchorMin = Vector2.zero;
            cdRt.anchorMax = Vector2.one;
            cdRt.sizeDelta = Vector2.zero;
            Image cdImg = cdGO.GetComponent<Image>();
            cdImg.color = new Color(0f, 0f, 0f, 0.7f);
            cdImg.type = Image.Type.Filled;
            cdImg.fillMethod = Image.FillMethod.Radial360;
            cdImg.fillOrigin = (int)Image.Origin360.Top;
            cdImg.fillClockwise = true;
            cdImg.fillAmount = 0f;

            // Border Cyan
            GameObject borderGO = new GameObject("Border", typeof(RectTransform), typeof(Image));
            borderGO.transform.SetParent(slotGO.transform, false);
            RectTransform bRt = borderGO.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero;
            bRt.anchorMax = Vector2.one;
            bRt.sizeDelta = Vector2.zero;
            Image bImg = borderGO.GetComponent<Image>();
            bImg.color = new Color(0f, 0.96f, 1f, 0.8f);

            // Timer Text
            GameObject txtTimerGO = new GameObject("Txt_Timer", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtTimerGO.transform.SetParent(slotGO.transform, false);
            RectTransform tRt = txtTimerGO.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.sizeDelta = Vector2.zero;
            TextMeshProUGUI timerTmp = txtTimerGO.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts/SVN-Avo Bold SDF");
            if (font != null) timerTmp.font = font;
            timerTmp.fontSize = 11;
            timerTmp.alignment = TextAlignmentOptions.Center;
            timerTmp.color = Color.white;
            timerTmp.enableWordWrapping = false;

            // Label Text
            GameObject txtLabelGO = new GameObject("Txt_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtLabelGO.transform.SetParent(slotGO.transform, false);
            RectTransform lRt = txtLabelGO.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 0f);
            lRt.anchorMax = new Vector2(1f, 0f);
            lRt.pivot = new Vector2(0.5f, 0f);
            lRt.anchoredPosition = new Vector2(0f, -14f);
            lRt.sizeDelta = new Vector2(0f, 14f);
            TextMeshProUGUI labelTmp = txtLabelGO.GetComponent<TextMeshProUGUI>();
            if (font != null) labelTmp.font = font;
            labelTmp.fontSize = 9;
            labelTmp.alignment = TextAlignmentOptions.Center;
            labelTmp.color = new Color(0f, 0.96f, 1f, 1f);

            StatusBuffSlotUI slotUI = slotGO.GetComponent<StatusBuffSlotUI>();
            slotUI.InitReferences(icImg, cdImg, bImg, timerTmp, labelTmp);

            slotGO.SetActive(false);
            return slotUI;
        }

        private void EnsureSlotReferences()
        {
            if (buffSlots == null || buffSlots.Length == 0)
            {
                buffSlots = GetComponentsInChildren<StatusBuffSlotUI>(true);
            }
        }

        private void Update()
        {
            // Cập nhật bộ đếm local
            if (s_localAdrenalineTimer > 0f) s_localAdrenalineTimer -= Time.deltaTime;
            if (s_localSedativeTimer > 0f) s_localSedativeTimer -= Time.deltaTime;

            EnsureLocalPlayerReference();

            if (buffSlots == null || buffSlots.Length == 0)
            {
                EnsureSlotReferences();
                if (buffSlots == null || buffSlots.Length == 0) return;
            }

            int currentSlotIndex = 0;

            // 1. Buff Thuốc An Thần (Sedative / Calm)
            float calmRemaining = s_localSedativeTimer > 0f ? s_localSedativeTimer : (_localPlayerState != null ? _localPlayerState.CalmTimer : 0f);
            if (calmRemaining > 0f && currentSlotIndex < buffSlots.Length)
            {
                buffSlots[currentSlotIndex].SetBuff(
                    sedativeIcon,
                    calmRemaining,
                    30f,
                    "AN THẦN"
                );
                currentSlotIndex++;
            }

            // 2. Buff Adrenaline Rush
            bool hasNetAdrenaline = _localStatusManager != null && _localStatusManager.HasStatusId("adrenaline");
            float adrRemaining = s_localAdrenalineTimer > 0f ? s_localAdrenalineTimer : (hasNetAdrenaline ? 10f : 0f);
            if (adrRemaining > 0f && currentSlotIndex < buffSlots.Length)
            {
                buffSlots[currentSlotIndex].SetBuff(
                    adrenalineIcon,
                    adrRemaining,
                    10f,
                    "HỒI LỰC"
                );
                currentSlotIndex++;
            }

            // 3. Buff Găng Tay Tiệt Trùng (+30% Sửa máy)
            bool hasGloves = s_localGlovesEquipped || (_localPlayerState != null && _localPlayerState.HasGlovesEquipped);
            if (hasGloves && currentSlotIndex < buffSlots.Length)
            {
                buffSlots[currentSlotIndex].SetBuff(
                    glovesIcon,
                    0f,
                    0f,
                    "+30% SỬA"
                );
                currentSlotIndex++;
            }

            // 4. Buff Khẩu Trang Y Tế (Bảo hộ)
            bool hasMask = s_localMaskEquipped || (_localPlayerState != null && _localPlayerState.HasMaskEquipped);
            if (hasMask && currentSlotIndex < buffSlots.Length)
            {
                buffSlots[currentSlotIndex].SetBuff(
                    maskIcon,
                    0f,
                    0f,
                    "BẢO HỘ"
                );
                currentSlotIndex++;
            }

            // 5. Buff Đề Kháng
            if (_localStatusManager != null && _localStatusManager.HasStatusId("immunity") && currentSlotIndex < buffSlots.Length)
            {
                buffSlots[currentSlotIndex].SetBuff(
                    immunityIcon,
                    0f,
                    0f,
                    "ĐỀ KHÁNG"
                );
                currentSlotIndex++;
            }

            // Ẩn tất cả các slot còn lại không dùng đến
            for (int i = currentSlotIndex; i < buffSlots.Length; i++)
            {
                if (buffSlots[i] != null)
                {
                    buffSlots[i].Hide();
                }
            }
        }

        private void EnsureLocalPlayerReference()
        {
            if (_localPlayerState != null && _localPlayerState.Object != null && _localPlayerState.Object.IsValid)
                return;

            _findPlayerTimer -= Time.deltaTime;
            if (_findPlayerTimer > 0f) return;
            _findPlayerTimer = 0.5f;

            var controllers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
            foreach (var pc in controllers)
            {
                if (pc != null && (pc.HasInputAuthority || controllers.Length == 1))
                {
                    _localPlayerState = pc.GetComponent<PlayerState>();
                    if (_localPlayerState != null)
                    {
                        _localStatusManager = _localPlayerState.GetComponent<PlayerStatusManager>();
                        return;
                    }
                }
            }

            var states = FindObjectsByType<PlayerState>(FindObjectsSortMode.None);
            foreach (var ps in states)
            {
                if (ps != null && (ps.HasInputAuthority || (ps.Object != null && ps.Object.HasInputAuthority) || states.Length == 1))
                {
                    _localPlayerState = ps;
                    _localStatusManager = ps.GetComponent<PlayerStatusManager>();
                    return;
                }
            }
        }

        private void HideAllSlots()
        {
            if (buffSlots == null) return;
            for (int i = 0; i < buffSlots.Length; i++)
            {
                if (buffSlots[i] != null) buffSlots[i].Hide();
            }
        }
    }
}
