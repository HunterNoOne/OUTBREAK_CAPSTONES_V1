using OUTBREAK.Lobby;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class TopUpModalSetup
{
    private const string HeaderFontPath = "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset";
    private const string CoinIconPath = "Assets/Sprites/Icons/Icon_GoldCoin.png";
    private const string PanelGlassPath = "Assets/Resources/UI/spr_panel_glass_neon.png";
    private const string SlotCyanPath = "Assets/Resources/UI/spr_panel_slot_cyan.png";
    private const string SlotSlatePath = "Assets/Resources/UI/spr_panel_slot_slate.png";
    private const string SlotOrangePath = "Assets/Resources/UI/spr_panel_slot_orange.png";

    private static readonly Color CyanAccent = new Color(0.14f, 0.85f, 0.96f, 1f);
    private static readonly Color GoldAccent = new Color(1.00f, 0.76f, 0.24f, 1f);
    private static readonly Color EmeraldAccent = new Color(0.18f, 0.92f, 0.62f, 1f);
    private static readonly Color MutedLabel = new Color(0.60f, 0.72f, 0.84f, 1f);
    private static readonly Color DividerColor = new Color(0.14f, 0.78f, 0.92f, 0.22f);

    private static TMP_FontAsset _font;
    private static Sprite _coinIcon;
    private static Sprite _sprGlass;
    private static Sprite _sprCyan;
    private static Sprite _sprSlate;
    private static Sprite _sprOrange;

    [MenuItem("Tools/OUTBREAK/Setup Lobby PayOS TopUp UI")]
    public static void SetupLobbyTopUpUI()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[TopUpModalSetup] Canvas not found in current scene.");
            return;
        }

        Transform existing = canvas.transform.Find("LobbyPayOsTopUpSystem");
        if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

        _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HeaderFontPath);
        _coinIcon = AssetDatabase.LoadAssetAtPath<Sprite>(CoinIconPath);
        _sprGlass = AssetDatabase.LoadAssetAtPath<Sprite>(PanelGlassPath);
        _sprCyan = AssetDatabase.LoadAssetAtPath<Sprite>(SlotCyanPath);
        _sprSlate = AssetDatabase.LoadAssetAtPath<Sprite>(SlotSlatePath);
        _sprOrange = AssetDatabase.LoadAssetAtPath<Sprite>(SlotOrangePath);

        GameObject root = CreateUIObject("LobbyPayOsTopUpSystem", canvas.transform);
        StretchFull(root.GetComponent<RectTransform>());
        Undo.RegisterCreatedObjectUndo(root, "Create Lobby PayOS TopUp UI");

        Button openBtn = CreateIconButton("Btn_OpenTopUp", root.transform, "TOP UP", _coinIcon, _sprOrange ?? _sprCyan);
        RectTransform openRt = openBtn.GetComponent<RectTransform>();
        openRt.anchorMin = new Vector2(1f, 0f);
        openRt.anchorMax = new Vector2(1f, 0f);
        openRt.pivot = new Vector2(1f, 0f);
        openRt.sizeDelta = new Vector2(146f, 48f);
        openRt.anchoredPosition = new Vector2(-294f, 28f);

        GameObject modal = CreateUIObject("ModalRoot", root.transform);
        StretchFull(modal.GetComponent<RectTransform>());
        Canvas modalCanvas = modal.AddComponent<Canvas>();
        modalCanvas.overrideSorting = true;
        modalCanvas.sortingOrder = 560;
        modal.AddComponent<GraphicRaycaster>();
        modal.AddComponent<Image>().color = new Color(0.02f, 0.05f, 0.09f, 1f);

        GameObject card = CreateUIObject("Card", modal.transform);
        RectTransform cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.08f, 0.08f);
        cardRt.anchorMax = new Vector2(0.92f, 0.92f);
        cardRt.offsetMin = Vector2.zero;
        cardRt.offsetMax = Vector2.zero;
        AddSliced(card, _sprGlass, new Color(0.04f, 0.08f, 0.14f, 0.98f));

        GameObject header = CreateUIObject("HeaderBar", card.transform);
        RectTransform headerRt = header.GetComponent<RectTransform>();
        headerRt.anchorMin = new Vector2(0f, 1f);
        headerRt.anchorMax = new Vector2(1f, 1f);
        headerRt.pivot = new Vector2(0.5f, 1f);
        headerRt.sizeDelta = new Vector2(-64f, 52f);
        headerRt.anchoredPosition = new Vector2(0f, -22f);

        if (_coinIcon != null)
        {
            GameObject hIcon = CreateUIObject("HeaderCoinIcon", header.transform);
            RectTransform hIconRt = hIcon.GetComponent<RectTransform>();
            hIconRt.anchorMin = new Vector2(0f, 0.5f);
            hIconRt.anchorMax = new Vector2(0f, 0.5f);
            hIconRt.pivot = new Vector2(0f, 0.5f);
            hIconRt.sizeDelta = new Vector2(30f, 30f);
            hIconRt.anchoredPosition = Vector2.zero;
            Image hi = hIcon.AddComponent<Image>();
            hi.sprite = _coinIcon;
            hi.preserveAspect = true;
            hi.color = CyanAccent;
        }

        TMP_Text title = CreateText("Title", header.transform, "PAYOS COIN TOP-UP", 26, TextAlignmentOptions.Left);
        title.color = CyanAccent;
        title.characterSpacing = 1.5f;
        RectTransform titleRt = title.rectTransform;
        titleRt.anchorMin = new Vector2(0f, 0f);
        titleRt.anchorMax = new Vector2(0.6f, 1f);
        titleRt.offsetMin = new Vector2(40f, 0f);
        titleRt.offsetMax = Vector2.zero;

        GameObject balancePill = CreateUIObject("BalancePill", header.transform);
        RectTransform balRt = balancePill.GetComponent<RectTransform>();
        balRt.anchorMin = new Vector2(1f, 0.5f);
        balRt.anchorMax = new Vector2(1f, 0.5f);
        balRt.pivot = new Vector2(1f, 0.5f);
        balRt.sizeDelta = new Vector2(180f, 40f);
        balRt.anchoredPosition = new Vector2(-58f, 0f);
        AddSliced(balancePill, _sprSlate, new Color(0.08f, 0.13f, 0.20f, 0.95f));
        TMP_Text txtHeaderBalance = CreateText("Txt_HeaderBalance", balancePill.transform, "0 COINS", 16, TextAlignmentOptions.Center);
        txtHeaderBalance.color = GoldAccent;
        StretchFull(txtHeaderBalance.rectTransform);

        Button closeBtn = CreateStyledButton("Btn_Close", header.transform, "X", _sprSlate, 20);
        RectTransform closeRt = closeBtn.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(1f, 0.5f);
        closeRt.anchorMax = new Vector2(1f, 0.5f);
        closeRt.pivot = new Vector2(1f, 0.5f);
        closeRt.sizeDelta = new Vector2(42f, 42f);
        closeRt.anchoredPosition = Vector2.zero;

        GameObject packCol = CreateUIObject("PackagesColumn", card.transform);
        RectTransform packRt = packCol.GetComponent<RectTransform>();
        packRt.anchorMin = new Vector2(0f, 0f);
        packRt.anchorMax = new Vector2(0.41f, 1f);
        packRt.offsetMin = new Vector2(36f, 36f);
        packRt.offsetMax = new Vector2(-14f, -96f);
        VerticalLayoutGroup vlg = packCol.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 18f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = true;

        (Button btn10k, GameObject sel10k) = CreatePackageCard("Btn_Pack10k", packCol.transform, "STARTER PACK", "1,000 COINS", "10,000 VND", "", _sprSlate, MutedLabel);
        (Button btn20k, GameObject sel20k) = CreatePackageCard("Btn_Pack20k", packCol.transform, "TACTICAL PACK", "2,500 COINS", "20,000 VND", "+25%\nBONUS", _sprCyan, CyanAccent);
        (Button btn50k, GameObject sel50k) = CreatePackageCard("Btn_Pack50k", packCol.transform, "COMMANDER PACK", "7,000 COINS", "50,000 VND", "BEST VALUE\n(+40%)", _sprOrange ?? _sprCyan, GoldAccent);

        GameObject rightPanel = CreateUIObject("RightPanel", card.transform);
        RectTransform rightRt = rightPanel.GetComponent<RectTransform>();
        rightRt.anchorMin = new Vector2(0.43f, 0f);
        rightRt.anchorMax = new Vector2(1f, 1f);
        rightRt.offsetMin = new Vector2(14f, 36f);
        rightRt.offsetMax = new Vector2(-36f, -96f);
        AddSliced(rightPanel, _sprGlass, new Color(0.05f, 0.10f, 0.16f, 0.96f));

        GameObject confirmView = CreateUIObject("ConfirmView", rightPanel.transform);
        StretchFull(confirmView.GetComponent<RectTransform>());

        TMP_Text detailsHeader = CreateText("Txt_DetailsHeader", confirmView.transform, "TACTICAL PACK DETAILS", 24, TextAlignmentOptions.Center);
        detailsHeader.color = CyanAccent;
        detailsHeader.characterSpacing = 1.5f;
        RectTransform dhRt = detailsHeader.rectTransform;
        dhRt.anchorMin = new Vector2(0f, 1f);
        dhRt.anchorMax = new Vector2(1f, 1f);
        dhRt.pivot = new Vector2(0.5f, 1f);
        dhRt.sizeDelta = new Vector2(-48f, 44f);
        dhRt.anchoredPosition = new Vector2(0f, -22f);

        GameObject rowsContainer = CreateUIObject("DetailRows", confirmView.transform);
        RectTransform rowsRt = rowsContainer.GetComponent<RectTransform>();
        rowsRt.anchorMin = new Vector2(0f, 0f);
        rowsRt.anchorMax = new Vector2(1f, 1f);
        rowsRt.offsetMin = new Vector2(36f, 134f);
        rowsRt.offsetMax = new Vector2(-36f, -84f);
        VerticalLayoutGroup rowsVlg = rowsContainer.AddComponent<VerticalLayoutGroup>();
        rowsVlg.spacing = 4f;
        rowsVlg.childControlWidth = true;
        rowsVlg.childControlHeight = true;
        rowsVlg.childForceExpandWidth = true;
        rowsVlg.childForceExpandHeight = true;

        TMP_Text valPackage = CreateDetailRow(rowsContainer.transform, "Package Selected:", "Tactical Pack", Color.white);
        TMP_Text valCoins = CreateDetailRow(rowsContainer.transform, "Coins Received:", "+2,500 COINS", Color.white);
        TMP_Text valBonus = CreateDetailRow(rowsContainer.transform, "Bonus Added:", "+500 Bonus included", CyanAccent);
        TMP_Text valPayment = CreateDetailRow(rowsContainer.transform, "Total Payment:", "20,000 VND", GoldAccent);
        CreateDetailRow(rowsContainer.transform, "Payment Method:", "PayOS VietQR (Instant Auto-Credit)", Color.white);
        TMP_Text valBalance = CreateDetailRow(rowsContainer.transform, "Estimated Balance:", "0 -> 2,500 COINS", EmeraldAccent);

        Button confirmBtn = CreateStyledButton("Btn_ConfirmPay", confirmView.transform, "CONFIRM & PAY", _sprOrange ?? _sprCyan, 22);
        RectTransform confirmRt = confirmBtn.GetComponent<RectTransform>();
        confirmRt.anchorMin = new Vector2(0f, 0f);
        confirmRt.anchorMax = new Vector2(1f, 0f);
        confirmRt.pivot = new Vector2(0.5f, 0f);
        confirmRt.sizeDelta = new Vector2(-72f, 56f);
        confirmRt.anchoredPosition = new Vector2(0f, 52f);

        GameObject qrView = CreateUIObject("QrView", rightPanel.transform);
        StretchFull(qrView.GetComponent<RectTransform>());
        qrView.SetActive(false);

        GameObject qrScannerBox = CreateUIObject("QrScannerBox", qrView.transform);
        RectTransform scanRt = qrScannerBox.GetComponent<RectTransform>();
        scanRt.anchorMin = new Vector2(0.5f, 1f);
        scanRt.anchorMax = new Vector2(0.5f, 1f);
        scanRt.pivot = new Vector2(0.5f, 1f);
        scanRt.sizeDelta = new Vector2(360f, 252f);
        scanRt.anchoredPosition = new Vector2(0f, -18f);
        AddSliced(qrScannerBox, _sprGlass, new Color(0.04f, 0.09f, 0.15f, 0.96f));

        TMP_Text qrHeader = CreateText("Txt_QrHeader", qrScannerBox.transform, "PAY WITH BANKING APP (VIETQR)", 13, TextAlignmentOptions.Center);
        qrHeader.color = CyanAccent;
        qrHeader.characterSpacing = 1.2f;
        RectTransform qhRt = qrHeader.rectTransform;
        qhRt.anchorMin = new Vector2(0f, 1f);
        qhRt.anchorMax = new Vector2(1f, 1f);
        qhRt.pivot = new Vector2(0.5f, 1f);
        qhRt.sizeDelta = new Vector2(-24f, 24f);
        qhRt.anchoredPosition = new Vector2(0f, -10f);

        GameObject qrFrame = CreateUIObject("QrFrame", qrScannerBox.transform);
        RectTransform qrFrameRt = qrFrame.GetComponent<RectTransform>();
        qrFrameRt.anchorMin = new Vector2(0.5f, 0f);
        qrFrameRt.anchorMax = new Vector2(0.5f, 0f);
        qrFrameRt.pivot = new Vector2(0.5f, 0f);
        qrFrameRt.sizeDelta = new Vector2(204f, 204f);
        qrFrameRt.anchoredPosition = new Vector2(0f, 14f);
        qrFrame.AddComponent<Image>().color = Color.white;

        GameObject qrGo = CreateUIObject("QrRawImage", qrFrame.transform);
        RectTransform qrRt = qrGo.GetComponent<RectTransform>();
        StretchFull(qrRt);
        qrRt.offsetMin = new Vector2(8f, 8f);
        qrRt.offsetMax = new Vector2(-8f, -8f);
        RawImage qrRaw = qrGo.AddComponent<RawImage>();
        qrRaw.color = Color.white;

        GameObject qrInfoCard = CreateUIObject("QrOrderDetailsCard", qrView.transform);
        RectTransform qicRt = qrInfoCard.GetComponent<RectTransform>();
        qicRt.anchorMin = new Vector2(0f, 0f);
        qicRt.anchorMax = new Vector2(1f, 1f);
        qicRt.offsetMin = new Vector2(32f, 114f);
        qicRt.offsetMax = new Vector2(-32f, -284f);
        AddSliced(qrInfoCard, _sprSlate, new Color(0.05f, 0.10f, 0.16f, 0.95f));

        GameObject qrRows = CreateUIObject("QrDetailRows", qrInfoCard.transform);
        RectTransform qrRowsRt = qrRows.GetComponent<RectTransform>();
        StretchFull(qrRowsRt);
        qrRowsRt.offsetMin = new Vector2(20f, 8f);
        qrRowsRt.offsetMax = new Vector2(-20f, -8f);
        VerticalLayoutGroup qrRowsVlg = qrRows.AddComponent<VerticalLayoutGroup>();
        qrRowsVlg.spacing = 2f;
        qrRowsVlg.childControlWidth = true;
        qrRowsVlg.childControlHeight = true;
        qrRowsVlg.childForceExpandWidth = true;
        qrRowsVlg.childForceExpandHeight = true;

        TMP_Text txtQrOrderId = CreateDetailRow(qrRows.transform, "Order ID:", "#--", Color.white);
        TMP_Text txtQrAmount = CreateDetailRow(qrRows.transform, "Amount to Pay:", "0 VND", GoldAccent);
        TMP_Text txtQrAccount = CreateDetailRow(qrRows.transform, "Account Number:", "--", Color.white);
        TMP_Text txtQrNote = CreateDetailRow(qrRows.transform, "Transfer Note:", "--", CyanAccent);
        CreateDetailRow(qrRows.transform, "Method:", "VietQR • PayOS (Instant Auto-Credit)", MutedLabel);

        GameObject qrActions = CreateUIObject("QrActions", qrView.transform);
        RectTransform qrActRt = qrActions.GetComponent<RectTransform>();
        qrActRt.anchorMin = new Vector2(0.5f, 0f);
        qrActRt.anchorMax = new Vector2(0.5f, 0f);
        qrActRt.pivot = new Vector2(0.5f, 0f);
        qrActRt.sizeDelta = new Vector2(440f, 48f);
        qrActRt.anchoredPosition = new Vector2(0f, 52f);
        HorizontalLayoutGroup actHlg = qrActions.AddComponent<HorizontalLayoutGroup>();
        actHlg.spacing = 14f;
        actHlg.childControlWidth = true;
        actHlg.childControlHeight = true;
        actHlg.childForceExpandWidth = true;
        actHlg.childForceExpandHeight = true;

        Button browserBtn = CreateStyledButton("Btn_OpenBrowser", qrActions.transform, "OPEN IN BROWSER", _sprCyan, 16);
        Button changeBtn = CreateStyledButton("Btn_ChangePackage", qrActions.transform, "CHANGE PACK", _sprSlate, 16);

        TMP_Text statusTxt = CreateText("Txt_Status", rightPanel.transform, string.Empty, 14, TextAlignmentOptions.Center);
        statusTxt.color = MutedLabel;
        RectTransform statusRt = statusTxt.rectTransform;
        statusRt.anchorMin = new Vector2(0f, 0f);
        statusRt.anchorMax = new Vector2(1f, 0f);
        statusRt.pivot = new Vector2(0.5f, 0f);
        statusRt.sizeDelta = new Vector2(-48f, 30f);
        statusRt.anchoredPosition = new Vector2(0f, 14f);

        LobbyTopUpModal controller = root.AddComponent<LobbyTopUpModal>();
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("modalRoot").objectReferenceValue = modal;
        so.FindProperty("openButton").objectReferenceValue = openBtn;
        so.FindProperty("closeButton").objectReferenceValue = closeBtn;
        so.FindProperty("txtHeaderBalance").objectReferenceValue = txtHeaderBalance;
        so.FindProperty("btnPack10k").objectReferenceValue = btn10k;
        so.FindProperty("btnPack20k").objectReferenceValue = btn20k;
        so.FindProperty("btnPack50k").objectReferenceValue = btn50k;
        so.FindProperty("badgeSelected10k").objectReferenceValue = sel10k;
        so.FindProperty("badgeSelected20k").objectReferenceValue = sel20k;
        so.FindProperty("badgeSelected50k").objectReferenceValue = sel50k;
        so.FindProperty("confirmView").objectReferenceValue = confirmView;
        so.FindProperty("txtDetailsHeader").objectReferenceValue = detailsHeader;
        so.FindProperty("txtValPackage").objectReferenceValue = valPackage;
        so.FindProperty("txtValCoins").objectReferenceValue = valCoins;
        so.FindProperty("txtValBonus").objectReferenceValue = valBonus;
        so.FindProperty("txtValPayment").objectReferenceValue = valPayment;
        so.FindProperty("txtValBalance").objectReferenceValue = valBalance;
        so.FindProperty("btnConfirmPay").objectReferenceValue = confirmBtn;
        so.FindProperty("qrView").objectReferenceValue = qrView;
        so.FindProperty("qrFrame").objectReferenceValue = qrFrame;
        so.FindProperty("qrRawImage").objectReferenceValue = qrRaw;
        so.FindProperty("txtQrOrderId").objectReferenceValue = txtQrOrderId;
        so.FindProperty("txtQrAmount").objectReferenceValue = txtQrAmount;
        so.FindProperty("txtQrAccount").objectReferenceValue = txtQrAccount;
        so.FindProperty("txtQrNote").objectReferenceValue = txtQrNote;
        so.FindProperty("btnOpenBrowser").objectReferenceValue = browserBtn;
        so.FindProperty("btnChangePackage").objectReferenceValue = changeBtn;
        so.FindProperty("txtStatus").objectReferenceValue = statusTxt;
        so.ApplyModifiedPropertiesWithoutUndo();

        modal.SetActive(false);
        Selection.activeGameObject = root;
        EditorUtility.SetDirty(canvas.gameObject);
        Debug.Log("[TopUpModalSetup] Created polished LobbyPayOsTopUpSystem matching reference mockup.");
    }

    private static (Button, GameObject) CreatePackageCard(
        string name, Transform parent, string packTitle, string coinsLabel, string priceLabel,
        string bonusText, Sprite bgSprite, Color accentColor)
    {
        GameObject go = CreateUIObject(name, parent);
        AddSliced(go, bgSprite, new Color(0.06f, 0.11f, 0.18f, 0.95f));
        Button btn = go.AddComponent<Button>();

        if (_coinIcon != null)
        {
            GameObject iconGo = CreateUIObject("Icon", go.transform);
            RectTransform iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.sizeDelta = new Vector2(56f, 56f);
            iconRt.anchoredPosition = new Vector2(22f, 0f);
            Image img = iconGo.AddComponent<Image>();
            img.sprite = _coinIcon;
            img.preserveAspect = true;
            img.color = accentColor;
        }

        TMP_Text titleTxt = CreateText("PackTitle", go.transform, packTitle, 14, TextAlignmentOptions.Left);
        titleTxt.color = accentColor;
        RectTransform tRt = titleTxt.rectTransform;
        tRt.anchorMin = new Vector2(0f, 1f);
        tRt.anchorMax = new Vector2(1f, 1f);
        tRt.offsetMin = new Vector2(92f, -44f);
        tRt.offsetMax = new Vector2(-115f, -18f);

        TMP_Text coinsTxt = CreateText("CoinsLabel", go.transform, coinsLabel, 24, TextAlignmentOptions.Left);
        RectTransform cRt = coinsTxt.rectTransform;
        cRt.anchorMin = new Vector2(0f, 0.5f);
        cRt.anchorMax = new Vector2(1f, 0.5f);
        cRt.sizeDelta = new Vector2(-205f, 34f);
        cRt.anchoredPosition = new Vector2(-10f, -2f);

        TMP_Text priceTxt = CreateText("PriceLabel", go.transform, priceLabel, 15, TextAlignmentOptions.Left);
        priceTxt.color = MutedLabel;
        RectTransform pRt = priceTxt.rectTransform;
        pRt.anchorMin = new Vector2(0f, 0f);
        pRt.anchorMax = new Vector2(1f, 0f);
        pRt.offsetMin = new Vector2(92f, 16f);
        pRt.offsetMax = new Vector2(-115f, 40f);

        if (!string.IsNullOrEmpty(bonusText))
        {
            GameObject badge = CreateUIObject("BonusBadge", go.transform);
            RectTransform bRt = badge.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(1f, 0.5f);
            bRt.anchorMax = new Vector2(1f, 0.5f);
            bRt.pivot = new Vector2(1f, 0.5f);
            bRt.sizeDelta = new Vector2(94f, 48f);
            bRt.anchoredPosition = new Vector2(-16f, -4f);
            AddSliced(badge, bgSprite, new Color(0.10f, 0.22f, 0.30f, 0.9f));
            TMP_Text bTxt = CreateText("Label", badge.transform, bonusText, 12, TextAlignmentOptions.Center);
            bTxt.color = accentColor;
            StretchFull(bTxt.rectTransform);
        }

        GameObject selBadge = CreateUIObject("SelectedTag", go.transform);
        RectTransform sRt = selBadge.GetComponent<RectTransform>();
        sRt.anchorMin = new Vector2(1f, 1f);
        sRt.anchorMax = new Vector2(1f, 1f);
        sRt.pivot = new Vector2(1f, 1f);
        sRt.sizeDelta = new Vector2(86f, 22f);
        sRt.anchoredPosition = new Vector2(-12f, -8f);
        selBadge.AddComponent<Image>().color = CyanAccent;
        TMP_Text sTxt = CreateText("Label", selBadge.transform, "SELECTED", 11, TextAlignmentOptions.Center);
        sTxt.color = Color.black;
        StretchFull(sTxt.rectTransform);
        selBadge.SetActive(false);

        return (btn, selBadge);
    }

    private static TMP_Text CreateDetailRow(Transform parent, string label, string value, Color valueColor)
    {
        GameObject row = CreateUIObject("Row", parent);

        TMP_Text lbl = CreateText("Label", row.transform, label, 17, TextAlignmentOptions.Left);
        lbl.color = MutedLabel;
        lbl.fontStyle = FontStyles.Normal;
        RectTransform lRt = lbl.rectTransform;
        lRt.anchorMin = new Vector2(0f, 0f);
        lRt.anchorMax = new Vector2(0.45f, 1f);
        lRt.offsetMin = Vector2.zero;
        lRt.offsetMax = Vector2.zero;

        TMP_Text val = CreateText("Value", row.transform, value, 18, TextAlignmentOptions.Right);
        val.color = valueColor;
        RectTransform vRt = val.rectTransform;
        vRt.anchorMin = new Vector2(0.45f, 0f);
        vRt.anchorMax = new Vector2(1f, 1f);
        vRt.offsetMin = Vector2.zero;
        vRt.offsetMax = Vector2.zero;

        GameObject div = CreateUIObject("Divider", row.transform);
        RectTransform dRt = div.GetComponent<RectTransform>();
        dRt.anchorMin = new Vector2(0f, 0f);
        dRt.anchorMax = new Vector2(1f, 0f);
        dRt.sizeDelta = new Vector2(0f, 1f);
        dRt.anchoredPosition = Vector2.zero;
        div.AddComponent<Image>().color = DividerColor;

        return val;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void AddSliced(GameObject go, Sprite sprite, Color fallback)
    {
        Image img = go.AddComponent<Image>();
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
        }
        else img.color = fallback;
    }

    private static TMP_Text CreateText(string name, Transform parent, string text, float size, TextAlignmentOptions align)
    {
        GameObject go = CreateUIObject(name, parent);
        TMP_Text tmp = go.AddComponent<TextMeshProUGUI>();
        if (_font != null) tmp.font = _font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = align;
        tmp.color = Color.white;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private static Button CreateStyledButton(string name, Transform parent, string label, Sprite sprite, float fontSize)
    {
        GameObject go = CreateUIObject(name, parent);
        AddSliced(go, sprite, new Color(0.08f, 0.14f, 0.22f, 0.95f));
        Button btn = go.AddComponent<Button>();
        TMP_Text txt = CreateText("Label", go.transform, label, fontSize, TextAlignmentOptions.Center);
        StretchFull(txt.rectTransform);
        txt.rectTransform.offsetMin = new Vector2(14f, 6f);
        txt.rectTransform.offsetMax = new Vector2(-14f, -6f);
        return btn;
    }

    private static Button CreateIconButton(string name, Transform parent, string label, Sprite icon, Sprite bgSprite)
    {
        GameObject go = CreateUIObject(name, parent);
        AddSliced(go, bgSprite, new Color(0.16f, 0.12f, 0.06f, 0.95f));
        Button btn = go.AddComponent<Button>();
        HorizontalLayoutGroup hlg = go.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(14, 14, 6, 6);
        hlg.spacing = 8f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;

        if (icon != null)
        {
            GameObject iconGo = CreateUIObject("Icon", go.transform);
            iconGo.GetComponent<RectTransform>().sizeDelta = new Vector2(22f, 22f);
            Image img = iconGo.AddComponent<Image>();
            img.sprite = icon;
            img.preserveAspect = true;
        }

        TMP_Text txt = CreateText("Label", go.transform, label, 14, TextAlignmentOptions.Center);
        txt.rectTransform.sizeDelta = new Vector2(80f, 28f);
        return btn;
    }
}
