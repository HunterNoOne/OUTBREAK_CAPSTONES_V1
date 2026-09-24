using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Fusion;

namespace OUTBREAK.Lobby
{
    /// <summary>
    /// Modal Quản Lý Danh Sách Người Chơi Chi Tiết (Full Player Roster Modal).
    /// - Kích thước: 750px x 560px căn giữa màn hình.
    /// - Nền kính mờ bo góc 16px #06131F (Alpha = 0.92), viền Neon Cyan #00F5FF (Alpha = 0.4).
    /// - Dim background mờ phủ toàn màn hình.
    /// - Thanh tìm kiếm Input_SearchPlayer bo tròn tự lọc danh sách theo thời gian thực.
    /// - Lưới hiển thị 2 cột (GridLayoutGroup: Cell Size = 335x62 px, cuộn dọc mượt mà).
    /// - Tích hợp nút Kick người chơi (chỉ hiển thị khi Local Player là Host).
    /// </summary>
    public class LobbyPlayerRosterModal : MonoBehaviour
    {
        [Serializable]
        public struct PlayerRosterItemData
        {
            public PlayerRef playerRef;
            public string playerName;
            public bool isHost;
            public bool isLocal;
            public bool isReady;
            public string statusText;
            public Color statusColor;
            public Sprite avatarSprite;
            public int pingMs;
        }

        [Header("UI References")]
        [SerializeField] private GameObject dimBackground;
        [SerializeField] private RectTransform dialogCard;
        [SerializeField] private CanvasGroup dialogCanvasGroup;
        [SerializeField] private TextMeshProUGUI txtTitle;
        [SerializeField] private TextMeshProUGUI txtSubtitle;
        [SerializeField] private Button btnClose;
        [SerializeField] private TMP_InputField inputSearchPlayer;
        [SerializeField] private ScrollRect scrollRoster;
        [SerializeField] private RectTransform gridContent;
        [SerializeField] private TextMeshProUGUI txtEmptySearchResult;

        public Action<PlayerRef> OnKickRequested;

        private bool isOpen = false;
        public bool IsOpen => isOpen;

        private string currentSearchQuery = "";
        private List<PlayerRosterItemData> currentRosterData = new List<PlayerRosterItemData>();
        private bool isLocalHost = false;
        private Coroutine activeAnimation;

        private static Sprite cachedCardBg;
        private static Sprite cachedItemBg;
        private static Sprite cachedSearchInputBg;
        private static Sprite cachedCircleAvatarBg;
        private static Sprite cachedPillBadgeBg;
        private static Sprite cachedKickBtnBg;
        private static Sprite cachedCloseXSprite;
        private static Sprite cachedExpandIconSprite;
        private static Sprite cachedSearchIconSprite;

        private readonly List<GameObject> activeItemObjects = new List<GameObject>();

        private void Awake()
        {
            EnsureUIStructure();
            CloseImmediate();
        }

        private void OnEnable()
        {
            EnsureUIStructure();
            if (inputSearchPlayer != null)
            {
                inputSearchPlayer.onValueChanged.RemoveListener(OnSearchValueChanged);
                inputSearchPlayer.onValueChanged.AddListener(OnSearchValueChanged);
            }
            if (btnClose != null)
            {
                btnClose.onClick.RemoveListener(Close);
                btnClose.onClick.AddListener(Close);
            }
        }

        private void OnDisable()
        {
            if (inputSearchPlayer != null)
            {
                inputSearchPlayer.onValueChanged.RemoveListener(OnSearchValueChanged);
            }
            if (btnClose != null)
            {
                btnClose.onClick.RemoveListener(Close);
            }
        }

        public static Sprite CreateRoundedSprite(int size, int radius, Color fillColor, Color borderColor, float borderThickness = 1.5f)
        {
            if (radius > 12)
                return Resources.Load<Sprite>("UI/spr_panel_glass_neon") ?? Resources.Load<Sprite>("UI/spr_panel_slot_slate");
            return Resources.Load<Sprite>("UI/spr_panel_slot_slate");
        }

        public static Sprite GetOrCreateCircleSprite(int size = 48)
        {
            return Resources.Load<Sprite>("UI/spr_avatar_0") ?? Resources.Load<Sprite>("UI/spr_panel_slot_cyan");
        }

        public static Sprite GetOrCreateCloseXSprite(int size = 32, Color? iconColor = null)
        {
            return Resources.Load<Sprite>("UI/spr_icon_copy");
        }

        public static Sprite GetOrCreateExpandIconSprite(int size = 32, Color? iconColor = null)
        {
            return Resources.Load<Sprite>("UI/spr_icon_copy");
        }

        public static Sprite GetOrCreateSearchIconSprite(int size = 32, Color? iconColor = null)
        {
            return Resources.Load<Sprite>("UI/spr_icon_user");
        }

        /// <summary>
        /// Khong render bang code: Tu dong tim va ket noi cac component co san tren Hierarchy.
        /// </summary>
        public void EnsureUIStructure()
        {
            if (dialogCard == null)
            {
                Transform cardT = transform.Find("Dialog_Card");
                if (cardT != null) dialogCard = cardT.GetComponent<RectTransform>();
            }

            if (dimBackground == null)
            {
                Transform dimT = transform.Find("Dim_Background");
                if (dimT != null) dimBackground = dimT.gameObject;
            }

            if (dialogCard != null)
            {
                dialogCanvasGroup = dialogCard.GetComponent<CanvasGroup>();

                Image cardImg = dialogCard.GetComponent<Image>();
                if (cardImg != null && cardImg.sprite == null)
                {
                    Sprite glass = Resources.Load<Sprite>("UI/spr_panel_glass_neon");
                    if (glass != null)
                    {
                        cardImg.sprite = glass;
                        cardImg.type = Image.Type.Sliced;
                    }
                }

                if (txtTitle == null)
                {
                    Transform t = dialogCard.Find("Txt_Title");
                    if (t != null) txtTitle = t.GetComponent<TextMeshProUGUI>();
                }

                if (txtSubtitle == null)
                {
                    Transform t = dialogCard.Find("Txt_Subtitle");
                    if (t != null) txtSubtitle = t.GetComponent<TextMeshProUGUI>();
                }

                if (btnClose == null)
                {
                    Transform t = dialogCard.Find("Btn_Close");
                    if (t != null) btnClose = t.GetComponent<Button>();
                }

                if (inputSearchPlayer == null)
                {
                    Transform t = dialogCard.Find("Input_SearchPlayer");
                    if (t != null) inputSearchPlayer = t.GetComponent<TMP_InputField>();
                }

                if (scrollRoster == null)
                {
                    Transform t = dialogCard.Find("Scroll_Roster");
                    if (t != null)
                    {
                        scrollRoster = t.GetComponent<ScrollRect>();
                        if (gridContent == null && scrollRoster != null && scrollRoster.content != null)
                            gridContent = scrollRoster.content;
                    }
                }

                if (txtEmptySearchResult == null)
                {
                    Transform t = dialogCard.Find("Txt_EmptySearchResult");
                    if (t != null) txtEmptySearchResult = t.GetComponent<TextMeshProUGUI>();
                }
            }
        }

        public void Open()
        {
            EnsureUIStructure();
            gameObject.SetActive(true);
            isOpen = true;

            if (inputSearchPlayer != null)
            {
                inputSearchPlayer.text = "";
            }
            currentSearchQuery = "";

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (activeAnimation != null) StopCoroutine(activeAnimation);
            activeAnimation = StartCoroutine(AnimateModal(true));

            RenderFilteredGrid();
        }

        public void Close()
        {
            if (!isOpen) return;
            isOpen = false;

            if (activeAnimation != null) StopCoroutine(activeAnimation);
            activeAnimation = StartCoroutine(AnimateModal(false));
        }

        private void CloseImmediate()
        {
            isOpen = false;
            if (dialogCanvasGroup != null)
            {
                dialogCanvasGroup.alpha = 0f;
                dialogCanvasGroup.interactable = false;
                dialogCanvasGroup.blocksRaycasts = false;
            }
            gameObject.SetActive(false);
        }

        private IEnumerator AnimateModal(bool show)
        {
            float duration = 0.22f;
            float elapsed = 0f;

            float startAlpha = dialogCanvasGroup != null ? dialogCanvasGroup.alpha : 1f;
            float targetAlpha = show ? 1f : 0f;

            Vector3 startScale = dialogCard != null ? dialogCard.localScale : Vector3.one;
            Vector3 targetScale = show ? Vector3.one : new Vector3(0.92f, 0.92f, 1f);

            if (dialogCanvasGroup != null)
            {
                dialogCanvasGroup.blocksRaycasts = show;
                dialogCanvasGroup.interactable = show;
            }

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3f); // EaseOutCubic

                if (dialogCanvasGroup != null)
                    dialogCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, ease);
                if (dialogCard != null)
                    dialogCard.localScale = Vector3.Lerp(startScale, targetScale, ease);
                yield return null;
            }

            if (dialogCanvasGroup != null)
                dialogCanvasGroup.alpha = targetAlpha;
            if (dialogCard != null)
                dialogCard.localScale = targetScale;

            if (!show)
            {
                gameObject.SetActive(false);
            }
        }

        public void RefreshRoster(List<PlayerRosterItemData> roster, bool isHost, Action<PlayerRef> onKick)
        {
            currentRosterData = roster ?? new List<PlayerRosterItemData>();
            isLocalHost = isHost;
            if (onKick != null) OnKickRequested = onKick;

            if (txtSubtitle != null)
            {
                txtSubtitle.text = $"Tổng cộng: {currentRosterData.Count} người chơi trong phòng (Tối thiểu 4 người để bắt đầu)";
            }

            if (isOpen)
            {
                RenderFilteredGrid();
            }
        }

        private void OnSearchValueChanged(string query)
        {
            currentSearchQuery = query != null ? query.Trim().ToLower() : "";
            RenderFilteredGrid();
        }

        private void RenderFilteredGrid()
        {
            if (gridContent == null) return;

            TMP_FontAsset font = txtTitle != null ? txtTitle.font : null;

            List<PlayerRosterItemData> filteredList = new List<PlayerRosterItemData>();
            foreach (var item in currentRosterData)
            {
                if (string.IsNullOrEmpty(currentSearchQuery) || (item.playerName != null && item.playerName.ToLower().Contains(currentSearchQuery)))
                {
                    filteredList.Add(item);
                }
            }

            if (txtEmptySearchResult != null)
            {
                txtEmptySearchResult.gameObject.SetActive(filteredList.Count == 0 && !string.IsNullOrEmpty(currentSearchQuery));
            }

            // Đồng bộ số lượng item UI trong Grid
            while (activeItemObjects.Count < filteredList.Count)
            {
                GameObject itemObj = CreateGridItemCard(gridContent, font);
                activeItemObjects.Add(itemObj);
            }

            for (int i = 0; i < activeItemObjects.Count; i++)
            {
                if (i < filteredList.Count)
                {
                    activeItemObjects[i].SetActive(true);
                    BindItemCard(activeItemObjects[i], filteredList[i], font);
                }
                else
                {
                    activeItemObjects[i].SetActive(false);
                }
            }
        }

        private GameObject CreateGridItemCard(Transform parent, TMP_FontAsset font)
        {
            GameObject obj = new GameObject("Card_PlayerItem", typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);

            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(335f, 62f);

            Image bg = obj.GetComponent<Image>();
            if (cachedItemBg == null)
            {
                cachedItemBg = CreateRoundedSprite(48, 10,
                    new Color(0.043f, 0.118f, 0.176f, 0.9f),
                    new Color(0f, 0.96f, 1f, 0.28f),
                    1f);
            }
            bg.sprite = cachedItemBg;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;

            // 1. Avatar Tròn
            GameObject avObj = new GameObject("Avatar", typeof(RectTransform), typeof(Image));
            avObj.transform.SetParent(obj.transform, false);
            RectTransform avRT = avObj.GetComponent<RectTransform>();
            avRT.anchorMin = new Vector2(0f, 0.5f);
            avRT.anchorMax = new Vector2(0f, 0.5f);
            avRT.pivot = new Vector2(0f, 0.5f);
            avRT.anchoredPosition = new Vector2(10f, 0f);
            avRT.sizeDelta = new Vector2(44f, 44f);
            Image avImg = avObj.GetComponent<Image>();
            avImg.sprite = GetOrCreateCircleSprite(48);
            avImg.color = Color.white;

            // 2. Name
            GameObject nameObj = new GameObject("Txt_Name", typeof(RectTransform), typeof(TextMeshProUGUI));
            nameObj.transform.SetParent(obj.transform, false);
            TextMeshProUGUI nameTxt = nameObj.GetComponent<TextMeshProUGUI>();
            if (font != null) nameTxt.font = font;
            nameTxt.fontSize = 14f;
            nameTxt.fontStyle = FontStyles.Bold;
            nameTxt.color = Color.white;
            nameTxt.alignment = TextAlignmentOptions.Left;
            nameTxt.textWrappingMode = TextWrappingModes.NoWrap;
            nameTxt.overflowMode = TextOverflowModes.Ellipsis;
            nameTxt.raycastTarget = false;
            RectTransform nRT = nameTxt.rectTransform;
            nRT.anchorMin = new Vector2(0f, 1f);
            nRT.anchorMax = new Vector2(1f, 1f);
            nRT.pivot = new Vector2(0f, 1f);
            nRT.anchoredPosition = new Vector2(62f, -12f);
            nRT.sizeDelta = new Vector2(-150f, 20f);

            // 3. Status Badge / Text
            GameObject statusObj = new GameObject("Txt_Status", typeof(RectTransform), typeof(TextMeshProUGUI));
            statusObj.transform.SetParent(obj.transform, false);
            TextMeshProUGUI stTxt = statusObj.GetComponent<TextMeshProUGUI>();
            if (font != null) stTxt.font = font;
            stTxt.fontSize = 11f;
            stTxt.fontStyle = FontStyles.Bold;
            stTxt.alignment = TextAlignmentOptions.Left;
            stTxt.raycastTarget = false;
            RectTransform stRT = stTxt.rectTransform;
            stRT.anchorMin = new Vector2(0f, 0f);
            stRT.anchorMax = new Vector2(1f, 0f);
            stRT.pivot = new Vector2(0f, 0f);
            stRT.anchoredPosition = new Vector2(62f, 12f);
            stRT.sizeDelta = new Vector2(-150f, 18f);

            // 4. Host Badge (Viên thuốc)
            GameObject hostBadge = new GameObject("Badge_Host", typeof(RectTransform), typeof(Image));
            hostBadge.transform.SetParent(obj.transform, false);
            RectTransform hbRT = hostBadge.GetComponent<RectTransform>();
            hbRT.anchorMin = new Vector2(1f, 1f);
            hbRT.anchorMax = new Vector2(1f, 1f);
            hbRT.pivot = new Vector2(1f, 1f);
            hbRT.anchoredPosition = new Vector2(-10f, -10f);
            hbRT.sizeDelta = new Vector2(76f, 18f);

            Image hbImg = hostBadge.GetComponent<Image>();
            if (cachedPillBadgeBg == null)
            {
                cachedPillBadgeBg = CreateRoundedSprite(32, 8,
                    new Color(0.9f, 0.55f, 0.05f, 0.85f),
                    new Color(1f, 0.85f, 0.3f, 1f),
                    1f);
            }
            hbImg.sprite = cachedPillBadgeBg;
            hbImg.type = Image.Type.Sliced;

            GameObject hbTxtGO = new GameObject("Txt_Host", typeof(RectTransform), typeof(TextMeshProUGUI));
            hbTxtGO.transform.SetParent(hostBadge.transform, false);
            TextMeshProUGUI hbTxt = hbTxtGO.GetComponent<TextMeshProUGUI>();
            if (font != null) hbTxt.font = font;
            hbTxt.text = "CHỦ PHÒNG";
            hbTxt.fontSize = 9f;
            hbTxt.fontStyle = FontStyles.Bold;
            hbTxt.color = Color.white;
            hbTxt.alignment = TextAlignmentOptions.Center;
            hbTxt.raycastTarget = false;
            RectTransform hbtRT = hbTxt.rectTransform;
            hbtRT.anchorMin = Vector2.zero; hbtRT.anchorMax = Vector2.one;
            hbtRT.offsetMin = Vector2.zero; hbtRT.offsetMax = Vector2.zero;

            // 5. Nút Kick
            GameObject kickBtnObj = new GameObject("Btn_Kick", typeof(RectTransform), typeof(Image), typeof(Button));
            kickBtnObj.transform.SetParent(obj.transform, false);
            RectTransform kRT = kickBtnObj.GetComponent<RectTransform>();
            kRT.anchorMin = new Vector2(1f, 0f);
            kRT.anchorMax = new Vector2(1f, 0f);
            kRT.pivot = new Vector2(1f, 0f);
            kRT.anchoredPosition = new Vector2(-10f, 10f);
            kRT.sizeDelta = new Vector2(56f, 22f);

            Image kImg = kickBtnObj.GetComponent<Image>();
            kImg.sprite = CreateRoundedSprite(32, 6,
                new Color(0.35f, 0.08f, 0.1f, 0.85f),
                new Color(1f, 0.25f, 0.3f, 0.85f),
                1f);
            kImg.type = Image.Type.Sliced;

            GameObject kTxtGO = new GameObject("Txt_Kick", typeof(RectTransform), typeof(TextMeshProUGUI));
            kTxtGO.transform.SetParent(kickBtnObj.transform, false);
            TextMeshProUGUI kTxt = kTxtGO.GetComponent<TextMeshProUGUI>();
            if (font != null) kTxt.font = font;
            kTxt.text = "KICK";
            kTxt.fontSize = 10f;
            kTxt.fontStyle = FontStyles.Bold;
            kTxt.color = new Color(1f, 0.3f, 0.35f, 1f);
            kTxt.alignment = TextAlignmentOptions.Center;
            kTxt.raycastTarget = false;
            RectTransform ktRT = kTxt.rectTransform;
            ktRT.anchorMin = Vector2.zero; ktRT.anchorMax = Vector2.one;
            ktRT.offsetMin = Vector2.zero; ktRT.offsetMax = Vector2.zero;

            return obj;
        }

        private void BindItemCard(GameObject cardObj, PlayerRosterItemData data, TMP_FontAsset font)
        {
            Transform avT = cardObj.transform.Find("Avatar");
            if (avT != null)
            {
                Image avImg = avT.GetComponent<Image>();
                if (avImg != null)
                {
                    if (data.avatarSprite != null) avImg.sprite = data.avatarSprite;
                    else avImg.sprite = GetOrCreateCircleSprite(48);
                }
            }

            Transform nameT = cardObj.transform.Find("Txt_Name");
            if (nameT != null)
            {
                TextMeshProUGUI nameTxt = nameT.GetComponent<TextMeshProUGUI>();
                if (nameTxt != null)
                {
                    nameTxt.text = data.playerName;
                    if (data.isLocal) nameTxt.color = new Color(0f, 0.96f, 1f, 1f);
                    else nameTxt.color = Color.white;
                }
            }

            Transform statusT = cardObj.transform.Find("Txt_Status");
            if (statusT != null)
            {
                TextMeshProUGUI stTxt = statusT.GetComponent<TextMeshProUGUI>();
                if (stTxt != null)
                {
                    stTxt.text = data.statusText;
                    stTxt.color = data.statusColor;
                }
            }

            Transform badgeHost = cardObj.transform.Find("Badge_Host");
            if (badgeHost != null)
            {
                badgeHost.gameObject.SetActive(data.isHost);
            }

            Transform kickBtnT = cardObj.transform.Find("Btn_Kick");
            if (kickBtnT != null)
            {
                // Chỉ Host mới có quyền Kick và không tự Kick chính mình
                bool canKick = isLocalHost && !data.isHost && !data.isLocal;
                kickBtnT.gameObject.SetActive(canKick);

                if (canKick)
                {
                    Button kBtn = kickBtnT.GetComponent<Button>();
                    kBtn.onClick.RemoveAllListeners();
                    PlayerRef targetRef = data.playerRef;
                    kBtn.onClick.AddListener(() =>
                    {
                        OnKickRequested?.Invoke(targetRef);
                    });
                }
            }
        }
    }
}
