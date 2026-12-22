using System;
using System.Collections;
using System.Collections.Generic;
using OUTBREAK.Lobby.Shop;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Thin Facade & UI Modal Coordinator for the Lobby Shop.
    /// Keeps all serialized Inspector references & static APIs intact while delegating
    /// storage, HTTP networking, purchase orchestration, and card presentation to SOLID services.
    /// </summary>
    public class LobbyShopManager : MonoBehaviour
    {
        public static LobbyShopManager Instance { get; private set; }

        public const int DEFAULT_STARTING_COINS = 1000;
        public const int MAP2_DEFAULT_PRICE = 1000;
        public const int MAP2_INDEX = 1;

        public static event Action<int> OnCoinsChanged;
        public static event Action<int> OnMapPurchased;
        public static event Action<int> OnMapPurchasedEvent;
        public static event Action<string> OnCharacterPurchased;

        private static readonly Color ColorSuccess = new Color(0f, 1f, 0.64f);
        private static readonly Color ColorError = new Color(1f, 0.35f, 0.35f);
        private static readonly Color ColorPending = new Color(1f, 0.84f, 0f);

        private static ShopPurchaseService _purchaseService;
        private static IShopApiClient _apiClient;

        private static ShopPurchaseService PurchaseService
        {
            get
            {
                EnsureServicesInitialized();
                return _purchaseService;
            }
        }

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
        [SerializeField] private LobbyShopMapCard mapCardPrefab;
        [FormerlySerializedAs("characterCardTemplate")]
        [SerializeField] private LobbyShopCharacterCard characterCardPrefab;
        [SerializeField] private TextMeshProUGUI txtShopStatus;

        [Header("Shop Tabs")]
        [SerializeField] private Button btnTabMaps;
        [SerializeField] private Button btnTabCharacters;
        [SerializeField] private Image imgTabMapsBg;
        [SerializeField] private Image imgTabCharactersBg;
        [SerializeField] private GameObject mapsTabContent;
        [SerializeField] private GameObject charactersTabContent;

        [Header("External TopBar References")]
        [SerializeField] private Button btnShop;
        [SerializeField] private TextMeshProUGUI txtCurrencyBadge;

        private ShopCatalogPresenter _catalogPresenter;
        private Coroutine activeAnimation;
        private Coroutine feedbackCoroutine;
        private volatile bool pendingRemoteCatalogRefresh;
        private bool isExplicitlyOpened;
        private bool isBound;

        public bool IsShopOpen => gameObject.activeSelf && shopCard != null && shopCard.gameObject.activeSelf;
        public bool IsPurchasing => PurchaseService.IsPurchasing;

        private static void EnsureServicesInitialized()
        {
            if (_purchaseService != null) return;

            var storage = new PlayerPrefsShopStorage(DEFAULT_STARTING_COINS);
            _apiClient = new UnityWebShopApiClient();
            _purchaseService = new ShopPurchaseService(storage, _apiClient);

            _purchaseService.OnCoinsChanged += coins =>
            {
                OnCoinsChanged?.Invoke(coins);
                Instance?.UpdateBalanceUI();
                RefreshCurrencyBadgeDirectly();
            };

            _purchaseService.OnMapPurchased += NotifyMapPurchaseSuccess;
            _purchaseService.OnCharacterPurchased += charId =>
            {
                OnCharacterPurchased?.Invoke(charId);
                Instance?.RefreshAllCards();
            };

            _purchaseService.OnPurchasingStateChanged += purchasing =>
            {
                if (Instance == null) return;
                Instance._catalogPresenter?.SetAllCardsPurchasing(purchasing);
                if (purchasing)
                    Instance.ShowFeedback("Processing transaction...", ColorPending, 10f);
            };

            _purchaseService.OnFeedback += (msg, isSuccess) =>
            {
                Instance?.ShowFeedback(msg, isSuccess ? ColorSuccess : ColorError);
                Instance?.RefreshAllCards();
            };
        }

        private void Reset() => AutoBind(true);

        private void Awake()
        {
            Instance = this;
            EnsureServicesInitialized();
            _catalogPresenter = new ShopCatalogPresenter(_apiClient);
            AutoBind();
            EnsureCanvasGroup();
        }

        private void Start()
        {
            if (Application.isPlaying && !isExplicitlyOpened)
                gameObject.SetActive(false);

            UpdateBalanceUI();
        }

        private void OnEnable()
        {
            BindListeners();
            SelectTab(0);
            UpdateBalanceUI();
            RefreshAllCards();

            if (Application.isPlaying)
            {
                WebSocketSessionTransport.OnShopCatalogUpdated -= HandleRemoteCatalogUpdated;
                WebSocketSessionTransport.OnShopCatalogUpdated += HandleRemoteCatalogUpdated;
                _catalogPresenter?.SyncAllCatalogs(this);
            }
        }

        private void OnDisable()
        {
            WebSocketSessionTransport.OnShopCatalogUpdated -= HandleRemoteCatalogUpdated;
            UnbindListeners();
        }

        private void Update()
        {
            if (pendingRemoteCatalogRefresh)
            {
                pendingRemoteCatalogRefresh = false;
                _catalogPresenter?.SyncAllCatalogs(this);
            }

            if (!IsShopOpen || IsPurchasing) return;

#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
                CloseShop();
#else
            if (Input.GetKeyDown(KeyCode.Escape))
                CloseShop();
#endif
        }

        private void HandleRemoteCatalogUpdated() => pendingRemoteCatalogRefresh = true;

        public void SelectTab(int tabIndex)
        {
            bool showMaps = tabIndex == 0;
            if (mapsTabContent != null) mapsTabContent.SetActive(showMaps);
            if (charactersTabContent != null) charactersTabContent.SetActive(!showMaps);

            Color activeBg = new Color(0f, 0.90f, 1f, 1f);
            Color inactiveBg = new Color(0.027f, 0.082f, 0.125f, 0.90f);
            Color activeText = new Color(0.02f, 0.05f, 0.09f, 1f);
            Color inactiveText = new Color(0f, 0.96f, 1f, 1f);

            if (imgTabMapsBg != null) imgTabMapsBg.color = showMaps ? activeBg : inactiveBg;
            if (imgTabCharactersBg != null) imgTabCharactersBg.color = !showMaps ? activeBg : inactiveBg;

            var mapsTxt = btnTabMaps != null ? btnTabMaps.GetComponentInChildren<TextMeshProUGUI>() : null;
            var charsTxt = btnTabCharacters != null ? btnTabCharacters.GetComponentInChildren<TextMeshProUGUI>() : null;
            if (mapsTxt != null) mapsTxt.color = showMaps ? activeText : inactiveText;
            if (charsTxt != null) charsTxt.color = !showMaps ? activeText : inactiveText;
        }

        [ContextMenu("Auto Bind Components")]
        public void AutoBindContext() => AutoBind(true);

        public void AutoBind(bool force = false)
        {
            if (isBound && !force && Application.isPlaying) return;

            if (shopCard == null) shopCard = GetComponent<RectTransform>();
            if (map2Card == null) map2Card = GetComponentInChildren<LobbyShopMapCard>(true);

            var existingMapCards = new List<LobbyShopMapCard>();
            var foundCards = GetComponentsInChildren<LobbyShopMapCard>(true);
            if (foundCards != null) existingMapCards.AddRange(foundCards);
            if (map2Card != null && !existingMapCards.Contains(map2Card)) existingMapCards.Add(map2Card);

            Transform charParent = charactersTabContent != null ? charactersTabContent.transform : cardContainer;
            _catalogPresenter?.BindContainers(cardContainer, mapCardPrefab, charParent, characterCardPrefab, existingMapCards);
            isBound = true;
        }

        [ContextMenu("Toggle Shop")]
        public void ToggleShop()
        {
            bool isCurrentlyVisible = gameObject.activeSelf && (shopCard == null || shopCard.gameObject.activeSelf);
            if (isCurrentlyVisible) CloseShop();
            else OpenShop();
        }

        public void OpenShop()
        {
            isExplicitlyOpened = true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            AutoBind();
            EnsureCanvasGroup();
            BindListeners();
            SelectTab(0);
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
                for (int i = 0; i < shopCard.childCount; i++)
                    shopCard.GetChild(i).gameObject.SetActive(true);
            }
            SelectTab(0);

            if (shopCanvasGroup != null)
            {
                shopCanvasGroup.alpha = 1f;
                shopCanvasGroup.interactable = true;
                shopCanvasGroup.blocksRaycasts = true;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            LobbyCoordinator.Instance?.SetPanelsHiddenForModal(true);

            if (shopCard != null)
            {
                if (activeAnimation != null) StopCoroutine(activeAnimation);
                activeAnimation = StartCoroutine(AnimateOpen());
            }

            Debug.Log("<color=#00FFA3>[LobbyShopManager] Shop Opened (Shop Modal)!</color>");
        }

        public void CloseShop()
        {
            if (IsPurchasing) return;

            if (activeAnimation != null)
            {
                StopCoroutine(activeAnimation);
                activeAnimation = null;
            }

            UnbindListeners();

            if (gameObject.activeInHierarchy && shopCard != null && shopCard.gameObject.activeInHierarchy)
                activeAnimation = StartCoroutine(AnimateClose());
            else
                FinalizeCloseShop();
        }

        public void RefreshAllCards() => _catalogPresenter?.RefreshAllCards();

        public void ShowFeedback(string message, Color color, float duration = 2.5f)
        {
            if (txtShopStatus == null) return;
            if (feedbackCoroutine != null) StopCoroutine(feedbackCoroutine);
            feedbackCoroutine = StartCoroutine(ShowFeedbackRoutine(message, color, duration));
        }

        public void UpdateBalanceUI()
        {
            string formattedCoins = GetCoins().ToString("N0");

            if (txtBalance != null)
                txtBalance.text = $"COINS: <color=#FFD700>{formattedCoins}</color>";

            if (txtCurrencyBadge != null)
                txtCurrencyBadge.text = formattedCoins;
            else
                LobbyCoordinator.Instance?.UpdateCurrencyBadge();
        }

        // ── Static Facade API (Backward-Compatible) ─────────────────────────────

        public static string GetCurrentAccountKey() => PurchaseService.GetAccountKey();
        public static int GetCoins() => PurchaseService.GetCoins();
        public static void SetCoins(int amount) => PurchaseService.SetCoins(amount);
        public static bool IsMapPurchased(int mapIndex) => PurchaseService.IsMapOwned(mapIndex);
        public static bool TryPurchaseMap(int mapIndex, int price) => PurchaseService.TryPurchaseMap(mapIndex, price);
        public static bool IsCharacterOwned(string characterId) => PurchaseService.IsCharacterOwned(characterId);
        public static void SetCharacterOwnedLocal(string characterId) => PurchaseService.SetCharacterOwnedLocal(characterId);

        public static void PurchaseCharacter(string characterId, int price, Action<bool, string> onComplete = null)
        {
            MonoBehaviour runner = (Instance != null && Instance.gameObject.activeInHierarchy)
                ? (MonoBehaviour)Instance
                : ApiManager.Instance;
            PurchaseService.PurchaseCharacter(characterId, price, runner, onComplete);
        }

        public static void RefreshCurrencyBadgeDirectly(TextMeshProUGUI targetBadge = null)
        {
            string formattedCoins = GetCoins().ToString("N0");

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

            LobbyCoordinator.Instance?.UpdateCurrencyBadge();
        }

        // ── Private UI Helpers ──────────────────────────────────────────────────

        private void EnsureCanvasGroup()
        {
            if (shopCard != null && shopCanvasGroup == null)
                shopCanvasGroup = shopCard.GetComponent<CanvasGroup>() ?? shopCard.gameObject.AddComponent<CanvasGroup>();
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

        private void FinalizeCloseShop()
        {
            if (shopCard != null) shopCard.gameObject.SetActive(false);
            if (dimBackground != null) dimBackground.SetActive(false);

            gameObject.SetActive(false);
            isExplicitlyOpened = false;

            LobbyCoordinator.Instance?.SetPanelsHiddenForModal(false);

            bool lockCursor = LobbyCoordinator.Instance != null && LobbyCoordinator.Instance.IsInRoom;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;

            Debug.Log("<color=#FFD700>[LobbyShopManager] Shop Closed (Shop Modal)!</color>");
        }

        private IEnumerator AnimateOpen()
        {
            if (shopCard == null) yield break;
            EnsureCanvasGroup();

            const float duration = 0.15f;
            float elapsed = 0f;
            if (shopCanvasGroup != null) shopCanvasGroup.alpha = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3);
                if (shopCanvasGroup != null) shopCanvasGroup.alpha = Mathf.Lerp(0f, 1f, ease);
                yield return null;
            }

            if (shopCanvasGroup != null) shopCanvasGroup.alpha = 1f;
            activeAnimation = null;
        }

        private IEnumerator AnimateClose()
        {
            EnsureCanvasGroup();

            const float duration = 0.12f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = t * t;
                if (shopCanvasGroup != null) shopCanvasGroup.alpha = Mathf.Lerp(1f, 0f, ease);
                yield return null;
            }

            activeAnimation = null;
            FinalizeCloseShop();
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

        private static void NotifyMapPurchaseSuccess(int mapIndex)
        {
            OnMapPurchased?.Invoke(mapIndex);
            OnMapPurchasedEvent?.Invoke(mapIndex);

            LobbyPlayer3D.SyncLocalMap2OwnershipToNetwork();

            var matchStart = FindFirstObjectByType<LobbyMatchStartModule>();
            if (matchStart != null) matchStart.RefreshMatchButtonState();

            var mapModule = FindFirstObjectByType<LobbyMapModule>();
            if (mapModule != null) mapModule.UpdateVisuals();

            Instance?.RefreshAllCards();
        }
    }
}
