using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Thẻ hiển thị sản phẩm Bản Đồ trong Shop (gắn lên Item_Map2_Card).
    /// Tự động cập nhật hình ảnh, giá, trạng thái Mua / Đã sở hữu / Không đủ xu.
    /// </summary>
    public class LobbyShopMapCard : MonoBehaviour
    {
        [Header("Card Config")]
        [SerializeField] private int mapIndex = 1; // Map 2: Khu Rừng
        [SerializeField] private int price = 1000;
        [SerializeField] private string defaultMapTitle = "Bản Đồ 2: Khu Rừng";

        [Header("Card UI Elements")]
        [SerializeField] private Image imgThumbnail;
        [SerializeField] private TextMeshProUGUI txtMapName;
        [SerializeField] private TextMeshProUGUI txtPrice;
        [SerializeField] private Button btnBuy;
        [SerializeField] private Button btnPreview;
        [SerializeField] private TextMeshProUGUI txtBuyStatus;
        [SerializeField] private Image imgButtonBg;
        [SerializeField] private GameObject badgeOwned;

        private bool isBound = false;

        private void Reset() => AutoBind(true);
        private void Awake() => AutoBind();

        private void OnEnable()
        {
            AutoBind();
            if (btnBuy != null)
            {
                btnBuy.onClick.RemoveListener(HandleBuyClicked);
                btnBuy.onClick.AddListener(HandleBuyClicked);
            }
            if (btnPreview != null)
            {
                btnPreview.onClick.RemoveListener(HandlePreviewClicked);
                btnPreview.onClick.AddListener(HandlePreviewClicked);
            }
            RefreshCardState();
        }

        private void OnDisable()
        {
            if (btnBuy != null)
            {
                btnBuy.onClick.RemoveListener(HandleBuyClicked);
            }
            if (btnPreview != null)
            {
                btnPreview.onClick.RemoveListener(HandlePreviewClicked);
            }
        }

        [ContextMenu("⚡ Auto Bind Card UI")]
        public void AutoBindContext() => AutoBind(true);

        public void AutoBind(bool force = false)
        {
            if (isBound && !force && Application.isPlaying) return;
            if (imgThumbnail == null)
            {
                var tr = transform.Find("Img_Thumbnail") ?? transform.Find("Thumbnail") ?? transform.Find("Image");
                if (tr != null) imgThumbnail = tr.GetComponent<Image>();
            }

            if (txtMapName == null)
            {
                var tr = transform.Find("Txt_MapName") ?? transform.Find("Txt_Title") ?? transform.Find("Name");
                if (tr != null) txtMapName = tr.GetComponent<TextMeshProUGUI>();
            }

            if (txtPrice == null)
            {
                var tr = transform.Find("Txt_Price") ?? transform.Find("Price");
                if (tr != null) txtPrice = tr.GetComponent<TextMeshProUGUI>();
            }

            if (btnBuy == null)
            {
                var tr = transform.Find("Btn_Buy") ?? transform.Find("Button");
                if (tr != null) btnBuy = tr.GetComponent<Button>();
            }

            if (btnBuy != null)
            {
                if (txtBuyStatus == null)
                {
                    txtBuyStatus = btnBuy.GetComponentInChildren<TextMeshProUGUI>(true);
                }
                if (imgButtonBg == null)
                {
                    imgButtonBg = btnBuy.GetComponent<Image>();
                }
            }

            if (btnPreview == null)
            {
                var tr = transform.Find("Btn_Preview");
                if (tr != null)
                {
                    btnPreview = tr.GetComponent<Button>();
                }
            }

            if (badgeOwned == null)
            {
                var tr = transform.Find("Badge_Owned") ?? transform.Find("Owned_Badge");
                if (tr != null) badgeOwned = tr.gameObject;
            }

            // Tự động nạp sprite spr_map2_thumb 1 nếu chưa gán
            if (imgThumbnail != null && imgThumbnail.sprite == null)
            {
                Sprite spr = Resources.Load<Sprite>("UI/spr_map2_thumb 1");
                if (spr != null) imgThumbnail.sprite = spr;
            }

            isBound = true;
        }

        public void SetPurchasingState(bool purchasing)
        {
            if (btnBuy != null) btnBuy.interactable = !purchasing;
            if (txtBuyStatus != null && purchasing)
            {
                txtBuyStatus.text = "ĐANG XỬ LÝ...";
            }
            if (!purchasing)
            {
                RefreshCardState();
            }
        }

        public void RefreshCardState()
        {
            AutoBind();

            if (txtMapName != null)
            {
                txtMapName.text = defaultMapTitle;
            }

            bool isOwned = LobbyShopManager.IsMapPurchased(mapIndex);
            int currentCoins = LobbyShopManager.GetCoins();

            if (isOwned)
            {
                // Trạng thái: ĐÃ SỞ HỮU
                if (txtPrice != null)
                {
                    txtPrice.text = "<color=#00FFA3>ĐÃ MỞ KHÓA</color>";
                }

                if (btnBuy != null)
                {
                    btnBuy.interactable = false;
                }

                if (txtBuyStatus != null)
                {
                    txtBuyStatus.text = "ĐÃ SỞ HỮU";
                    txtBuyStatus.color = new Color(0.85f, 0.95f, 0.9f, 1f);
                }

                if (imgButtonBg != null)
                {
                    imgButtonBg.color = new Color(0.18f, 0.38f, 0.28f, 0.9f); // Màu xanh rêu tối báo hiệu đã sở hữu
                }

                if (badgeOwned != null)
                {
                    badgeOwned.SetActive(true);
                }
            }
            else
            {
                // Trạng thái: CHƯA MUA
                if (txtPrice != null)
                {
                    txtPrice.text = $"Giá: <color=#FFD700>{price:N0}</color> Xu";
                }

                if (badgeOwned != null)
                {
                    badgeOwned.SetActive(false);
                }

                bool canAfford = currentCoins >= price;

                if (btnBuy != null)
                {
                    btnBuy.interactable = canAfford;
                }

                if (txtBuyStatus != null)
                {
                    txtBuyStatus.text = canAfford ? "MUA NGAY" : "KHÔNG ĐỦ XU";
                    txtBuyStatus.color = Color.white;
                }

                if (imgButtonBg != null)
                {
                    imgButtonBg.color = canAfford
                        ? new Color(0.06f, 0.73f, 0.69f, 1f)     // Cyber Teal (#0FB9B1)
                        : new Color(0.35f, 0.35f, 0.35f, 0.85f); // Gray disabled
                }
            }
        }

        private void HandlePreviewClicked()
        {
            Debug.Log($"<color=#00C8FF>[LobbyShopMapCard] Mở chế độ Xem trước 3D cho {defaultMapTitle}...</color>");
            MapPreviewManager.StartPreview(mapIndex, defaultMapTitle);
        }

        private void HandleBuyClicked()
        {
            Debug.Log($"<color=#00FFA3>[LobbyShopMapCard] Người chơi click Mua {defaultMapTitle} ({price:N0} Xu)...</color>");
            bool success = LobbyShopManager.TryPurchaseMap(mapIndex, price);
            if (success)
            {
                RefreshCardState();
            }
        }
    }
}
