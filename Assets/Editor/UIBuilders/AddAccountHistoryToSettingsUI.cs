using System.IO;
using OUTBREAK.Lobby;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace OUTBREAK.Editor
{
    public static class AddAccountHistoryToSettingsUI
    {
        private const string RowPrefabPath = "Assets/Prefabs/UI/TransactionHistoryRow.prefab";
        private const string RobotoFontPath = "Assets/Fonts/Roboto_Condensed-Medium SDF.asset";

        [MenuItem("Outbreak/UI Builders/Add Transaction History To Settings Account", false, 12)]
        public static void BuildAccountHistoryInSettings()
        {
            var settingsModal = Object.FindAnyObjectByType<LobbySettingsModal>(FindObjectsInactive.Include);
            if (settingsModal == null)
            {
                Debug.LogError("[SettingsHistoryBuilder] LobbySettingsModal not found in active scene.");
                return;
            }

            var modalSo = new SerializedObject(settingsModal);
            var panelAccount = modalSo.FindProperty("panelAccount")?.objectReferenceValue as GameObject;
            if (panelAccount == null)
            {
                Debug.LogError("[SettingsHistoryBuilder] panelAccount is not assigned on LobbySettingsModal.");
                return;
            }

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RobotoFontPath);
            AccountTransactionRowUI rowPrefab = CreateOrLoadRowPrefab(font);

            // Clean up any old TransactionHistorySection
            Transform oldDirect = panelAccount.transform.Find("TransactionHistorySection");
            if (oldDirect != null) Undo.DestroyObjectImmediate(oldDirect.gameObject);

            Transform scrollContent = panelAccount.transform.Find("Scroll_View/Viewport/Content");
            Transform parentContainer = scrollContent != null ? scrollContent : panelAccount.transform;

            Transform existingInContent = parentContainer.Find("TransactionHistorySection");
            if (existingInContent != null) Undo.DestroyObjectImmediate(existingInContent.gameObject);

            // Section container placed at the bottom of Scroll_View/Viewport/Content
            GameObject section = new GameObject("TransactionHistorySection", typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(LobbyAccountHistoryController));
            Undo.RegisterCreatedObjectUndo(section, "Create TransactionHistorySection");
            section.transform.SetParent(parentContainer, false);
            section.transform.SetAsLastSibling();

            var secRt = section.GetComponent<RectTransform>();
            secRt.sizeDelta = new Vector2(0f, 48f);

            var le = section.GetComponent<LayoutElement>();
            le.minHeight = 48f;
            le.preferredHeight = 48f;

            var secImg = section.GetComponent<Image>();
            secImg.color = new Color(0.03f, 0.08f, 0.13f, 0.78f);
            var secOutline = section.AddComponent<Outline>();
            secOutline.effectColor = new Color(0f, 0.85f, 1f, 0.35f);
            secOutline.effectDistance = new Vector2(1.5f, -1.5f);

            // Clickable Header Bar (Accordion Toggle)
            GameObject headerBtnObj = new GameObject("BtnToggleExpand", typeof(RectTransform), typeof(Image), typeof(Button));
            headerBtnObj.transform.SetParent(section.transform, false);
            var hdrRt = headerBtnObj.GetComponent<RectTransform>();
            hdrRt.anchorMin = new Vector2(0f, 1f);
            hdrRt.anchorMax = new Vector2(1f, 1f);
            hdrRt.pivot = new Vector2(0.5f, 1f);
            hdrRt.anchoredPosition = Vector2.zero;
            hdrRt.sizeDelta = new Vector2(0f, 46f);
            headerBtnObj.GetComponent<Image>().color = new Color(0.04f, 0.11f, 0.18f, 0.85f);
            var btnToggleExpand = headerBtnObj.GetComponent<Button>();
            btnToggleExpand.targetGraphic = headerBtnObj.GetComponent<Image>();

            var txtTitle = CreateText("TxtHistoryHeader", headerBtnObj.transform, "TRANSACTION HISTORY", 16, new Color(0f, 0.90f, 1f, 1f), TextAlignmentOptions.Left, font);
            txtTitle.raycastTarget = false;
            var titleRt = txtTitle.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 0f);
            titleRt.anchorMax = new Vector2(0.7f, 1f);
            titleRt.offsetMin = new Vector2(14f, 0f);
            titleRt.offsetMax = Vector2.zero;

            var txtToggleIcon = CreateText("TxtToggleIcon", headerBtnObj.transform, "SHOW  +", 13, Color.white, TextAlignmentOptions.Right, font);
            txtToggleIcon.raycastTarget = false;
            var iconRt = txtToggleIcon.rectTransform;
            iconRt.anchorMin = new Vector2(0.7f, 0f);
            iconRt.anchorMax = new Vector2(1f, 1f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = new Vector2(-14f, 0f);

            // Collapsible Body Container
            GameObject bodyObj = new GameObject("BodyContainer", typeof(RectTransform));
            bodyObj.transform.SetParent(section.transform, false);
            var bodyRt = bodyObj.GetComponent<RectTransform>();
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = Vector2.zero;
            bodyRt.offsetMax = new Vector2(0f, -46f);

            GameObject filterBar = new GameObject("FilterBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            filterBar.transform.SetParent(bodyObj.transform, false);
            var fbRt = filterBar.GetComponent<RectTransform>();
            fbRt.anchorMin = new Vector2(1f, 1f);
            fbRt.anchorMax = new Vector2(1f, 1f);
            fbRt.pivot = new Vector2(1f, 1f);
            fbRt.anchoredPosition = new Vector2(-12f, -6f);
            fbRt.sizeDelta = new Vector2(252f, 26f);
            var fbLayout = filterBar.GetComponent<HorizontalLayoutGroup>();
            fbLayout.spacing = 6f;
            fbLayout.childControlWidth = true;
            fbLayout.childControlHeight = true;
            fbLayout.childForceExpandWidth = true;
            fbLayout.childForceExpandHeight = true;

            Button btnAll = CreateFilterButton("BtnFilterAll", filterBar.transform, "ALL", font);
            Button btnTopUp = CreateFilterButton("BtnFilterTopUp", filterBar.transform, "TOP-UP", font);
            Button btnBuy = CreateFilterButton("BtnFilterPurchase", filterBar.transform, "PURCHASES", font);

            // ScrollView inside BodyContainer
            GameObject scrollObj = new GameObject("HistoryScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
            scrollObj.transform.SetParent(bodyObj.transform, false);
            var scrollRt = scrollObj.GetComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(12f, 10f);
            scrollRt.offsetMax = new Vector2(-12f, -38f);
            scrollObj.GetComponent<Image>().color = new Color(0.02f, 0.05f, 0.09f, 0.65f);

            GameObject contentObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentObj.transform.SetParent(scrollObj.transform, false);
            var contentRt = contentObj.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;

            var vlg = contentObj.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(8, 8, 8, 8);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var fitter = contentObj.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scrollRect = scrollObj.GetComponent<ScrollRect>();
            scrollRect.content = contentRt;
            scrollRect.viewport = scrollRt;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 25f;

            // Empty state text
            var txtEmpty = CreateText("TxtEmptyState", scrollObj.transform, "No transactions yet.", 14, new Color(0.55f, 0.65f, 0.75f, 1f), TextAlignmentOptions.Center, font);
            StretchFull(txtEmpty.rectTransform);
            txtEmpty.gameObject.SetActive(false);

            // Wire LobbyAccountHistoryController
            var controller = section.GetComponent<LobbyAccountHistoryController>();
            var ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("contentRoot").objectReferenceValue = contentObj.transform;
            ctrlSo.FindProperty("rowPrefab").objectReferenceValue = rowPrefab;
            ctrlSo.FindProperty("emptyStateObj").objectReferenceValue = txtEmpty.gameObject;
            ctrlSo.FindProperty("btnFilterAll").objectReferenceValue = btnAll;
            ctrlSo.FindProperty("btnFilterTopUp").objectReferenceValue = btnTopUp;
            ctrlSo.FindProperty("btnFilterPurchase").objectReferenceValue = btnBuy;
            ctrlSo.FindProperty("btnToggleExpand").objectReferenceValue = btnToggleExpand;
            ctrlSo.FindProperty("txtToggleIcon").objectReferenceValue = txtToggleIcon;
            ctrlSo.FindProperty("bodyContainer").objectReferenceValue = bodyObj;
            ctrlSo.FindProperty("sectionLayoutElement").objectReferenceValue = le;
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            bodyObj.SetActive(false);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = section;
            Debug.Log("[SettingsHistoryBuilder] Added TransactionHistorySection to Settings > Account and created TransactionHistoryRow.prefab!");
        }

        private static AccountTransactionRowUI CreateOrLoadRowPrefab(TMP_FontAsset font)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AccountTransactionRowUI>(RowPrefabPath);
            if (existing != null) return existing;

            if (!Directory.Exists("Assets/Prefabs/UI")) Directory.CreateDirectory("Assets/Prefabs/UI");

            GameObject row = new GameObject("TransactionHistoryRow", typeof(RectTransform), typeof(Image), typeof(AccountTransactionRowUI));
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 46f);
            row.GetComponent<Image>().color = new Color(0.05f, 0.12f, 0.18f, 0.90f);

            var txtTitle = CreateText("TxtTitle", row.transform, "Character: Shyer", 14, Color.white, TextAlignmentOptions.Left, font);
            SetRect(txtTitle.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.45f, 1f), new Vector2(12f, -2f), new Vector2(-4f, -2f));

            var txtDate = CreateText("TxtDate", row.transform, "22:16 21/12/2026", 11, new Color(0.58f, 0.68f, 0.78f, 1f), TextAlignmentOptions.Left, font);
            SetRect(txtDate.rectTransform, new Vector2(0f, 0f), new Vector2(0.45f, 0.5f), new Vector2(12f, 2f), new Vector2(-4f, 0f));

            var txtAmount = CreateText("TxtAmount", row.transform, "-2,000 COINS", 14, new Color(1f, 0.84f, 0.25f, 1f), TextAlignmentOptions.Right, font);
            SetRect(txtAmount.rectTransform, new Vector2(0.46f, 0f), new Vector2(0.78f, 1f), Vector2.zero, Vector2.zero);

            var txtStatus = CreateText("TxtStatus", row.transform, "COMPLETED", 12, new Color(0f, 1f, 0.64f, 1f), TextAlignmentOptions.Right, font);
            SetRect(txtStatus.rectTransform, new Vector2(0.79f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-12f, 0f));

            var rowComp = row.GetComponent<AccountTransactionRowUI>();
            var so = new SerializedObject(rowComp);
            so.FindProperty("txtTitle").objectReferenceValue = txtTitle;
            so.FindProperty("txtAmount").objectReferenceValue = txtAmount;
            so.FindProperty("txtStatus").objectReferenceValue = txtStatus;
            so.FindProperty("txtDate").objectReferenceValue = txtDate;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(row, RowPrefabPath);
            Object.DestroyImmediate(row);
            AssetDatabase.SaveAssets();
            return saved.GetComponent<AccountTransactionRowUI>();
        }

        private static Button CreateFilterButton(string name, Transform parent, string label, TMP_FontAsset font)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = new Color(0.04f, 0.11f, 0.18f, 0.95f);
            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(0f, 0.90f, 1f, 0.65f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            var txt = CreateText("Label", go.transform, label, 11, Color.white, TextAlignmentOptions.Center, font);
            txt.raycastTarget = false;
            StretchFull(txt.rectTransform);
            return btn;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string content, float fontSize, Color color, TextAlignmentOptions align, TMP_FontAsset font)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = FontStyles.Bold;
            if (font != null) tmp.font = font;
            return tmp;
        }

        private static void SetRect(RectTransform rt, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
