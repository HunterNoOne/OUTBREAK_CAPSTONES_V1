using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Outbreak.Inventory;

namespace Outbreak.UI
{
    /// <summary>
    /// UI Controller quản lý Bảng Tooltip vật phẩm duy nhất (UI_ItemTooltipPanel).
    /// Thiết kế chuẩn Card Panel Sci-Fi:
    /// - Luôn có khung nền đen xám (#0D131D với Alpha = 0.95), viền mỏng Cyan nhẹ.
    /// - Cố định ngay phía trên cụm Hotbar (Pivot: (0.5, 0), cách mép trên Hotbar >= 20px).
    /// - Chiều rộng cố định 260px, chiều cao tự động co giãn theo nội dung.
    /// - Không bao giờ để text trôi nổi hoặc đè lên ô Hotbar.
    /// </summary>
    public class ItemTooltipUI : MonoBehaviour
    {
        public static ItemTooltipUI Instance { get; private set; }

        [Header("Root & Panels")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform tooltipRect;
        [SerializeField] private RectTransform contentLayoutRect;
        [SerializeField] private Image backgroundImage;

        [Header("Text Fields")]
        [SerializeField] private TextMeshProUGUI txtItemName;
        [SerializeField] private TextMeshProUGUI txtItemType;
        [SerializeField] private TextMeshProUGUI txtItemDesc;
        [SerializeField] private TextMeshProUGUI txtItemStack;

        private static readonly Color ColorDarkBg = new Color(13f / 255f, 19f / 255f, 29f / 255f, 0.96f); // #0D131D Alpha 0.96
        private static readonly Color ColorBorderCyan = new Color(0f / 255f, 229f / 255f, 255f / 255f, 0.45f); // Cyan nhẹ
        private static readonly Color ColorTypeNeon = new Color(0f / 255f, 255f / 255f, 163f / 255f, 1f); // #00FFA3
        private static readonly Color ColorDescLight = new Color(203f / 255f, 213f / 255f, 225f / 255f, 1f); // #CBD5E1
        private static readonly Color ColorStackMuted = new Color(148f / 255f, 163f / 255f, 184f / 255f, 1f); // #94A3B8
        private static readonly Color ColorDivider = new Color(51f / 255f, 65f / 255f, 85f / 255f, 0.85f); // #334155

        private void Awake()
        {
            if (Instance == null) Instance = this;

            if (tooltipRect == null) tooltipRect = GetComponent<RectTransform>();
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();

            Hide();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Tạo hoặc lấy Bảng Tooltip duy nhất nằm cố định trên Hotbar.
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
            // UI_ItemTooltipPanel (Gắn RectTransform: Width cố định = 260, Height = Auto)
            // ├── Background (Image: Sprite vuông bo góc, Color: Đen xám #0D131D với Alpha = 0.95, Viền mỏng màu #1E293B hoặc Cyan nhẹ)
            // └── ContentLayout (Vertical Layout Group, Padding: L=12, R=12, T=10, B=10, Spacing = 6)
            //     ├── Txt_ItemName (TMP: Font size 15, Bold, Color: #FFFFFF, Auto Wrapping = False)
            //     ├── Txt_ItemType (TMP: Font size 11, Italic, Color: #00FFA3)
            //     ├── Divider (Image: Height = 1, Color: #334155)
            //     ├── Txt_ItemDesc (TMP: Font size 12, Color: #CBD5E1, Auto Wrapping = True)
            //     └── BottomRow (Horizontal Layout Group, Child Force Expand: False)
            //         └── Txt_ItemStack (TMP: Font size 11, Color: #94A3B8, Alignment: Right)

            GameObject rootGO = new GameObject("UI_ItemTooltipPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(ItemTooltipUI));
            rootGO.transform.SetParent(parent, false);

            RectTransform rootRt = rootGO.GetComponent<RectTransform>();
            rootRt.sizeDelta = new Vector2(260f, 130f);
            rootRt.pivot = new Vector2(0.5f, 0f);

            CanvasGroup cg = rootGO.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;

            // 1. Background Panel (Bao trọn khung card, ignoreLayout để không bị can thiệp)
            GameObject bgGO = new GameObject("Background", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(LayoutElement));
            bgGO.transform.SetParent(rootGO.transform, false);
            RectTransform bgRt = bgGO.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            LayoutElement bgLe = bgGO.GetComponent<LayoutElement>();
            bgLe.ignoreLayout = true;

            Image bgImg = bgGO.GetComponent<Image>();
            Sprite glassSpr = Resources.Load<Sprite>("UI/spr_panel_glass_neon");
            if (glassSpr != null)
            {
                bgImg.sprite = glassSpr;
                bgImg.type = Image.Type.Sliced;
                bgImg.color = ColorDarkBg;
            }
            else
            {
                bgImg.color = ColorDarkBg;
            }

            Outline bgOutline = bgGO.GetComponent<Outline>();
            bgOutline.effectColor = ColorBorderCyan;
            bgOutline.effectDistance = new Vector2(1f, -1f);

            // 2. ContentLayout (Vertical Layout Group, Padding: 12,12,10,10, Spacing = 6)
            GameObject contentGO = new GameObject("ContentLayout", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGO.transform.SetParent(rootGO.transform, false);
            RectTransform contentRt = contentGO.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 0f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = contentGO.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 10, 10);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = contentGO.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts/SVN-Avo Bold SDF");

            // Txt_ItemName (TMP: Font size 15, Bold, Color: #FFFFFF, Auto Wrapping = False)
            TextMeshProUGUI tName = CreateTMP(contentGO.transform, "Txt_ItemName", font, 15, Color.white, FontStyles.Bold, TextAlignmentOptions.Left);
            tName.textWrappingMode = TextWrappingModes.NoWrap;

            // Txt_ItemType (TMP: Font size 11, Italic, Color: #00FFA3)
            TextMeshProUGUI tType = CreateTMP(contentGO.transform, "Txt_ItemType", font, 11, ColorTypeNeon, FontStyles.Italic, TextAlignmentOptions.Left);

            // Divider (Image: Height = 1, Color: #334155)
            GameObject divGO = new GameObject("Divider", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            divGO.transform.SetParent(contentGO.transform, false);
            RectTransform divRt = divGO.GetComponent<RectTransform>();
            divRt.sizeDelta = new Vector2(0f, 1f);
            Image divImg = divGO.GetComponent<Image>();
            divImg.color = ColorDivider;
            LayoutElement divLe = divGO.GetComponent<LayoutElement>();
            divLe.minHeight = 1f;
            divLe.preferredHeight = 1f;

            // Txt_ItemDesc (TMP: Font size 12, Color: #CBD5E1, Auto Wrapping = True)
            TextMeshProUGUI tDesc = CreateTMP(contentGO.transform, "Txt_ItemDesc", font, 12, ColorDescLight, FontStyles.Normal, TextAlignmentOptions.Left);
            tDesc.textWrappingMode = TextWrappingModes.Normal;

            // BottomRow (Horizontal Layout Group, Child Force Expand: False)
            GameObject botRowGO = new GameObject("BottomRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            botRowGO.transform.SetParent(contentGO.transform, false);
            HorizontalLayoutGroup hlg = botRowGO.GetComponent<HorizontalLayoutGroup>();
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = false;
            hlg.childAlignment = TextAnchor.MiddleRight;
            LayoutElement botLe = botRowGO.GetComponent<LayoutElement>();
            botLe.minHeight = 16f;
            botLe.preferredHeight = 16f;

            // Txt_ItemStack (TMP: Font size 11, Color: #94A3B8, Alignment: Right)
            TextMeshProUGUI tStack = CreateTMP(botRowGO.transform, "Txt_ItemStack", font, 11, ColorStackMuted, FontStyles.Normal, TextAlignmentOptions.Right);

            ItemTooltipUI controller = rootGO.GetComponent<ItemTooltipUI>();
            controller.canvasGroup = cg;
            controller.tooltipRect = rootRt;
            controller.contentLayoutRect = contentRt;
            controller.backgroundImage = bgImg;
            controller.txtItemName = tName;
            controller.txtItemType = tType;
            controller.txtItemDesc = tDesc;
            controller.txtItemStack = tStack;

            Instance = controller;
            controller.Hide();
            return Instance;
        }

        private static void PositionFixedAboveHotbar(RectTransform rt)
        {
            if (rt == null) return;

            // Tìm Panel_Toolbar trong Scene để đo tọa độ World chính xác
            InventoryUIManager invMgr = Object.FindFirstObjectByType<InventoryUIManager>();
            RectTransform tbRect = null;
            if (invMgr != null && invMgr.toolbarPanel != null)
            {
                tbRect = invMgr.toolbarPanel.GetComponent<RectTransform>();
            }

            if (tbRect != null && rt.parent != null)
            {
                // Sử dụng World Corners để tính mép trên thực tế của Hotbar bất chấp Anchor hay Canvas scale
                Vector3[] corners = new Vector3[4];
                tbRect.GetWorldCorners(corners);
                // corners[1] = Top-Left, corners[2] = Top-Right
                float topWorldY = Mathf.Max(corners[1].y, corners[2].y);
                float centerWorldX = (corners[0].x + corners[3].x) * 0.5f;

                Vector3 targetWorldPos = new Vector3(centerWorldX, topWorldY, corners[1].z);
                Vector3 localPoint = rt.parent.InverseTransformPoint(targetWorldPos);

                rt.pivot = new Vector2(0.5f, 0f); // Pivot ở đáy để Tooltip luôn nở LÊN TRÊN
                // Luôn cách mép trên Hotbar ít nhất 20px
                rt.anchoredPosition = new Vector2(localPoint.x, localPoint.y + 20f);
            }
            else
            {
                // Mặc định: Bottom-Center, cách đáy màn hình 120px
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, 120f);
            }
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
        /// Hiển thị Tooltip tại vị trí cố định trên Hotbar, tự động tính chiều cao card panel.
        /// </summary>
        public void Show(ItemData data, InventoryItem item, Vector3 worldOrScreenPosition)
        {
            if (item.IsEmpty && data == null)
            {
                Hide();
                return;
            }

            gameObject.SetActive(true);

            // 1. Tên vật phẩm (Font size 15, Bold, Color: #FFFFFF)
            string itemName = data != null ? data.itemName : item.ItemId.ToString();
            if (txtItemName != null)
            {
                txtItemName.text = itemName;
            }

            // 2. Phân loại vật phẩm (Font size 11, Italic, Color: #00FFA3)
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
                    txtItemType.text = "Vật phẩm sinh tồn";
                }
            }

            // 3. Mô tả chi tiết (Font size 12, Color: #CBD5E1, Wrapping = True)
            if (txtItemDesc != null)
            {
                string desc = data != null && !string.IsNullOrEmpty(data.description)
                    ? data.description
                    : "Vật phẩm sinh tồn trong khu cách ly.";
                txtItemDesc.text = desc;
            }

            // 4. Số lượng / Max stack (Font size 11, Color: #94A3B8, Alignment: Right)
            if (txtItemStack != null)
            {
                int maxStack = data != null ? data.maxStack : 99;
                txtItemStack.text = $"Số lượng: {item.Amount} / {maxStack}";
            }

            // Cập nhật lại Layout ngay lập tức để lấy PreferredHeight chuẩn xác
            if (contentLayoutRect != null && tooltipRect != null)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentLayoutRect);
                float prefH = LayoutUtility.GetPreferredHeight(contentLayoutRect);
                if (prefH < 60f) prefH = 60f;
                tooltipRect.sizeDelta = new Vector2(260f, prefH);
            }

            // Đảm bảo luôn nằm cố định phía trên Hotbar (cách mép trên >= 20px)
            PositionFixedAboveHotbar(tooltipRect);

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
    }
}
