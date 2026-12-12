using OUTBREAK.Lobby;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class MatchHistoryModalFixer
{
    private const string HeaderFontPath = "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset";
    private const string PanelGlassSpritePath = "Assets/Resources/UI/spr_panel_glass_neon.png";
    private const string SlotCyanSpritePath = "Assets/Resources/UI/spr_panel_slot_cyan.png";
    private const string SlotSlateSpritePath = "Assets/Resources/UI/spr_panel_slot_slate.png";

    [MenuItem("Tools/OUTBREAK/Fix Match History Modal UI")]
    public static void FixMatchHistoryModalUI()
    {
        LobbyMatchHistoryModal modal = Object.FindFirstObjectByType<LobbyMatchHistoryModal>(FindObjectsInactive.Include);
        if (modal == null)
        {
            Debug.LogError("[MatchHistoryModalFixer] Không tìm thấy LobbyMatchHistoryModal trong Scene hiện tại.");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(modal.gameObject, "Fix Match History Modal UI");

        TMP_FontAsset robotoFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HeaderFontPath);
        Sprite sprPanelGlass = AssetDatabase.LoadAssetAtPath<Sprite>(PanelGlassSpritePath);
        Sprite sprSlotCyan = AssetDatabase.LoadAssetAtPath<Sprite>(SlotCyanSpritePath);
        Sprite sprSlotSlate = AssetDatabase.LoadAssetAtPath<Sprite>(SlotSlateSpritePath);

        SerializedObject so = new SerializedObject(modal);
        GameObject modalRoot = so.FindProperty("modalRoot")?.objectReferenceValue as GameObject ?? modal.gameObject;
        Button btnRefresh = so.FindProperty("btnRefresh")?.objectReferenceValue as Button;
        Button btnClose = so.FindProperty("btnClose")?.objectReferenceValue as Button;
        Transform rowContainer = so.FindProperty("rowContainer")?.objectReferenceValue as Transform;

        RectTransform rootRect = modalRoot.GetComponent<RectTransform>();
        if (rootRect != null) StretchFull(rootRect);

        Canvas modalCanvas = modalRoot.GetComponent<Canvas>();
        if (modalCanvas == null) modalCanvas = Undo.AddComponent<Canvas>(modalRoot);
        modalCanvas.overrideSorting = true;
        modalCanvas.sortingOrder = 520;

        if (modalRoot.GetComponent<GraphicRaycaster>() == null)
            Undo.AddComponent<GraphicRaycaster>(modalRoot);

        Image backdrop = modalRoot.GetComponent<Image>();
        if (backdrop == null) backdrop = Undo.AddComponent<Image>(modalRoot);
        backdrop.sprite = null;
        backdrop.color = new Color(0.02f, 0.05f, 0.09f, 1f);

        foreach (Transform child in modalRoot.transform)
        {
            RectTransform childRt = child as RectTransform;
            if (childRt == null) continue;
            string lower = child.name.ToLowerInvariant();
            if (lower.Contains("card") || lower.Contains("panel") || lower.Contains("dialog") || lower.Contains("window"))
            {
                childRt.anchorMin = new Vector2(0.5f, 0.5f);
                childRt.anchorMax = new Vector2(0.5f, 0.5f);
                childRt.pivot = new Vector2(0.5f, 0.5f);
                childRt.anchoredPosition = Vector2.zero;
                childRt.sizeDelta = new Vector2(1160f, 680f);
                childRt.localScale = Vector3.one;

                Image cardImg = child.GetComponent<Image>();
                if (cardImg != null && sprPanelGlass != null)
                {
                    cardImg.sprite = sprPanelGlass;
                    cardImg.type = Image.Type.Sliced;
                    cardImg.color = Color.white;
                }
                break;
            }
        }

        if (btnRefresh != null && sprSlotCyan != null)
        {
            Image img = btnRefresh.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = sprSlotCyan;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
        }

        if (btnClose != null && sprSlotSlate != null)
        {
            Image img = btnClose.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = sprSlotSlate;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
        }

        if (rowContainer is RectTransform rowRect)
        {
            VerticalLayoutGroup vlg = rowRect.GetComponent<VerticalLayoutGroup>();
            if (vlg == null) vlg = Undo.AddComponent<VerticalLayoutGroup>(rowRect.gameObject);
            vlg.spacing = 10f;
            vlg.padding = new RectOffset(12, 12, 10, 10);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter fitter = rowRect.GetComponent<ContentSizeFitter>();
            if (fitter == null) fitter = Undo.AddComponent<ContentSizeFitter>(rowRect.gameObject);
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        MatchHistoryRowView rowPrefab = so.FindProperty("rowPrefab")?.objectReferenceValue as MatchHistoryRowView;
        if (rowPrefab != null)
        {
            FixRowLayout(rowPrefab, robotoFont);
            EditorUtility.SetDirty(rowPrefab.gameObject);
        }

        foreach (MatchHistoryRowView existingRow in modalRoot.GetComponentsInChildren<MatchHistoryRowView>(true))
        {
            FixRowLayout(existingRow, robotoFont);
        }

        if (robotoFont != null)
        {
            foreach (TMP_Text tmp in modalRoot.GetComponentsInChildren<TMP_Text>(true))
            {
                tmp.font = robotoFont;
            }
        }

        EditorUtility.SetDirty(modal.gameObject);
        Debug.Log("[MatchHistoryModalFixer] Đã chuẩn hóa UI LobbyMatchHistoryModal và căn đều 5 cột của MatchHistoryRowView.");
    }

    private static void FixRowLayout(MatchHistoryRowView row, TMP_FontAsset font)
    {
        if (row == null) return;

        HorizontalLayoutGroup hlg = row.GetComponent<HorizontalLayoutGroup>();
        if (hlg != null)
        {
            hlg.padding = new RectOffset(16, 16, 8, 8);
            hlg.spacing = 18f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
        }

        SerializedObject rso = new SerializedObject(row);
        Image badge = rso.FindProperty("imgResultBadge")?.objectReferenceValue as Image;
        TMP_Text txtRole = rso.FindProperty("txtRole")?.objectReferenceValue as TMP_Text;
        TMP_Text txtMap = rso.FindProperty("txtMapName")?.objectReferenceValue as TMP_Text;
        TMP_Text txtDuration = rso.FindProperty("txtDuration")?.objectReferenceValue as TMP_Text;
        TMP_Text txtCoins = rso.FindProperty("txtCoins")?.objectReferenceValue as TMP_Text;

        SetColumnWidth(badge?.gameObject, 110f, 110f, 0f);
        SetColumnWidth(txtRole?.gameObject, 150f, 170f, 0f);
        SetColumnWidth(txtMap?.gameObject, 200f, 260f, 1f);
        SetColumnWidth(txtDuration?.gameObject, 210f, 230f, 0f);
        SetColumnWidth(txtCoins?.gameObject, 120f, 135f, 0f);

        if (txtDuration != null)
        {
            txtDuration.textWrappingMode = TextWrappingModes.NoWrap;
            txtDuration.alignment = TextAlignmentOptions.Left;
        }

        if (txtCoins != null)
        {
            txtCoins.textWrappingMode = TextWrappingModes.NoWrap;
            txtCoins.alignment = TextAlignmentOptions.Right;
        }

        if (font != null)
        {
            foreach (TMP_Text tmp in row.GetComponentsInChildren<TMP_Text>(true))
                tmp.font = font;
        }
    }

    private static void SetColumnWidth(GameObject go, float minWidth, float prefWidth, float flexWidth)
    {
        if (go == null) return;
        LayoutElement le = go.GetComponent<LayoutElement>();
        if (le == null) le = Undo.AddComponent<LayoutElement>(go);
        le.minWidth = minWidth;
        le.preferredWidth = prefWidth;
        le.flexibleWidth = flexWidth;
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
