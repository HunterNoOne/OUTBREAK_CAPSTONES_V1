using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using OUTBREAK.Core;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Quản lý Cửa Hàng (Shop Modal) trong sảnh Khoa_Lobby_V2.
    /// Quản lý số dư tiền xu theo tài khoản (UID / GameSession / PlayerPrefs / Firestore),
    /// điều phối đóng/mở Shop, đồng bộ Currency_Badge trên Header và kích hoạt mua Map 2.
    /// </summary>
    public class LobbyShopManager : MonoBehaviour
    {
        public static LobbyShopManager Instance { get; private set; }

        public const int DEFAULT_STARTING_COINS = 1000;
        public const int MAP2_DEFAULT_PRICE = 1000;
        public const int MAP2_INDEX = 1; // Map 2: Khu Rừng có index là 1 trong MapDatabase

        public static event Action<int> OnCoinsChanged;
        public static event Action<int> OnMapPurchased;
        public static event Action<int> OnMapPurchasedEvent;

        [Header("Modal Windows & Panels")]
        [SerializeField] private GameObject dimBackground;
        [SerializeField] private RectTransform shopCard;
        [SerializeField] private CanvasGroup shopCanvasGroup;

        [Header("Shop Header Controls")]
        [SerializeField] private TextMeshProUGUI txtTitle;
        [SerializeField] private TextMeshProUGUI txtBalance;
        [SerializeField] private Button btnClose;

        [Header("Card Container")]
        [SerializeField] private Transform cardContainer;
        [SerializeField] private LobbyShopMapCard map2Card;
        [SerializeField] private TextMeshProUGUI txtShopStatus;

        [Header("External TopBar References")]
        [SerializeField] private Button btnShop;
        [SerializeField] private TextMeshProUGUI txtCurrencyBadge;

        private readonly System.Collections.Generic.List<LobbyShopMapCard> shopCards = new System.Collections.Generic.List<LobbyShopMapCard>();
        private Coroutine activeAnimation;
        private Coroutine feedbackCoroutine;
        private bool isExplicitlyOpened = false;
        private bool isBound = false;
        private bool isPurchasing = false;

        public bool IsShopOpen => gameObject.activeSelf && (shopCard != null && shopCard.gameObject.activeSelf);
        public bool IsPurchasing => isPurchasing;

        private void Awake()
        {
            Instance = this;
            AutoBind();
            EnsureCanvasGroup();
        }

        private void Start()
        {
            if (Application.isPlaying && !isExplicitlyOpened)
            {
                gameObject.SetActive(false);
            }
            UpdateBalanceUI();
        }

        private void OnEnable()
        {
            BindListeners();
            UpdateBalanceUI();
            RefreshAllCards();
        }

        private void OnDisable()
        {
            UnbindListeners();
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            if (IsShopOpen && !isPurchasing && UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseShop();
            }
#else
            if (IsShopOpen && !isPurchasing && Input.GetKeyDown(KeyCode.Escape))
            {
                CloseShop();
            }
#endif
        }

        private void Reset() => AutoBind(true);

        [ContextMenu("⚡ Auto Bind Components")]
        public void AutoBindContext() => AutoBind(true);

        public void AutoBind(bool force = false)
        {
            if (isBound && !force && Application.isPlaying) return;
            if (shopCard == null)
            {
                var tr = transform.Find("Shop_Card") ?? transform.Find("Dialog_Card") ?? transform.Find("Card");
                if (tr != null) shopCard = tr.GetComponent<RectTransform>();
            }

            if (dimBackground == null)
            {
                var tr = transform.Find("Dim_Background") ?? transform.Find("Overlay_Dark") ?? transform.Find("Dark_Overlay");
                if (tr != null) dimBackground = tr.gameObject;
            }

            // Nếu chưa tìm thấy shopCard bằng tên chuẩn, tự động quét các con của Panel_Shop_Modal
            if (shopCard == null)
            {
                for (int i = 0; i < transform.childCount; i++)
                {
                    var child = transform.GetChild(i);
                    if (dimBackground == null || child.gameObject != dimBackground)
                    {
                        shopCard = child.GetComponent<RectTransform>();
                        if (shopCard != null) break;
                    }
                }
            }

            // Fallback nếu chính GameObject này là shopCard
            if (shopCard == null)
            {
                shopCard = GetComponent<RectTransform>();
            }

            if (shopCard != null)
            {
                if (txtTitle == null)
                {
                    var tr = shopCard.Find("Txt_Title") ?? shopCard.Find("Header_Bar/Txt_Title") ?? shopCard.Find("Title");
                    if (tr != null) txtTitle = tr.GetComponent<TextMeshProUGUI>();
                }

                if (txtBalance == null)
                {
                    var tr = shopCard.Find("Txt_Balance") ?? shopCard.Find("Header_Bar/Txt_Balance") ?? shopCard.Find("Balance");
                    if (tr != null) txtBalance = tr.GetComponent<TextMeshProUGUI>();
                }

                if (btnClose == null)
                {
                    var tr = shopCard.Find("Btn_Close") ?? shopCard.Find("Header_Bar/Btn_Close") ?? shopCard.Find("Btn_CloseX");
                    if (tr != null) btnClose = tr.GetComponent<Button>();
                }

                if (cardContainer == null)
                {
                    var tr = shopCard.Find("Card_Container") ?? shopCard.Find("Content_Area/Card_Container") ?? shopCard.Find("Container");
                    if (tr != null) cardContainer = tr;
                }

                if (map2Card == null)
                {
                    map2Card = GetComponentInChildren<LobbyShopMapCard>(true);
                }

                if (txtShopStatus == null)
                {
                    var tr = shopCard.Find("Txt_ShopStatus") ?? shopCard.Find("Txt_Status") ?? shopCard.Find("Status");
                    if (tr != null) txtShopStatus = tr.GetComponent<TextMeshProUGUI>();
                }
            }

            shopCards.Clear();
            var foundCards = GetComponentsInChildren<LobbyShopMapCard>(true);
            if (foundCards != null)
            {
                shopCards.AddRange(foundCards);
            }
            if (map2Card != null && !shopCards.Contains(map2Card))
            {
                shopCards.Add(map2Card);
            }

            // Tự động tìm Btn_Shop và Currency_Badge trên [NEW]_Canvas_Lobby
            if (btnShop == null)
            {
                var parentCanvas = GetComponentInParent<Canvas>();
                if (parentCanvas != null)
                {
                    var tr = parentCanvas.transform.Find("Header_TopBar/Header_TopRight_Bar/Btn_Shop")
                          ?? parentCanvas.transform.Find("Header_TopRight_Bar/Btn_Shop")
                          ?? parentCanvas.transform.Find("Btn_Shop");

                    if (tr == null)
                    {
                        foreach (var t in parentCanvas.GetComponentsInChildren<Transform>(true))
                        {
                            if (t != null && t.gameObject.name == "Btn_Shop")
                            {
                                tr = t;
                                break;
                            }
                        }
                    }

                    if (tr != null)
                    {
                        btnShop = tr.GetComponent<Button>() ?? tr.gameObject.AddComponent<Button>();
                        var img = tr.GetComponent<Image>();
                        if (img != null) img.raycastTarget = true;
                    }
                }
            }

            if (txtCurrencyBadge == null)
            {
                var parentCanvas = GetComponentInParent<Canvas>();
                if (parentCanvas != null)
                {
                    var badgeTr = parentCanvas.transform.Find("Header_TopBar/Header_TopRight_Bar/Currency_Badge")
                               ?? parentCanvas.transform.Find("Header_TopRight_Bar/Currency_Badge")
                               ?? parentCanvas.transform.Find("Currency_Badge");
                    if (badgeTr != null)
                    {
                        txtCurrencyBadge = badgeTr.GetComponentInChildren<TextMeshProUGUI>(true);
                    }
                }
            }

            isBound = true;
        }

        private void EnsureCanvasGroup()
        {
            if (shopCard != null && shopCanvasGroup == null)
            {
                shopCanvasGroup = shopCard.GetComponent<CanvasGroup>();
                if (shopCanvasGroup == null)
                {
                    shopCanvasGroup = shopCard.gameObject.AddComponent<CanvasGroup>();
                }
            }
        }

        private void BindListeners()
        {
            UnbindListeners();

            if (btnClose != null) btnClose.onClick.AddListener(CloseShop);

            if (dimBackground != null)
            {
                var dimBtn = dimBackground.GetComponent<Button>();
                if (dimBtn != null) dimBtn.onClick.AddListener(CloseShop);
            }

            if (btnShop != null && LobbyCoordinator.Instance == null)
            {
                btnShop.onClick.RemoveListener(ToggleShop);
                btnShop.onClick.AddListener(ToggleShop);
            }
        }

        private void UnbindListeners()
        {
            if (btnClose != null) btnClose.onClick.RemoveListener(CloseShop);

            if (dimBackground != null)
            {
                var dimBtn = dimBackground.GetComponent<Button>();
                if (dimBtn != null) dimBtn.onClick.RemoveListener(CloseShop);
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // SHOP OPEN / CLOSE / TOGGLE LOGIC
        // ══════════════════════════════════════════════════════════════════════

        [ContextMenu("🛍️ Toggle Shop")]
        public void ToggleShop()
        {
            // Kiểm tra trạng thái thực tế: Cả gameObject và shopCard có đang mở không
            bool isCurrentlyVisible = gameObject.activeSelf && (shopCard == null || shopCard.gameObject.activeSelf);
            if (isCurrentlyVisible)
            {
                CloseShop();
            }
            else
            {
                OpenShop();
            }
        }

        public void OpenShop()
        {
            isExplicitlyOpened = true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            AutoBind();
            EnsureCanvasGroup();
            BindListeners();
            UpdateBalanceUI();
            RefreshAllCards();

            if (txtShopStatus != null) txtShopStatus.gameObject.SetActive(false);

            if (dimBackground != null)
            {
                dimBackground.SetActive(true);
                var dimImg = dimBackground.GetComponent<Image>();
                if (dimImg != null) dimImg.raycastTarget = true;
            }

            if (shopCard != null)
            {
                shopCard.gameObject.SetActive(true);
                shopCard.localScale = Vector3.one;

                // Bật tất cả các con của shopCard
                for (int i = 0; i < shopCard.childCount; i++)
                {
                    shopCard.GetChild(i).gameObject.SetActive(true);
                }
            }

            if (shopCanvasGroup != null)
            {
                shopCanvasGroup.alpha = 1f;
                shopCanvasGroup.interactable = true;
                shopCanvasGroup.blocksRaycasts = true;
            }

            // Mở khóa con trỏ chuột để người chơi tương tác bình thường (ngay cả khi đang trong phòng)
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (LobbyCoordinator.Instance != null)
            {
                LobbyCoordinator.Instance.SetPanelsHiddenForModal(true);
            }

            if (shopCard != null)
            {
                if (activeAnimation != null) StopCoroutine(activeAnimation);
                activeAnimation = StartCoroutine(AnimateOpen());
            }

            Debug.Log("<color=#00FFA3>[LobbyShopManager] Đã mở Cửa Hàng (Shop Modal)!</color>");
        }

        public void CloseShop()
        {
            if (isPurchasing) return;

            if (activeAnimation != null)
            {
                StopCoroutine(activeAnimation);
                activeAnimation = null;
            }

            UnbindListeners();

            if (gameObject.activeInHierarchy && shopCard != null && shopCard.gameObject.activeInHierarchy)
            {
                activeAnimation = StartCoroutine(AnimateClose());
            }
            else
            {
                FinalizeCloseShop();
            }
        }

        private void FinalizeCloseShop()
        {
            if (shopCard != null)
            {
                shopCard.localScale = Vector3.one;
                shopCard.gameObject.SetActive(false);
            }

            if (dimBackground != null) dimBackground.SetActive(false);

            gameObject.SetActive(false);
            isExplicitlyOpened = false;

            if (LobbyCoordinator.Instance != null)
            {
                LobbyCoordinator.Instance.SetPanelsHiddenForModal(false);
            }

            // Khôi phục trạng thái chuột: Nếu đang ở trong phòng thì khóa lại cho gameplay 3D Lobby
            if (LobbyCoordinator.Instance != null && LobbyCoordinator.Instance.IsInRoom)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            Debug.Log("<color=#FFD700>[LobbyShopManager] Đã đóng Cửa Hàng (Shop Modal)!</color>");
        }

        private IEnumerator AnimateClose()
        {
            EnsureCanvasGroup();

            float duration = 0.12f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = t * t; // Quadratic Ease In

                if (shopCard != null)
                {
                    shopCard.localScale = Vector3.LerpUnclamped(Vector3.one, Vector3.one * 0.95f, ease);
                }
                if (shopCanvasGroup != null)
                {
                    shopCanvasGroup.alpha = Mathf.Lerp(1f, 0f, ease);
                }
                yield return null;
            }

            activeAnimation = null;
            FinalizeCloseShop();
        }

        public void RefreshAllCards()
        {
            for (int i = 0; i < shopCards.Count; i++)
            {
                if (shopCards[i] != null) shopCards[i].RefreshCardState();
            }
        }

        public void ShowFeedback(string message, Color color, float duration = 2.5f)
        {
            if (txtShopStatus == null) return;
            if (feedbackCoroutine != null) StopCoroutine(feedbackCoroutine);
            feedbackCoroutine = StartCoroutine(ShowFeedbackRoutine(message, color, duration));
        }

        private IEnumerator ShowFeedbackRoutine(string message, Color color, float duration)
        {
            txtShopStatus.text = message;
            txtShopStatus.color = color;
            txtShopStatus.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(duration);
            if (txtShopStatus != null) txtShopStatus.gameObject.SetActive(false);
            feedbackCoroutine = null;
        }

        private IEnumerator AnimateOpen()
        {
            if (shopCard == null) yield break;

            EnsureCanvasGroup();

            float duration = 0.15f;
            float elapsed = 0f;

            shopCard.localScale = Vector3.one * 0.95f;
            if (shopCanvasGroup != null) shopCanvasGroup.alpha = 0.5f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3); // Cubic Ease Out

                shopCard.localScale = Vector3.LerpUnclamped(Vector3.one * 0.95f, Vector3.one, ease);
                if (shopCanvasGroup != null)
                {
                    shopCanvasGroup.alpha = Mathf.Lerp(0.5f, 1f, ease);
                }
                yield return null;
            }

            shopCard.localScale = Vector3.one;
            if (shopCanvasGroup != null) shopCanvasGroup.alpha = 1f;
            activeAnimation = null;
        }

        // ══════════════════════════════════════════════════════════════════════
        // DATA STORAGE & BALANCE (COINS & MAPS)
        // ══════════════════════════════════════════════════════════════════════

        public static string GetCurrentAccountKey()
        {
            if (GameSession.CurrentUser != null && !string.IsNullOrEmpty(GameSession.CurrentUser.uid))
            {
                return GameSession.CurrentUser.uid;
            }

            if (FirebaseAuthManager.Instance != null && FirebaseAuthManager.Instance.CurrentUser != null)
            {
                return FirebaseAuthManager.Instance.CurrentUser.UserId;
            }

            string nick = PlayerProfileManager.GetNickname();
            if (!string.IsNullOrEmpty(nick))
            {
                return "USER_" + nick;
            }

            return "DEFAULT_AGENT";
        }

        public static int GetCoins()
        {
            // 1. Nếu đã đăng nhập tài khoản Backend/Firebase, đọc trực tiếp trường coins từ Server
            if (GameSession.CurrentUser != null && GameSession.CurrentUser.coins >= 0)
            {
                return GameSession.CurrentUser.coins;
            }

            // 2. Dự phòng đọc từ PlayerPrefs theo khóa tài khoản an toàn (chế độ offline)
            string accKey = "OUTBREAK_COINS_" + GetCurrentAccountKey();
            if (PlayerPrefs.HasKey(accKey))
            {
                return PlayerPrefs.GetInt(accKey);
            }

            // 3. Fallback mặc định 1000 Xu
            return DEFAULT_STARTING_COINS;
        }

        public static void SetCoins(int amount)
        {
            int safeAmount = Mathf.Max(0, amount);

            if (GameSession.CurrentUser != null)
            {
                GameSession.CurrentUser.coins = safeAmount;
            }

            string key = "OUTBREAK_COINS_" + GetCurrentAccountKey();
            PlayerPrefs.SetInt(key, safeAmount);
            PlayerPrefs.Save();

            OnCoinsChanged?.Invoke(safeAmount);

            if (Instance != null)
            {
                Instance.UpdateBalanceUI();
            }
            RefreshCurrencyBadgeDirectly();
        }

        public static void RefreshCurrencyBadgeDirectly(TextMeshProUGUI targetBadge = null)
        {
            int coins = GetCoins();
            string formattedCoins = coins.ToString("N0");

            if (targetBadge != null)
            {
                targetBadge.text = formattedCoins;
                return;
            }

            if (Instance != null && Instance.txtCurrencyBadge != null)
            {
                Instance.txtCurrencyBadge.text = formattedCoins;
                return;
            }

            // Tìm Currency_Badge trong các Canvas hiện có của Scene
            var allCanvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (allCanvases != null)
            {
                foreach (var canvas in allCanvases)
                {
                    if (canvas == null) continue;
                    var badgeTr = canvas.transform.Find("Header_TopBar/Header_TopRight_Bar/Currency_Badge")
                               ?? canvas.transform.Find("Header_TopRight_Bar/Currency_Badge")
                               ?? canvas.transform.Find("Currency_Badge");

                    if (badgeTr == null)
                    {
                        foreach (var t in canvas.GetComponentsInChildren<Transform>(true))
                        {
                            if (t != null && t.gameObject.name == "Currency_Badge")
                            {
                                badgeTr = t;
                                break;
                            }
                        }
                    }

                    if (badgeTr != null)
                    {
                        var tmp = badgeTr.GetComponentInChildren<TextMeshProUGUI>(true);
                        if (tmp != null)
                        {
                            tmp.text = formattedCoins;
                            if (Instance != null) Instance.txtCurrencyBadge = tmp;
                            break;
                        }
                    }
                }
            }
        }

        public static bool IsMapPurchased(int mapIndex)
        {
            // Map 0 (Cơ Sở Thí Nghiệm) là map mặc định miễn phí, luôn mở khóa
            if (mapIndex == 0) return true;

            if (GameSession.CurrentUser != null && GameSession.CurrentUser.unlockedMaps != null)
            {
                return GameSession.CurrentUser.unlockedMaps.Contains(mapIndex);
            }

            string key = $"OUTBREAK_MAP_PURCHASED_{mapIndex}_" + GetCurrentAccountKey();
            return PlayerPrefs.GetInt(key, 0) == 1;
        }

        public static bool TryPurchaseMap(int mapIndex, int price)
        {
            if (Instance != null && Instance.isPurchasing)
            {
                return false;
            }

            if (IsMapPurchased(mapIndex))
            {
                Debug.LogWarning($"[LobbyShopManager] Map index {mapIndex} đã được sở hữu từ trước!");
                return false;
            }

            int currentCoins = GetCoins();
            if (currentCoins < price)
            {
                Debug.LogWarning($"[LobbyShopManager] Không đủ xu! Hiện có: {currentCoins}, Cần: {price}");
                Instance?.ShowFeedback($"Không đủ Xu! Cần {price:N0} Xu.", new Color(1f, 0.35f, 0.35f));
                return false;
            }

            if (ApiManager.Instance != null && !string.IsNullOrEmpty(GameSession.FirebaseIdToken))
            {
                PurchaseMapViaServerAsync(mapIndex);
                return true;
            }

            // Fallback offline nếu chưa kết nối Backend
            int remainingCoins = currentCoins - price;
            SetCoins(remainingCoins);

            string key = $"OUTBREAK_MAP_PURCHASED_{mapIndex}_" + GetCurrentAccountKey();
            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();

            NotifyMapPurchaseSuccess(mapIndex);
            Instance?.ShowFeedback("Mở khóa bản đồ thành công!", new Color(0f, 1f, 0.64f));
            return true;
        }

        private static async void PurchaseMapViaServerAsync(int mapIndex)
        {
            if (Instance != null)
            {
                Instance.isPurchasing = true;
                Instance.SetAllCardsPurchasing(true);
                Instance.ShowFeedback("Đang xử lý giao dịch...", new Color(1f, 0.84f, 0f), 10f);
            }

            var res = await ApiManager.Instance.PurchaseMapAsync(mapIndex);

            if (Instance != null)
            {
                Instance.isPurchasing = false;
                Instance.SetAllCardsPurchasing(false);
            }

            if (res != null && res.success)
            {
                string key = $"OUTBREAK_MAP_PURCHASED_{mapIndex}_" + GetCurrentAccountKey();
                PlayerPrefs.SetInt(key, 1);
                PlayerPrefs.Save();

                SetCoins(res.coins);
                NotifyMapPurchaseSuccess(mapIndex);
                Instance?.ShowFeedback("Mở khóa bản đồ thành công!", new Color(0f, 1f, 0.64f));
                Debug.Log($"<color=#00FF88>[LobbyShopManager] Server xác nhận mua thành công Map {mapIndex}! Số dư Xu còn lại: {res.coins:N0}.</color>");
            }
            else
            {
                string errMsg = string.IsNullOrEmpty(res?.error) ? "Giao dịch thất bại!" : res.error;
                Debug.LogWarning($"[LobbyShopManager] Mua Map {mapIndex} thất bại trên Server: {errMsg}");
                Instance?.ShowFeedback(errMsg, new Color(1f, 0.35f, 0.35f));
                Instance?.RefreshAllCards();
            }
        }

        private void SetAllCardsPurchasing(bool purchasing)
        {
            for (int i = 0; i < shopCards.Count; i++)
            {
                if (shopCards[i] != null) shopCards[i].SetPurchasingState(purchasing);
            }
        }

        private static void NotifyMapPurchaseSuccess(int mapIndex)
        {
            OnMapPurchased?.Invoke(mapIndex);
            OnMapPurchasedEvent?.Invoke(mapIndex);

            LobbyPlayer3D.SyncLocalMap2OwnershipToNetwork();

            var matchStart = UnityEngine.Object.FindFirstObjectByType<LobbyMatchStartModule>();
            if (matchStart != null) matchStart.RefreshMatchButtonState();

            var mapModule = UnityEngine.Object.FindFirstObjectByType<LobbyMapModule>();
            if (mapModule != null) mapModule.UpdateVisuals();

            Instance?.RefreshAllCards();
        }

        public void UpdateBalanceUI()
        {
            int coins = GetCoins();
            string formattedCoins = coins.ToString("N0"); // Ví dụ: 9,005 hoặc 1,000

            // Cập nhật text trong cửa hàng
            if (txtBalance != null)
            {
                txtBalance.text = $"Số dư: <color=#FFD700>{formattedCoins}</color> Xu (ELO)";
            }

            // Đồng bộ trực tiếp lên Currency_Badge ngoài Header
            if (txtCurrencyBadge != null)
            {
                txtCurrencyBadge.text = formattedCoins;
            }
            else
            {
                // Thử tìm lại Currency_Badge nếu ban đầu chưa liên kết
                AutoBind();
                if (txtCurrencyBadge != null)
                {
                    txtCurrencyBadge.text = formattedCoins;
                }
                else
                {
                    RefreshCurrencyBadgeDirectly();
                }
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // SERVER PERSISTENCE HANDLED VIA ApiManager (/api/shop/purchase-map)
        // ══════════════════════════════════════════════════════════════════════
    }
}
