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

        [Header("External TopBar References")]
        [SerializeField] private Button btnShop;
        [SerializeField] private TextMeshProUGUI txtCurrencyBadge;

        private Coroutine activeAnimation;
        private bool isExplicitlyOpened = false;

        public bool IsShopOpen => gameObject.activeSelf && (shopCard != null && shopCard.gameObject.activeSelf);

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
            if (map2Card != null) map2Card.RefreshCardState();
        }

        private void OnDisable()
        {
            UnbindListeners();
        }

        private void Reset() => AutoBind();

        [ContextMenu("⚡ Auto Bind Components")]
        public void AutoBind()
        {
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

            if (btnShop != null)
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

            if (map2Card != null) map2Card.RefreshCardState();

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

            if (shopCard != null)
            {
                if (activeAnimation != null) StopCoroutine(activeAnimation);
                activeAnimation = StartCoroutine(AnimateOpen());
            }

            Debug.Log("<color=#00FFA3>[LobbyShopManager] Đã mở Cửa Hàng (Shop Modal)!</color>");
        }

        public void CloseShop()
        {
            if (activeAnimation != null)
            {
                StopCoroutine(activeAnimation);
                activeAnimation = null;
            }

            UnbindListeners();

            if (shopCard != null)
            {
                shopCard.localScale = Vector3.one;
                shopCard.gameObject.SetActive(false);
            }

            if (dimBackground != null) dimBackground.SetActive(false);

            gameObject.SetActive(false);
            isExplicitlyOpened = false;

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
            // 1. Nếu đã đăng nhập tài khoản Backend/Firebase, ELO của tài khoản chính là số tiền
            if (GameSession.CurrentUser != null && GameSession.CurrentUser.eloRating >= 0)
            {
                int eloAmount = Mathf.RoundToInt((float)GameSession.CurrentUser.eloRating);
                string key = "OUTBREAK_COINS_" + GetCurrentAccountKey();
                PlayerPrefs.SetInt(key, eloAmount);
                PlayerPrefs.Save();
                return eloAmount;
            }

            // 2. Dự phòng đọc từ PlayerPrefs theo khóa tài khoản an toàn
            string accKey = "OUTBREAK_COINS_" + GetCurrentAccountKey();
            if (PlayerPrefs.HasKey(accKey))
            {
                return PlayerPrefs.GetInt(accKey);
            }

            // 3. Fallback mặc định 1000 Elo
            int defaultCoins = DEFAULT_STARTING_COINS;
            PlayerPrefs.SetInt(accKey, defaultCoins);
            PlayerPrefs.Save();
            return defaultCoins;
        }

        public static void SetCoins(int amount)
        {
            int safeAmount = Mathf.Max(0, amount);

            // 1. Đồng bộ trực tiếp vào GameSession.CurrentUser.eloRating nếu có
            if (GameSession.CurrentUser != null)
            {
                GameSession.CurrentUser.eloRating = safeAmount;
            }

            // 2. Lưu bền vững vào PlayerPrefs
            string key = "OUTBREAK_COINS_" + GetCurrentAccountKey();
            PlayerPrefs.SetInt(key, safeAmount);
            PlayerPrefs.Save();

            // 3. Kích hoạt sự kiện toàn cục
            OnCoinsChanged?.Invoke(safeAmount);

            // 4. Cập nhật UI ngay lập tức
            if (Instance != null)
            {
                Instance.UpdateBalanceUI();
            }
            RefreshCurrencyBadgeDirectly();

            // 5. Đồng bộ Firebase Firestore
            SyncCoinsToFirestoreAsync(safeAmount);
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

            string key = $"OUTBREAK_MAP_PURCHASED_{mapIndex}_" + GetCurrentAccountKey();
            return PlayerPrefs.GetInt(key, 0) == 1;
        }

        public static bool TryPurchaseMap(int mapIndex, int price)
        {
            if (IsMapPurchased(mapIndex))
            {
                Debug.LogWarning($"[LobbyShopManager] Map index {mapIndex} đã được sở hữu từ trước!");
                return false;
            }

            int currentCoins = GetCoins();
            if (currentCoins < price)
            {
                Debug.LogWarning($"[LobbyShopManager] Không đủ xu (ELO)! Hiện có: {currentCoins}, Cần: {price}");
                return false;
            }

            // 1. Trừ tiền (ELO)
            int remainingCoins = currentCoins - price;
            SetCoins(remainingCoins);

            // 2. Lưu trạng thái sở hữu Map bền vững theo tài khoản
            string key = $"OUTBREAK_MAP_PURCHASED_{mapIndex}_" + GetCurrentAccountKey();
            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();

            Debug.Log($"<color=#00FF88>[LobbyShopManager] Mua thành công Map {mapIndex}! Số dư ELO còn lại: {remainingCoins:N0}.</color>");

            // 3. Đồng bộ Firebase Firestore nếu online
            SyncMapPurchaseToFirestoreAsync(mapIndex);

            // 4. Kích hoạt sự kiện nội bộ
            OnMapPurchased?.Invoke(mapIndex);
            OnMapPurchasedEvent?.Invoke(mapIndex);

            // 5. Đồng bộ qua mạng Fusion để Host và các Client khác nhận biết ngay tức thì
            LobbyPlayer3D.SyncLocalMap2OwnershipToNetwork();

            // 6. Cập nhật lại giao diện nút Bắt Đầu Trận và Map Selection
            var matchStart = UnityEngine.Object.FindFirstObjectByType<LobbyMatchStartModule>();
            if (matchStart != null) matchStart.RefreshMatchButtonState();

            var mapModule = UnityEngine.Object.FindFirstObjectByType<LobbyMapModule>();
            if (mapModule != null) mapModule.UpdateVisuals();

            if (Instance != null && Instance.map2Card != null)
            {
                Instance.map2Card.RefreshCardState();
            }

            return true;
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
        // ASYNC FIRESTORE CLOUD PERSISTENCE (FALLBACK SAFE)
        // ══════════════════════════════════════════════════════════════════════

        private static async void SyncCoinsToFirestoreAsync(int coins)
        {
            try
            {
                string uid = GameSession.CurrentUser?.uid;
                if (string.IsNullOrEmpty(uid) && FirebaseAuthManager.Instance != null && FirebaseAuthManager.Instance.CurrentUser != null)
                {
                    uid = FirebaseAuthManager.Instance.CurrentUser.UserId;
                }

                if (!string.IsNullOrEmpty(uid))
                {
                    var db = Firebase.Firestore.FirebaseFirestore.DefaultInstance;
                    if (db != null)
                    {
                        var userDoc = db.Collection("users").Document(uid);
                        var data = new System.Collections.Generic.Dictionary<string, object>
                        {
                            { "coins", coins },
                            { "eloRating", (double)coins },
                            { "lastUpdated", Firebase.Firestore.FieldValue.ServerTimestamp }
                        };
                        await userDoc.SetAsync(data, Firebase.Firestore.SetOptions.MergeAll);
                        Debug.Log($"<color=#00FFA3>[LobbyShopManager] Đã đồng bộ số dư ELO {coins} lên Firestore cho UID: {uid}</color>");
                    }
                }
            }
            catch (Exception ex)
            {
                // Fallback im lặng khi không có internet/chưa login Firebase, PlayerPrefs đã bảo đảm lưu an toàn
                Debug.Log($"[LobbyShopManager] Firestore coin sync offline note: {ex.Message}");
            }
        }

        private static async void SyncMapPurchaseToFirestoreAsync(int mapIndex)
        {
            try
            {
                string uid = GameSession.CurrentUser?.uid;
                if (string.IsNullOrEmpty(uid) && FirebaseAuthManager.Instance != null && FirebaseAuthManager.Instance.CurrentUser != null)
                {
                    uid = FirebaseAuthManager.Instance.CurrentUser.UserId;
                }

                if (!string.IsNullOrEmpty(uid))
                {
                    var db = Firebase.Firestore.FirebaseFirestore.DefaultInstance;
                    if (db != null)
                    {
                        var userDoc = db.Collection("users").Document(uid);
                        var data = new System.Collections.Generic.Dictionary<string, object>
                        {
                            { $"unlocked_map_{mapIndex}", true },
                            { "lastUpdated", Firebase.Firestore.FieldValue.ServerTimestamp }
                        };
                        await userDoc.SetAsync(data, Firebase.Firestore.SetOptions.MergeAll);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"[LobbyShopManager] Firestore map sync offline note: {ex.Message}");
            }
        }
    }
}
