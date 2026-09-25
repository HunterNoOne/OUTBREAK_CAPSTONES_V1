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
        /// Tự động tìm hoặc kiến tạo cấu trúc UI hoàn chỉnh trên Canvas Hierarchy:
        /// Dim_Background, Dialog_Card (750x560px), Header_Group, Thanh tìm kiếm, và Lưới danh sách 2 cột.
        /// </summary>
        public void EnsureUIStructure()
        {
            RectTransform rootRect = GetComponent<RectTransform>();
            if (rootRect == null) rootRect = gameObject.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            TMP_FontAsset font = GetComponentInParent<Canvas>()?.GetComponentInChildren<TextMeshProUGUI>(true)?.font;

            // 1. Dim Background phủ mờ toàn màn hình
            if (dimBackground == null)
            {
                Transform dimT = transform.Find("Dim_Background");
                if (dimT != null)
                {
                    dimBackground = dimT.gameObject;
                }
                else
                {
                    dimBackground = new GameObject("Dim_Background", typeof(RectTransform), typeof(Image), typeof(Button));
                    dimBackground.transform.SetParent(transform, false);
                }
            }

            RectTransform dimRT = dimBackground.GetComponent<RectTransform>();
            dimRT.anchorMin = Vector2.zero;
            dimRT.anchorMax = Vector2.one;
            dimRT.offsetMin = Vector2.zero;
            dimRT.offsetMax = Vector2.zero;

            Image dimImg = dimBackground.GetComponent<Image>();
            dimImg.color = new Color(0f, 0.03f, 0.06f, 0.82f);
            dimImg.raycastTarget = true;

            Button dimBtn = dimBackground.GetComponent<Button>();
            if (dimBtn != null)
            {
                dimBtn.onClick.RemoveListener(Close);
                dimBtn.onClick.AddListener(Close);
            }

            // 2. Dialog Card: 750px x 560px căn giữa màn hình
            if (dialogCard == null)
            {
                Transform cardT = transform.Find("Dialog_Card");
                if (cardT != null)
                {
                    dialogCard = cardT.GetComponent<RectTransform>();
                }
                else
                {
                    GameObject cardGO = new GameObject("Dialog_Card", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                    cardGO.transform.SetParent(transform, false);
                    dialogCard = cardGO.GetComponent<RectTransform>();
                }
            }

            dialogCard.anchorMin = new Vector2(0.5f, 0.5f);
            dialogCard.anchorMax = new Vector2(0.5f, 0.5f);
            dialogCard.pivot = new Vector2(0.5f, 0.5f);
            dialogCard.anchoredPosition = Vector2.zero;
            dialogCard.sizeDelta = new Vector2(750f, 560f);

            Image cardImg = dialogCard.GetComponent<Image>();
            Sprite glass = Resources.Load<Sprite>("UI/spr_panel_glass_neon");
            if (glass != null)
            {
                cardImg.sprite = glass;
                cardImg.type = Image.Type.Sliced;
            }
            cardImg.color = new Color(0.02f, 0.08f, 0.14f, 0.95f);
            cardImg.raycastTarget = true;

            dialogCanvasGroup = dialogCard.GetComponent<CanvasGroup>();
            if (dialogCanvasGroup == null) dialogCanvasGroup = dialogCard.gameObject.AddComponent<CanvasGroup>();

            // 3. Header Cụm Tiêu Đề
            Transform headerT = dialogCard.Find("Header_Group");
            if (headerT == null)
            {
                GameObject hGO = new GameObject("Header_Group", typeof(RectTransform));
                hGO.transform.SetParent(dialogCard, false);
                headerT = hGO.transform;
            }
            RectTransform hRT = headerT.GetComponent<RectTransform>();
            hRT.anchorMin = new Vector2(0f, 1f);
            hRT.anchorMax = new Vector2(1f, 1f);
            hRT.pivot = new Vector2(0.5f, 1f);
            hRT.anchoredPosition = new Vector2(0f, -16f);
            hRT.sizeDelta = new Vector2(-48f, 50f);

            // Title
            Transform tT = headerT.Find("Txt_Title");
            if (tT == null)
            {
                GameObject tGO = new GameObject("Txt_Title", typeof(RectTransform), typeof(TextMeshProUGUI));
                tGO.transform.SetParent(headerT, false);
                tT = tGO.transform;
            }
            txtTitle = tT.GetComponent<TextMeshProUGUI>();
            if (font != null) txtTitle.font = font;
            txtTitle.text = "QUẢN LÝ THÀNH VIÊN PHÒNG";
            txtTitle.fontSize = 20f;
            txtTitle.fontStyle = FontStyles.Bold;
            txtTitle.color = Color.white;
            txtTitle.alignment = TextAlignmentOptions.TopLeft;
            txtTitle.raycastTarget = false;
            RectTransform tRT = txtTitle.rectTransform;
            tRT.anchorMin = new Vector2(0f, 1f);
            tRT.anchorMax = new Vector2(1f, 1f);
            tRT.pivot = new Vector2(0f, 1f);
            tRT.anchoredPosition = new Vector2(0f, 0f);
            tRT.sizeDelta = new Vector2(-60f, 26f);

            // Subtitle
            Transform stT = headerT.Find("Txt_Subtitle");
            if (stT == null)
            {
                GameObject stGO = new GameObject("Txt_Subtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
                stGO.transform.SetParent(headerT, false);
                stT = stGO.transform;
            }
            txtSubtitle = stT.GetComponent<TextMeshProUGUI>();
            if (font != null) txtSubtitle.font = font;
            txtSubtitle.text = "Danh sách chi tiết tất cả người chơi trong phòng (Tối thiểu 4 người để bắt đầu)";
            txtSubtitle.fontSize = 12f;
            txtSubtitle.color = new Color(0.5f, 0.94f, 1f, 0.85f);
            txtSubtitle.alignment = TextAlignmentOptions.TopLeft;
            txtSubtitle.raycastTarget = false;
            RectTransform stRT = txtSubtitle.rectTransform;
            stRT.anchorMin = new Vector2(0f, 0f);
            stRT.anchorMax = new Vector2(1f, 0f);
            stRT.pivot = new Vector2(0f, 0f);
            stRT.anchoredPosition = new Vector2(0f, 0f);
            stRT.sizeDelta = new Vector2(-60f, 20f);

            // Nút Close X góc trên phải
            Transform closeT = headerT.Find("Btn_CloseRoster");
            if (closeT == null)
            {
                GameObject cGO = new GameObject("Btn_CloseRoster", typeof(RectTransform), typeof(Image), typeof(Button));
                cGO.transform.SetParent(headerT, false);
                closeT = cGO.transform;
            }
            btnClose = closeT.GetComponent<Button>();
            RectTransform closeRT = closeT.GetComponent<RectTransform>();
            closeRT.anchorMin = new Vector2(1f, 1f);
            closeRT.anchorMax = new Vector2(1f, 1f);
            closeRT.pivot = new Vector2(1f, 1f);
            closeRT.anchoredPosition = new Vector2(0f, 4f);
            closeRT.sizeDelta = new Vector2(36f, 36f);

            Image closeImg = closeT.GetComponent<Image>();
            Sprite closeSprite = Resources.Load<Sprite>("UI/spr_icon_copy");
            if (closeSprite != null) closeImg.sprite = closeSprite;
            closeImg.color = new Color(0f, 0.96f, 1f, 0.9f);
            closeImg.raycastTarget = true;

            // 4. Thanh Công Cụ / Ô Tìm Kiếm (Input_SearchPlayer)
            Transform searchT = dialogCard.Find("Input_SearchPlayer");
            if (searchT == null)
            {
                GameObject sGO = new GameObject("Input_SearchPlayer", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
                sGO.transform.SetParent(dialogCard, false);
                searchT = sGO.transform;

                GameObject taGO = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
                taGO.transform.SetParent(searchT, false);

                GameObject phGO = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI));
                phGO.transform.SetParent(taGO.transform, false);

                GameObject tInputGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                tInputGO.transform.SetParent(taGO.transform, false);
            }

            RectTransform sRT = searchT.GetComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0f, 1f);
            sRT.anchorMax = new Vector2(1f, 1f);
            sRT.pivot = new Vector2(0.5f, 1f);
            sRT.anchoredPosition = new Vector2(0f, -76f);
            sRT.sizeDelta = new Vector2(-48f, 40f);

            Image sImg = searchT.GetComponent<Image>();
            Sprite slate = Resources.Load<Sprite>("UI/spr_panel_slot_slate");
            if (slate != null) { sImg.sprite = slate; sImg.type = Image.Type.Sliced; }
            sImg.color = new Color(0.04f, 0.11f, 0.18f, 0.95f);

            Transform taT = searchT.Find("TextArea");
            RectTransform taRT = taT.GetComponent<RectTransform>();
            taRT.anchorMin = Vector2.zero;
            taRT.anchorMax = Vector2.one;
            taRT.offsetMin = new Vector2(16f, 4f);
            taRT.offsetMax = new Vector2(-16f, -4f);

            TextMeshProUGUI phTxt = taT.Find("Placeholder")?.GetComponent<TextMeshProUGUI>();
            if (phTxt != null)
            {
                if (font != null) phTxt.font = font;
                phTxt.text = "Tìm kiếm theo tên người chơi...";
                phTxt.fontSize = 13f;
                phTxt.fontStyle = FontStyles.Italic;
                phTxt.color = new Color(0.4f, 0.6f, 0.75f, 0.7f);
                phTxt.alignment = TextAlignmentOptions.Left;
                phTxt.rectTransform.anchorMin = Vector2.zero;
                phTxt.rectTransform.anchorMax = Vector2.one;
                phTxt.rectTransform.offsetMin = Vector2.zero;
                phTxt.rectTransform.offsetMax = Vector2.zero;
            }

            TextMeshProUGUI tInputTxt = taT.Find("Text")?.GetComponent<TextMeshProUGUI>();
            if (tInputTxt != null)
            {
                if (font != null) tInputTxt.font = font;
                tInputTxt.fontSize = 13.5f;
                tInputTxt.fontStyle = FontStyles.Bold;
                tInputTxt.color = Color.white;
                tInputTxt.alignment = TextAlignmentOptions.Left;
                tInputTxt.rectTransform.anchorMin = Vector2.zero;
                tInputTxt.rectTransform.anchorMax = Vector2.one;
                tInputTxt.rectTransform.offsetMin = Vector2.zero;
                tInputTxt.rectTransform.offsetMax = Vector2.zero;
            }

            inputSearchPlayer = searchT.GetComponent<TMP_InputField>();
            inputSearchPlayer.textViewport = taRT;
            inputSearchPlayer.textComponent = tInputTxt;
            inputSearchPlayer.placeholder = phTxt;

            // 5. Scroll_Roster & GridLayoutGroup 2 cột
            Transform scrollT = dialogCard.Find("Scroll_Roster");
            if (scrollT == null)
            {
                GameObject scGO = new GameObject("Scroll_Roster", typeof(RectTransform), typeof(ScrollRect));
                scGO.transform.SetParent(dialogCard, false);
                scrollT = scGO.transform;

                GameObject vpGO = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
                vpGO.transform.SetParent(scrollT, false);

                GameObject contentGO = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
                contentGO.transform.SetParent(vpGO.transform, false);
            }

            scrollRoster = scrollT.GetComponent<ScrollRect>();
            RectTransform scrollRT = scrollT.GetComponent<RectTransform>();
            scrollRT.anchorMin = Vector2.zero;
            scrollRT.anchorMax = Vector2.one;
            scrollRT.offsetMin = new Vector2(24f, 20f);
            scrollRT.offsetMax = new Vector2(-24f, -128f);

            Transform vpT = scrollT.Find("Viewport");
            RectTransform vpRT = vpT.GetComponent<RectTransform>();
            vpRT.anchorMin = Vector2.zero;
            vpRT.anchorMax = Vector2.one;
            vpRT.offsetMin = Vector2.zero;
            vpRT.offsetMax = Vector2.zero;

            Transform contentT = vpT.Find("Content");
            gridContent = contentT.GetComponent<RectTransform>();
            gridContent.anchorMin = new Vector2(0f, 1f);
            gridContent.anchorMax = new Vector2(1f, 1f);
            gridContent.pivot = new Vector2(0.5f, 1f);
            gridContent.anchoredPosition = Vector2.zero;

            GridLayoutGroup glg = contentT.GetComponent<GridLayoutGroup>();
            if (glg == null) glg = contentT.gameObject.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(340f, 62f);
            glg.spacing = new Vector2(16f, 12f);
            glg.startCorner = GridLayoutGroup.Corner.UpperLeft;
            glg.startAxis = GridLayoutGroup.Axis.Horizontal;
            glg.childAlignment = TextAnchor.UpperCenter;
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 2;

            ContentSizeFitter csf = contentT.GetComponent<ContentSizeFitter>();
            if (csf == null) csf = contentT.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            scrollRoster.viewport = vpRT;
            scrollRoster.content = gridContent;
            scrollRoster.horizontal = false;
            scrollRoster.vertical = true;
            scrollRoster.movementType = ScrollRect.MovementType.Clamped;

            // 6. Text khi không tìm thấy kết quả tìm kiếm
            Transform emptyT = dialogCard.Find("Txt_EmptySearchResult");
            if (emptyT == null)
            {
                GameObject eGO = new GameObject("Txt_EmptySearchResult", typeof(RectTransform), typeof(TextMeshProUGUI));
                eGO.transform.SetParent(dialogCard, false);
                emptyT = eGO.transform;
            }
            txtEmptySearchResult = emptyT.GetComponent<TextMeshProUGUI>();
            if (font != null) txtEmptySearchResult.font = font;
            txtEmptySearchResult.text = "Không tìm thấy người chơi nào phù hợp!";
            txtEmptySearchResult.fontSize = 14f;
            txtEmptySearchResult.fontStyle = FontStyles.Italic;
            txtEmptySearchResult.color = new Color(0.6f, 0.7f, 0.8f, 0.8f);
            txtEmptySearchResult.alignment = TextAlignmentOptions.Center;
            txtEmptySearchResult.raycastTarget = false;
            RectTransform eRT = txtEmptySearchResult.rectTransform;
            eRT.anchorMin = new Vector2(0.5f, 0.5f);
            eRT.anchorMax = new Vector2(0.5f, 0.5f);
            eRT.pivot = new Vector2(0.5f, 0.5f);
            eRT.anchoredPosition = new Vector2(0f, -40f);
            eRT.sizeDelta = new Vector2(400f, 40f);
            txtEmptySearchResult.gameObject.SetActive(false);
        }

        public void Open()
        {
            EnsureUIStructure();
            gameObject.SetActive(true);
            isOpen = true;

            if (btnClose != null)
            {
                btnClose.onClick.RemoveListener(Close);
                btnClose.onClick.AddListener(Close);
            }

            if (dimBackground != null)
            {
                Button dimBtn = dimBackground.GetComponent<Button>();
                if (dimBtn != null)
                {
                    dimBtn.onClick.RemoveListener(Close);
                    dimBtn.onClick.AddListener(Close);
                }
            }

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
