using OUTBREAK.Lobby;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class ShopUILayoutFixer
{
    private const string HeaderFontPath = "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset";

    [MenuItem("Tools/OUTBREAK/Fix Shop UI Layout & Overlay")]
    public static void FixShopUILayout()
    {
        LobbyShopManager shop = Object.FindFirstObjectByType<LobbyShopManager>(FindObjectsInactive.Include);
        if (shop == null)
        {
            Debug.LogError("[ShopUILayoutFixer] Không tìm thấy LobbyShopManager trong Scene hiện tại.");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(shop.gameObject, "Fix Shop UI Layout & Overlay");

        TMP_FontAsset robotoFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HeaderFontPath);

        RectTransform modalRect = shop.GetComponent<RectTransform>();
        if (modalRect != null)
        {
            StretchFull(modalRect);
        }

        Canvas modalCanvas = shop.GetComponent<Canvas>();
        if (modalCanvas == null) modalCanvas = Undo.AddComponent<Canvas>(shop.gameObject);
        modalCanvas.overrideSorting = true;
        modalCanvas.sortingOrder = 550;

        if (shop.GetComponent<GraphicRaycaster>() == null)
            Undo.AddComponent<GraphicRaycaster>(shop.gameObject);

        SerializedObject shopSo = new SerializedObject(shop);
        GameObject dimBg = shopSo.FindProperty("dimBackground")?.objectReferenceValue as GameObject;
        RectTransform shopCard = shopSo.FindProperty("shopCard")?.objectReferenceValue as RectTransform;
        Transform cardContainer = shopSo.FindProperty("cardContainer")?.objectReferenceValue as Transform;

        if (dimBg != null)
        {
            RectTransform dimRect = dimBg.GetComponent<RectTransform>();
            if (dimRect != null) StretchFull(dimRect);
            Image dimImg = dimBg.GetComponent<Image>() ?? Undo.AddComponent<Image>(dimBg);
            dimImg.color = new Color(0.02f, 0.05f, 0.09f, 1f);
        }
        else
        {
            Image modalBg = shop.GetComponent<Image>() ?? Undo.AddComponent<Image>(shop.gameObject);
            modalBg.color = new Color(0.02f, 0.05f, 0.09f, 1f);
        }

        if (shopCard != null && shopCard != modalRect)
        {
            shopCard.anchorMin = new Vector2(0.5f, 0.5f);
            shopCard.anchorMax = new Vector2(0.5f, 0.5f);
            shopCard.pivot = new Vector2(0.5f, 0.5f);
            shopCard.anchoredPosition = Vector2.zero;
            shopCard.sizeDelta = new Vector2(1160f, 700f);
            shopCard.localScale = Vector3.one;
        }

        if (cardContainer is RectTransform containerRect)
        {
            SetupScrollableGrid(shopCard, containerRect);
        }

        LobbyShopMapCard[] cards = shop.GetComponentsInChildren<LobbyShopMapCard>(true);
        foreach (LobbyShopMapCard card in cards)
        {
            FixMapCardLayout(card, robotoFont);
        }

        if (robotoFont != null)
        {
            foreach (TMP_Text tmp in shop.GetComponentsInChildren<TMP_Text>(true))
            {
                tmp.font = robotoFont;
            }
        }

        EditorUtility.SetDirty(shop.gameObject);
        Debug.Log($"[ShopUILayoutFixer] Đã cấu hình Grid 4 cột + ScrollRect và thu gọn {cards.Length} Map Card (250x310).");
    }

    private static void SetupScrollableGrid(RectTransform shopCard, RectTransform containerRect)
    {
        Transform parentForScroll = shopCard != null ? shopCard : containerRect.parent;
        ScrollRect scrollRect = parentForScroll.GetComponentInChildren<ScrollRect>(true);
        GameObject scrollGo;

        if (scrollRect == null)
        {
            scrollGo = new GameObject("ShopScrollView", typeof(RectTransform), typeof(RectMask2D), typeof(ScrollRect));
            scrollGo.transform.SetParent(parentForScroll, false);
            Undo.RegisterCreatedObjectUndo(scrollGo, "Create ShopScrollView");
            scrollRect = scrollGo.GetComponent<ScrollRect>();
        }
        else
        {
            scrollGo = scrollRect.gameObject;
            if (scrollGo.GetComponent<RectMask2D>() == null)
                Undo.AddComponent<RectMask2D>(scrollGo);
        }

        RectTransform scrollRt = scrollGo.GetComponent<RectTransform>();
        scrollRt.anchorMin = Vector2.zero;
        scrollRt.anchorMax = Vector2.one;
        scrollRt.offsetMin = new Vector2(36f, 28f);
        scrollRt.offsetMax = new Vector2(-36f, -86f);
        scrollRt.localScale = Vector3.one;

        if (containerRect.parent != scrollRt)
            Undo.SetTransformParent(containerRect, scrollRt, "Move CardContainer into ShopScrollView");

        containerRect.anchorMin = new Vector2(0f, 1f);
        containerRect.anchorMax = new Vector2(1f, 1f);
        containerRect.pivot = new Vector2(0.5f, 1f);
        containerRect.anchoredPosition = Vector2.zero;
        containerRect.sizeDelta = new Vector2(0f, 340f);
        containerRect.localScale = Vector3.one;

        HorizontalLayoutGroup oldHlg = containerRect.GetComponent<HorizontalLayoutGroup>();
        if (oldHlg != null) Undo.DestroyObjectImmediate(oldHlg);
        VerticalLayoutGroup oldVlg = containerRect.GetComponent<VerticalLayoutGroup>();
        if (oldVlg != null) Undo.DestroyObjectImmediate(oldVlg);

        GridLayoutGroup grid = containerRect.GetComponent<GridLayoutGroup>() ?? Undo.AddComponent<GridLayoutGroup>(containerRect.gameObject);
        grid.cellSize = new Vector2(250f, 310f);
        grid.spacing = new Vector2(20f, 20f);
        grid.padding = new RectOffset(10, 10, 10, 10);
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment = TextAnchor.UpperLeft;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;

        ContentSizeFitter fitter = containerRect.GetComponent<ContentSizeFitter>() ?? Undo.AddComponent<ContentSizeFitter>(containerRect.gameObject);
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.content = containerRect;
        scrollRect.viewport = scrollRt;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 30f;
    }

    private static void FixMapCardLayout(LobbyShopMapCard card, TMP_FontAsset font)
    {
        RectTransform cardRect = card.GetComponent<RectTransform>();
        if (cardRect != null)
        {
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.localScale = Vector3.one;
            cardRect.sizeDelta = new Vector2(250f, 310f);
            cardRect.anchoredPosition = Vector2.zero;

            LayoutElement le = card.GetComponent<LayoutElement>();
            if (le != null)
            {
                le.minWidth = 250f;
                le.preferredWidth = 250f;
                le.minHeight = 310f;
                le.preferredHeight = 310f;
            }
        }

        foreach (Transform child in card.GetComponentsInChildren<Transform>(true))
        {
            child.localScale = Vector3.one;
        }

        SerializedObject thumbSo = new SerializedObject(card);
        Image imgThumb = thumbSo.FindProperty("imgThumbnail")?.objectReferenceValue as Image;
        if (imgThumb != null)
        {
            RectTransform thumbRt = imgThumb.rectTransform;
            thumbRt.anchorMin = new Vector2(0.5f, 1f);
            thumbRt.anchorMax = new Vector2(0.5f, 1f);
            thumbRt.pivot = new Vector2(0.5f, 1f);
            thumbRt.sizeDelta = new Vector2(218f, 142f);
            thumbRt.anchoredPosition = new Vector2(0f, -16f);
        }

        TMP_Text[] texts = card.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text tmp in texts)
        {
            if (font != null) tmp.font = font;
            string lowerName = tmp.name.ToLowerInvariant();
            string lowerText = (tmp.text ?? string.Empty).ToLowerInvariant();

            if (lowerName.Contains("title") || lowerName.Contains("name") || lowerText.Contains("map"))
            {
                RectTransform rt = tmp.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(220f, 28f);
                rt.anchoredPosition = new Vector2(0f, 108f);
                tmp.fontSize = 16f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.overflowMode = TextOverflowModes.Ellipsis;
            }
            else if (lowerName.Contains("cost") || lowerName.Contains("price") || lowerText.Contains("cost") || lowerText.Contains("coin"))
            {
                RectTransform rt = tmp.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(220f, 24f);
                rt.anchoredPosition = new Vector2(0f, 80f);
                tmp.fontSize = 15f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        SerializedObject cardSo = new SerializedObject(card);
        Button previewBtn = cardSo.FindProperty("btnPreview")?.objectReferenceValue as Button;
        Button buyBtn = cardSo.FindProperty("btnBuy")?.objectReferenceValue as Button;

        if (previewBtn == null || buyBtn == null)
        {
            foreach (Button btn in card.GetComponentsInChildren<Button>(true))
            {
                string label = btn.GetComponentInChildren<TMP_Text>()?.text?.ToLowerInvariant() ?? string.Empty;
                string lowerName = btn.name.ToLowerInvariant();
                if (previewBtn == null && (lowerName.Contains("preview") || label.Contains("preview"))) previewBtn = btn;
                else if (buyBtn == null && (lowerName.Contains("buy") || lowerName.Contains("purchase") || label.Contains("buy"))) buyBtn = btn;
            }
        }

        if (previewBtn != null)
        {
            if (previewBtn.transform.parent != card.transform)
                Undo.SetTransformParent(previewBtn.transform, card.transform, "Align Preview Button");
            RectTransform rt = previewBtn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localScale = Vector3.one;
            rt.sizeDelta = new Vector2(102f, 38f);
            rt.anchoredPosition = new Vector2(-56f, 36f);
            TMP_Text lbl = previewBtn.GetComponentInChildren<TMP_Text>(true);
            if (lbl != null) lbl.fontSize = 14f;
        }

        if (buyBtn != null)
        {
            if (buyBtn.transform.parent != card.transform)
                Undo.SetTransformParent(buyBtn.transform, card.transform, "Align Buy Button");
            RectTransform rt = buyBtn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localScale = Vector3.one;
            rt.sizeDelta = new Vector2(102f, 38f);
            rt.anchoredPosition = new Vector2(56f, 36f);
            TMP_Text lbl = buyBtn.GetComponentInChildren<TMP_Text>(true);
            if (lbl != null) lbl.fontSize = 14f;
        }
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }
}
