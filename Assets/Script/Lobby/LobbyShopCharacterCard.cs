using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    public class LobbyShopCharacterCard : MonoBehaviour
    {
        private static readonly Color ColorOwnedBg = new Color(0.08f, 0.32f, 0.24f, 0.95f);
        private static readonly Color ColorBuyBg = new Color(0.10f, 0.13f, 0.18f, 0.95f);
        private static readonly Color ColorInsufficientBg = new Color(0.08f, 0.09f, 0.12f, 0.85f);

        [Header("Card Config")]
        [SerializeField] private string characterId = "scientist";
        [SerializeField] private int price = 2000;
        [SerializeField] private string displayTitle = "SCIENTIST";

        [Header("Card UI Elements")]
        [SerializeField] private Image imgThumbnail;
        [SerializeField] private TextMeshProUGUI txtCharacterName;
        [SerializeField] private TextMeshProUGUI txtPrice;
        [SerializeField] private Button btnBuy;
        [SerializeField] private TextMeshProUGUI txtBuyStatus;
        [SerializeField] private Image imgButtonBg;
        [SerializeField] private GameObject badgeOwned;

        private bool _isPurchasing;

        public string CharacterId => characterId;

        private void OnEnable()
        {
            if (btnBuy != null)
            {
                btnBuy.onClick.RemoveListener(HandleBuyClicked);
                btnBuy.onClick.AddListener(HandleBuyClicked);
            }

            LobbyShopManager.OnCharacterPurchased -= HandleCharacterPurchased;
            LobbyShopManager.OnCharacterPurchased += HandleCharacterPurchased;

            RefreshCardState();
        }

        private void OnDisable()
        {
            if (btnBuy != null) btnBuy.onClick.RemoveListener(HandleBuyClicked);
            LobbyShopManager.OnCharacterPurchased -= HandleCharacterPurchased;
        }

        public void Setup(string id, string serverName, int serverPrice, Sprite thumbnailSprite)
        {
            characterId = id;
            if (!string.IsNullOrWhiteSpace(serverName)) displayTitle = serverName;
            if (serverPrice >= 0) price = serverPrice;
            if (imgThumbnail != null && thumbnailSprite != null)
            {
                imgThumbnail.sprite = thumbnailSprite;
            }
            RefreshCardState();
        }

        public void ApplyServerCatalog(string serverName, int serverPrice)
        {
            if (!string.IsNullOrWhiteSpace(serverName)) displayTitle = serverName;
            if (serverPrice >= 0) price = serverPrice;
            RefreshCardState();
        }

        public void RefreshCardState()
        {
            bool owned = LobbyShopManager.IsCharacterOwned(characterId);
            bool hasEnoughCoins = LobbyShopManager.GetCoins() >= price;

            if (txtCharacterName != null) txtCharacterName.text = displayTitle;
            if (txtPrice != null) txtPrice.text = owned ? "OWNED" : $"COST: {price:N0} COINS";
            if (badgeOwned != null) badgeOwned.SetActive(owned);

            if (btnBuy != null) btnBuy.interactable = !owned && hasEnoughCoins && !_isPurchasing;
            if (txtBuyStatus != null)
            {
                txtBuyStatus.text = _isPurchasing
                    ? "PROCESSING..."
                    : (owned ? "OWNED" : (hasEnoughCoins ? "BUY" : "NOT ENOUGH\nCOINS"));
                txtBuyStatus.color = Color.white;
            }
            if (imgButtonBg != null)
            {
                imgButtonBg.color = owned
                    ? ColorOwnedBg
                    : (hasEnoughCoins ? ColorBuyBg : ColorInsufficientBg);
            }
        }

        private void HandleBuyClicked()
        {
            if (_isPurchasing || LobbyShopManager.IsCharacterOwned(characterId)) return;

            _isPurchasing = true;
            RefreshCardState();

            LobbyShopManager.PurchaseCharacter(characterId, price, (success, msg) =>
            {
                _isPurchasing = false;
                RefreshCardState();
            });
        }

        private void HandleCharacterPurchased(string purchasedId)
        {
            if (string.Equals(purchasedId, characterId, System.StringComparison.OrdinalIgnoreCase))
            {
                RefreshCardState();
            }
        }
    }
}
