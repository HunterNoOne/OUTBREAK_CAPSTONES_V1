using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Outbreak.Inventory;

namespace Outbreak.UI
{
    /// <summary>
    /// Manager quản lý hiển thị và tương tác cho hệ thống Inventory (Túi + Hotbar).
    /// - 100% dựa trên Canvas và Prefab dựng sẵn, KHÔNG tự sinh GameObject bằng code lúc runtime.
    /// - Quản lý logic phím Tab (bật/tắt túi), phím 1-4 (chọn Toolbar), kéo thả (Drag & Drop),
    ///   hiển thị Tooltip và đồng bộ với hệ thống mạng Fusion (InventoryManager).
    /// </summary>
    public class InventoryUIManager : MonoBehaviour
    {
        [Header("UI Panels")]
        [Tooltip("Bảng túi đồ lớn (Panel_InventoryGrid hoặc BagPanel)")]
        public GameObject inventoryBagPanel;

        [Tooltip("Thanh Hotbar ở dưới cùng (Panel_Toolbar hoặc ToolbarPanel)")]
        public GameObject toolbarPanel;

        [Header("Slots Setup")]
        [Tooltip("Danh sách slot (0-3 là toolbar, 4-15 là 12 ô trong túi đồ)")]
        public InventorySlotUI[] slots;

        [Header("Tooltip")]
        public GameObject tooltipPanel;
        public TextMeshProUGUI tooltipTitleText;
        public TextMeshProUGUI tooltipTypeText;
        public TextMeshProUGUI tooltipDescText;
        public ItemTooltipUI customTooltipUI;

        [Header("Drag & Drop Visual")]
        public Canvas rootCanvas;
        public Image dragGhostImage;
        private InventorySlotUI _draggingSlot;

        private InventoryManager _inventorySource;
        private int _currentSelectedSlot = 0;
        private GameObject _mg4CombineRoot;
        private Button _mg4CombineButton;
        private TextMeshProUGUI _mg4CombineLabel;

        /// <summary>Trạng thái mở của túi đồ để PlayerCamera biết và tự động thả tự do chuột.</summary>
        public static bool IsBagOpen { get; private set; } = false;

        public const int TOOLBAR_SLOT_COUNT = 4;
        public const int BAG_SLOT_COUNT = 12;
        public const int TOTAL_SLOTS = TOOLBAR_SLOT_COUNT + BAG_SLOT_COUNT; // 16 ô

        /// <summary>
        /// Tìm Instance đã có sẵn trong Scene (tuyệt đối không tự động sinh GameObject bằng code).
        /// </summary>
        public static InventoryUIManager EnsureInstanceInScene()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (sceneName.IndexOf("Lobby", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                sceneName.IndexOf("Login", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return null;
            }

            return FindFirstObjectByType<InventoryUIManager>();
        }

        private void Awake()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (sceneName.IndexOf("Lobby", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                sceneName.IndexOf("Login", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                gameObject.SetActive(false);
                return;
            }

            EnsureUIStructure();

            if (inventoryBagPanel != null)
            {
                inventoryBagPanel.SetActive(false);
            }

            HideTooltip();
        }

        private void Start()
        {
            SetSelectedSlot(_currentSelectedSlot);
        }

        /// <summary>
        /// Tự động liên kết các Component đã có sẵn trong Hierarchy của Canvas nếu chưa kéo Inspector.
        /// Tuyệt đối KHÔNG tạo mới GameObject hay xóa/ẩn GameObject cũ của người khác.
        /// </summary>
        public void EnsureUIStructure()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (sceneName.IndexOf("Lobby", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                sceneName.IndexOf("Login", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return;
            }

            if (rootCanvas == null)
                rootCanvas = GetComponentInParent<Canvas>();

            // Tự động tìm Panel túi đồ nếu chưa gán
            if (inventoryBagPanel == null)
            {
                Transform t = transform.Find("Panel_InventoryGrid");
                if (t == null) t = transform.Find("BagPanel");
                if (t != null) inventoryBagPanel = t.gameObject;
            }

            // Tự động tìm Panel Toolbar nếu chưa gán
            if (toolbarPanel == null)
            {
                Transform t = transform.Find("Panel_Toolbar");
                if (t == null) t = transform.Find("ToolbarPanel");
                if (t != null) toolbarPanel = t.gameObject;
            }

            // Tắt hoàn toàn bảng Tooltip rời rạc cũ nếu có
            if (tooltipPanel != null)
            {
                tooltipPanel.SetActive(false);
            }
            if (tooltipTitleText != null) tooltipTitleText.gameObject.SetActive(false);
            if (tooltipDescText != null) tooltipDescText.gameObject.SetActive(false);
            if (tooltipTypeText != null) tooltipTypeText.gameObject.SetActive(false);

            // Đảm bảo khởi tạo Bảng Tooltip duy nhất (UI_ItemTooltip)
            if (customTooltipUI == null)
            {
                customTooltipUI = ItemTooltipUI.GetOrCreateTooltip(rootCanvas != null ? rootCanvas.transform : transform);
            }

            // Tự động gom danh sách Slot con nếu chưa gán trong Inspector
            if (slots == null || slots.Length == 0)
            {
                var childSlots = GetComponentsInChildren<InventorySlotUI>(true);
                if (childSlots != null && childSlots.Length > 0)
                {
                    slots = childSlots;
                }
            }

            // Đánh chỉ số slotIndex và gán parent manager
            if (slots != null)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i] != null)
                    {
                        slots[i].slotIndex = i;
                        slots[i].parentUIManager = this;
                    }
                }
            }

            // Tìm ghost kéo thả nếu có sẵn
            if (dragGhostImage == null)
            {
                Transform gt = transform.Find("Inventory_DragGhost");
                if (gt != null) dragGhostImage = gt.GetComponent<Image>();
            }
        }

        public void BindInventory(InventoryManager inv)
        {
            if (_inventorySource != null)
            {
                _inventorySource.OnInventoryChanged -= HandleInventoryChanged;
            }

            _inventorySource = inv;

            EnsureUIStructure();

            if (_inventorySource != null)
            {
                _inventorySource.OnInventoryChanged += HandleInventoryChanged;
                HandleInventoryChanged();
            }
        }

        private void OnDestroy()
        {
            IsBagOpen = false;
            if (_inventorySource != null)
            {
                _inventorySource.OnInventoryChanged -= HandleInventoryChanged;
            }
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            // ── Bật/tắt Bag bằng phím Tab ────────────────────────────────────
            if (kb.tabKey.wasPressedThisFrame)
            {
                ToggleBag();
            }

            // ── Chọn ô toolbar bằng phím 1-4 (Local UI) ─────────────────────
            if (kb.digit1Key.wasPressedThisFrame) SelectSlot(0);
            if (kb.digit2Key.wasPressedThisFrame) SelectSlot(1);
            if (kb.digit3Key.wasPressedThisFrame) SelectSlot(2);
            if (kb.digit4Key.wasPressedThisFrame) SelectSlot(3);

            // ── Đồng bộ highlight theo SelectedSlotIndex từ network ─────────
            if (_inventorySource != null && _inventorySource.Object != null && _inventorySource.Object.IsValid && _inventorySource.SelectedSlotIndex != _currentSelectedSlot)
            {
                SetSelectedSlot(_inventorySource.SelectedSlotIndex);
            }
        }

        private bool _roleAllowsInventory = true;

        public void SetRoleVisibility(bool visible)
        {
            _roleAllowsInventory = visible;
            if (toolbarPanel != null) toolbarPanel.SetActive(visible);
            if (!visible)
            {
                CloseBag();
            }
        }

        public void CloseBag()
        {
            if (inventoryBagPanel != null) inventoryBagPanel.SetActive(false);
            if (_mg4CombineRoot != null) _mg4CombineRoot.SetActive(false);
            IsBagOpen = false;
            EndDrag();
            HideTooltip();
        }

        public void ToggleBag()
        {
            if (!_roleAllowsInventory) return;
            if (inventoryBagPanel == null) return;

            bool nextActive = !inventoryBagPanel.activeSelf;
            inventoryBagPanel.SetActive(nextActive);
            IsBagOpen = nextActive;

            if (nextActive)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                EnsureMg4CombineButton();
                RefreshMg4CombineButton();
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                EndDrag();
                HideTooltip();
                if (_mg4CombineRoot != null) _mg4CombineRoot.SetActive(false);
            }
        }

        public void SelectSlot(int index)
        {
            SetSelectedSlot(index);

            if (_inventorySource != null)
            {
                _inventorySource.SelectedSlotIndex = index;
            }
        }

        private void SetSelectedSlot(int index)
        {
            _currentSelectedSlot = index;

            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                bool isSelected = (i == index);
                slots[i].SetSelected(isSelected);
            }
        }

        // ─────────────────────────────── Tooltip ───────────────────────────────────────

        // ─────────────────────────────── Tooltip ───────────────────────────────────────

        public void ShowTooltip(ItemData data, InventoryItem item, Vector3 slotWorldPos)
        {
            // Tắt hoàn toàn bảng text rời rạc cũ để không bị đè chữ lên Hotbar
            if (tooltipPanel != null && tooltipPanel.activeSelf)
                tooltipPanel.SetActive(false);

            if (customTooltipUI == null)
            {
                customTooltipUI = ItemTooltipUI.GetOrCreateTooltip(rootCanvas != null ? rootCanvas.transform : transform);
            }

            if (customTooltipUI != null)
            {
                customTooltipUI.Show(data, item, slotWorldPos);
                return;
            }

            if (ItemTooltipUI.Instance != null)
            {
                ItemTooltipUI.Instance.Show(data, item, slotWorldPos);
            }
        }

        public void HideTooltip()
        {
            if (customTooltipUI != null)
            {
                customTooltipUI.Hide();
            }
            else if (ItemTooltipUI.Instance != null)
            {
                ItemTooltipUI.Instance.Hide();
            }

            // Đảm bảo bảng rời rạc cũ luôn bị ẩn
            if (tooltipPanel != null)
                tooltipPanel.SetActive(false);
        }

        // ─────────────────────────────── Kéo Thả (Drag & Drop) ─────────────────────────

        public void OnSlotBeginDrag(InventorySlotUI slot, Sprite sprite)
        {
            if (slot == null || slot.CurrentItem.IsEmpty) return;

            _draggingSlot = slot;

            if (dragGhostImage != null)
            {
                dragGhostImage.sprite = sprite;
                dragGhostImage.gameObject.SetActive(true);
                dragGhostImage.transform.SetAsLastSibling();
            }
        }

        public void OnSlotDrag(Vector2 screenPosition)
        {
            if (dragGhostImage != null && dragGhostImage.gameObject.activeSelf)
            {
                dragGhostImage.transform.position = screenPosition;
            }
        }

        public void OnSlotEndDrag()
        {
            EndDrag();
        }

        public void EndDrag()
        {
            _draggingSlot = null;
            if (dragGhostImage != null)
            {
                dragGhostImage.gameObject.SetActive(false);
            }
        }

        public void OnSlotDropTarget(InventorySlotUI targetSlot)
        {
            if (_draggingSlot == null || targetSlot == null) return;
            if (_draggingSlot == targetSlot)
            {
                EndDrag();
                return;
            }

            if (_inventorySource != null)
            {
                int indexA = _draggingSlot.slotIndex;
                int indexB = targetSlot.slotIndex;

                _inventorySource.RequestSwapItems(indexA, indexB);
            }

            EndDrag();
        }

        // ─────────────────────────────── Sử dụng vật phẩm ──────────────────────────────

        public void UseItem(int slotIndex)
        {
            if (_inventorySource == null)
            {
                var pc = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
                if (pc != null) _inventorySource = pc.GetComponent<InventoryManager>();
                if (_inventorySource == null) _inventorySource = UnityEngine.Object.FindFirstObjectByType<InventoryManager>();
            }

            if (_inventorySource != null && slotIndex >= 0 && slotIndex < _inventorySource.Items.Length)
            {
                var item = _inventorySource.Items[slotIndex];
                if (!item.IsEmpty)
                {
                    ItemData data = _inventorySource.itemDatabase != null ? _inventorySource.itemDatabase.GetById(item.ItemId.ToString()) : null;
                    if (data != null)
                    {
                        string itemIdLower = data.itemId.ToLower();
                        // Phiếu công thức: mở UI đọc, không toast "đã sử dụng"
                        if (itemIdLower.Contains("mg4_formula"))
                        {
                            _inventorySource.RequestUseItem(slotIndex);
                            return;
                        }

                        string useMsg = $"Đã sử dụng {data.itemName}!";
                        if (itemIdLower.Contains("adrenaline"))
                        {
                            useMsg = "Đã tiêm Ống Tiêm Adrenaline! (+100% Thể Lực)";
                            StatusBuffHUD.TriggerAdrenalineBuff(10f);
                        }
                        else if (itemIdLower.Contains("gloves"))
                        {
                            useMsg = "Đã đeo Găng Tay Tiệt Trùng! (+30% Sửa máy)";
                            StatusBuffHUD.TriggerGlovesBuff();
                        }
                        else if (itemIdLower.Contains("sedative") || itemIdLower.Contains("pill"))
                        {
                            useMsg = "Đã uống Thuốc An Thần! (Giảm căng thẳng)";
                            StatusBuffHUD.TriggerSedativeBuff(30f);
                        }
                        else if (itemIdLower.Contains("mask"))
                        {
                            useMsg = "Đã đeo Khẩu Trang Y Tế! (Bảo hộ)";
                            StatusBuffHUD.TriggerMaskBuff();
                        }
                        else if (itemIdLower.Contains("vitamin") || itemIdLower.Contains("immunity"))
                        {
                            useMsg = "+ Đã dùng Vitamin C! (Tăng 50% đề kháng, chống lây nhiễm 3 phút)";
                            StatusBuffHUD.TriggerImmunityBuff(180f);
                        }
                        else if (itemIdLower.Contains("vaccine_fever"))
                        {
                            useMsg = "+ Đã tiêm Ống Tiêm Hạ Sốt! (Ổn định thân nhiệt, phòng ngừa sốt 60s, +25 Thể Lực)";
                            StatusBuffHUD.TriggerFeverReliefBuff(60f);
                        }

                        ItemToastNotificationUI.ShowNotification(useMsg);
                        ItemToastNotificationUI.ShowToast(useMsg, data.icon);
                        ItemUseToastUI.ShowToast(useMsg, data.icon);
                    }
                }

                _inventorySource.RequestUseItem(slotIndex);
            }
        }

        // ─────────────────────────────── Data Binding ─────────────────────────────────

        private void HandleInventoryChanged()
        {
            if (_inventorySource == null || slots == null) return;

            for (int i = 0; i < slots.Length && i < _inventorySource.Items.Length; i++)
            {
                var slotUI = slots[i];
                var item   = _inventorySource.Items[i];

                if (slotUI != null)
                {
                    slotUI.slotIndex = i;
                    slotUI.parentUIManager = this;

                    ItemData data = _inventorySource.itemDatabase != null 
                        ? _inventorySource.itemDatabase.GetById(item.ItemId.ToString()) 
                        : null;
                        
                    slotUI.SetupWithData(item, data);
                }
            }

            SetSelectedSlot(_currentSelectedSlot);
            if (IsBagOpen) RefreshMg4CombineButton();
        }

        private void EnsureMg4CombineButton()
        {
            if (_mg4CombineRoot != null || inventoryBagPanel == null) return;

            if (rootCanvas == null) rootCanvas = GetComponentInParent<Canvas>();
            Transform overlayParent = rootCanvas != null ? rootCanvas.transform : transform;
            _mg4CombineRoot = new GameObject("Mg4_FormulaCombine",
                typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            _mg4CombineRoot.transform.SetParent(overlayParent, false);
            RectTransform rootRt = _mg4CombineRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.pivot = new Vector2(0.5f, 0f);
            rootRt.sizeDelta = new Vector2(258f, 46f);
            rootRt.SetAsLastSibling();
            Canvas overlayCanvas = _mg4CombineRoot.GetComponent<Canvas>();
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = Mathf.Max(
                (rootCanvas != null ? rootCanvas.sortingOrder : 0) + 50, 5000);

            Image bg = _mg4CombineRoot.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.45f, 0.38f, 0.95f);
            bg.raycastTarget = true;

            _mg4CombineButton = _mg4CombineRoot.AddComponent<Button>();
            _mg4CombineButton.targetGraphic = bg;
            _mg4CombineButton.onClick.AddListener(OnMg4CombineClicked);

            GameObject labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(_mg4CombineRoot.transform, false);
            RectTransform labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = new Vector2(8f, 0f);
            labelRt.offsetMax = new Vector2(-8f, 0f);
            _mg4CombineLabel = labelGo.AddComponent<TextMeshProUGUI>();
            _mg4CombineLabel.text = "KẾT HỢP CÔNG THỨC";
            _mg4CombineLabel.alignment = TextAlignmentOptions.Center;
            _mg4CombineLabel.fontSize = 17f;
            _mg4CombineLabel.fontStyle = FontStyles.Bold;
            _mg4CombineLabel.color = Color.white;
            _mg4CombineLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _mg4CombineLabel.overflowMode = TextOverflowModes.Ellipsis;
            _mg4CombineLabel.raycastTarget = false;

            _mg4CombineRoot.SetActive(false);
        }

        private void PositionMg4CombineButton()
        {
            if (_mg4CombineRoot == null || inventoryBagPanel == null) return;
            RectTransform bag = inventoryBagPanel.transform as RectTransform;
            RectTransform button = _mg4CombineRoot.transform as RectTransform;
            if (bag == null || button == null) return;

            Canvas.ForceUpdateCanvases();
            Vector3[] corners = new Vector3[4];
            bag.GetWorldCorners(corners);
            button.position = (corners[1] + corners[2]) * 0.5f
                              + bag.up * (8f * bag.lossyScale.y);
            button.rotation = bag.rotation;
            button.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, bag.rect.width);
            button.SetAsLastSibling();
        }

        private void RefreshMg4CombineButton()
        {
            EnsureMg4CombineButton();
            if (_mg4CombineRoot == null) return;

            bool canCombine = _inventorySource != null && _inventorySource.CanCombineMg4Formula();
            int fragmentCount = _inventorySource == null ? 0
                : (_inventorySource.HasItem(Outbreak.Game.Mg4FormulaItems.Frag1) ? 1 : 0)
                  + (_inventorySource.HasItem(Outbreak.Game.Mg4FormulaItems.Frag2) ? 1 : 0)
                  + (_inventorySource.HasItem(Outbreak.Game.Mg4FormulaItems.Frag3) ? 1 : 0);
            bool canRead = _inventorySource != null
                           && _inventorySource.HasItem(Outbreak.Game.Mg4FormulaItems.Complete);
            bool show = IsBagOpen && inventoryBagPanel.activeInHierarchy
                        && (fragmentCount > 0 || canRead);
            _mg4CombineRoot.SetActive(show);
            if (_mg4CombineButton != null) _mg4CombineButton.interactable = canCombine || canRead;
            if (_mg4CombineLabel != null)
                _mg4CombineLabel.text = canRead ? "ĐỌC CÔNG THỨC"
                    : canCombine ? "KẾT HỢP 3 MẢNH"
                    : $"MẢNH CÔNG THỨC {fragmentCount}/3";
            if (show) PositionMg4CombineButton();
        }

        private void OnMg4CombineClicked()
        {
            if (_inventorySource == null) return;
            if (_inventorySource.HasItem(Outbreak.Game.Mg4FormulaItems.Complete))
            {
                for (int i = 0; i < _inventorySource.Items.Length; i++)
                {
                    if (_inventorySource.Items[i].IsEmpty
                        || !string.Equals(_inventorySource.Items[i].ItemId.ToString(),
                            Outbreak.Game.Mg4FormulaItems.Complete,
                            System.StringComparison.OrdinalIgnoreCase))
                        continue;
                    UseItem(i);
                    return;
                }
            }
            if (!_inventorySource.CanCombineMg4Formula()) return;
            _inventorySource.RequestCombineMg4Formula();
            RefreshMg4CombineButton();
        }
    }
}
