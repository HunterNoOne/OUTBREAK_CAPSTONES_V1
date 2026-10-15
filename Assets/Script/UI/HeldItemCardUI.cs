using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Fusion;
using Outbreak.Inventory;
using OUTBREAK.Game;

namespace Outbreak.UI
{
    /// <summary>
    /// Quản lý HUD Card thông tin vật phẩm đang cầm trên tay (Bottom-Center Held Item Card).
    /// Thiết kế chuẩn Clean Code, liên kết qua Inspector (100% Canvas Prefab, không sinh runtime code).
    /// Hiển thị liên tục (Persistent Display) chừng nào Local Player (Survivor / DCA) đang chọn slot có item.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class HeldItemCardUI : MonoBehaviour
    {
        public static HeldItemCardUI Instance { get; private set; }

        [Header("Root & Panels")]
        [Tooltip("CanvasGroup điều khiển bật/tắt Card")]
        [SerializeField] private CanvasGroup cardCanvasGroup;

        [Tooltip("RectTransform gốc của Card (Anchor Bottom-Center)")]
        [SerializeField] private RectTransform cardRectTransform;

        [Header("UI Visual Elements")]
        [Tooltip("Image hiển thị Icon lớn của vật phẩm")]
        [SerializeField] private Image imgItemIcon;

        [Tooltip("Text tên vật phẩm in đậm")]
        [SerializeField] private TextMeshProUGUI txtItemName;

        [Tooltip("Text hướng dẫn phím bấm [F] / [Chuột Trái]")]
        [SerializeField] private TextMeshProUGUI txtItemUsageHint;

        [Tooltip("Text mô tả chi tiết chức năng vật phẩm")]
        [SerializeField] private TextMeshProUGUI txtItemFunction;

        [Header("Hint Styling Colors")]
        [SerializeField] private Color colorHintWeapon = new Color(1f, 0.65f, 0.05f); // Vàng Cam #FFA500
        [SerializeField] private Color colorHintAction = new Color(0f, 1f, 0.64f);    // Xanh Neon #00FFA3
        [SerializeField] private Color colorHintTool   = new Color(0.2f, 0.8f, 1f);   // Xanh Cyan #33CCFF
        [SerializeField] private Color colorHintNotice = new Color(0.9f, 0.85f, 0.4f); // Vàng nhạt

        // Cache trạng thái
        private InventoryManager _localInventory;
        private int _lastSlotIndex = -999;
        private string _lastItemId = "___UNINITIALIZED___";

        private void Awake()
        {
            if (Instance == null) Instance = this;
            AutoBindComponents();
            HideCard();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Reset()
        {
            AutoBindComponents();
        }

        /// <summary>
        /// Tự động tìm và liên kết các child component theo đúng cấu trúc Hierarchy nếu chưa gán trong Inspector
        /// </summary>
        public void AutoBindComponents()
        {
            if (cardCanvasGroup == null) cardCanvasGroup = GetComponent<CanvasGroup>();
            if (cardRectTransform == null) cardRectTransform = GetComponent<RectTransform>();

            if (imgItemIcon == null)
            {
                var iconTr = transform.Find("ContentContainer/Img_ItemIcon");
                if (iconTr != null) imgItemIcon = iconTr.GetComponent<Image>();
            }

            if (txtItemName == null)
            {
                var nameTr = transform.Find("ContentContainer/TextContainer/Txt_ItemName");
                if (nameTr != null) txtItemName = nameTr.GetComponent<TextMeshProUGUI>();
            }

            if (txtItemUsageHint == null)
            {
                var hintTr = transform.Find("ContentContainer/TextContainer/Txt_ItemUsageHint");
                if (hintTr != null) txtItemUsageHint = hintTr.GetComponent<TextMeshProUGUI>();
            }

            if (txtItemFunction == null)
            {
                var funcTr = transform.Find("ContentContainer/TextContainer/Txt_ItemFunction");
                if (funcTr != null) txtItemFunction = funcTr.GetComponent<TextMeshProUGUI>();
            }
        }

        /// <summary>
        /// Gán trực tiếp InventoryManager của Local Player (được gọi từ PlayerController.HUD.cs khi có InputAuthority)
        /// </summary>
        public void BindLocalInventory(InventoryManager inv)
        {
            if (inv != null && inv.Object != null && inv.Object.IsValid && inv.HasInputAuthority)
            {
                _localInventory = inv;
                _lastSlotIndex = -999;
                _lastItemId = "___RESET___";
            }
        }

        private void LateUpdate()
        {
            UpdateHeldItemCard();
        }

        /// <summary>
        /// Kiểm tra và cập nhật HUD Card theo slot đang chọn của Local Player
        /// </summary>
        private void UpdateHeldItemCard()
        {
            // 1. Tìm hoặc kiểm tra quyền InputAuthority của InventoryManager
            if (_localInventory == null || !_localInventory.IsNetworkReady || (_localInventory.Object != null && _localInventory.Object.IsValid && !_localInventory.HasInputAuthority))
            {
                _localInventory = FindLocalInventory();
                if (_localInventory == null)
                {
                    HideCard();
                    return;
                }
            }

            // 2. Kiểm tra vai trò: chỉ hiển thị cho Survivor và DCA
            var playerState = _localInventory.GetComponent<PlayerState>() ?? _localInventory.GetComponentInParent<PlayerState>();
            if (playerState != null && playerState.IsNetworkReady)
            {
                if (playerState.IsInfected)
                {
                    HideCard();
                    return;
                }
            }

            // 3. Đọc slot đang chọn
            int selectedSlot = _localInventory.SelectedSlotIndex;
            string currentItemId = string.Empty;
            InventoryItem currentItem = default;

            if (selectedSlot >= 0 && selectedSlot < InventoryManager.INVENTORY_SIZE)
            {
                currentItem = _localInventory.Items[selectedSlot];
                if (!currentItem.IsEmpty)
                {
                    currentItemId = currentItem.ItemId.ToString();
                }
            }

            // 4. Nếu không có item nào trong ô đang chọn (cất đồ hoặc slot rỗng)
            if (string.IsNullOrEmpty(currentItemId))
            {
                if (_lastSlotIndex != selectedSlot || !string.IsNullOrEmpty(_lastItemId))
                {
                    _lastSlotIndex = selectedSlot;
                    _lastItemId = string.Empty;
                    HideCard();
                }
                return;
            }

            // 5. Nếu item hoặc slot thay đổi -> cập nhật nội dung Card
            if (selectedSlot != _lastSlotIndex || currentItemId != _lastItemId)
            {
                _lastSlotIndex = selectedSlot;
                _lastItemId = currentItemId;

                ItemData data = _localInventory.itemDatabase != null
                    ? _localInventory.itemDatabase.GetById(currentItemId)
                    : null;

                DisplayCard(data, currentItemId);
            }
        }

        /// <summary>
        /// Cập nhật nội dung chi tiết và bật hiển thị Card
        /// </summary>
        private void DisplayCard(ItemData data, string itemId)
        {
            if (cardCanvasGroup == null) return;

            // 1. Icon vật phẩm
            if (imgItemIcon != null)
            {
                if (data != null && data.icon != null)
                {
                    imgItemIcon.sprite = data.icon;
                    imgItemIcon.enabled = true;
                }
                else
                {
                    imgItemIcon.enabled = false;
                }
            }

            // 2. Tên vật phẩm
            if (txtItemName != null)
            {
                string displayName = data != null && !string.IsNullOrEmpty(data.itemName)
                    ? data.itemName
                    : itemId;
                txtItemName.text = displayName;
            }

            // 3. Gợi ý phím bấm & thao tác
            if (txtItemUsageHint != null)
            {
                string hint = GetUsageHintText(data, itemId);
                txtItemUsageHint.text = hint;
                txtItemUsageHint.color = Color.white;
            }

            // 4. Dòng mô tả chi tiết chức năng
            if (txtItemFunction != null)
            {
                string funcDesc = data != null && !string.IsNullOrEmpty(data.description)
                    ? data.description
                    : "Vật phẩm sinh tồn trong cơ sở y tế.";
                txtItemFunction.text = funcDesc;
            }

            // 5. Bật hiển thị liên tục (Persistent Display)
            cardCanvasGroup.alpha = 1f;
            cardCanvasGroup.blocksRaycasts = false; // Không chặn tương tác chuột/ngắm bắn
            cardCanvasGroup.interactable = false;
        }

        /// <summary>
        /// Ẩn HUD Card
        /// </summary>
        private void HideCard()
        {
            if (cardCanvasGroup != null)
            {
                cardCanvasGroup.alpha = 0f;
                cardCanvasGroup.blocksRaycasts = false;
                cardCanvasGroup.interactable = false;
            }
        }

        /// <summary>
        /// Phân loại chuẩn xác dòng Action Hint theo 8 nhóm chức năng
        /// </summary>
        public static string GetUsageHintText(ItemData itemData, string fallbackItemId = null)
        {
            string id = itemData != null && !string.IsNullOrEmpty(itemData.itemId) 
                ? itemData.itemId 
                : (fallbackItemId ?? string.Empty);
            string idLower = id.ToLower();

            // 1. Nhóm Súng điện tê liệt
            if (idLower.Contains("electric_pistol") || idLower.Contains("taser"))
            {
                return "<color=#00F5FF>[Chuột Trái] Bắn Tê Liệt (4s)</color>  •  <color=#FFA526>[R] Nạp Pin</color>";
            }

            // 2. Nhóm Vũ khí cận chiến (Gậy gỗ)
            if ((itemData != null && itemData.itemType == ItemType.Weapon) || 
                idLower.Contains("walking_stick") || idLower.Contains("stick") || idLower.Contains("weapon"))
            {
                return "<color=#FF9F43>[Chuột Trái] Tấn công / Vung đập</color>";
            }

            // 2. Nhóm Đèn pin (Bật / Tắt nguồn sáng)
            if (idLower.Contains("flashlight"))
            {
                return "<color=#00F5FF>[F] Bật / Tắt Đèn pin</color>";
            }

            // 3. Nhóm Radar (Bật quét vị trí)
            if (idLower.Contains("radar") || idLower.Contains("scanner"))
            {
                return "<color=#00F5FF>[F] Bật / Tắt Radar quét</color>";
            }

            // 4. Nhóm Trang bị bảo hộ (Găng tay, Khẩu trang)
            if (idLower.Contains("gloves") || idLower.Contains("mask"))
            {
                return "<color=#2ED573>[F] Đeo trang bị bảo hộ</color>";
            }

            // 5. Nhóm Dược phẩm tiêu hao (Medkit, Adrenaline, Paracetamol, Vaccine...)
            if ((itemData != null && (itemData.actionType == ItemActionType.Consumable || itemData.itemType == ItemType.Consumable)) ||
                idLower.Contains("medkit") || idLower.Contains("bandage") || idLower.Contains("pill") || idLower.Contains("sedative") ||
                idLower.Contains("adrenaline") || idLower.Contains("paracetamol") || idLower.Contains("vitamin") || idLower.Contains("vaccine"))
            {
                if (idLower.Contains("vaccine_ultra"))
                    return "<color=#FFD32A>[F] Tiêm giải cứu Infected (Cự ly gần 1.8m)</color>";

                return "<color=#2ED573>[F] Sử dụng vật phẩm</color>";
            }

            // 6. Nhóm Hạt giống & Cây trồng (Nông nghiệp)
            if (idLower.Contains("seed"))
            {
                return "<color=#A3CB38>[E] Gieo hạt tại Chậu Cây</color>";
            }

            // 7. Nhóm Nguyên liệu & Phế phẩm (Crafting / Scrap)
            if ((itemData != null && itemData.itemType == ItemType.Resource) || 
                idLower.StartsWith("resource_") || 
                idLower.StartsWith("item_scrap_") || idLower.Contains("scrap") ||
                idLower.Contains("gold_coin") || idLower.Contains("coin") ||
                idLower.Contains("plant_"))
            {
                return "<color=#747D8C>Nguyên liệu dùng để chế tạo vật phẩm tại bàn Crafting</color>";
            }

            // 8. Nhóm Chìa khóa & Nhiệm vụ / Mục tiêu (Key, Core, Lens...)
            if ((itemData != null && itemData.itemType == ItemType.Key) || idLower.Contains("key"))
            {
                return "<color=#ECCC68>[E] Mở khóa khi lại gần cửa</color>";
            }
            if (idLower.Contains("core") || idLower.Contains("energy"))
            {
                return "<color=#ECCC68>[E] Nạp năng lượng khi lại gần máy phát điện</color>";
            }

            // Mặc định cho các đồ nhiệm vụ khác
            return "<color=#70A1FF>Vật phẩm phục vụ nhiệm vụ</color>";
        }

        /// <summary>
        /// Tìm InventoryManager của Local Player trong Scene
        /// </summary>
        private InventoryManager FindLocalInventory()
        {
            // 1. Thử lấy từ NetworkRunner Local Player
            var runner = Object.FindFirstObjectByType<NetworkRunner>();
            if (runner != null && runner.IsRunning)
            {
                var localObj = runner.GetPlayerObject(runner.LocalPlayer);
                if (localObj != null)
                {
                    var inv = localObj.GetComponent<InventoryManager>();
                    if (inv != null) return inv;
                }
            }

            // 2. Thử tìm PlayerController có quyền InputAuthority
            foreach (var pc in Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            {
                if (pc.Object != null && pc.Object.IsValid)
                {
                    if (pc.HasInputAuthority)
                    {
                        var inv = pc.GetComponent<InventoryManager>();
                        if (inv != null) return inv;
                    }
                }
                else if (runner == null || !runner.IsRunning)
                {
                    // Chế độ Offline / Test khi chạy scene không qua NetworkRunner
                    var inv = pc.GetComponent<InventoryManager>();
                    if (inv != null) return inv;
                }
            }

            // 3. Tuyệt đối KHÔNG fallback về FirstObjectByType để tránh nhận nhầm Inventory của người chơi khác!
            return null;
        }
    }
}
