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

        [Header("Color Styling")]
        [SerializeField] private Color colorReadyCyan = new Color(0.0f, 0.96f, 1.0f, 1.0f);   // #00F5FF
        [SerializeField] private Color colorEmptyRed  = new Color(1.0f, 0.28f, 0.34f, 1.0f);  // #FF4757
        [SerializeField] private Color colorReserve   = new Color(0.75f, 0.85f, 0.92f, 0.9f); // #C0D8EB

        private InventoryManager _cachedInventory;
        private int _lastChamber = -1;
        private int _lastReserve = -1;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            AutoBind();
            if (canvasGroup != null) canvasGroup.alpha = 0f;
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
            // Kiểm tra và bảo đảm chỉ đọc từ Local Player có quyền InputAuthority
            if (_cachedInventory == null || !_cachedInventory.isActiveAndEnabled || (_cachedInventory.Object != null && _cachedInventory.Object.IsValid && !_cachedInventory.HasInputAuthority))
            {
                _cachedInventory = FindLocalInventory();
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
            int reserveCount = _cachedInventory.CountItem("item_battery");

            if (inChamber != _lastChamber || reserveCount != _lastReserve)
            {
                _lastChamber = inChamber;
                _lastReserve = reserveCount;
                UpdateDisplay(inChamber, reserveCount);
            }
        }

        private void UpdateDisplay(int inChamber, int reserveCount)
        {
            if (txtChamber != null)
            {
                txtChamber.text = inChamber.ToString();
                txtChamber.color = inChamber > 0 ? colorReadyCyan : colorEmptyRed;
            }

            if (txtReserve != null)
            {
                txtReserve.text = $"/ {reserveCount} PIN";
                txtReserve.color = reserveCount > 0 ? colorReserve : colorEmptyRed;
            }

            if (txtHint != null)
            {
                if (inChamber > 0)
                {
                    txtHint.text = "<color=#00F5FF>[Chuột Trái] Bắn Stun (4s)</color> • <color=#FFA526>[R] Nạp Pin</color>";
                }
                else if (reserveCount > 0)
                {
                    txtHint.text = "<color=#FF4757>HẾT PIN</color> • <color=#FFA526>[R] Nạp Pin</color>";
                }
                else
                {
                    txtHint.text = "<color=#FF4757>HẾT PIN TRONG TÚI ĐỒ</color>";
                }
            }
        }

        private void SetVisible(bool visible)
        {
            if (canvasGroup == null) return;
            float targetAlpha = visible ? 1f : 0f;
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, Time.deltaTime * 6f);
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
