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
        [SerializeField] private Color colorHintWeapon = new Color(0.145f, 0.851f, 0.804f, 1f); // Accent Active #25D9CD
        [SerializeField] private Color colorHintAction = new Color(0.145f, 0.851f, 0.804f, 1f); // Accent Active #25D9CD
        [SerializeField] private Color colorHintTool   = new Color(0.145f, 0.851f, 0.804f, 1f); // Accent Active #25D9CD
        [SerializeField] private Color colorHintNotice = new Color(0.518f, 0.573f, 0.651f, 1f); // Text Secondary #8492A6

        [Header("Auto-Hide & [I] Info Key Settings")]
        [Tooltip("Thời gian hiển thị bảng mô tả khi chuyển item (giây). Đặt 5-10 giây theo yêu cầu, sau đó tự động mờ dần ẩn đi.")]
        [SerializeField] private float autoHideDuration = 6f;

        [Tooltip("Tốc độ mờ dần (Fade) khi hiển thị hoặc ẩn bảng mô tả")]
        [SerializeField] private float fadeSpeed = 5f;

        [Tooltip("Phím chức năng để hiện/ẩn lại mô tả chi tiết của món đồ đang cầm nếu quên chức năng")]
        [SerializeField] private KeyCode inspectKey = KeyCode.I;

        // Design System Palette Tokens
        private static readonly Color TokenPanelBg       = new Color(0.043f, 0.067f, 0.094f, 0.80f); // #0B1118 (80%)
        private static readonly Color TokenBorderDefault = new Color(0.118f, 0.161f, 0.231f, 0.40f); // #1E293B (40%)
        private static readonly Color TokenTextPrimary   = new Color(0.863f, 0.898f, 0.922f, 1.00f); // #DCE5EB
        private static readonly Color TokenTextSecondary = new Color(0.518f, 0.573f, 0.651f, 1.00f); // #8492A6
        private static readonly Color TokenAccentActive  = new Color(0.145f, 0.851f, 0.804f, 1.00f); // #25D9CD

        // Cache trạng thái & FPS Throttling
        private InventoryManager _localInventory;
        private PlayerState _cachedPlayerState;
        private int _lastSlotIndex = -999;
        private string _lastItemId = "___UNINITIALIZED___";
        private float _displayTimer = 0f;
        private bool _isManuallyPinned = false;
        private float _nextInventorySearchTime = 0f;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            AutoBindComponents();
            HideCardImmediate();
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

            if (cardRectTransform != null)
            {
                cardRectTransform.sizeDelta = new Vector2(420f, 80f);
            }

            // Đồng bộ khung nền kính mờ #0B1118 (Alpha 80%) & viền đơn 1px #1E293B (Alpha 40%)
            var bgTr = transform.Find("CardBackground");
            if (bgTr != null)
            {
                var bgImg = bgTr.GetComponent<Image>();
                if (bgImg != null)
                {
                    bgImg.color = TokenPanelBg;
                    bgImg.raycastTarget = false;
                }

                var outline = bgTr.GetComponent<Outline>();
                if (outline == null) outline = bgTr.gameObject.AddComponent<Outline>();
                if (outline != null)
                {
                    outline.enabled = true;
                    outline.effectColor = TokenBorderDefault;
                    outline.effectDistance = new Vector2(1f, -1f);
                }
            }

            if (imgItemIcon == null)
            {
                var iconTr = transform.Find("ContentContainer/Img_ItemIcon");
                if (iconTr != null) imgItemIcon = iconTr.GetComponent<Image>();
            }
            if (imgItemIcon != null)
            {
                var iconRt = imgItemIcon.GetComponent<RectTransform>();
                if (iconRt != null) iconRt.sizeDelta = new Vector2(52f, 52f);
            }

            if (txtItemName == null)
            {
                var nameTr = transform.Find("ContentContainer/TextContainer/Txt_ItemName");
                if (nameTr != null) txtItemName = nameTr.GetComponent<TextMeshProUGUI>();
            }
            if (txtItemName != null)
            {
                txtItemName.fontSize = 14f;
                txtItemName.fontStyle = FontStyles.Bold;
                txtItemName.color = TokenTextPrimary;
            }

            if (txtItemUsageHint == null)
            {
                var hintTr = transform.Find("ContentContainer/TextContainer/Txt_ItemUsageHint");
                if (hintTr != null) txtItemUsageHint = hintTr.GetComponent<TextMeshProUGUI>();
            }
            if (txtItemUsageHint != null)
            {
                txtItemUsageHint.fontSize = 12f;
                txtItemUsageHint.fontStyle = FontStyles.Bold;
                txtItemUsageHint.color = Color.white;
            }

            if (txtItemFunction == null)
            {
                var funcTr = transform.Find("ContentContainer/TextContainer/Txt_ItemFunction");
                if (funcTr != null) txtItemFunction = funcTr.GetComponent<TextMeshProUGUI>();
            }
            if (txtItemFunction != null)
            {
                txtItemFunction.fontSize = 11f;
                txtItemFunction.fontStyle = FontStyles.Normal;
                txtItemFunction.color = TokenTextSecondary;
            }

            // Tắt RaycastTarget trên các thành phần tĩnh của Card để tối ưu FPS GraphicRaycaster
            if (imgItemIcon != null) imgItemIcon.raycastTarget = false;
            if (txtItemName != null) txtItemName.raycastTarget = false;
            if (txtItemUsageHint != null) txtItemUsageHint.raycastTarget = false;
            if (txtItemFunction != null) txtItemFunction.raycastTarget = false;
        }

        /// <summary>
        /// Gán trực tiếp InventoryManager của Local Player (được gọi từ PlayerController.HUD.cs khi có InputAuthority)
        /// </summary>
        public void BindLocalInventory(InventoryManager inv)
        {
            if (inv != null && inv.Object != null && inv.Object.IsValid && inv.HasInputAuthority)
            {
                _localInventory = inv;
                _cachedPlayerState = inv.GetComponent<PlayerState>() ?? inv.GetComponentInParent<PlayerState>();
                _lastSlotIndex = -999;
                _lastItemId = "___RESET___";
            }
        }

        private void LateUpdate()
        {
            UpdateHeldItemCard();
        }

        /// <summary>
        /// Kiểm tra phím bấm [I] qua cả New Input System và Legacy Input
        /// </summary>
        private bool WasInspectKeyPressedThisFrame()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && inspectKey == KeyCode.I && kb.iKey.wasPressedThisFrame)
                return true;

            try
            {
                if (Input.GetKeyDown(inspectKey))
                    return true;
            }
            catch { }

            return false;
        }

        /// <summary>
        /// Kiểm tra và cập nhật HUD Card theo slot đang chọn của Local Player
        /// </summary>
        private void UpdateHeldItemCard()
        {
            // 1. Tìm hoặc kiểm tra quyền InputAuthority của InventoryManager (Throttled 0.5s để tối ưu FPS)
            if (_localInventory == null || !_localInventory.IsNetworkReady || (_localInventory.Object != null && _localInventory.Object.IsValid && !_localInventory.HasInputAuthority))
            {
                _localInventory = null;
                _cachedPlayerState = null;

                if (Time.unscaledTime >= _nextInventorySearchTime)
                {
                    _nextInventorySearchTime = Time.unscaledTime + 0.5f;
                    _localInventory = FindLocalInventory();
                    if (_localInventory != null)
                    {
                        _cachedPlayerState = _localInventory.GetComponent<PlayerState>() ?? _localInventory.GetComponentInParent<PlayerState>();
                    }
                }

                if (_localInventory == null)
                {
                    HideCardImmediate();
                    return;
                }
            }

            // 2. Kiểm tra vai trò: chỉ hiển thị cho Survivor và DCA
            if (_cachedPlayerState == null)
                _cachedPlayerState = _localInventory.GetComponent<PlayerState>() ?? _localInventory.GetComponentInParent<PlayerState>();

            if (_cachedPlayerState != null && _cachedPlayerState.IsNetworkReady)
            {
                if (_cachedPlayerState.IsInfected)
                {
                    HideCardImmediate();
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
                    _displayTimer = 0f;
                    _isManuallyPinned = false;
                }
                AnimateCardAlpha(0f);
                return;
            }

            // 5. Nếu item hoặc slot thay đổi -> cập nhật nội dung Card và bật đếm ngược autoHideDuration (6s)
            if (selectedSlot != _lastSlotIndex || currentItemId != _lastItemId)
            {
                _lastSlotIndex = selectedSlot;
                _lastItemId = currentItemId;
                _isManuallyPinned = false;
                _displayTimer = autoHideDuration;

                ItemData data = _localInventory.itemDatabase != null
                    ? _localInventory.itemDatabase.GetById(currentItemId)
                    : null;

                DisplayCard(data, currentItemId);
            }

            // 6. Xử lý phím [I]: Bật / Tắt mô tả chi tiết của món đồ đang sử dụng nếu người chơi quên chức năng
            if (WasInspectKeyPressedThisFrame())
            {
                bool isCurrentlyVisible = (_displayTimer > 0f || _isManuallyPinned) && (cardCanvasGroup != null && cardCanvasGroup.alpha > 0.1f);
                if (isCurrentlyVisible)
                {
                    // Đang hiện -> bấm [I] để ẩn ngay
                    _displayTimer = 0f;
                    _isManuallyPinned = false;
                }
                else
                {
                    // Đang ẩn -> bấm [I] để hiện lại mô tả chi tiết
                    ItemData data = _localInventory.itemDatabase != null
                        ? _localInventory.itemDatabase.GetById(currentItemId)
                        : null;
                    DisplayCard(data, currentItemId);
                    _displayTimer = autoHideDuration;
                    _isManuallyPinned = false;
                }
            }

            // 7. Đếm ngược thời gian hiển thị và tự động mờ dần sau 5-10 giây (mặc định 6s)
            if (_displayTimer > 0f)
            {
                _displayTimer -= Time.unscaledDeltaTime;
                AnimateCardAlpha(1f);
            }
            else if (_isManuallyPinned)
            {
                AnimateCardAlpha(1f);
            }
            else
            {
                AnimateCardAlpha(0f);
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

            // 2. Tên vật phẩm (Tầng 1: Size 14, Bold, #DCE5EB)
            if (txtItemName != null)
            {
                string displayName = data != null && !string.IsNullOrEmpty(data.itemName)
                    ? data.itemName
                    : itemId;
                txtItemName.text = displayName;
                txtItemName.fontSize = 14f;
                txtItemName.fontStyle = FontStyles.Bold;
                txtItemName.color = TokenTextPrimary;
            }

            // 3. Gợi ý phím bấm & thao tác (Tầng 2: Size 12, Bold, #25D9CD hoặc #8492A6)
            if (txtItemUsageHint != null)
            {
                string hint = GetUsageHintText(data, itemId);
                txtItemUsageHint.text = hint;
                txtItemUsageHint.fontSize = 12f;
                txtItemUsageHint.fontStyle = FontStyles.Bold;
                txtItemUsageHint.color = Color.white;
            }

            // 4. Dòng mô tả chi tiết chức năng (Tầng 3: Size 11, Regular, #8492A6)
            if (txtItemFunction != null)
            {
                string funcDesc = data != null && !string.IsNullOrEmpty(data.description)
                    ? data.description
                    : GetDefaultItemDescription(itemId);
                txtItemFunction.text = funcDesc;
                txtItemFunction.fontSize = 11f;
                txtItemFunction.fontStyle = FontStyles.Normal;
                txtItemFunction.color = TokenTextSecondary;
            }

            cardCanvasGroup.blocksRaycasts = false; // Không chặn tương tác chuột/ngắm bắn
            cardCanvasGroup.interactable = false;
        }

        private static string GetDefaultItemDescription(string itemId)
        {
            string id = (itemId ?? string.Empty).ToLowerInvariant();
            if (id.Contains("flashlight"))
                return "Đèn pin chiếu sáng tầm xa trong khu vực mất điện. Bấm [F] để bật/tắt nguồn sáng, bấm [I] để xem lại thông tin.";
            if (id.Contains("camera_glass"))
                return "Thấu kính thay thế dùng để sửa chữa Camera an ninh bị hỏng.";
            return "Vật phẩm sinh tồn trong cơ sở nghiên cứu. Bấm [I] khi cần xem lại chức năng.";
        }

        private void AnimateCardAlpha(float targetAlpha)
        {
            if (cardCanvasGroup == null) return;
            if (Mathf.Abs(cardCanvasGroup.alpha - targetAlpha) <= 0.001f)
            {
                cardCanvasGroup.alpha = targetAlpha;
                return;
            }

            cardCanvasGroup.alpha = Mathf.MoveTowards(
                cardCanvasGroup.alpha,
                targetAlpha,
                Time.unscaledDeltaTime * Mathf.Max(1f, fadeSpeed));
        }

        /// <summary>
        /// Ẩn HUD Card ngay lập tức
        /// </summary>
        private void HideCardImmediate()
        {
            _displayTimer = 0f;
            _isManuallyPinned = false;
            if (cardCanvasGroup != null && cardCanvasGroup.alpha != 0f)
            {
                cardCanvasGroup.alpha = 0f;
                cardCanvasGroup.blocksRaycasts = false;
                cardCanvasGroup.interactable = false;
            }
        }

        /// <summary>
        /// Phân loại chuẩn xác dòng Action Hint theo nhóm chức năng:
        /// - #25D9CD (Accent Active) cho các vật phẩm kích hoạt / sử dụng trực tiếp
        /// - #8492A6 (Text Secondary) cho các vật phẩm nguyên liệu / thụ động và gợi ý phím phụ [I]
        /// </summary>
        public static string GetUsageHintText(ItemData itemData, string fallbackItemId = null)
        {
            string id = itemData != null && !string.IsNullOrEmpty(itemData.itemId) 
                ? itemData.itemId 
                : (fallbackItemId ?? string.Empty);
            string idLower = id.ToLowerInvariant();

            // 1. Nhóm Súng điện tê liệt
            if (idLower.Contains("electric_pistol") || idLower.Contains("taser"))
            {
                return "<color=#25D9CD>[Chuột Trái] Bắn Tê Liệt (4s)  •  [R] Nạp Pin</color>  <color=#8492A6>•  [I] Chi tiết</color>";
            }

            // 2. Nhóm Đèn pin (Phải đặt TRƯỚC kiểm tra ItemType.Weapon vì item_flashlight có itemType=1)
            if (idLower.Contains("flashlight"))
            {
                return "<color=#25D9CD>[F] Bật / Tắt Đèn pin</color>  <color=#8492A6>•  [I] Xem thông tin</color>";
            }

            // 3. Nhóm Radar & Máy tính bảng DCA
            if (idLower.Contains("radar") || idLower.Contains("scanner"))
            {
                return "<color=#25D9CD>[F] Bật / Tắt Radar quét</color>  <color=#8492A6>•  [I] Xem thông tin</color>";
            }
            if (idLower.Contains("dca_tablet") || idLower.Contains("tablet"))
            {
                return "<color=#25D9CD>[Z]/[X] Chọn & Mở Menu  •  [Q]/[E]/[Space] Điều khiển Cửa</color>";
            }

            // 4. Nhóm Vũ khí cận chiến (Gậy gỗ)
            if (idLower.Contains("walking_stick") || idLower.Contains("stick") || idLower.Contains("cane") ||
                (itemData != null && itemData.itemType == ItemType.Weapon && !idLower.Contains("repair_tool")))
            {
                return "<color=#25D9CD>[Chuột Trái] Tấn công / Vung đập</color>  <color=#8492A6>•  [I] Chi tiết</color>";
            }

            // 5. Nhóm Dụng cụ sửa chữa (Tua vít, Kính camera)
            if (idLower.Contains("repair_tool") || idLower.Contains("camera_glass"))
            {
                return "<color=#25D9CD>[E] Tương tác sửa chữa thiết bị</color>  <color=#8492A6>•  [I] Chi tiết</color>";
            }

            // 6. Nhóm Trang bị bảo hộ (Găng tay, Khẩu trang)
            if (idLower.Contains("gloves") || idLower.Contains("mask"))
            {
                return "<color=#25D9CD>[Giữ F] Đeo trang bị bảo hộ</color>  <color=#8492A6>•  [I] Chi tiết</color>";
            }

            // 7. Nhóm Dược phẩm tiêu hao (Medkit, Adrenaline, Paracetamol, Vaccine...)
            if ((itemData != null && (itemData.actionType == ItemActionType.Consumable || itemData.itemType == ItemType.Consumable)) ||
                idLower.Contains("medkit") || idLower.Contains("bandage") || idLower.Contains("pill") || idLower.Contains("sedative") ||
                idLower.Contains("adrenaline") || idLower.Contains("paracetamol") || idLower.Contains("vitamin") || idLower.Contains("vaccine"))
            {
                if (idLower.Contains("vaccine_ultra"))
                    return "<color=#25D9CD>[E] Tiêm giải cứu đồng đội gục (Cự ly gần)</color>  <color=#8492A6>•  [I] Chi tiết</color>";

                return "<color=#25D9CD>[Giữ F] Sử dụng vật phẩm</color>  <color=#8492A6>•  [I] Chi tiết</color>";
            }

            // 8. Nhóm Hạt giống & Cây trồng (Nông nghiệp)
            if (idLower.Contains("seed"))
            {
                return "<color=#25D9CD>[E] Gieo hạt tại Chậu Cây</color>  <color=#8492A6>•  [I] Chi tiết</color>";
            }

            // 9. Nhóm Nguyên liệu & Phế phẩm (Crafting / Scrap — Thụ động -> #8492A6)
            if ((itemData != null && itemData.itemType == ItemType.Resource) || 
                idLower.StartsWith("resource_") || 
                idLower.StartsWith("item_scrap_") || idLower.Contains("scrap") ||
                idLower.Contains("gold_coin") || idLower.Contains("coin") ||
                idLower.Contains("plant_"))
            {
                return "<color=#8492A6>Nguyên liệu dùng tại bàn Chế tạo (Crafting)  •  [I] Chi tiết</color>";
            }

            // 10. Nhóm Chìa khóa & Nhiệm vụ / Mục tiêu (Key, Core, Formula...)
            if (string.Equals(id, Outbreak.Game.Mg4FormulaItems.Complete, System.StringComparison.OrdinalIgnoreCase))
            {
                return "<color=#25D9CD>[F] View decoded formula / [E] at Lab PC</color>  <color=#8492A6>|  [I] Details</color>";
            }
            if (idLower.Contains("mg4_formula"))
            {
                return "<color=#25D9CD>[E] Plug 3 USBs into Lab Computer</color>  <color=#8492A6>|  [I] Details</color>";
            }
            if ((itemData != null && itemData.itemType == ItemType.Key) || idLower.Contains("key"))
            {
                return "<color=#25D9CD>[E] Mở khóa khi lại gần cửa</color>  <color=#8492A6>•  [I] Chi tiết</color>";
            }
            if (idLower.Contains("core") || idLower.Contains("energy"))
            {
                return "<color=#25D9CD>[E] Nạp nhiên liệu tại máy phát điện</color>  <color=#8492A6>•  [I] Chi tiết</color>";
            }

            // Mặc định cho các đồ nhiệm vụ thụ động khác
            return "<color=#8492A6>Vật phẩm phục vụ nhiệm vụ  •  [I] Xem mô tả</color>";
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
