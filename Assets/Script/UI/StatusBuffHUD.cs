using UnityEngine;
using UnityEngine.UI;
using TMPro;
using OUTBREAK.Game;
using Outbreak.Inventory;

namespace Outbreak.UI
{
    /// <summary>
    /// UI Controller quản lý dải hiển thị Status Buff ngay dưới thanh Thể Lực (StaminaHUD).
    /// Hiển thị Icon + Radial Cooldown + Thời gian đếm ngược của các buff đang kích hoạt.
    /// Tự động căn chỉnh vị trí an toàn, không bao giờ che khuất bảng nhiệm vụ TaskListUI.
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
            LoadIcons();
            EnsureSlotReferences();
        }

        private void Start()
        {
            LoadIcons();
        }

        private void LoadIcons()
        {
            if (adrenalineIcon == null) adrenalineIcon = Resources.Load<Sprite>("UI/Adrenaline_Icon");
            if (glovesIcon == null)     glovesIcon     = Resources.Load<Sprite>("UI/Gloves_Icon");
            if (sedativeIcon == null)   sedativeIcon   = Resources.Load<Sprite>("UI/Sedative_Icon");
            if (maskIcon == null)       maskIcon       = Resources.Load<Sprite>("UI/Mask_Icon");

            // Fallback tìm từ ItemData nếu Resources chưa kịp nạp
            if (adrenalineIcon == null || glovesIcon == null || sedativeIcon == null)
            {
                var allItemDatas = Resources.FindObjectsOfTypeAll<ItemData>();
                foreach (var item in allItemDatas)
                {
                    if (item == null || item.icon == null) continue;
                    string id = item.itemId != null ? item.itemId.ToLower() : "";
                    if (adrenalineIcon == null && id.Contains("adrenaline")) adrenalineIcon = item.icon;
                    if (glovesIcon == null && id.Contains("glove")) glovesIcon = item.icon;
                    if (sedativeIcon == null && (id.Contains("sedative") || id.Contains("calm"))) sedativeIcon = item.icon;
                    if (maskIcon == null && id.Contains("mask")) maskIcon = item.icon;
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Tự động tìm hoặc gắn StatusBuffHUD ngay bên dưới chân StaminaHUD, giữ khoảng cách an toàn với TaskListUI.
        /// </summary>
        public static StatusBuffHUD EnsureInstance()
        {
            if (Instance != null) return Instance;

            Instance = Object.FindFirstObjectByType<StatusBuffHUD>();
            if (Instance != null) return Instance;

            // Tìm StaminaHUD trong Scene để đo vị trí an toàn
            StaminaHUD staminaHUD = Object.FindFirstObjectByType<StaminaHUD>();
            Transform parentTransform = null;
            Vector2 targetPos = new Vector2(30f, -98f);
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

                    // Đặt lùi xuống dưới đáy StaminaHUD vừa đủ 6px để chừa ít nhất 45px với TaskListUI ở -180
                    float stHeight = stRt.sizeDelta.y > 0 ? stRt.sizeDelta.y : 60f;
                    float offsetY = -(stHeight + 6f);
                    targetPos = new Vector2(stRt.anchoredPosition.x, stRt.anchoredPosition.y + offsetY);
                }
            }
            else
            {
                Canvas mainCanvas = Object.FindFirstObjectByType<Canvas>();
                if (mainCanvas != null) parentTransform = mainCanvas.transform;
            }

            if (parentTransform == null) return null;

            // Dựng GameObject StatusBuffHUD gọn gàng
            GameObject hudGO = new GameObject("StatusBuffHUD", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(StatusBuffHUD));
            hudGO.transform.SetParent(parentTransform, false);

            RectTransform rt = hudGO.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = targetPos;
            rt.sizeDelta = new Vector2(240f, 36f); // Chiều cao gọn 36px để không chạm bảng nhiệm vụ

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
                controller.buffSlots[i] = CreateBuffSlotSafe(hudGO.transform, $"Slot_Buff_{i}");
            }

            Instance = controller;
            controller.LoadIcons();
            return Instance;
        }

        private static StatusBuffSlotUI CreateBuffSlotSafe(Transform parent, string name)
        {
            // Slot Root (36x36 px)
            GameObject slotGO = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline), typeof(StatusBuffSlotUI));
            slotGO.transform.SetParent(parent, false);

            RectTransform slotRt = slotGO.GetComponent<RectTransform>();
            slotRt.sizeDelta = new Vector2(36f, 36f);

            // Nền đen xám #0D131D (TUYỆT ĐỐI KHÔNG DÙNG QUAD CYAN ĐẶC)
            Image bgImg = slotGO.GetComponent<Image>();
            bgImg.color = new Color(13f / 255f, 19f / 255f, 29f / 255f, 0.94f);

            // Viền Outline Cyan mỏng sắc nét
            Outline outline = slotGO.GetComponent<Outline>();
            outline.effectColor = new Color(0f / 255f, 229f / 255f, 255f / 255f, 0.85f);
            outline.effectDistance = new Vector2(1f, -1f);

            // Icon Image (26x26 px)
            GameObject iconGO = new GameObject("Img_Icon", typeof(RectTransform), typeof(Image));
            iconGO.transform.SetParent(slotGO.transform, false);
            RectTransform iconRt = iconGO.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(26f, 26f);
            Image icImg = iconGO.GetComponent<Image>();
            icImg.preserveAspect = true;

            // Radial Cooldown Overlay (Đổ mờ xoay tròn 360 độ)
            GameObject cdGO = new GameObject("CooldownOverlay", typeof(RectTransform), typeof(Image));
            cdGO.transform.SetParent(slotGO.transform, false);
            RectTransform cdRt = cdGO.GetComponent<RectTransform>();
            cdRt.anchorMin = Vector2.zero;
            cdRt.anchorMax = Vector2.one;
            cdRt.sizeDelta = Vector2.zero;
            Image cdImg = cdGO.GetComponent<Image>();
            cdImg.color = new Color(0f, 0f, 0f, 0.65f);
            cdImg.type = Image.Type.Filled;
            cdImg.fillMethod = Image.FillMethod.Radial360;
            cdImg.fillOrigin = (int)Image.Origin360.Top;
            cdImg.fillClockwise = true;
            cdImg.fillAmount = 0f;

            // Timer Text (TMP size 10, Bold, Vàng chanh #FACC15, Center)
            // Đồng thời dùng để hiển thị nhãn ngắn như "+30%" nằm gọn gàng bên trong ô slot
            GameObject txtTimerGO = new GameObject("Txt_Timer", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtTimerGO.transform.SetParent(slotGO.transform, false);
            RectTransform tRt = txtTimerGO.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.sizeDelta = Vector2.zero;
            TextMeshProUGUI timerTmp = txtTimerGO.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts/SVN-Avo Bold SDF");
            if (font != null) timerTmp.font = font;
            timerTmp.fontSize = 10;
            timerTmp.fontStyle = FontStyles.Bold;
            timerTmp.alignment = TextAlignmentOptions.Center;
            timerTmp.color = new Color(250f / 255f, 204f / 255f, 21f / 255f, 1f); // #FACC15
            timerTmp.enableWordWrapping = false;

            StatusBuffSlotUI slotUI = slotGO.GetComponent<StatusBuffSlotUI>();
            slotUI.InitReferences(icImg, cdImg, outline, timerTmp, null);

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
                    "30s"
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
                    "10s"
                );
                currentSlotIndex++;
            }

            // 3. Buff Găng Tay Tiệt Trùng (+30% Sửa máy - Hiển thị "+30%" ngay trong ô slot)
            bool hasGloves = s_localGlovesEquipped || (_localPlayerState != null && _localPlayerState.HasGlovesEquipped);
            if (hasGloves && currentSlotIndex < buffSlots.Length)
            {
                buffSlots[currentSlotIndex].SetBuff(
                    glovesIcon,
                    0f,
                    0f,
                    "+30%"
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
                    "KHÁNG"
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
                    "KHÁNG"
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

            _findPlayerTimer += Time.deltaTime;
            if (_findPlayerTimer < 0.5f) return;
            _findPlayerTimer = 0f;

            var allPlayers = Object.FindObjectsByType<PlayerState>(FindObjectsSortMode.None);
            foreach (var p in allPlayers)
            {
                if (p != null && p.Object != null && p.Object.IsValid && p.Object.HasInputAuthority)
                {
                    _localPlayerState = p;
                    _localStatusManager = p.GetComponent<PlayerStatusManager>();
                    break;
                }
            }
        }
    }
}
