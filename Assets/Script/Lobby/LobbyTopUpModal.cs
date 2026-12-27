using System.Collections;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    public class LobbyTopUpModal : MonoBehaviour
    {
        [Header("Root & Header")]
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text txtHeaderBalance;

        [Header("Package Buttons")]
        [SerializeField] private Button btnPack10k;
        [SerializeField] private Button btnPack20k;
        [SerializeField] private Button btnPack50k;
        [SerializeField] private GameObject badgeSelected10k;
        [SerializeField] private GameObject badgeSelected20k;
        [SerializeField] private GameObject badgeSelected50k;

        [Header("Confirm View (Key-Value Rows)")]
        [SerializeField] private GameObject confirmView;
        [SerializeField] private TMP_Text txtDetailsHeader;
        [SerializeField] private TMP_Text txtValPackage;
        [SerializeField] private TMP_Text txtValCoins;
        [SerializeField] private TMP_Text txtValBonus;
        [SerializeField] private TMP_Text txtValPayment;
        [SerializeField] private TMP_Text txtValBalance;
        [SerializeField] private Button btnConfirmPay;

        [Header("QR Payment View")]
        [SerializeField] private GameObject qrView;
        [SerializeField] private GameObject qrFrame;
        [SerializeField] private RawImage qrRawImage;
        [SerializeField] private TMP_Text txtQrOrderId;
        [SerializeField] private TMP_Text txtQrAmount;
        [SerializeField] private TMP_Text txtQrAccount;
        [SerializeField] private TMP_Text txtQrNote;
        [SerializeField] private Button btnOpenBrowser;
        [SerializeField] private Button btnChangePackage;

        [Header("Shared Status")]
        [SerializeField] private TMP_Text txtStatus;

        private string _selectedPackageId;
        private long _activeOrderCode;
        private string _activeCheckoutUrl;
        private Coroutine _pollCoroutine;
        private bool _isBusy;
        private volatile bool _hasPendingWsPaid;
        private int _pendingWsCoins;
        private long _pendingWsOrderCode;

        private void Awake()
        {
            if (openButton != null) openButton.onClick.AddListener(OpenModal);
            if (closeButton != null) closeButton.onClick.AddListener(CloseModal);
            if (btnPack10k != null) btnPack10k.onClick.AddListener(() => SelectPackage("coins_1000", "Starter Pack", 1000, 0, 10000));
            if (btnPack20k != null) btnPack20k.onClick.AddListener(() => SelectPackage("coins_2500", "Tactical Pack", 2500, 500, 20000));
            if (btnPack50k != null) btnPack50k.onClick.AddListener(() => SelectPackage("coins_7000", "Commander Pack", 7000, 2000, 50000));
            if (btnConfirmPay != null) btnConfirmPay.onClick.AddListener(() => _ = ConfirmAndCreateOrderAsync());
            if (btnOpenBrowser != null) btnOpenBrowser.onClick.AddListener(OpenCheckoutInBrowser);
            if (btnChangePackage != null) btnChangePackage.onClick.AddListener(BackToConfirmView);

            if (modalRoot != null) modalRoot.SetActive(false);
        }

        private void OnEnable()
        {
            WebSocketSessionTransport.OnCoinsUpdated -= HandleWsCoinsUpdated;
            WebSocketSessionTransport.OnCoinsUpdated += HandleWsCoinsUpdated;
        }

        private void OnDisable()
        {
            WebSocketSessionTransport.OnCoinsUpdated -= HandleWsCoinsUpdated;
        }

        private void Update()
        {
            if (!_hasPendingWsPaid) return;
            _hasPendingWsPaid = false;

            RefreshHeaderBalance();
            if (modalRoot != null && modalRoot.activeSelf && _pendingWsOrderCode > 0 && _pendingWsOrderCode == _activeOrderCode)
            {
                StopPolling();
                SetStatus($"Payment confirmed! Balance: {_pendingWsCoins:N0} Coins.");
            }
        }

        private void HandleWsCoinsUpdated(int coins, string source, long orderCode)
        {
            if (!string.Equals(source, "payos", System.StringComparison.OrdinalIgnoreCase)) return;
            _pendingWsCoins = coins;
            _pendingWsOrderCode = orderCode;
            _hasPendingWsPaid = true;
        }

        public void OpenModal()
        {
            if (openButton != null) openButton.gameObject.SetActive(false);
            if (modalRoot != null) modalRoot.SetActive(true);
            RefreshHeaderBalance();
            SelectPackage("coins_2500", "Tactical Pack", 2500, 500, 20000);
        }

        public void CloseModal()
        {
            StopPolling();
            if (modalRoot != null) modalRoot.SetActive(false);
            if (openButton != null) openButton.gameObject.SetActive(true);
        }

        private void RefreshHeaderBalance()
        {
            int coins = GameSession.CurrentUser != null ? GameSession.CurrentUser.coins : 0;
            if (txtHeaderBalance != null) txtHeaderBalance.text = $"{coins:N0} COINS";
        }

        private void SelectPackage(string packageId, string title, int coins, int bonusCoins, int amountVnd)
        {
            if (_isBusy) return;
            StopPolling();
            _selectedPackageId = packageId;

            if (badgeSelected10k != null) badgeSelected10k.SetActive(packageId == "coins_1000");
            if (badgeSelected20k != null) badgeSelected20k.SetActive(packageId == "coins_2500");
            if (badgeSelected50k != null) badgeSelected50k.SetActive(packageId == "coins_7000");

            if (confirmView != null) confirmView.SetActive(true);
            if (qrView != null) qrView.SetActive(false);

            int currentCoins = GameSession.CurrentUser != null ? GameSession.CurrentUser.coins : 0;
            int estimatedCoins = currentCoins + coins;

            if (txtDetailsHeader != null) txtDetailsHeader.text = $"{title.ToUpperInvariant()} DETAILS";
            if (txtValPackage != null) txtValPackage.text = title;
            if (txtValCoins != null) txtValCoins.text = $"+{coins:N0} COINS";
            if (txtValBonus != null) txtValBonus.text = bonusCoins > 0 ? $"+{bonusCoins:N0} Bonus included" : "Standard rate";
            if (txtValPayment != null) txtValPayment.text = $"{amountVnd:N0} VND";
            if (txtValBalance != null) txtValBalance.text = $"{currentCoins:N0} -> {estimatedCoins:N0} COINS";

            if (btnConfirmPay != null) btnConfirmPay.interactable = true;
            SetStatus("Review your selected package, then click CONFIRM & PAY.");
        }

        private void BackToConfirmView()
        {
            if (_isBusy) return;
            StopPolling();
            if (confirmView != null) confirmView.SetActive(true);
            if (qrView != null) qrView.SetActive(false);
            SetStatus("Review your selected package, then click CONFIRM & PAY.");
        }

        private async Task ConfirmAndCreateOrderAsync()
        {
            if (_isBusy || string.IsNullOrEmpty(_selectedPackageId) || ApiManager.Instance == null) return;
            _isBusy = true;
            if (btnConfirmPay != null) btnConfirmPay.interactable = false;
            StopPolling();
            SetStatus("Creating PayOS VietQR order...");

            try
            {
                var order = await ApiManager.Instance.CreatePayOsLinkAsync(_selectedPackageId);
                if (order == null || order.orderCode <= 0)
                {
                    SetStatus("Failed to create PayOS order. Check sign-in or PayOS keys.");
                    if (btnConfirmPay != null) btnConfirmPay.interactable = true;
                    return;
                }

                _activeOrderCode = order.orderCode;
                _activeCheckoutUrl = order.checkoutUrl;

                if (confirmView != null) confirmView.SetActive(false);
                if (qrView != null) qrView.SetActive(true);
                if (qrFrame != null) qrFrame.SetActive(false);

                if (txtQrOrderId != null) txtQrOrderId.text = $"#{order.orderCode}";
                if (txtQrAmount != null) txtQrAmount.text = $"{order.amountVnd:N0} VND (+{order.coins:N0} Coins)";
                if (txtQrAccount != null) txtQrAccount.text = $"{order.accountNumber} ({order.accountName})";
                if (txtQrNote != null) txtQrNote.text = order.description;

                if (btnOpenBrowser != null)
                    btnOpenBrowser.interactable = !string.IsNullOrEmpty(_activeCheckoutUrl);

                if (!string.IsNullOrEmpty(order.qrImageUrl))
                    StartCoroutine(LoadQrTextureCoroutine(order.qrImageUrl));
                else
                    SetStatus("QR preview unavailable. Click OPEN IN BROWSER to pay.");

                _pollCoroutine = StartCoroutine(PollOrderStatusCoroutine(order.orderCode));
            }
            finally
            {
                _isBusy = false;
            }
        }

        private IEnumerator LoadQrTextureCoroutine(string url)
        {
            SetStatus("Loading VietQR image...");
            using var req = UnityWebRequestTexture.GetTexture(url);
            req.timeout = 12;
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success && qrRawImage != null)
            {
                qrRawImage.texture = DownloadHandlerTexture.GetContent(req);
                qrRawImage.color = Color.white;
                if (qrFrame != null) qrFrame.SetActive(true);
                SetStatus("Scan VietQR with your banking app. Waiting for confirmation...");
            }
            else
            {
                Debug.LogWarning($"[LobbyTopUpModal] Failed to load QR ({req.responseCode}): {req.error} | URL={url}");
                SetStatus("Could not load QR preview. Click OPEN IN BROWSER to pay.");
            }
        }

        private IEnumerator PollOrderStatusCoroutine(long orderCode)
        {
            // Hybrid fallback: real-time updates arrive via WebSocket `coins_updated`; poll every 9s only as backup.
            var wait = new WaitForSeconds(9f);
            while (modalRoot != null && modalRoot.activeSelf && _activeOrderCode == orderCode)
            {
                yield return wait;
                if (ApiManager.Instance == null) yield break;

                var task = ApiManager.Instance.GetPayOsOrderStatusAsync(orderCode);
                while (!task.IsCompleted) yield return null;

                var status = task.Result;
                if (status == null) continue;

                if (string.Equals(status.status, "PAID", System.StringComparison.OrdinalIgnoreCase))
                {
                    LobbyShopManager.SetCoins(status.currentCoins);
                    LobbyShopManager.RefreshCurrencyBadgeDirectly();
                    RefreshHeaderBalance();
                    SetStatus($"Payment confirmed! +{status.coins:N0} Coins added. Balance: {status.currentCoins:N0} Coins.");
                    _pollCoroutine = null;
                    yield break;
                }

                if (string.Equals(status.status, "EXPIRED", System.StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(status.status, "CANCELLED", System.StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(status.status, "CANCELED", System.StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(status.status, "FAILED", System.StringComparison.OrdinalIgnoreCase))
                {
                    SetStatus("Order expired or cancelled. Please create a new QR.");
                    _pollCoroutine = null;
                    yield break;
                }
            }
        }

        private void OpenCheckoutInBrowser()
        {
            if (!string.IsNullOrEmpty(_activeCheckoutUrl))
                Application.OpenURL(_activeCheckoutUrl);
        }

        private void StopPolling()
        {
            if (_pollCoroutine != null)
            {
                StopCoroutine(_pollCoroutine);
                _pollCoroutine = null;
            }
        }

        private void SetStatus(string msg)
        {
            if (txtStatus != null) txtStatus.text = msg;
        }
    }
}
