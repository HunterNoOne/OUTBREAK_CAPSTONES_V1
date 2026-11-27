using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Fusion;
using Outbreak.Inventory;

namespace Outbreak.UI
{
    /// <summary>
    /// UI hiển thị lượng Pin của Súng Điện Tê Liệt (Electric Pistol Ammo HUD).
    /// Thiết kế chuẩn Inspector-driven (100% Prefab UI, cấm sinh code runtime).
    /// Bạn có thể mở Prefab hoặc Hierarchy kéo thả vị trí, đổi màu sắc, font chữ tùy ý trong Inspector.
    /// Tự động hiển thị khi cầm súng trên tay và tự động ẩn khi cất súng.
    /// </summary>
    public class ElectricPistolAmmoHUD : MonoBehaviour
    {
        public static ElectricPistolAmmoHUD Instance { get; private set; }

        [Header("Root & Panels (Kéo thả trong Inspector)")]
        [Tooltip("CanvasGroup điều khiển độ mờ / ẩn hiện HUD")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Tooltip("RectTransform gốc của HUD widget")]
        [SerializeField] private RectTransform containerRect;

        [Header("Text & Visual Elements (Kéo thả trong Inspector)")]
        [Tooltip("Text hiển thị số đạn trong buồng (1 hoặc 0)")]
        [SerializeField] private TextMeshProUGUI txtChamber;

        [Tooltip("Text hiển thị số pin dự trữ trong túi đồ (/ X PIN)")]
        [SerializeField] private TextMeshProUGUI txtReserve;

        [Tooltip("Text tiêu đề widget")]
        [SerializeField] private TextMeshProUGUI txtTitle;

        [Tooltip("Text hướng dẫn phím bấm [Chuột Trái] / [R]")]
        [SerializeField] private TextMeshProUGUI txtHint;

        [Tooltip("Hình ảnh viền sáng Glow (nếu có)")]
        [SerializeField] private Image imgBorderGlow;

        [Tooltip("Viền Outline của khung nền (CardBackground) để đổi màu Xanh (còn pin) / Đỏ (hết pin)")]
        [SerializeField] private Outline cardOutline;

        [Header("Color Styling (Chỉnh tay trong Inspector)")]
        [SerializeField] private Color colorReadyCyan   = new Color(0.145f, 0.851f, 0.804f, 1.0f);  // #25D9CD (Accent Active)
        [SerializeField] private Color colorBorderGreen = new Color(0.145f, 0.851f, 0.804f, 1.0f);  // #25D9CD (Viền Xanh Cyan dịu = Còn pin)
        [SerializeField] private Color colorEmptyRed    = new Color(0.878f, 0.337f, 0.337f, 1.0f);  // #E05656 (Viền Đỏ thẫm = Hết pin)
        [SerializeField] private Color colorReserve     = new Color(0.518f, 0.573f, 0.651f, 1.0f);  // #8492A6 (Text Secondary)

        private InventoryManager _cachedInventory;
        private int _lastChamber = -1;
        private int _lastReserve = -1;
        private float _nextInventorySearchTime = 0f;
        private float _nextBatteryCountTime = 0f;
        private int _cachedBatteryCount = 0;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            AutoBind();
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
            AutoBind();
        }

        /// <summary>
        /// Tự động tìm các component con nếu chưa kéo thả trong Inspector
        /// </summary>
        public void AutoBind()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (containerRect == null) containerRect = GetComponent<RectTransform>();

            if (txtTitle == null)
            {
                var t = transform.Find("Txt_Title");
                if (t != null) txtTitle = t.GetComponent<TextMeshProUGUI>();
            }

            if (txtChamber == null)
            {
                var t = transform.Find("ContentContainer/Txt_Chamber") ?? transform.Find("Txt_Chamber");
                if (t != null) txtChamber = t.GetComponent<TextMeshProUGUI>();
            }

            if (txtReserve == null)
            {
                var t = transform.Find("ContentContainer/Txt_Reserve") ?? transform.Find("Txt_Reserve");
                if (t != null) txtReserve = t.GetComponent<TextMeshProUGUI>();
            }

            if (txtHint == null)
            {
                var t = transform.Find("Txt_Hint");
                if (t != null) txtHint = t.GetComponent<TextMeshProUGUI>();
            }

            if (imgBorderGlow == null)
            {
                var t = transform.Find("BorderGlow");
                if (t != null) imgBorderGlow = t.GetComponent<Image>();
            }

            if (cardOutline == null)
            {
                var bg = transform.Find("CardBackground");
                if (bg != null) cardOutline = bg.GetComponent<Outline>();
                if (cardOutline == null) cardOutline = GetComponentInChildren<Outline>(true);
            }

            // Đồng bộ nền kính mờ #0B1118 (Alpha 80%)
            var bgImg = transform.Find("CardBackground")?.GetComponent<Image>();
            if (bgImg != null)
            {
                bgImg.color = new Color(0.043f, 0.067f, 0.094f, 0.80f); // #0B1118 (80%)
                bgImg.raycastTarget = false;
            }

            // Tắt RaycastTarget trên các thành phần tĩnh để tối ưu FPS
            if (txtTitle != null) txtTitle.raycastTarget = false;
            if (txtChamber != null) txtChamber.raycastTarget = false;
            if (txtReserve != null) txtReserve.raycastTarget = false;
            if (txtHint != null) txtHint.raycastTarget = false;
            if (imgBorderGlow != null) imgBorderGlow.raycastTarget = false;
        }

        /// <summary>
        /// Gán trực tiếp InventoryManager của Local Player (được gọi từ PlayerController.HUD.cs khi có InputAuthority)
        /// </summary>
        public void BindLocalInventory(InventoryManager inv)
        {
            if (inv != null && inv.Object != null && inv.Object.IsValid && inv.HasInputAuthority)
            {
                _cachedInventory = inv;
                _lastChamber = -999;
                _lastReserve = -999;
            }
        }

        private void Update()
        {
            // Kiểm tra và bảo đảm chỉ đọc từ Local Player có quyền InputAuthority (Throttled 0.5s để tối ưu FPS)
            if (_cachedInventory == null || !_cachedInventory.isActiveAndEnabled || (_cachedInventory.Object != null && _cachedInventory.Object.IsValid && !_cachedInventory.HasInputAuthority))
            {
                if (Time.unscaledTime >= _nextInventorySearchTime)
                {
                    _nextInventorySearchTime = Time.unscaledTime + 0.5f;
                    _cachedInventory = FindLocalInventory();
                }

                if (_cachedInventory == null)
                {
                    SetVisible(false);
                    return;
                }
            }

            int selectedSlot = _cachedInventory.SelectedSlotIndex;
            if (selectedSlot < 0 || selectedSlot >= InventoryManager.INVENTORY_SIZE)
            {
                SetVisible(false);
                return;
            }

            var item = _cachedInventory.Items[selectedSlot];
            if (item.IsEmpty || !string.Equals(item.ItemId.ToString(), "item_electric_pistol", System.StringComparison.OrdinalIgnoreCase))
            {
                SetVisible(false);
                return;
            }

            // Đang cầm Súng Điện -> Bật hiển thị HUD
            SetVisible(true);

            int inChamber = item.Durability >= 0.5f ? 1 : 0;
            if (Time.unscaledTime >= _nextBatteryCountTime || inChamber != _lastChamber)
            {
                _nextBatteryCountTime = Time.unscaledTime + 0.25f;
                _cachedBatteryCount = _cachedInventory.CountItem("item_battery");
            }

            if (inChamber != _lastChamber || _cachedBatteryCount != _lastReserve)
            {
                _lastChamber = inChamber;
                _lastReserve = _cachedBatteryCount;
                UpdateDisplay(inChamber, _cachedBatteryCount);
            }
        }

        private void UpdateDisplay(int inChamber, int reserveCount)
        {
            bool hasPower = inChamber > 0;
            Color statusBorderColor = hasPower ? colorBorderGreen : colorEmptyRed;

            // Đổi màu viền 1px XANH (#25D9CD) / ĐỎ (#E05656) trực quan
            if (cardOutline != null)
            {
                cardOutline.effectColor = statusBorderColor;
                cardOutline.effectDistance = new Vector2(1f, -1f);
            }

            if (imgBorderGlow != null)
            {
                imgBorderGlow.color = statusBorderColor;
            }

            if (txtTitle != null)
            {
                txtTitle.color = new Color(0.863f, 0.898f, 0.922f, 1.0f); // #DCE5EB
            }

            if (txtChamber != null)
            {
                txtChamber.text = inChamber.ToString();
                txtChamber.color = hasPower ? colorBorderGreen : colorEmptyRed;
            }

            if (txtReserve != null)
            {
                txtReserve.text = $"/ {reserveCount} BATTERY";
                txtReserve.color = reserveCount > 0 ? colorReserve : colorEmptyRed;
            }

            if (txtHint != null)
            {
                if (hasPower)
                {
                    txtHint.text = "<color=#25D9CD>[LEFT MOUSE] Shoot Stun</color>  <color=#8492A6>•  [R] Reload</color>";
                }
                else if (reserveCount > 0)
                {
                    txtHint.text = "<color=#E05656>OUT OF BATTERY</color>  <color=#DAB64F>•  [R] Reload Battery</color>";
                }
                else
                {
                    txtHint.text = "<color=#E05656>OUT OF BATTERY IN INVENTORY</color>";
                }
            }
        }

        private void SetVisible(bool visible)
        {
            if (canvasGroup == null) return;
            float targetAlpha = visible ? 1f : 0f;
            if (Mathf.Approximately(canvasGroup.alpha, targetAlpha)) return;

            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, Time.unscaledDeltaTime * 8f);
            if (Mathf.Abs(canvasGroup.alpha - targetAlpha) < 0.01f)
            {
                canvasGroup.alpha = targetAlpha;
            }
        }

        private InventoryManager FindLocalInventory()
        {
            var runner = Object.FindFirstObjectByType<NetworkRunner>();
            InventoryManager[] all = Object.FindObjectsByType<InventoryManager>(FindObjectsSortMode.None);
            foreach (var inv in all)
            {
                if (inv == null || !inv.isActiveAndEnabled) continue;
                if (inv.Object != null && inv.Object.IsValid)
                {
                    if (inv.HasInputAuthority) return inv;
                }
                else if (runner == null || !runner.IsRunning)
                {
                    // Chế độ Offline / Test trong Scene
                    return inv;
                }
            }

            // Tuyệt đối không fallback về all[0] để tránh bind nhầm sang Player khác
            return null;
        }
    }
}
