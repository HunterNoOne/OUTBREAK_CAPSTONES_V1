using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Outbreak.Inventory;

namespace Outbreak.UI
{
    /// <summary>
    /// UI Controller quản lý Bảng Tooltip vật phẩm duy nhất (UI_ItemTooltip / ItemTooltipPanel).
    /// Thiết kế chuẩn Dark Glassmorphism Sci-Fi:
    /// - Nền: Đen xám #0B111A (Alpha 0.95), viền mỏng 1px màu Cyan #00E5FF.
    /// - Layout: Tự co giãn theo nội dung, đi theo con trỏ chuột với thuật toán Clamping chống tràn viền.
    /// </summary>
    public class ItemTooltipUI : MonoBehaviour
    {
        public static ItemTooltipUI Instance { get; private set; }

        [Header("Root & Panels")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform tooltipRect;
        [SerializeField] private RectTransform rootCanvasRect;
        [SerializeField] private Image backgroundPanelImage;

        [Header("Text Fields")]
        [SerializeField] private TextMeshProUGUI txtItemName;
        [SerializeField] private TextMeshProUGUI txtItemType;
        [SerializeField] private TextMeshProUGUI txtItemDesc;
        [SerializeField] private TextMeshProUGUI txtItemStack;

        [Header("Offset Settings")]
        [SerializeField] private Vector2 offsetFromPointer = new Vector2(16f, -16f);

        private static readonly Color ColorDarkBg = new Color(11f / 255f, 17f / 255f, 26f / 255f, 0.95f); // #0B111A E6
        private static readonly Color ColorBorderCyan = new Color(0f / 255f, 229f / 255f, 255f / 255f, 1f); // #00E5FF
        private static readonly Color ColorTypeNeon = new Color(0f / 255f, 255f / 255f, 163f / 255f, 1f); // #00FFA3
        private static readonly Color ColorDescLight = new Color(226f / 255f, 232f / 255f, 240f / 255f, 1f); // #E2E8F0
        private static readonly Color ColorStackMuted = new Color(148f / 255f, 163f / 255f, 184f / 255f, 1f); // #94A3B8

        private void Awake()
        {
            if (Instance == null) Instance = this;

            if (tooltipRect == null) tooltipRect = GetComponent<RectTransform>();

            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();

            if (rootCanvasRect == null)
            {
                Canvas parentCanvas = GetComponentInParent<Canvas>();
                if (parentCanvas != null) rootCanvasRect = parentCanvas.GetComponent<RectTransform>();
            }

            Hide();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Tạo hoặc lấy Bảng Tooltip chuẩn duy nhất trên Canvas.
        /// </summary>
        public static ItemTooltipUI GetOrCreateTooltip(Transform parent)
        {
            if (Instance != null) return Instance;

            Instance = Object.FindFirstObjectByType<ItemTooltipUI>();
            if (Instance != null) return Instance;

            if (parent == null)
            {
                Canvas anyCanvas = Object.FindFirstObjectByType<Canvas>();
                if (anyCanvas != null) parent = anyCanvas.transform;
            }

            if (parent == null) return null;

            // Xây dựng Hierarchy chuẩn:
            // UI_ItemTooltip (Gắn CanvasGroup, Anchor: Bottom-Right hoặc đi theo chuột)
            // └── BackgroundPanel (Image: Đen xám #0B111A, Alpha: 0.95, Viền Cyan #00E5FF)
            //     └── ContentLayout (Vertical Layout Group + Content Size Fitter)
            //         ├── Txt_ItemName (TMP: 16 Bold, #FFFFFF, Left)
            //         ├── Txt_ItemType (TMP: 12 Italic, #00FFA3, Left)
            //         ├── DividerLine (Image: Height = 1, #334155)
            //         ├── Txt_ItemDesc (TMP: 13, #E2E8F0, Wrapping = Enabled)
            //         └── Txt_ItemStack (TMP: 11, #94A3B8, Right)

            GameObject rootGO = new GameObject("UI_ItemTooltip", typeof(RectTransform), typeof(CanvasGroup), typeof(ItemTooltipUI));
            rootGO.transform.SetParent(parent, false);

            RectTransform rootRt = rootGO.GetComponent<RectTransform>();
            rootRt.sizeDelta = new Vector2(240f, 120f);
            rootRt.pivot = new Vector2(0f, 1f); // Pivot Top-Left để mở sang phải và xuống dưới

            CanvasGroup cg = rootGO.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;

            // 1. BackgroundPanel
            GameObject bgGO = new GameObject("BackgroundPanel", typeof(RectTransform), typeof(Image));
            bgGO.transform.SetParent(rootGO.transform, false);
            RectTransform bgRt = bgGO.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.sizeDelta = Vector2.zero;
            Image bgImg = bgGO.GetComponent<Image>();
            Sprite glassSpr = Resources.Load<Sprite>("UI/spr_panel_glass_neon");
            if (glassSpr != null)
            {
                bgImg.sprite = glassSpr;
                bgImg.type = Image.Type.Sliced;
                bgImg.color = Color.white;
            }
            else
            {
                bgImg.color = ColorDarkBg;
            }

            // 2. ContentLayout
            GameObject layoutGO = new GameObject("ContentLayout", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            layoutGO.transform.SetParent(bgGO.transform, false);
            RectTransform layoutRt = layoutGO.GetComponent<RectTransform>();
            layoutRt.anchorMin = Vector2.zero;
            layoutRt.anchorMax = Vector2.one;
            layoutRt.sizeDelta = Vector2.zero;

            VerticalLayoutGroup vlg = layoutGO.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 10, 10);
            vlg.spacing = 5f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = layoutGO.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ContentSizeFitter rootCsf = rootGO.AddComponent<ContentSizeFitter>();
            rootCsf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            rootCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts/SVN-Avo Bold SDF");

            // Txt_ItemName (TMP: Font size 16, Bold, Color: #FFFFFF, Alignment: Left)
            TextMeshProUGUI tName = CreateTMP(layoutGO.transform, "Txt_ItemName", font, 16, Color.white, FontStyles.Bold, TextAlignmentOptions.Left);
            
            // Txt_ItemType (TMP: Font size 12, Italic, Color: #00FFA3, Alignment: Left)
            TextMeshProUGUI tType = CreateTMP(layoutGO.transform, "Txt_ItemType", font, 12, ColorTypeNeon, FontStyles.Italic, TextAlignmentOptions.Left);

            // DividerLine (Image mỏng: Height = 1, Width = 100%, Color: #334155)
            GameObject divGO = new GameObject("DividerLine", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            divGO.transform.SetParent(layoutGO.transform, false);
            RectTransform divRt = divGO.GetComponent<RectTransform>();
            divRt.sizeDelta = new Vector2(0f, 1f);
            Image divImg = divGO.GetComponent<Image>();
            divImg.color = new Color(51f / 255f, 65f / 255f, 85f / 255f, 0.8f); // #334155
            LayoutElement le = divGO.GetComponent<LayoutElement>();
            le.minHeight = 1f;
            le.preferredHeight = 1f;

            // Txt_ItemDesc (TMP: Font size 13, Color: #E2E8F0, Wrapping = Enabled)
            TextMeshProUGUI tDesc = CreateTMP(layoutGO.transform, "Txt_ItemDesc", font, 13, ColorDescLight, FontStyles.Normal, TextAlignmentOptions.Left);
            tDesc.enableWordWrapping = true;

            // Txt_ItemStack (TMP: Font size 11, Color: #94A3B8, Alignment: Right)
            TextMeshProUGUI tStack = CreateTMP(layoutGO.transform, "Txt_ItemStack", font, 11, ColorStackMuted, FontStyles.Normal, TextAlignmentOptions.Right);

            ItemTooltipUI controller = rootGO.GetComponent<ItemTooltipUI>();
            controller.canvasGroup = cg;
            controller.tooltipRect = rootRt;
            controller.backgroundPanelImage = bgImg;
            controller.txtItemName = tName;
            controller.txtItemType = tType;
            controller.txtItemDesc = tDesc;
            controller.txtItemStack = tStack;

            Canvas parentCanvas = rootGO.GetComponentInParent<Canvas>();
            if (parentCanvas != null) controller.rootCanvasRect = parentCanvas.GetComponent<RectTransform>();

            Instance = controller;
            controller.Hide();
            return Instance;
        }

        private static TextMeshProUGUI CreateTMP(Transform parent, string name, TMP_FontAsset font, float size, Color color, FontStyles style, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = align;
            return tmp;
        }

        /// <summary>
        /// Hiển thị Tooltip tại vị trí con trỏ chuột / slot.
        /// </summary>
        public void Show(ItemData data, InventoryItem item, Vector3 worldOrScreenPosition)
        {
            if (item.IsEmpty && data == null)
            {
                Hide();
                return;
            }

            gameObject.SetActive(true);

            // 1. Tên vật phẩm
            string itemName = data != null ? data.itemName : item.ItemId.ToString();
            if (txtItemName != null)
            {
                txtItemName.text = itemName;
            }

            // 2. Phân loại vật phẩm
            if (txtItemType != null)
            {
                if (data != null)
                {
                    txtItemType.text = data.itemType switch
                    {
                        ItemType.Consumable => "Vật phẩm tiêu hao",
                        ItemType.Equipment  => "Trang bị bảo hộ",
                        ItemType.Key        => "Vật phẩm nhiệm vụ",
                        ItemType.Weapon     => "Vũ khí",
                        ItemType.Resource   => "Nguyên liệu",
                        ItemType.Ammo       => "Đạn dược",
                        _                   => "Vật phẩm sinh tồn"
                    };
                }
                else
                {
                    txtItemType.text = "Vật phẩm";
                }
            }

            // 3. Mô tả chi tiết
            if (txtItemDesc != null)
            {
                string desc = data != null && !string.IsNullOrEmpty(data.description)
                    ? data.description
                    : "Vật phẩm sinh tồn trong khu cách ly.";
                txtItemDesc.text = desc;
            }

            // 4. Số lượng / Max stack
            if (txtItemStack != null)
            {
                int maxStack = data != null ? data.maxStack : 99;
                txtItemStack.text = $"Số lượng: {item.Amount} / {maxStack}";
            }

            // 5. Căn chỉnh vị trí và Clamping chống tràn viền
            PositionAndClamp(worldOrScreenPosition);

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = false;
            }

            transform.SetAsLastSibling();
        }

        public void Hide()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
            }
            gameObject.SetActive(false);
        }

        private void PositionAndClamp(Vector3 targetPosition)
        {
            if (tooltipRect == null) tooltipRect = GetComponent<RectTransform>();

            if (rootCanvasRect == null)
            {
                Canvas parentCanvas = GetComponentInParent<Canvas>();
                if (parentCanvas != null) rootCanvasRect = parentCanvas.GetComponent<RectTransform>();
            }

            if (tooltipRect == null || rootCanvasRect == null) return;

            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(null, targetPosition);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rootCanvasRect, screenPoint, null, out Vector2 localPoint))
            {
                Vector2 targetAnchored = localPoint + offsetFromPointer;

                Vector2 canvasSize = rootCanvasRect.sizeDelta;
                Vector2 tooltipSize = tooltipRect.sizeDelta;
                if (tooltipSize.x <= 0f) tooltipSize.x = 240f;
                if (tooltipSize.y <= 0f) tooltipSize.y = 120f;

                float minX = -canvasSize.x * rootCanvasRect.pivot.x;
                float maxX = canvasSize.x * (1f - rootCanvasRect.pivot.x) - tooltipSize.x;
                float minY = -canvasSize.y * rootCanvasRect.pivot.y + tooltipSize.y;
                float maxY = canvasSize.y * (1f - rootCanvasRect.pivot.y);

                targetAnchored.x = Mathf.Clamp(targetAnchored.x, minX, maxX);
                targetAnchored.y = Mathf.Clamp(targetAnchored.y, minY, maxY);

                tooltipRect.anchoredPosition = targetAnchored;
            }
        }
    }
}
