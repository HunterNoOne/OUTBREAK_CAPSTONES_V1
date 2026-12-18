using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class QuizReviewLobbySetup
{
    private const string QuizIconPath = "Assets/Prefab/Invertory/Icons/Icon_Mg4FormulaComplete.png";
    private const string HeaderFontPath = "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset";
    private const string BodyFontPath = "Assets/Fonts/Nunito-VariableFont_wght SDF.asset";
    private const string PanelGlassSpritePath = "Assets/Resources/UI/spr_panel_glass_neon.png";
    private const string SlotCyanSpritePath = "Assets/Resources/UI/spr_panel_slot_cyan.png";
    private const string SlotSlateSpritePath = "Assets/Resources/UI/spr_panel_slot_slate.png";
    private const string SlotOrangeSpritePath = "Assets/Resources/UI/spr_panel_slot_orange.png";

    private static TMP_FontAsset _headerFont;
    private static TMP_FontAsset _bodyFont;
    private static Sprite _sprPanelGlass;
    private static Sprite _sprSlotCyan;
    private static Sprite _sprSlotSlate;
    private static Sprite _sprSlotOrange;

    private static readonly Color BgDark = new Color(0.03f, 0.06f, 0.11f, 0.96f);
    private static readonly Color SurfaceDark = new Color(0.06f, 0.11f, 0.18f, 0.95f);
    private static readonly Color CyanAccent = new Color(0.08f, 0.78f, 0.92f, 1f);
    private static readonly Color CyanBorder = new Color(0.08f, 0.72f, 0.86f, 0.75f);
    private static readonly Color EmeraldBorder = new Color(0.16f, 0.85f, 0.56f, 0.9f);
    private static readonly Color RoseAccent = new Color(0.98f, 0.38f, 0.44f, 1f);
    private static readonly Color MutedText = new Color(0.62f, 0.73f, 0.84f, 1f);

    [MenuItem("Tools/OUTBREAK/Setup Lobby Quiz Review UI")]
    public static void SetupLobbyQuizReviewUI()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[QuizReviewLobbySetup] Không tìm thấy Canvas trong Scene hiện tại.");
            return;
        }

        Transform existing = canvas.transform.Find("LobbyQuizReviewSystem");
        if (existing != null)
            Undo.DestroyObjectImmediate(existing.gameObject);

        Sprite quizIcon = AssetDatabase.LoadAssetAtPath<Sprite>(QuizIconPath);
        _headerFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HeaderFontPath);
        _bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFontPath) ?? _headerFont;
        _sprPanelGlass = AssetDatabase.LoadAssetAtPath<Sprite>(PanelGlassSpritePath);
        _sprSlotCyan = AssetDatabase.LoadAssetAtPath<Sprite>(SlotCyanSpritePath);
        _sprSlotSlate = AssetDatabase.LoadAssetAtPath<Sprite>(SlotSlateSpritePath);
        _sprSlotOrange = AssetDatabase.LoadAssetAtPath<Sprite>(SlotOrangeSpritePath);

        GameObject root = CreateUIObject("LobbyQuizReviewSystem", canvas.transform);
        StretchFull(root.GetComponent<RectTransform>());
        Undo.RegisterCreatedObjectUndo(root, "Create Lobby Quiz Review UI");

        Button openBtn = CreateIconButton("Btn_OpenQuizReview", root.transform, "QUIZ REVIEW", quizIcon, SurfaceDark, CyanBorder);
        RectTransform openRect = openBtn.GetComponent<RectTransform>();
        openRect.anchorMin = new Vector2(1f, 0f);
        openRect.anchorMax = new Vector2(1f, 0f);
        openRect.pivot = new Vector2(1f, 0f);
        openRect.sizeDelta = new Vector2(176f, 48f);
        openRect.anchoredPosition = new Vector2(-104f, 28f);

        GameObject modal = CreateUIObject("ModalRoot", root.transform);
        StretchFull(modal.GetComponent<RectTransform>());
        Canvas modalCanvas = modal.AddComponent<Canvas>();
        modalCanvas.overrideSorting = true;
        modalCanvas.sortingOrder = 500;
        modal.AddComponent<GraphicRaycaster>();
        Image backdrop = modal.AddComponent<Image>();
        backdrop.color = new Color(0.02f, 0.05f, 0.09f, 1f);

        GameObject card = CreateUIObject("Card", modal.transform);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.06f, 0.06f);
        cardRect.anchorMax = new Vector2(0.94f, 0.94f);
        cardRect.offsetMin = Vector2.zero;
        cardRect.offsetMax = Vector2.zero;
        AddSlicedPanel(card, _sprPanelGlass, Color.white, BgDark);

        GameObject header = CreateUIObject("Header", card.transform);
        RectTransform headerRect = header.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.sizeDelta = new Vector2(-64f, 64f);
        headerRect.anchoredPosition = new Vector2(0f, -20f);

        if (quizIcon != null)
        {
            GameObject iconGo = CreateUIObject("HeaderIcon", header.transform);
            RectTransform iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.sizeDelta = new Vector2(38f, 38f);
            iconRect.anchoredPosition = Vector2.zero;
            Image iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = quizIcon;
            iconImg.preserveAspect = true;
            iconImg.color = CyanAccent;
        }

        TMP_Text title = CreateText("Title", header.transform, "QUIZ ANALYTICS & REVIEW", 32, FontStyles.Bold, TextAlignmentOptions.Left);
        title.color = CyanAccent;
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 0f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.offsetMin = new Vector2(quizIcon != null ? 52f : 0f, 0f);
        titleRect.offsetMax = new Vector2(-68f, 0f);

        Button closeBtn = CreateStyledButton("Btn_Close", header.transform, "X", _sprSlotSlate, Color.white, 24);
        RectTransform closeRect = closeBtn.GetComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(1f, 0.5f);
        closeRect.anchorMax = new Vector2(1f, 0.5f);
        closeRect.pivot = new Vector2(1f, 0.5f);
        closeRect.sizeDelta = new Vector2(48f, 48f);
        closeRect.anchoredPosition = Vector2.zero;

        GameObject divider = CreateUIObject("Divider", card.transform);
        RectTransform divRect = divider.GetComponent<RectTransform>();
        divRect.anchorMin = new Vector2(0f, 1f);
        divRect.anchorMax = new Vector2(1f, 1f);
        divRect.pivot = new Vector2(0.5f, 1f);
        divRect.sizeDelta = new Vector2(-64f, 1.5f);
        divRect.anchoredPosition = new Vector2(0f, -94f);
        divider.AddComponent<Image>().color = new Color(0.08f, 0.72f, 0.86f, 0.4f);

        GameObject statsView = CreateContentView("StatsView", card.transform);

        GameObject kpiRow = CreateUIObject("KpiRow", statsView.transform);
        RectTransform kpiRect = kpiRow.GetComponent<RectTransform>();
        kpiRect.anchorMin = new Vector2(0f, 1f);
        kpiRect.anchorMax = new Vector2(1f, 1f);
        kpiRect.pivot = new Vector2(0.5f, 1f);
        kpiRect.sizeDelta = new Vector2(0f, 116f);
        kpiRect.anchoredPosition = new Vector2(0f, -10f);
        HorizontalLayoutGroup kpiLayout = kpiRow.AddComponent<HorizontalLayoutGroup>();
        kpiLayout.spacing = 18f;
        kpiLayout.childControlWidth = true;
        kpiLayout.childControlHeight = true;
        kpiLayout.childForceExpandWidth = true;
        kpiLayout.childForceExpandHeight = true;

        TMP_Text accuracyText = CreateKpiCard("AccuracyCard", kpiRow.transform, "Accuracy: --%", CyanAccent);
        TMP_Text answeredText = CreateKpiCard("AnsweredCard", kpiRow.transform, "Answered: 0/0", Color.white);
        TMP_Text wrongCountText = CreateKpiCard("WrongCard", kpiRow.transform, "To Review: 0", RoseAccent);

        GameObject catBox = CreateUIObject("CategoryBox", statsView.transform);
        RectTransform catBoxRect = catBox.GetComponent<RectTransform>();
        catBoxRect.anchorMin = new Vector2(0f, 0f);
        catBoxRect.anchorMax = new Vector2(1f, 1f);
        catBoxRect.offsetMin = new Vector2(0f, 118f);
        catBoxRect.offsetMax = new Vector2(0f, -146f);
        AddSlicedPanel(catBox, _sprSlotSlate, Color.white, SurfaceDark);

        TMP_Text categoryText = CreateText("CategoryBreakdownText", catBox.transform, string.Empty, 24, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        StretchFull(categoryText.rectTransform);
        categoryText.rectTransform.offsetMin = new Vector2(24f, 18f);
        categoryText.rectTransform.offsetMax = new Vector2(-24f, -18f);

        TMP_Text statusText = CreateText("StatusText", statsView.transform, string.Empty, 20, FontStyles.Italic, TextAlignmentOptions.Left);
        statusText.color = MutedText;
        RectTransform statusRect = statusText.rectTransform;
        statusRect.anchorMin = new Vector2(0f, 0f);
        statusRect.anchorMax = new Vector2(1f, 0f);
        statusRect.pivot = new Vector2(0.5f, 0f);
        statusRect.sizeDelta = new Vector2(0f, 34f);
        statusRect.anchoredPosition = new Vector2(0f, 74f);

        GameObject actionRow = CreateUIObject("ActionRow", statsView.transform);
        RectTransform actionRect = actionRow.GetComponent<RectTransform>();
        actionRect.anchorMin = new Vector2(0f, 0f);
        actionRect.anchorMax = new Vector2(1f, 0f);
        actionRect.pivot = new Vector2(0.5f, 0f);
        actionRect.sizeDelta = new Vector2(0f, 58f);
        actionRect.anchoredPosition = new Vector2(0f, 6f);
        HorizontalLayoutGroup actionLayout = actionRow.AddComponent<HorizontalLayoutGroup>();
        actionLayout.spacing = 16f;
        actionLayout.childControlWidth = false;
        actionLayout.childControlHeight = true;
        actionLayout.childForceExpandWidth = false;

        Button startPracticeBtn = CreateStyledButton("Btn_StartPractice", actionRow.transform, "PRACTICE QUIZ", _sprSlotCyan, Color.white, 22);
        startPracticeBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(250f, 58f);

        Button startReviewBtn = CreateStyledButton("Btn_StartReview", actionRow.transform, "START REVIEW", _sprSlotOrange ?? _sprSlotCyan, Color.white, 22);
        startReviewBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(250f, 58f);

        Button refreshBtn = CreateStyledButton("Btn_RefreshStats", actionRow.transform, "REFRESH", _sprSlotSlate, Color.white, 22);
        refreshBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(170f, 58f);

        GameObject questionView = CreateContentView("QuestionView", card.transform);
        TMP_Text progressText = CreateText("ProgressText", questionView.transform, "Question 1/1", 24, FontStyles.Bold, TextAlignmentOptions.Left);
        progressText.color = CyanAccent;
        PlaceLine(progressText.rectTransform, -6f, 36f);

        TMP_Text questionText = CreateText("QuestionText", questionView.transform, string.Empty, 32, FontStyles.Bold, TextAlignmentOptions.TopLeft);
        PlaceLine(questionText.rectTransform, -52f, 130f);

        GameObject optionsGroup = CreateUIObject("OptionsGroup", questionView.transform);
        RectTransform optionsRect = optionsGroup.GetComponent<RectTransform>();
        optionsRect.anchorMin = new Vector2(0f, 0f);
        optionsRect.anchorMax = new Vector2(1f, 1f);
        optionsRect.offsetMin = new Vector2(0f, 12f);
        optionsRect.offsetMax = new Vector2(0f, -196f);
        VerticalLayoutGroup optionsLayout = optionsGroup.AddComponent<VerticalLayoutGroup>();
        optionsLayout.spacing = 16f;
        optionsLayout.childControlWidth = true;
        optionsLayout.childControlHeight = true;
        optionsLayout.childForceExpandWidth = true;
        optionsLayout.childForceExpandHeight = true;

        Button[] optionButtons = new Button[4];
        TMP_Text[] optionLabels = new TMP_Text[4];
        for (int row = 0; row < 2; row++)
        {
            GameObject rowGo = CreateUIObject($"OptionsRow_{row}", optionsGroup.transform);
            HorizontalLayoutGroup rowLayout = rowGo.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 18f;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;
            rowLayout.childForceExpandHeight = true;

            for (int col = 0; col < 2; col++)
            {
                int idx = row * 2 + col;
                Button optBtn = CreateStyledButton($"Btn_Option_{idx}", rowGo.transform, $"Option {idx + 1}", _sprSlotSlate, Color.white, 24);
                optionButtons[idx] = optBtn;
                optionLabels[idx] = optBtn.GetComponentInChildren<TMP_Text>();
                if (optionLabels[idx] != null)
                {
                    optionLabels[idx].alignment = TextAlignmentOptions.Center;
                    optionLabels[idx].fontStyle = FontStyles.Normal;
                    optionLabels[idx].rectTransform.offsetMin = new Vector2(24f, 12f);
                    optionLabels[idx].rectTransform.offsetMax = new Vector2(-24f, -12f);
                }
            }
        }
        questionView.SetActive(false);

        GameObject resultView = CreateContentView("ResultView", card.transform);
        TMP_Text resultSummaryText = CreateText("ResultSummaryText", resultView.transform, string.Empty, 30, FontStyles.Normal, TextAlignmentOptions.Center);
        PlaceLine(resultSummaryText.rectTransform, -120f, 180f);

        Button backBtn = CreateStyledButton("Btn_BackToStats", resultView.transform, "BACK TO STATS", _sprSlotCyan, Color.white, 22);
        RectTransform backRect = backBtn.GetComponent<RectTransform>();
        backRect.anchorMin = new Vector2(0.5f, 0f);
        backRect.anchorMax = new Vector2(0.5f, 0f);
        backRect.pivot = new Vector2(0.5f, 0f);
        backRect.sizeDelta = new Vector2(280f, 58f);
        backRect.anchoredPosition = new Vector2(0f, 24f);
        resultView.SetActive(false);

        LobbyQuizReviewController controller = root.AddComponent<LobbyQuizReviewController>();
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("modalRoot").objectReferenceValue = modal;
        so.FindProperty("openButton").objectReferenceValue = openBtn;
        so.FindProperty("closeButton").objectReferenceValue = closeBtn;
        so.FindProperty("statsView").objectReferenceValue = statsView;
        so.FindProperty("accuracyText").objectReferenceValue = accuracyText;
        so.FindProperty("answeredText").objectReferenceValue = answeredText;
        so.FindProperty("wrongCountText").objectReferenceValue = wrongCountText;
        so.FindProperty("categoryBreakdownText").objectReferenceValue = categoryText;
        so.FindProperty("statusText").objectReferenceValue = statusText;
        so.FindProperty("startPracticeButton").objectReferenceValue = startPracticeBtn;
        so.FindProperty("startReviewButton").objectReferenceValue = startReviewBtn;
        so.FindProperty("refreshStatsButton").objectReferenceValue = refreshBtn;
        so.FindProperty("questionView").objectReferenceValue = questionView;
        so.FindProperty("progressText").objectReferenceValue = progressText;
        so.FindProperty("questionText").objectReferenceValue = questionText;
        so.FindProperty("resultView").objectReferenceValue = resultView;
        so.FindProperty("resultSummaryText").objectReferenceValue = resultSummaryText;
        so.FindProperty("backToStatsButton").objectReferenceValue = backBtn;

        SerializedProperty optBtnsProp = so.FindProperty("optionButtons");
        optBtnsProp.arraySize = 4;
        SerializedProperty optLabelsProp = so.FindProperty("optionLabels");
        optLabelsProp.arraySize = 4;
        for (int i = 0; i < 4; i++)
        {
            optBtnsProp.GetArrayElementAtIndex(i).objectReferenceValue = optionButtons[i];
            optLabelsProp.GetArrayElementAtIndex(i).objectReferenceValue = optionLabels[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        modal.SetActive(false);
        Selection.activeGameObject = root;
        EditorUtility.SetDirty(canvas.gameObject);
        Debug.Log("[QuizReviewLobbySetup] Đã tạo và gắn xong LobbyQuizReviewSystem theo theme Lobby.");
    }

    private static void AddSlicedPanel(GameObject go, Sprite sprite, Color tint, Color fallbackColor)
    {
        Image img = go.AddComponent<Image>();
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = tint;
        }
        else
        {
            img.color = fallbackColor;
        }
    }

    private static TMP_Text CreateKpiCard(string name, Transform parent, string text, Color textColor)
    {
        GameObject card = CreateUIObject(name, parent);
        AddSlicedPanel(card, _sprSlotSlate, Color.white, SurfaceDark);
        TMP_Text label = CreateText("Label", card.transform, text, 28, FontStyles.Bold, TextAlignmentOptions.Center);
        label.color = textColor;
        StretchFull(label.rectTransform);
        label.rectTransform.offsetMin = new Vector2(14f, 10f);
        label.rectTransform.offsetMax = new Vector2(-14f, -10f);
        return label;
    }

    private static Button CreateIconButton(string name, Transform parent, string label, Sprite icon, Color fill, Color border)
    {
        GameObject go = CreateUIObject(name, parent);
        AddSlicedPanel(go, _sprSlotCyan, Color.white, fill);
        Button btn = go.AddComponent<Button>();

        HorizontalLayoutGroup layout = go.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(14, 14, 6, 6);
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;

        if (icon != null)
        {
            GameObject iconGo = CreateUIObject("Icon", go.transform);
            iconGo.GetComponent<RectTransform>().sizeDelta = new Vector2(22f, 22f);
            Image iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = icon;
            iconImg.preserveAspect = true;
            iconImg.color = CyanAccent;
        }

        TMP_Text txt = CreateText("Label", go.transform, label, 14, FontStyles.Bold, TextAlignmentOptions.Center);
        txt.color = Color.white;
        txt.rectTransform.sizeDelta = new Vector2(114f, 28f);
        return btn;
    }

    private static Button CreateStyledButton(string name, Transform parent, string label, Sprite sprite, Color tint, float fontSize = 22f)
    {
        GameObject go = CreateUIObject(name, parent);
        AddSlicedPanel(go, sprite, tint, SurfaceDark);
        Button btn = go.AddComponent<Button>();

        TMP_Text txt = CreateText("Label", go.transform, label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center);
        StretchFull(txt.rectTransform);
        txt.rectTransform.offsetMin = new Vector2(18f, 6f);
        txt.rectTransform.offsetMax = new Vector2(-18f, -6f);
        return btn;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static GameObject CreateContentView(string name, Transform parent)
    {
        GameObject view = CreateUIObject(name, parent);
        RectTransform rt = view.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(32f, 24f);
        rt.offsetMax = new Vector2(-32f, -108f);
        return view;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void PlaceLine(RectTransform rt, float topOffset, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(0f, height);
        rt.anchoredPosition = new Vector2(0f, topOffset);
    }

    private static TMP_Text CreateText(string name, Transform parent, string text, float size, FontStyles style, TextAlignmentOptions align)
    {
        GameObject go = CreateUIObject(name, parent);
        TMP_Text tmp = go.AddComponent<TextMeshProUGUI>();
        bool isHeader = (style & FontStyles.Bold) != 0;
        TMP_FontAsset font = isHeader ? (_headerFont ?? _bodyFont) : (_bodyFont ?? _headerFont);
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.alignment = align;
        tmp.color = Color.white;
        tmp.characterSpacing = isHeader ? 1.5f : 0f;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }
}
