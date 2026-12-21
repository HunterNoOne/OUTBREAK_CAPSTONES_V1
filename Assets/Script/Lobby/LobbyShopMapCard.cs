using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    public class LobbyShopMapCard : MonoBehaviour
    {
        [Header("Card Config")]
        [SerializeField] private int mapIndex = 1;
        [SerializeField] private int price = 1000;
        [SerializeField] private string defaultMapTitle = "Map 2: The Forest";

        [Header("Card UI Elements")]
        [SerializeField] private Image imgThumbnail;
        [SerializeField] private TextMeshProUGUI txtMapName;
        [SerializeField] private TextMeshProUGUI txtPrice;
        [SerializeField] private Button btnBuy;
        [SerializeField] private Button btnPreview;
        [SerializeField] private TextMeshProUGUI txtBuyStatus;
        [SerializeField] private Image imgButtonBg;
        [SerializeField] private GameObject badgeOwned;

        private void Awake()
        {
            if (imgThumbnail != null && imgThumbnail.sprite == null)
            {
                Sprite spr = Resources.Load<Sprite>("UI/spr_map2_thumb 1");
                if (spr != null) imgThumbnail.sprite = spr;
            }
        }

        private void OnEnable()
        {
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

        public int MapIndex => mapIndex;

        public void Setup(int id, string serverTitle, int serverPrice)
        {
            mapIndex = id;
            ApplyServerCatalog(serverTitle, serverPrice);
        }

        public void SetThumbnail(Sprite sprite)
        {
            if (imgThumbnail != null && sprite != null)
            {
                imgThumbnail.sprite = sprite;
            }
        }

        public void ApplyServerCatalog(string serverTitle, int serverPrice)
        {
            if (!string.IsNullOrWhiteSpace(serverTitle))
                defaultMapTitle = serverTitle;
            if (serverPrice >= 0)
                price = serverPrice;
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

        public void SetPurchasingState(bool purchasing)
        {
            if (btnBuy != null) btnBuy.interactable = !purchasing;
            if (txtBuyStatus != null && purchasing)
            {
                txtBuyStatus.text = "PROCESSING...";
            }
            if (!purchasing)
            {
                RefreshCardState();
            }
        }

        public void RefreshCardState()
        {
            if (txtMapName != null)
            {
                txtMapName.text = defaultMapTitle;
            }

            bool isOwned = LobbyShopManager.IsMapPurchased(mapIndex);
            int currentCoins = LobbyShopManager.GetCoins();

            if (isOwned)
            {
                if (txtPrice != null)
                {
                    txtPrice.text = "<color=#00FFA3>UNLOCKED</color>";
                }

                if (btnBuy != null)
                {
                    btnBuy.interactable = false;
                }

                if (txtBuyStatus != null)
                {
                    txtBuyStatus.text = "COLLECTED";
                    txtBuyStatus.color = new Color(0.85f, 0.95f, 0.9f, 1f);
                }

                if (imgButtonBg != null)
                {
                    imgButtonBg.color = new Color(0.18f, 0.38f, 0.28f, 0.9f);
                }

                if (badgeOwned != null)
                {
                    badgeOwned.SetActive(true);
                }
            }
            else
            {
                if (txtPrice != null)
                {
                    txtPrice.text = $"Cost: <color=#FFD700>{price:N0}</color> Coins";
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
                    txtBuyStatus.text = canAfford ? "BUY" : "NOT ENOUGH COINS";
                    txtBuyStatus.color = Color.white;
                }

                if (imgButtonBg != null)
                {
                    imgButtonBg.color = canAfford
                        ? new Color(0.06f, 0.73f, 0.69f, 1f)
                        : new Color(0.35f, 0.35f, 0.35f, 0.85f);
                }
            }
        }

        private void HandlePreviewClicked()
        {
            Debug.Log($"<color=#00C8FF>[LobbyShopMapCard] Open the preview {defaultMapTitle}...</color>");
            MapPreviewManager.StartPreview(mapIndex, defaultMapTitle);
        }

        private void HandleBuyClicked()
        {
            Debug.Log($"<color=#00FFA3>[LobbyShopMapCard] Player click buy {defaultMapTitle} ({price:COIN} Xu)...</color>");
            bool success = LobbyShopManager.TryPurchaseMap(mapIndex, price);
            if (success)
            {
                RefreshCardState();
            }
        }
    }
}
