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
    /// Manager quản lý hiển thị UI cho hệ thống Inventory (Túi + Toolbar) theo phong cách Sci-Fi Glassmorphism.
    /// - Thanh Hotbar (4 Slot góc dưới bên phải): Kích thước 54x54px, bo góc 10px kính tối mờ #071520 viền cyan neon mỏng.
    /// - Túi Đồ Lớn (TAB 12 ô): Khung kính bo góc 14px #05101A đặt ngay ngắn trên Hotbar, header "KHO VẬT PHẨM (TAB)".
    /// - Hiệu ứng Hover Tooltip hiển thị tên, loại và mô tả vật phẩm mượt mà.
    /// - Hỗ trợ kéo thả (Drag & Drop), chọn slot, click/chuột phải dùng đồ và đồng bộ mạng với InventoryManager.
    /// </summary>
    public class InventoryUIManager : MonoBehaviour
    {
        [Header("UI Panels")]
        public GameObject inventoryBagPanel; // Túi đồ lớn (Panel_InventoryGrid)
        public GameObject toolbarPanel;      // Toolbar ở dưới cùng (Panel_Toolbar)

        [Header("Slots Setup")]
        [Tooltip("Danh sách slot (0-3 là toolbar, 4-15 là 12 ô trong túi đồ)")]
        public InventorySlotUI[] slots;

        [Header("Tooltip")]
        public GameObject tooltipPanel;
        public TextMeshProUGUI tooltipTitleText;
        public TextMeshProUGUI tooltipTypeText;
        public TextMeshProUGUI tooltipDescText;

        [Header("Drag & Drop Visual")]
        public Canvas rootCanvas;
        private Image _dragGhostImage;
        private InventorySlotUI _draggingSlot;

        private InventoryManager _inventorySource;
        private int _currentSelectedSlot = 0;

        // Cache sprites procedural
        private static Sprite cachedHotbarNormal;
        private static Sprite cachedHotbarSelected;
        private static Sprite cachedHotbarHover;
        private static Sprite cachedBagNormal;
        private static Sprite cachedBagSelected;
        private static Sprite cachedBagHover;
        private static Sprite cachedBagPanelBg;
        private static Sprite cachedTooltipBg;

        private const int TOOLBAR_SLOT_COUNT = 4;
        private const int BAG_SLOT_COUNT = 12; // 4 cột x 3 hàng
        public const int TOTAL_SLOTS = TOOLBAR_SLOT_COUNT + BAG_SLOT_COUNT; // 16 ô

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoEnsureInventoryUIInScene()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (sceneName == "Dat_Lobby" || sceneName == "Dat_Login" || sceneName == "Login")
                return;

            EnsureInstanceInScene();
        }

        public static InventoryUIManager EnsureInstanceInScene()
        {
            var existing = FindFirstObjectByType<InventoryUIManager>();
            if (existing != null)
            {
                existing.EnsureUIStructure();
                return existing;
            }

            Canvas targetCanvas = null;
            var allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var c in allCanvases)
            {
                if (c.name.Contains("GameplayHUD") || c.name.Contains("PlayerStatus") || c.name.Contains("HUD"))
                {
                    targetCanvas = c;
                    break;
                }
            }
            if (targetCanvas == null && allCanvases.Length > 0)
            {
                foreach (var c in allCanvases)
                {
                    if (!c.name.Contains("Pause") && !c.name.Contains("Lobby") && !c.name.Contains("Login"))
                    {
                        targetCanvas = c;
                        break;
                    }
                }
            }

            if (targetCanvas == null)
            {
                GameObject cGO = new GameObject("Canvas_GameplayHUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                targetCanvas = cGO.GetComponent<Canvas>();
                targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                targetCanvas.sortingOrder = 40;
                var scaler = cGO.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
            }

            GameObject uiObj = new GameObject("InventoryUI", typeof(RectTransform), typeof(InventoryUIManager));
            uiObj.transform.SetParent(targetCanvas.transform, false);
            RectTransform rect = uiObj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var manager = uiObj.GetComponent<InventoryUIManager>();
            manager.rootCanvas = targetCanvas;
            manager.EnsureUIStructure();
            return manager;
        }

        private void Awake()
        {
            EnsureUIStructure();
            CreateDragGhost();

            if (inventoryBagPanel != null)
                inventoryBagPanel.SetActive(false);

            HideTooltip();
        }

        public void BindInventory(InventoryManager inv)
        {
            if (_inventorySource != null)
            {
                _inventorySource.OnInventoryChanged -= HandleInventoryChanged;
            }

            _inventorySource = inv;

            EnsureUIStructure();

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

            if (_inventorySource != null)
            {
                _inventorySource.OnInventoryChanged += HandleInventoryChanged;
                HandleInventoryChanged(); // Render ngay lần đầu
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
            if (_inventorySource != null && _inventorySource.SelectedSlotIndex != _currentSelectedSlot)
            {
                SetSelectedSlot(_inventorySource.SelectedSlotIndex);
            }
        }

        public void ToggleBag()
        {
            if (inventoryBagPanel == null) return;

            bool nextActive = !inventoryBagPanel.activeSelf;
            inventoryBagPanel.SetActive(nextActive);

            if (nextActive)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                EndDrag();
                HideTooltip();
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

        public void ShowTooltip(ItemData data, InventoryItem item, Vector3 slotWorldPos)
        {
            if (tooltipPanel == null) return;

            string itemName = data != null ? data.itemName : (!item.IsEmpty ? item.ItemId.ToString() : "");
            if (string.IsNullOrEmpty(itemName))
            {
                HideTooltip();
                return;
            }

            if (tooltipTitleText != null)
                tooltipTitleText.text = itemName;

            if (tooltipTypeText != null)
            {
                if (data != null)
                {
                    string typeStr = data.itemType switch
                    {
                        ItemType.Consumable => "VẬT PHẨM TIÊU HAO",
                        ItemType.Equipment => "TRANG BỊ BẢO HỘ",
                        ItemType.Key => "VẬT PHẨM NHIỆM VỤ",
                        ItemType.Weapon => "VŨ KHÍ",
                        ItemType.Resource => "NGUYÊN LIỆU",
                        ItemType.Ammo => "ĐẠN DƯỢC",
                        _ => "VẬT PHẨM"
                    };
                    tooltipTypeText.text = typeStr;
                }
                else
                {
                    tooltipTypeText.text = "VẬT PHẨM";
                }
            }

            if (tooltipDescText != null)
            {
                tooltipDescText.text = data != null && !string.IsNullOrEmpty(data.description)
                    ? data.description
                    : (item.Amount > 1 ? $"Số lượng: x{item.Amount}" : "Vật phẩm sinh tồn");
            }

            RectTransform ttRect = tooltipPanel.GetComponent<RectTransform>();
            if (ttRect != null && rootCanvas != null)
            {
                Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(null, slotWorldPos);
                RectTransform canvasRect = rootCanvas.GetComponent<RectTransform>();
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out Vector2 localPoint))
                {
                    // Đặt tooltip lệch sang trái và nhích lên trên một chút so với ô slot
                    ttRect.anchoredPosition = new Vector2(localPoint.x - 145f, localPoint.y + 25f);
                }
            }

            tooltipPanel.SetActive(true);
            tooltipPanel.transform.SetAsLastSibling();
        }

        public void HideTooltip()
        {
            if (tooltipPanel != null)
                tooltipPanel.SetActive(false);
        }

        // ─────────────────────────────── Kéo Thả (Drag & Drop) ─────────────────────────

        public void OnSlotBeginDrag(InventorySlotUI slot, Sprite sprite)
        {
            if (slot == null || slot.CurrentItem.IsEmpty) return;

            _draggingSlot = slot;

            if (_dragGhostImage != null)
            {
                _dragGhostImage.sprite = sprite;
                _dragGhostImage.gameObject.SetActive(true);
                _dragGhostImage.transform.SetAsLastSibling();
            }
        }

        public void OnSlotDrag(Vector2 screenPosition)
        {
            if (_dragGhostImage != null && _dragGhostImage.gameObject.activeSelf)
            {
                _dragGhostImage.transform.position = screenPosition;
            }
        }

        public void OnSlotEndDrag()
        {
            EndDrag();
        }

        public void EndDrag()
        {
            _draggingSlot = null;
            if (_dragGhostImage != null)
            {
                _dragGhostImage.gameObject.SetActive(false);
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

                Debug.Log($"<color=#00F5FF>[InventoryUIManager] Kéo thả hoán đổi ô {indexA} <-> ô {indexB}</color>");
                _inventorySource.RequestSwapItems(indexA, indexB);
            }

            EndDrag();
        }

        // ─────────────────────────────── Sử dụng vật phẩm ──────────────────────────────

        public void UseItem(int slotIndex)
        {
            if (_inventorySource != null)
            {
                Debug.Log($"<color=#22C55E>[InventoryUIManager] Yêu cầu sử dụng vật phẩm tại ô {slotIndex}</color>");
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
        }

        // ─────────────────────────────── Tự Động Xây Dựng UI Sci-Fi ───────────────────

        public void EnsureUIStructure()
        {
            if (rootCanvas == null)
                rootCanvas = GetComponentInParent<Canvas>();

            TMP_FontAsset font = GetBestVietnameseFont();
            EnsureSprites();

            // 1. Panel Hotbar (4 Slot 54x54px góc dưới bên phải)
            float slotSize = 54f;
            float slotSpacing = 8f;
            float hotbarWidth = TOOLBAR_SLOT_COUNT * slotSize + (TOOLBAR_SLOT_COUNT - 1) * slotSpacing; // 240px
            float hotbarHeight = slotSize;

            if (toolbarPanel == null)
            {
                Transform t = transform.Find("ToolbarPanel");
                if (t == null) t = transform.Find("Panel_Toolbar");
                if (t != null) toolbarPanel = t.gameObject;
            }

            if (toolbarPanel == null)
            {
                toolbarPanel = new GameObject("Panel_Toolbar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                toolbarPanel.transform.SetParent(transform, false);
            }

            RectTransform tbRect = toolbarPanel.GetComponent<RectTransform>();
            tbRect.anchorMin = new Vector2(1f, 0f);
            tbRect.anchorMax = new Vector2(1f, 0f);
            tbRect.pivot = new Vector2(1f, 0f);
            tbRect.sizeDelta = new Vector2(hotbarWidth, hotbarHeight);
            tbRect.anchoredPosition = new Vector2(-24f, 24f);

            var hg = toolbarPanel.GetComponent<HorizontalLayoutGroup>();
            if (hg == null) hg = toolbarPanel.AddComponent<HorizontalLayoutGroup>();
            hg.childControlWidth = false;
            hg.childControlHeight = false;
            hg.childForceExpandWidth = false;
            hg.childForceExpandHeight = false;
            hg.childAlignment = TextAnchor.MiddleRight;
            hg.spacing = slotSpacing;

            // 2. Panel Túi Đồ Lớn (12 Slot góc dưới bên phải, ngay trên Hotbar)
            float bagWidth = 272f;
            float bagHeight = 244f;

            if (inventoryBagPanel == null)
            {
                Transform t = transform.Find("BagPanel");
                if (t == null) t = transform.Find("Panel_InventoryGrid");
                if (t != null) inventoryBagPanel = t.gameObject;
            }

            if (inventoryBagPanel == null)
            {
                inventoryBagPanel = new GameObject("Panel_InventoryGrid", typeof(RectTransform), typeof(Image));
                inventoryBagPanel.transform.SetParent(transform, false);
            }

            RectTransform bagRect = inventoryBagPanel.GetComponent<RectTransform>();
            bagRect.anchorMin = new Vector2(1f, 0f);
            bagRect.anchorMax = new Vector2(1f, 0f);
            bagRect.pivot = new Vector2(1f, 0f);
            bagRect.sizeDelta = new Vector2(bagWidth, bagHeight);
            bagRect.anchoredPosition = new Vector2(-24f, 24f + hotbarHeight + 14f); // 92px từ đáy

            Image bagBg = inventoryBagPanel.GetComponent<Image>();
            if (bagBg == null) bagBg = inventoryBagPanel.AddComponent<Image>();
            bagBg.sprite = cachedBagPanelBg;
            bagBg.type = Image.Type.Sliced;
            bagBg.color = Color.white;

            // Dọn outline thô cũ nếu có
            var oldOutline = inventoryBagPanel.GetComponent<Outline>();
            if (oldOutline != null) DestroyImmediate(oldOutline);

            // Header "KHO VẬT PHẨM (TAB)"
            Transform headerT = inventoryBagPanel.transform.Find("Txt_Header");
            if (headerT == null)
            {
                GameObject headerObj = new GameObject("Txt_Header", typeof(RectTransform));
                headerObj.transform.SetParent(inventoryBagPanel.transform, false);
                RectTransform hr = headerObj.GetComponent<RectTransform>();
                hr.anchorMin = new Vector2(0f, 1f);
                hr.anchorMax = new Vector2(1f, 1f);
                hr.pivot = new Vector2(0.5f, 1f);
                hr.anchoredPosition = new Vector2(0f, -8f);
                hr.sizeDelta = new Vector2(0f, 22f);

                TextMeshProUGUI hTxt = headerObj.AddComponent<TextMeshProUGUI>();
                if (font != null) hTxt.font = font;
                hTxt.text = "KHO VẬT PHẨM (TAB)";
                hTxt.fontSize = 12;
                hTxt.fontStyle = FontStyles.Bold;
                hTxt.characterSpacing = 1.5f;
                hTxt.color = new Color(0f, 0.96f, 1f, 0.9f);
                hTxt.alignment = TextAlignmentOptions.Center;
            }

            Transform dividerT = inventoryBagPanel.transform.Find("Line_HeaderDivider");
            if (dividerT == null)
            {
                GameObject divObj = new GameObject("Line_HeaderDivider", typeof(RectTransform), typeof(Image));
                divObj.transform.SetParent(inventoryBagPanel.transform, false);
                RectTransform dr = divObj.GetComponent<RectTransform>();
                dr.anchorMin = new Vector2(0.5f, 1f);
                dr.anchorMax = new Vector2(0.5f, 1f);
                dr.pivot = new Vector2(0.5f, 1f);
                dr.anchoredPosition = new Vector2(0f, -32f);
                dr.sizeDelta = new Vector2(244f, 1.2f);

                Image dImg = divObj.GetComponent<Image>();
                dImg.color = new Color(0f, 0.85f, 1f, 0.35f);
            }

            // Grid Container cho 12 slot túi
            Transform gridT = inventoryBagPanel.transform.Find("Container_Grid");
            if (gridT == null)
            {
                GameObject gridObj = new GameObject("Container_Grid", typeof(RectTransform), typeof(GridLayoutGroup));
                gridObj.transform.SetParent(inventoryBagPanel.transform, false);
                gridT = gridObj.transform;
            }

            RectTransform gr = gridT.GetComponent<RectTransform>();
            gr.anchorMin = Vector2.zero;
            gr.anchorMax = Vector2.one;
            gr.offsetMin = new Vector2(14f, 14f);
            gr.offsetMax = new Vector2(-14f, -38f);

            var glg = gridT.GetComponent<GridLayoutGroup>();
            if (glg == null) glg = gridT.gameObject.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(slotSize, slotSize);
            glg.spacing = new Vector2(slotSpacing, slotSpacing);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 4;
            glg.childAlignment = TextAnchor.MiddleCenter;

            // 3. Khởi tạo 16 Slots (0-3: Toolbar, 4-15: Bag)
            if (slots == null || slots.Length != TOTAL_SLOTS)
            {
                slots = new InventorySlotUI[TOTAL_SLOTS];
            }

            // Xây dựng 4 slot toolbar
            for (int i = 0; i < TOOLBAR_SLOT_COUNT; i++)
            {
                string slotName = $"Slot_Toolbar_{i}";
                Transform sT = toolbarPanel.transform.Find(slotName);
                if (sT == null && i < toolbarPanel.transform.childCount)
                {
                    sT = toolbarPanel.transform.GetChild(i);
                    sT.name = slotName;
                }

                InventorySlotUI slotUI = null;
                if (sT == null)
                {
                    slotUI = CreateSlotGameObject(toolbarPanel.transform, slotName, slotSize, isToolbar: true, slotIndex: i, font);
                }
                else
                {
                    slotUI = sT.GetComponent<InventorySlotUI>();
                    if (slotUI == null) slotUI = sT.gameObject.AddComponent<InventorySlotUI>();
                    ReconfigureSlotVisuals(slotUI, slotSize, isToolbar: true, slotIndex: i, font);
                }

                slots[i] = slotUI;
            }

            // Xây dựng 12 slot túi
            for (int i = 0; i < BAG_SLOT_COUNT; i++)
            {
                int globalIndex = TOOLBAR_SLOT_COUNT + i;
                string slotName = $"Slot_Bag_{i}";
                Transform sT = gridT.Find(slotName);
                if (sT == null && i < gridT.childCount)
                {
                    sT = gridT.GetChild(i);
                    sT.name = slotName;
                }

                InventorySlotUI slotUI = null;
                if (sT == null)
                {
                    slotUI = CreateSlotGameObject(gridT, slotName, slotSize, isToolbar: false, slotIndex: globalIndex, font);
                }
                else
                {
                    slotUI = sT.GetComponent<InventorySlotUI>();
                    if (slotUI == null) slotUI = sT.gameObject.AddComponent<InventorySlotUI>();
                    ReconfigureSlotVisuals(slotUI, slotSize, isToolbar: false, slotIndex: globalIndex, font);
                }

                slots[globalIndex] = slotUI;
            }

            // 4. Panel Tooltip
            EnsureTooltipPanel(font);
        }

        private void EnsureTooltipPanel(TMP_FontAsset font)
        {
            if (tooltipPanel == null)
            {
                Transform t = transform.Find("Panel_ItemTooltip");
                if (t != null) tooltipPanel = t.gameObject;
            }

            if (tooltipPanel == null)
            {
                tooltipPanel = new GameObject("Panel_ItemTooltip", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                tooltipPanel.transform.SetParent(transform, false);
            }

            RectTransform tr = tooltipPanel.GetComponent<RectTransform>();
            tr.sizeDelta = new Vector2(210f, 85f);
            tr.pivot = new Vector2(1f, 0.5f);

            Image bg = tooltipPanel.GetComponent<Image>();
            bg.sprite = cachedTooltipBg;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;

            CanvasGroup cg = tooltipPanel.GetComponent<CanvasGroup>();
            cg.blocksRaycasts = false;

            // Title
            Transform titleT = tooltipPanel.transform.Find("Txt_Title");
            if (titleT == null)
            {
                GameObject tObj = new GameObject("Txt_Title", typeof(RectTransform));
                tObj.transform.SetParent(tooltipPanel.transform, false);
                RectTransform r = tObj.GetComponent<RectTransform>();
                r.anchorMin = new Vector2(0f, 1f);
                r.anchorMax = new Vector2(1f, 1f);
                r.pivot = new Vector2(0f, 1f);
                r.anchoredPosition = new Vector2(12f, -8f);
                r.sizeDelta = new Vector2(-24f, 20f);

                tooltipTitleText = tObj.AddComponent<TextMeshProUGUI>();
                if (font != null) tooltipTitleText.font = font;
                tooltipTitleText.fontSize = 13;
                tooltipTitleText.fontStyle = FontStyles.Bold;
                tooltipTitleText.color = new Color(0f, 0.96f, 1f, 1f);
            }
            else
            {
                tooltipTitleText = titleT.GetComponent<TextMeshProUGUI>();
            }

            // Type
            Transform typeT = tooltipPanel.transform.Find("Txt_Type");
            if (typeT == null)
            {
                GameObject tyObj = new GameObject("Txt_Type", typeof(RectTransform));
                tyObj.transform.SetParent(tooltipPanel.transform, false);
                RectTransform r = tyObj.GetComponent<RectTransform>();
                r.anchorMin = new Vector2(0f, 1f);
                r.anchorMax = new Vector2(1f, 1f);
                r.pivot = new Vector2(0f, 1f);
                r.anchoredPosition = new Vector2(12f, -28f);
                r.sizeDelta = new Vector2(-24f, 16f);

                tooltipTypeText = tyObj.AddComponent<TextMeshProUGUI>();
                if (font != null) tooltipTypeText.font = font;
                tooltipTypeText.fontSize = 10;
                tooltipTypeText.fontStyle = FontStyles.Bold;
                tooltipTypeText.color = new Color(1f, 0.72f, 0.05f, 0.9f);
            }
            else
            {
                tooltipTypeText = typeT.GetComponent<TextMeshProUGUI>();
            }

            // Desc
            Transform descT = tooltipPanel.transform.Find("Txt_Desc");
            if (descT == null)
            {
                GameObject dObj = new GameObject("Txt_Desc", typeof(RectTransform));
                dObj.transform.SetParent(tooltipPanel.transform, false);
                RectTransform r = dObj.GetComponent<RectTransform>();
                r.anchorMin = new Vector2(0f, 0f);
                r.anchorMax = new Vector2(1f, 1f);
                r.offsetMin = new Vector2(12f, 8f);
                r.offsetMax = new Vector2(-12f, -44f);

                tooltipDescText = dObj.AddComponent<TextMeshProUGUI>();
                if (font != null) tooltipDescText.font = font;
                tooltipDescText.fontSize = 10;
                tooltipDescText.color = new Color(0.8f, 0.85f, 0.9f, 0.9f);
                tooltipDescText.textWrappingMode = TextWrappingModes.Normal;
            }
            else
            {
                tooltipDescText = descT.GetComponent<TextMeshProUGUI>();
            }

            tooltipPanel.SetActive(false);
        }

        private InventorySlotUI CreateSlotGameObject(Transform parent, string name, float size, bool isToolbar, int slotIndex, TMP_FontAsset font)
        {
            GameObject slotObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InventorySlotUI), typeof(LayoutElement));
            slotObj.transform.SetParent(parent, false);

            var slotUI = slotObj.GetComponent<InventorySlotUI>();
            ReconfigureSlotVisuals(slotUI, size, isToolbar, slotIndex, font);
            return slotUI;
        }

        private void ReconfigureSlotVisuals(InventorySlotUI slotUI, float size, bool isToolbar, int slotIndex, TMP_FontAsset font)
        {
            slotUI.slotIndex = slotIndex;
            slotUI.parentUIManager = this;

            // Xóa component Outline thô sơ cũ nếu có
            var oldOutline = slotUI.GetComponent<Outline>();
            if (oldOutline != null) DestroyImmediate(oldOutline);

            var le = slotUI.GetComponent<LayoutElement>();
            if (le == null) le = slotUI.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = size;
            le.preferredHeight = size;

            RectTransform r = slotUI.GetComponent<RectTransform>();
            r.sizeDelta = new Vector2(size, size);

            // Gán sprites Sci-Fi Glassmorphism
            slotUI.sprNormal = isToolbar ? cachedHotbarNormal : cachedBagNormal;
            slotUI.sprSelected = isToolbar ? cachedHotbarSelected : cachedBagSelected;
            slotUI.sprHover = isToolbar ? cachedHotbarHover : cachedBagHover;

            Image bg = slotUI.GetComponent<Image>();
            bg.sprite = slotUI.sprNormal;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            slotUI.slotBgImage = bg;

            // Highlight viền sáng khi Selected
            Transform hlT = slotUI.transform.Find("SelectionHighlight");
            if (hlT == null)
            {
                GameObject hlObj = new GameObject("SelectionHighlight", typeof(RectTransform), typeof(Image));
                hlObj.transform.SetParent(slotUI.transform, false);
                hlT = hlObj.transform;
            }

            RectTransform hlr = hlT.GetComponent<RectTransform>();
            hlr.anchorMin = Vector2.zero;
            hlr.anchorMax = Vector2.one;
            hlr.offsetMin = Vector2.zero;
            hlr.offsetMax = Vector2.zero;

            Image hlImg = hlT.GetComponent<Image>();
            hlImg.sprite = slotUI.sprSelected;
            hlImg.type = Image.Type.Sliced;
            hlImg.color = Color.white;
            hlImg.raycastTarget = false;
            slotUI.selectionHighlight = hlImg;
            hlT.gameObject.SetActive(false);

            // Icon - căn giữa có padding 6px
            Transform iconT = slotUI.transform.Find("Icon");
            if (iconT == null)
            {
                GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(slotUI.transform, false);
                iconT = iconObj.transform;
            }

            RectTransform ir = iconT.GetComponent<RectTransform>();
            ir.anchorMin = Vector2.zero;
            ir.anchorMax = Vector2.one;
            ir.offsetMin = new Vector2(6f, 6f);
            ir.offsetMax = new Vector2(-6f, -6f);

            Image iconImg = iconT.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.enabled = false;
            iconImg.raycastTarget = false;
            slotUI.slotIcon = iconImg;

            // Amount Text (Bottom Right)
            Transform amtT = slotUI.transform.Find("AmountText");
            if (amtT == null)
            {
                GameObject amtObj = new GameObject("AmountText", typeof(RectTransform));
                amtObj.transform.SetParent(slotUI.transform, false);
                amtT = amtObj.transform;
            }

            RectTransform ar = amtT.GetComponent<RectTransform>();
            ar.anchorMin = new Vector2(0f, 0f);
            ar.anchorMax = new Vector2(1f, 0.4f);
            ar.offsetMin = new Vector2(3f, 2f);
            ar.offsetMax = new Vector2(-4f, 0f);

            var amtTmp = amtT.GetComponent<TextMeshProUGUI>();
            if (amtTmp == null) amtTmp = amtT.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) amtTmp.font = font;
            amtTmp.alignment = TextAlignmentOptions.BottomRight;
            amtTmp.fontSize = 11;
            amtTmp.fontStyle = FontStyles.Bold;
            amtTmp.color = Color.white;
            amtTmp.text = "";
            amtTmp.raycastTarget = false;
            slotUI.slotAmountText = amtTmp;

            // Hotkey Badge cho 4 ô Toolbar (1, 2, 3, 4)
            if (isToolbar)
            {
                Transform hkT = slotUI.transform.Find("HotkeyText");
                if (hkT == null)
                {
                    GameObject hkObj = new GameObject("HotkeyText", typeof(RectTransform));
                    hkObj.transform.SetParent(slotUI.transform, false);
                    hkT = hkObj.transform;
                }

                RectTransform hkr = hkT.GetComponent<RectTransform>();
                hkr.anchorMin = new Vector2(0f, 0.6f);
                hkr.anchorMax = new Vector2(0.4f, 1f);
                hkr.offsetMin = new Vector2(4f, 0f);
                hkr.offsetMax = new Vector2(0f, -3f);

                var hkTmp = hkT.GetComponent<TextMeshProUGUI>();
                if (hkTmp == null) hkTmp = hkT.gameObject.AddComponent<TextMeshProUGUI>();
                if (font != null) hkTmp.font = font;
                hkTmp.alignment = TextAlignmentOptions.TopLeft;
                hkTmp.fontSize = 10;
                hkTmp.fontStyle = FontStyles.Bold;
                hkTmp.color = new Color(0f, 0.96f, 1f, 0.75f);
                hkTmp.text = (slotIndex + 1).ToString();
                hkTmp.raycastTarget = false;
                slotUI.slotHotkeyText = hkTmp;
            }

            // NameText ẩn hoặc giữ kín không đè lên slot
            Transform nameT = slotUI.transform.Find("NameText");
            if (nameT != null)
            {
                var nTmp = nameT.GetComponent<TextMeshProUGUI>();
                if (nTmp != null)
                {
                    nTmp.text = "";
                    nTmp.enabled = false;
                    slotUI.slotNameText = nTmp;
                }
            }

            // Đảm bảo thứ tự vẽ: Background -> SelectionHighlight -> Icon -> Hotkey -> Amount
            hlT.SetAsFirstSibling();
            iconT.SetSiblingIndex(1);
            amtT.SetAsLastSibling();

            slotUI.UpdateVisualState();
        }

        private void CreateDragGhost()
        {
            if (_dragGhostImage != null) return;

            GameObject ghostObj = new GameObject("Inventory_DragGhost", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            if (rootCanvas != null)
                ghostObj.transform.SetParent(rootCanvas.transform, false);
            else
                ghostObj.transform.SetParent(transform, false);

            _dragGhostImage = ghostObj.GetComponent<Image>();
            _dragGhostImage.raycastTarget = false;
            _dragGhostImage.preserveAspect = true;

            CanvasGroup cg = ghostObj.GetComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.alpha = 0.8f;

            RectTransform rect = ghostObj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(54f, 54f);

            ghostObj.SetActive(false);
        }

        private static void EnsureSprites()
        {
            // Hotbar Sprites (54x54, bo góc 10px)
            if (cachedHotbarNormal == null)
            {
                cachedHotbarNormal = CreateRoundedSprite(64, 10,
                    new Color(0.027f, 0.082f, 0.125f, 0.82f), // #071520 alpha 0.8
                    new Color(0f, 0.96f, 1f, 0.32f),          // #00F5FF alpha 0.3 viền mỏng
                    1.5f);
            }
            if (cachedHotbarSelected == null)
            {
                cachedHotbarSelected = CreateRoundedSprite(64, 10,
                    new Color(0.05f, 0.17f, 0.25f, 0.95f),    // Nền sáng hơn một chút
                    new Color(0f, 1f, 1f, 1f),                 // Viền rực sáng Cyan neon #00FFFF
                    2.2f);
            }
            if (cachedHotbarHover == null)
            {
                cachedHotbarHover = CreateRoundedSprite(64, 10,
                    new Color(0.04f, 0.13f, 0.20f, 0.90f),
                    new Color(0f, 0.96f, 1f, 0.75f),          // Viền hover sáng rõ
                    1.8f);
            }

            // Bag Slots Sprites (54x54, bo góc 8px)
            if (cachedBagNormal == null)
            {
                cachedBagNormal = CreateRoundedSprite(64, 8,
                    new Color(0.027f, 0.082f, 0.125f, 0.82f),
                    new Color(0f, 0.96f, 1f, 0.30f),
                    1.5f);
            }
            if (cachedBagSelected == null)
            {
                cachedBagSelected = CreateRoundedSprite(64, 8,
                    new Color(0.05f, 0.17f, 0.25f, 0.95f),
                    new Color(0f, 1f, 1f, 1f),
                    2.0f);
            }
            if (cachedBagHover == null)
            {
                cachedBagHover = CreateRoundedSprite(64, 8,
                    new Color(0.04f, 0.13f, 0.20f, 0.90f),
                    new Color(0f, 0.96f, 1f, 0.75f),
                    1.8f);
            }

            // Panel_InventoryGrid (bo góc 14px, #05101A alpha 0.85, viền cyan mỏng)
            if (cachedBagPanelBg == null)
            {
                cachedBagPanelBg = CreateRoundedSprite(64, 14,
                    new Color(0.020f, 0.063f, 0.102f, 0.88f), // #05101A
                    new Color(0f, 0.96f, 1f, 0.45f),           // Viền cyan neon sáng mỏng
                    1.8f);
            }

            // Tooltip Background
            if (cachedTooltipBg == null)
            {
                cachedTooltipBg = CreateRoundedSprite(64, 10,
                    new Color(0.012f, 0.045f, 0.075f, 0.95f),
                    new Color(0f, 0.96f, 1f, 0.65f),
                    1.5f);
            }
        }

        private static TMP_FontAsset GetBestVietnameseFont()
        {
            var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            if (fonts != null)
            {
                foreach (var f in fonts)
                {
                    if (f != null && (f.name.Contains("Nunito") || f.name.Contains("SVN-Avo")))
                        return f;
                }
            }
            return TMPro.TMP_Settings.defaultFontAsset;
        }

        public static Sprite CreateRoundedSprite(int size, int radius, Color fill, Color border, float borderWidth = 1.5f)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            float r = radius;
            float minC = r;
            float maxC = size - r - 1f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x, minC, maxC);
                    float cy = Mathf.Clamp(y, minC, maxC);
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));

                    Color c = Color.clear;
                    if (d <= r)
                    {
                        if (borderWidth > 0f && d >= (r - borderWidth))
                        {
                            float t = Mathf.Clamp01((r - d) / 1.0f);
                            c = Color.Lerp(border, fill, t);
                        }
                        else
                        {
                            c = fill;
                        }

                        if (d > r - 1.0f)
                        {
                            float aa = Mathf.Clamp01(r - d);
                            c.a *= aa;
                        }
                    }
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
        }
    }
}
