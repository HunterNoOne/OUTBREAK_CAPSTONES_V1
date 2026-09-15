#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Outbreak.UI;

namespace Outbreak.Editor
{
    [CustomEditor(typeof(InventoryUIManager))]
    public class InventoryUIManagerEditor : UnityEditor.Editor
    {
        // ==== Cấu hình bố cục ====
        private const int SLOT_SIZE = 80;
        private const int SLOT_SPACING = 10;
        private const int TOOLBAR_SLOT_COUNT = 4;   // 4 ô toolbar
        private const int BAG_COLUMNS = 4;           // trùng số cột với toolbar để 2 khối canh thẳng hàng
        private const int BAG_ROWS = 3;              // số hàng của túi đồ (chỉnh tuỳ ý)
        private const int SCREEN_MARGIN = 20;        // khoảng cách từ mép màn hình
        private const int PANEL_GAP = 10;             // khoảng cách giữa BagPanel và ToolbarPanel

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            InventoryUIManager manager = (InventoryUIManager)target;

            GUILayout.Space(10);
            if (GUILayout.Button("Auto Generate & Bind UI Slots", GUILayout.Height(30)))
            {
                GenerateUI(manager);
            }
        }

        [MenuItem("Outbreak/Inventory/Create Inventory UI in Current Scene")]
        public static void CreateInventoryUIInScene()
        {
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasGO = new GameObject("InventoryCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = canvasGO.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasGO.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
            }

            InventoryUIManager manager = canvas.GetComponentInChildren<InventoryUIManager>(true);
            if (manager == null)
            {
                GameObject uiObj = new GameObject("InventoryUI", typeof(RectTransform), typeof(InventoryUIManager));
                uiObj.transform.SetParent(canvas.transform, false);
                manager = uiObj.GetComponent<InventoryUIManager>();
            }

            var editor = (InventoryUIManagerEditor)CreateEditor(manager);
            editor.GenerateUI(manager);
            DestroyImmediate(editor);
            Debug.Log("<color=green>[Inventory] Đã tự động tạo và liên kết giao diện Inventory UI cho Scene!</color>");
        }

        private void GenerateUI(InventoryUIManager manager)
        {
            Undo.RegisterCompleteObjectUndo(manager, "Auto Setup Inventory UI");

            float toolbarWidth = TOOLBAR_SLOT_COUNT * SLOT_SIZE + (TOOLBAR_SLOT_COUNT - 1) * SLOT_SPACING;
            float toolbarHeight = SLOT_SIZE;
            float bagWidth = BAG_COLUMNS * SLOT_SIZE + (BAG_COLUMNS - 1) * SLOT_SPACING + 20; // +padding nền
            float bagHeight = BAG_ROWS * SLOT_SIZE + (BAG_ROWS - 1) * SLOT_SPACING + 20;

            // 1. Toolbar Panel — neo GÓC DƯỚI-PHẢI màn hình
            if (manager.toolbarPanel == null)
            {
                GameObject tb = new GameObject("ToolbarPanel", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                tb.transform.SetParent(manager.transform, false);
                manager.toolbarPanel = tb;

                var rect = tb.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(1f, 0f);
                rect.anchorMax = new Vector2(1f, 0f);
                rect.pivot = new Vector2(1f, 0f);
                rect.sizeDelta = new Vector2(toolbarWidth, toolbarHeight);
                rect.anchoredPosition = new Vector2(-SCREEN_MARGIN, SCREEN_MARGIN);

                var hg = tb.GetComponent<HorizontalLayoutGroup>();
                hg.childControlWidth = true;
                hg.childControlHeight = true;
                hg.childForceExpandWidth = false;
                hg.childForceExpandHeight = false;
                hg.childAlignment = TextAnchor.MiddleRight;
                hg.spacing = SLOT_SPACING;
            }

            // 2. Bag Panel — nằm NGAY PHÍA TRÊN Toolbar, canh phải cùng cạnh
            if (manager.inventoryBagPanel == null)
            {
                GameObject bag = new GameObject("BagPanel", typeof(RectTransform), typeof(Image), typeof(GridLayoutGroup));
                bag.transform.SetParent(manager.transform, false);
                manager.inventoryBagPanel = bag;

                var bagRect = bag.GetComponent<RectTransform>();
                bagRect.anchorMin = new Vector2(1f, 0f);
                bagRect.anchorMax = new Vector2(1f, 0f);
                bagRect.pivot = new Vector2(1f, 0f);
                bagRect.sizeDelta = new Vector2(bagWidth, bagHeight);
                // Nằm ngay trên toolbar: y = margin đáy + chiều cao toolbar + khoảng cách giữa 2 panel
                bagRect.anchoredPosition = new Vector2(-SCREEN_MARGIN, SCREEN_MARGIN + toolbarHeight + PANEL_GAP);

                var bagBg = bag.GetComponent<Image>();
                bagBg.color = new Color(1f, 1f, 1f, 1f); // nền trắng, viền đen giống bản vẽ tay
                var bagOutline = bag.AddComponent<Outline>();
                bagOutline.effectColor = Color.black;
                bagOutline.effectDistance = new Vector2(2f, -2f);

                var glg = bag.GetComponent<GridLayoutGroup>();
                glg.padding = new RectOffset(10, 10, 10, 10);
                glg.cellSize = new Vector2(SLOT_SIZE, SLOT_SIZE);
                glg.spacing = new Vector2(SLOT_SPACING, SLOT_SPACING);
                glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                glg.constraintCount = BAG_COLUMNS;
                glg.childAlignment = TextAnchor.UpperLeft;

                bag.SetActive(false); // Ẩn lúc đầu, bấm phím (Tab/I...) để mở
            }

            // 3. Xóa các slot cũ (nếu có) để tạo lại
            if (manager.slots != null)
            {
                foreach (var slot in manager.slots)
                {
                    if (slot != null && slot.gameObject != null)
                    {
                        DestroyImmediate(slot.gameObject);
                    }
                }
            }

            // 4. Tạo Slots (Toolbar + Bag)
            int bagSlotCount = BAG_COLUMNS * BAG_ROWS;
            int totalSlots = TOOLBAR_SLOT_COUNT + bagSlotCount;
            manager.slots = new InventorySlotUI[totalSlots];

            for (int i = 0; i < totalSlots; i++)
            {
                bool isToolbar = i < TOOLBAR_SLOT_COUNT;
                Transform parent = isToolbar ? manager.toolbarPanel.transform : manager.inventoryBagPanel.transform;
                string prefix = isToolbar ? "ToolbarSlot_" : "BagSlot_";

                // Ô đầu tiên (index 0) mặc định được "chọn" giống bản vẽ (ô tô đen)
                bool isSelectedPreview = isToolbar && i == 0;

                InventorySlotUI slotUI = CreateSlot(parent, prefix + i, isSelectedPreview);
                manager.slots[i] = slotUI;
            }

            EditorUtility.SetDirty(manager);
            Debug.Log($"Đã tạo {totalSlots} Slot UI ({TOOLBAR_SLOT_COUNT} toolbar + {bagSlotCount} bag), bố cục góc dưới-phải!");
        }

        private InventorySlotUI CreateSlot(Transform parent, string name, bool selectedPreview)
        {
            GameObject slotObj = new GameObject(name, typeof(RectTransform), typeof(Image),
                typeof(InventorySlotUI), typeof(LayoutElement));
            slotObj.transform.SetParent(parent, false);

            var layoutElement = slotObj.GetComponent<LayoutElement>();
            layoutElement.preferredWidth = SLOT_SIZE;
            layoutElement.preferredHeight = SLOT_SIZE;

            // Nền slot: trắng + viền đen dày, giống style bản vẽ tay (ô vuông viền đen)
            var bgImage = slotObj.GetComponent<Image>();
            bgImage.color = Color.white;
            var outline = slotObj.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(2f, -2f);

            InventorySlotUI slotUI = slotObj.GetComponent<InventorySlotUI>();

            // Highlight/Selection — ô phủ đen khi đang được chọn (giống ô thứ 2 tô đen trong bản vẽ)
            GameObject highlightObj = new GameObject("SelectionHighlight", typeof(RectTransform), typeof(Image));
            highlightObj.transform.SetParent(slotObj.transform, false);
            var hlRect = highlightObj.GetComponent<RectTransform>();
            hlRect.anchorMin = Vector2.zero;
            hlRect.anchorMax = Vector2.one;
            hlRect.offsetMin = new Vector2(4, 4);
            hlRect.offsetMax = new Vector2(-4, -4);
            var hlImage = highlightObj.GetComponent<Image>();
            hlImage.color = Color.black;
            highlightObj.SetActive(selectedPreview);
            // Lưu ý: nếu InventorySlotUI có field kiểu Image/GameObject để quản lý trạng thái chọn
            // (vd. public Image selectionHighlight;), gán slotUI.selectionHighlight = hlImage; tại đây.

            // Icon
            GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(slotObj.transform, false);
            var iconRect = iconObj.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.1f, 0.15f);
            iconRect.anchorMax = new Vector2(0.9f, 0.85f);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
            slotUI.slotIcon = iconObj.GetComponent<Image>();
            slotUI.slotIcon.color = Color.white;
            slotUI.slotIcon.preserveAspect = true;
            slotUI.slotIcon.enabled = false;
            iconObj.transform.SetAsLastSibling(); // icon vẽ trên highlight

            // Name Text
            GameObject nameObj = new GameObject("NameText", typeof(RectTransform), typeof(TextMeshProUGUI));
            nameObj.transform.SetParent(slotObj.transform, false);
            var nameRect = nameObj.GetComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0, 0.78f);
            nameRect.anchorMax = new Vector2(1, 1f);
            nameRect.offsetMin = new Vector2(4, 0);
            nameRect.offsetMax = new Vector2(-4, -2);
            var tmpName = nameObj.GetComponent<TextMeshProUGUI>();
            tmpName.alignment = TextAlignmentOptions.TopLeft;
            tmpName.enableAutoSizing = true;
            tmpName.fontSizeMin = 6;
            tmpName.fontSizeMax = 11;
            tmpName.color = Color.black;
            tmpName.text = "";
            slotUI.slotNameText = tmpName;
            nameObj.transform.SetAsLastSibling();

            // Amount Text
            GameObject amountObj = new GameObject("AmountText", typeof(RectTransform), typeof(TextMeshProUGUI));
            amountObj.transform.SetParent(slotObj.transform, false);
            var amountRect = amountObj.GetComponent<RectTransform>();
            amountRect.anchorMin = new Vector2(0, 0);
            amountRect.anchorMax = new Vector2(1, 0.28f);
            amountRect.offsetMin = new Vector2(4, 2);
            amountRect.offsetMax = new Vector2(-4, 0);
            var tmpAmount = amountObj.GetComponent<TextMeshProUGUI>();
            tmpAmount.alignment = TextAlignmentOptions.BottomRight;
            tmpAmount.fontSize = 14;
            tmpAmount.fontStyle = FontStyles.Bold;
            tmpAmount.color = Color.black;
            tmpAmount.text = "";
            slotUI.slotAmountText = tmpAmount;
            amountObj.transform.SetAsLastSibling();

            return slotUI;
        }
    }
}
#endif