using System;
using System.Collections;
using System.Collections.Generic;
using OUTBREAK.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace OUTBREAK.Lobby
{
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

        private readonly List<LobbyShopMapCard> shopCards = new List<LobbyShopMapCard>();
        private readonly List<LobbyShopCharacterCard> spawnedCharacterCards = new List<LobbyShopCharacterCard>();
        private Coroutine activeAnimation;
        private Coroutine feedbackCoroutine;
        private volatile bool pendingRemoteCatalogRefresh;
        private bool isExplicitlyOpened = false;
        private bool isBound = false;
        private bool isPurchasing = false;

        public bool IsShopOpen => gameObject.activeSelf && shopCard != null && shopCard.gameObject.activeSelf;
        public bool IsPurchasing => isPurchasing;

        private void Reset() => AutoBind(true);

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
            SelectTab(0);
            UpdateBalanceUI();
            RefreshAllCards();
            if (Application.isPlaying)
            {
                WebSocketSessionTransport.OnShopCatalogUpdated -= HandleRemoteCatalogUpdated;
                WebSocketSessionTransport.OnShopCatalogUpdated += HandleRemoteCatalogUpdated;
                StartCoroutine(SyncShopCatalogFromServer());
                StartCoroutine(SyncCharacterCatalogFromServer());
            }
        }

        private IEnumerator SyncShopCatalogFromServer()
        {
            if (ApiManager.Instance == null) yield break;
            string url = $"{ApiManager.Instance.GetBaseUrl()}/api/shop/maps";
            using var req = UnityEngine.Networking.UnityWebRequest.Get(url);
            req.timeout = 8;
            yield return req.SendWebRequest();

            if (req.result != UnityEngine.Networking.UnityWebRequest.Result.Success) yield break;

            string wrapped = "{\"items\":" + req.downloadHandler.text + "}";
            var catalog = JsonUtility.FromJson<ShopMapListWrapper>(wrapped);
            if (catalog?.items == null) yield break;

            var localMapCatalog = MapCatalog.Instance;
            var activePaidMapIds = new HashSet<int>();

            foreach (var item in catalog.items)
            {
                if (item == null) continue;

                var localMapDef = localMapCatalog != null
                    ? localMapCatalog.UpsertRuntimeMap(item.mapId, item.name, item.price, item.thumbnailUrl)
                    : null;

                if (item.price <= 0) continue;
                activePaidMapIds.Add(item.mapId);

                LobbyShopMapCard targetCard = shopCards.Find(c => c != null && c.MapIndex == item.mapId);
                if (targetCard != null)
                {
                    targetCard.gameObject.SetActive(true);
                    targetCard.ApplyServerCatalog(item.name, item.price);
                    if (localMapDef?.PreviewImage != null) targetCard.SetThumbnail(localMapDef.PreviewImage);
                }
                else if (mapCardPrefab != null && cardContainer != null)
                {
                    targetCard = Instantiate(mapCardPrefab, cardContainer);
                    targetCard.gameObject.SetActive(true);
                    targetCard.Setup(item.mapId, item.name, item.price);
                    if (localMapDef?.PreviewImage != null) targetCard.SetThumbnail(localMapDef.PreviewImage);
                    shopCards.Add(targetCard);
                }

                if (targetCard != null && !string.IsNullOrWhiteSpace(item.thumbnailUrl))
                {
                    StartCoroutine(LoadMapThumbnailCoroutine(item.thumbnailUrl, localMapDef, targetCard));
                }
            }

            foreach (var card in shopCards)
            {
                if (card != null && !activePaidMapIds.Contains(card.MapIndex))
                {
                    card.gameObject.SetActive(false);
                }
            }
        }

        [Serializable]
        private class ShopMapListWrapper
        {
            public ShopMapServerItem[] items;
        }

        [Serializable]
        private class ShopMapServerItem
        {
            public int mapId;
            public string name;
            public int price;
            public bool isActive;
            public string thumbnailUrl;
        }

        private IEnumerator LoadMapThumbnailCoroutine(string rawUrl, MapInfo mapDef, LobbyShopMapCard card)
        {
            string fullUrl = rawUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                ? rawUrl
                : $"{ApiManager.Instance.GetBaseUrl().TrimEnd('/')}/{rawUrl.TrimStart('/')}";

            using var req = UnityEngine.Networking.UnityWebRequestTexture.GetTexture(fullUrl);
            req.timeout = 8;
            yield return req.SendWebRequest();

            if (req.result != UnityEngine.Networking.UnityWebRequest.Result.Success) yield break;
            var tex = UnityEngine.Networking.DownloadHandlerTexture.GetContent(req);
            if (tex == null) yield break;

            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            if (mapDef != null) mapDef.PreviewImage = sprite;
            if (card != null) card.SetThumbnail(sprite);
        }

        private IEnumerator SyncCharacterCatalogFromServer()
        {
            if (ApiManager.Instance == null) yield break;
            string url = $"{ApiManager.Instance.GetBaseUrl()}/api/shop/characters";
            using var req = UnityEngine.Networking.UnityWebRequest.Get(url);
            req.timeout = 8;
            yield return req.SendWebRequest();

            if (req.result != UnityEngine.Networking.UnityWebRequest.Result.Success) yield break;

            string wrapped = "{\"items\":" + req.downloadHandler.text + "}";
            var catalogData = JsonUtility.FromJson<ShopCharacterListWrapper>(wrapped);
            if (catalogData?.items == null) yield break;

            var localCatalog = OUTBREAK.Character.CharacterCatalog.Instance;
            var activePaidCharIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in catalogData.items)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.characterId)) continue;

                var localDef = localCatalog != null
                    ? localCatalog.UpsertRuntimeCharacter(
                        item.characterId,
                        item.name,
                        item.price,
                        item.prefabKey,
                        item.thumbnailUrl,
                        item.description)
                    : null;

                LobbyShopCharacterCard targetCard = null;
                if (item.price > 0)
                {
                    activePaidCharIds.Add(item.characterId);
                    targetCard = spawnedCharacterCards.Find(c =>
                        c != null && string.Equals(c.CharacterId, item.characterId, StringComparison.OrdinalIgnoreCase));

                    if (targetCard != null)
                    {
                        targetCard.gameObject.SetActive(true);
                        targetCard.Setup(item.characterId, item.name, item.price, localDef?.thumbnail);
                    }
                    else if (characterCardPrefab != null)
                    {
                        Transform targetParent = charactersTabContent != null ? charactersTabContent.transform : cardContainer;
                        if (targetParent != null)
                        {
                            targetCard = Instantiate(characterCardPrefab, targetParent);
                            targetCard.gameObject.SetActive(true);
                            targetCard.Setup(item.characterId, item.name, item.price, localDef?.thumbnail);
                            spawnedCharacterCards.Add(targetCard);
                        }
                    }
                }

                if (!string.IsNullOrWhiteSpace(item.thumbnailUrl))
                {
                    StartCoroutine(LoadCharacterThumbnailCoroutine(item.thumbnailUrl, localDef, targetCard));
                }
            }

            foreach (var card in spawnedCharacterCards)
            {
                if (card != null && !activePaidCharIds.Contains(card.CharacterId))
                {
                    card.gameObject.SetActive(false);
                }
            }
        }

        private IEnumerator LoadCharacterThumbnailCoroutine(
            string rawUrl,
            OUTBREAK.Character.CharacterDefinition definition,
            LobbyShopCharacterCard card)
        {
            string fullUrl = rawUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                ? rawUrl
                : $"{ApiManager.Instance.GetBaseUrl().TrimEnd('/')}/{rawUrl.TrimStart('/')}";

            using var req = UnityEngine.Networking.UnityWebRequestTexture.GetTexture(fullUrl);
            req.timeout = 8;
            yield return req.SendWebRequest();

            if (req.result != UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[LobbyShopManager] Failed to load character thumbnail from '{fullUrl}': {req.error}");
                yield break;
            }

            var tex = UnityEngine.Networking.DownloadHandlerTexture.GetContent(req);
            if (tex == null) yield break;

            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            if (definition != null) definition.thumbnail = sprite;
            if (card != null) card.Setup(card.CharacterId, null, -1, sprite);
            Debug.Log($"[LobbyShopManager] Loaded remote character thumbnail: {fullUrl}");
        }

        [Serializable]
        private class ShopCharacterListWrapper
        {
            public ShopCharacterServerItem[] items;
        }

        [Serializable]
        private class ShopCharacterServerItem
        {
            public string characterId;
            public string name;
            public int price;
            public bool isActive;
            public string prefabKey;
            public string thumbnailUrl;
            public string description;
        }

        private void OnDisable()
        {
            WebSocketSessionTransport.OnShopCatalogUpdated -= HandleRemoteCatalogUpdated;
            UnbindListeners();
        }

        private void HandleRemoteCatalogUpdated()
        {
            pendingRemoteCatalogRefresh = true;
        }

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

        private void Update()
        {
            if (pendingRemoteCatalogRefresh)
            {
                pendingRemoteCatalogRefresh = false;
                StartCoroutine(SyncShopCatalogFromServer());
                StartCoroutine(SyncCharacterCatalogFromServer());
            }

            if (!IsShopOpen || isPurchasing) return;

#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
                CloseShop();
#else
            if (Input.GetKeyDown(KeyCode.Escape))
                CloseShop();
#endif
        }

        [ContextMenu("Auto Bind Components")]
        public void AutoBindContext() => AutoBind(true);

        public void AutoBind(bool force = false)
        {
            if (isBound && !force && Application.isPlaying) return;

            if (shopCard == null) shopCard = GetComponent<RectTransform>();
            if (map2Card == null) map2Card = GetComponentInChildren<LobbyShopMapCard>(true);

            shopCards.Clear();
            var foundCards = GetComponentsInChildren<LobbyShopMapCard>(true);
            if (foundCards != null) shopCards.AddRange(foundCards);
            if (map2Card != null && !shopCards.Contains(map2Card)) shopCards.Add(map2Card);

            isBound = true;
        }

        [ContextMenu("Toggle Shop")]
        public void ToggleShop()
        {
            bool isCurrentlyVisible = gameObject.activeSelf && (shopCard == null || shopCard.gameObject.activeSelf);
            if (isCurrentlyVisible)
                CloseShop();
            else
                OpenShop();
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
                {
                    shopCard.GetChild(i).gameObject.SetActive(true);
                }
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

        public void UpdateBalanceUI()
        {
            string formattedCoins = GetCoins().ToString("N0");

            if (txtBalance != null)
            {
                txtBalance.text = $"COINS: <color=#FFD700>{formattedCoins}</color>";
            }

            if (txtCurrencyBadge != null)
            {
                txtCurrencyBadge.text = formattedCoins;
            }
            else
            {
                LobbyCoordinator.Instance?.UpdateCurrencyBadge();
            }
        }

        public static string GetCurrentAccountKey()
        {
            if (GameSession.CurrentUser != null && !string.IsNullOrEmpty(GameSession.CurrentUser.uid))
                return GameSession.CurrentUser.uid;

            if (FirebaseAuthManager.Instance != null && FirebaseAuthManager.Instance.CurrentUser != null)
                return FirebaseAuthManager.Instance.CurrentUser.UserId;

            string nick = PlayerProfileManager.GetNickname();
            if (!string.IsNullOrEmpty(nick))
                return "USER_" + nick;

            return "DEFAULT_AGENT";
        }

        public static int GetCoins()
        {
            if (GameSession.CurrentUser != null && GameSession.CurrentUser.coins >= 0)
                return GameSession.CurrentUser.coins;

            string accKey = GetCoinsPrefKey();
            if (PlayerPrefs.HasKey(accKey))
                return PlayerPrefs.GetInt(accKey);

            return DEFAULT_STARTING_COINS;
        }

        public static void SetCoins(int amount)
        {
            int safeAmount = Mathf.Max(0, amount);

            if (GameSession.CurrentUser != null)
                GameSession.CurrentUser.coins = safeAmount;

            PlayerPrefs.SetInt(GetCoinsPrefKey(), safeAmount);
            PlayerPrefs.Save();

            OnCoinsChanged?.Invoke(safeAmount);
            Instance?.UpdateBalanceUI();
            RefreshCurrencyBadgeDirectly();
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

        public static bool IsMapPurchased(int mapIndex)
        {
            if (mapIndex == 0) return true;

            if (GameSession.CurrentUser != null && GameSession.CurrentUser.unlockedMaps != null)
                return GameSession.CurrentUser.unlockedMaps.Contains(mapIndex);

            return PlayerPrefs.GetInt(GetMapPurchasedPrefKey(mapIndex), 0) == 1;
        }

        public static bool TryPurchaseMap(int mapIndex, int price)
        {
            if (Instance != null && Instance.isPurchasing) return false;

            if (IsMapPurchased(mapIndex))
            {
                Debug.LogWarning($"[LobbyShopManager] Map index {mapIndex} already owned!");
                return false;
            }

            int currentCoins = GetCoins();
            if (currentCoins < price)
            {
                Debug.LogWarning($"[LobbyShopManager] Not Enough Coins! Currently have: {currentCoins}, Need: {price}");
                Instance?.ShowFeedback($"Not Enough Coins! Need {price:N0} Coins.", ColorError);
                return false;
            }

            if (ApiManager.Instance != null && !string.IsNullOrEmpty(GameSession.FirebaseIdToken))
            {
                PurchaseMapViaServerAsync(mapIndex);
                return true;
            }

            SetCoins(currentCoins - price);
            PlayerPrefs.SetInt(GetMapPurchasedPrefKey(mapIndex), 1);
            PlayerPrefs.Save();

            NotifyMapPurchaseSuccess(mapIndex);
            Instance?.ShowFeedback("Map Unlocked Successfully", ColorSuccess);
            return true;
        }

        private void EnsureCanvasGroup()
        {
            if (shopCard != null && shopCanvasGroup == null)
            {
                shopCanvasGroup = shopCard.GetComponent<CanvasGroup>() ?? shopCard.gameObject.AddComponent<CanvasGroup>();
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

        private void FinalizeCloseShop()
        {
            if (shopCard != null)
            {
                shopCard.gameObject.SetActive(false);
            }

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

        private void SetAllCardsPurchasing(bool purchasing)
        {
            for (int i = 0; i < shopCards.Count; i++)
            {
                if (shopCards[i] != null) shopCards[i].SetPurchasingState(purchasing);
            }
        }

        private static string GetCoinsPrefKey() => "OUTBREAK_COINS_" + GetCurrentAccountKey();
        private static string GetMapPurchasedPrefKey(int mapIndex) => $"OUTBREAK_MAP_PURCHASED_{mapIndex}_" + GetCurrentAccountKey();
        private static string GetCharacterPurchasedPrefKey(string characterId) => $"OUTBREAK_CHAR_PURCHASED_{characterId.Trim().ToLowerInvariant()}_" + GetCurrentAccountKey();

        public static bool IsCharacterOwned(string characterId)
        {
            if (string.IsNullOrWhiteSpace(characterId)) return false;
            string normalized = characterId.Trim().ToLowerInvariant();
            if (normalized == PlayerProfileManager.DEFAULT_CHARACTER_ID) return true;
            return PlayerPrefs.GetInt(GetCharacterPurchasedPrefKey(normalized), 0) == 1;
        }

        public static void SetCharacterOwnedLocal(string characterId)
        {
            if (string.IsNullOrWhiteSpace(characterId)) return;
            string normalized = characterId.Trim().ToLowerInvariant();
            PlayerPrefs.SetInt(GetCharacterPurchasedPrefKey(normalized), 1);
            PlayerPrefs.Save();
            OnCharacterPurchased?.Invoke(normalized);
        }

        public static void PurchaseCharacter(string characterId, int price, Action<bool, string> onComplete = null)
        {
            if (string.IsNullOrWhiteSpace(characterId))
            {
                onComplete?.Invoke(false, "Invalid character.");
                return;
            }

            string normalized = characterId.Trim().ToLowerInvariant();
            if (IsCharacterOwned(normalized))
            {
                onComplete?.Invoke(true, "Already owned.");
                return;
            }

            int currentCoins = GetCoins();
            if (currentCoins < price)
            {
                onComplete?.Invoke(false, $"NOT ENOUGH COINS (NEED {price:N0})");
                return;
            }

            if (ApiManager.Instance != null && !string.IsNullOrWhiteSpace(GameSession.FirebaseIdToken))
            {
                MonoBehaviour runner = (Instance != null && Instance.gameObject.activeInHierarchy)
                    ? (MonoBehaviour)Instance
                    : ApiManager.Instance;
                runner.StartCoroutine(PurchaseCharacterViaServerCoroutine(normalized, price, onComplete));
                return;
            }

            SetCoins(currentCoins - price);
            SetCharacterOwnedLocal(normalized);
            Instance?.UpdateBalanceUI();
            Instance?.ShowFeedback("Character Unlocked!", ColorSuccess);
            onComplete?.Invoke(true, "Purchase successful.");
        }

        private static IEnumerator PurchaseCharacterViaServerCoroutine(string characterId, int price, Action<bool, string> onComplete)
        {
            if (Instance != null)
            {
                Instance.isPurchasing = true;
                Instance.ShowFeedback("Processing transaction...", ColorPending, 10f);
            }

            string url = $"{ApiManager.Instance.GetBaseUrl()}/api/shop/purchase-character";
            string json = $"{{\"characterId\":\"{characterId}\"}}";
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);

            using var req = new UnityEngine.Networking.UnityWebRequest(url, "POST");
            req.uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Authorization", "Bearer " + GameSession.FirebaseIdToken);
            req.timeout = 10;

            yield return req.SendWebRequest();
            if (Instance != null) Instance.isPurchasing = false;

            if (req.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                var res = JsonUtility.FromJson<PurchaseCharacterServerResponse>(req.downloadHandler.text);
                if (res != null && res.success)
                {
                    SetCoins(res.coins);
                    SetCharacterOwnedLocal(characterId);
                    Instance?.UpdateBalanceUI();
                    Instance?.ShowFeedback("Character Unlocked!", ColorSuccess);
                    onComplete?.Invoke(true, "Purchase successful.");
                    yield break;
                }
            }

            string serverBody = req.downloadHandler != null ? req.downloadHandler.text : string.Empty;
            string err = !string.IsNullOrWhiteSpace(serverBody) ? serverBody : (!string.IsNullOrWhiteSpace(req.error) ? req.error : "Transaction failed.");
            Debug.LogWarning($"[LobbyShopManager] Failed to purchase character '{characterId}' (HTTP {req.responseCode}): {err}");
            Instance?.ShowFeedback("Purchase Failed", ColorError);
            onComplete?.Invoke(false, err);
        }

        [Serializable]
        private class PurchaseCharacterServerResponse
        {
            public bool success;
            public string message;
            public int coins;
            public string[] unlockedCharacters;
        }

        private static async void PurchaseMapViaServerAsync(int mapIndex)
        {
            if (Instance != null)
            {
                Instance.isPurchasing = true;
                Instance.SetAllCardsPurchasing(true);
                Instance.ShowFeedback("Processing transaction...", ColorPending, 10f);
            }

            var res = await ApiManager.Instance.PurchaseMapAsync(mapIndex);

            if (Instance != null)
            {
                Instance.isPurchasing = false;
                Instance.SetAllCardsPurchasing(false);
            }

            if (res != null && res.success)
            {
                PlayerPrefs.SetInt(GetMapPurchasedPrefKey(mapIndex), 1);
                PlayerPrefs.Save();

                SetCoins(res.coins);
                NotifyMapPurchaseSuccess(mapIndex);
                Instance?.ShowFeedback("Map Unlocked Successfully", ColorSuccess);
                Debug.Log($"<color=#00FF88>[LobbyShopManager] Server verified map purchase {mapIndex}! Coins: {res.coins:N0}.</color>");
            }
            else
            {
                string errMsg = string.IsNullOrEmpty(res?.error) ? "Transaction Unsuccessfully" : res.error;
                Debug.LogWarning($"[LobbyShopManager] Failed to buy map {mapIndex} on server: {errMsg}");
                Instance?.ShowFeedback(errMsg, ColorError);
                Instance?.RefreshAllCards();
            }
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
