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
            OptimizeInventoryLayoutSize();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Tuyệt đối không chạy khi đang build Player hoặc trong PlayMode
            if (UnityEditor.BuildPipeline.isBuildingPlayer || Application.isPlaying) return;

            // Không can thiệp nếu là Prefab Asset trong Project/Resources (tránh làm hỏng quá trình serialize của Build Player)
            if (UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this)) return;

            // Trì hoãn xử lý qua delayCall để không gọi trực tiếp trong OnValidate / CheckConsistency
            UnityEditor.EditorApplication.delayCall -= RunDelayedValidation;
            UnityEditor.EditorApplication.delayCall += RunDelayedValidation;
        }

        private void RunDelayedValidation()
        {
            if (this == null) return;
            if (UnityEditor.BuildPipeline.isBuildingPlayer || Application.isPlaying) return;
            if (UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this)) return;

            EnsureUIStructure();
            OptimizeInventoryLayoutSize();
        }
#endif

        /// <summary>
        /// Tự động liên kết các Component đã có sẵn trong Hierarchy của Canvas nếu chưa kéo Inspector.
        /// Tuyệt đối KHÔNG tạo mới GameObject hay xóa/ẩn GameObject cũ của người khác.
        /// </summary>
        public void EnsureUIStructure()
        {
#if UNITY_EDITOR
            if (UnityEditor.BuildPipeline.isBuildingPlayer) return;
            if (UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this)) return;
#endif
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
                Transform t = transform.Find("Panel_InventoryGrid")
                           ?? transform.Find("BagPanel")
                           ?? transform.Find("Panel_InventoryTab")
                           ?? transform.Find("Panel_Bag");
                if (t == null && rootCanvas != null)
                {
                    t = rootCanvas.transform.Find("Panel_InventoryGrid")
                     ?? rootCanvas.transform.Find("BagPanel")
                     ?? rootCanvas.transform.Find("Panel_InventoryTab")
                     ?? rootCanvas.transform.Find("Panel_Bag");
                }
                if (t != null) inventoryBagPanel = t.gameObject;
            }

            // Tự động tìm Panel Toolbar nếu chưa gán
            if (toolbarPanel == null)
            {
                Transform t = transform.Find("Panel_Toolbar")
                           ?? transform.Find("ToolbarPanel");
                if (t == null && rootCanvas != null)
                {
                    t = rootCanvas.transform.Find("Panel_Toolbar")
                     ?? rootCanvas.transform.Find("ToolbarPanel");
                }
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

            // Đảm bảo có dragGhostImage hoạt động
            if (dragGhostImage == null)
            {
                Transform gt = transform.Find("Inventory_DragGhost");
                if (gt == null && rootCanvas != null) gt = rootCanvas.transform.Find("Inventory_DragGhost");
                if (gt != null)
                {
                    dragGhostImage = gt.GetComponent<Image>();
                }
                else
                {
                    Transform parent = rootCanvas != null ? rootCanvas.transform : transform;
                    GameObject ghostGO = new GameObject("Inventory_DragGhost", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                    ghostGO.transform.SetParent(parent, false);
                    var cg = ghostGO.GetComponent<CanvasGroup>();
                    cg.blocksRaycasts = false;
                    cg.interactable = false;
                    dragGhostImage = ghostGO.GetComponent<Image>();
                    dragGhostImage.preserveAspect = true;
                    ghostGO.SetActive(false);
                }
            }

            if (dragGhostImage != null)
            {
                dragGhostImage.raycastTarget = false;
            }

            // Tự động tối ưu kích thước Hotbar & Túi đồ lên chuẩn 96px dễ nhìn
            OptimizeInventoryLayoutSize();
        }

        /// <summary>
        /// Chuẩn hóa kích thước UI Túi đồ và Hotbar (Slot 80x80 px, Icon 52x52 px lọt lòng, Padding 14px).
        /// </summary>
        public void OptimizeInventoryLayoutSize()
        {
#if UNITY_EDITOR
            if (UnityEditor.BuildPipeline.isBuildingPlayer) return;
            if (UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this)) return;
#endif
            const float SLOT_SIZE = 80f;
            const float ICON_SIZE = 52f;
            const float SPACING = 8f;

            // 1. Căn chỉnh ToolbarPanel (Thanh 4 ô góc dưới bên phải)
            if (toolbarPanel != null)
            {
                RectTransform tbRT = toolbarPanel.GetComponent<RectTransform>();
                if (tbRT != null)
                {
                    tbRT.anchorMin = new Vector2(1f, 0f);
                    tbRT.anchorMax = new Vector2(1f, 0f);
                    tbRT.pivot     = new Vector2(1f, 0f);
                    tbRT.anchoredPosition = new Vector2(-24f, 24f);
                    tbRT.sizeDelta = new Vector2(4 * SLOT_SIZE + 3 * SPACING, SLOT_SIZE);
                }

                HorizontalLayoutGroup hg = toolbarPanel.GetComponent<HorizontalLayoutGroup>();
                if (hg != null)
                {
                    hg.childControlWidth = false;
                    hg.childControlHeight = false;
                    hg.childForceExpandWidth = false;
                    hg.childForceExpandHeight = false;
                    hg.childAlignment = TextAnchor.MiddleRight;
                    hg.spacing = SPACING;
                }

                var tbSlots = toolbarPanel.GetComponentsInChildren<InventorySlotUI>(true);
                for (int i = 0; i < tbSlots.Length; i++)
                {
                    var s = tbSlots[i];
                    if (s == null) continue;
                    s.EnsureSlotVisualElements();
                }
            }

            // 2. Căn chỉnh BagPanel (Bảng 12 ô 4x3 trong túi, mở bằng phím [B])
            if (inventoryBagPanel != null)
            {
                RectTransform bagRT = inventoryBagPanel.GetComponent<RectTransform>();
                if (bagRT != null)
                {
                    bagRT.anchorMin = new Vector2(1f, 0f);
                    bagRT.anchorMax = new Vector2(1f, 0f);
                    bagRT.pivot     = new Vector2(1f, 0f);
                    // Đặt ngay trên Toolbar: 24px lề đáy + 80px Hotbar + 12px khoảng cách = 116px
                    bagRT.anchoredPosition = new Vector2(-24f, 116f);
                    bagRT.sizeDelta = new Vector2(4 * SLOT_SIZE + 3 * SPACING + 24f, 3 * SLOT_SIZE + 2 * SPACING + 56f);
                }

                // Áp dụng màu nền kính mờ #0B1118 (Alpha 80%) & viền 1px #1E293B (Alpha 40%)
                Image bagBg = inventoryBagPanel.GetComponent<Image>();
                if (bagBg != null)
                {
                    bagBg.color = new Color(0.043f, 0.067f, 0.094f, 0.80f); // #0B1118 (80%)
                }
                Outline bagOutline = inventoryBagPanel.GetComponent<Outline>();
                if (bagOutline == null) bagOutline = inventoryBagPanel.AddComponent<Outline>();
                if (bagOutline != null)
                {
                    bagOutline.enabled = true;
                    bagOutline.effectColor = new Color(0.118f, 0.161f, 0.231f, 0.40f); // #1E293B (40%)
                    bagOutline.effectDistance = new Vector2(1f, -1f);
                }

                GridLayoutGroup glg = inventoryBagPanel.GetComponent<GridLayoutGroup>();
                if (glg == null) glg = inventoryBagPanel.GetComponentInChildren<GridLayoutGroup>(true);
                if (glg != null)
                {
                    glg.padding.top = 42;
                    glg.padding.bottom = 12;
                    glg.padding.left = 12;
                    glg.padding.right = 12;
                    glg.cellSize = new Vector2(SLOT_SIZE, SLOT_SIZE);
                    glg.spacing = new Vector2(SPACING, SPACING);
                    glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                    glg.constraintCount = 4;
                    glg.childAlignment = TextAnchor.MiddleCenter;
                }

                // Tiêu đề Header: KHO TRANG BỊ (#DCE5EB) + [B] (#8492A6)
                var headerTxt = inventoryBagPanel.transform.Find("Header_Panel/Txt_Title") ?? inventoryBagPanel.transform.Find("Header_Panel");
                if (headerTxt != null)
                {
                    var tmp = headerTxt.GetComponent<TextMeshProUGUI>() ?? headerTxt.GetComponentInChildren<TextMeshProUGUI>();
                    if (tmp != null)
                    {
                        tmp.text = "KHO TRANG BỊ  <size=85%><color=#8492A6>[B]</color></size>";
                        tmp.color = new Color(0.863f, 0.898f, 0.922f, 1.00f); // #DCE5EB
                        tmp.fontSize = 14f;
                        tmp.fontStyle = FontStyles.Bold;
                        tmp.raycastTarget = false;
                    }
                }

                var bagSlots = inventoryBagPanel.GetComponentsInChildren<InventorySlotUI>(true);
                for (int i = 0; i < bagSlots.Length; i++)
                {
                    var s = bagSlots[i];
                    if (s == null) continue;
                    s.EnsureSlotVisualElements();
                }
            }

            // 3. Ghost Image khi kéo thả
            if (dragGhostImage != null)
            {
                RectTransform ghostRT = dragGhostImage.GetComponent<RectTransform>();
                if (ghostRT != null)
                {
                    ghostRT.sizeDelta = new Vector2(ICON_SIZE, ICON_SIZE);
                }
            }
        }

        private float _nextInventorySearchTime = 0f;

        public void EnsureInventorySource()
        {
            if (_inventorySource != null && _inventorySource.Object != null && _inventorySource.Object.IsValid) return;

            var pc = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            if (pc != null && pc.HasInputAuthority)
            {
                var inv = pc.GetComponent<InventoryManager>();
                if (inv != null)
                {
                    BindInventory(inv);
                    return;
                }
            }

            foreach (var inv in UnityEngine.Object.FindObjectsByType<InventoryManager>(FindObjectsSortMode.None))
            {
                if (inv.HasInputAuthority)
                {
                    BindInventory(inv);
                    return;
                }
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
            // Tự động tìm nguồn Inventory nếu chưa bind (Throttled 0.5s để tối ưu FPS)
            if (_inventorySource == null || _inventorySource.Object == null || !_inventorySource.Object.IsValid)
            {
                if (Time.unscaledTime >= _nextInventorySearchTime)
                {
                    _nextInventorySearchTime = Time.unscaledTime + 0.5f;
                    EnsureInventorySource();
                }
            }

            // Nhận diện phím bấm an toàn qua cả New Input System và Legacy Input Manager
            bool bPressed = false;
            bool escPressed = false;
            bool d1Pressed = false;
            bool d2Pressed = false;
            bool d3Pressed = false;
            bool d4Pressed = false;

            var kb = Keyboard.current;
            if (kb != null)
            {
                bPressed = kb.bKey.wasPressedThisFrame;
                escPressed = kb.escapeKey.wasPressedThisFrame;
                d1Pressed = kb.digit1Key.wasPressedThisFrame;
                d2Pressed = kb.digit2Key.wasPressedThisFrame;
                d3Pressed = kb.digit3Key.wasPressedThisFrame;
                d4Pressed = kb.digit4Key.wasPressedThisFrame;
            }

            try
            {
                if (Input.GetKeyDown(KeyCode.B)) bPressed = true;
                if (Input.GetKeyDown(KeyCode.Escape)) escPressed = true;
                if (Input.GetKeyDown(KeyCode.Alpha1)) d1Pressed = true;
                if (Input.GetKeyDown(KeyCode.Alpha2)) d2Pressed = true;
                if (Input.GetKeyDown(KeyCode.Alpha3)) d3Pressed = true;
                if (Input.GetKeyDown(KeyCode.Alpha4)) d4Pressed = true;
            }
            catch { }

            // ── Bật/tắt Bag bằng phím B (Tab dành cho Bảng nhiệm vụ, I dành cho Thông tin vật phẩm) ──
            if (bPressed)
            {
                ToggleBag();
            }

            // Đóng túi bằng phím Escape
            if (escPressed && IsBagOpen)
            {
                CloseBag();
            }

            // ── Chọn ô toolbar bằng phím 1-4 (Local UI) ─────────────────────
            if (d1Pressed) SelectSlot(0);
            if (d2Pressed) SelectSlot(1);
            if (d3Pressed) SelectSlot(2);
            if (d4Pressed) SelectSlot(3);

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

            if (inventoryBagPanel == null)
            {
                EnsureUIStructure();
            }

            if (inventoryBagPanel == null)
            {
                Debug.LogWarning("[InventoryUIManager] Không thể mở túi: Không tìm thấy inventoryBagPanel!");
                return;
            }

            bool nextActive = !inventoryBagPanel.activeSelf;
            inventoryBagPanel.SetActive(nextActive);
            IsBagOpen = nextActive;

            if (nextActive)
            {
                EnsureInventorySource();
                HandleInventoryChanged();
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

            EnsureInventorySource();
            if (_inventorySource != null)
            {
                _inventorySource.RequestSelectSlot(index);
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

        private bool _droppedOnSlot = false;

        public void OnSlotBeginDrag(InventorySlotUI slot, Sprite sprite)
        {
            if (slot == null || slot.CurrentItem.IsEmpty) return;

            _droppedOnSlot = false;
            _draggingSlot = slot;

            if (dragGhostImage != null)
            {
                dragGhostImage.raycastTarget = false;
                var cg = dragGhostImage.GetComponent<CanvasGroup>();
                if (cg == null) cg = dragGhostImage.gameObject.AddComponent<CanvasGroup>();
                cg.blocksRaycasts = false;
                cg.interactable = false;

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
            // Nếu không thả trúng ô nào => kéo ra ngoài giao diện để ném/vứt đồ ra sàn thế giới!
            if (!_droppedOnSlot && _draggingSlot != null)
            {
                EnsureInventorySource();
                if (_inventorySource != null)
                {
                    int dropIndex = _draggingSlot.slotIndex;
                    if (dropIndex >= 0 && dropIndex < _inventorySource.Items.Length)
                    {
                        var it = _inventorySource.Items[dropIndex];
                        if (!it.IsEmpty)
                        {
                            ItemData d = _inventorySource.itemDatabase != null ? _inventorySource.itemDatabase.GetById(it.ItemId.ToString()) : null;
                            string name = d != null ? d.itemName : it.ItemId.ToString();

                            _inventorySource.RequestDropItemAtSlot(dropIndex, isThrow: false);
                            ItemToastNotificationUI.ShowNotification($"Đã thả {name} xuống đất!");
                        }
                    }
                }
            }

            EndDrag();
        }

        public void EndDrag()
        {
            _draggingSlot = null;
            _droppedOnSlot = false;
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

            _droppedOnSlot = true;

            EnsureInventorySource();
            if (_inventorySource != null)
            {
                int indexA = _draggingSlot.slotIndex;
                int indexB = targetSlot.slotIndex;

                _inventorySource.RequestSwapItems(indexA, indexB);
            }

            EndDrag();
        }

        /// <summary>
        /// Di chuyển nhanh (Shift + Click hoặc Double Click):
        /// - Từ Túi (4-15) sang Toolbar (0-3) để cầm ra tay.
        /// - Từ Toolbar (0-3) sang Túi (4-15) để cất vào túi.
        /// </summary>
        public void QuickMoveItem(int fromIndex)
        {
            EnsureInventorySource();
            if (_inventorySource == null || fromIndex < 0 || fromIndex >= _inventorySource.Items.Length) return;

            var item = _inventorySource.Items[fromIndex];
            if (item.IsEmpty) return;

            ItemData data = _inventorySource.itemDatabase != null ? _inventorySource.itemDatabase.GetById(item.ItemId.ToString()) : null;
            string itemName = data != null ? data.itemName : item.ItemId.ToString();

            if (fromIndex >= TOOLBAR_SLOT_COUNT)
            {
                // Đang ở trong Túi => chuyển sang Toolbar để cầm ra tay
                int targetToolbarSlot = -1;
                for (int i = 0; i < TOOLBAR_SLOT_COUNT; i++)
                {
                    if (_inventorySource.Items[i].IsEmpty)
                    {
                        targetToolbarSlot = i;
                        break;
                    }
                }

                // Nếu Toolbar đầy, hoán đổi với ô Toolbar đang chọn
                if (targetToolbarSlot == -1)
                {
                    targetToolbarSlot = Mathf.Clamp(_currentSelectedSlot, 0, TOOLBAR_SLOT_COUNT - 1);
                }

                _inventorySource.RequestSwapItems(fromIndex, targetToolbarSlot);
                SelectSlot(targetToolbarSlot);
                ItemToastNotificationUI.ShowNotification($"Đã đưa {itemName} lên thanh phím tắt (Ô {targetToolbarSlot + 1})!");
            }
            else
            {
                // Đang ở Toolbar => cất vào Túi (ô trống đầu tiên từ 4 đến 15)
                int targetBagSlot = -1;
                for (int i = TOOLBAR_SLOT_COUNT; i < TOTAL_SLOTS && i < _inventorySource.Items.Length; i++)
                {
                    if (_inventorySource.Items[i].IsEmpty)
                    {
                        targetBagSlot = i;
                        break;
                    }
                }

                if (targetBagSlot != -1)
                {
                    _inventorySource.RequestSwapItems(fromIndex, targetBagSlot);
                    ItemToastNotificationUI.ShowNotification($"Đã cất {itemName} vào túi đồ!");
                }
                else
                {
                    ItemToastNotificationUI.ShowNotification("Túi đồ đã đầy!");
                }
            }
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
